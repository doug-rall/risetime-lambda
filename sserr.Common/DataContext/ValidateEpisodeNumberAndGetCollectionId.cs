using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;

namespace sserr.Common
{
    public partial class DataContext
    {
        public bool ValidateEpisodeNumberAndGetCollectionId(string series, int season, string episodeNo, out string collectionId)
        {
            collectionId = null;
            var valid = false;

            var seriesParam = new MySqlParameter("@seriesDataObjectId", MySqlDbType.String);
            seriesParam.Value = getGuidForMySql(new Guid(series));

            var seasonParam = new MySqlParameter("@season", MySqlDbType.String);
            seasonParam.Value = season.ToString();

            var episodeNoParam = new MySqlParameter("@episodeNo", MySqlDbType.String);
            episodeNoParam.Value = episodeNo;

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"SELECT CONCAT(`seriesId`, `season`, CONVERT(@episodeNo USING latin1)) AS `collectionId`,
	                                           ISNULL(f.id) AS `valid`
                                        FROM (
	                                        SELECT (
			                                           SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('862E2ABDCA7911E9BF57129D27A4875A') AND DataObjectid = UNHEX(CONVERT(@seriesDataObjectId USING latin1))
		                                           ) AS `seriesId`,
		                                           LPAD(CONVERT(@season USING latin1), 4, '0') AS `season`
                                        ) t
                                        LEFT JOIN Fields f ON  f.FieldTypeid = UNHEX('139148BD1BA60040A365711F9E2A4CDA') AND f.`value` = CONCAT(`seriesId`, `season`, CONVERT(@episodeNo USING latin1))
                                        LIMIT 1;";

                    cmd.Parameters.Add(seriesParam);
                    cmd.Parameters.Add(seasonParam);
                    cmd.Parameters.Add(episodeNoParam);

                    using (var result = cmd.ExecuteReader())
                    {
                        if (result.Read())
                        {
                            collectionId = result.GetStringLoose(0);
                            valid = result.GetBoolean(1);
                        }
                    }
                }
            }

            return valid;
        }
    }
}
