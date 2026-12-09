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
        private const int videoLockedStatus = 10;
        public bool TryAddAudioToSegment(Guid segment, List<Guid> audio, string username, bool isAdmin, out Exception exception)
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
                        int audioCount = 0;
                        int maxSequenceNo = 0;
                        Guid? audioCollectionId = null;
                        Guid? audioCollectionSilo = null;

                        var collectionsToCreate = new List<string>();
                        var doObjectsToCreate = new List<string>();
                        var fieldsToUpdate = new List<string>();
                        var fieldsToCreate = new List<string>();
                        var doObjectsToUpdate = new List<string>();

                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;

                            var segmentParam = new MySqlParameter("@segment", MySqlDbType.VarString);
                            segmentParam.Value = getGuidForMySql(segment);
                            cmd.Parameters.Add(segmentParam);

                            cmd.CommandText = TableFields.Format(@"
                                SELECT `segment`.`audioId`, 
	                                   `segment`.`audioSilo`, 
	                                   MAX(CAST(`fSequence`.`value` AS UNSIGNED)), 
	                                   COUNT(`audio`.id),
                                       `segment`.`status`
                                FROM (
	                                SELECT    UNHEX(CONCAT(      
				                                  SUBSTRING(REPLACE(RIGHT(`fSegmentAudio`.`value`, 36), '-', ''), 7, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fSegmentAudio`.`value`, 36), '-', ''), 5, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fSegmentAudio`.`value`, 36), '-', ''), 3, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fSegmentAudio`.`value`, 36), '-', ''), 1, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fSegmentAudio`.`value`, 36), '-', ''), 11, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fSegmentAudio`.`value`, 36), '-', ''), 9, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fSegmentAudio`.`value`, 36), '-', ''), 15, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fSegmentAudio`.`value`, 36), '-', ''), 13, 2),
				                                  SUBSTRING(REPLACE(RIGHT(`fSegmentAudio`.`value`, 36), '-', ''), 17, 17)
			                                   )) AS `audioId`,
			                                   UNHEX(CONCAT(      
				                                  SUBSTRING(REPLACE(LEFT(`fSegmentAudio`.`value`, 36), '-', ''), 7, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fSegmentAudio`.`value`, 36), '-', ''), 5, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fSegmentAudio`.`value`, 36), '-', ''), 3, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fSegmentAudio`.`value`, 36), '-', ''), 1, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fSegmentAudio`.`value`, 36), '-', ''), 11, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fSegmentAudio`.`value`, 36), '-', ''), 9, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fSegmentAudio`.`value`, 36), '-', ''), 15, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fSegmentAudio`.`value`, 36), '-', ''), 13, 2),
				                                  SUBSTRING(REPLACE(LEFT(`fSegmentAudio`.`value`, 36), '-', ''), 17, 17)
			                                   )) AS `audioSilo`,
                                               `fSegmentStatus`.`value` AS `status`
	                                FROM Fields `fSegmentAudio`
                                    INNER JOIN Fields `fSegmentStatus` ON `fSegmentStatus`.DataObjectid = `fSegmentAudio`.DataObjectid AND `fSegmentStatus`.FieldTypeid = UNHEX('<%Segment.Status.MySql%>')
	                                WHERE `fSegmentAudio`.FieldTypeid = UNHEX('<%Segment.Audio.MySql%>')
		                                AND `fSegmentAudio`.DataObjectid = UNHEX( @segment )
                                ) `segment`
                                LEFT JOIN DataObjects `audio` ON `audio`.Collectionid = `segment`.`audioId` AND `audio`.Collectionsilo = `segment`.`audioSilo`
                                LEFT JOIN Fields `fSequence` ON `audio`.id = `fSequence`.DataObjectid AND `fSequence`.FieldTypeid = UNHEX('<%AudioContainer.Sequence.MySql%>')
                                GROUP BY `segment`.`audioId`, `segment`.`audioSilo`, `segment`.`status`;
                            ");

                            using (var result = cmd.ExecuteReader())
                            {
                                if (result.Read())
                                {
                                    if (!result.IsDBNull(0))
                                    {
                                        audioCollectionId = result.GetGuid(0);
                                    }

                                    if (!result.IsDBNull(1))
                                    {
                                        audioCollectionSilo = result.GetGuid(1);
                                    }

                                    if (!result.IsDBNull(2))
                                    {
                                        maxSequenceNo = result.GetInt32(2);
                                    }

                                    audioCount = result.GetInt32(3);

                                    if (!result.IsDBNull(4))
                                    {
                                        status = result.GetInt32(4);
                                    }
                                }
                            }
                        }

                        if (!isAdmin && status == videoLockedStatus)
                        {
                            exception = new Exception("Video is locked");

                            return false;
                        }

                        if (!audioCollectionId.HasValue)
                        {
                            audioCollectionId = Guid.NewGuid();

                            collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(audioCollectionId.Value)));
                            fieldsToUpdate.Add(string.Format(fieldUpdateProto, "7817cbdf-1de3-47b5-a952-c189b4a3a071_" + audioCollectionId.Value.ToString(), TableFields.Segment.Audio.MySql, getGuidForMySql(segment)));
                        }

                        var audioList = new List<Tuple<Guid, string>>();

                        using (var cmd = conn.CreateCommand())
                        {
                            var arr = audio.Select(e => ConvertGuidForMySql(e)).ToArray();

                            cmd.Transaction = transaction;
                            cmd.CommandText = TableFields.Format(string.Format(@"

                                    SELECT `fElapsedTime`.DataObjectid,
                                           `fElapsedTime`.`value`
                                    FROM Fields `fElapsedTime`
                                    WHERE `fElapsedTime`.FieldTypeid = UNHEX('<%Audio.RecordedTime.MySql%>')
	                                    AND `fElapsedTime`.DataObjectid IN ( {0} );

                            ", string.Join(",", arr)));

                            using (var result = cmd.ExecuteReader())
                            {
                                while (result.Read())
                                {
                                    var guid = result.GetGuid(0);
                                    var elapsedTime = result.IsDBNull(1) ? null : result.GetStringLoose(1);

                                    audioList.Add(new Tuple<Guid, string>(guid, elapsedTime));
                                }
                            }
                        }

                        if (audioList.Count() == audio.Count)
                        {
                            foreach (var a in audioList)
                            {
                                ++maxSequenceNo;

                                var id = Guid.NewGuid();

                                doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(id), TableFields.AudioContainer.DataObjectType.MySql, getGuidForMySql(audioCollectionId.Value), username.Replace("'", "''")));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContainer.Id.MySql, getGuidForMySql(id), getGuidForMySql(Guid.NewGuid()), "NULL")); //id
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "CD6758267106534888E2C45348DD5EE7", getGuidForMySql(id), getGuidForMySql(Guid.NewGuid()), "NULL")); //lastModified
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContainer.Sequence.MySql, getGuidForMySql(id), getGuidForMySql(Guid.NewGuid()), "'" + maxSequenceNo.ToString() + "'")); //sequence
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContainer.ElapsedTime.MySql, getGuidForMySql(id), getGuidForMySql(Guid.NewGuid()), "'" + a.Item2 + "'")); //elapsedTime
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContainer.Audio.MySql, getGuidForMySql(id), getGuidForMySql(Guid.NewGuid()), "'" + a.Item1.ToString() + "'")); //audioGuid
                            }

                            // update episode last modified
                            doObjectsToUpdate.Add(string.Format(doUpdateProto, username.Replace("'", "''"), getGuidForMySql(segment)));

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
                            exception = new Exception("Audio data is missing");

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
