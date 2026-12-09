using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.IO;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        // Creates Video Segments, or Collections with their first Distribution and Version,
        // from a filled-in asset spreadsheet.
        //
        // The whole file is validated before anything is written: if any row fails, nothing is
        // committed and every problem is reported at once, so a producer fixes one workbook and
        // re-uploads rather than discovering errors a row at a time. Records are built through
        // the same _upsertDataObjectInternal/_upsertCollection pipeline the single-record screens
        // use, so item numbers, SAM IDs and composite identities are generated exactly as they
        // are everywhere else instead of being reimplemented here.
        public bool TryBulkUpload(BulkUploadKind kind, byte[] workbookBytes, string username, out BulkUploadResult result, out Exception exception)
        {
            result = new BulkUploadResult();
            exception = null;

            var spec = BulkUploadSpec.For(kind);

            _bulkUploadObjectTypes = null;

            try
            {
                using (var conn = CreateConnection())
                {
                    conn.Open();

                    using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                    {
                        try
                        {
                            var options = loadBulkUploadOptions(conn, transaction, spec);

                            var rows = readBulkUploadRows(spec, workbookBytes, result);

                            result.RowsRead = rows.Count;

                            if (!rows.Any() && !result.HasErrors)
                            {
                                result.Errors.Add(new BulkUploadError(0, null, null,
                                    string.Format("No data rows found. Enter records on the '{0}' tab starting at row {1}.", spec.MetadataSheetName, BulkUploadSpec.FirstDataRow)));
                            }

                            var resolved = new List<BulkUploadRowData>();

                            foreach (var row in rows)
                            {
                                var data = resolveBulkUploadRow(conn, transaction, spec, options, row, result.Errors);

                                if (data != null)
                                {
                                    resolved.Add(data);
                                }
                            }

                            if (kind == BulkUploadKind.Collection)
                            {
                                validateBulkUploadEpisodeNumbers(conn, transaction, resolved, result.Errors);
                            }

                            if (result.HasErrors)
                            {
                                // Nothing was written; the transaction is rolled back so a partially
                                // built graph can never survive a rejected file.
                                transaction.Rollback();

                                result.Committed = false;

                                return true;
                            }

                            ensureBulkUploadSeasons(conn, transaction, resolved, username, result);

                            foreach (var data in resolved)
                            {
                                if (kind == BulkUploadKind.Segment)
                                {
                                    createBulkSegment(conn, transaction, data, username, result);
                                }
                                else
                                {
                                    createBulkCollection(conn, transaction, data, username, result);
                                }
                            }

                            transaction.Commit();

                            result.Committed = true;

                            return true;
                        }
                        catch (Exception)
                        {
                            transaction.Rollback();

                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                exception = ex;
                result.Committed = false;

                return false;
            }
        }

        internal class BulkUploadRawRow
        {
            public int RowNumber { get; set; }
            public Dictionary<string, string> Cells { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        internal class BulkParticipantEntry
        {
            public Guid Participant { get; set; }
            public string QualifierFieldKey { get; set; }
            public string QualifierValue { get; set; }

            // The text the producer typed after the "/", kept so it can be matched against the
            // function on the participant's contract.
            public string QualifierLabel { get; set; }
        }

        internal class BulkUploadRowData
        {
            public int RowNumber { get; set; }

            // target -> (FieldTypes.key -> stored value)
            public Dictionary<BulkUploadTarget, Dictionary<string, string>> Values { get; }
                = new Dictionary<BulkUploadTarget, Dictionary<string, string>>();

            public List<BulkParticipantEntry> KeyCharacters { get; } = new List<BulkParticipantEntry>();
            public List<BulkParticipantEntry> AdditionalRoles { get; } = new List<BulkParticipantEntry>();

            public Guid SeriesId { get; set; }
            public string SeriesNumber { get; set; }
            public int Season { get; set; }
            public string EpisodeNumber { get; set; }
            public string EpisodeCollectionId { get; set; }
            public string PlatformId { get; set; }

            public Dictionary<string, string> For(BulkUploadTarget target)
            {
                Dictionary<string, string> map;

                if (!Values.TryGetValue(target, out map))
                {
                    map = new Dictionary<string, string>();
                    Values[target] = map;
                }

                return map;
            }
        }

        private List<BulkUploadRawRow> readBulkUploadRows(BulkUploadSpec spec, byte[] workbookBytes, BulkUploadResult result)
        {
            var rows = new List<BulkUploadRawRow>();

            using (var stream = new MemoryStream(workbookBytes))
            using (var workbook = new XLWorkbook(stream))
            {
                var sheet = findBulkUploadMetadataSheet(workbook, spec);

                if (sheet == null)
                {
                    result.Errors.Add(new BulkUploadError(0, null, null,
                        string.Format("Could not find a '{0}' tab in the uploaded workbook. Please upload the template downloaded from Risetime.", spec.MetadataSheetName)));

                    return rows;
                }

                // Match columns by their header text rather than by position, so a workbook that
                // has had a column moved still imports correctly.
                // A header can legitimately repeat (the collection sheet has "Language" twice),
                // so keep every column that carries it and match them up in order.
                var headerColumns = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
                var lastColumn = sheet.LastColumnUsed();
                var lastColumnNumber = lastColumn == null ? 0 : lastColumn.ColumnNumber();

                for (var column = 1; column <= lastColumnNumber; column++)
                {
                    var header = sheet.Cell(BulkUploadSpec.HeaderRow, column).GetString().Trim();

                    if (string.IsNullOrWhiteSpace(header))
                    {
                        continue;
                    }

                    if (!headerColumns.ContainsKey(header))
                    {
                        headerColumns.Add(header, new List<int>());
                    }

                    headerColumns[header].Add(column);
                }

                var missing = spec.Columns
                    .Where(e => e.ValueKind != BulkUploadValueKind.Spacer && e.ValueKind != BulkUploadValueKind.Generated)
                    .Where(e => bulkUploadColumnNumber(headerColumns, e) == 0)
                    .Select(e => e.DisplayName)
                    .ToList();

                if (missing.Any())
                {
                    result.Errors.Add(new BulkUploadError(BulkUploadSpec.HeaderRow, null, null,
                        "The workbook is missing expected columns: " + string.Join(", ", missing) + ". Please upload the template downloaded from Risetime."));

                    return rows;
                }

                var lastRow = sheet.LastRowUsed();
                var lastRowNumber = lastRow == null ? 0 : lastRow.RowNumber();

                for (var rowNumber = BulkUploadSpec.FirstDataRow; rowNumber <= lastRowNumber; rowNumber++)
                {
                    var raw = new BulkUploadRawRow { RowNumber = rowNumber };
                    var hasValue = false;

                    foreach (var col in spec.Columns)
                    {
                        if (col.ValueKind == BulkUploadValueKind.Spacer || col.ValueKind == BulkUploadValueKind.Generated)
                        {
                            continue;
                        }

                        var columnNumber = bulkUploadColumnNumber(headerColumns, col);

                        if (columnNumber == 0)
                        {
                            continue;
                        }

                        var value = readBulkUploadCell(sheet.Cell(rowNumber, columnNumber), col);

                        raw.Cells[col.Key] = value;

                        if (!string.IsNullOrWhiteSpace(value))
                        {
                            hasValue = true;
                        }
                    }

                    // Templates ship with hundreds of pre-formatted blank rows; ignore them.
                    if (hasValue)
                    {
                        rows.Add(raw);
                    }
                }
            }

            return rows;
        }

        // Resolves a spec column to its worksheet column, honouring which occurrence of a
        // repeated header it is. Returns 0 when the workbook does not carry that column.
        private static int bulkUploadColumnNumber(Dictionary<string, List<int>> headerColumns, BulkUploadColumn column)
        {
            List<int> columns;

            if (!headerColumns.TryGetValue(column.Header, out columns) || column.Occurrence >= columns.Count)
            {
                return 0;
            }

            return columns[column.Occurrence];
        }

        private IXLWorksheet findBulkUploadMetadataSheet(XLWorkbook workbook, BulkUploadSpec spec)
        {
            // The circulated workbooks are inconsistent about trailing spaces in the tab name
            // ("METADATA " on the collection sheet), so compare trimmed.
            var byName = workbook.Worksheets.FirstOrDefault(
                e => string.Equals(e.Name.Trim(), spec.MetadataSheetName.Trim(), StringComparison.OrdinalIgnoreCase));

            if (byName != null)
            {
                return byName;
            }

            // Fall back to whichever tab carries the expected headers.
            var required = spec.Columns
                .Where(e => e.Required)
                .Select(e => e.Header)
                .ToList();

            return workbook.Worksheets.FirstOrDefault(sheet =>
            {
                var lastColumn = sheet.LastColumnUsed();

                if (lastColumn == null)
                {
                    return false;
                }

                var headers = new List<string>();

                for (var column = 1; column <= lastColumn.ColumnNumber(); column++)
                {
                    headers.Add(sheet.Cell(BulkUploadSpec.HeaderRow, column).GetString().Trim());
                }

                return required.All(e => headers.Contains(e, StringComparer.OrdinalIgnoreCase));
            });
        }

        // Excel hands back dates and durations as serial numbers, so read the typed value for
        // those columns rather than whatever happens to be displayed in the cell.
        private string readBulkUploadCell(IXLCell cell, BulkUploadColumn column)
        {
            if (cell == null || cell.IsEmpty())
            {
                return string.Empty;
            }

            if (column.ValueKind == BulkUploadValueKind.Date)
            {
                if (cell.DataType == XLDataType.DateTime)
                {
                    return cell.GetDateTime().ToString("M/d/yyyy", CultureInfo.InvariantCulture);
                }

                if (cell.DataType == XLDataType.Number)
                {
                    return DateTime.FromOADate(cell.GetDouble()).ToString("M/d/yyyy", CultureInfo.InvariantCulture);
                }

                return cell.GetString().Trim();
            }

            if (column.ValueKind == BulkUploadValueKind.ElapsedTime)
            {
                if (cell.DataType == XLDataType.TimeSpan)
                {
                    return formatBulkUploadElapsed(cell.GetTimeSpan());
                }

                if (cell.DataType == XLDataType.Number)
                {
                    // A time-only cell is a fraction of a day.
                    return formatBulkUploadElapsed(TimeSpan.FromDays(cell.GetDouble()));
                }

                if (cell.DataType == XLDataType.DateTime)
                {
                    return formatBulkUploadElapsed(cell.GetDateTime().TimeOfDay);
                }

                return cell.GetString().Trim();
            }

            return cell.GetString().Trim();
        }

        private static string formatBulkUploadElapsed(TimeSpan value)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}:{2:00}",
                (int)value.TotalHours, value.Minutes, value.Seconds);
        }

        private BulkUploadRowData resolveBulkUploadRow(DbConnection conn, DbTransaction transaction, BulkUploadSpec spec, BulkUploadOptions options, BulkUploadRawRow row, List<BulkUploadError> errors)
        {
            var data = new BulkUploadRowData { RowNumber = row.RowNumber };

            foreach (var col in spec.Columns)
            {
                if (col.ValueKind == BulkUploadValueKind.Spacer || col.ValueKind == BulkUploadValueKind.Generated)
                {
                    continue;
                }

                string raw;
                row.Cells.TryGetValue(col.Key, out raw);
                raw = (raw ?? string.Empty).Trim();

                if (string.IsNullOrWhiteSpace(raw))
                {
                    if (col.Required)
                    {
                        errors.Add(new BulkUploadError(row.RowNumber, col.DisplayName, null, "A value is required."));
                    }

                    continue;
                }

                switch (col.ValueKind)
                {
                    case BulkUploadValueKind.Text:
                        data.For(col.Target)[col.FieldKey] = raw;
                        break;

                    case BulkUploadValueKind.Integer:
                        {
                            int parsed;

                            if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                            {
                                errors.Add(new BulkUploadError(row.RowNumber, col.DisplayName, raw, "Expected a whole number."));
                                break;
                            }

                            data.For(col.Target)[col.FieldKey] = parsed.ToString(CultureInfo.InvariantCulture);

                            if (col.FieldKey == "season")
                            {
                                data.Season = parsed;
                            }

                            break;
                        }

                    case BulkUploadValueKind.YesNo:
                        {
                            var normalized = raw.ToUpperInvariant();

                            if (normalized == "YES" || normalized == "Y" || normalized == "TRUE")
                            {
                                data.For(col.Target)[col.FieldKey] = "true";
                            }
                            else if (normalized == "NO" || normalized == "N" || normalized == "FALSE")
                            {
                                data.For(col.Target)[col.FieldKey] = "false";
                            }
                            else
                            {
                                errors.Add(new BulkUploadError(row.RowNumber, col.DisplayName, raw, "Expected YES or NO."));
                            }

                            break;
                        }

                    case BulkUploadValueKind.ElapsedTime:
                        {
                            TimeSpan parsed;

                            if (raw.Contains(":") && TimeSpan.TryParse(raw, CultureInfo.InvariantCulture, out parsed))
                            {
                                data.For(col.Target)[col.FieldKey] = formatBulkUploadElapsed(parsed);
                            }
                            else
                            {
                                errors.Add(new BulkUploadError(row.RowNumber, col.DisplayName, raw, "Expected an elapsed time in 00:00:00 format."));
                            }

                            break;
                        }

                    case BulkUploadValueKind.Date:
                        {
                            DateTime parsed;

                            if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                            {
                                // Date fields are stored the way the date picker writes them:
                                // a JSON array of M/D/YYYY strings.
                                data.For(col.Target)[col.FieldKey] =
                                    "[\"" + parsed.ToString("M/d/yyyy", CultureInfo.InvariantCulture) + "\"]";
                            }
                            else
                            {
                                errors.Add(new BulkUploadError(row.RowNumber, col.DisplayName, raw, "Expected a date in M/DD/YYYY format."));
                            }

                            break;
                        }

                    case BulkUploadValueKind.ControlledVocab:
                        {
                            var resolvedValue = resolveBulkUploadOption(options, col.Key, raw);

                            if (resolvedValue == null)
                            {
                                errors.Add(new BulkUploadError(row.RowNumber, col.DisplayName, raw,
                                    "Not a recognised value. Choose one of the options in the dropdown, or ask a Risetime admin to add it."));

                                break;
                            }

                            data.For(col.Target)[col.FieldKey] = resolvedValue;

                            if (col.FieldKey == "platform")
                            {
                                data.PlatformId = resolvedValue;
                            }

                            break;
                        }

                    case BulkUploadValueKind.ControlledVocabList:
                        {
                            var ids = new List<string>();
                            var unknown = new List<string>();

                            foreach (var part in raw.Split(new[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
                            {
                                var label = part.Trim();

                                if (string.IsNullOrWhiteSpace(label))
                                {
                                    continue;
                                }

                                var resolvedValue = resolveBulkUploadOption(options, col.Key, label);

                                if (resolvedValue == null)
                                {
                                    unknown.Add(label);
                                }
                                else if (!ids.Contains(resolvedValue))
                                {
                                    ids.Add(resolvedValue);
                                }
                            }

                            if (unknown.Any())
                            {
                                errors.Add(new BulkUploadError(row.RowNumber, col.DisplayName, string.Join(", ", unknown),
                                    "Not recognised. Separate multiple values with commas and use the values offered in the template."));

                                break;
                            }

                            if (ids.Any())
                            {
                                data.For(col.Target)[col.FieldKey] = "[" + string.Join(",", ids) + "]";
                            }

                            break;
                        }

                    case BulkUploadValueKind.SeriesRef:
                        {
                            Guid seriesId;

                            if (!options.Series.TryGetValue(normalizeBulkUploadName(raw), out seriesId))
                            {
                                errors.Add(new BulkUploadError(row.RowNumber, col.DisplayName, raw,
                                    "Series not found in Risetime. It must be created by a Risetime admin before assets can be uploaded against it."));

                                break;
                            }

                            data.SeriesId = seriesId;
                            data.For(col.Target)[col.FieldKey] = seriesId.ToString("D");

                            break;
                        }

                    case BulkUploadValueKind.DistributorRef:
                        {
                            var resolvedValue = resolveBulkUploadOption(options, col.Key, raw);

                            if (resolvedValue == null)
                            {
                                errors.Add(new BulkUploadError(row.RowNumber, col.DisplayName, raw, "Distributor not found in Risetime."));

                                break;
                            }

                            data.For(col.Target)[col.FieldKey] = resolvedValue;

                            break;
                        }

                    case BulkUploadValueKind.Participants:
                        {
                            var entries = col.Target == BulkUploadTarget.RoleKeyCharacters ? data.KeyCharacters : data.AdditionalRoles;

                            resolveBulkUploadParticipants(options, col, raw, row.RowNumber, entries, errors);

                            break;
                        }
                }
            }

            if (spec.Kind == BulkUploadKind.Collection)
            {
                string episodeNumber;

                if (data.For(BulkUploadTarget.Episode).TryGetValue("showNumber", out episodeNumber))
                {
                    data.EpisodeNumber = episodeNumber;
                }
            }

            if (data.SeriesId != Guid.Empty)
            {
                data.SeriesNumber = getBulkUploadSeriesNumber(conn, transaction, data.SeriesId);

                if (string.IsNullOrWhiteSpace(data.SeriesNumber))
                {
                    errors.Add(new BulkUploadError(row.RowNumber, "Series", null, "The selected series has no series number assigned in Risetime."));
                }
            }

            // A row that produced errors is still returned so later cross-row checks (duplicate
            // episode numbers, for instance) can report everything in one pass.
            return data;
        }

        private static string resolveBulkUploadOption(BulkUploadOptions options, string header, string label)
        {
            Dictionary<string, string> map;

            if (!options.ByColumn.TryGetValue(header, out map))
            {
                return null;
            }

            var key = normalizeBulkUploadName(label);
            string value;

            return map.TryGetValue(key, out value) ? value : null;
        }

        // Characters and roles are both Roles table entries and are stored in the same field; the
        // column decides which half of the table a qualifier is allowed to come from.
        private static Dictionary<string, string> bulkUploadQualifierVocabulary(BulkUploadOptions options, BulkUploadQualifier qualifier)
        {
            switch (qualifier)
            {
                case BulkUploadQualifier.Role: return options.Roles;
                case BulkUploadQualifier.Function: return options.Functions;
                default: return options.Characters;
            }
        }

        private static string bulkUploadQualifierName(BulkUploadQualifier qualifier)
        {
            switch (qualifier)
            {
                case BulkUploadQualifier.Role: return "role";
                case BulkUploadQualifier.Function: return "function";
                default: return "character";
            }
        }

        private void resolveBulkUploadParticipants(BulkUploadOptions options, BulkUploadColumn col, string raw, int rowNumber, List<BulkParticipantEntry> entries, List<BulkUploadError> errors)
        {
            // One entry per line: "NAME / Character" or "NAME / Role".
            foreach (var line in raw.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var entry = line.Trim();

                if (string.IsNullOrWhiteSpace(entry))
                {
                    continue;
                }

                var separator = entry.IndexOf('/');
                var name = normalizeBulkUploadName(separator >= 0 ? entry.Substring(0, separator) : entry);
                var qualifier = separator >= 0 ? entry.Substring(separator + 1).Trim() : string.Empty;

                Guid participantId;

                if (!options.Participants.TryGetValue(name, out participantId))
                {
                    errors.Add(new BulkUploadError(rowNumber, col.DisplayName, name,
                        "No matching talent record in Risetime. Add the participant first, or correct the spelling. Expected format is NAME / Character."));

                    continue;
                }

                string qualifierValue = null;

                if (!string.IsNullOrWhiteSpace(qualifier))
                {
                    var vocabulary = bulkUploadQualifierVocabulary(options, col.Qualifier);

                    if (!vocabulary.TryGetValue(normalizeBulkUploadName(qualifier), out qualifierValue))
                    {
                        errors.Add(new BulkUploadError(rowNumber, col.DisplayName, qualifier,
                            string.Format("Not a recognised {0}.", bulkUploadQualifierName(col.Qualifier))));

                        continue;
                    }
                }

                entries.Add(new BulkParticipantEntry
                {
                    Participant = participantId,
                    QualifierFieldKey = col.ParticipantQualifierFieldKey,
                    QualifierValue = qualifierValue,
                    QualifierLabel = normalizeBulkUploadName(qualifier)
                });
            }
        }

        private string getBulkUploadSeriesNumber(DbConnection conn, DbTransaction transaction, Guid seriesId)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = TableFields.Format(string.Format(@"
                    SELECT `value`
                    FROM Fields
                    WHERE FieldTypeid = UNHEX('<%Series.Id.MySql%>')
                      AND DataObjectid = UNHEX('{0}')
                    LIMIT 1;
                ", getGuidForMySql(seriesId)));

                using (var result = cmd.ExecuteReader())
                {
                    if (result.Read() && !result.IsDBNull(0))
                    {
                        return result.GetStringLoose(0);
                    }
                }
            }

            return null;
        }

        // Episode numbers must be unique within a series and season. Check the workbook against
        // itself as well as against what is already in Risetime.
        private void validateBulkUploadEpisodeNumbers(DbConnection conn, DbTransaction transaction, List<BulkUploadRowData> rows, List<BulkUploadError> errors)
        {
            var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (var row in rows)
            {
                if (row.SeriesId == Guid.Empty || string.IsNullOrWhiteSpace(row.SeriesNumber) || string.IsNullOrWhiteSpace(row.EpisodeNumber))
                {
                    continue;
                }

                row.EpisodeCollectionId = string.Format("{0}{1:0000}{2}",
                    row.SeriesNumber, row.Season, formatBulkUploadEpisodeNumber(row.EpisodeNumber));

                int firstRow;

                if (seen.TryGetValue(row.EpisodeCollectionId, out firstRow))
                {
                    errors.Add(new BulkUploadError(row.RowNumber, "Episode Number", row.EpisodeNumber,
                        string.Format("Duplicate of row {0}: the same series, season and episode number appears twice in this workbook.", firstRow)));

                    continue;
                }

                seen.Add(row.EpisodeCollectionId, row.RowNumber);

                if (bulkUploadEpisodeExists(conn, transaction, row.EpisodeCollectionId))
                {
                    errors.Add(new BulkUploadError(row.RowNumber, "Episode Number", row.EpisodeNumber,
                        "A collection already exists in Risetime for this series, season and episode number."));
                }
            }
        }

        private static string formatBulkUploadEpisodeNumber(string episodeNumber)
        {
            int parsed;

            return int.TryParse(episodeNumber, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)
                ? parsed.ToString("0000", CultureInfo.InvariantCulture)
                : episodeNumber;
        }

        private bool bulkUploadEpisodeExists(DbConnection conn, DbTransaction transaction, string episodeCollectionId)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = TableFields.Format(@"
                    SELECT 1
                    FROM Fields
                    WHERE FieldTypeid = UNHEX('<%Episode.EpisodeCollectionId.MySql%>')
                      AND `value` = @episodeCollectionId
                    LIMIT 1;
                ");

                var parameter = cmd.CreateParameter();
                parameter.ParameterName = "@episodeCollectionId";
                parameter.Value = episodeCollectionId;
                cmd.Parameters.Add(parameter);

                using (var result = cmd.ExecuteReader())
                {
                    return result.Read();
                }
            }
        }

        private void setBulkUploadFields(DataObject dataObject, Dictionary<string, string> values)
        {
            if (values == null)
            {
                return;
            }

            foreach (var entry in values)
            {
                var field = dataObject.fields.FirstOrDefault(e => e.FieldType != null && e.FieldType.key == entry.Key);

                if (field != null)
                {
                    field.value = entry.Value;
                }
            }
        }

        private void setBulkUploadField(DataObject dataObject, string key, string value)
        {
            var field = dataObject.fields.FirstOrDefault(e => e.FieldType != null && e.FieldType.key == key);

            if (field != null)
            {
                field.value = value;
            }
        }

        private string getBulkUploadFieldValue(DataObject dataObject, string key)
        {
            var field = dataObject.fields.FirstOrDefault(e => e.FieldType != null && e.FieldType.key == key);

            return field == null ? null : field.value;
        }

        // Object type definitions are schema, not data, so they are read once per upload rather
        // than once per record. This matters more than it looks: building a DataObject populates
        // every option-set field's choices, and that lookup is only cached on the FieldType
        // instance, so a fresh read per row would issue thousands of queries for a large workbook
        // while a Serializable transaction is held open.
        private Dictionary<Guid, ObjectType> _bulkUploadObjectTypes;

        private DataObject newBulkUploadDataObject(DbConnection conn, DbTransaction transaction, Guid templateId, Guid? id = null)
        {
            if (_bulkUploadObjectTypes == null)
            {
                _bulkUploadObjectTypes = new Dictionary<Guid, ObjectType>();
            }

            ObjectType objectType;

            if (!_bulkUploadObjectTypes.TryGetValue(templateId, out objectType))
            {
                objectType = _getObjectType(conn, transaction, templateId);

                if (objectType == null)
                {
                    throw new Exception("Unknown data type: " + templateId.ToString("D"));
                }

                if (objectType.collectionChildType != Guid.Empty)
                {
                    throw new Exception("Expected a record type but found a collection type: " + templateId.ToString("D"));
                }

                _bulkUploadObjectTypes[templateId] = objectType;
            }

            // Start from a fully populated empty record so every field type for the object gets
            // a row, matching what the single-record create screens produce.
            var created = new DataObject(this, objectType);

            if (id.HasValue)
            {
                created.id = id.Value;
            }

            return created;
        }

        private void upsertBulkUploadDataObject(DbConnection conn, DbTransaction transaction, DataObject dataObject, string username)
        {
            var upserted = _upsertDataObjectInternal(conn, transaction, dataObject, username);

            _upsertDataObject(conn, transaction, upserted, username);
        }

        private void upsertBulkUploadCollection(DbConnection conn, DbTransaction transaction, Collection collection, string username)
        {
            Guid? segmentContainerForModifiedId;

            _upsertCollectionInternal(conn, transaction, collection, username, out segmentContainerForModifiedId);
            _upsertCollection(conn, transaction, collection, username, segmentContainerForModifiedId);
        }

        private static string bulkUploadCollectionReference(Guid collectionId)
        {
            return Collection.PublicSilo.ToString("D") + "_" + collectionId.ToString("D");
        }

        // A producer can legitimately be the first person to bring a season into Risetime, so any
        // series/season a row names that the series does not carry yet is created here. This runs
        // inside the upload's transaction, after validation, so a rejected file leaves no seasons
        // behind. Only the season number is set: generating episodes and distributions for a
        // season is the Series screen's job, and the workbook is creating those records itself.
        private void ensureBulkUploadSeasons(DbConnection conn, DbTransaction transaction, List<BulkUploadRowData> rows, string username, BulkUploadResult result)
        {
            var bySeries = rows
                .Where(e => e.SeriesId != Guid.Empty && e.Season > 0)
                .GroupBy(e => e.SeriesId);

            foreach (var series in bySeries)
            {
                var wanted = series.Select(e => e.Season).Distinct().OrderBy(e => e).ToList();
                var collectionId = getBulkUploadSeasonsCollection(conn, transaction, series.Key, username);
                var existing = getBulkUploadSeasonNumbers(conn, transaction, collectionId);
                var missing = wanted.Where(e => !existing.Contains(e)).ToList();

                if (!missing.Any())
                {
                    continue;
                }

                var seasons = new List<DataObject>();

                foreach (var number in missing)
                {
                    var season = newBulkUploadDataObject(conn, transaction, TableFields.Season.DataObjectType.Guid);

                    setBulkUploadField(season, "season", number.ToString(CultureInfo.InvariantCulture));

                    seasons.Add(season);
                }

                upsertBulkUploadCollection(conn, transaction, new Collection
                {
                    silo = Collection.PublicSilo,
                    id = collectionId,
                    fields = new List<Field>(),
                    dataObjects = seasons,
                    status = DataObjectStatus.Visible
                }, username);

                var seriesNumber = series.Select(e => e.SeriesNumber).FirstOrDefault(e => !string.IsNullOrWhiteSpace(e));

                result.SeasonsCreated += missing.Count;

                foreach (var number in missing)
                {
                    result.CreatedIdentities.Add(string.IsNullOrWhiteSpace(seriesNumber)
                        ? string.Format(CultureInfo.InvariantCulture, "Season {0} added to the series", number)
                        : string.Format(CultureInfo.InvariantCulture, "Season {0} added to series {1}", number, seriesNumber));
                }
            }
        }

        // The series' seasons live in a collection hung off its "seasons" field. A series that
        // has never had a season gets the collection created and attached, which is why the field
        // is written here rather than assumed to exist.
        private Guid getBulkUploadSeasonsCollection(DbConnection conn, DbTransaction transaction, Guid seriesId, string username)
        {
            var fieldExists = false;
            string reference = null;

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = string.Format(@"
                    SELECT f.`value`
                    FROM Fields f
                    WHERE f.DataObjectid = UNHEX('{0}') AND f.FieldTypeid = UNHEX('{1}');
                ", getGuidForMySql(seriesId), TableFields.Series.Seasons.MySql);

                using (var read = cmd.ExecuteReader())
                {
                    if (read.Read())
                    {
                        fieldExists = true;
                        reference = read.IsDBNull(0) ? null : read.GetStringLoose(0);
                    }
                }
            }

            Guid collectionId;

            // Collection fields hold a "silo_id" reference.
            if (!string.IsNullOrWhiteSpace(reference)
                && Guid.TryParse(reference.Substring(reference.LastIndexOf('_') + 1), out collectionId)
                && collectionId != Guid.Empty)
            {
                return collectionId;
            }

            collectionId = Guid.NewGuid();

            var value = bulkUploadCollectionReference(collectionId);
            var query = fieldExists
                ? string.Format(@"
                    UPDATE Fields
                    SET `value` = '{2}'
                    WHERE DataObjectid = UNHEX('{0}') AND FieldTypeid = UNHEX('{1}');
                  ", getGuidForMySql(seriesId), TableFields.Series.Seasons.MySql, value)
                : string.Format(@"
                    INSERT INTO Fields ( `FieldTypeid`, `DataObjectid`, `id`, `value` )
                    VALUES ( UNHEX('{1}'), UNHEX('{0}'), UNHEX('{3}'), '{2}' );
                  ", getGuidForMySql(seriesId), TableFields.Series.Seasons.MySql, value, getGuidForMySql(Guid.NewGuid()));

            query += string.Format(@"
                UPDATE DataObjects
                SET Modified = utc_timestamp(), ModifiedBy = '{1}'
                WHERE id = UNHEX('{0}');
              ", getGuidForMySql(seriesId), username == null ? string.Empty : username.Replace("'", "''"));

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = query;

                cmd.ExecuteNonQuery();
            }

            return collectionId;
        }

        private HashSet<int> getBulkUploadSeasonNumbers(DbConnection conn, DbTransaction transaction, Guid collectionId)
        {
            var numbers = new HashSet<int>();

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = string.Format(@"
                    SELECT f.`value`
                    FROM DataObjects d
                    INNER JOIN Fields f
                        ON f.DataObjectid = d.id
                        AND f.FieldTypeid = UNHEX('{0}')
                    WHERE d.Collectionid = UNHEX('{1}')
                      AND d.templateId = UNHEX('{2}')
                      AND d.`status` = 1;
                ", TableFields.Season.SeasonId.MySql, getGuidForMySql(collectionId), TableFields.Season.DataObjectType.MySql);

                using (var read = cmd.ExecuteReader())
                {
                    while (read.Read())
                    {
                        int number;

                        if (!read.IsDBNull(0) && int.TryParse(read.GetStringLoose(0), NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                        {
                            numbers.Add(number);
                        }
                    }
                }
            }

            return numbers;
        }

        private void createBulkSegment(DbConnection conn, DbTransaction transaction, BulkUploadRowData data, string username, BulkUploadResult result)
        {
            var segment = newBulkUploadDataObject(conn, transaction, TableFields.Segment.DataObjectType.Guid);

            setBulkUploadFields(segment, data.Values.ContainsKey(BulkUploadTarget.Segment) ? data.Values[BulkUploadTarget.Segment] : null);

            var goalValues = data.Values.ContainsKey(BulkUploadTarget.Goal) ? data.Values[BulkUploadTarget.Goal] : null;

            if (goalValues != null && goalValues.Any())
            {
                var goal = newBulkUploadDataObject(conn, transaction, TableFields.Goal.DataObjectType.Guid);

                setBulkUploadFields(goal, goalValues);
                upsertBulkUploadDataObject(conn, transaction, goal, username);

                setBulkUploadField(segment, "goals", goal.id.ToString("D"));
            }

            if (data.KeyCharacters.Any() || data.AdditionalRoles.Any())
            {
                var role = newBulkUploadDataObject(conn, transaction, TableFields.Role.DataObjectType.Guid);

                if (data.KeyCharacters.Any())
                {
                    var keyCharacterCollectionId = createBulkParticipantCollection(conn, transaction, data, data.KeyCharacters, username);

                    setBulkUploadField(role, "keyCharacters", bulkUploadCollectionReference(keyCharacterCollectionId));
                }

                if (data.AdditionalRoles.Any())
                {
                    var additionalCollectionId = createBulkParticipantCollection(conn, transaction, data, data.AdditionalRoles, username);

                    setBulkUploadField(role, "roles", bulkUploadCollectionReference(additionalCollectionId));
                }

                upsertBulkUploadDataObject(conn, transaction, role, username);

                setBulkUploadField(segment, "roles", role.id.ToString("D"));
            }

            upsertBulkUploadDataObject(conn, transaction, segment, username);

            result.SegmentsCreated++;

            var samId = getBulkUploadFieldValue(segment, "samId");

            result.CreatedIdentities.Add(string.IsNullOrWhiteSpace(samId)
                ? getBulkUploadFieldValue(segment, "title")
                : samId + " - " + getBulkUploadFieldValue(segment, "title"));
        }

        private Guid createBulkParticipantCollection(DbConnection conn, DbTransaction transaction, BulkUploadRowData data, List<BulkParticipantEntry> entries, string username)
        {
            var collectionId = Guid.NewGuid();
            var dataObjects = new List<DataObject>();

            foreach (var entry in entries)
            {
                var container = newBulkUploadDataObject(conn, transaction, TableFields.ParticipantContainer.DataObjectType.Guid);

                setBulkUploadField(container, "participant", entry.Participant.ToString("D"));

                if (!string.IsNullOrWhiteSpace(entry.QualifierValue))
                {
                    setBulkUploadField(container, entry.QualifierFieldKey, entry.QualifierValue);
                }

                applyBulkUploadParticipantControls(conn, transaction, data, entry, container);

                dataObjects.Add(container);
            }

            var collection = new Collection
            {
                silo = Collection.PublicSilo,
                id = collectionId,
                fields = new List<Field>(),
                dataObjects = dataObjects,
                status = DataObjectStatus.Visible
            };

            upsertBulkUploadCollection(conn, transaction, collection, username);

            return collectionId;
        }

        // Fills in what the Segment screen would have offered for this participant: the same
        // contract-derived function/guild/rate/perf tree the Add Participant control uses. Only
        // an unambiguous answer is written - a single candidate at that level, or, for the
        // function, the one whose name matches the role the producer typed ("WRITER" / WRITER).
        // Anything still ambiguous is left for someone to finish on the Segment screen.
        private void applyBulkUploadParticipantControls(DbConnection conn, DbTransaction transaction, BulkUploadRowData data, BulkParticipantEntry entry, DataObject container)
        {
            if (data.SeriesId == Guid.Empty || data.Season <= 0)
            {
                return;
            }

            var participantId = getBulkUploadParticipantId(conn, transaction, entry.Participant);

            if (participantId <= 0)
            {
                return;
            }

            var controls = getFunctionParticipantControls(
                conn, transaction, participantId, data.SeriesId.ToString("D"), data.Season, true, ContractType.VideoParticipant);

            setBulkUploadField(container, "hasContract", controls.Any() ? "true" : "false");

            if (!controls.Any())
            {
                return;
            }

            var function = chooseBulkUploadFunction(controls, entry.QualifierLabel);

            if (function == null)
            {
                return;
            }

            setBulkUploadField(container, "function", function.function.ToString(CultureInfo.InvariantCulture));

            var contractId = getBulkUploadContractId(conn, transaction, entry.Participant, data.SeriesId, data.Season, function.function);

            if (contractId != Guid.Empty)
            {
                setBulkUploadField(container, "contract", contractId.ToString("D"));
            }

            if (function.guilds == null || function.guilds.Count != 1)
            {
                return;
            }

            var guild = function.guilds[0];

            setBulkUploadField(container, "guild", guild.guild.ToString(CultureInfo.InvariantCulture));

            if (guild.rates == null || guild.rates.Count != 1)
            {
                return;
            }

            var rate = guild.rates[0];

            if (rate.paycode > 0)
            {
                setBulkUploadField(container, "paycode", rate.paycode.ToString(CultureInfo.InvariantCulture));
            }

            if (rate.perfs != null && rate.perfs.Count == 1)
            {
                setBulkUploadField(container, "performanceClass", rate.perfs[0].perf.ToString(CultureInfo.InvariantCulture));
            }
        }

        // One contract is unambiguous on its own. Several are only unambiguous when the role the
        // producer typed names one of them - "WRITER" against the WRITER function - which is how
        // a participant contracted for more than one function on a season is resolved.
        internal static FunctionParticipantControl chooseBulkUploadFunction(List<FunctionParticipantControl> controls, string label)
        {
            if (controls == null || !controls.Any())
            {
                return null;
            }

            if (controls.Count == 1)
            {
                return controls[0];
            }

            if (string.IsNullOrWhiteSpace(label))
            {
                return null;
            }

            var named = controls
                .Where(e => string.Equals(normalizeBulkUploadName(e.name), normalizeBulkUploadName(label), StringComparison.OrdinalIgnoreCase))
                .ToList();

            return named.Count == 1 ? named[0] : null;
        }

        private Dictionary<Guid, int> _bulkUploadParticipantIds;

        // The control tree is keyed by the participant's numeric id, while the workbook resolves
        // names to participant records, so the two are bridged once per participant per upload.
        private int getBulkUploadParticipantId(DbConnection conn, DbTransaction transaction, Guid participant)
        {
            if (_bulkUploadParticipantIds == null)
            {
                _bulkUploadParticipantIds = new Dictionary<Guid, int>();
            }

            int participantId;

            if (_bulkUploadParticipantIds.TryGetValue(participant, out participantId))
            {
                return participantId;
            }

            participantId = 0;

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = string.Format(@"
                    SELECT f.`value`
                    FROM Fields f
                    WHERE f.DataObjectid = UNHEX('{0}') AND f.FieldTypeid = UNHEX('{1}');
                ", getGuidForMySql(participant), TableFields.Participant.Id.MySql);

                using (var read = cmd.ExecuteReader())
                {
                    if (read.Read() && !read.IsDBNull(0))
                    {
                        int.TryParse(read.GetValue(0).ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out participantId);
                    }
                }
            }

            _bulkUploadParticipantIds[participant] = participantId;

            return participantId;
        }

        // The contract behind the chosen function, so the container points at the same record the
        // Segment screen would have linked. Left unset unless exactly one contract matches.
        private Guid getBulkUploadContractId(DbConnection conn, DbTransaction transaction, Guid participant, Guid seriesId, int season, int function)
        {
            var contractId = Guid.Empty;

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = string.Format(@"
                    SELECT HEX(contracts.id) AS `id`
                    FROM Fields fProfile
                    INNER JOIN Fields fContracts
                        ON fContracts.DataObjectid = fProfile.DataObjectid
                        AND fContracts.FieldTypeid = UNHEX('{1}')
                    INNER JOIN DataObjects contracts
                        ON fContracts.`value` = contracts.collection
                        AND contracts.`status` = 1
                    INNER JOIN Fields fSeries
                        ON fSeries.DataObjectid = contracts.id
                        AND fSeries.FieldTypeid = UNHEX('{2}')
                        AND fSeries.`value` = '{3}'
                    INNER JOIN Fields fSeason
                        ON fSeason.DataObjectid = contracts.id
                        AND fSeason.FieldTypeid = UNHEX('{4}')
                        AND fSeason.`value` = '{5}'
                    INNER JOIN Fields fFunction
                        ON fFunction.DataObjectid = contracts.id
                        AND fFunction.FieldTypeid = UNHEX('{6}')
                        AND fFunction.`value` = '{7}'
                    WHERE fProfile.FieldTypeid = UNHEX('{0}')
                      AND fProfile.`value` = '{8}'
                    GROUP BY contracts.id;
                ",
                TableFields.Talent.Profile.MySql,
                TableFields.Talent.Contracts.MySql,
                TableFields.Contract.Series.MySql,
                seriesId.ToString("D"),
                TableFields.Contract.Season.MySql,
                season.ToString(CultureInfo.InvariantCulture),
                TableFields.Contract.Function.MySql,
                function.ToString(CultureInfo.InvariantCulture),
                participant.ToString("D"));

                using (var read = cmd.ExecuteReader())
                {
                    if (read.Read() && !read.IsDBNull(0))
                    {
                        contractId = getDotNetGuidFromMySqlGuid(read.GetStringLoose(0));

                        // More than one contract for the same function: nothing to point at.
                        if (read.Read())
                        {
                            contractId = Guid.Empty;
                        }
                    }
                }
            }

            return contractId;
        }

        private void createBulkCollection(DbConnection conn, DbTransaction transaction, BulkUploadRowData data, string username, BulkUploadResult result)
        {
            // The episode id is needed by the version record, so allocate it up front.
            var episodeId = Guid.NewGuid();
            var episodeNumber = formatBulkUploadEpisodeNumber(data.EpisodeNumber);
            const int versionNumber = 1;

            var platformId = string.IsNullOrWhiteSpace(data.PlatformId) ? "0" : data.PlatformId;

            int platformNumber;
            int.TryParse(platformId, NumberStyles.Integer, CultureInfo.InvariantCulture, out platformNumber);

            var samId = string.Format(CultureInfo.InvariantCulture, "{0}{1:0000}{2}{3:000}D{4:000}",
                data.SeriesNumber, data.Season, episodeNumber, platformNumber, versionNumber);

            // Distribution
            var distribution = newBulkUploadDataObject(conn, transaction, TableFields.Distribution.DataObjectType.Guid);
            var distributionCollectionId = Guid.NewGuid();

            setBulkUploadFields(distribution, data.Values.ContainsKey(BulkUploadTarget.Distribution) ? data.Values[BulkUploadTarget.Distribution] : null);

            setBulkUploadField(distribution, "id", getNextBulkUploadDistributionIdentity(conn, transaction));
            setBulkUploadField(distribution, "status", "1");  // New Order
            setBulkUploadField(distribution, "orderDate", DateTime.UtcNow.ToString("M/d/yyyy", CultureInfo.InvariantCulture));
            setBulkUploadField(distribution, "series", data.SeriesNumber);
            setBulkUploadField(distribution, "season", data.Season.ToString(CultureInfo.InvariantCulture));
            setBulkUploadField(distribution, "episodeNumber", episodeNumber);
            setBulkUploadField(distribution, "samId", samId);

            var distributionCollection = new Collection
            {
                silo = Collection.PublicSilo,
                id = distributionCollectionId,
                fields = new List<Field>(),
                dataObjects = new List<DataObject> { distribution },
                status = DataObjectStatus.Visible
            };

            upsertBulkUploadCollection(conn, transaction, distributionCollection, username);

            // Version
            var version = newBulkUploadDataObject(conn, transaction, TableFields.Version.DataObjectType.Guid);
            var versionCollectionId = Guid.NewGuid();

            setBulkUploadFields(version, data.Values.ContainsKey(BulkUploadTarget.Version) ? data.Values[BulkUploadTarget.Version] : null);

            setBulkUploadField(version, "versionId", versionNumber.ToString(CultureInfo.InvariantCulture));
            setBulkUploadField(version, "versionType", "1");
            setBulkUploadField(version, "versionStatus", "3");   // New
            setBulkUploadField(version, "collectionID", episodeId.ToString("D"));
            setBulkUploadField(version, "distribution", distribution.id.ToString("D"));
            setBulkUploadField(version, "samID", samId);
            setBulkUploadField(version, "neglectForSeason", "true");

            // The version carries the distributor and platform chosen for the first distribution.
            var distributionValues = data.Values.ContainsKey(BulkUploadTarget.Distribution) ? data.Values[BulkUploadTarget.Distribution] : null;

            if (distributionValues != null)
            {
                string distributor;

                if (distributionValues.TryGetValue("distributor", out distributor))
                {
                    setBulkUploadField(version, "distributor", distributor);
                }

                string platform;

                if (distributionValues.TryGetValue("platform", out platform))
                {
                    setBulkUploadField(version, "platform", platform);
                }
            }

            var versionCollection = new Collection
            {
                silo = Collection.PublicSilo,
                id = versionCollectionId,
                fields = new List<Field>(),
                dataObjects = new List<DataObject> { version },
                status = DataObjectStatus.Visible
            };

            upsertBulkUploadCollection(conn, transaction, versionCollection, username);

            // Episode
            var episode = newBulkUploadDataObject(conn, transaction, TableFields.Episode.DataObjectType.Guid, episodeId);

            setBulkUploadFields(episode, data.Values.ContainsKey(BulkUploadTarget.Episode) ? data.Values[BulkUploadTarget.Episode] : null);

            setBulkUploadField(episode, "series", data.SeriesNumber);
            setBulkUploadField(episode, "collectionID", data.EpisodeCollectionId);
            setBulkUploadField(episode, "showNumber", episodeNumber);
            setBulkUploadField(episode, "prodStatus", "9");      // Pre-Production
            setBulkUploadField(episode, "productionType", platformId);
            setBulkUploadField(episode, "versions", bulkUploadCollectionReference(versionCollectionId));
            setBulkUploadField(episode, "distributions", bulkUploadCollectionReference(distributionCollectionId));
            setBulkUploadField(episode, "neglectForSeason", "true");

            upsertBulkUploadDataObject(conn, transaction, episode, username);

            result.EpisodesCreated++;
            result.DistributionsCreated++;
            result.VersionsCreated++;
            result.CreatedIdentities.Add(samId + " - " + getBulkUploadFieldValue(episode, "title"));
        }

        // Distribution ids come from a counter held on the field type itself, the same way the
        // single-distribution create paths allocate them.
        private string getNextBulkUploadDistributionIdentity(DbConnection conn, DbTransaction transaction)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = TableFields.Format(@"
                    UPDATE FieldTypes SET identity = identity + 1 WHERE id = UNHEX('<%Distribution.DistributionID.MySql%>');
                ");

                cmd.ExecuteNonQuery();
            }

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = TableFields.Format(@"
                    SELECT identity FROM FieldTypes WHERE id = UNHEX('<%Distribution.DistributionID.MySql%>');
                ");

                using (var result = cmd.ExecuteReader())
                {
                    if (result.Read() && !result.IsDBNull(0))
                    {
                        return Convert.ToString(result.GetInt32(0)).PadLeft(8, '0');
                    }
                }
            }

            throw new Exception("Unable to allocate a distribution id.");
        }
    }
}
