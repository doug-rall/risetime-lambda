using System;
using System.Collections.Generic;

namespace sserr.Common
{
    public partial class DataContext
    {
        // Runtime overrides for AppLog. Rows past their expiry are ignored, so a temporary Debug setting turns itself off.
        public IList<Tuple<string, string>> GetLogLevels()
        {
            var levels = new List<Tuple<string, string>>();

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT `category`, `level` FROM `LogLevels` WHERE `expiresUtc` IS NULL OR `expiresUtc` > UTC_TIMESTAMP()";

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            if (!result.IsDBNull(0) && !result.IsDBNull(1))
                            {
                                levels.Add(Tuple.Create(result.GetStringLoose(0), result.GetStringLoose(1)));
                            }
                        }
                    }
                }
            }

            return levels;
        }
    }
}
