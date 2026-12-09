using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.IO;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public const string BulkUploadContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        private const string BulkUploadLookupSheetName = "LOOKUPS";

        // Builds the blank asset spreadsheet a producer fills in. Dropdown values are read from
        // the live controlled vocabularies rather than baked into a static file, so a template
        // downloaded today always offers the series, languages, platforms and funders that
        // actually exist. The layout mirrors the workbooks Sesame Workshop already circulates:
        // an intro/guidance tab, then a METADATA tab whose row 2 holds the column headers and
        // whose data starts on row 4.
        public bool TryGenerateBulkUploadTemplate(BulkUploadKind kind, out byte[] bytes, out string contentType, out string fileName, out Exception exception)
        {
            bytes = null;
            contentType = BulkUploadContentType;
            fileName = null;

            var spec = BulkUploadSpec.For(kind);

            try
            {
                using (var conn = CreateConnection())
                {
                    conn.Open();

                    using (var transaction = conn.BeginTransaction(IsolationLevel.ReadCommitted))
                    {
                        var options = loadBulkUploadOptions(conn, transaction, spec);

                        using (var workbook = new XLWorkbook())
                        {
                            var introAnchors = writeIntroSheet(workbook, spec, options);
                            var lookupSheet = writeLookupSheet(workbook, spec, options);
                            writeMetadataSheet(workbook, spec, options, lookupSheet, introAnchors);

                            using (var stream = new MemoryStream())
                            {
                                workbook.SaveAs(stream);
                                bytes = stream.ToArray();
                            }
                        }

                        transaction.Commit();
                    }
                }

                fileName = spec.FileName;
                exception = null;

                return true;
            }
            catch (Exception ex)
            {
                exception = ex;

                return false;
            }
        }

        // Allowed values for every column that is backed by a vocabulary or an existing record.
        // Shared by the template generator (to build dropdowns) and the parser (to resolve a
        // typed label back to the id that gets stored), so the two can never disagree.
        internal class BulkUploadOptions
        {
            // Column header -> (label -> stored value). Lookup is case insensitive because
            // producers routinely upper case their entries.
            public Dictionary<string, Dictionary<string, string>> ByColumn { get; }
                = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

            // Participant full name -> Participant DataObject guid.
            public Dictionary<string, Guid> Participants { get; }
                = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);

            // Vocabularies the talent columns qualify a name with. Characters and roles are both
            // Roles table entries, told apart by isNonCharacter; functions are a controlled
            // vocabulary. Each maps label -> the value stored on the participant container.
            public Dictionary<string, string> Characters { get; }
                = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            public Dictionary<string, string> Roles { get; }
                = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            public Dictionary<string, string> Functions { get; }
                = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            // Column key -> the labels the template offers, where those are a curated subset of
            // what the column accepts. Everything in ByColumn stays valid on upload.
            public Dictionary<string, List<string>> SuggestionsByColumn { get; }
                = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

            // Series name -> series DataObject guid, plus the numeric series id used for identities.
            public Dictionary<string, Guid> Series { get; }
                = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);

            public IEnumerable<string> LabelsFor(string header)
            {
                Dictionary<string, string> map;

                return ByColumn.TryGetValue(header, out map)
                    ? map.Keys.OrderBy(e => e, StringComparer.OrdinalIgnoreCase).ToList()
                    : new List<string>();
            }

            // What the dropdown and the intro sheet show: the curated list where there is one,
            // and the whole vocabulary otherwise.
            public IEnumerable<string> SuggestionsFor(string header)
            {
                List<string> suggestions;

                return SuggestionsByColumn.TryGetValue(header, out suggestions)
                    ? suggestions
                    : LabelsFor(header);
            }
        }

        internal BulkUploadOptions loadBulkUploadOptions(DbConnection conn, DbTransaction transaction, BulkUploadSpec spec)
        {
            var options = new BulkUploadOptions();

            // Cache each object type's field definitions once; several columns share a type.
            var objectTypes = new Dictionary<BulkUploadTarget, ObjectType>();

            foreach (var target in spec.Columns.Select(e => e.Target).Distinct())
            {
                var typeId = bulkUploadObjectTypeId(target);

                if (typeId != Guid.Empty && !objectTypes.ContainsKey(target))
                {
                    objectTypes[target] = _getObjectType(conn, transaction, typeId);
                }
            }

            foreach (var column in spec.Columns)
            {
                if (column.ValueKind == BulkUploadValueKind.ControlledVocab || column.ValueKind == BulkUploadValueKind.ControlledVocabList)
                {
                    ObjectType objectType;

                    if (!objectTypes.TryGetValue(column.Target, out objectType) || objectType == null)
                    {
                        continue;
                    }

                    var fieldType = objectType.fieldTypes.FirstOrDefault(e => e.key == column.FieldKey);

                    if (fieldType == null || !fieldType.optionSet.HasValue || fieldType.optionSet.Value == Guid.Empty)
                    {
                        continue;
                    }

                    var vocabulary = getBulkUploadVocabulary(conn, transaction, fieldType.optionSet.Value);

                    options.ByColumn[column.Key] = vocabulary;

                    // The curated entries become the dropdown, but the column still accepts
                    // anything active in Risetime so a producer can type a value it leaves out.
                    var curated = curateBulkUploadVocabulary(spec, column, vocabulary);

                    if (curated.Count != vocabulary.Count)
                    {
                        options.SuggestionsByColumn[column.Key] =
                            curated.Keys.OrderBy(e => e, StringComparer.OrdinalIgnoreCase).ToList();
                    }
                }
                else if (column.ValueKind == BulkUploadValueKind.SeriesRef)
                {
                    var series = getBulkUploadSeries(conn, transaction);

                    foreach (var entry in series)
                    {
                        options.Series[entry.Key] = entry.Value;
                    }

                    options.ByColumn[column.Key] = series.ToDictionary(e => e.Key, e => e.Value.ToString("D"), StringComparer.OrdinalIgnoreCase);
                }
                else if (column.ValueKind == BulkUploadValueKind.DistributorRef)
                {
                    options.ByColumn[column.Key] = getBulkUploadDataObjectNames(
                        conn, transaction, TableFields.Distributor.DataObjectType, TableFields.Distributor.DistributorName);
                }
            }

            if (spec.Columns.Any(e => e.ValueKind == BulkUploadValueKind.Participants))
            {
                foreach (var entry in getBulkUploadParticipants(conn, transaction))
                {
                    options.Participants[entry.Key] = entry.Value;
                }

                // The container's "character" field is a role field: it stores a Roles.id rather
                // than an option set value, which is why these are read from Roles directly.
                foreach (var entry in getBulkUploadRoles(conn, transaction, false))
                {
                    options.Characters[entry.Key] = entry.Value;
                }

                foreach (var entry in getBulkUploadRoles(conn, transaction, true))
                {
                    options.Roles[entry.Key] = entry.Value;
                }

                var participantContainer = _getObjectType(conn, transaction, TableFields.ParticipantContainer.DataObjectType.Guid);

                if (participantContainer != null)
                {
                    var functionField = participantContainer.fieldTypes.FirstOrDefault(e => e.key == "function");

                    if (functionField != null && functionField.optionSet.HasValue)
                    {
                        foreach (var entry in getBulkUploadVocabulary(conn, transaction, functionField.optionSet.Value))
                        {
                            options.Functions[entry.Key] = entry.Value;
                        }
                    }
                }
            }

            return options;
        }

        // Narrows a loaded vocabulary to the entries the spec curates for the column, keeping the
        // template dropdown and the parser on the same list. Matching is by KeyValuePair.key and
        // falls back to the label, so an environment whose ids differ still lines up; curated
        // entries the database does not carry are left out rather than offered as values no
        // upload could resolve.
        private static Dictionary<string, string> curateBulkUploadVocabulary(BulkUploadSpec spec, BulkUploadColumn column, Dictionary<string, string> loaded)
        {
            List<BulkUploadVocabularyEntry> curated;

            if (spec.CuratedVocabularies == null
                || !spec.CuratedVocabularies.TryGetValue(column.Key, out curated)
                || curated == null
                || !curated.Any())
            {
                return loaded;
            }

            var narrowed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var entry in curated)
            {
                var match = loaded.FirstOrDefault(e => string.Equals(e.Value, entry.Key, StringComparison.OrdinalIgnoreCase));

                if (match.Key == null)
                {
                    match = loaded.FirstOrDefault(e => string.Equals(e.Key, entry.Label, StringComparison.OrdinalIgnoreCase));
                }

                if (match.Key != null && !narrowed.ContainsKey(match.Key))
                {
                    narrowed.Add(match.Key, match.Value);
                }
            }

            return narrowed;
        }

        internal static Guid bulkUploadObjectTypeId(BulkUploadTarget target)
        {
            switch (target)
            {
                case BulkUploadTarget.Segment: return TableFields.Segment.DataObjectType.Guid;
                case BulkUploadTarget.Goal: return TableFields.Goal.DataObjectType.Guid;
                case BulkUploadTarget.Episode: return TableFields.Episode.DataObjectType.Guid;
                case BulkUploadTarget.Distribution: return TableFields.Distribution.DataObjectType.Guid;
                case BulkUploadTarget.Version: return TableFields.Version.DataObjectType.Guid;
                case BulkUploadTarget.RoleKeyCharacters:
                case BulkUploadTarget.RoleAdditional:
                    return TableFields.ParticipantContainer.DataObjectType.Guid;
                default: return Guid.Empty;
            }
        }

        private Dictionary<string, string> getBulkUploadVocabulary(DbConnection conn, DbTransaction transaction, Guid setId)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var rows = new List<Tuple<string, string, string, string>>();

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = string.Format(@"
                    SELECT k.`key`, k.`value`, k.`code`, p.`pathLabel`
                    FROM KeyValuePair k
                    LEFT JOIN `vw_KeyValuePairPath` p ON p.`setId` = k.`setId` AND p.`key` = k.`key`
                    WHERE k.setId = UNHEX('{0}') AND k.isActive = 1
                    ORDER BY k.`value`;
                ", getGuidForMySql(setId));

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        if (!result.IsDBNull(0) && !result.IsDBNull(1))
                        {
                            var label = result.GetStringLoose(1);

                            if (!string.IsNullOrWhiteSpace(label))
                            {
                                rows.Add(Tuple.Create(
                                    result.GetValue(0).ToString(),
                                    label.Trim(),
                                    result.IsDBNull(2) ? null : result.GetStringLoose(2),
                                    result.IsDBNull(3) ? null : result.GetStringLoose(3)));
                            }
                        }
                    }
                }
            }

            // A hierarchical set repeats leaf labels across the tree - there are two goals named
            // Observation. Accept the full path and the code always, and the bare label only
            // where it names one node, so an ambiguous entry is rejected rather than silently
            // resolved to whichever row sorted first.
            if (rows.Any(e => !string.IsNullOrWhiteSpace(e.Item3)))
            {
                var ambiguous = rows.GroupBy(e => e.Item2, StringComparer.OrdinalIgnoreCase)
                                    .Where(e => e.Count() > 1)
                                    .Select(e => e.Key)
                                    .ToList();

                foreach (var row in rows)
                {
                    addBulkUploadVocabularyEntry(values, row.Item4, row.Item1);
                    addBulkUploadVocabularyEntry(values, row.Item3, row.Item1);

                    if (!ambiguous.Contains(row.Item2, StringComparer.OrdinalIgnoreCase))
                    {
                        addBulkUploadVocabularyEntry(values, row.Item2, row.Item1);
                    }
                }

                return values;
            }

            foreach (var row in rows)
            {
                addBulkUploadVocabularyEntry(values, row.Item2, row.Item1);
            }

            return values;
        }

        private static void addBulkUploadVocabularyEntry(IDictionary<string, string> values, string label, string key)
        {
            // Keyed the same way the parser looks entries up, so a stored label carrying odd
            // whitespace is still reachable from the spreadsheet.
            var normalized = normalizeBulkUploadName(label);

            if (normalized.Length > 0 && !values.ContainsKey(normalized))
            {
                values.Add(normalized, key);
            }
        }

        // Characters and crew roles both live in Roles; isNonCharacter tells them apart. Ad hoc
        // entries are left out for the same reason the Segment screen leaves them out of its
        // picker: they were typed once for a single record, not curated for reuse.
        private Dictionary<string, string> getBulkUploadRoles(DbConnection conn, DbTransaction transaction, bool nonCharacter)
        {
            var roles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = string.Format(@"
                    SELECT `id`, `name`
                    FROM Roles
                    WHERE `isActive` = 1 AND `adHoc` = 0 AND `isNonCharacter` = {0}
                    ORDER BY `name`;
                ", nonCharacter ? 1 : 0);

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        if (result.IsDBNull(0) || result.IsDBNull(1))
                        {
                            continue;
                        }

                        var name = normalizeBulkUploadName(result.GetValue(1).ToString());

                        if (!string.IsNullOrWhiteSpace(name) && !roles.ContainsKey(name))
                        {
                            roles.Add(name, result.GetValue(0).ToString());
                        }
                    }
                }
            }

            return roles;
        }

        private Dictionary<string, Guid> getBulkUploadSeries(DbConnection conn, DbTransaction transaction)
        {
            var series = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = TableFields.Format(@"
                    SELECT fName.`value` AS `name`,
                           fName.DotNetDataObjectid AS `id`
                    FROM DataObjects d
                    INNER JOIN Fields fName
                        ON d.id = fName.DataObjectid
                        AND fName.FieldTypeid = UNHEX('<%Series.Name.MySql%>')
                    WHERE d.templateId = UNHEX('<%Series.DataObjectType.MySql%>')
                      AND d.`status` = 1
                      AND fName.`value` IS NOT NULL
                    ORDER BY fName.`value`;
                ");

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        Guid id;

                        if (!result.IsDBNull(0) && !result.IsDBNull(1) && Guid.TryParse(result.GetStringLoose(1), out id))
                        {
                            var name = result.GetStringLoose(0).Trim();

                            if (!string.IsNullOrWhiteSpace(name) && !series.ContainsKey(name))
                            {
                                series.Add(name, id);
                            }
                        }
                    }
                }
            }

            return series;
        }

        private Dictionary<string, string> getBulkUploadDataObjectNames(DbConnection conn, DbTransaction transaction, TableFieldGuid objectType, TableFieldGuid nameField)
        {
            var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = string.Format(@"
                    SELECT fName.`value` AS `name`,
                           fName.DotNetDataObjectid AS `id`
                    FROM DataObjects d
                    INNER JOIN Fields fName
                        ON d.id = fName.DataObjectid
                        AND fName.FieldTypeid = UNHEX('{1}')
                    WHERE d.templateId = UNHEX('{0}')
                      AND d.`status` = 1
                      AND fName.`value` IS NOT NULL
                    ORDER BY fName.`value`;
                ", objectType.MySql, nameField.MySql);

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        if (!result.IsDBNull(0) && !result.IsDBNull(1))
                        {
                            var name = result.GetStringLoose(0).Trim();

                            if (!string.IsNullOrWhiteSpace(name) && !names.ContainsKey(name))
                            {
                                names.Add(name, result.GetStringLoose(1));
                            }
                        }
                    }
                }
            }

            return names;
        }

        private Dictionary<string, Guid> getBulkUploadParticipants(DbConnection conn, DbTransaction transaction)
        {
            var participants = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = TableFields.Format(@"
                    SELECT fFullName.`value` AS `fullName`,
                           fFirstName.`value` AS `firstName`,
                           fLastName.`value` AS `lastName`,
                           HEX(d.id) AS `id`
                    FROM DataObjects d
                    LEFT JOIN Fields fFullName
                        ON d.id = fFullName.DataObjectid AND fFullName.FieldTypeid = UNHEX('<%Participant.FullName.MySql%>')
                    LEFT JOIN Fields fFirstName
                        ON d.id = fFirstName.DataObjectid AND fFirstName.FieldTypeid = UNHEX('<%Participant.FirstName.MySql%>')
                    LEFT JOIN Fields fLastName
                        ON d.id = fLastName.DataObjectid AND fLastName.FieldTypeid = UNHEX('<%Participant.LastName.MySql%>')
                    WHERE d.templateId = UNHEX('<%Participant.DataObjectType.MySql%>')
                      AND d.`status` = 1;
                ");

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        if (result.IsDBNull(3))
                        {
                            continue;
                        }

                        var id = getDotNetGuidFromMySqlGuid(result.GetStringLoose(3));

                        // Accept either the stored full name or "First Last", since producers type both.
                        var aliases = new List<string>();

                        if (!result.IsDBNull(0)) aliases.Add(result.GetStringLoose(0));

                        var first = result.IsDBNull(1) ? null : result.GetStringLoose(1);
                        var last = result.IsDBNull(2) ? null : result.GetStringLoose(2);

                        if (!string.IsNullOrWhiteSpace(first) || !string.IsNullOrWhiteSpace(last))
                        {
                            aliases.Add(string.Join(" ", new[] { first, last }.Where(e => !string.IsNullOrWhiteSpace(e))));
                        }

                        foreach (var alias in aliases)
                        {
                            var name = normalizeBulkUploadName(alias);

                            if (!string.IsNullOrWhiteSpace(name) && !participants.ContainsKey(name))
                            {
                                participants.Add(name, id);
                            }
                        }
                    }
                }
            }

            return participants;
        }

        // Collapses runs of whitespace so "ASHRAFUL   ASHISH" and "Ashraful Ashish" match.
        internal static string normalizeBulkUploadName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            return string.Join(" ", value.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
        }

        // Where the intro sheet's sections ended up, so an instruction on the METADATA tab can
        // link the reader straight to the guidance it refers to.
        internal class BulkUploadIntroAnchors
        {
            public IXLWorksheet Sheet { get; set; }
            public int GuidanceRow { get; set; }
            public int TypesRow { get; set; }

            public Dictionary<string, int> GuidanceLabelRows { get; }
                = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }

        private BulkUploadIntroAnchors writeIntroSheet(XLWorkbook workbook, BulkUploadSpec spec, BulkUploadOptions options)
        {
            var ws = workbook.Worksheets.Add(spec.IntroSheetName);
            var anchors = new BulkUploadIntroAnchors { Sheet = ws };

            ws.TabColor = XLColor.FromHtml(spec.TitleBackgroundColor);

            ws.Column(1).Width = 28;
            ws.Column(2).Width = 82;
            ws.Column(3).Width = 60;

            ws.Cell(1, 1).Value = spec.Title;
            ws.Cell(1, 1).Style.Font.Bold = true;
            ws.Cell(1, 1).Style.Font.FontSize = 18;
            ws.Range(1, 1, 1, 3).Merge();
            shadeBulkUploadRange(ws.Range(1, 1, 1, 3), spec.TitleBackgroundColor);
            outlineBulkUploadRange(ws.Range(1, 1, 1, 3));

            ws.Cell(2, 1).Value = spec.Purpose;
            ws.Cell(2, 1).Style.Font.Bold = true;
            ws.Cell(2, 1).Style.Alignment.WrapText = true;
            ws.Range(2, 1, 2, 3).Merge();
            shadeBulkUploadRange(ws.Range(2, 1, 2, 3), spec.BackgroundColor);
            outlineBulkUploadRange(ws.Range(2, 1, 2, 3));

            ws.Cell(4, 1).Value = "The METADATA tab includes all fields available in the Risetime system. Dropdown values are generated from Risetime when the template is downloaded. Enter one record per row, starting on row 4.";
            ws.Cell(4, 1).Style.Alignment.WrapText = true;
            ws.Range(4, 1, 4, 3).Merge();
            shadeBulkUploadRange(ws.Range(4, 1, 4, 3), spec.BackgroundColor);
            outlineBulkUploadRange(ws.Range(4, 1, 4, 3));
            ws.Row(4).AdjustToContents();

            var row = 7;
            var guidanceRow = row;

            anchors.GuidanceRow = guidanceRow;

            ws.Cell(row, 1).Value = spec.Kind == BulkUploadKind.Segment ? "SEGMENT GUIDANCE" : "COLLECTION GUIDANCE";
            ws.Range(row, 1, row, 2).Merge();

            ws.Cell(row, 3).Value = "EXAMPLES";
            ws.Range(row, 1, row, 3).Style.Font.Bold = true;
            shadeBulkUploadRange(ws.Range(row, 1, row, 3), spec.TitleBackgroundColor);
            row++;

            for (var i = 0; i < spec.Guidance.Count; i++)
            {
                var guidance = spec.Guidance[i];

                if (!string.IsNullOrEmpty(guidance.Label))
                {
                    anchors.GuidanceLabelRows[guidance.Label] = row;

                    var label = ws.Cell(row, 1);
                    label.Value = guidance.Label;
                    label.Style.Alignment.WrapText = true;
                    label.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

                    // A label owns every unlabelled row beneath it, so "SEGMENT TITLES" spans all
                    // four of its guidance lines the way the original workbooks present it.
                    var span = 1;

                    while (i + span < spec.Guidance.Count && string.IsNullOrEmpty(spec.Guidance[i + span].Label))
                    {
                        span++;
                    }

                    if (span > 1)
                    {
                        ws.Range(row, 1, row + span - 1, 1).Merge();
                    }
                }

                ws.Cell(row, 2).Value = guidance.Guidance;
                ws.Cell(row, 2).Style.Alignment.WrapText = true;
                ws.Cell(row, 2).Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;

                if (!string.IsNullOrEmpty(guidance.Example))
                {
                    ws.Cell(row, 3).Value = guidance.Example;
                    ws.Cell(row, 3).Style.Alignment.WrapText = true;
                    ws.Cell(row, 3).Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
                }

                shadeBulkUploadRange(ws.Range(row, 1, row, 3), spec.BackgroundColor);

                row++;
            }

            gridBulkUploadRange(ws.Range(guidanceRow, 1, row - 1, 3));

            row += 2;

            var typesRow = row;

            anchors.TypesRow = typesRow;

            ws.Cell(row, 1).Value = spec.TypesHeading;
            ws.Cell(row, 1).Style.Font.Bold = true;
            ws.Range(row, 1, row, 2).Merge();
            shadeBulkUploadRange(ws.Range(row, 1, row, 2), spec.TitleBackgroundColor);
            row++;

            // Segment types come from the live vocabulary; collection types carry curated
            // descriptions, so those are listed from the spec instead.
            if (spec.Types.Any())
            {
                foreach (var type in spec.Types)
                {
                    ws.Cell(row, 1).Value = type.Label;
                    ws.Cell(row, 2).Value = type.Guidance;
                    ws.Cell(row, 2).Style.Alignment.WrapText = true;
                    shadeBulkUploadRange(ws.Range(row, 1, row, 2), spec.BackgroundColor);
                    row++;
                }
            }
            else
            {
                var typeColumn = spec.Columns.FirstOrDefault(e => e.Header == "Segment Type");

                if (typeColumn != null)
                {
                    foreach (var label in options.SuggestionsFor(typeColumn.Key))
                    {
                        ws.Cell(row, 1).Value = label;
                        shadeBulkUploadRange(ws.Range(row, 1, row, 2), spec.BackgroundColor);
                        row++;
                    }
                }
            }

            // A list without per-entry descriptions carries one note down the whole right column.
            if (!string.IsNullOrEmpty(spec.TypesNote) && row - 1 > typesRow)
            {
                var note = ws.Cell(typesRow + 1, 2);
                note.Value = spec.TypesNote;
                note.Style.Alignment.WrapText = true;
                note.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                note.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                ws.Range(typesRow + 1, 2, row - 1, 2).Merge();
            }

            gridBulkUploadRange(ws.Range(typesRow, 1, row - 1, 2));

            ws.ShowGridLines = true;

            return anchors;
        }

        // Intro sheet shading is carried on the spec so each template keeps the palette of the
        // workbook it mirrors: amber for segments, green for collections.
        private static void shadeBulkUploadRange(IXLRange range, string color)
        {
            if (string.IsNullOrWhiteSpace(color))
            {
                return;
            }

            range.Style.Fill.BackgroundColor = XLColor.FromHtml(color);
        }

        // A shaded cell paints over Excel's own gridlines, so a shaded block rules itself instead.
        private static void gridBulkUploadRange(IXLRange range)
        {
            range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        }

        // Boxes a standalone block, such as the title or the purpose statement.
        private static void outlineBulkUploadRange(IXLRange range)
        {
            range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        // Dropdown values live on their own hidden sheet. Excel caps an inline validation list
        // at 255 characters, which vocabularies like Language and Funder blow straight past.
        private IXLWorksheet writeLookupSheet(XLWorkbook workbook, BulkUploadSpec spec, BulkUploadOptions options)
        {
            var ws = workbook.Worksheets.Add(BulkUploadLookupSheetName);

            var column = 1;

            foreach (var col in spec.Columns)
            {
                var labels = options.SuggestionsFor(col.Key).ToList();

                if (!labels.Any())
                {
                    continue;
                }

                ws.Cell(1, column).Value = col.Key;

                for (var i = 0; i < labels.Count; i++)
                {
                    ws.Cell(i + 2, column).Value = labels[i];
                }

                column++;
            }

            ws.Hide();

            return ws;
        }

        private void writeMetadataSheet(XLWorkbook workbook, BulkUploadSpec spec, BulkUploadOptions options, IXLWorksheet lookupSheet, BulkUploadIntroAnchors introAnchors)
        {
            var ws = workbook.Worksheets.Add(spec.MetadataSheetName);

            ws.TabColor = XLColor.FromHtml(spec.BackgroundColor);

            // Enough room for a season's worth of assets without the user adding rows.
            const int lastDataRow = 500;

            var lastColumn = spec.Columns.Count;
            var groups = spec.GroupHeaders.OrderBy(e => e.Key).ToList();

            for (var g = 0; g < groups.Count; g++)
            {
                var startIndex = groups[g].Key;
                var endIndex = (g + 1 < groups.Count ? groups[g + 1].Key : spec.Columns.Count) - 1;

                // A spacer sits between two groups rather than under the banner above it.
                while (endIndex > startIndex && spec.Columns[endIndex].ValueKind == BulkUploadValueKind.Spacer)
                {
                    endIndex--;
                }

                var cell = ws.Cell(1, startIndex + 1);
                cell.Value = groups[g].Value;
                cell.Style.Font.Bold = true;

                if (endIndex > startIndex)
                {
                    ws.Range(1, startIndex + 1, 1, endIndex + 1).Merge();
                }
            }

            for (var i = 0; i < spec.Columns.Count; i++)
            {
                var col = spec.Columns[i];
                var columnNumber = i + 1;

                if (col.ValueKind == BulkUploadValueKind.Spacer)
                {
                    ws.Column(columnNumber).Width = 3;
                    continue;
                }

                var header = ws.Cell(BulkUploadSpec.HeaderRow, columnNumber);
                header.Value = col.Header;
                header.Style.Font.Bold = true;
                header.Style.Alignment.WrapText = true;

                //if (col.Required)
                //{
                //    header.Style.Font.FontColor = XLColor.DarkRed;
                //}

                var instruction = ws.Cell(BulkUploadSpec.InstructionRow, columnNumber);
                instruction.Value = col.Instruction ?? string.Empty;
                instruction.Style.Alignment.WrapText = true;
                instruction.Style.Font.Italic = true;
                instruction.Style.Font.FontSize = 9;

                linkBulkUploadInstruction(instruction, spec, col, introAnchors);

                ws.Column(columnNumber).Width = 26;

                var dataRange = ws.Range(BulkUploadSpec.FirstDataRow, columnNumber, lastDataRow, columnNumber);

                // Columns Risetime or an SW producer fills carry the lighter colour all the way
                // down, so a producer can see at a glance which ones are not theirs.
                if (col.Reserved)
                {
                    shadeBulkUploadRange(dataRange, spec.BackgroundColor);
                }

                // Elapsed times and dates are stored as real Excel values, so the columns show
                // them in the format the instruction row asks for.
                if (col.ValueKind == BulkUploadValueKind.ElapsedTime)
                {
                    dataRange.Style.NumberFormat.Format = "hh:mm:ss";
                }
                else if (col.ValueKind == BulkUploadValueKind.Date)
                {
                    dataRange.Style.NumberFormat.Format = "m/dd/yyyy";
                }

                // System assigned columns carry no validation; the instruction row is where the
                // sheet documents that Risetime fills them in.
                if (col.ValueKind == BulkUploadValueKind.Generated)
                {
                    continue;
                }

                // A mirrored column answers itself from its source column, so it is written as a
                // formula and left without a dropdown of its own.
                if (!string.IsNullOrEmpty(col.MirrorsColumnKey))
                {
                    writeBulkUploadMirrorFormula(ws, spec, col, columnNumber, lastDataRow);

                    continue;
                }

                applyBulkUploadValidation(ws, lookupSheet, spec, options, col, columnNumber, lastDataRow);
            }

            // Banners and headers carry the template colour, the instructions the lighter one, and
            // the data rows stay unshaded so Excel's own gridlines show through them.
            shadeBulkUploadRange(ws.Range(1, 1, BulkUploadSpec.HeaderRow, lastColumn), spec.TitleBackgroundColor);
            shadeBulkUploadRange(ws.Range(BulkUploadSpec.InstructionRow, 1, BulkUploadSpec.InstructionRow, lastColumn), spec.BackgroundColor);
            gridBulkUploadRange(ws.Range(1, 1, BulkUploadSpec.InstructionRow, lastColumn));

            ws.ShowGridLines = true;
            ws.SheetView.FreezeRows(BulkUploadSpec.InstructionRow);
            ws.Row(BulkUploadSpec.InstructionRow).Height = 42;
        }

        // Points every data row of a mirrored column at the same row of its source column. The
        // cells read 0 until the source is filled in, which the instruction row calls out.
        // Turns an instruction such as "Guidance on Segment Intro Tab" into a link that lands on
        // the section it names, so the reader does not have to hunt for it.
        private static void linkBulkUploadInstruction(IXLCell instruction, BulkUploadSpec spec, BulkUploadColumn col, BulkUploadIntroAnchors introAnchors)
        {
            if (col.IntroSection == BulkUploadIntroSection.None || introAnchors == null || introAnchors.Sheet == null)
            {
                return;
            }

            var targetRow = introAnchors.GuidanceRow;

            if (col.IntroSection == BulkUploadIntroSection.Types)
            {
                targetRow = introAnchors.TypesRow;
            }
            else if (!string.IsNullOrEmpty(col.IntroGuidanceLabel))
            {
                int labelRow;

                if (introAnchors.GuidanceLabelRows.TryGetValue(col.IntroGuidanceLabel, out labelRow))
                {
                    targetRow = labelRow;
                }
            }

            if (targetRow <= 0)
            {
                return;
            }

            instruction.SetHyperlink(new XLHyperlink(introAnchors.Sheet.Cell(targetRow, 1), "Go to " + spec.IntroSheetName));
            instruction.Style.Font.Underline = XLFontUnderlineValues.Single;
            instruction.Style.Font.FontColor = XLColor.FromHtml("#0563C1");
        }

        private static void writeBulkUploadMirrorFormula(IXLWorksheet ws, BulkUploadSpec spec, BulkUploadColumn col, int columnNumber, int lastDataRow)
        {
            var sourceIndex = spec.Columns.FindIndex(e => string.Equals(e.Key, col.MirrorsColumnKey, StringComparison.OrdinalIgnoreCase));

            if (sourceIndex < 0)
            {
                return;
            }

            var sourceColumn = XLHelper.GetColumnLetterFromNumber(sourceIndex + 1);

            for (var dataRow = BulkUploadSpec.FirstDataRow; dataRow <= lastDataRow; dataRow++)
            {
                ws.Cell(dataRow, columnNumber).FormulaA1 = "=" + sourceColumn + dataRow;
            }
        }

        private void applyBulkUploadValidation(IXLWorksheet ws, IXLWorksheet lookupSheet, BulkUploadSpec spec, BulkUploadOptions options, BulkUploadColumn col, int columnNumber, int lastDataRow)
        {
            var dataRange = ws.Range(BulkUploadSpec.FirstDataRow, columnNumber, lastDataRow, columnNumber);

            if (col.ValueKind == BulkUploadValueKind.YesNo)
            {
                var validation = dataRange.CreateDataValidation();
                validation.List("\"YES,NO\"", true);
                validation.IgnoreBlanks = true;

                return;
            }

            // Excel accepts anything it can read as a time, so "2:30" is turned into 00:02:30 by
            // the column format and text such as "2 mins" is refused at the point of typing.
            if (col.ValueKind == BulkUploadValueKind.ElapsedTime)
            {
                var validation = dataRange.CreateDataValidation();
                validation.Time.Between(TimeSpan.Zero, new TimeSpan(23, 59, 59));
                validation.IgnoreBlanks = true;
                validation.ErrorTitle = "Elapsed Time";
                validation.ErrorMessage = "Enter an elapsed time in 00:00:00 format.";

                return;
            }

            // Anything Excel cannot read as a date stays text and is refused at the point of
            // typing. The floor is Excel's own epoch, so the rule reads as "must be a real date".
            if (col.ValueKind == BulkUploadValueKind.Date)
            {
                var validation = dataRange.CreateDataValidation();
                validation.Date.EqualOrGreaterThan(new DateTime(1900, 1, 1));
                validation.IgnoreBlanks = true;
                validation.ErrorTitle = "Date";
                validation.ErrorMessage = "Enter a date in M/DD/YYYY format.";

                return;
            }

            // Multi-value columns stay free text: Excel list validation cannot accept a
            // comma separated combination of its own options.
            if (col.ValueKind != BulkUploadValueKind.ControlledVocab
                && col.ValueKind != BulkUploadValueKind.SeriesRef
                && col.ValueKind != BulkUploadValueKind.DistributorRef)
            {
                return;
            }

            var labelCount = options.SuggestionsFor(col.Key).Count();

            if (labelCount == 0)
            {
                return;
            }

            var lookupColumn = lookupSheetColumnFor(lookupSheet, col.Key);

            if (lookupColumn == 0)
            {
                return;
            }

            var source = lookupSheet.Range(2, lookupColumn, labelCount + 1, lookupColumn);

            var listValidation = dataRange.CreateDataValidation();
            listValidation.List(source, true);
            listValidation.IgnoreBlanks = true;

            // Where the dropdown is only the commonly used slice of a vocabulary, typing one of
            // the other values has to stay possible: Excel warns rather than refusing, and the
            // upload accepts anything the vocabulary actually holds.
            if (spec.CuratedVocabularies != null && spec.CuratedVocabularies.ContainsKey(col.Key))
            {
                listValidation.ErrorStyle = XLErrorStyle.Warning;
                listValidation.ErrorTitle = col.Header;
                listValidation.ErrorMessage = "This is not one of the most commonly used options. "
                    + "Keep it if the value already exists in Risetime, otherwise pick from the list.";
            }
        }

        private int lookupSheetColumnFor(IXLWorksheet lookupSheet, string header)
        {
            var lastColumn = lookupSheet.LastColumnUsed();

            if (lastColumn == null)
            {
                return 0;
            }

            for (var column = 1; column <= lastColumn.ColumnNumber(); column++)
            {
                if (string.Equals(lookupSheet.Cell(1, column).GetString(), header, StringComparison.OrdinalIgnoreCase))
                {
                    return column;
                }
            }

            return 0;
        }
    }
}
