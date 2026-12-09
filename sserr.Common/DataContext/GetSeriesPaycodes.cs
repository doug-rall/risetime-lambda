using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<IEnumerable<string>> GetSeriesPaycodes(Guid seriesId)
        {
            var retList = new List<IEnumerable<string>>();

            var seriesIdParam = new MySqlParameter("@seriesId", MySqlDbType.String);
            seriesIdParam.Value = getGuidForMySql(seriesId);

            using (var conn = CreateConnection())
            {
                conn.Open();

                //Rate Category|Function|Paycode
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT rate.`value` AS `rate`,
                               COALESCE(func.`value`, '') AS `function`,
                               paycode.`value` AS `paycode`
                        FROM SeriesPaycodes sp
                        LEFT JOIN KeyValuePair rate ON rate.setId = UNHEX('141C1B4ABED811E9BF57129D27A4875A') AND sp.rate = rate.`key`
                        LEFT JOIN KeyValuePair func ON func.setId = UNHEX('2AD77C16BED711E9BF57129D27A4875A') AND sp.`function` = func.`key`
                        LEFT JOIN KeyValuePair paycode ON paycode.setId = UNHEX('9B002D233F5283C690B8C9749EF5D336') AND sp.paycode = paycode.`key`
                        WHERE sp.series = UNHEX(@seriesId)
                        ORDER BY rate.`value`,
                                 func.`value`,
                                 paycode.`value`;
                    ";

                    cmd.Parameters.Add(seriesIdParam);

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            var list = new List<string>();
                            for (int i = 0; i < result.FieldCount; ++i)
                            {
                                list.Add(result.IsDBNull(i) ? null : result.GetStringLoose(i));
                            }

                            retList.Add(list);
                        }
                    }
                }
            }

            return retList;
        }
    }
}
