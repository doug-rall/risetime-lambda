using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Data;

namespace sserr.Common
{
    public partial class DataContext
    {
        private int getNextIdentityForEpisode(Guid seriesDataObjectId, int season, string productionType, out int seriesId, out int productionTypeId)
        {
            seriesId = -1;
            productionTypeId = -1;

            var seriesParam = new MySqlParameter("@seriesDataObjectId", MySqlDbType.VarString);
            seriesParam.Value = getGuidForMySql(seriesDataObjectId);

            var seasonParam = new MySqlParameter("@season", MySqlDbType.Int32);
            seasonParam.Value = season;

            var productionTypeParam = new MySqlParameter("@productionType", MySqlDbType.VarString);
            productionTypeParam.Value = productionType;

            using (var conn = CreateConnection())
            {
                var ident = -1;

                conn.Open();

                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.Transaction = transaction;
                        cmd.CommandText = "SELECT `identity` FROM `EpisodeIdentities` WHERE series in ( select `value` from Fields where `DataObjectid` = UNHEX(@seriesDataObjectId) AND FieldTypeid = UNHEX('862E2ABDCA7911E9BF57129D27A4875A') ) AND season = @season AND production_type_id IN ( SELECT CAST(`key` AS UNSIGNED) FROM `KeyValuePair` WHERE `value` = @productionType AND setId = UNHEX('46AAA7D49F21F8498BD6A0D09A0A90F4') )";
                        cmd.Parameters.Add(seriesParam);
                        cmd.Parameters.Add(seasonParam);
                        cmd.Parameters.Add(productionTypeParam);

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
                        cmd.Parameters.Add(seasonParam);
                        cmd.Parameters.Add(productionTypeParam);

                        if (ident == -1)
                        {
                            cmd.CommandText = "INSERT INTO `EpisodeIdentities` ( `series`, `season`, `production_type_id`, `identity`) SELECT ( select `value` from Fields where `DataObjectid` = UNHEX(@seriesDataObjectId) AND FieldTypeid = UNHEX('862E2ABDCA7911E9BF57129D27A4875A') ) as `series`, @season as `season`, ( SELECT CAST(`key` AS UNSIGNED) FROM `KeyValuePair` WHERE `value` = @productionType AND setId = UNHEX('46AAA7D49F21F8498BD6A0D09A0A90F4') ) as `production_type_id`, 1 as `identity`";
                        }
                        else
                        {
                            cmd.CommandText = "UPDATE `EpisodeIdentities` SET identity = identity + 1 WHERE series in ( select `value` from Fields where `DataObjectid` = UNHEX(@seriesDataObjectId) AND FieldTypeid = UNHEX('862E2ABDCA7911E9BF57129D27A4875A') ) AND season = @season AND production_type_id IN ( SELECT CAST(`key` AS UNSIGNED) FROM `KeyValuePair` WHERE `value` = @productionType AND setId = UNHEX('46AAA7D49F21F8498BD6A0D09A0A90F4') )";
                        }

                        cmd.ExecuteNonQuery();
                    }

                    bool success = false;

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.Transaction = transaction;
                        cmd.CommandText = "SELECT  `identity`, `series`, `production_type_id` FROM `EpisodeIdentities` WHERE series in ( select `value` from Fields where `DataObjectid` = UNHEX(@seriesDataObjectId) AND FieldTypeid = UNHEX('862E2ABDCA7911E9BF57129D27A4875A') ) AND season = @season AND production_type_id IN (SELECT CAST(`key` AS UNSIGNED) FROM `KeyValuePair` WHERE `value` = @productionType AND setId = UNHEX('46AAA7D49F21F8498BD6A0D09A0A90F4'))";
                        cmd.Parameters.Add(seriesParam);
                        cmd.Parameters.Add(seasonParam);
                        cmd.Parameters.Add(productionTypeParam);

                        using (var result = cmd.ExecuteReader())
                        {
                            if (result.Read())
                            {
                                ident = result.GetInt32(0);
                                seriesId = result.GetInt32(1);
                                productionTypeId = result.GetInt32(2);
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
