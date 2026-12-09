using Amazon.Lambda.Core;
using DocumentFormat.OpenXml.Office.Word;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using static sserr.Common.TableFields;

namespace sserr.Common
{
    public partial class DataContext
    {
        public string DeleteSegment(Guid id, string user)
        {
            LambdaLogger.Log($"entered DeleteSegment(id:{id}, user:{user}");
            string retValue = null;

            try
            {
                using (var conn = CreateConnection())
                {
                    conn.Open();
                    using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                    {
                        using (var cmd = conn.CreateCommand())
                        {
                            var dotnetidParam = new MySqlParameter("@dotnetid", MySqlDbType.String);
                            dotnetidParam.Value = id.ToString("D");
                            cmd.Parameters.Add(dotnetidParam);
                            cmd.Transaction = transaction;
                            cmd.CommandText = @"

                            SELECT COUNT(*)
                            FROM Fields f
                            INNER JOIN DataObjects d ON f.DataObjectid = d.id AND d.`status` = 1
                            WHERE f.FieldTypeid = UNHEX('FCF38A5D8F24DE45999F4B696ED146A6')
                                AND f.`value` = @dotnetid

                        ";

                            //get count of episodes this segment is in
                            var cnt = Convert.ToInt32(cmd.ExecuteScalar());

                            LambdaLogger.Log($"episode check (count:{cnt}, query:{cmd.CommandText}");

                            if (cnt > 0)
                            {
                                return "Episodes exist for this segment.";
                            }
                        }

                        Guid? audioContainer_id = null;
                        Guid? audioContainer_silo = null;

                        using (var cmd = conn.CreateCommand())
                        {
                            var dotnetidParam = new MySqlParameter("@id", MySqlDbType.String);
                            dotnetidParam.Value = getGuidForMySql(id);
                            cmd.Parameters.Add(dotnetidParam);

                            cmd.Transaction = transaction;
                            cmd.CommandText = @"
                                        SELECT `value` FROM `Fields` 
                                        WHERE FieldTypeid = UNHEX('6EA109DA64D2184ABD8BBEA72D308EE6')
                                        AND DataObjectid = UNHEX( @id );
                                     ";

                            using (var result = cmd.ExecuteReader())
                            {
                                if (result.Read())
                                {
                                    if (!result.IsDBNull(0))
                                    {
                                        var kc = result.GetStringLoose(0);
                                        var usides = kc.Split('_');

                                        if (usides.Length == 2)
                                        {
                                            if (Guid.TryParse(usides[0], out Guid gSilo) && Guid.TryParse(usides[1], out Guid gId))
                                            {
                                                audioContainer_id = gId;
                                                audioContainer_silo = gSilo;
                                            }
                                        }
                                    }
                                }

                                LambdaLogger.Log($"grabbing audio id:{audioContainer_id}, query:{cmd.CommandText}");
                            }
                        }




                        if (retValue == null)
                        {
                            //vwf_goals
                            //LEFT OUTER JOIN `Fields` fGoals ON fGoals.FieldTypeid = UNHEX('2B3045E32F9C3C418D1E6283B2C147B1') and fGoals.DataObjectid = dataObjs.id
                            Guid? goalsId = null;
                            using (var cmd = conn.CreateCommand())
                            {
                                var dotnetidParam = new MySqlParameter("@id", MySqlDbType.String);
                                dotnetidParam.Value = getGuidForMySql(id);
                                cmd.Parameters.Add(dotnetidParam);

                                cmd.Transaction = transaction;
                                cmd.CommandText = @"
                                                SELECT `value` 
                                                FROM Fields 
                                                WHERE FieldTypeid = UNHEX('2B3045E32F9C3C418D1E6283B2C147B1') 
                                                AND DataObjectid = UNHEX( @id );
                                ";

                                using (var result = cmd.ExecuteReader())
                                {
                                    while (result.Read())
                                    {
                                        if (!result.IsDBNull(0) && Guid.TryParse(result.GetStringLoose(0), out Guid g))
                                        {
                                            goalsId = g;
                                        }
                                    }

                                    LambdaLogger.Log($"grabbing goals id:{goalsId}, query:{cmd.CommandText}");

                                }
                            }

                            if (goalsId.HasValue)
                            {
                                LambdaLogger.Log($"deleteing goals...");
                                retValue = DeleteDataObject(conn, transaction, goalsId.Value, false);
                                LambdaLogger.Log($"goals deleted retValue:{retValue}...");
                            }

                            if (retValue == null)
                            {
                                //vwf_roles
                                //LEFT OUTER JOIN `Fields` fRoles ON fRoles.FieldTypeid = UNHEX('A6F7E4BFAEB9534491DDEC615BA3CBB9') and fRoles.DataObjectid = dataObjs.id 
                                Guid? rolesId = null;
                                using (var cmd = conn.CreateCommand())
                                {
                                    var dotnetidParam = new MySqlParameter("@id", MySqlDbType.String);
                                    dotnetidParam.Value = getGuidForMySql(id);
                                    cmd.Parameters.Add(dotnetidParam);

                                    cmd.Transaction = transaction;
                                    cmd.CommandText = @"
                                                SELECT `value` 
                                                FROM Fields 
                                                WHERE FieldTypeid = UNHEX('A6F7E4BFAEB9534491DDEC615BA3CBB9') 
                                                AND DataObjectid = UNHEX( @id );
                                ";

                                    using (var result = cmd.ExecuteReader())
                                    {
                                        while (result.Read())
                                        {
                                            if (!result.IsDBNull(0) && Guid.TryParse(result.GetStringLoose(0), out Guid r))
                                            {
                                                rolesId = r;
                                            }
                                        }

                                        LambdaLogger.Log($"grabbing goals id:{goalsId}, query:{cmd.CommandText}");
                                    }
                                }



                                Guid? keyCharacters_id = null;
                                Guid? keyCharacters_silo = null;

                                Guid? roles_id = null;
                                Guid? roles_silo = null;

                                if (rolesId.HasValue)
                                {
                                    //vwf_participant_container
                                    //LEFT OUTER JOIN `Fields` fKeyCharacters ON fKeyCharacters.FieldTypeid = UNHEX('656BA779B7112B40B791D6EC09D639DB') and fKeyCharacters.DataObjectid = dataObjs.id
                                    //LEFT OUTER JOIN `Fields` fRoles ON fRoles.FieldTypeid = UNHEX('644CDD7BB7988E49AB6D2D8C5374C937') and fRoles.DataObjectid = dataObjs.id

                                    using (var cmd = conn.CreateCommand())
                                    {
                                        var dotnetidParam = new MySqlParameter("@id", MySqlDbType.String);
                                        dotnetidParam.Value = getGuidForMySql(rolesId.Value);
                                        cmd.Parameters.Add(dotnetidParam);

                                        cmd.Transaction = transaction;
                                        cmd.CommandText = @"
                                        SELECT `value` FROM `Fields` 
                                        WHERE FieldTypeid = UNHEX('656BA779B7112B40B791D6EC09D639DB')
                                        AND DataObjectid = UNHEX( @id );
                                     ";

                                        using (var result = cmd.ExecuteReader())
                                        {
                                            if (result.Read())
                                            {
                                                if (!result.IsDBNull(0))
                                                {
                                                    var kc = result.GetStringLoose(0);
                                                    var usides = kc.Split('_');

                                                    if (usides.Length == 2)
                                                    {
                                                        if (Guid.TryParse(usides[0], out Guid gSilo) && Guid.TryParse(usides[1], out Guid gId))
                                                        {
                                                            keyCharacters_id = gId;
                                                            keyCharacters_silo = gSilo;
                                                        }
                                                    }
                                                }
                                            }

                                            LambdaLogger.Log($"grabbing key characters id:{keyCharacters_id}, query:{cmd.CommandText}");
                                        }
                                    }

                                    using (var cmd = conn.CreateCommand())
                                    {
                                        var dotnetidParam = new MySqlParameter("@id", MySqlDbType.String);
                                        dotnetidParam.Value = getGuidForMySql(rolesId.Value);
                                        cmd.Parameters.Add(dotnetidParam);

                                        cmd.Transaction = transaction;
                                        cmd.CommandText = @"
                                        SELECT `value` FROM `Fields` 
                                        WHERE FieldTypeid = UNHEX('644CDD7BB7988E49AB6D2D8C5374C937')
                                        AND DataObjectid = UNHEX( @id );
                                     ";

                                        using (var result = cmd.ExecuteReader())
                                        {
                                            if (result.Read())
                                            {
                                                if (!result.IsDBNull(0))
                                                {
                                                    var ro = result.GetStringLoose(0);
                                                    var usides = ro.Split('_');

                                                    if (usides.Length == 2)
                                                    {
                                                        if (Guid.TryParse(usides[0], out Guid gSilo) && Guid.TryParse(usides[1], out Guid gId))
                                                        {
                                                            roles_id = gId;
                                                            roles_silo = gSilo;
                                                        }
                                                    }
                                                }
                                            }

                                            LambdaLogger.Log($"grabbing roles id:{roles_id}, query:{cmd.CommandText}");
                                        }
                                    }
                                }

                                if (retValue == null && rolesId.HasValue)
                                {
                                    LambdaLogger.Log($"deleteing roles...");
                                    retValue = DeleteDataObject(conn, transaction, rolesId.Value, false);
                                    LambdaLogger.Log($"roles deleted retValue:{retValue}...");
                                }

                                if (retValue == null && audioContainer_id.HasValue && audioContainer_silo.HasValue)
                                {
                                    LambdaLogger.Log($"deleteing audio container...");
                                    retValue = DeleteDataObjectCollection(conn, transaction, audioContainer_silo.Value, audioContainer_id.Value, false);
                                    LambdaLogger.Log($"audio container deleted retValue:{retValue}...");
                                }

                                if (retValue == null && keyCharacters_id.HasValue && keyCharacters_silo.HasValue)
                                {
                                    LambdaLogger.Log($"deleteing key characters...");
                                    retValue = DeleteDataObjectCollection(conn, transaction, keyCharacters_silo.Value, keyCharacters_id.Value, false);
                                    LambdaLogger.Log($"key characters deleted retValue:{retValue}...");
                                }

                                if (retValue == null && roles_id.HasValue && roles_silo.HasValue)
                                {
                                    LambdaLogger.Log($"deleteing roles...");
                                    retValue = DeleteDataObjectCollection(conn, transaction, roles_silo.Value, roles_id.Value, false);
                                    LambdaLogger.Log($"roles deleted retValue:{retValue}...");
                                }

                                if (retValue == null)
                                {
                                    //CREATE TABLE IF NOT EXISTS `DeletedSegments` (
                                    // `id` varbinary(16),
                                    // `SES_Item_Id` text, 
                                    // `SES_Dis_Id` text, 
                                    // `SES_Series` text, 
                                    // `SES_Prod_Season` text, 
                                    // `SES_Prod_Item` text, 
                                    // `SES_Title` text, 
                                    // `SES_Seg_Type` text, 
                                    // `SES_Seg_Status` text, 
                                    // `SES_Language` text, 
                                    // `SES_Elaps_Time` text, 
                                    // `SeriesId` varchar(4),
                                    // `Modified` datetime,
                                    // `ModifiedBy` varchar(128),
                                    // `Created` datetime,
                                    // `CreatedBy` varchar(128),
                                    // `Deleted` datetime,
                                    // `DeletedBy` varchar(128),
                                    // PRIMARY KEY(`id`)
                                    //);

                                    using (var cmd = conn.CreateCommand())
                                    {
                                        var idParam = new MySqlParameter("@id", MySqlDbType.String);
                                        idParam.Value = getGuidForMySql(id);
                                        cmd.Parameters.Add(idParam);

                                        var userParam = new MySqlParameter("@user", MySqlDbType.String);
                                        userParam.Value = user;
                                        cmd.Parameters.Add(userParam);

                                        cmd.Transaction = transaction;
                                        cmd.CommandText = TableFields.Format(@"
                                        INSERT INTO DeletedSegments
                                        (`id`,
                                        `SES_Item_Id`,
                                        `SES_Dis_Id`,
                                        `SES_Series`,
                                        `SES_Prod_Season`,
                                        `SES_Prod_Item`,
                                        `SES_Title`,
                                        `SES_Seg_Type`,
                                        `SES_Seg_Status`,
                                        `SES_Language`,
                                        `SES_Elaps_Time`,
                                        `SeriesId`,
                                        `Modified`,
                                        `ModifiedBy`,
                                        `Created`,
                                        `CreatedBy`,
                                        `Deleted`,
                                        `DeletedBy`)
                                        SELECT
                                            id,
	                                        CONCAT(`SeriesId`, LPAD(`SES_Prod_Season`, 4, '0'), `SES_Prod_Item`) AS `SES_Item_Id`,
	                                        CONCAT(`SeriesId`, '-', LPAD(`SES_Prod_Season`, 4, '0'), '-', `SES_Prod_Item`) AS `SES_Dis_Id`,
	                                        `SES_Series`,
	                                        `SES_Prod_Season`,
	                                        `SES_Prod_Item`,
	                                        `SES_Title`,
	                                        `SES_Seg_Type`,
	                                        `SES_Seg_Status`,
	                                        `SES_Language`,
	                                        `SES_Elaps_Time`,
	                                        `SeriesId`,
	                                        `Modified`,
	                                        `ModifiedBy`,
	                                        `Created`,
	                                        `CreatedBy`,
	                                        utc_timestamp() AS `Deleted`,
                                            @user AS `DeletedBy`
                                        FROM (
                                            SELECT
                                                segs.id,
		                                        fSeriesName.`value` as `SES_Series`,
		                                        fSeason.`value` as `SES_Prod_Season`,
		                                        fItemNo.`value` as `SES_Prod_Item`,
		                                        fTitle.`value` as `SES_Title`,
		                                        SegmentTypes.`value` as `SES_Seg_Type`,
		                                        Statuses.`value` as `SES_Seg_Status`,
		                                        Languages.`value` as `SES_Language`,
		                                        fElapsedTime.`value` as `SES_Elaps_Time`,
		                                        LPAD(fSeriesId.`value`, 3, '0') AS `SeriesId`,
		                                        segs.Modified,
		                                        segs.ModifiedBy,
		                                        segs.Created,
		                                        segs.CreatedBy
	                                        FROM DataObjects segs
                                            LEFT JOIN Fields fSeries ON segs.id = fSeries.DataObjectid AND fSeries.FieldTypeid = UNHEX('<%Segment.Series.MySql%>')
                                            LEFT JOIN Fields fSeriesId ON fSeries.`value` = fSeriesId.DotNetDataObjectid AND fSeriesId.FieldTypeid = UNHEX('<%Series.Id.MySql%>')
                                            LEFT JOIN Fields fSeriesName ON fSeries.`value` = fSeriesName.DotNetDataObjectid AND fSeriesName.FieldTypeid = UNHEX('<%Series.Name.MySql%>')
                                            LEFT JOIN Fields fSeason ON segs.id = fSeason.DataObjectid AND fSeason.FieldTypeid = UNHEX('<%Segment.Season.MySql%>')
                                            LEFT JOIN Fields fItemNo ON segs.id = fItemNo.DataObjectid AND fItemNo.FieldTypeid = UNHEX('<%Segment.ItemNo.MySql%>')
                                            LEFT JOIN Fields fTitle ON segs.id = fTitle.DataObjectid AND fTitle.FieldTypeid = UNHEX('<%Segment.Title.MySql%>')
                                            LEFT JOIN Fields fSegmentTypeId ON segs.id = fSegmentTypeId.DataObjectid AND fSegmentTypeId.FieldTypeid = UNHEX('<%Segment.SegmentType.MySql%>')
                                            LEFT JOIN KeyValuePair SegmentTypes ON fSegmentTypeId.`value` = SegmentTypes.`key` AND SegmentTypes.setId = UNHEX('3099BCF9EEA5D74C8A301405C4D41773')
                                            LEFT JOIN Fields fStatusId ON segs.id = fStatusId.DataObjectid AND fStatusId.FieldTypeid = UNHEX('<%Segment.Status.MySql%>')
                                            LEFT JOIN KeyValuePair Statuses ON fStatusId.`value` = Statuses.`key` AND Statuses.setId = UNHEX('C243E2F85D5C2947B9912D9870814214')
                                            LEFT JOIN Fields fLanguageId ON segs.id = fLanguageId.DataObjectid AND fLanguageId.FieldTypeid = UNHEX('<%Segment.Language.MySql%>')
                                            LEFT JOIN KeyValuePair Languages ON fLanguageId.`value` = Languages.`key` AND Languages.setId = UNHEX('EFB33C0AD80C5A4D9D3969D160734350')
                                            LEFT JOIN Fields fElapsedTime ON segs.id = fElapsedTime.DataObjectid AND fElapsedTime.FieldTypeid = UNHEX('<%Segment.ElapsedTime.MySql%>')
	                                        WHERE segs.templateId = UNHEX('<%Segment.DataObjectType.MySql%>') AND segs.id = UNHEX( @id )
                                        ) s;
                                    ");

                                        cmd.ExecuteNonQuery();
                                        LambdaLogger.Log($"insert into DeleteSegments query:{cmd.CommandText}");
                                    }

                                    LambdaLogger.Log($"deleting segment...");
                                    retValue = DeleteDataObject(conn, transaction, id, true);
                                    LambdaLogger.Log($"segment deleted retValue:{retValue}...");
                                }
                                else
                                {
                                    transaction.Rollback();
                                }
                            }
                        }

                        if (retValue != null)
                        {
                            LambdaLogger.Log($"retVal not null:{retValue}. rolling back transaction...");
                            transaction.Rollback();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw;
            }

            return retValue;
        }

        public List<DeletionResult> DeleteSegments(List<Guid> ids, string user)
        {
            var results = new List<DeletionResult>();

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        // Retrieve all relevant data for the provided segment IDs
                        var segmentData = new List<(Guid id, int episodeCount, Guid? audioContainerId, Guid? audioContainerSilo, Guid? goalsId, Guid? rolesId, Guid? keyCharactersId, Guid? keyCharactersSilo)>();

                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;

                            string idsInClause = string.Join(",", ids.Select(id => $"UNHEX('{id:N}')"));
                            cmd.CommandText = $@"
                                SELECT 
                                    segs.id,
                                    COUNT(e.id) AS episodeCount,
                                    fAudioContainer.`value` AS audioContainer,
                                    fGoals.`value` AS goalsId,
                                    fRoles.`value` AS rolesId,
                                    fKeyCharacters.`value` AS keyCharacters
                                FROM DataObjects segs
                                LEFT JOIN Fields fEpisode ON segs.id = fEpisode.DataObjectid AND fEpisode.FieldTypeid = UNHEX('<%Episode.Segment.MySql%>')
                                LEFT JOIN DataObjects e ON fEpisode.`value` = e.id AND e.`status` = 1
                                LEFT JOIN Fields fAudioContainer ON segs.id = fAudioContainer.DataObjectid AND fAudioContainer.FieldTypeid = UNHEX('<%Segment.AudioContainer.MySql%>')
                                LEFT JOIN Fields fGoals ON segs.id = fGoals.DataObjectid AND fGoals.FieldTypeid = UNHEX('<%Segment.Goals.MySql%>')
                                LEFT JOIN Fields fRoles ON segs.id = fRoles.DataObjectid AND fRoles.FieldTypeid = UNHEX('<%Segment.Roles.MySql%>')
                                LEFT JOIN Fields fKeyCharacters ON fRoles.`value` = fKeyCharacters.DotNetDataObjectid AND fKeyCharacters.FieldTypeid = UNHEX('<%Segment.KeyCharacters.MySql%>')
                                WHERE segs.id IN ({idsInClause})
                                GROUP BY segs.id;
                            ";

                            using (var reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    Guid id = reader.GetGuid(0);
                                    int episodeCount = reader.GetInt32(1);
                                    Guid? audioContainerId = parseGuid(reader, 2);
                                    Guid? audioContainerSilo = parseSilo(reader, 2);
                                    Guid? goalsId = parseGuid(reader, 3);
                                    Guid? rolesId = parseGuid(reader, 4);
                                    Guid? keyCharactersId = parseGuid(reader, 5);
                                    Guid? keyCharactersSilo = parseSilo(reader, 5);

                                    segmentData.Add((id, episodeCount, audioContainerId, audioContainerSilo, goalsId, rolesId, keyCharactersId, keyCharactersSilo));
                                }
                            }
                        }

                        // Process each segment and handle deletions
                        foreach (var segment in segmentData)
                        {
                            var result = ProcessSegmentDeletion(conn, transaction, segment, user);
                            results.Add(result);
                        }

                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }

            return results;
        }

        private DeletionResult ProcessSegmentDeletion(
            DbConnection conn,
            DbTransaction transaction,
            (Guid id, int episodeCount, Guid? audioContainerId, Guid? audioContainerSilo, Guid? goalsId, Guid? rolesId, Guid? keyCharactersId, Guid? keyCharactersSilo) segment,
            string user)
        {
            // Skip if segment is tied to episodes
            if (segment.episodeCount > 0)
            {
                return new DeletionResult
                {
                    Id = segment.id,
                    Success = false,
                    Message = "Segment is tied to episodes"
                };
            }

            string retValue = null;

            // Delete goals, roles, key characters, and audio containers if they exist
            if (segment.goalsId.HasValue)
                retValue = $"Error deleting goals {DeleteDataObject(conn, transaction, segment.goalsId.Value, false)}";

            if (retValue == null && segment.rolesId.HasValue)
                retValue = $"Error deleting additional roles and participants {DeleteDataObject(conn, transaction, segment.rolesId.Value, false)}";

            if (retValue == null && segment.keyCharactersId.HasValue && segment.keyCharactersSilo.HasValue)
                retValue = $"Error deleting key characters {DeleteDataObjectCollection(conn, transaction, segment.keyCharactersSilo.Value, segment.keyCharactersId.Value, false)}";

            if (retValue == null && segment.audioContainerId.HasValue && segment.audioContainerSilo.HasValue)
                retValue = $"Error deleting audio {DeleteDataObjectCollection(conn, transaction, segment.audioContainerSilo.Value, segment.audioContainerId.Value, false)}";

            // Finally, delete the segment itself
            if (retValue == null)
            {
                // Log to DeletedSegments table before deletion
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;

                    cmd.CommandText = $@"
                        INSERT INTO DeletedSegments
                        (`id`, `Deleted`, `DeletedBy`)
                        VALUES (UNHEX('{segment.id:N}'), UTC_TIMESTAMP(), @user)
                    ";

                    cmd.Parameters.Add(new MySqlParameter("@user", MySqlDbType.String) { Value = user });

                    cmd.ExecuteNonQuery();
                }

                retValue = DeleteDataObject(conn, transaction, segment.id, false);
            }

            if (retValue == null)
            {
                return new DeletionResult
                {
                    Id = segment.id,
                    Success = true,
                    Message = ""
                };
            }
            else
            {
                return new DeletionResult
                {
                    Id = segment.id,
                    Success = false,
                    Message = retValue
                };
            }
        }
    }
}
