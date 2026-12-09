using MySql.Data.MySqlClient;
using System;
using System.Data.Common;

namespace sserr.Common
{
    public partial class DataContext
    {
        private int getNextIdentityForSegment(DbConnection conn, DbTransaction transaction, Guid seriesDataObjectId, int season, out int seriesId)
        {
            seriesId = -1;
            var identity = 1;

            var seriesParam = new MySqlParameter("@seriesDataObjectId", MySqlDbType.VarString);
            seriesParam.Value = seriesDataObjectId.ToString("D");

            var seasonParam = new MySqlParameter("@season", MySqlDbType.Int32);
            seasonParam.Value = season;

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.Parameters.Add(seriesParam);
                cmd.Parameters.Add(seasonParam);
                cmd.CommandText = TableFields.Format(@"
                
                    SELECT MAX(CAST(fSegmentItemNo.`value` AS UNSIGNED)) + 1 AS identity,
                           (SELECT CAST(`value` AS UNSIGNED) FROM Fields WHERE DotNetDataObjectid = @seriesDataObjectId AND FieldTypeid = UNHEX('<%Series.Id.MySql%>')) AS seriesId
                    FROM DataObjects d
                    INNER JOIN Fields fSegmentSeries
                        ON d.id = fSegmentSeries.DataObjectid
                        AND fSegmentSeries.FieldTypeid = UNHEX('<%Segment.Series.MySql%>')
	                    AND fSegmentSeries.`value` = @seriesDataObjectId
                    INNER JOIN Fields fSegmentSeason
	                    ON d.id = fSegmentSeason.DataObjectid 
                        AND fSegmentSeason.`value` = @season
                        AND fSegmentSeason.FieldTypeid = UNHEX('<%Segment.Season.MySql%>')
                    INNER JOIN Fields fSegmentItemNo 
	                    ON d.id = fSegmentItemNo.DataObjectid 
                        AND fSegmentItemNo.FieldTypeid = UNHEX('<%Segment.ItemNo.MySql%>')
                    WHERE d.templateId = UNHEX('<%Segment.DataObjectType.MySql%>') AND d.`status` = 1
                    GROUP BY fSegmentSeries.`value`,
		                     fSegmentSeason.`value`;

                ");

                using (var result = cmd.ExecuteReader())
                {
                    if (result.Read() && !result.IsDBNull(0) && !result.IsDBNull(1))
                    {
                        seriesId = result.GetInt32(1);
                        identity = result.GetInt32(0);
                    }
                }
            }

            if (seriesId == -1)
            {
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.Parameters.Add(seriesParam);
                    cmd.CommandText = TableFields.Format(@"
                
                           SELECT CAST(`value` AS UNSIGNED) AS seriesId
                           FROM Fields 
                           WHERE DotNetDataObjectid = @seriesDataObjectId AND FieldTypeid = UNHEX('<%Series.Id.MySql%>');

                    ");

                    using (var result = cmd.ExecuteReader())
                    {
                        if (result.Read() && !result.IsDBNull(0))
                        {
                            seriesId = result.GetInt32(0);
                        }
                        else
                        {
                            throw new Exception("Unable to determine segment id. Series not found.");
                        }
                    }
                }
            }

            return identity;
        }
    }
}
