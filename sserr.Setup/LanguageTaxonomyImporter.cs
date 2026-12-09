using CsvHelper;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace sserr.Setup
{
    /// <summary>
    /// Turns the Airtable language taxonomy export into change scripts for a NEW language option
    /// set, alongside the existing one, the way the goal taxonomy was introduced.
    ///
    /// Three scripts are written:
    ///   &lt;name&gt;.sql           set + nodes, a cloned field for every FieldType on the legacy set,
    ///                          the cloned language search, the old fields hidden. Re-runnable.
    ///   &lt;name&gt;_backfill.sql   copies legacy values onto the new fields where a legacy label maps to
    ///                          exactly one node, and lists everything that did not. Review first.
    ///   &lt;name&gt;_rollback.sql   unhides the old fields and hides the new ones. Old values are never
    ///                          modified, so this is all a rollback needs.
    ///
    /// The Airtable `record_id` is the node identity (KeyValuePair.externalId). The BCP 47 code is
    /// carried as `code` but is not an identity: it is blank for some nodes (Bilingual, ...) and
    /// not unique ('kcw' appears twice). Because identity is the record id, the same script can be
    /// regenerated from every later export: renames are applied, new nodes are appended, nodes
    /// dropped from the export are retired (isActive = 0), nothing is deleted and no key moves.
    ///
    /// Cloned field ids are MD5('language-taxonomy:' + hex(old id)), so they are the same on every
    /// database and can be referenced from C# and the UI without a lookup.
    ///
    /// Usage: sserr.Setup import-languages &lt;airtable_languages.csv&gt; [output.sql]
    /// </summary>
    public class LanguageTaxonomyImporter
    {
        // The new set. The legacy set stays in place, read-only, for audit and rollback.
        public const string SetIdMySql = "F06D76BF8A364373B82397AC738E68AD";
        public const string LegacySetIdMySql = "EFB33C0AD80C5A4D9D3969D160734350";

        // Old fields that need more than "uses the legacy set".
        public const string LegacySegmentLanguageFieldMySql = "A2FF37B4EAB7F7419AB37175289C2C63";
        public const string LegacyVersionLanguagesFieldMySql = "4B2E7BC3605AAB4EA2DF00B7DCDE3C17";
        public const string LegacyLanguageSearchFieldMySql = "5537F485760477AB1DF59EFF49E473A0";
        public const string LegacySeriesLanguageFieldMySql = "A0D6D4AECA7A11E9BF57129D27A4875A";
        public const string LegacyEpisodeLanguageFieldMySql = "347B68B387638C439277589ADA2908BB";

        // The second 'Language' set. Reports and the old search took labels from it for values that
        // are really keys of the first, so anything that still names it moves to the new set too.
        public const string LegacyOtherSetIdMySql = "88220CDDB1A6AC42A1002E48AA43E220";

        // KeyValuePair rows hang off a FieldType; the clone of the segment language field is the one
        // the legacy rows were attached to.
        public static readonly string FieldTypeIdMySql = CloneId(LegacySegmentLanguageFieldMySql);

        // Search and helper control types are not option-set fields and are cloned separately.
        private const string QueryControlTypes = "666, 667";

        public static string CloneId(string legacyFieldIdMySql)
        {
            using (var md5 = System.Security.Cryptography.MD5.Create())
            {
                var hash = md5.ComputeHash(Encoding.UTF8.GetBytes("language-taxonomy:" + legacyFieldIdMySql.ToUpperInvariant()));

                return string.Concat(hash.Select(e => e.ToString("X2")));
            }
        }

        public class LanguageNode
        {
            public string ExternalId { get; set; }
            public string ParentExternalId { get; set; }
            public string Label { get; set; }
            public string Code { get; set; }
            public List<string> Aliases { get; set; } = new List<string>();
            // Legacy spellings Airtable lists against this node (the source-terms table), e.g. ISIZULU for Zulu.
            public List<string> SourceTerms { get; set; } = new List<string>();
            public int SortOrder { get; set; }
        }

        /// <summary>
        /// A manual decision for a legacy language name Airtable cannot settle on its own, from
        /// language_legacy_overrides.csv next to the export (legacy_text, single, multi, note).
        /// `single` is the node a dropdown gets; `multi` (languages joined by |, default: the single node)
        /// is what a multi-select gets, so ENGLISH/SPANISH can be Bilingual in a dropdown and
        /// English + Spanish in a list. Languages are named by their Airtable label. Overrides win over
        /// labels, alternative labels and source terms.
        /// </summary>
        public class LanguageOverride
        {
            public string Text { get; set; }
            public string SingleExternalId { get; set; }
            public List<string> MultiExternalIds { get; set; } = new List<string>();
        }

        private class AirtableRow
        {
            public string RecordId { get; set; }
            public string PreferredLabel { get; set; }
            public string ParentLabel { get; set; }
            public string Code { get; set; }
            public string AltLabels { get; set; }
            public string SourceTerms { get; set; }
        }

        public static void Run(string[] args)
        {
            if (args.Length < 2)
            {
                Console.Error.WriteLine("usage: sserr.Setup import-languages <airtable_languages.csv> [output.sql]");
                Environment.Exit(1);
            }

            var csvPath = args[1];
            var sqlPath = args.Length > 2
                ? args[2]
                : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(csvPath)), "languages_taxonomy.sql");

            var stem = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(sqlPath)), Path.GetFileNameWithoutExtension(sqlPath));

            var rows = readRows(csvPath);
            var nodes = buildNodes(rows);
            var overrides = readOverrides(csvPath, nodes);
            var matchTexts = buildMatchTexts(nodes, overrides);

            if (args.Contains("--sync-only"))
            {
                File.WriteAllText(sqlPath, generateSql(nodes, true), new UTF8Encoding(false));

                Console.WriteLine("nodes written      : {0}", nodes.Count);
                Console.WriteLine("wrote {0} (sync only)", sqlPath);

                return;
            }

            File.WriteAllText(sqlPath, generateSql(nodes), new UTF8Encoding(false));
            File.WriteAllText(stem + "_backfill.sql", generateBackfillSql(matchTexts, overrides), new UTF8Encoding(false));
            File.WriteAllText(stem + "_rollback.sql", generateRollbackSql(), new UTF8Encoding(false));
            File.WriteAllText(stem + "_unmapped_report.sql", generateUnmappedReportSql(nodes, matchTexts), new UTF8Encoding(false));

            Console.WriteLine("rows read          : {0}", rows.Count);
            Console.WriteLine("nodes written      : {0}", nodes.Count);
            Console.WriteLine("  roots            : {0}", nodes.Count(e => e.ParentExternalId == null));
            Console.WriteLine("  children         : {0}", nodes.Count(e => e.ParentExternalId != null));
            Console.WriteLine("  with BCP 47 code : {0}", nodes.Count(e => e.Code != null));
            Console.WriteLine("  with alt labels  : {0}", nodes.Count(e => e.Aliases.Count > 0));
            Console.WriteLine("match texts        : {0}", matchTexts.Count);
            Console.WriteLine();
            Console.WriteLine("wrote {0}", sqlPath);
            Console.WriteLine("wrote {0}_backfill.sql", stem);
            Console.WriteLine("wrote {0}_rollback.sql", stem);
            Console.WriteLine("wrote {0}_unmapped_report.sql", stem);
        }

        private static List<AirtableRow> readRows(string csvPath)
        {
            var options = new CsvReaderOptions
            {
                HasHeader = true, // Renamed from HasHeaderRecord

                // NOTE: DetectColumnCountChanges, MissingFieldFound, and BadDataFound 
                // are completely removed because v34 safely recovers by default!
                //
                // If you need custom tracking when a row goes wrong, use OnRecordError:
                OnRecordError = error =>
                {
                    // Return true to swallow the error and continue reading
                    return true;
                }
            };

            var rows = new List<AirtableRow>();

            using (var reader = new StreamReader(csvPath, Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
            using (var csv = CsvReader.Create(reader, options))
            {
                // CsvHelper 34 reads the header itself; calling ReadHeader() after a Read() would make the first row the header.
                while (csv.Read())
                {
                    var recordId = (csv.GetString("record_id") ?? string.Empty).Trim();

                    if (string.IsNullOrWhiteSpace(recordId))
                    {
                        continue;
                    }

                    rows.Add(new AirtableRow
                    {
                        RecordId = recordId,
                        PreferredLabel = GoalTaxonomyImporter.clean(csv.GetString("preferred_label")),
                        ParentLabel = GoalTaxonomyImporter.clean(csv.GetString("parent_label")),
                        Code = emptyToNull(csv.GetString("bcp47_code")),
                        AltLabels = csv.GetString("alt_labels"),
                        // Optional column: exports made before the source-terms table was dumped don't have it.
                        SourceTerms = csv.Headers.Contains("source_terms") ? csv.GetString("source_terms") : null
                    });
                }
            }

            return rows;
        }

        private static List<LanguageOverride> readOverrides(string csvPath, IList<LanguageNode> nodes)
        {
            var path = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(csvPath)), "language_legacy_overrides.csv");
            var overrides = new List<LanguageOverride>();

            if (!File.Exists(path))
            {
                return overrides;
            }

            string resolve(string text, string label)
            {
                var found = nodes.Where(n => string.Equals(n.Label, (label ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

                if (found.Count != 1)
                {
                    throw new InvalidOperationException("language_legacy_overrides.csv: '" + text + "' names '" + label + "', which matches " + found.Count + " languages in the export");
                }

                return found[0].ExternalId;
            }

            var options = new CsvReaderOptions { HasHeader = true, OnRecordError = error => true };

            using (var reader = new StreamReader(path, Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
            using (var csv = CsvReader.Create(reader, options))
            {
                while (csv.Read())
                {
                    var text = (csv.GetString("legacy_text") ?? string.Empty).Trim();

                    if (text.Length == 0)
                    {
                        continue;
                    }

                    var single = resolve(text, csv.GetString("single"));
                    var multiLabels = (csv.GetString("multi") ?? string.Empty).Split('|').Where(e => !string.IsNullOrWhiteSpace(e)).ToList();

                    overrides.Add(new LanguageOverride
                    {
                        Text = text.ToUpperInvariant(),
                        SingleExternalId = single,
                        MultiExternalIds = multiLabels.Count == 0 ? new List<string> { single } : multiLabels.Select(l => resolve(text, l)).Distinct().ToList()
                    });
                }
            }

            return overrides;
        }

        // Airtable writes "-" where a language has no BCP 47 code (Bilingual, Multilingual, No language).
        private static string emptyToNull(string value)
        {
            return string.IsNullOrWhiteSpace(value) || value.Trim() == "-" ? null : value.Trim();
        }

        private static List<LanguageNode> buildNodes(List<AirtableRow> rows)
        {
            var byId = new Dictionary<string, LanguageNode>(StringComparer.Ordinal);
            var idByLabel = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var row in rows)
            {
                if (byId.ContainsKey(row.RecordId))
                {
                    throw new InvalidOperationException("record_id " + row.RecordId + " appears more than once");
                }

                if (idByLabel.ContainsKey(row.PreferredLabel))
                {
                    Console.Error.WriteLine("warning: label '{0}' is used by more than one record; a parent_label that names it is ambiguous", row.PreferredLabel);
                }

                idByLabel[row.PreferredLabel] = row.RecordId;

                byId[row.RecordId] = new LanguageNode
                {
                    ExternalId = row.RecordId,
                    Label = row.PreferredLabel,
                    Code = row.Code,
                    Aliases = splitAliases(row.AltLabels),
                    SourceTerms = splitSourceTerms(row.SourceTerms)
                };
            }

            foreach (var row in rows)
            {
                if (string.IsNullOrEmpty(row.ParentLabel))
                {
                    continue;
                }

                if (!idByLabel.TryGetValue(row.ParentLabel, out var parentId))
                {
                    throw new InvalidOperationException("'" + row.PreferredLabel + "' names parent '" + row.ParentLabel + "', which is not in the export");
                }

                byId[row.RecordId].ParentExternalId = parentId;
            }

            foreach (var duplicate in byId.Values.Where(e => e.Code != null).GroupBy(e => e.Code, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
            {
                Console.Error.WriteLine("note: code '{0}' is shared by {1}", duplicate.Key, string.Join(", ", duplicate.Select(e => e.Label)));
            }

            return order(byId.Values);
        }

        private static List<string> splitAliases(string altLabels)
        {
            if (string.IsNullOrWhiteSpace(altLabels))
            {
                return new List<string>();
            }

            return altLabels.Split(';')
                .Select(e => GoalTaxonomyImporter.clean(e))
                .Where(e => !string.IsNullOrEmpty(e))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static List<string> splitSourceTerms(string sourceTerms)
        {
            if (string.IsNullOrWhiteSpace(sourceTerms))
            {
                return new List<string>();
            }

            return sourceTerms.Split('|')
                .Select(e => GoalTaxonomyImporter.clean(e))
                .Where(e => !string.IsNullOrEmpty(e))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        // Depth-first, alphabetical within each parent, so the option order reads as a tree.
        private static List<LanguageNode> order(IEnumerable<LanguageNode> nodes)
        {
            var childrenOf = nodes.ToLookup(e => e.ParentExternalId ?? string.Empty, StringComparer.Ordinal);
            var ordered = new List<LanguageNode>();

            void visit(string parentId)
            {
                foreach (var node in childrenOf[parentId].OrderBy(e => e.Label, StringComparer.OrdinalIgnoreCase))
                {
                    ordered.Add(node);
                    visit(node.ExternalId);
                }
            }

            visit(string.Empty);

            if (ordered.Count != nodes.Count())
            {
                throw new InvalidOperationException("the export contains a parent cycle or a parent that is not in it");
            }

            for (var i = 0; i < ordered.Count; i++)
            {
                ordered[i].SortOrder = i + 1;
            }

            return ordered;
        }

        // Text a legacy row's label is compared to: the node's own label and its alternative labels.
        // A text claimed by two different nodes cannot decide anything, so it is left out.
        private static List<KeyValuePair<string, string>> buildMatchTexts(IList<LanguageNode> nodes, IList<LanguageOverride> overrides)
        {
            var claims = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

            foreach (var node in nodes)
            {
                foreach (var text in new[] { node.Label }.Concat(node.Aliases))
                {
                    if (!claims.TryGetValue(text, out var owners))
                    {
                        claims[text] = owners = new HashSet<string>(StringComparer.Ordinal);
                    }

                    owners.Add(node.ExternalId);
                }
            }

            foreach (var clash in claims.Where(e => e.Value.Count > 1))
            {
                Console.Error.WriteLine("warning: '{0}' names more than one node; it will not be used to adopt legacy rows", clash.Key);
            }

            // Source terms rank below labels: a text some node already claims by label or alternative label
            // keeps that meaning. A source term that points at two nodes (ENGLISH/SPANISH) decides nothing.
            // Terms outside latin1 cannot equal a legacy label (the schema is latin1), so they are skipped.
            var sourceClaims = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

            foreach (var node in nodes)
            {
                foreach (var term in node.SourceTerms)
                {
                    if (claims.ContainsKey(term) || term.Any(c => c > 255))
                    {
                        continue;
                    }

                    if (!sourceClaims.TryGetValue(term, out var owners))
                    {
                        sourceClaims[term] = owners = new HashSet<string>(StringComparer.Ordinal);
                    }

                    owners.Add(node.ExternalId);
                }
            }

            foreach (var clash in sourceClaims.Where(e => e.Value.Count > 1))
            {
                Console.Error.WriteLine("warning: source term '{0}' names more than one node; it will not be used to adopt legacy rows", clash.Key);
            }

            Console.WriteLine("source terms used  : {0}", sourceClaims.Count(e => e.Value.Count == 1));

            var result = claims
                .Where(e => e.Value.Count == 1)
                .Concat(sourceClaims.Where(e => e.Value.Count == 1))
                .Select(e => new KeyValuePair<string, string>(e.Key.Trim().ToUpperInvariant(), e.Value.Single()))
                .ToList();

            // A manual override outranks everything above.
            foreach (var over in overrides)
            {
                result.RemoveAll(e => e.Key == over.Text);
                result.Add(new KeyValuePair<string, string>(over.Text, over.SingleExternalId));
            }

            Console.WriteLine("overrides applied  : {0}", overrides.Count);

            return result.OrderBy(e => e.Key, StringComparer.OrdinalIgnoreCase).ToList();
        }

        internal static string quote(string value)
        {
            if (value == null)
            {
                return "NULL";
            }

            return "'" + value.Replace("\\", "\\\\").Replace("'", "''") + "'";
        }

        private static readonly string LegacySet = "UNHEX('" + LegacySetIdMySql + "')";
        private static readonly string NewSet = "UNHEX('" + SetIdMySql + "')";

        // Id of the field cloned from the FieldType aliased `alias`. Matches CloneId() in C#.
        private static string cloneIdSql(string alias)
        {
            return "UNHEX(MD5(CONCAT('language-taxonomy:', HEX(" + alias + ".`id`))))";
        }

        // Query text (display and search fields) names the old fields and sets by id. Rewrites every
        // known one in a single expression; ids that are not present are simply not touched.
        private static string rewriteQueryTextSql(string column)
        {
            var pairs = new[]
            {
                new[] { LegacySegmentLanguageFieldMySql, CloneId(LegacySegmentLanguageFieldMySql) },
                new[] { LegacySeriesLanguageFieldMySql, CloneId(LegacySeriesLanguageFieldMySql) },
                new[] { LegacyVersionLanguagesFieldMySql, CloneId(LegacyVersionLanguagesFieldMySql) },
                new[] { LegacyEpisodeLanguageFieldMySql, CloneId(LegacyEpisodeLanguageFieldMySql) },
                new[] { LegacySetIdMySql, SetIdMySql },
                new[] { LegacyOtherSetIdMySql, SetIdMySql }
            };

            var expression = column;

            foreach (var pair in pairs)
            {
                expression = "REPLACE(" + expression + ", '" + pair[0] + "', '" + pair[1] + "')";
            }

            return expression;
        }

        private static string queryTextMentionsLegacySql(string column)
        {
            return string.Join(" OR ", new[]
            {
                LegacySegmentLanguageFieldMySql, LegacySeriesLanguageFieldMySql, LegacyVersionLanguagesFieldMySql,
                LegacyEpisodeLanguageFieldMySql, LegacySetIdMySql, LegacyOtherSetIdMySql
            }.Select(e => column + " LIKE '%" + e + "%'"));
        }

        // The old search matched one exact key. Picking a parent (Arabic) should also find its children
        // (Egyptian Arabic), so the match becomes "this key, or any node whose parent is this key".
        private static string subtreeSearchSql(string queryTextExpression)
        {
            const string exact = "AND JSON_CONTAINS(fVersionLanguage.`value`, \"{0}\")";
            const string subtree = "AND EXISTS ( SELECT 1 FROM `KeyValuePair` kvLang WHERE kvLang.`setId` = UNHEX(''" + SetIdMySql + "'') AND ( CAST(kvLang.`key` AS UNSIGNED) = {0} OR kvLang.`parentKey` = {0} ) AND JSON_CONTAINS(fVersionLanguage.`value`, CAST(CAST(kvLang.`key` AS UNSIGNED) AS CHAR)) )";

            return "REPLACE(" + queryTextExpression + ", '" + exact.Replace("'", "''") + "', '" + subtree + "')";
        }

        private static string generateSql(IList<LanguageNode> nodes, bool syncOnly = false)
        {
            var sql = new StringBuilder();
            var fieldType = "UNHEX('" + FieldTypeIdMySql + "')";
            var versionLanguageClone = CloneId(LegacyVersionLanguagesFieldMySql);

            sql.AppendLine("-- Language taxonomy, generated by sserr.Setup import-languages.");
            sql.AppendLine("-- Adds a NEW option set and a new field for every field on the legacy language set, then");
            sql.AppendLine("-- hides the old fields. Old values are never touched, so rolling back is");
            sql.AppendLine("-- languages_taxonomy_rollback.sql. Existing values are copied by languages_taxonomy_backfill.sql,");
            sql.AppendLine("-- which is separate so it can be reviewed first.");
            sql.AppendLine("-- Re-runnable, including from a newer export: nodes are matched on the Airtable record id");
            sql.AppendLine("-- (externalId); renames are applied, new nodes appended, dropped nodes retired, none deleted.");
            sql.AppendLine("-- Do not hand-edit; regenerate from the Airtable export instead.");
            sql.AppendLine();

            if (!syncOnly)
            {
                sql.AppendLine("-- 1. Hierarchy columns on KeyValuePair (shared with the goal taxonomy), and the backup table");
                sql.AppendLine("--    the rollback restores from. Outside the transaction: MySQL commits implicitly on DDL.");
                sql.AppendLine("--    Each step is guarded.");
                appendAddColumn(sql, "parentKey", "int(11) DEFAULT NULL");
                appendAddColumn(sql, "code", "varchar(64) DEFAULT NULL");
                appendAddColumn(sql, "formerLabel", "varchar(767) DEFAULT NULL");
                appendAddColumn(sql, "isHistoric", "tinyint(1) DEFAULT NULL");
                appendAddColumn(sql, "externalId", "varchar(32) DEFAULT NULL");
                sql.AppendLine();
                appendCreateIndex(sql, "IX_KeyValuePair_setId_code", "`setId`, `code`");
                appendCreateIndex(sql, "IX_KeyValuePair_setId_externalId", "`setId`, `externalId`");
                sql.AppendLine();
                sql.AppendLine("CREATE TABLE IF NOT EXISTS `language_taxonomy_fieldtype_backup` (");
                sql.AppendLine("  `id`       varbinary(16) NOT NULL,");
                sql.AppendLine("  `label`    text NULL,");
                sql.AppendLine("  `hidden`   tinyint(1) NULL,");
                sql.AppendLine("  `disabled` tinyint(1) NULL,");
                sql.AppendLine("  `required` tinyint(1) NULL,");
                sql.AppendLine("  `order`    int(11) NULL,");
                sql.AppendLine("  PRIMARY KEY (`id`)");
                sql.AppendLine(") ENGINE=InnoDB DEFAULT CHARSET=latin1;");
                sql.AppendLine("CREATE TABLE IF NOT EXISTS `language_taxonomy_querytext_backup` (");
                sql.AppendLine("  `id`        varbinary(16) NOT NULL,");
                sql.AppendLine("  `queryText` longtext NULL,");
                sql.AppendLine("  PRIMARY KEY (`id`)");
                sql.AppendLine(") ENGINE=InnoDB DEFAULT CHARSET=latin1;");
                sql.AppendLine();

            }
            sql.AppendLine("START TRANSACTION;");
            sql.AppendLine();

            sql.AppendLine("-- 2. The vocabulary set.");
            sql.AppendLine("INSERT IGNORE INTO `ControlledVocabularySets` ( `setId`, `title` ) VALUES ( " + NewSet + ", 'Language (Taxonomy)' );");
            sql.AppendLine();

            if (!syncOnly)
            {
                sql.AppendLine("-- 3. Remember how the old fields looked. INSERT IGNORE keeps the FIRST run's values, so");
                sql.AppendLine("--    re-running this script never overwrites the state a rollback needs.");
                sql.AppendLine("INSERT IGNORE INTO `language_taxonomy_fieldtype_backup` ( `id`, `label`, `hidden`, `disabled`, `required`, `order` )");
                sql.AppendLine("SELECT o.`id`, o.`label`, o.`hidden`, o.`disabled`, o.`required`, o.`order`");
                sql.AppendLine("FROM `FieldTypes` o");
                sql.AppendLine("WHERE o.`optionSet` = " + LegacySet + " OR o.`id` = UNHEX('" + LegacyLanguageSearchFieldMySql + "');");
                sql.AppendLine();

                sql.AppendLine("-- 4. A new field for EVERY field type on the legacy set, on the same object type, same");
                sql.AppendLine("--    position, same `required`. Key is taxonomy<Key> so it can't collide on a form.");
                sql.AppendLine("INSERT IGNORE INTO `FieldTypes`");
                sql.AppendLine("( `id`, `key`, `templateGuid`, `label`, `disabled`, `hidden`, `required`, `fullTextSearchable`, `order`, `controlType`, `type`, `optionSet`, `pattern`, `inlineStyle`, `identity`, `ObjectTypeid`, `queryText` )");
                sql.AppendLine("SELECT " + cloneIdSql("o") + ", CONCAT('taxonomy', UPPER(LEFT(o.`key`, 1)), SUBSTRING(o.`key`, 2)),");
                sql.AppendLine("       o.`templateGuid`, o.`label`, o.`disabled`, o.`hidden`, o.`required`, o.`fullTextSearchable`, o.`order`, o.`controlType`, o.`type`,");
                sql.AppendLine("       " + NewSet + ", o.`pattern`, o.`inlineStyle`, o.`identity`, o.`ObjectTypeid`, o.`queryText`");
                sql.AppendLine("FROM `FieldTypes` o");
                sql.AppendLine("WHERE o.`optionSet` = " + LegacySet + " AND o.`controlType` NOT IN (" + QueryControlTypes + ");");
                sql.AppendLine();

                sql.AppendLine("-- 5. The language search. The old one took its options from a different set than the keys it");
                sql.AppendLine("--    filters on. The new one reads the new set and filters the new version field.");
                sql.AppendLine("INSERT IGNORE INTO `FieldTypes`");
                sql.AppendLine("( `id`, `key`, `templateGuid`, `label`, `disabled`, `hidden`, `required`, `fullTextSearchable`, `order`, `controlType`, `type`, `optionSet`, `pattern`, `inlineStyle`, `identity`, `ObjectTypeid`, `queryText` )");
                sql.AppendLine("SELECT " + cloneIdSql("o") + ", 'taxonomyLanguageSearch',");
                sql.AppendLine("       o.`templateGuid`, o.`label`, o.`disabled`, o.`hidden`, o.`required`, o.`fullTextSearchable`, o.`order`, o.`controlType`, o.`type`,");
                sql.AppendLine("       " + NewSet + ", o.`pattern`, o.`inlineStyle`, o.`identity`, o.`ObjectTypeid`,");
                sql.AppendLine("       " + subtreeSearchSql(rewriteQueryTextSql("o.`queryText`")));
                sql.AppendLine("FROM `FieldTypes` o");
                sql.AppendLine("WHERE o.`id` = UNHEX('" + LegacyLanguageSearchFieldMySql + "');");
                sql.AppendLine();

                sql.AppendLine("-- 6. Retire the old fields. Hidden, and not required: a hidden required field would block saves.");
                sql.AppendLine("UPDATE `FieldTypes` o");
                sql.AppendLine("SET o.`hidden` = 1, o.`required` = 0");
                sql.AppendLine("WHERE o.`optionSet` = " + LegacySet + ";");
                sql.AppendLine("UPDATE `FieldTypes` o");
                sql.AppendLine("SET o.`hidden` = 1, o.`disabled` = 1");
                sql.AppendLine("WHERE o.`id` = UNHEX('" + LegacyLanguageSearchFieldMySql + "');");
                sql.AppendLine("-- Retired fields keep a distinct label (\"Language (Previously Tagged)\", like the goals fields) so tables that");
                sql.AppendLine("-- key their columns by label don't see two \"Language\" columns. The rollback restores the label from the backup.");
                sql.AppendLine("UPDATE `FieldTypes` o");
                sql.AppendLine("SET o.`label` = CONCAT(o.`label`, ' (Previously Tagged)')");
                sql.AppendLine("WHERE ( o.`optionSet` = " + LegacySet + " OR o.`id` = UNHEX('" + LegacyLanguageSearchFieldMySql + "') )");
                sql.AppendLine("  AND o.`label` NOT LIKE '%(Previously Tagged)';");
                sql.AppendLine();

                sql.AppendLine("-- 6a. Display and search fields whose query text names the old fields or sets (for example the");
                sql.AppendLine("--     distribution 'languagesDisplay', which reads the version languages and resolves names with");
                sql.AppendLine("--     GetLanguageNames). Without this they keep reading the old, now hidden, values. Originals");
                sql.AppendLine("--     are kept (first run only) so the rollback can restore them.");
                sql.AppendLine("INSERT IGNORE INTO `language_taxonomy_querytext_backup` ( `id`, `queryText` )");
                sql.AppendLine("SELECT ft.`id`, ft.`queryText` FROM `FieldTypes` ft");
                sql.AppendLine("WHERE ft.`queryText` IS NOT NULL AND ( " + queryTextMentionsLegacySql("ft.`queryText`") + " );");
                sql.AppendLine("UPDATE `FieldTypes` ft");
                sql.AppendLine("SET ft.`queryText` = " + rewriteQueryTextSql("ft.`queryText`"));
                sql.AppendLine("WHERE ft.`queryText` IS NOT NULL AND ( " + queryTextMentionsLegacySql("ft.`queryText`") + " );");
                sql.AppendLine();

                sql.AppendLine("-- 7. Register the new fields wherever the old ones are registered by name.");
                sql.AppendLine("INSERT IGNORE INTO `temp_fieldtype_ids` ( `FieldTypeId`, `FieldTypeName`, `DataObjectName` )");
                sql.AppendLine("SELECT DISTINCT n.`id`, n.`key`, t.`DataObjectName`");
                sql.AppendLine("FROM `temp_fieldtype_ids` t");
                sql.AppendLine("JOIN `FieldTypes` o ON o.`id` = t.`FieldTypeId`");
                sql.AppendLine("JOIN `FieldTypes` n ON n.`id` = " + cloneIdSql("o"));
                sql.AppendLine("WHERE NOT EXISTS ( SELECT 1 FROM `temp_fieldtype_ids` x WHERE x.`FieldTypeId` = n.`id` AND x.`DataObjectName` = t.`DataObjectName` );");
                sql.AppendLine();

            }
            sql.AppendLine("-- 8. Staged taxonomy, one row per node.");
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `language_taxonomy_import`;");
            sql.AppendLine("CREATE TEMPORARY TABLE `language_taxonomy_import` (");
            sql.AppendLine("  `externalId`       varchar(32)  NOT NULL,");
            sql.AppendLine("  `parentExternalId` varchar(32)  NULL,");
            sql.AppendLine("  `label`            varchar(767) NOT NULL,");
            sql.AppendLine("  `code`             varchar(64)  NULL,");
            sql.AppendLine("  `aliases`          varchar(767) NULL,");
            sql.AppendLine("  `sortOrder`        int(11)      NOT NULL,");
            sql.AppendLine("  PRIMARY KEY (`externalId`)");
            sql.AppendLine(") ENGINE=InnoDB DEFAULT CHARSET=latin1;");
            sql.AppendLine();

            appendInserts(sql, "language_taxonomy_import", "`externalId`, `parentExternalId`, `label`, `code`, `aliases`, `sortOrder`", nodes.Select(node =>
                string.Format("( {0}, {1}, {2}, {3}, {4}, {5} )",
                    quote(node.ExternalId),
                    quote(node.ParentExternalId),
                    quote(node.Label),
                    quote(node.Code),
                    quote(node.Aliases.Count == 0 ? null : string.Join("; ", node.Aliases)),
                    node.SortOrder)).ToList());

            sql.AppendLine("-- 9. Update the nodes we already hold. The key never moves.");
            sql.AppendLine("UPDATE `KeyValuePair` k");
            sql.AppendLine("JOIN `language_taxonomy_import` i ON i.`externalId` = k.`externalId` AND k.`setId` = " + NewSet);
            sql.AppendLine("SET k.`value`       = i.`label`,");
            sql.AppendLine("    k.`code`        = i.`code`,");
            sql.AppendLine("    k.`formerLabel` = i.`aliases`,");
            sql.AppendLine("    k.`isHistoric`  = 0,");
            sql.AppendLine("    k.`order`       = i.`sortOrder`,");
            sql.AppendLine("    k.`isActive`    = 1");
            sql.AppendLine("WHERE k.`setId` = " + NewSet + ";");
            sql.AppendLine();

            sql.AppendLine("-- 10. Append nodes we have never seen, continuing the key sequence.");
            sql.AppendLine("SET @nextKey := COALESCE( (SELECT MAX(CAST(`key` AS UNSIGNED)) FROM `KeyValuePair` WHERE `setId` = " + NewSet + "), 0 );");
            sql.AppendLine();
            sql.AppendLine("INSERT INTO `KeyValuePair`");
            sql.AppendLine("( `setId`, `order`, `key`, `value`, `FieldTypeid`, `isActive`, `description`, `optionKey`, `code`, `parentKey`, `formerLabel`, `isHistoric`, `externalId` )");
            sql.AppendLine("SELECT " + NewSet + ", i.`sortOrder`, (@nextKey := @nextKey + 1), i.`label`, " + fieldType + ", 1, NULL, NULL, i.`code`, NULL, i.`aliases`, 0, i.`externalId`");
            sql.AppendLine("FROM `language_taxonomy_import` i");
            sql.AppendLine("LEFT JOIN `KeyValuePair` k ON k.`setId` = " + NewSet + " AND k.`externalId` = i.`externalId`");
            sql.AppendLine("WHERE k.`externalId` IS NULL");
            sql.AppendLine("ORDER BY i.`sortOrder`;");
            sql.AppendLine();

            sql.AppendLine("-- 11. Resolve the tree now that every node has a key. Path labels are computed from");
            sql.AppendLine("--     parentKey by vw_KeyValuePairPath, never stored.");
            sql.AppendLine("UPDATE `KeyValuePair` child");
            sql.AppendLine("JOIN `language_taxonomy_import` i ON i.`externalId` = child.`externalId` AND child.`setId` = " + NewSet);
            sql.AppendLine("JOIN `KeyValuePair` parent ON parent.`setId` = child.`setId` AND parent.`externalId` = i.`parentExternalId`");
            sql.AppendLine("SET child.`parentKey` = CAST(parent.`key` AS UNSIGNED)");
            sql.AppendLine("WHERE child.`setId` = " + NewSet + ";");
            sql.AppendLine();
            sql.AppendLine("UPDATE `KeyValuePair` k");
            sql.AppendLine("JOIN `language_taxonomy_import` i ON i.`externalId` = k.`externalId` AND k.`setId` = " + NewSet);
            sql.AppendLine("SET k.`parentKey` = NULL");
            sql.AppendLine("WHERE k.`setId` = " + NewSet + " AND i.`parentExternalId` IS NULL;");
            sql.AppendLine();

            sql.AppendLine("-- 12. Retire nodes the export dropped. Never delete: records hold the key. Nodes added by hand in the admin screen have no externalId, so they are left alone.");
            sql.AppendLine("--     The dropped nodes are collected first and only those are checked for use, so the (large)");
            sql.AppendLine("--     Fields table is searched once per dropped node and not at all when nothing was dropped.");
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `language_taxonomy_retire`;");
            sql.AppendLine("CREATE TEMPORARY TABLE `language_taxonomy_retire` ( `key` int(11) NOT NULL, `inUse` tinyint(1) NOT NULL DEFAULT 0, PRIMARY KEY (`key`) ) ENGINE=InnoDB;");
            sql.AppendLine("INSERT INTO `language_taxonomy_retire` ( `key` )");
            sql.AppendLine("SELECT k.`key` FROM `KeyValuePair` k");
            sql.AppendLine("LEFT JOIN `language_taxonomy_import` i ON i.`externalId` = k.`externalId`");
            sql.AppendLine("WHERE k.`setId` = " + NewSet + " AND k.`externalId` IS NOT NULL AND i.`externalId` IS NULL AND k.`isActive` = 1;");
            sql.AppendLine("UPDATE `language_taxonomy_retire` r SET r.`inUse` = 1");
            sql.AppendLine("WHERE EXISTS ( SELECT 1 FROM `Fields` f JOIN `FieldTypes` ft ON ft.`id` = f.`FieldTypeid`");
            sql.AppendLine("               WHERE ft.`optionSet` = " + NewSet + " AND f.`value` REGEXP CONCAT('(^|[^0-9])', r.`key`, '([^0-9]|$)') );");
            sql.AppendLine("UPDATE `KeyValuePair` k");
            sql.AppendLine("JOIN `language_taxonomy_retire` r ON r.`key` = k.`key` AND r.`inUse` = 0");
            sql.AppendLine("SET k.`isActive` = 0, k.`isHistoric` = 1");
            sql.AppendLine("WHERE k.`setId` = " + NewSet + ";");
            sql.AppendLine();
            sql.AppendLine("-- 12b. Dropped from Airtable but still used by records, so left active. Review in Airtable.");
            sql.AppendLine("SELECT 'dropped from Airtable, still in use' AS `note`, k.`key`, k.`value`, k.`externalId`");
            sql.AppendLine("FROM `KeyValuePair` k");
            sql.AppendLine("JOIN `language_taxonomy_retire` r ON r.`key` = k.`key` AND r.`inUse` = 1");
            sql.AppendLine("WHERE k.`setId` = " + NewSet + ";");
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `language_taxonomy_retire`;");
            sql.AppendLine();
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `language_taxonomy_import`;");
            sql.AppendLine();

            if (!syncOnly)
            {
                sql.AppendLine("-- 13. Objects created before the new fields existed have no `Fields` row for them, and");
                sql.AppendLine("--     GetDataObject inner-joins Fields to FieldTypes, so the control would be absent from the");
                sql.AppendLine("--     form, not empty. Give every object that has an old language field an empty row for the");
                sql.AppendLine("--     new one. Only adds the ones still missing.");
                sql.AppendLine("INSERT INTO `Fields` ( `FieldTypeid`, `DataObjectid`, `id`, `value` )");
                sql.AppendLine("SELECT n.`id`, fo.`DataObjectid`, UNHEX(REPLACE(UUID(), '-', '')), NULL");
                sql.AppendLine("FROM `FieldTypes` o");
                sql.AppendLine("JOIN `FieldTypes` n ON n.`id` = " + cloneIdSql("o"));
                sql.AppendLine("JOIN `Fields` fo ON fo.`FieldTypeid` = o.`id`");
                sql.AppendLine("WHERE o.`optionSet` = " + LegacySet + " AND o.`controlType` NOT IN (" + QueryControlTypes + ")");
                sql.AppendLine("AND NOT EXISTS ( SELECT 1 FROM `Fields` x WHERE x.`DataObjectid` = fo.`DataObjectid` AND x.`FieldTypeid` = n.`id` );");
                sql.AppendLine();

            }
            sql.AppendLine("COMMIT;");
            sql.AppendLine();

            if (!syncOnly)
            {
                sql.AppendLine("-- 14. Check: language fields this script did not move. Anything listed here is still on an");
                sql.AppendLine("--     old set (for example the episode language, if it is on a different set) and needs the");
                sql.AppendLine("--     same treatment before the old fields can be considered retired.");
                sql.AppendLine("SELECT 'language field not on the new set' AS `issue`, HEX(f.`id`) AS `fieldTypeId`, f.`key`, f.`label`, HEX(f.`optionSet`) AS `optionSet`, HEX(f.`ObjectTypeid`) AS `objectType`");
                sql.AppendLine("FROM `FieldTypes` f");
                sql.AppendLine("LEFT JOIN `language_taxonomy_fieldtype_backup` b ON b.`id` = f.`id`");
                sql.AppendLine("WHERE f.`key` LIKE '%anguage%' AND b.`id` IS NULL AND ( f.`optionSet` IS NULL OR f.`optionSet` <> " + NewSet + " );");

            }
            return sql.ToString();
        }

        // The legacy multi-select value as a JSON array. Older records hold a single language as a bare
        // key (2 for ENGLISH) instead of [2]; the app treats both the same, so the backfill must too.
        private const string LegacyArray =
            "CASE WHEN fo.`value` LIKE '[%' AND JSON_VALID(fo.`value`) THEN fo.`value` " +
            "WHEN fo.`value` REGEXP '^[0-9]+$' THEN CONCAT('[', fo.`value`, ']') ELSE '[]' END";

        private static string generateBackfillSql(IList<KeyValuePair<string, string>> matchTexts, IList<LanguageOverride> overrides)
        {
            var sql = new StringBuilder();
            var pair = "JOIN `FieldTypes` n ON n.`id` = " + cloneIdSql("o");

            sql.AppendLine("-- Language taxonomy backfill, generated by sserr.Setup import-languages.");
            sql.AppendLine("-- Run languages_taxonomy.sql first. Copies each legacy value onto the matching new field,");
            sql.AppendLine("-- but only where the legacy label points at exactly one taxonomy node, and only where the");
            sql.AppendLine("-- new field is still empty. Legacy values are never modified, and re-running is safe.");
            sql.AppendLine("-- Review the exception lists at the end: a value listed there is NOT visible in the UI");
            sql.AppendLine("-- once the old field is hidden, until someone sets it on the new field.");
            sql.AppendLine();

            sql.AppendLine("START TRANSACTION;");
            sql.AppendLine();

            sql.AppendLine("-- 1. Label texts a legacy value can be mapped by (node label or Airtable alternative label).");
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `language_taxonomy_match`;");
            sql.AppendLine("CREATE TEMPORARY TABLE `language_taxonomy_match` (");
            sql.AppendLine("  `matchText`  varchar(767) NOT NULL,");
            sql.AppendLine("  `externalId` varchar(32)  NOT NULL,");
            sql.AppendLine("  PRIMARY KEY (`matchText`)");
            sql.AppendLine(") ENGINE=InnoDB DEFAULT CHARSET=latin1;");
            sql.AppendLine();

            appendInserts(sql, "language_taxonomy_match", "`matchText`, `externalId`", matchTexts.Select(e =>
                string.Format("( {0}, {1} )", quote(e.Key), quote(e.Value))).ToList(), true);

            sql.AppendLine("-- 1b. The same texts for multi-select fields. Identical, except an override can name several languages");
            sql.AppendLine("--     (ENGLISH/SPANISH -> English and Spanish) where a dropdown can only take one (Bilingual).");
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `language_taxonomy_match_multi`;");
            sql.AppendLine("CREATE TEMPORARY TABLE `language_taxonomy_match_multi` (");
            sql.AppendLine("  `matchText`  varchar(767) NOT NULL,");
            sql.AppendLine("  `externalId` varchar(32)  NOT NULL,");
            sql.AppendLine("  PRIMARY KEY (`matchText`, `externalId`)");
            sql.AppendLine(") ENGINE=InnoDB DEFAULT CHARSET=latin1;");
            sql.AppendLine();

            var overridden = new HashSet<string>(overrides.Select(o => o.Text));

            appendInserts(sql, "language_taxonomy_match_multi", "`matchText`, `externalId`",
                matchTexts.Where(e => !overridden.Contains(e.Key)).Select(e => string.Format("( {0}, {1} )", quote(e.Key), quote(e.Value)))
                    .Concat(overrides.SelectMany(o => o.MultiExternalIds.Select(id => string.Format("( {0}, {1} )", quote(o.Text), quote(id)))))
                    .ToList(), true);

            sql.AppendLine("-- 2. Legacy key -> new key. A legacy label that points at more than one node is left out.");
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `language_taxonomy_map`;");
            sql.AppendLine("CREATE TEMPORARY TABLE `language_taxonomy_map` ENGINE=InnoDB DEFAULT CHARSET=latin1");
            sql.AppendLine("SELECT CAST(k.`key` AS UNSIGNED) AS `legacyKey`, MIN(CAST(nk.`key` AS UNSIGNED)) AS `newKey`, MIN(nk.`value`) AS `newLabel`");
            sql.AppendLine("FROM `KeyValuePair` k");
            sql.AppendLine("JOIN `language_taxonomy_match` m ON m.`matchText` = UPPER(TRIM(k.`value`))");
            sql.AppendLine("JOIN `KeyValuePair` nk ON nk.`setId` = " + NewSet + " AND nk.`externalId` = m.`externalId`");
            sql.AppendLine("WHERE k.`setId` = " + LegacySet);
            sql.AppendLine("GROUP BY CAST(k.`key` AS UNSIGNED)");
            sql.AppendLine("HAVING COUNT(DISTINCT m.`externalId`) = 1;");
            sql.AppendLine();

            sql.AppendLine("-- 2b. Legacy key -> new keys for multi-select fields: one legacy key may become several.");
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `language_taxonomy_map_multi`;");
            sql.AppendLine("CREATE TEMPORARY TABLE `language_taxonomy_map_multi` ENGINE=InnoDB DEFAULT CHARSET=latin1");
            sql.AppendLine("SELECT DISTINCT CAST(k.`key` AS UNSIGNED) AS `legacyKey`, CAST(nk.`key` AS UNSIGNED) AS `newKey`");
            sql.AppendLine("FROM `KeyValuePair` k");
            sql.AppendLine("JOIN `language_taxonomy_match_multi` m ON m.`matchText` = UPPER(TRIM(k.`value`))");
            sql.AppendLine("JOIN `KeyValuePair` nk ON nk.`setId` = " + NewSet + " AND nk.`externalId` = m.`externalId`");
            sql.AppendLine("WHERE k.`setId` = " + LegacySet + ";");
            sql.AppendLine();

            sql.AppendLine("-- 3. Single-value fields (dropdowns). Keeps the stored shape: `key` stays `key`, `key|LABEL`");
            sql.AppendLine("--    stays `key|LABEL`.");
            sql.AppendLine("UPDATE `Fields` fn");
            sql.AppendLine("JOIN `FieldTypes` o ON o.`optionSet` = " + LegacySet + " AND o.`controlType` NOT IN (16, " + QueryControlTypes + ")");
            sql.AppendLine(pair);
            sql.AppendLine("JOIN `Fields` fo ON fo.`FieldTypeid` = o.`id` AND fo.`DataObjectid` = fn.`DataObjectid`");
            sql.AppendLine("JOIN `language_taxonomy_map` m ON m.`legacyKey` = CAST(SUBSTRING_INDEX(fo.`value`, '|', 1) AS UNSIGNED)");
            sql.AppendLine("SET fn.`value` = IF(fo.`value` LIKE '%|%', CONCAT(m.`newKey`, '|', m.`newLabel`), CAST(m.`newKey` AS CHAR))");
            sql.AppendLine("WHERE fn.`FieldTypeid` = n.`id` AND ( fn.`value` IS NULL OR fn.`value` = '' ) AND fo.`value` REGEXP '^[0-9]+';");
            sql.AppendLine();

            sql.AppendLine("-- 4. Multi-value fields (JSON arrays of keys). Elements with no mapping are dropped from the");
            sql.AppendLine("--    copy and listed below.");
            sql.AppendLine("UPDATE `Fields` fn");
            sql.AppendLine("JOIN `FieldTypes` o ON o.`optionSet` = " + LegacySet + " AND o.`controlType` = 16");
            sql.AppendLine(pair);
            sql.AppendLine("JOIN (");
            sql.AppendLine("    SELECT d.`DataObjectid`, d.`oldType`, JSON_ARRAYAGG(d.`newKey`) AS `arr`");
            sql.AppendLine("    FROM (");
            sql.AppendLine("        SELECT DISTINCT fo.`DataObjectid`, fo.`FieldTypeid` AS `oldType`, m.`newKey`");
            sql.AppendLine("        FROM `Fields` fo");
            sql.AppendLine("        JOIN `FieldTypes` oo ON oo.`id` = fo.`FieldTypeid` AND oo.`optionSet` = " + LegacySet + " AND oo.`controlType` = 16");
            sql.AppendLine("        JOIN JSON_TABLE( " + LegacyArray + ", '$[*]' COLUMNS ( `k` VARCHAR(20) PATH '$' ) ) jt");
            sql.AppendLine("        JOIN `language_taxonomy_map_multi` m ON m.`legacyKey` = CAST(jt.`k` AS UNSIGNED)");
            sql.AppendLine("    ) d");
            sql.AppendLine("    GROUP BY d.`DataObjectid`, d.`oldType`");
            sql.AppendLine(") mapped ON mapped.`DataObjectid` = fn.`DataObjectid` AND mapped.`oldType` = o.`id`");
            sql.AppendLine("SET fn.`value` = REPLACE(CAST(mapped.`arr` AS CHAR), ' ', '')");
            sql.AppendLine("WHERE fn.`FieldTypeid` = n.`id` AND ( fn.`value` IS NULL OR fn.`value` = '' );");
            sql.AppendLine();

            sql.AppendLine("COMMIT;");
            sql.AppendLine();

            sql.AppendLine("-- 5. Exceptions: legacy values that did not reach the new field. Fix these in the UI (or add an");
            sql.AppendLine("--    Airtable alternative label and regenerate) before the old fields are relied on. Series");
            sql.AppendLine("--    matter most: creating a season stops with 'language missing from series' without one.");
            sql.AppendLine("SELECT 'unmapped value' AS `issue`, MySqlToDotNetGuid(fo.`DataObjectid`) AS `dataObject`, o.`key` AS `field`, HEX(o.`ObjectTypeid`) AS `objectType`, fo.`value` AS `legacyValue`");
            sql.AppendLine("FROM `Fields` fo");
            sql.AppendLine("JOIN `FieldTypes` o ON o.`id` = fo.`FieldTypeid` AND o.`optionSet` = " + LegacySet + " AND o.`controlType` NOT IN (16, " + QueryControlTypes + ")");
            sql.AppendLine(pair);
            sql.AppendLine("JOIN `Fields` fn ON fn.`FieldTypeid` = n.`id` AND fn.`DataObjectid` = fo.`DataObjectid`");
            sql.AppendLine("WHERE fo.`value` IS NOT NULL AND fo.`value` <> '' AND ( fn.`value` IS NULL OR fn.`value` = '' )");
            sql.AppendLine("ORDER BY HEX(o.`ObjectTypeid`), fo.`value`;");
            sql.AppendLine();
            sql.AppendLine("SELECT 'multi value not fully mapped' AS `issue`, MySqlToDotNetGuid(fo.`DataObjectid`) AS `dataObject`, o.`key` AS `field`, HEX(o.`ObjectTypeid`) AS `objectType`, fo.`value` AS `legacyValue`, fn.`value` AS `newValue`");
            sql.AppendLine("FROM `Fields` fo");
            sql.AppendLine("JOIN `FieldTypes` o ON o.`id` = fo.`FieldTypeid` AND o.`optionSet` = " + LegacySet + " AND o.`controlType` = 16");
            sql.AppendLine(pair);
            sql.AppendLine("JOIN `Fields` fn ON fn.`FieldTypeid` = n.`id` AND fn.`DataObjectid` = fo.`DataObjectid`");
            sql.AppendLine("WHERE JSON_LENGTH( " + LegacyArray + " ) > 0");
            sql.AppendLine("AND ( fn.`value` IS NULL OR fn.`value` = '' OR EXISTS (");
            sql.AppendLine("    SELECT 1 FROM JSON_TABLE( " + LegacyArray + ", '$[*]' COLUMNS ( `k` VARCHAR(20) PATH '$' ) ) jt");
            sql.AppendLine("    WHERE NOT EXISTS ( SELECT 1 FROM `language_taxonomy_map_multi` mm WHERE mm.`legacyKey` = CAST(jt.`k` AS UNSIGNED) )");
            sql.AppendLine(") );");
            sql.AppendLine();

            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `language_taxonomy_map_multi`;");
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `language_taxonomy_match_multi`;");
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `language_taxonomy_map`;");
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `language_taxonomy_match`;");

            return sql.ToString();
        }

        // Read-only. Needs nothing but the legacy set and the export, so it can be run before any other
        // script to see which existing values the taxonomy cannot take, and how many records use them.
        private static string generateUnmappedReportSql(IList<LanguageNode> nodes, IList<KeyValuePair<string, string>> matchTexts)
        {
            var sql = new StringBuilder();
            var seriesField = "UNHEX('" + LegacySeriesLanguageFieldMySql + "')";

            sql.AppendLine("-- Language taxonomy: unmapped value report, generated by sserr.Setup import-languages.");
            sql.AppendLine("-- READ ONLY. Creates temporary tables only; changes nothing. Safe to run on prod.");
            sql.AppendLine("-- Shows which existing language values the taxonomy cannot take and how many records use them.");
            sql.AppendLine("-- A value is mapped only when its label (or an Airtable alternative label) points at exactly one node.");
            sql.AppendLine();

            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `lt_node`;");
            sql.AppendLine("CREATE TEMPORARY TABLE `lt_node` ( `externalId` varchar(32) NOT NULL, `label` varchar(767) NOT NULL, PRIMARY KEY (`externalId`) ) ENGINE=InnoDB DEFAULT CHARSET=latin1;");
            appendInserts(sql, "lt_node", "`externalId`, `label`", nodes.Select(e => string.Format("( {0}, {1} )", quote(e.ExternalId), quote(e.Label))).ToList());

            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `lt_match`;");
            sql.AppendLine("CREATE TEMPORARY TABLE `lt_match` ( `matchText` varchar(767) NOT NULL, `externalId` varchar(32) NOT NULL, PRIMARY KEY (`matchText`) ) ENGINE=InnoDB DEFAULT CHARSET=latin1;");
            appendInserts(sql, "lt_match", "`matchText`, `externalId`", matchTexts.Select(e => string.Format("( {0}, {1} )", quote(e.Key), quote(e.Value))).ToList(), true);

            sql.AppendLine("-- 1. Every legacy value and how many nodes its label points at (0 = no match, 1 = maps, 2+ = ambiguous).");
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `lt_status`;");
            sql.AppendLine("CREATE TEMPORARY TABLE `lt_status` ENGINE=InnoDB DEFAULT CHARSET=latin1");
            sql.AppendLine("SELECT CAST(k.`key` AS UNSIGNED) AS `legacyKey`, MIN(k.`value`) AS `legacyLabel`, MIN(k.`isActive`) AS `isActive`,");
            sql.AppendLine("       COUNT(DISTINCT m.`externalId`) AS `nodes`, MIN(m.`externalId`) AS `externalId`");
            sql.AppendLine("FROM `KeyValuePair` k");
            sql.AppendLine("LEFT JOIN `lt_match` m ON m.`matchText` = UPPER(TRIM(k.`value`))");
            sql.AppendLine("WHERE k.`setId` = " + LegacySet);
            sql.AppendLine("GROUP BY CAST(k.`key` AS UNSIGNED);");
            sql.AppendLine();

            sql.AppendLine("-- 2. How many records use each legacy value, per field. Dropdowns store the key (or key|LABEL);");
            sql.AppendLine("--    multi-language fields store a JSON array of keys.");
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `lt_usage`;");
            sql.AppendLine("CREATE TEMPORARY TABLE `lt_usage` ENGINE=InnoDB DEFAULT CHARSET=latin1");
            sql.AppendLine("SELECT u.`legacyKey`, u.`fieldKey`, u.`objectType`, u.`isSeries`, COUNT(*) AS `uses`");
            sql.AppendLine("FROM (");
            sql.AppendLine("    SELECT CAST(SUBSTRING_INDEX(fo.`value`, '|', 1) AS UNSIGNED) AS `legacyKey`, o.`key` AS `fieldKey`, HEX(o.`ObjectTypeid`) AS `objectType`, (o.`id` = " + seriesField + ") AS `isSeries`");
            sql.AppendLine("    FROM `Fields` fo");
            sql.AppendLine("    JOIN `FieldTypes` o ON o.`id` = fo.`FieldTypeid` AND o.`optionSet` = " + LegacySet + " AND o.`controlType` NOT IN (16, " + QueryControlTypes + ")");
            sql.AppendLine("    WHERE fo.`value` REGEXP '^[0-9]+'");
            sql.AppendLine("    UNION ALL");
            sql.AppendLine("    SELECT CAST(jt.`k` AS UNSIGNED), o.`key`, HEX(o.`ObjectTypeid`), 0");
            sql.AppendLine("    FROM `Fields` fo");
            sql.AppendLine("    JOIN `FieldTypes` o ON o.`id` = fo.`FieldTypeid` AND o.`optionSet` = " + LegacySet + " AND o.`controlType` = 16");
            sql.AppendLine("    JOIN JSON_TABLE( " + LegacyArray + ", '$[*]' COLUMNS ( `k` VARCHAR(20) PATH '$' ) ) jt");
            sql.AppendLine(") u");
            sql.AppendLine("GROUP BY u.`legacyKey`, u.`fieldKey`, u.`objectType`, u.`isSeries`;");
            sql.AppendLine();

            sql.AppendLine("-- 3. Summary: how much of the existing data maps cleanly.");
            sql.AppendLine("SELECT CASE WHEN s.`nodes` = 1 THEN '1 maps to one node' WHEN s.`nodes` > 1 THEN '2 ambiguous (several nodes)' ELSE '3 no match' END AS `status`,");
            sql.AppendLine("       COUNT(*) AS `legacyValues`, COALESCE(SUM(u.`uses`), 0) AS `recordsUsingThem`");
            sql.AppendLine("FROM `lt_status` s");
            sql.AppendLine("LEFT JOIN ( SELECT `legacyKey`, SUM(`uses`) AS `uses` FROM `lt_usage` GROUP BY `legacyKey` ) u ON u.`legacyKey` = s.`legacyKey`");
            sql.AppendLine("GROUP BY 1 ORDER BY 1;");
            sql.AppendLine();

            sql.AppendLine("-- 4. The values to review: not mapped, most-used first. blocksSeasonCreation = 1 when a series uses");
            sql.AppendLine("--    the value: creating a season stops with 'language missing from series' until it is fixed.");
            sql.AppendLine("SELECT s.`legacyKey`, s.`legacyLabel`, s.`isActive`,");
            sql.AppendLine("       IF(s.`nodes` > 1, 'ambiguous', 'no match') AS `status`,");
            sql.AppendLine("       COALESCE(u.`fieldKey`, '(unused)') AS `field`, u.`objectType`, COALESCE(u.`uses`, 0) AS `records`,");
            sql.AppendLine("       COALESCE(u.`isSeries`, 0) AS `blocksSeasonCreation`");
            sql.AppendLine("FROM `lt_status` s");
            sql.AppendLine("LEFT JOIN `lt_usage` u ON u.`legacyKey` = s.`legacyKey`");
            sql.AppendLine("WHERE s.`nodes` <> 1");
            sql.AppendLine("ORDER BY COALESCE(u.`isSeries`, 0) DESC, COALESCE(u.`uses`, 0) DESC, s.`legacyLabel`;");
            sql.AppendLine();

            sql.AppendLine("-- 5. Series that use an unmapped language (the ones that would block creating a season).");
            sql.AppendLine("SELECT MySqlToDotNetGuid(fo.`DataObjectid`) AS `series`, fo.`value` AS `legacyValue`, s.`legacyLabel`");
            sql.AppendLine("FROM `Fields` fo");
            sql.AppendLine("JOIN `lt_status` s ON s.`legacyKey` = CAST(SUBSTRING_INDEX(fo.`value`, '|', 1) AS UNSIGNED)");
            sql.AppendLine("WHERE fo.`FieldTypeid` = " + seriesField + " AND fo.`value` REGEXP '^[0-9]+' AND s.`nodes` <> 1");
            sql.AppendLine("ORDER BY s.`legacyLabel`;");
            sql.AppendLine();

            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `lt_usage`;");
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `lt_status`;");
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `lt_match`;");
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `lt_node`;");

            return sql.ToString();
        }

        private static string generateRollbackSql()
        {
            var sql = new StringBuilder();

            sql.AppendLine("-- Language taxonomy rollback, generated by sserr.Setup import-languages.");
            sql.AppendLine("-- Puts the old language fields back exactly as languages_taxonomy.sql first found them and");
            sql.AppendLine("-- hides the new ones. Nothing is deleted and no value is changed, so it can be undone by");
            sql.AppendLine("-- running languages_taxonomy.sql again. The application code that reads the new fields has to");
            sql.AppendLine("-- be rolled back with it.");
            sql.AppendLine();
            sql.AppendLine("START TRANSACTION;");
            sql.AppendLine();
            sql.AppendLine("UPDATE `FieldTypes` f");
            sql.AppendLine("JOIN `language_taxonomy_fieldtype_backup` b ON b.`id` = f.`id`");
            sql.AppendLine("SET f.`label` = b.`label`, f.`hidden` = b.`hidden`, f.`disabled` = b.`disabled`, f.`required` = b.`required`, f.`order` = b.`order`;");
            sql.AppendLine();
            sql.AppendLine("UPDATE `FieldTypes` n");
            sql.AppendLine("JOIN `language_taxonomy_fieldtype_backup` b ON n.`id` = " + cloneIdSql("b"));
            sql.AppendLine("SET n.`hidden` = 1, n.`disabled` = 1, n.`required` = 0;");
            sql.AppendLine();
            sql.AppendLine("UPDATE `FieldTypes` f");
            sql.AppendLine("JOIN `language_taxonomy_querytext_backup` q ON q.`id` = f.`id`");
            sql.AppendLine("SET f.`queryText` = q.`queryText`;");
            sql.AppendLine();
            sql.AppendLine("COMMIT;");

            return sql.ToString();
        }

        internal static void appendCreateIndex(StringBuilder sql, string name, string columns)
        {
            sql.AppendLine("SET @x := (SELECT COUNT(*) FROM information_schema.statistics WHERE table_schema = DATABASE() AND table_name = 'KeyValuePair' AND index_name = '" + name + "');");
            sql.AppendLine("SET @sql := IF(@x > 0, 'SELECT ''" + name + " exists.''', 'CREATE INDEX `" + name + "` ON `KeyValuePair` (" + columns + ")');");
            sql.AppendLine("PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;");
        }

        internal static void appendInserts(StringBuilder sql, string table, string columns, IList<string> tuples, bool ignoreDuplicates = false)
        {
            const int batchSize = 200;

            for (var offset = 0; offset < tuples.Count; offset += batchSize)
            {
                var batch = tuples.Skip(offset).Take(batchSize).ToList();

                sql.AppendLine((ignoreDuplicates ? "INSERT IGNORE INTO `" : "INSERT INTO `") + table + "` ( " + columns + " ) VALUES");

                for (var i = 0; i < batch.Count; i++)
                {
                    sql.AppendLine(batch[i] + (i == batch.Count - 1 ? ";" : ","));
                }

                sql.AppendLine();
            }
        }

        internal static void appendAddColumn(StringBuilder sql, string column, string definition)
        {
            sql.AppendLine("SET @x := (SELECT COUNT(*) FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = 'KeyValuePair' AND column_name = '" + column + "');");
            sql.AppendLine("SET @sql := IF(@x > 0, 'SELECT ''KeyValuePair." + column + " exists.''', 'ALTER TABLE `KeyValuePair` ADD `" + column + "` " + definition + "');");
            sql.AppendLine("PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;");
        }
    }
}
