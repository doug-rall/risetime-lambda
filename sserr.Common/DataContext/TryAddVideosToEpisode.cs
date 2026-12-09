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
        public bool TryAddVideosToEpisode(Guid episode, string username, List<Guid> videos, bool isAdmin, out Exception exception)
        {
            var rundowns = new List<Tuple<Guid, Guid?, Guid?, int, int>>();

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
                        var collectionsToCreate = new List<string>();
                        var doObjectsToCreate = new List<string>();
                        var fieldsToUpdate = new List<string>();
                        var fieldsToCreate = new List<string>();
                        var doObjectsToUpdate = new List<string>();

                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;

                            var episodeParam = new MySqlParameter("@episode", MySqlDbType.VarString);
                            episodeParam.Value = getGuidForMySql(episode);
                            cmd.Parameters.Add(episodeParam);

                            cmd.CommandText = TableFields.Format(@"

                                SELECT `version`.id,
                                       `version`.rundown_silo, 
	                                   `version`.rundown_id, 
                                       MAX(CAST(`version`.`sequence` AS UNSIGNED)), 
                                       `version`.`status`
                                FROM (
	                                SELECT versions.id,
                                           `video`.Collectionsilo AS `rundown_silo`,
                                           `video`.Collectionid AS `rundown_id`,
                                           `fSequence`.`value` AS `sequence`,
                                           `fVersionStatus`.`value` AS `status`
                                    FROM Fields `fEpisodeVersion`
                                    LEFT JOIN DataObjects `versions` 
		                                ON `versions`.Collectionid = UNHEX(CONCAT(      
				                                  SUBSTRING(REPLACE(RIGHT(`fEpisodeVersion`.`value`, 36), '-', ''), 7, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fEpisodeVersion`.`value`, 36), '-', ''), 5, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fEpisodeVersion`.`value`, 36), '-', ''), 3, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fEpisodeVersion`.`value`, 36), '-', ''), 1, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fEpisodeVersion`.`value`, 36), '-', ''), 11, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fEpisodeVersion`.`value`, 36), '-', ''), 9, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fEpisodeVersion`.`value`, 36), '-', ''), 15, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fEpisodeVersion`.`value`, 36), '-', ''), 13, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fEpisodeVersion`.`value`, 36), '-', ''), 17, 17)
			                                   ))
		                                   AND `versions`.Collectionsilo = UNHEX(CONCAT(      
				                                  SUBSTRING(REPLACE(LEFT(`fEpisodeVersion`.`value`, 36), '-', ''), 7, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fEpisodeVersion`.`value`, 36), '-', ''), 5, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fEpisodeVersion`.`value`, 36), '-', ''), 3, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fEpisodeVersion`.`value`, 36), '-', ''), 1, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fEpisodeVersion`.`value`, 36), '-', ''), 11, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fEpisodeVersion`.`value`, 36), '-', ''), 9, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fEpisodeVersion`.`value`, 36), '-', ''), 15, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fEpisodeVersion`.`value`, 36), '-', ''), 13, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fEpisodeVersion`.`value`, 36), '-', ''), 17, 17)
			                                   ))
                                          AND `versions`.`status` = 1
                                    LEFT JOIN Fields `fVersionRundown` ON `fVersionRundown`.DataObjectid = `versions`.id AND `fVersionRundown`.FieldTypeid = UNHEX('<%Version.Rundown.MySql%>')
                                    LEFT JOIN Fields `fVersionStatus` ON `fVersionStatus`.DataObjectid = `versions`.id AND `fVersionStatus`.FieldTypeid = UNHEX('<%Version.VersionStatus.MySql%>')
                                    LEFT JOIN DataObjects `video`
		                                ON `video`.Collectionid = UNHEX(CONCAT(      
				                                  SUBSTRING(REPLACE(RIGHT(`fVersionRundown`.`value`, 36), '-', ''), 7, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fVersionRundown`.`value`, 36), '-', ''), 5, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fVersionRundown`.`value`, 36), '-', ''), 3, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fVersionRundown`.`value`, 36), '-', ''), 1, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fVersionRundown`.`value`, 36), '-', ''), 11, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fVersionRundown`.`value`, 36), '-', ''), 9, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fVersionRundown`.`value`, 36), '-', ''), 15, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fVersionRundown`.`value`, 36), '-', ''), 13, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fVersionRundown`.`value`, 36), '-', ''), 17, 17)
			                                   ))
		                                   AND `video`.Collectionsilo = UNHEX(CONCAT(      
				                                  SUBSTRING(REPLACE(LEFT(`fVersionRundown`.`value`, 36), '-', ''), 7, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fVersionRundown`.`value`, 36), '-', ''), 5, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fVersionRundown`.`value`, 36), '-', ''), 3, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fVersionRundown`.`value`, 36), '-', ''), 1, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fVersionRundown`.`value`, 36), '-', ''), 11, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fVersionRundown`.`value`, 36), '-', ''), 9, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fVersionRundown`.`value`, 36), '-', ''), 15, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fVersionRundown`.`value`, 36), '-', ''), 13, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fVersionRundown`.`value`, 36), '-', ''), 17, 17)
			                                   ))
                                    LEFT JOIN Fields `fSequence` ON `video`.id = `fSequence`.DataObjectid AND `fSequence`.FieldTypeid = UNHEX('<%SegmentContainer.Sequence.MySql%>')
	                                WHERE `fEpisodeVersion`.FieldTypeid = UNHEX('<%Episode.Versions.MySql%>')
		                                AND `fEpisodeVersion`.DataObjectid = UNHEX(@episode)
                                ) `version`
                                GROUP BY `version`.id, `version`.rundown_silo, `version`.rundown_id, `version`.`status`;
                            ");

                            using (var result = cmd.ExecuteReader())
                            {
                                while (result.Read())
                                {
                                    if (!result.IsDBNull(0))
                                    {
                                        var version = result.GetGuid(0);

                                        Guid? rundownCollectionSilo = null;
                                        if (!result.IsDBNull(1))
                                        {
                                            rundownCollectionSilo = result.GetGuid(1);
                                        }

                                        Guid? rundownCollectionId = null;
                                        if (!result.IsDBNull(2))
                                        {
                                            rundownCollectionId = result.GetGuid(2);
                                        }

                                        int sequence = 0;
                                        if (!result.IsDBNull(3))
                                        {
                                            sequence = result.GetInt32(3);
                                        }

                                        int status = 0;
                                        if (!result.IsDBNull(4))
                                        {
                                            status = result.GetInt32(4);
                                        }

                                        rundowns.Add(new Tuple<Guid, Guid?, Guid?, int, int>(version, rundownCollectionSilo, rundownCollectionId, sequence, status));
                                    }
                                }
                            }
                        }

                        if (rundowns.Count == 0)
                        {
                            exception = new Exception("Cannot find version data");

                            return false;
                        }

                        if (!isAdmin && rundowns.Exists(rundown => rundown.Item5 == versionLockedStatus))
                        {
                            exception = new Exception("Contains locked version");

                            return false;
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
                            foreach (var rundown in rundowns)
                            {
                                Guid? rundownCollectionId = rundown.Item3;

                                if (!rundownCollectionId.HasValue)
                                {
                                    rundownCollectionId = Guid.NewGuid();

                                    collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(rundownCollectionId.Value)));
                                    fieldsToUpdate.Add(string.Format(fieldUpdateProto, "7817cbdf-1de3-47b5-a952-c189b4a3a071_" + rundownCollectionId.Value.ToString(), TableFields.Version.Rundown.MySql, getGuidForMySql(rundown.Item1)));
                                }

                                var sequenceNo = rundown.Item4;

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
                            }

                            // update episode last modified
                            doObjectsToUpdate.Add(string.Format(doUpdateProto, username.Replace("'", "''"), getGuidForMySql(episode)));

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
