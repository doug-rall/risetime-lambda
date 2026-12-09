using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System.Data;

namespace sserr.Common
{
    public partial class DataContext
    {
        private int getNextIdentityForSeries(string series)
        {
            var seriesParam = new MySqlParameter("@series", MySqlDbType.VarString);
            seriesParam.Value = series;

            using (var conn = CreateConnection())
            {
                var ident = -1;

                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.Transaction = transaction;
                        cmd.CommandText = "SELECT `identity` FROM `SeriesIdentities` WHERE series in ( select `SERIES_ID` from cv_series where `SERIES_NAME` = @series )";
                        cmd.Parameters.Add(seriesParam);

                        using (var result = cmd.ExecuteReader())
                        {
                            if (result.Read())
                            {
                                ident = result.GetInt32(0);
                            }
                        }
                    }

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.Transaction = transaction;
                        cmd.Parameters.Add(seriesParam);

                        if (ident == -1)
                        {
                            cmd.CommandText = "INSERT INTO `SeriesIdentities` ( `series`, `identity` ) SELECT(select `SERIES_ID` from cv_series where `SERIES_NAME` = @series) as `series`, 1 as`identity`";
                        }
                        else
                        {
                            cmd.CommandText = "UPDATE `SeriesIdentities` SET identity = identity + 1 WHERE series in ( select `SERIES_ID` from cv_series where `SERIES_NAME` = @series )";
                        }

                        cmd.ExecuteNonQuery();
                    }

                    bool success = false;
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.Transaction = transaction;
                        cmd.CommandText = "SELECT `identity` FROM `SeriesIdentities` WHERE series in ( select `SERIES_ID` from cv_series where `SERIES_NAME` = @series )";
                        cmd.Parameters.Add(seriesParam);

                        using (var result = cmd.ExecuteReader())
                        {
                            if (result.Read())
                            {
                                ident = result.GetInt32(0);
                                success = true;
                            }
                        }
                    }

                    if (success)
                    {
                        transaction.Commit();
                        return ident;
                    }
                    else
                    {
                        transaction.Rollback();
                        return -1;
                    }
                }
            }
        }
    }
}
