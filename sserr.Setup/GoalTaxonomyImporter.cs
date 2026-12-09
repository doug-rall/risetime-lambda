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
    /// Turns the Airtable goal taxonomy export into a re-runnable change script for the
    /// goal taxonomy option set.
    ///
    /// The export carries one row per label, not one per goal. A `goal_code` identifies a node
    /// in the tree, and a node that has been renamed appears twice: once with its current name
    /// and once with the name it used to have. Those collapse into a single option here, with
    /// the retired name kept in `formerLabel` so the typeahead can still match on it.
    ///
    /// Usage: sserr.Setup import-goals &lt;airtable_goals.csv&gt; [output.sql]
    /// </summary>
    public class GoalTaxonomyImporter
    {
        public const string SetIdMySql = "D4C6998BBB10BA45A6EED4515CDBA4A7";
        public const string FieldTypeIdMySql = "16546C387CAC4147AC837B297A0AA3DA";

        // Segment-side fields: the filter control and the grid column.
        public const string SegmentFilterFieldTypeIdMySql = "FAF50CA50447EB44ACBFB23CD08D0B3A";
        public const string SegmentColumnFieldTypeIdMySql = "E64CB43F7237E44F9428FAEF94C87EC6";
        public const string AdvancedSearchColumnIdMySql = "5BFC808D05A05741BF16ED5B059A472E";

        // Existing ids this script has to reach for.
        private const string GoalObjectTypeMySql = "1F6D88567E3DF24FB9C8A031DB41D33A";
        private const string SegmentObjectTypeMySql = "3919DCC6ED98D649A392AE80D35958CC";
        private const string SegmentGoalsRefMySql = "2B3045E32F9C3C418D1E6283B2C147B1";
        private const string SegmentCollectionSiloMySql = "DFCB1778E31DB547A952C189B4A3A071";
        private const int SegmentSearchId = 1;

        private const string CurrentStatus = "Current Goal";
        private const int CodeSegmentWidth = 4;

        public class GoalNode
        {
            public string Code { get; set; }
            public string ParentCode { get; set; }
            public string Label { get; set; }
            public string FormerLabel { get; set; }
            public bool IsHistoric { get; set; }
            public string ExternalId { get; set; }
            public int SortOrder { get; set; }
        }

        private class AirtableRow
        {
            public string PreferredLabel { get; set; }
            public string GoalCode { get; set; }
            public string GoalStatus { get; set; }
            public string RecordId { get; set; }
        }

        public static void Run(string[] args)
        {
            if (args.Length < 2)
            {
                Console.Error.WriteLine("usage: sserr.Setup import-goals <airtable_goals.csv> [output.sql]");
                Environment.Exit(1);
            }

            var csvPath = args[1];
            var sqlPath = args.Length > 2
                ? args[2]
                : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(csvPath)), "goals_taxonomy.sql");

            var rows = readRows(csvPath);
            var nodes = buildNodes(rows);

            File.WriteAllText(sqlPath, generateSql(nodes, args.Contains("--sync-only")), new UTF8Encoding(false));

            Console.WriteLine("rows read          : {0}", rows.Count);
            Console.WriteLine("nodes written      : {0}", nodes.Count);
            Console.WriteLine("  current          : {0}", nodes.Count(e => !e.IsHistoric));
            Console.WriteLine("  historic         : {0}", nodes.Count(e => e.IsHistoric));
            Console.WriteLine("  renamed (alias)  : {0}", nodes.Count(e => e.FormerLabel != null));
            Console.WriteLine("max depth          : {0}", nodes.Max(e => e.Code.Split('-').Length));
            Console.WriteLine();
            Console.WriteLine("wrote {0}", sqlPath);
        }

        private static List<AirtableRow> readRows(string csvPath)
        {
            // CsvHelper 34 recovers from short and malformed rows by default, so the old
            // DetectColumnCountChanges / MissingFieldFound / BadDataFound settings are gone.
            var options = new CsvReaderOptions
            {
                HasHeader = true,
                OnRecordError = error => true
            };

            var rows = new List<AirtableRow>();

            using (var reader = new StreamReader(csvPath, Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
            using (var csv = CsvReader.Create(reader, options))
            {
                // CsvHelper 34 reads the header itself; calling ReadHeader() after a Read() would make the first row the header.
                while (csv.Read())
                {
                    var code = csv.GetString("goal_code");

                    if (string.IsNullOrWhiteSpace(code))
                    {
                        continue;
                    }

                    rows.Add(new AirtableRow
                    {
                        PreferredLabel = clean(csv.GetString("preferred_label")),
                        GoalCode = normalizeCode(code),
                        GoalStatus = (csv.GetString("goal_status") ?? string.Empty).Trim(),
                        RecordId = (csv.GetString("record_id") ?? string.Empty).Trim()
                    });
                }
            }

            return rows;
        }

        public static string normalizeCode(string code)
        {
            return string.Join("-", code.Trim().Split('-').Select(e => e.Trim().PadLeft(CodeSegmentWidth, '0')));
        }

        public static string clean(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }

            return value
                .Replace('’', '\'')
                .Replace('‘', '\'')
                .Replace('”', '"')
                .Replace('“', '"')
                .Replace('–', '-')
                .Replace('—', '-')
                .Replace("…", "...")
                .Trim();
        }

        private static List<GoalNode> buildNodes(List<AirtableRow> rows)
        {
            var nodes = new Dictionary<string, GoalNode>(StringComparer.Ordinal);

            foreach (var group in rows.GroupBy(e => e.GoalCode, StringComparer.Ordinal))
            {
                var current = group.FirstOrDefault(e => e.GoalStatus == CurrentStatus);
                var historic = group.Where(e => e.GoalStatus != CurrentStatus).ToList();

                if (group.Count(e => e.GoalStatus == CurrentStatus) > 1)
                {
                    Console.Error.WriteLine("warning: {0} has more than one current label; keeping '{1}'", group.Key, current.PreferredLabel);
                }

                var node = new GoalNode { Code = group.Key };

                if (current != null)
                {
                    node.Label = current.PreferredLabel;
                    node.ExternalId = current.RecordId;
                    node.IsHistoric = false;

                    node.FormerLabel = historic.Count == 1 ? historic[0].PreferredLabel : null;

                    if (historic.Count > 1)
                    {
                        Console.Error.WriteLine("warning: {0} has {1} retired labels; none kept as an alias", group.Key, historic.Count);
                    }
                }
                else
                {
                    node.Label = historic[0].PreferredLabel;
                    node.ExternalId = historic[0].RecordId;
                    node.IsHistoric = true;

                    if (historic.Count > 1)
                    {
                        Console.Error.WriteLine("warning: {0} has {1} rows and no current label; keeping '{2}'", group.Key, historic.Count, node.Label);
                    }
                }

                var lastSeparator = node.Code.LastIndexOf('-');
                node.ParentCode = lastSeparator < 0 ? null : node.Code.Substring(0, lastSeparator);

                nodes[node.Code] = node;
            }

            var ordered = nodes.Values.OrderBy(e => e.Code, StringComparer.Ordinal).ToList();

            for (var i = 0; i < ordered.Count; i++)
            {
                ordered[i].SortOrder = i + 1;
            }

            return ordered;
        }

        private static string quote(string value)
        {
            if (value == null)
            {
                return "NULL";
            }

            return "'" + value.Replace("\\", "\\\\").Replace("'", "''") + "'";
        }

        private static string generateSql(IList<GoalNode> nodes, bool syncOnly = false)
        {
            var sql = new StringBuilder();
            var set = "UNHEX('" + SetIdMySql + "')";
            var fieldType = "UNHEX('" + FieldTypeIdMySql + "')";

            sql.AppendLine("-- Goal taxonomy option set, generated by sserr.Setup import-goals.");
            sql.AppendLine("-- Re-runnable: existing options are matched on `code` and keep their `key`, because");
            sql.AppendLine("-- segment selections are stored as arrays of those integer keys.");
            sql.AppendLine("-- Do not hand-edit; regenerate from the Airtable export instead.");
            sql.AppendLine();

            if (!syncOnly)
            {
                sql.AppendLine("-- 1. Hierarchy columns on KeyValuePair. Every other option set leaves them NULL.");
                sql.AppendLine("--    Outside the transaction below: MySQL commits implicitly on DDL, so wrapping");
                sql.AppendLine("--    these would only make the rollback look safer than it is. Each step is");
                sql.AppendLine("--    guarded, so a partial run is fixed by running the script again.");
                appendAddColumn(sql, "parentKey", "int(11) DEFAULT NULL");
                appendAddColumn(sql, "code", "varchar(64) DEFAULT NULL");
                appendAddColumn(sql, "formerLabel", "varchar(767) DEFAULT NULL");
                appendAddColumn(sql, "isHistoric", "tinyint(1) DEFAULT NULL");
                appendAddColumn(sql, "externalId", "varchar(32) DEFAULT NULL");
                sql.AppendLine();

                sql.AppendLine("SET @x := (SELECT COUNT(*) FROM information_schema.statistics WHERE table_schema = DATABASE() AND table_name = 'KeyValuePair' AND index_name = 'IX_KeyValuePair_setId_code');");
                sql.AppendLine("SET @sql := IF(@x > 0, 'SELECT ''IX_KeyValuePair_setId_code exists.''', 'CREATE INDEX `IX_KeyValuePair_setId_code` ON `KeyValuePair` (`setId`, `code`)');");
                sql.AppendLine("PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;");
                sql.AppendLine();

            }
            sql.AppendLine("START TRANSACTION;");
            sql.AppendLine();

            sql.AppendLine("-- 2. The vocabulary set itself.");
            sql.AppendLine("INSERT IGNORE INTO `ControlledVocabularySets` ( `setId`, `title` ) VALUES ( " + set + ", 'Goals (Taxonomy)' );");
            sql.AppendLine();

            if (!syncOnly)
            {
                sql.AppendLine("-- 3. The writable goals control on the goal data object type.");
                sql.AppendLine("INSERT IGNORE INTO `FieldTypes`");
                sql.AppendLine("( `id`, `key`, `templateGuid`, `label`, `disabled`, `hidden`, `required`, `fullTextSearchable`, `order`, `controlType`, `type`, `optionSet`, `pattern`, `inlineStyle`, `identity`, `ObjectTypeid`, `queryText` )");
                sql.AppendLine("VALUES");
                sql.AppendLine("( " + fieldType + ", 'taxonomyGoals', NULL, 'Primary Goals', 0, 0, 0, 0, 1, 6, 0, " + set + ", NULL, '{ \"grid-column\": \"1 / 4\", \"grid-row\": \"1 / auto\" }', 1, UNHEX('" + GoalObjectTypeMySql + "'), NULL );");
                sql.AppendLine();

                sql.AppendLine("-- 4. The legacy sets stay for audit, but nothing writes to them again.");
                sql.AppendLine("UPDATE `FieldTypes` SET `disabled` = 1, `label` = 'Primary (Previously Tagged)',   `order` = 10, `inlineStyle` = '{ \"grid-column\": \"1 / 4\", \"grid-row\": \"2 / auto\" }' WHERE `id` = UNHEX('885FD55A6B27DA408CFADC61505431BE');");
                sql.AppendLine("UPDATE `FieldTypes` SET `disabled` = 1, `label` = 'Secondary (Previously Tagged)', `order` = 11, `inlineStyle` = '{ \"grid-column\": \"1 / 4\", \"grid-row\": \"3 / auto\" }' WHERE `id` = UNHEX('580FF222CF1BFE4D9EF3413417A53589');");
                sql.AppendLine();

                appendSearchSurfaces(sql);

            }
            sql.AppendLine("-- 5. Staged taxonomy, one row per node. Path labels are computed in SQL, not stored here.");
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `goal_taxonomy_import`;");
            sql.AppendLine("CREATE TEMPORARY TABLE `goal_taxonomy_import` (");
            sql.AppendLine("  `code`        varchar(64)   NOT NULL,");
            sql.AppendLine("  `parentCode`  varchar(64)   NULL,");
            sql.AppendLine("  `label`       varchar(767)  NOT NULL,");
            sql.AppendLine("  `formerLabel` varchar(767)  NULL,");
            sql.AppendLine("  `isHistoric`  tinyint(1)    NOT NULL,");
            sql.AppendLine("  `externalId`  varchar(32)   NOT NULL,");
            sql.AppendLine("  `sortOrder`   int(11)       NOT NULL,");
            sql.AppendLine("  PRIMARY KEY (`code`)");
            sql.AppendLine(") ENGINE=InnoDB DEFAULT CHARSET=latin1;");
            sql.AppendLine();

            const int batchSize = 200;

            for (var offset = 0; offset < nodes.Count; offset += batchSize)
            {
                var batch = nodes.Skip(offset).Take(batchSize).ToList();

                sql.AppendLine("INSERT INTO `goal_taxonomy_import` ( `code`, `parentCode`, `label`, `formerLabel`, `isHistoric`, `externalId`, `sortOrder` ) VALUES");

                for (var i = 0; i < batch.Count; i++)
                {
                    var node = batch[i];

                    sql.AppendFormat("( {0}, {1}, {2}, {3}, {4}, {5}, {6} ){7}",
                        quote(node.Code),
                        quote(node.ParentCode),
                        quote(node.Label),
                        quote(node.FormerLabel),
                        node.IsHistoric ? 1 : 0,
                        quote(node.ExternalId),
                        node.SortOrder,
                        i == batch.Count - 1 ? ";" : ",");

                    sql.AppendLine();
                }

                sql.AppendLine();
            }

            sql.AppendLine("-- 6. Relabel what we already have. The key never moves. Path labels are computed on the");
            sql.AppendLine("--    fly from parentKey (see vw_KeyValuePairPath), never stored, so they can't drift.");
            sql.AppendLine("UPDATE `KeyValuePair` k");
            sql.AppendLine("JOIN `goal_taxonomy_import` i ON i.`code` = k.`code` AND k.`setId` = " + set);
            sql.AppendLine("SET k.`value`       = i.`label`,");
            sql.AppendLine("    k.`formerLabel` = i.`formerLabel`,");
            sql.AppendLine("    k.`isHistoric`  = i.`isHistoric`,");
            sql.AppendLine("    k.`externalId`  = i.`externalId`,");
            sql.AppendLine("    k.`order`       = i.`sortOrder`,");
            sql.AppendLine("    k.`isActive`    = 1");
            sql.AppendLine("WHERE k.`setId` = " + set + ";");
            sql.AppendLine();

            sql.AppendLine("-- 7. Append nodes we have never seen, continuing the key sequence.");
            sql.AppendLine("SET @nextKey := COALESCE( (SELECT MAX(CAST(`key` AS UNSIGNED)) FROM `KeyValuePair` WHERE `setId` = " + set + "), 0 );");
            sql.AppendLine();
            sql.AppendLine("INSERT INTO `KeyValuePair`");
            sql.AppendLine("( `setId`, `order`, `key`, `value`, `FieldTypeid`, `isActive`, `description`, `optionKey`, `code`, `parentKey`, `formerLabel`, `isHistoric`, `externalId` )");
            sql.AppendLine("SELECT " + set + ", i.`sortOrder`, (@nextKey := @nextKey + 1), i.`label`, " + fieldType + ", 1, NULL, NULL, i.`code`, NULL, i.`formerLabel`, i.`isHistoric`, i.`externalId`");
            sql.AppendLine("FROM `goal_taxonomy_import` i");
            sql.AppendLine("LEFT JOIN `KeyValuePair` k ON k.`setId` = " + set + " AND k.`code` = i.`code`");
            sql.AppendLine("WHERE k.`code` IS NULL");
            sql.AppendLine("ORDER BY i.`sortOrder`;");
            sql.AppendLine();

            sql.AppendLine("-- 8. Resolve the tree now that every node has a key.");
            sql.AppendLine("UPDATE `KeyValuePair` child");
            sql.AppendLine("JOIN `goal_taxonomy_import` i ON i.`code` = child.`code` AND child.`setId` = " + set);
            sql.AppendLine("JOIN `KeyValuePair` parent ON parent.`setId` = child.`setId` AND parent.`code` = i.`parentCode`");
            sql.AppendLine("SET child.`parentKey` = CAST(parent.`key` AS UNSIGNED)");
            sql.AppendLine("WHERE child.`setId` = " + set + ";");
            sql.AppendLine();
            sql.AppendLine("UPDATE `KeyValuePair` k");
            sql.AppendLine("JOIN `goal_taxonomy_import` i ON i.`code` = k.`code` AND k.`setId` = " + set);
            sql.AppendLine("SET k.`parentKey` = NULL");
            sql.AppendLine("WHERE k.`setId` = " + set + " AND i.`parentCode` IS NULL;");
            sql.AppendLine();

            sql.AppendLine("-- 9. Retire anything the export dropped. Never delete: segments hold the key. Nodes added by hand in the admin screen have no code, so they are not 'dropped' and are left alone.");
            sql.AppendLine("--    The dropped nodes are collected first and only those are checked for use, so the (large)");
            sql.AppendLine("--    Fields table is searched once per dropped node and not at all when nothing was dropped.");
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `goal_taxonomy_retire`;");
            sql.AppendLine("CREATE TEMPORARY TABLE `goal_taxonomy_retire` ( `key` int(11) NOT NULL, `inUse` tinyint(1) NOT NULL DEFAULT 0, PRIMARY KEY (`key`) ) ENGINE=InnoDB;");
            sql.AppendLine("INSERT INTO `goal_taxonomy_retire` ( `key` )");
            sql.AppendLine("SELECT k.`key` FROM `KeyValuePair` k");
            sql.AppendLine("LEFT JOIN `goal_taxonomy_import` i ON i.`code` = k.`code`");
            sql.AppendLine("WHERE k.`setId` = " + set + " AND k.`code` IS NOT NULL AND i.`code` IS NULL AND k.`isActive` = 1;");
            sql.AppendLine("UPDATE `goal_taxonomy_retire` r SET r.`inUse` = 1");
            sql.AppendLine("WHERE EXISTS ( SELECT 1 FROM `Fields` f JOIN `FieldTypes` ft ON ft.`id` = f.`FieldTypeid`");
            sql.AppendLine("               WHERE ft.`optionSet` = " + set + " AND f.`value` REGEXP CONCAT('(^|[^0-9])', r.`key`, '([^0-9]|$)') );");
            sql.AppendLine("UPDATE `KeyValuePair` k");
            sql.AppendLine("JOIN `goal_taxonomy_retire` r ON r.`key` = k.`key` AND r.`inUse` = 0");
            sql.AppendLine("SET k.`isActive` = 0");
            sql.AppendLine("WHERE k.`setId` = " + set + ";");
            sql.AppendLine();
            sql.AppendLine("-- 9b. Dropped from Airtable but still used by records, so left active. Review in Airtable.");
            sql.AppendLine("SELECT 'dropped from Airtable, still in use' AS `note`, k.`key`, k.`code`, k.`value`");
            sql.AppendLine("FROM `KeyValuePair` k");
            sql.AppendLine("JOIN `goal_taxonomy_retire` r ON r.`key` = k.`key` AND r.`inUse` = 1");
            sql.AppendLine("WHERE k.`setId` = " + set + ";");
            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `goal_taxonomy_retire`;");
            sql.AppendLine();

            sql.AppendLine("DROP TEMPORARY TABLE IF EXISTS `goal_taxonomy_import`;");
            sql.AppendLine();

            if (!syncOnly)
            {
                appendFieldBackfill(sql);
            }

            sql.AppendLine("COMMIT;");

            return sql.ToString();
        }

        private static void appendFieldBackfill(StringBuilder sql)
        {
            sql.AppendLine("-- 10. Goal objects created before this field existed have no `Fields` row for it at");
            sql.AppendLine("--     all (GetDataObject inner-joins Fields to FieldTypes, so a FieldType with zero rows");
            sql.AppendLine("--     for a given object never appears on that object's edit form - the taxonomy picker");
            sql.AppendLine("--     is simply absent, not empty). Give every existing Goal an empty stub row so the");
            sql.AppendLine("--     control shows up and can be saved through normally, same as it does on a Goal");
            sql.AppendLine("--     created after this field existed. Re-runnable: only touches goals still missing it.");
            sql.AppendLine("INSERT INTO `Fields` ( `FieldTypeid`, `DataObjectid`, `id`, `value` )");
            sql.AppendLine("SELECT UNHEX('" + FieldTypeIdMySql + "'), g.`id`,");
            sql.AppendLine("       UNHEX(CONCAT(");
            sql.AppendLine("           SUBSTRING(g.`newId`, 7, 2), SUBSTRING(g.`newId`, 5, 2), SUBSTRING(g.`newId`, 3, 2), SUBSTRING(g.`newId`, 1, 2),");
            sql.AppendLine("           SUBSTRING(g.`newId`, 11, 2), SUBSTRING(g.`newId`, 9, 2),");
            sql.AppendLine("           SUBSTRING(g.`newId`, 15, 2), SUBSTRING(g.`newId`, 13, 2),");
            sql.AppendLine("           SUBSTRING(g.`newId`, 17, 16)");
            sql.AppendLine("       )),");
            sql.AppendLine("       NULL");
            sql.AppendLine("FROM (");
            sql.AppendLine("    SELECT d.`id`, REPLACE(UUID(), '-', '') AS `newId`");
            sql.AppendLine("    FROM `DataObjects` d");
            sql.AppendLine("    WHERE d.`templateId` = UNHEX('" + GoalObjectTypeMySql + "')");
            sql.AppendLine("    AND d.`status` = 1");
            sql.AppendLine("    AND NOT EXISTS (");
            sql.AppendLine("        SELECT 1 FROM `Fields` f");
            sql.AppendLine("        WHERE f.`DataObjectid` = d.`id` AND f.`FieldTypeid` = UNHEX('" + FieldTypeIdMySql + "')");
            sql.AppendLine("    )");
            sql.AppendLine(") g;");
            sql.AppendLine();
        }

        private static string mySqlGuidToDotNet(string column)
        {
            return string.Format(@"LOWER(CONCAT(
                    MID(HEX({0}), 7,2), MID(HEX({0}), 5,2), MID(HEX({0}), 3,2), LEFT(HEX({0}), 2), '-',
                    MID(HEX({0}), 11,2), MID(HEX({0}), 9,2), '-',
                    MID(HEX({0}), 15,2), MID(HEX({0}), 13,2), '-',
                    MID(HEX({0}), 17,4), '-',
                    RIGHT(HEX({0}), 12)))", column);
        }

        private static string keyListContains(string valueColumn, string keyExpression)
        {
            return string.Format("REPLACE(REPLACE(REPLACE({0}, ' ', ''), '[', ','), ']', ',') LIKE CONCAT('%,', {1}, ',%')",
                valueColumn, keyExpression);
        }

        private static string escapeForQueryText(string sql)
        {
            return sql.Replace("'", "''");
        }

        private static string segmentFilterQuery()
        {
            return string.Format(@"
    SELECT DataObjectId AS id
    FROM `Fields` f
    WHERE f.`FieldTypeid` = UNHEX('{1}')
    AND f.`value` IN (
        SELECT CONVERT( {2} USING latin1 ) AS `DataObjectId`
        FROM DataObjects dataObjs
        LEFT OUTER JOIN `Fields` fPrimary   ON fPrimary.FieldTypeid   = UNHEX('{3}') AND fPrimary.DataObjectid   = dataObjs.id
        WHERE dataObjs.status = 1
        AND dataObjs.templateId = UNHEX('{4}')
        AND (dataObjs.Collectionsilo = UNHEX('{5}') OR dataObjs.Collectionsilo IS NULL)
        AND EXISTS (
            SELECT 1
            FROM `KeyValuePair` selected
            INNER JOIN `KeyValuePair` node
                ON node.`setId` = selected.`setId`
               AND ( node.`code` = selected.`code` OR node.`code` LIKE CONCAT(selected.`code`, '-%') )
            WHERE selected.`setId` = UNHEX('{0}')
            AND selected.`key` = '{{0}}'
            AND {6}
        )
        GROUP BY dataObjs.id
    )
",
                SetIdMySql,
                SegmentGoalsRefMySql,
                mySqlGuidToDotNet("dataObjs.id"),
                FieldTypeIdMySql,
                GoalObjectTypeMySql,
                SegmentCollectionSiloMySql,
                keyListContains("fPrimary.`value`", "node.`key`"));
        }

        private static string segmentColumnQuery()
        {
            return string.Format(@"
    SELECT
        LOWER(CONCAT(
                MID(HEX(s.`origId`), 7,2),
                MID(HEX(s.`origId`), 5,2),
                MID(HEX(s.`origId`), 3,2),
                LEFT(HEX(s.`origId`), 2),'-',
                MID(HEX(s.`origId`), 11,2),
                MID(HEX(s.`origId`), 9,2),'-',
                MID(HEX(s.`origId`), 15,2),
                MID(HEX(s.`origId`), 13,2),'-',
                MID(HEX(s.`origId`), 17,4), '-',
                RIGHT(HEX(s.`origId`), 12))) AS id,
           CONVERT( GetTaxonomyGoalPaths( COALESCE(fPrimary.`value`, '') ) USING latin1 ) AS `value`
    FROM DataObjects dataObjs
    LEFT OUTER JOIN `Fields` fPrimary   ON fPrimary.FieldTypeid   = UNHEX('{0}') AND fPrimary.DataObjectid   = dataObjs.id
    INNER JOIN (
        SELECT f.DataObjectid AS `origId`,
               UNHEX(CONCAT(
                   SUBSTRING(REPLACE(f.`value`, '-', ''), 7, 2),
                   SUBSTRING(REPLACE(f.`value`, '-', ''), 5, 2),
                   SUBSTRING(REPLACE(f.`value`, '-', ''), 3, 2),
                   SUBSTRING(REPLACE(f.`value`, '-', ''), 1, 2),
                   SUBSTRING(REPLACE(f.`value`, '-', ''), 11, 2),
                   SUBSTRING(REPLACE(f.`value`, '-', ''), 9, 2),
                   SUBSTRING(REPLACE(f.`value`, '-', ''), 15, 2),
                   SUBSTRING(REPLACE(f.`value`, '-', ''), 13, 2),
                   SUBSTRING(REPLACE(f.`value`, '-', ''), 17, 17)
               )) AS `DataObjectId`
        FROM `Fields` f
        WHERE f.FieldTypeid = UNHEX('{1}')
        AND f.DataObjectid IN ( {{0}} )
    ) AS s ON s.`DataObjectId` = dataObjs.id
    WHERE dataObjs.status = 1
    AND dataObjs.templateId = UNHEX('{2}')
    AND (dataObjs.Collectionsilo = UNHEX('{3}') OR dataObjs.Collectionsilo IS NULL)
",
                FieldTypeIdMySql,
                SegmentGoalsRefMySql,
                GoalObjectTypeMySql,
                SegmentCollectionSiloMySql);
        }

        private static string advancedSearchQuery()
        {
            return string.Format(@"
    SELECT sf.`DataObjectid`
    FROM (
        SELECT `DotNetDataObjectid` AS `DataObjectId`
        FROM Fields gf
        WHERE gf.FieldTypeid = UNHEX('{1}')
        AND EXISTS (
            SELECT 1
            FROM `KeyValuePair` selected
            INNER JOIN `KeyValuePair` node
                ON node.`setId` = selected.`setId`
               AND ( node.`code` = selected.`code` OR node.`code` LIKE CONCAT(selected.`code`, '-%') )
            WHERE selected.`setId` = UNHEX('{0}')
            AND selected.`key` = '{{0}}'
            AND {2}
        )
    ) AS s
    INNER JOIN Fields sf ON s.`DataObjectId` = sf.`value` AND sf.FieldTypeid = UNHEX('{3}')
",
                SetIdMySql,
                FieldTypeIdMySql,
                keyListContains("gf.`value`", "node.`key`"),
                SegmentGoalsRefMySql);
        }

        private static void appendSearchSurfaces(StringBuilder sql)
        {
            var set = "UNHEX('" + SetIdMySql + "')";

            sql.AppendLine("-- 4a. Segment filter and grid column.");
            sql.AppendLine("INSERT IGNORE INTO `FieldTypes`");
            sql.AppendLine("( `id`, `key`, `templateGuid`, `label`, `disabled`, `hidden`, `required`, `fullTextSearchable`, `order`, `controlType`, `type`, `optionSet`, `pattern`, `inlineStyle`, `identity`, `ObjectTypeid`, `queryText` )");
            sql.AppendLine("VALUES");
            sql.AppendLine("( UNHEX('" + SegmentFilterFieldTypeIdMySql + "'), 'taxonomyGoalsFilter', NULL, 'Goal Filter', 0, 0, 0, 0, 1, 667, 0, " + set + ", NULL, NULL, 1, UNHEX('" + SegmentObjectTypeMySql + "'), '" + escapeForQueryText(segmentFilterQuery()) + "' ),");
            sql.AppendLine("( UNHEX('" + SegmentColumnFieldTypeIdMySql + "'), 'taxonomyGoalColumn', NULL, 'Taxonomy Goals', 0, 0, 0, 0, 1, 666, 0, NULL, NULL, NULL, 1, UNHEX('" + SegmentObjectTypeMySql + "'), '" + escapeForQueryText(segmentColumnQuery()) + "' );");
            sql.AppendLine();

            // INSERT IGNORE is a no-op once these rows exist, so a fixed queryText (e.g. the id
            // column byte-order bug) needs an explicit UPDATE to actually reach an environment
            // that already ran an earlier version of this script.
            sql.AppendLine("UPDATE `FieldTypes` SET `queryText` = '" + escapeForQueryText(segmentFilterQuery()) + "' WHERE `id` = UNHEX('" + SegmentFilterFieldTypeIdMySql + "');");
            sql.AppendLine("UPDATE `FieldTypes` SET `queryText` = '" + escapeForQueryText(segmentColumnQuery()) + "' WHERE `id` = UNHEX('" + SegmentColumnFieldTypeIdMySql + "');");
            sql.AppendLine();

            sql.AppendLine("-- 4b. Advanced search.");
            sql.AppendLine("DELETE FROM `advanced_search_columns` WHERE `Id` = UNHEX('" + AdvancedSearchColumnIdMySql + "');");
            sql.AppendLine("INSERT INTO `advanced_search_columns`");
            sql.AppendLine("( `Id`, `SearchId`, `DataType`, `ControlType`, `Name`, `SetId`, `Query` )");
            sql.AppendLine("VALUES");
            sql.AppendLine("( UNHEX('" + AdvancedSearchColumnIdMySql + "'), " + SegmentSearchId + ", 8, 'category', 'Goal', " + set + ", '" + escapeForQueryText(advancedSearchQuery()) + "' );");
            sql.AppendLine();
        }

        private static void appendAddColumn(StringBuilder sql, string column, string definition)
        {
            sql.AppendLine("SET @x := (SELECT COUNT(*) FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = 'KeyValuePair' AND column_name = '" + column + "');");
            sql.AppendLine("SET @sql := IF(@x > 0, 'SELECT ''KeyValuePair." + column + " exists.''', 'ALTER TABLE `KeyValuePair` ADD `" + column + "` " + definition + "');");
            sql.AppendLine("PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;");
        }
    }
}