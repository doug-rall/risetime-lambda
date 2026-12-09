using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using sserr.Common.Objects;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public bool AssignSeriesBasedPermissions(string email, int[] seriesIds, out List<Series> series)
        {
            series = new List<Series>();

            var emailParam = new MySqlParameter("@email", MySqlDbType.String);
            emailParam.Value = email.Replace("'", "''");

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        if (seriesIds != null && seriesIds.Length == 1 && seriesIds[0] == -1)
                        {
                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.Parameters.Add(emailParam);

                                cmd.Transaction = transaction;
                                cmd.CommandText = TableFields.Format(string.Format(@"

                                    DELETE FROM UserSeriesPermissions
                                    WHERE email = @email;

                                    INSERT INTO UserSeriesPermissions(`email`, `SeriesDataObjectId`, `date`, `FullAccess`) VALUES (@email, NULL, utc_timestamp(), 1);

                                ", string.Join(',', seriesIds)));

                                cmd.ExecuteNonQuery();
                                transaction.Commit();

                                series.Add(new Series()
                                {
                                    id = -1,
                                    guid = Guid.Empty,
                                    name = string.Empty
                                });

                                return true;
                            }
                        }
                        else if (seriesIds != null && seriesIds.Length > 0)
                        {
                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.Parameters.Add(emailParam);

                                cmd.Transaction = transaction;
                                cmd.CommandText = TableFields.Format(string.Format(@"

                                DELETE FROM UserSeriesPermissions
                                WHERE email = @email;

                                SELECT fSeriesId.`value`,
                                       fSeriesName.`value`,
                                       fSeriesId.DotNetDataObjectid
                                FROM Fields fSeriesId
                                INNER JOIN Fields fSeriesName ON fSeriesId.DataObjectid = fSeriesName.DataObjectid AND fSeriesName.FieldTypeid = UNHEX('<%Series.Name.MySql%>')
                                WHERE fSeriesId.FieldTypeid = UNHEX('<%Series.Id.MySql%>') AND fSeriesId.`value` IN ({0});

                            ", string.Join(',', seriesIds)));

                                using (var result = cmd.ExecuteReader())
                                {
                                    while (result.Read())
                                    {
                                        if (!result.IsDBNull(0) && Int32.TryParse(result.GetStringLoose(0), out int seriesId) && !result.IsDBNull(1) && !result.IsDBNull(2) && Guid.TryParse(result.GetStringLoose(2), out Guid seriesGuid))
                                        {
                                            series.Add(new Series()
                                            {
                                                id = seriesId,
                                                guid = seriesGuid,
                                                name = result.GetStringLoose(1)
                                            });
                                        }
                                    }
                                }
                            }

                            if (series.Count > 0)
                            {
                                using (var cmd = conn.CreateCommand())
                                {
                                    cmd.Parameters.Add(emailParam);

                                    cmd.Transaction = transaction;
                                    cmd.CommandText = string.Join(';', series.Select(s => string.Format("INSERT INTO UserSeriesPermissions(`email`, `SeriesDataObjectId`, `date`) VALUES (@email, UNHEX('{0}'), utc_timestamp())", getGuidForMySql(s.guid))));

                                    cmd.ExecuteNonQuery();
                                }
                            }
                        }
                        else
                        {
                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.Parameters.Add(emailParam);

                                cmd.Transaction = transaction;
                                cmd.CommandText = @"

                                    DELETE FROM UserSeriesPermissions
                                    WHERE email = @email;

                                ";

                                cmd.ExecuteScalar();
                            }
                        }

                        transaction.Commit();
                        return true;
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
