using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<DataObject> GetDataObjectsWithLike(Guid objectTypeId, IList<Tuple<Guid, string, int, int>> fieldTypeValues, bool getQueryFields = false, int depth = 0)
        {
            return GetDataObjectsWithLike(objectTypeId, fieldTypeValues, getQueryFields, depth, null, null, out int total);
        }

        // One page of the same search, in a stable order, with the total number of matches. A large result does not
        // fit in one Lambda response (6 MB), so the client asks for it a page at a time.
        public IEnumerable<DataObject> GetDataObjectsWithLike(Guid objectTypeId, IList<Tuple<Guid, string, int, int>> fieldTypeValues, bool getQueryFields, int depth, int? offset, int? limit, out int total)
        {
            var oti = ConvertGuidForMySql(objectTypeId);

            var likes = new List<string>();
            var inners = new List<string>();
            var random = new Random();

            foreach (var t in fieldTypeValues)
            {
                var fti = ConvertGuidForMySql(t.Item1);

                if (t.Item3 == 2)
                {
                    // Picking a parent in a hierarchical set (English) also matches its children (Ugandan English).
                    var optionSet = FieldTypes.Where(e => e.id == t.Item1).Select(e => e.optionSet).FirstOrDefault();
                    var keys = optionSet.HasValue && int.TryParse(t.Item2, out int selectedKey)
                        ? expandWithDescendants(optionSet.Value, new List<int> { selectedKey })
                        : null;
                    var values = keys != null && keys.Count > 1 ? "`value` IN ('" + string.Join("','", keys) + "')" : "`value` = '" + t.Item2.Replace("'", "''") + "'";

                    likes.Add("d.id IN (SELECT DataObjectid FROM Fields WHERE `FieldTypeid` = " + fti + " AND " + values + " GROUP BY DataObjectId)");
                }
                else if (t.Item3 == (int)FieldControlType.searchquery)
                {
                    var value = t.Item4 == (int)FieldTextBoxType.multi ? "'" + string.Join("','", t.Item2.Split("::", StringSplitOptions.RemoveEmptyEntries)) + "'" : t.Item2.Replace("'", "''");
                    var field = FieldTypes.Where(e => e.id == t.Item1).FirstOrDefault();

                    if (field != null && !string.IsNullOrWhiteSpace(field.queryText))
                    {
                        var letter = getLetter(random);

                        inners.Add(string.Format("INNER JOIN ( {0} ) {1} ON {1}.id = d.id", string.Format(field.queryText, value), letter));
                    }
                }
                else if (t.Item1 == new Guid("72311337-4f4f-ea11-bf57-129d27a4875a") && t.Item2 == "null")
                {
                    likes.Add("d.id IN (SELECT DataObjectid FROM Fields WHERE `FieldTypeid` = " + fti + " AND `value` IS NULL GROUP BY DataObjectId)");
                }
                else if (t.Item3 == 11 || (t.Item3 == 4 && t.Item4 == 3))
                {
                    likes.Add("d.id IN (SELECT DataObjectid FROM Fields WHERE `FieldTypeid` = " + fti + " AND `value` = " + t.Item2.Replace("'", "''") + " GROUP BY DataObjectId)");
                }
                else if (t.Item3 == (int)FieldControlType.multiselect || t.Item3 == (int)FieldControlType.inlinemultiselect)
                {
                    // The filter sends the picked keys comma-separated. In a hierarchical set (Language) a picked parent
                    // also matches records tagged with any of its children; the stored value is an array of keys.
                    var optionSet = FieldTypes.Where(e => e.id == t.Item1).Select(e => e.optionSet).FirstOrDefault();
                    var picked = t.Item2.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => int.TryParse(x.Trim(), out int k) ? (int?)k : null).ToList();
                    var keys = optionSet.HasValue && picked.Count > 0 && picked.All(k => k.HasValue)
                        ? expandWithDescendants(optionSet.Value, picked.Select(k => k.Value).ToList())
                        : null;

                    if (keys != null)
                    {
                        likes.Add("d.id IN (SELECT DataObjectid FROM Fields WHERE `FieldTypeid` = " + fti + " AND `value` REGEXP '(^|[^0-9])(" + string.Join("|", keys) + ")([^0-9]|$)' GROUP BY DataObjectId)");
                    }
                    else
                    {
                        likes.Add("d.id IN (SELECT DataObjectid FROM Fields WHERE `FieldTypeid` = " + fti + " AND `value` LIKE '%" + t.Item2.Replace("'", "''") + "%' GROUP BY DataObjectId)");
                    }
                }
                else
                {
                    likes.Add("d.id IN (SELECT DataObjectid FROM Fields WHERE `FieldTypeid` = " + fti + " AND `value` LIKE '%" + t.Item2.Replace("'", "''") + "%' GROUP BY DataObjectId)");
                }
            }

            var predicate = "d.templateId = " + oti + (likes.Count > 0 ? " AND " + string.Join(" AND ", likes) : "");

            return _loadDataObjects(predicate, false, getQueryFields, out total, depth, false, limit, string.Join(" ", inners), false, offset);
        }

        public IEnumerable<DataObject> GetDataObjectsWithLike(Guid objectTypeId, string[] likeFields, bool getQueryFields = false, int depth = 0)
        {
            var random = new Random();
            var letter = getLetter(random);
            var likes = new List<string>();
            var goalLikes = new List<string>();

            foreach (var s in likeFields)
            {
                var term = s.Replace("'", "''");

                likes.Add(" f.`value` LIKE '%" + term + "%' ");
                goalLikes.Add(" kvpPath.`pathLabel` LIKE '%" + term + "%' ");
            }

            // Goals live on a referenced object as arrays of option keys, so a plain LIKE over Fields.value can
            // never match a goal by name. Resolve the term to the taxonomy nodes whose breadcrumb matches it
            // first (a handful of rows), and only then look at goal fields. Joining every taxonomy node to every
            // goal field in one statement (REPLACE(...) LIKE '%,key,%') cannot use an index and took over 30
            // seconds whatever the term, which the API Gateway answered with a 504. A term that matches no
            // node, the usual case, adds nothing to the search.
            var goalBranch = "";
            var goalKeys = getMatchingGoalKeys(goalLikes);

            if (goalKeys.Count > 0)
            {
                goalBranch = string.Format(@"
                    UNION
                    SELECT sf.DataObjectid AS `id`
                    FROM Fields gf
                    INNER JOIN Fields sf ON sf.`value` = gf.DotNetDataObjectid AND sf.FieldTypeid = {0}
                    INNER JOIN FieldTypes sft ON sf.FieldTypeid = sft.id AND sft.ObjectTypeid = {1}
                    WHERE gf.FieldTypeid = {2}
                      AND REPLACE(REPLACE(REPLACE(gf.`value`, ' ', ''), '[', ','), ']', ',') REGEXP '{3}'",
                    TableFields.Segment.Goals.Unhex,
                    ConvertGuidForMySql(objectTypeId),
                    TableFields.Goal.TaxonomyGoals.Unhex,
                    "," + "(" + string.Join("|", goalKeys) + ")" + ",");
            }

            var inner = string.Format(@"
                INNER JOIN (
	                SELECT f.DataObjectid AS `id`
                    FROM Fields f
                    INNER JOIN FieldTypes ft ON f.FieldTypeid = ft.id AND ft.ObjectTypeid = {0}
                    WHERE {1}
                    UNION
                    SELECT f.DataObjectid AS `id`
                    FROM Fields t
                    INNER JOIN Fields f ON t.`value` = f.DotNetDataObjectid AND {1}
                    INNER JOIN FieldTypes ft ON f.FieldTypeid = UNHEX( CONCAT(
					                    SUBSTRING(UPPER(REPLACE(ft.`templateGuid`, '-', '')), 7, 2),
					                    SUBSTRING(UPPER(REPLACE(ft.`templateGuid`, '-', '')), 5, 2),
					                    SUBSTRING(UPPER(REPLACE(ft.`templateGuid`, '-', '')), 3, 2),
					                    SUBSTRING(UPPER(REPLACE(ft.`templateGuid`, '-', '')), 1, 2),
					                    SUBSTRING(UPPER(REPLACE(ft.`templateGuid`, '-', '')), 11, 2),
					                    SUBSTRING(UPPER(REPLACE(ft.`templateGuid`, '-', '')), 9, 2),
					                    SUBSTRING(UPPER(REPLACE(ft.`templateGuid`, '-', '')), 15, 2),
					                    SUBSTRING(UPPER(REPLACE(ft.`templateGuid`, '-', '')), 13, 2),
					                    SUBSTRING(UPPER(REPLACE(ft.`templateGuid`, '-', '')), 17, 17)
			                          ))
	                    AND ft.ObjectTypeid = {0} AND ft.controlType = 18
                    {3}
                ) {2} ON {2}.id = d.id
            ",
                ConvertGuidForMySql(objectTypeId),
                string.Join(" AND ", likes),
                letter,
                goalBranch);

            var predicate = string.Format("d.templateId = {0}", ConvertGuidForMySql(objectTypeId));

            return _loadDataObjects(predicate, false, getQueryFields, out int count, depth, false, null, inner);
        }


        // The given keys plus the keys of every node below them, or null when the set is flat or the lookup fails, so
        // callers keep the exact-match search they had before.
        private List<int> expandWithDescendants(Guid optionSet, IList<int> selected)
        {
            if (selected.Count == 0)
            {
                return null;
            }

            try
            {
                using (var conn = CreateConnection())
                {
                    conn.Open();

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandTimeout = 10;
                        cmd.CommandText = string.Format(@"
                            SELECT COUNT(*) FROM `KeyValuePair` WHERE `setId` = {0} AND `parentKey` IS NOT NULL", ConvertGuidForMySql(optionSet));

                        if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                        {
                            return null;
                        }

                        cmd.CommandText = string.Format(@"
                            WITH RECURSIVE tree AS (
                                SELECT `key` FROM `KeyValuePair` WHERE `setId` = {0} AND `key` IN ({1})
                                UNION ALL
                                SELECT k.`key` FROM `KeyValuePair` k INNER JOIN tree t ON k.`parentKey` = t.`key` WHERE k.`setId` = {0}
                            )
                            SELECT DISTINCT `key` FROM tree",
                            ConvertGuidForMySql(optionSet), string.Join(",", selected));

                        var keys = new List<int>(selected);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var found = Convert.ToInt32(reader.GetValue(0));

                                if (!keys.Contains(found))
                                {
                                    keys.Add(found);
                                }
                            }
                        }

                        return keys;
                    }
                }
            }
            catch (Exception ex)
            {
                Amazon.Lambda.Core.LambdaLogger.Log($"WARN=hierarchical filter skipped, could not resolve child options: {ex.Message}");

                return null;
            }
        }

        // Keys of the active goal taxonomy nodes whose breadcrumb matches every term. Never throws: goal search is
        // a nicety, so if this lookup fails or is slow the rest of the search still has to work.
        private List<int> getMatchingGoalKeys(IList<string> goalLikes)
        {
            var keys = new List<int>();

            try
            {
                using (var conn = CreateConnection())
                {
                    conn.Open();

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandTimeout = 10;
                        cmd.CommandText = string.Format(@"
                            SELECT kvp.`key`
                            FROM `KeyValuePair` kvp
                            LEFT JOIN `vw_KeyValuePairPath` kvpPath ON kvpPath.`setId` = kvp.`setId` AND kvpPath.`key` = kvp.`key`
                            WHERE kvp.`setId` = {0} AND kvp.`isActive` = 1 AND {1}",
                            TableFields.Goal.TaxonomyOptionSet.Unhex,
                            string.Join(" AND ", goalLikes));

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                keys.Add(Convert.ToInt32(reader.GetValue(0)));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Amazon.Lambda.Core.LambdaLogger.Log($"WARN=goal search skipped, could not resolve matching taxonomy nodes: {ex.Message}");

                return new List<int>();
            }

            return keys;
        }

        private string getLetter(Random random, int length = 2)
        {
            // This method returns a random lowercase letter.
            // ... Between 'a' and 'z' inclusize.
            var builder = new StringBuilder();

            for (var i = 0; i < length; i++)
            {
                int num = random.Next(0, 26); // Zero to 25
                builder.Append((char)('a' + num));
            }

            return builder.ToString();
        }
    }
}
