using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Text;

namespace sserr.Common
{
    public partial class DataContext
    {
        public bool TryCreateRundownCsv(Guid rundownCollectionSilo, Guid rundownCollectionId, out byte[] bytes, out string contentType, out Exception exception)
        {
            /*
                
                1. Seq. # | UNHEX('BCDF57700CCC5941969D7F7F023E3277') | segment_container
                2. Series | UNHEX('423A6858B190234687E552AFCC8A1B20') | segment
                3. Season | UNHEX('7BE4EF8F1D71F54F93523B30C304053A') | segment
                4. Item # | UNHEX('FE26CABE35D5B64E8895DD3B92ED136F') | segment
                5. Segment Type | UNHEX('77199E1B48A9E44BB9A9C0E2472B3BCA') | segment
                6. Segment Title | UNHEX('EA2D93B09398A64491D853449451D9C4') | segment
                7. Elapsed Time | UNHEX('BED83305EE31CB4C937CA2EC668FD4C5') | segment_container
                8. Rundown - running total of elapsed times

            */

            using (var conn = CreateConnection())
            {
                conn.Open();

                try
                {
                    using (var cmd = conn.CreateCommand())
                    {
                        var rundownCollectionSiloParam = new MySqlParameter("@rundownCollectionSilo", MySqlDbType.VarString);
                        rundownCollectionSiloParam.Value = getGuidForMySql(rundownCollectionSilo);
                        cmd.Parameters.Add(rundownCollectionSiloParam);

                        var rundownCollectionIdParam = new MySqlParameter("@rundownCollectionId", MySqlDbType.VarString);
                        rundownCollectionIdParam.Value = getGuidForMySql(rundownCollectionId);
                        cmd.Parameters.Add(rundownCollectionIdParam);

                        cmd.CommandText = @"
                                            SELECT 
                                            `sequence`,
                                            `series`,
                                            `season`,
                                            `itemNo`,
                                            `segmentType`,
                                            `title`,
                                            `elapsedTime`
                                            FROM
                                            (
	                                            SELECT
	                                            CAST( fSequence.`value` as UNSIGNED) as `sequence`,
	                                            fElapsedTime.`value` as `elapsedTime`,
	                                            UNHEX(CONCAT(      
				                                              SUBSTRING(REPLACE(fVideo.`value`, '-', ''), 7, 2),
				                                              SUBSTRING(REPLACE(fVideo.`value`, '-', ''), 5, 2),
				                                              SUBSTRING(REPLACE(fVideo.`value`, '-', ''), 3, 2),
				                                              SUBSTRING(REPLACE(fVideo.`value`, '-', ''), 1, 2),
				                                              SUBSTRING(REPLACE(fVideo.`value`, '-', ''), 11, 2),
				                                              SUBSTRING(REPLACE(fVideo.`value`, '-', ''), 9, 2),
				                                              SUBSTRING(REPLACE(fVideo.`value`, '-', ''), 15, 2),
				                                              SUBSTRING(REPLACE(fVideo.`value`, '-', ''), 13, 2),
				                                              SUBSTRING(REPLACE(fVideo.`value`, '-', ''), 17, 17)
		                                               ))  as `video`
	                                            FROM DataObjects dataObjs
	                                            LEFT OUTER JOIN `Fields` fSequence ON fSequence.FieldTypeid = UNHEX('BCDF57700CCC5941969D7F7F023E3277') and fSequence.DataObjectid = dataObjs.id
	                                            LEFT OUTER JOIN `Fields` fElapsedTime ON fElapsedTime.FieldTypeid = UNHEX('BED83305EE31CB4C937CA2EC668FD4C5') and fElapsedTime.DataObjectid = dataObjs.id
	                                            LEFT OUTER JOIN `Fields` fVideo ON fVideo.FieldTypeid = UNHEX('FCF38A5D8F24DE45999F4B696ED146A6') and fVideo.DataObjectid = dataObjs.id
	                                            WHERE (dataObjs.Collectionid = UNHEX(@rundownCollectionId) AND dataObjs.Collectionsilo = UNHEX(@rundownCollectionSilo)) AND dataObjs.`status` = 1
                                            ) as sc
                                            INNER JOIN 
                                            (
	                                            SELECT 
	                                            dataObjs.id as `id`,
	                                            ( SELECT `value` FROM `Fields` f WHERE f.FieldTypeid = UNHEX('3E2C0B70CA7A11E9BF57129D27A4875A') and f.DataObjectid = 
	                                            UNHEX(CONCAT(      
				                                              SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 7, 2),
				                                              SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 5, 2),
				                                              SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 3, 2),
				                                              SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 1, 2),
				                                              SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 11, 2),
				                                              SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 9, 2),
				                                              SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 15, 2),
				                                              SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 13, 2),
				                                              SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 17, 17)
		                                               )))  as `series`,
	                                            fSeason.`value` as `season`,
	                                            fItemNo.`value` as `itemNo`,
	                                            kvpSegmentType.`value` as `segmentType`,
	                                            fTitle.`value` as `title`
	                                            FROM `DataObjects` dataObjs 
	                                            LEFT OUTER JOIN `Fields` fSeries ON fSeries.FieldTypeid = UNHEX('423A6858B190234687E552AFCC8A1B20') and fSeries.DataObjectid = dataObjs.id
	                                            LEFT OUTER JOIN `Fields` fSeason ON fSeason.FieldTypeid = UNHEX('7BE4EF8F1D71F54F93523B30C304053A') and fSeason.DataObjectid = dataObjs.id 
	                                            LEFT OUTER JOIN `Fields` fItemNo ON fItemNo.FieldTypeid = UNHEX('FE26CABE35D5B64E8895DD3B92ED136F') and fItemNo.DataObjectid = dataObjs.id 
	                                            LEFT OUTER JOIN `Fields` fSegmentType ON fSegmentType.FieldTypeid = UNHEX('77199E1B48A9E44BB9A9C0E2472B3BCA') and fSegmentType.DataObjectid = dataObjs.id 
	                                            LEFT OUTER JOIN `KeyValuePair` kvpSegmentType ON kvpSegmentType.setId = UNHEX('3099BCF9EEA5D74C8A301405C4D41773') AND kvpSegmentType.`key` = fSegmentType.`value`
	                                            LEFT OUTER JOIN `Fields` fTitle ON fTitle.FieldTypeid = UNHEX('EA2D93B09398A64491D853449451D9C4') and fTitle.DataObjectid = dataObjs.id 
	                                            WHERE dataObjs.status = 1
	                                            AND dataObjs.templateId = UNHEX('3919DCC6ED98D649A392AE80D35958CC')
	                                            AND (dataObjs.Collectionsilo = UNHEX(@rundownCollectionSilo))
                                            ) as s ON sc.video = s.id
                                            ORDER BY `sequence`
                                        ";

                        var retRows = new List<List<string>>();
                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                var retRow = new List<string>();
                                retRow.Add(result.GetInt32(0).ToString());      //sequence
                                retRow.Add(result.GetStringLoose(1));      //series
                                retRow.Add(result.GetInt32(2).ToString());      //season
                                retRow.Add(result.GetStringLoose(3));      //itemNo
                                retRow.Add(result.GetStringLoose(4));      //segmentType
                                retRow.Add(result.GetStringLoose(5));      //title
                                retRow.Add(result.GetStringLoose(6));      //elapsedTime
                                retRows.Add(retRow);
                            }
                        }

                        contentType = "text/csv";

                        var totalElapsedTime = 0;
                        var sb = new StringBuilder();
                        sb.AppendLine("\"sequence\", \"series\", \"season\", \"itemNo\", \"segmentType\", \"title\", \"elapsedTime\", \"rundown\"");

                        foreach (var row in retRows)
                        {
                            if (!string.IsNullOrWhiteSpace(row[6]))
                            {
                                var elapsedSplits = row[6].Split(":");

                                if (elapsedSplits.Length == 3 && int.TryParse(elapsedSplits[0], out int hours) && int.TryParse(elapsedSplits[1], out int minutes) && int.TryParse(elapsedSplits[2], out int seconds))
                                {
                                    totalElapsedTime += (hours * 3600) + (minutes * 60) + seconds;
                                }
                            }

                            var line = string.Format("{0}, \"{1}\", \"{2}\", {3}, \"{4}\", \"{5}\", \"{6}\", \"{7}\"", row[0], row[1], row[2], row[3], row[4], row[5], row[6], string.Format("{0:00}:{1:00}:{2:00}", ((int)totalElapsedTime / 3600), ((int)totalElapsedTime / 60), totalElapsedTime % 60));
                            sb.AppendLine(line);
                        }

                        bytes = Encoding.UTF8.GetBytes(sb.ToString());
                        exception = null;
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    bytes = null;
                    contentType = null;
                    exception = ex;
                    return false;
                }
            }
        }
    }
}
