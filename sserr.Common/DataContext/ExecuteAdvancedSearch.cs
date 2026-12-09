//using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<DataObject> ExecuteAdvancedSearch(Guid objectTypeId, sserr.Common.Objects.QueryElement query, out int count, int limit = 3000, int timeout = 10000, bool getQueryFields = false, int depth = 0)
        {
            var fieldQueryDict = new Dictionary<Guid, Tuple<int, string>>();

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    var fieldGuids = query.GetAllFieldIds();

                    //get all field Guids

                    cmd.CommandText = string.Format(@"

                                SELECT LOWER(CONCAT(
	                                            MID(HEX(`Id`), 7,2),
	                                            MID(HEX(`Id`), 5,2),
	                                            MID(HEX(`Id`), 3,2),
	                                            LEFT(HEX(`Id`), 2),'-',
	                                            MID(HEX(`Id`), 11,2),
	                                            MID(HEX(`Id`), 9,2),'-',
	                                            MID(HEX(`Id`), 15,2),
	                                            MID(HEX(`Id`), 13,2),'-',
	                                            MID(HEX(`Id`), 17,4), '-', 
	                                            RIGHT(HEX(`Id`), 12))) as `Id`,
                                       `DataType`, 
                                       `Query` 
                                       FROM  `advanced_search_columns` 
                                       WHERE `Id` IN ( {0} );

                    ", string.Join(',', fieldGuids.Select(ConvertGuidForMySql)));

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            if (!result.IsDBNull(0) && Guid.TryParse(result.GetStringLoose(0), out Guid fieldId) &&
                                !result.IsDBNull(1))
                            {
                                var dataTypeId = GetSafeInt(result, 1);
                                var fieldQuery = result.IsDBNull(2) ? null : result.GetStringLoose(2);
                                var entry = new Tuple<int, string>(dataTypeId, fieldQuery);

                                // advanced_search_columns has no unique key on Id, so an environment can
                                // accumulate duplicate rows for a field (e.g. the seed applied more than
                                // once). A raw Add() throws "An item with the same key has already been
                                // added" and 500s the entire search. Keep the first row (duplicates should
                                // be identical) and log only when a duplicate actually disagrees, so the
                                // offending data can be cleaned up.
                                if (fieldQueryDict.TryGetValue(fieldId, out var existing))
                                {
                                    if (!Equals(existing, entry))
                                    {
                                        Amazon.Lambda.Core.LambdaLogger.Log(
                                            $"ExecuteAdvancedSearch: duplicate advanced_search_columns row for field {fieldId} " +
                                            $"with a differing definition; keeping first. kept=({existing.Item1},{existing.Item2}) " +
                                            $"ignored=({entry.Item1},{entry.Item2})");
                                    }
                                }
                                else
                                {
                                    fieldQueryDict.Add(fieldId, entry);
                                }
                            }
                        }
                    }
                }
            }

            //var sql = string.Format(@"SELECT /*+ MAX_EXECUTION_TIME({0}) */ * FROM DataObjects 
            //            WHERE templateId = UNHEX('{1}') 
            //            AND Id IN (
            //             SELECT DataObjectid 
            //                FROM Fields 
            //                WHERE {2}
            //            ) LIMIT {3}", timeout, getGuidForMySql(objectTypeId), query.ToString(fieldQueryDict), limit);

            //Amazon.Lambda.Core.LambdaLogger.Log(Convert.ToBase64String(Encoding.UTF8.GetBytes(sql)));

            //var dos = DataObjects.FromSqlRaw(sql);

            var predicate = string.Format(@"
                templateId = {0} AND id IN (
	                SELECT DataObjectid 
                    FROM Fields 
                    WHERE {1}
                )
            ", ConvertGuidForMySql(objectTypeId), query.ToString(fieldQueryDict));

            return _loadDataObjects(predicate, false, getQueryFields, out count, depth, false, limit);
        }
    }
}
