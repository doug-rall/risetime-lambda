using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public bool TryAddVideosToVersion(Guid version, string username, List<Guid> videos, out Exception exception)
        {
            var collectionCreateHeader = "INSERT INTO Collections (`silo`, `id`, `status`) VALUES {0};";
            var collectionCreateProto = "(UNHEX('DFCB1778E31DB547A952C189B4A3A071'), UNHEX('{0}'), 1)";
            var doCreateHeader = "INSERT INTO DataObjects ( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` ) VALUES {0};";
            var doCreateProto = "(UNHEX('{0}'), UNHEX('{1}'), 1, UNHEX('{2}'), UNHEX('DFCB1778E31DB547A952C189B4A3A071'), '{3}', utc_timestamp(), '{3}', utc_timestamp())";
            var fieldUpdateProto = "UPDATE Fields SET `value` = '{0}' WHERE FieldTypeid = UNHEX('{1}') AND DataObjectid = UNHEX('{2}');";
            var fieldCreateHeader = "INSERT INTO Fields ( `FieldTypeid`, `DataObjectid`, `id`, `value` ) VALUES {0};";
            var fieldCreateProto = "( UNHEX('{0}'), UNHEX('{1}'), UNHEX('{2}'), {3} )";
            var doUpdateProto = "UPDATE DataObjects SET `Modified` = utc_timestamp(), `ModifiedBy` = '{0}' WHERE id = UNHEX('{1}');";

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        int? status = null;
                        int videoCount = 0;
                        int? maxSequenceNo = null;
                        Guid? episodeId = null;
                        Guid? rundownCollectionId = null;
                        Guid? rundownCollectionSilo = null;

                        var collectionsToCreate = new List<string>();
                        var doObjectsToCreate = new List<string>();
                        var fieldsToUpdate = new List<string>();
                        var fieldsToCreate = new List<string>();
                        var doObjectsToUpdate = new List<string>();

                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;

                            var versionParam = new MySqlParameter("@version", MySqlDbType.VarString);
                            versionParam.Value = getGuidForMySql(version);
                            cmd.Parameters.Add(versionParam);

                            cmd.CommandText = TableFields.Format(@"
								SELECT `version`.`rundownId`, 
									   `version`.`rundownSilo`, 
                                       MAX(CAST(`fSequence`.`value` AS UNSIGNED)), 
                                       COUNT(`video`.id),
                                       `version`.`episodeId`
								FROM (
                                    SELECT    UNHEX(CONCAT(      
			                                      SUBSTRING(REPLACE(RIGHT(`fVersionRundown`.`value`, 36), '-', ''), 7, 2),
			                                      SUBSTRING(REPLACE(RIGHT(`fVersionRundown`.`value`, 36), '-', ''), 5, 2),
			                                      SUBSTRING(REPLACE(RIGHT(`fVersionRundown`.`value`, 36), '-', ''), 3, 2),
			                                      SUBSTRING(REPLACE(RIGHT(`fVersionRundown`.`value`, 36), '-', ''), 1, 2),
			                                      SUBSTRING(REPLACE(RIGHT(`fVersionRundown`.`value`, 36), '-', ''), 11, 2),
			                                      SUBSTRING(REPLACE(RIGHT(`fVersionRundown`.`value`, 36), '-', ''), 9, 2),
			                                      SUBSTRING(REPLACE(RIGHT(`fVersionRundown`.`value`, 36), '-', ''), 15, 2),
			                                      SUBSTRING(REPLACE(RIGHT(`fVersionRundown`.`value`, 36), '-', ''), 13, 2),
			                                      SUBSTRING(REPLACE(RIGHT(`fVersionRundown`.`value`, 36), '-', ''), 17, 17)
		                                       )) AS `rundownId`,
                                               UNHEX(CONCAT(      
			                                      SUBSTRING(REPLACE(LEFT(`fVersionRundown`.`value`, 36), '-', ''), 7, 2),
			                                      SUBSTRING(REPLACE(LEFT(`fVersionRundown`.`value`, 36), '-', ''), 5, 2),
			                                      SUBSTRING(REPLACE(LEFT(`fVersionRundown`.`value`, 36), '-', ''), 3, 2),
			                                      SUBSTRING(REPLACE(LEFT(`fVersionRundown`.`value`, 36), '-', ''), 1, 2),
			                                      SUBSTRING(REPLACE(LEFT(`fVersionRundown`.`value`, 36), '-', ''), 11, 2),
			                                      SUBSTRING(REPLACE(LEFT(`fVersionRundown`.`value`, 36), '-', ''), 9, 2),
			                                      SUBSTRING(REPLACE(LEFT(`fVersionRundown`.`value`, 36), '-', ''), 15, 2),
			                                      SUBSTRING(REPLACE(LEFT(`fVersionRundown`.`value`, 36), '-', ''), 13, 2),
			                                      SUBSTRING(REPLACE(LEFT(`fVersionRundown`.`value`, 36), '-', ''), 17, 17)
		                                       )) AS `rundownSilo`,
                                               `fVersionEpisodeId`.`value` AS `episodeId`
                                    FROM Fields `fVersionRundown`
                                    LEFT OUTER JOIN Fields `fVersionEpisodeId` ON `fVersionEpisodeId`.DataObjectid = `fVersionRundown`.DataObjectid 
										AND `fVersionEpisodeId`.FieldTypeid = UNHEX('<%Version.CollectionID.MySql%>')
                                    WHERE `fVersionRundown`.FieldTypeid = UNHEX('<%Version.Rundown.MySql%>')
										AND `fVersionRundown`.DataObjectid = UNHEX( @version )
								) `version` 
                                LEFT JOIN DataObjects `video` ON `video`.Collectionid = `version`.`rundownId` AND `video`.Collectionsilo = `version`.`rundownSilo`
                                LEFT JOIN Fields `fSequence` ON `video`.id = `fSequence`.DataObjectid AND `fSequence`.FieldTypeid = UNHEX('<%SegmentContainer.Sequence.MySql%>')
                                GROUP BY `version`.`rundownId`, `version`.`rundownSilo`, `version`.`episodeId`;
                            ");

                            using (var result = cmd.ExecuteReader())
                            {
                                if (result.Read())
                                {
                                    if (!result.IsDBNull(4) && Guid.TryParse(result.GetStringLoose(4), out Guid id))
                                    {
                                        episodeId = id;

                                        if (!result.IsDBNull(0))
                                        {
                                            rundownCollectionId = result.GetGuid(0);
                                        }

                                        if (!result.IsDBNull(1))
                                        {
                                            rundownCollectionSilo = result.GetGuid(1);
                                        }

                                        if (!result.IsDBNull(2))
                                        {
                                            maxSequenceNo = result.GetInt32(2);
                                        }

                                        videoCount = result.GetInt32(3);
                                    }
                                    else
                                    {
                                        exception = new Exception("Cannot find version data");

                                        transaction.Rollback();
                                        return false;
                                    }
                                }
                            }
                        }

                        if (!rundownCollectionId.HasValue)
                        {
                            rundownCollectionId = Guid.NewGuid();

                            collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(rundownCollectionId.Value)));
                            fieldsToUpdate.Add(string.Format(fieldUpdateProto, "7817cbdf-1de3-47b5-a952-c189b4a3a071_" + rundownCollectionId.Value.ToString(), TableFields.Version.Rundown.MySql, getGuidForMySql(version)));
                        }

                        var videoList = new List<Tuple<Guid, string>>();

                        using (var cmd = conn.CreateCommand())
                        {
                            var arr = videos.Select(e => ConvertGuidForMySql(e)).ToArray();

                            cmd.Transaction = transaction;
                            cmd.CommandText = TableFields.Format(string.Format(@"

                                    SELECT `fElapsedTime`.DataObjectid,
                                           `fElapsedTime`.`value`
                                    FROM Fields `fElapsedTime`
                                    WHERE `fElapsedTime`.FieldTypeid = UNHEX('<%Segment.ElapsedTime.MySql%>')
	                                    AND `fElapsedTime`.DataObjectid IN ( {0} );

                            ", string.Join(",", arr)));

                            using (var result = cmd.ExecuteReader())
                            {
                                while (result.Read())
                                {
                                    var guid = result.GetGuid(0);
                                    var elapsedTime = result.IsDBNull(1) ? null : result.GetStringLoose(1);

                                    videoList.Add(new Tuple<Guid, string>(guid, elapsedTime));
                                }
                            }
                        }

                        if (videoList.Count() == videos.Count)
                        {
                            var sequenceNo = maxSequenceNo.HasValue ? maxSequenceNo.Value : 0;

                            foreach (var video in videoList)
                            {
                                ++sequenceNo;

                                var id = Guid.NewGuid();

                                doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(id), TableFields.SegmentContainer.DataObjectType.MySql, getGuidForMySql(rundownCollectionId.Value), username.Replace("'", "''")));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.SegmentContainer.Id.MySql, getGuidForMySql(id), getGuidForMySql(Guid.NewGuid()), "NULL")); //id
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "EC0D6AA393A2524B82E98B4F70E25020", getGuidForMySql(id), getGuidForMySql(Guid.NewGuid()), "NULL")); //lastModified
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.SegmentContainer.Sequence.MySql, getGuidForMySql(id), getGuidForMySql(Guid.NewGuid()), "'" + sequenceNo.ToString() + "'")); //sequence
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.SegmentContainer.ElapsedTime.MySql, getGuidForMySql(id), getGuidForMySql(Guid.NewGuid()), "'" + video.Item2 + "'")); //elapsedTime
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.SegmentContainer.Video.MySql, getGuidForMySql(id), getGuidForMySql(Guid.NewGuid()), "'" + video.Item1.ToString() + "'")); //segmentGuid
                            }

                            // update episode last modified
                            doObjectsToUpdate.Add(string.Format(doUpdateProto, username.Replace("'", "''"), getGuidForMySql(episodeId.Value)));

                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.CommandText = (collectionsToCreate.Count > 0 ? string.Format(collectionCreateHeader, string.Join(",\n", collectionsToCreate)) : "") +
                                                  string.Format(doCreateHeader, string.Join(",\n", doObjectsToCreate)) +
                                                  string.Join("\n", fieldsToUpdate) +
                                                  string.Format(fieldCreateHeader, string.Join(",\n", fieldsToCreate)) +
                                                  string.Join("\n", doObjectsToUpdate);

                                cmd.ExecuteNonQuery();
                            }

                            exception = null;

                            transaction.Commit();
                            return true;
                        }
                        else
                        {
                            exception = new Exception("Video data is missing");

                            transaction.Rollback();
                            return false;
                        }
                    }
                    catch (Exception ex)
                    {
                        exception = ex;

                        transaction.Rollback();
                        return false;
                    }
                }
            }
        }
    }
}
