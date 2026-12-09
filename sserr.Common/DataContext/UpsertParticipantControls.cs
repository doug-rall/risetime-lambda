using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;

namespace sserr.Common
{
    public partial class DataContext
    {
        public void UpsertParticipantControls(ParticipantControls pc, string username)
        {
            var rows = new List<string>();

            foreach (var function in pc.functions)
            {
                foreach (var guild in function.guilds)
                {
                    foreach (var rate in guild.rates)
                    {
                        foreach (var perf in rate.perfs)
                        {
                            rows.Add(string.Format("( UNHEX( @seriesId ), {0}, {1}, {2}, {3} )", function.function, guild.guild, rate.rate, perf.perf));
                        }
                    }
                }
            }

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (var cmd = conn.CreateCommand())
                        {
                            var seriesIdidParam = new MySqlParameter("@seriesId", MySqlDbType.String);
                            seriesIdidParam.Value = getGuidForMySql(pc.seriesId);
                            cmd.Parameters.Add(seriesIdidParam);

                            if (rows.Count == 0)
                            {
                                cmd.CommandText = @"
                                  DELETE
                                  FROM `SeriesParticipantControls`
                                  WHERE `series` = UNHEX(@seriesId);
                                ";
                            }
                            else
                            {
                                cmd.CommandText = string.Format(@"

                                  CREATE TEMPORARY TABLE `TempSeriesParticipantControls` SELECT * FROM `SeriesParticipantControls` LIMIT 0;
  
                                  INSERT IGNORE INTO `TempSeriesParticipantControls`
                                  ( `series`, `function`, `guild`, `rate`, `perf` )
                                  VALUES
                                  {0};

                                  INSERT IGNORE INTO `SeriesParticipantControls`
                                  ( `series`, `function`, `guild`, `rate`, `perf` )
                                  SELECT `series`, `function`, `guild`, `rate`, `perf`
                                  FROM `TempSeriesParticipantControls`;

                                  DELETE spc
                                  FROM `SeriesParticipantControls` spc
                                  LEFT JOIN `TempSeriesParticipantControls` tspc ON spc.`series` = tspc.`series` AND spc.`function` = tspc.`function` AND spc.`guild` = tspc.`guild` AND spc.`rate` = tspc.`rate` AND spc.`perf` = tspc.`perf`
                                  WHERE spc.`series` = UNHEX(@seriesId) AND tspc.`series` IS NULL;

                                  DROP TEMPORARY TABLE `TempSeriesParticipantControls`;

                                ", string.Join(",\n", rows));
                            }

                            cmd.ExecuteNonQuery();

                            transaction.Commit();
                        }
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw ex;
                    }
                }
            }
        }
    }
}
