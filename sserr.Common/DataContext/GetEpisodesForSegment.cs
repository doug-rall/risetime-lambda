using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System.Collections.Generic;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<IEnumerable<string>> GetEpisodesForSegment(string segmentId)
        {
            var retList = new List<IEnumerable<string>>();

            var segmentIdParam = new MySqlParameter("@segmentId", MySqlDbType.String);
            segmentIdParam.Value = segmentId;

            using (var conn = CreateConnection())
            {
                conn.Open();

                //guid|SERIES|SEASON|SHOWNUMBER|COLLECTIONTYPE|TITLE|COLLECTIONTYPEID|VIDEO ID
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = TableFields.Format(@"
						SELECT episodeIdStr,
							   series,
							   season,
							   showNo,
							   collectionType,
							   collectionTypeId,
							   title,
							   videoId
						FROM (
							SELECT `versions`.`episodeIdStr`,
								   `fSeriesName`.`value` AS `series`,
								   `fEpisodeSeason`.`value` AS `season`,
								   `fEpisodeNo`.`value` AS `showNo`,
								   `versions`.`productionTypeId`,
								   `kvp`.`value` AS `collectionType`,
								   `fEpisodeType`.`value` AS `collectionTypeId`,
								   `fEpisodeTitle`.`value` AS `title`,
								   `fEpisodeVideoId`.`value` AS `videoId`
							FROM Fields `fEpisodeTitle`
							INNER JOIN DataObjects d ON `fEpisodeTitle`.DataObjectid = d.id AND d.`status` = 1
							INNER JOIN Fields `fEpisodeNo` ON `fEpisodeTitle`.DataObjectid = `fEpisodeNo`.DataObjectid AND `fEpisodeNo`.FieldTypeid = UNHEX('<%Episode.ShowNumber.MySql%>')
							INNER JOIN Fields `fEpisodeVideoId` ON `fEpisodeTitle`.DataObjectid = `fEpisodeVideoId`.DataObjectid AND `fEpisodeVideoId`.FieldTypeid = UNHEX('<%Episode.VideoId.MySql%>')
							INNER JOIN Fields `fEpisodeSeason` ON `fEpisodeTitle`.DataObjectid = `fEpisodeSeason`.DataObjectid AND `fEpisodeSeason`.FieldTypeid = UNHEX('<%Episode.Season.MySql%>')
							INNER JOIN Fields `fEpisodeType` ON `fEpisodeTitle`.DataObjectid = `fEpisodeType`.DataObjectid AND `fEpisodeType`.FieldTypeid = UNHEX('<%Episode.CollectionType.MySql%>')
							INNER JOIN KeyValuePair `kvp` ON `fEpisodeType`.`value` = `kvp`.`key` AND `kvp`.setId = UNHEX('C5354FB82C6F16438612C528AE736B6A')
							INNER JOIN Fields `fEpisodeSeries` ON `fEpisodeTitle`.DataObjectid = `fEpisodeSeries`.DataObjectid AND `fEpisodeSeries`.FieldTypeid = UNHEX('<%Episode.Series.MySql%>')
							INNER JOIN Fields `fSeriesName` ON `fSeriesName`.FieldTypeid = UNHEX('<%Series.Name.MySql%>') 
								AND `fSeriesName`.DataObjectid =  UNHEX(CONCAT(
									SUBSTRING(UPPER(REPLACE(`fEpisodeSeries`.`value`, '-', '')), 7, 2),
									SUBSTRING(UPPER(REPLACE(`fEpisodeSeries`.`value`, '-', '')), 5, 2),
									SUBSTRING(UPPER(REPLACE(`fEpisodeSeries`.`value`, '-', '')), 3, 2),
									SUBSTRING(UPPER(REPLACE(`fEpisodeSeries`.`value`, '-', '')), 1, 2),
									SUBSTRING(UPPER(REPLACE(`fEpisodeSeries`.`value`, '-', '')), 11, 2),
									SUBSTRING(UPPER(REPLACE(`fEpisodeSeries`.`value`, '-', '')), 9, 2),
									SUBSTRING(UPPER(REPLACE(`fEpisodeSeries`.`value`, '-', '')), 15, 2),
									SUBSTRING(UPPER(REPLACE(`fEpisodeSeries`.`value`, '-', '')), 13, 2),
									SUBSTRING(UPPER(REPLACE(`fEpisodeSeries`.`value`, '-', '')), 17, 17)
								))
							INNER JOIN (
								SELECT `fVersionPlatform`.`value` AS `productionTypeId`,
									   `fVersionEpisodeId`.`value` AS `episodeIdStr`,
									   UNHEX(CONCAT(
										SUBSTRING(UPPER(REPLACE(`fVersionEpisodeId`.`value`, '-', '')), 7, 2),
										SUBSTRING(UPPER(REPLACE(`fVersionEpisodeId`.`value`, '-', '')), 5, 2),
										SUBSTRING(UPPER(REPLACE(`fVersionEpisodeId`.`value`, '-', '')), 3, 2),
										SUBSTRING(UPPER(REPLACE(`fVersionEpisodeId`.`value`, '-', '')), 1, 2),
										SUBSTRING(UPPER(REPLACE(`fVersionEpisodeId`.`value`, '-', '')), 11, 2),
										SUBSTRING(UPPER(REPLACE(`fVersionEpisodeId`.`value`, '-', '')), 9, 2),
										SUBSTRING(UPPER(REPLACE(`fVersionEpisodeId`.`value`, '-', '')), 15, 2),
										SUBSTRING(UPPER(REPLACE(`fVersionEpisodeId`.`value`, '-', '')), 13, 2),
										SUBSTRING(UPPER(REPLACE(`fVersionEpisodeId`.`value`, '-', '')), 17, 17)
									  )) AS `episodeId`
								FROM Fields `fVersionRundown`
								INNER JOIN (
										SELECT 
											CONVERT( LOWER(CONCAT('7817cbdf-1de3-47b5-a952-c189b4a3a071_',
											MID(HEX(d.`Collectionid`), 7,2),
											MID(HEX(d.`Collectionid`), 5,2),
											MID(HEX(d.`Collectionid`), 3,2),
											LEFT(HEX(d.`Collectionid`), 2),'-',
											MID(HEX(d.`Collectionid`), 11,2),
											MID(HEX(d.`Collectionid`), 9,2),'-',
											MID(HEX(d.`Collectionid`), 15,2),
											MID(HEX(d.`Collectionid`), 13,2),'-',
											MID(HEX(d.`Collectionid`), 17,4), '-', 
											RIGHT(HEX(d.`Collectionid`), 12))) USING latin1) as `collectionId`
										FROM Fields f
										INNER JOIN DataObjects d ON f.DataObjectid = d.id
										WHERE FieldTypeid = UNHEX('<%SegmentContainer.Video.MySql%>')
											AND `value` =  @segmentId
											AND d.`status` = 1
								) `segments` ON `fVersionRundown`.`value` = `segments`.`collectionId`
								INNER JOIN Fields `fVersionPlatform` ON `fVersionRundown`.DataObjectid = `fVersionPlatform`.DataObjectid AND `fVersionPlatform`.FieldTypeid = UNHEX('<%Version.Platform.MySql%>')
								INNER JOIN Fields `fVersionEpisodeId` ON `fVersionRundown`.DataObjectid = `fVersionEpisodeId`.DataObjectid AND `fVersionEpisodeId`.FieldTypeid = UNHEX('<%Version.CollectionID.MySql%>')
								WHERE `fVersionRundown`.FieldTypeid = UNHEX('<%Version.Rundown.MySql%>')
							) `versions` ON `fEpisodeTitle`.DataObjectid = `versions`.`episodeId` AND `fEpisodeTitle`.FieldTypeid = UNHEX('<%Episode.Title.MySql%>')
							WHERE ( `fSeriesName`.`value` = 'SESAME STREET' AND `fEpisodeType`.`value` = 1 AND  `versions`.`productionTypeId` IN ( 2, 6, 8, 21, 24, 30, 38, 42, 43, 44, 45 ) )
                                OR ( `fSeriesName`.`value` = 'SESAME STREET' AND `fEpisodeType`.`value` != 1 )
								OR ( `fSeriesName`.`value` != 'SESAME STREET' )
						) t
						GROUP BY episodeIdStr,
								 series,
								 season,
								 showNo,
								 collectionType,
							     collectionTypeId,
								 title,
                                 videoId;
                    ");

                    cmd.Parameters.Add(segmentIdParam);

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            var list = new List<string>();
                            for (int i = 0; i < result.FieldCount; ++i)
                            {
                                list.Add(result.IsDBNull(i) ? null : result.GetStringLoose(i));
                            }

                            retList.Add(list);
                        }
                    }
                }
            }

            return retList;
        }
    }
}
