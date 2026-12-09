using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public ParticipantControls GetParticipantControls(Guid seriesId)
        {
            var pcs = new List<FunctionParticipantControl>();

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    var seriesIdidParam = new MySqlParameter("@seriesId", MySqlDbType.String);
                    seriesIdidParam.Value = getGuidForMySql(seriesId);
                    cmd.Parameters.Add(seriesIdidParam);

                    cmd.CommandText = TableFields.Format(@"

                            SELECT `function`,
                                   `guild`,
                                   `rate`,
                                   `perf`
                            FROM `SeriesParticipantControls`
                            WHERE `series` = UNHEX( @seriesId );

                        ");

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            if (!result.IsDBNull(0) && int.TryParse(result.GetStringLoose(0), out int function) &&
                                !result.IsDBNull(1) && int.TryParse(result.GetStringLoose(1), out int guild) &&
                                !result.IsDBNull(2) && int.TryParse(result.GetStringLoose(2), out int rate) &&
                                !result.IsDBNull(3) && int.TryParse(result.GetStringLoose(3), out int perf))
                            {
                                var fpc = pcs.FirstOrDefault(e => e.function == function);

                                if (fpc == null)
                                {
                                    fpc = new FunctionParticipantControl()
                                    {
                                        function = function,
                                        guilds = new List<GuildParticipantControl>()
                                    };

                                    pcs.Add(fpc);
                                }

                                var guilds = fpc.guilds.FirstOrDefault(e => e.guild == guild);

                                if (guilds == null)
                                {
                                    guilds = new GuildParticipantControl()
                                    {
                                        guild = guild,
                                        rates = new List<RateParticipantControl>()
                                    };

                                    fpc.guilds.Add(guilds);
                                }

                                var rates = guilds.rates.FirstOrDefault(e => e.rate == rate);

                                if (rates == null)
                                {
                                    rates = new RateParticipantControl()
                                    {
                                        rate = rate,
                                        perfs = new List<PerfParticipantControl>()
                                    };

                                    guilds.rates.Add(rates);
                                }

                                var perfs = rates.perfs.FirstOrDefault(e => e.perf == perf);

                                if (perfs == null)
                                {
                                    perfs = new PerfParticipantControl()
                                    {
                                        perf = perf
                                    };

                                    rates.perfs.Add(perfs);
                                }
                            }
                        }
                    }
                }
            }

            return new ParticipantControls()
            {
                seriesId = seriesId,
                functions = pcs
            };
        }
    }
}
