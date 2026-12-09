using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public List<FunctionParticipantControl> GetFunctionParticipantControls(int participantId, string series, int season, bool onlyContracted, ContractType type)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    return getFunctionParticipantControls(conn, transaction, participantId, series, season, onlyContracted, type);
                }
            }
        }

        // Same tree, on a caller's connection: the bulk upload builds participant containers
        // inside its own transaction and needs the controls the Segment screen would have shown.
        internal List<FunctionParticipantControl> getFunctionParticipantControls(DbConnection conn, DbTransaction transaction, int participantId, string series, int season, bool onlyContracted, ContractType type)
        {

            var pcs = new List<FunctionParticipantControl>();

            {
                {
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.Transaction = transaction;
                        cmd.CommandText = getFunctionDescriptionsQuery(participantId, series, season, onlyContracted, type);

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                var isWgaWriter = false;

                                if (!result.IsDBNull(0) && !result.IsDBNull(1) && !result.IsDBNull(2) && !result.IsDBNull(3))
                                {
                                    var functionId = result.GetInt32(0);
                                    var function = result.GetStringLoose(1);
                                    var guildId = result.GetInt32(2);
                                    var guild = result.GetStringLoose(3);
                                    var rate = !result.IsDBNull(9) ? result.GetStringLoose(9) : string.Empty;
                                    var rateId = GetSafeInt(result, 4);
                                    var paycode = GetSafeInt(result, 8);

                                    if (!result.IsDBNull(7) && bool.TryParse(result.GetStringLoose(7), out bool wgaWriter))
                                    {
                                        isWgaWriter = wgaWriter;
                                    }

                                    var fpc = pcs.FirstOrDefault(f => f.function == functionId);

                                    if (fpc != null)
                                    {
                                        var gpc = fpc.guilds.FirstOrDefault(g => g.guild == guildId);

                                        if (gpc != null)
                                        {
                                            var rpc = gpc.rates.FirstOrDefault(r => r.rate == rateId);

                                            if (rpc != null)
                                            {
                                                if (!result.IsDBNull(5) && !result.IsDBNull(6))
                                                {
                                                    var perfId = result.GetInt32(5);
                                                    var ppc = rpc.perfs.FirstOrDefault(p => p.perf == perfId);

                                                    if (ppc == null)
                                                    {
                                                        var perf = result.GetStringLoose(6);

                                                        rpc.perfs.Add(new PerfParticipantControl()
                                                        {
                                                            name = perf,
                                                            perf = perfId
                                                        });
                                                    }
                                                }
                                            }
                                            else
                                            {
                                                var newRpc = new RateParticipantControl()
                                                {
                                                    name = rate,
                                                    rate = rateId,
                                                    perfs = new List<PerfParticipantControl>()
                                                };

                                                if (!result.IsDBNull(5) && !result.IsDBNull(6))
                                                {
                                                    var perfId = result.GetInt32(5);
                                                    var perf = result.GetStringLoose(6);

                                                    newRpc.perfs.Add(new PerfParticipantControl()
                                                    {
                                                        name = perf,
                                                        perf = perfId
                                                    });
                                                }

                                                gpc.rates.Add(newRpc);
                                            }
                                        }
                                        else
                                        {
                                            fpc.guilds.Add(new GuildParticipantControl()
                                            {
                                                name = guild,
                                                guild = guildId,
                                                rates = new List<RateParticipantControl>()
                                                    {
                                                        new RateParticipantControl()
                                                        {
                                                            name = rate,
                                                            rate = rateId,
                                                            paycode = paycode,
                                                            perfs = new List<PerfParticipantControl>()
                                                        }
                                                    }
                                            });
                                        }
                                    }
                                    else
                                    {
                                        var newFpc = new FunctionParticipantControl()
                                        {
                                            name = function,
                                            function = functionId,
                                            isWgaWriter = isWgaWriter,
                                            guilds = new List<GuildParticipantControl>()
                                            {
                                                new GuildParticipantControl()
                                                {
                                                    name = guild,
                                                    guild = guildId,
                                                    rates = new List<RateParticipantControl>()
                                                    {
                                                        new RateParticipantControl()
                                                        {
                                                            name = rate,
                                                            rate = rateId,
                                                            paycode = paycode,
                                                            perfs = new List<PerfParticipantControl>()
                                                            {

                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        };

                                        if (!result.IsDBNull(5) && !result.IsDBNull(6))
                                        {
                                            var perfId = result.GetInt32(5);
                                            var perf = result.GetStringLoose(6);

                                            newFpc.guilds.First().rates.First().perfs.Add(
                                                new PerfParticipantControl()
                                                {
                                                    name = perf,
                                                    perf = perfId
                                                }
                                            );
                                        }

                                        pcs.Add(newFpc);
                                    }
                                }
                            }
                        }
                    }
                }
            }

            return pcs;
        }

        private string getFunctionDescriptionsQuery(int participantId, string series, int season, bool onlyContracted, ContractType type)
        {
            if (onlyContracted)
            {
                return TableFields.Format(string.Format(@"
                    SELECT `function`,
	                       `function_name`,
                           `guild`,
                           `guild_name`,
                           `rate`,
                           `perf`,
                           `perf_name`,
                           `isWgaWriter`,
                           `paycode`,
                           `rate_name`
                    FROM (
	                    SELECT `contracts`.`function`,
		                       `functions`.`value` AS `function_name`,
		                       `contracts`.`guild`,
		                       `guilds`.`value` AS `guild_name`,
		                       `contracts`.`rate`,
                               `rates`.`value` AS `rate_name`,
		                       `spc`.`perf`,
		                       `perfs`.`value` AS `perf_name`,
                               `contracts`.`isWgaWriter`,
                               `sp`.`paycode`
	                    FROM (
						    SELECT
							     (SELECT `value`
							      FROM Fields
							      WHERE FieldTypeid = UNHEX('<%Contract.Function.MySql%>')
								    AND DataObjectid = `contracts`.id ) AS `function`,

							     (SELECT `value`
							      FROM Fields
							      WHERE FieldTypeid = UNHEX('<%Contract.Guild.MySql%>')
								    AND DataObjectid = `contracts`.id ) AS `guild`,
			
							     (SELECT `value`
							      FROM Fields
							      WHERE FieldTypeid = UNHEX('<%Contract.Rate.MySql%>')
								    AND DataObjectid = `contracts`.id ) AS `rate`,

							     (SELECT `value`
							      FROM Fields
							      WHERE FieldTypeid = UNHEX('<%Contract.Season.MySql%>')
								    AND DataObjectid = `contracts`.id ) AS `season`,

							     (SELECT `value`
							      FROM Fields
							      WHERE FieldTypeid = UNHEX('<%Contract.Series.MySql%>')
								    AND DataObjectid = `contracts`.id ) AS `series`,

							     (SELECT `value`
							      FROM Fields
							      WHERE FieldTypeid = UNHEX('<%Contract.Type.MySql%>')
								    AND DataObjectid = `contracts`.id ) AS `type`,

							     (SELECT `value`
							      FROM Fields
							      WHERE FieldTypeid = UNHEX('<%Contract.IsWgaWriter.MySql%>')
								    AND DataObjectid = `contracts`.id ) AS `isWgaWriter`
						    FROM DataObjects `contracts`
						    INNER JOIN (
						       SELECT
							       (SELECT UNHEX( 
										    CONCAT(	
											    SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 7, 2),
											    SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 5, 2),
											    SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 3, 2),
											    SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 1, 2),
											    SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 11, 2),
											    SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 9, 2),
											    SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 15, 2),
											    SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 13, 2),
											    SUBSTRING(UPPER(REPLACE(LEFT(`value`,36), '-', '')), 17, 17)
										    )
									    )
									    FROM Fields
									    WHERE FieldTypeid = UNHEX('<%Talent.Contracts.MySql%>') AND DataObjectid = f.DataObjectid
								    ) AS `contracts_silo`, 
								    (SELECT UNHEX( 
										    CONCAT(	
											    SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 7, 2),
											    SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 5, 2),
											    SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 3, 2),
											    SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 1, 2),
											    SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 11, 2),
											    SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 9, 2),
											    SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 15, 2),
											    SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 13, 2),
											    SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 17, 17)
										    )
									    )
									    FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.Contracts.MySql%>') AND DataObjectid = f.DataObjectid 
								    ) AS `contracts_id`
							    FROM Fields f
							    WHERE f.FieldTypeid = UNHEX('<%Talent.ParticipantId.MySql%>') AND f.`value` = '{0}'
						    ) `talent` ON `talent`.contracts_silo = `contracts`.Collectionsilo AND `talent`.contracts_id = `contracts`.Collectionid
                            WHERE `contracts`.`status` = 1
					    ) `contracts`
					    LEFT JOIN SeriesParticipantControls `spc` 
						    ON `spc`.series = UNHEX('{1}') 
							    AND `spc`.`function` = `contracts`.`function`
							    AND `spc`.guild = `contracts`.guild
							    AND ( (`spc`.`function` != {5} AND `spc`.`function` != {6}  AND`spc`.rate = `contracts`.rate ) OR true )
					    LEFT JOIN KeyValuePair `functions` ON `functions`.setId = UNHEX('2AD77C16BED711E9BF57129D27A4875A') AND `functions`.`key` = `contracts`.`function`
                        LEFT JOIN KeyValuePair `guilds` ON `guilds`.setId = UNHEX('A0E79E61BAC511E9BF57129D27A4875A') AND `guilds`.`key` = `contracts`.`guild`
					    LEFT JOIN KeyValuePair `perfs` ON `perfs`.setId = UNHEX('E6EFC2D9CE8C11E9BF57129D27A4875A') AND `perfs`.`key` = `spc`.perf AND `perfs`.isActive = 1
                        LEFT JOIN KeyValuePair `rates` ON `rates`.setId = UNHEX('141C1B4ABED811E9BF57129D27A4875A') AND `rates`.`key` = `contracts`.rate
					    LEFT JOIN SeriesPaycodes `sp` ON `sp`.`series` = UNHEX('{1}') AND `contracts`.`rate` = `sp`.`rate` AND ( `functions`.`key` = `sp`.`function` OR `sp`.`function` IS NULL )
                        WHERE `contracts`.series = '{2}' AND `contracts`.season = '{3}' AND  `contracts`.`type` = '{4}'
					    GROUP BY `contracts`.`function`,
							     `functions`.`value`,
							     `contracts`.guild,
							     `contracts`.rate,
                                 `rates`.`value`,
							     `spc`.perf,
							     `perfs`.`value`,
                                 `contracts`.`isWgaWriter`,
                                 `sp`.`paycode`
                    ) pc
                    GROUP BY `function`,
	                         `function_name`,
                             `guild`,
                             `guild_name`,
                             `rate`,
                             `perf`,
                             `perf_name`,
                             `isWgaWriter`,
                             `paycode`,
                             `rate_name`;
                ", participantId.ToString().Replace("'", "''"), getGuidForMySql(new Guid(series)), series.Replace("'", "''"), season, ((int)type).ToString(), ComposerFunctionKey, LyricistFunctionKey));
            }

            return string.Format(@"
                SELECT `spc`.`function`,
					   `spc`.`function_name`,
					   `spc`.`guild`,
                       `spc`.`guild_name`,
					   `spc`.`rate`,
					   `spc`.`perf`,
					   `spc`.`perf_name`,
                       `spc`.`isWgaWriter`,
                       `sp`.`paycode`,
					   `spc`.`rate_name`
				FROM (
                    SELECT `spc`.`function`,
					       `functions`.`value` AS `function_name`,
					       `spc`.guild,
                           `guilds`.`value` AS `guild_name`,
					       `spc`.rate,
                           `rates`.`value` AS `rate_name`,
					       `spc`.perf,
					       `perfs`.`value` AS `perf_name`,
                           NULL AS isWgaWriter
				    FROM SeriesParticipantControls `spc` 
				    INNER JOIN KeyValuePair `functions` ON `functions`.setId = UNHEX('2AD77C16BED711E9BF57129D27A4875A') AND `functions`.`key` = `spc`.`function`
                    INNER JOIN KeyValuePair `guilds` ON `guilds`.setId = UNHEX('A0E79E61BAC511E9BF57129D27A4875A') AND `guilds`.`key` = `spc`.`guild`
				    INNER JOIN KeyValuePair `perfs` ON `perfs`.setId = UNHEX('E6EFC2D9CE8C11E9BF57129D27A4875A') AND `perfs`.`key` = `spc`.perf AND `perfs`.isActive = 1
                    INNER JOIN KeyValuePair `rates` ON `rates`.setId = UNHEX('141C1B4ABED811E9BF57129D27A4875A') AND `rates`.`key` = `spc`.`rate`
				    WHERE `spc`.series = UNHEX('{0}')
				        AND (
                                ({2} AND `spc`.`function` IN ({1}))
                                OR 
                                ({3} AND `spc`.`function` NOT IN ({1}))
                    )
                ) `spc`
                LEFT JOIN SeriesPaycodes `sp` ON `sp`.series = UNHEX('{0}') AND `spc`.`rate` = `sp`.`rate` AND ( `spc`.`function` = `sp`.`function` OR `sp`.`function` IS NULL )
				GROUP BY `spc`.`function`,
						 `spc`.`function_name`,
						 `spc`.`guild`,
						 `spc`.`rate`,
						 `spc`.`perf`,
						 `spc`.`perf_name`,
                         `spc`.`isWgaWriter`,
                         `sp`.`paycode`,
					     `spc`.`rate_name`;
            ", getGuidForMySql(new Guid(series)), string.Join(",", getAudioFunctions()), type == ContractType.AudioContributor, type == ContractType.VideoParticipant);
        }

        public static int GetSafeInt(DbDataReader reader, int columnIndex, int defaultValue = -1)
        {
            if (reader.IsDBNull(columnIndex))
                return defaultValue;

            try
            {
                var rawValue = reader.GetValue(columnIndex)?.ToString()?.Trim();

                if (string.IsNullOrWhiteSpace(rawValue))
                    return defaultValue;

                return int.TryParse(rawValue, out var result) ? result : defaultValue;
            }
            catch
            {
                return defaultValue;
            }
        }

    }
}
