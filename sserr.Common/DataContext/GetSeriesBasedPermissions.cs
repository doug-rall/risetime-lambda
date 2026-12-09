using Amazon.Runtime.Internal.Transform;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using sserr.Common.Objects;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public class CaseInsensitiveComparer : IEqualityComparer<string>
    {
        public bool Equals(string x, string y)
        {
            return string.Equals(x, y, StringComparison.OrdinalIgnoreCase);
        }

        public int GetHashCode(string obj)
        {
            return obj.GetHashCode();
        }
    }

    public partial class DataContext
    {
        public Dictionary<string, List<Series>> GetSeriesBasedPermissions(IEnumerable<string> emails)
        {
            var permissions = new Dictionary<string, List<Series>>(StringComparer.OrdinalIgnoreCase);

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;
                            cmd.CommandText = TableFields.Format(string.Format(@"

                                SELECT p.email,
                                       fSeriesId.`value`,
                                       fSeriesName.`value`,
                                       p.SeriesDotNetDataObjectid,
                                       p.FullAccess
                                FROM UserSeriesPermissions p
                                LEFT JOIN Fields fSeriesId ON p.SeriesDataObjectid = fSeriesId.DataObjectid AND fSeriesId.FieldTypeid = UNHEX('<%Series.Id.MySql%>')
                                LEFT JOIN Fields fSeriesName ON p.SeriesDataObjectid = fSeriesName.DataObjectid AND fSeriesName.FieldTypeid = UNHEX('<%Series.Name.MySql%>')
                                WHERE p.email IN ({0});

                            ", string.Join(',', emails.Select(e => "'" + e.Replace("'", "''") + "'"))));

                            using (var result = cmd.ExecuteReader())
                            {
                                while (result.Read())
                                {
                                    if (!result.IsDBNull(0) && !result.IsDBNull(4) && result.GetBoolean(4))
                                    {
                                        var email = result.GetStringLoose(0);
                                        var allSeries = new Series()
                                        {
                                            id = -1,
                                            guid = Guid.Empty,
                                            name = string.Empty
                                        };

                                        if (!permissions.ContainsKey(email))
                                        {
                                            permissions[email] = new List<Series>(){ allSeries };
                                        }
                                    } 
                                    else if (!result.IsDBNull(0) && !result.IsDBNull(1) && Int32.TryParse(result.GetStringLoose(1), out int seriesId) && !result.IsDBNull(2) && !result.IsDBNull(3) && Guid.TryParse(result.GetStringLoose(3), out Guid seriesGuid))
                                    {
                                        var email = result.GetStringLoose(0);
                                        var series = result.GetStringLoose(2);

                                        if (permissions.ContainsKey(email))
                                        {
                                            permissions[email].Add(new Series()
                                            {
                                                id = seriesId,
                                                guid = seriesGuid,
                                                name = series
                                            });
                                        }
                                        else
                                        {
                                            permissions.Add(email, new List<Series>()
                                            {
                                                new Series()
                                                {
                                                    id = seriesId,
                                                    guid = seriesGuid,
                                                    name = series
                                                }
                                            });
                                        }
                                    }
                                }
                            }

                        }

                        return permissions;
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
