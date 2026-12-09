using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;

namespace sserr.Common
{
    public partial class DataContext
    {
        private const int AssociateDirectorFunctionKey = 22;
        private const int DirectorFunctionKey = 8;
        private const int StageManagerFunctionKey = 21;
        private const int WriterFunctionKey = 11;
        private const int FeatureAudioTypeKey = 2;

        /// <summary>
        /// The goal name helpers hand back a JSON array of strings, or NULL when the segment has
        /// no goals of that kind.
        /// </summary>
        private static IEnumerable<string> readGoalNames(IDataRecord result, int ordinal)
        {
            if (result.IsDBNull(ordinal))
            {
                return Enumerable.Empty<string>();
            }

            try
            {
                return JsonSerializer.Deserialize<string[]>(result.GetStringLoose(ordinal))
                                     .Where(e => !string.IsNullOrWhiteSpace(e));
            }
            catch
            {
                return Enumerable.Empty<string>();
            }
        }

        public Summary GetSummary(Guid segmentDataObjectId)
        {
            var summary = new Summary();

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    using (var cmd = conn.CreateCommand())
                    {
                        var idParam = new MySqlParameter("@id", MySqlDbType.String);
                        idParam.Value = getGuidForMySql(segmentDataObjectId);

                        cmd.Transaction = transaction;
                        cmd.Parameters.Add(idParam);
                        cmd.CommandText = TableFields.Format(@"

                            SELECT fProdNo.`value` AS `prodNo`,
                                   fSamId.`value` AS `samId`,
                                   fProductionDate.`value` AS `productionDate`,
                                   fSeasonCount.`value` AS `seasonCount`,
                                   fUsageCount.`value` AS `usageCount`,
                                   fSeason.`value` AS `season`,
                                   fTitle.`value` AS `title`,
                                   fKeywords.`value` AS `keywords`,
	                               fSegmentType.`value` AS `segmentType`,
                                   fSeries.`value` AS `series`
                            FROM Fields fProdNo
                            INNER JOIN Fields fSamId ON fSamId.FieldTypeid = UNHEX('<%Segment.SamId.MySql%>') AND fSamId.DataObjectid = fProdNo.DataObjectid
                            INNER JOIN Fields fProductionDate ON fProductionDate.FieldTypeid = UNHEX('<%Segment.ProdDate.MySql%>') AND fProductionDate.DataObjectid = fProdNo.DataObjectid
                            INNER JOIN Fields fSeasonCount ON fSeasonCount.FieldTypeid = UNHEX('<%Segment.SeasonCount.MySql%>') AND fSeasonCount.DataObjectid = fProdNo.DataObjectid
                            INNER JOIN Fields fUsageCount ON fUsageCount.FieldTypeid = UNHEX('<%Segment.UsageCount.MySql%>') AND fUsageCount.DataObjectid = fProdNo.DataObjectid
                            INNER JOIN Fields fSeason ON fSeason.FieldTypeid = UNHEX('<%Segment.Season.MySql%>') AND fSeason.DataObjectid = fProdNo.DataObjectid
                            INNER JOIN Fields fTitle ON fTitle.FieldTypeid = UNHEX('<%Segment.Title.MySql%>') AND fTitle.DataObjectid = fProdNo.DataObjectid
                            INNER JOIN Fields fKeywords ON fKeywords.FieldTypeid = UNHEX('<%Segment.Keywords.MySql%>')AND fKeywords.DataObjectid = fProdNo.DataObjectid
                            INNER JOIN (
	                            SELECT f.DataObjectid, kvp.`value`
                                FROM Fields f
                                LEFT JOIN KeyValuePair kvp ON kvp.setId = UNHEX('3099BCF9EEA5D74C8A301405C4D41773') AND kvp.`key` = f.`value`
                                WHERE f.FieldTypeid = UNHEX('<%Segment.SegmentType.MySql%>')
                            ) fSegmentType ON fSegmentType.DataObjectid = fProdNo.DataObjectid
                            INNER JOIN (
	                            SELECT f.DataObjectid, s.`value`
                                FROM Fields f
                                LEFT JOIN Fields s ON s.FieldTypeid = UNHEX('3E2C0B70CA7A11E9BF57129D27A4875A') AND s.DotNetDataObjectid = f.`value`
                                WHERE f.FieldTypeid = UNHEX('<%Segment.Series.MySql%>')
                            ) fSeries ON fSeries.DataObjectid = fProdNo.DataObjectid
                            WHERE fProdNo.FieldTypeid = UNHEX('<%Segment.Id.MySql%>')
	                            AND fProdNo.DataObjectid = UNHEX(@id);

                        ");

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                if (!result.IsDBNull(0))
                                {
                                    summary.ProdNo = result.GetStringLoose(0);
                                }

                                if (!result.IsDBNull(1))
                                {
                                    summary.SAMId = result.GetStringLoose(1);
                                }

                                if (!result.IsDBNull(2))
                                {
                                    summary.ProductionDate = result.GetStringLoose(2);
                                }

                                //if (!result.IsDBNull(3))
                                //{
                                //    summary.SeasonCount = result.GetInt32(3);
                                //}

                                if (!result.IsDBNull(4) && int.TryParse(result.GetStringLoose(4), out int usageCount))
                                {
                                    summary.UsageCount = usageCount;
                                }

                                if (!result.IsDBNull(5))
                                {
                                    summary.Season = result.GetStringLoose(5);
                                }

                                if (!result.IsDBNull(6))
                                {
                                    summary.Title = result.GetStringLoose(6);
                                }

                                if (!result.IsDBNull(7))
                                {
                                    summary.Keywords = result.GetStringLoose(7).Split(',');
                                }

                                if (!result.IsDBNull(8))
                                {
                                    summary.SegmentType = result.GetStringLoose(8);
                                }

                                if (!result.IsDBNull(9))
                                {
                                    summary.Show = result.GetStringLoose(9);
                                }
                            }
                        }
                    }

                    var roles = new List<Tuple<string, int?, string, bool>>();

                    using (var cmd = conn.CreateCommand())
                    {
                        var idParam = new MySqlParameter("@id", MySqlDbType.String);
                        idParam.Value = getGuidForMySql(segmentDataObjectId);

                        cmd.Transaction = transaction; 
                        cmd.Parameters.Add(idParam);
                        cmd.CommandText = TableFields.Format(@"

                            SELECT 
                                fParticipantName.`value` AS `participant`, 
                                fFunction.`value` AS `function`, 
                                r.`name` AS `role`,
                                1 AS `keyCharacter`
                            FROM DataObjects dKeyCharacters
                            INNER JOIN Fields fRoleKeyCharacters 
                                ON fRoleKeyCharacters.FieldTypeid = UNHEX('<%Role.KeyCharacters.MySql%>') 
                                AND fRoleKeyCharacters.`value` = dKeyCharacters.collection
                            INNER JOIN Fields fRole 
                                ON fRole.FieldTypeid = UNHEX('<%Segment.Roles.MySql%>') 
                                AND fRole.`value` = fRoleKeyCharacters.DotNetDataObjectid
                                AND fRole.DataObjectid = UNHEX(@id)
                            INNER JOIN Fields fFunction 
                                ON fFunction.FieldTypeid = UNHEX('<%ParticipantContainer.Function.MySql%>') 
                                AND dKeyCharacters.id = fFunction.DataObjectid
                            INNER JOIN Fields fRoleField 
                                ON fRoleField.FieldTypeid = UNHEX('<%ParticipantContainer.Character.MySql%>') 
                                AND dKeyCharacters.id = fRoleField.DataObjectid
                            INNER JOIN Roles r 
                                ON fRoleField.`value` = r.`id`
                            INNER JOIN Fields fParticipant 
                                ON fParticipant.FieldTypeid = UNHEX('<%ParticipantContainer.Participant.MySql%>') 
                                AND dKeyCharacters.id = fParticipant.DataObjectid
                            INNER JOIN Fields fParticipantName 
                                ON fParticipantName.FieldTypeid = UNHEX('<%Participant.FullName.MySql%>') 
                                AND fParticipant.`value` = fParticipantName.DotNetDataObjectid
                            WHERE dKeyCharacters.`status` = 1 AND dKeyCharacters.templateId = UNHEX('<%ParticipantContainer.DataObjectType.MySql%>')

                            UNION ALL

                            SELECT 
                                fParticipantName.`value` AS `participant`, 
                                fFunction.`value` AS `function`, 
                                r.`name` AS `role`,
                                0 AS `keyCharacter`
                            FROM DataObjects dAdditionalRoles
                            INNER JOIN Fields fRoleAdditionalRoles 
                                ON fRoleAdditionalRoles.FieldTypeid = UNHEX('<%Role.Roles.MySql%>') 
                                AND fRoleAdditionalRoles.`value` = dAdditionalRoles.collection
                            INNER JOIN Fields fRole 
                                ON fRole.FieldTypeid = UNHEX('<%Segment.Roles.MySql%>') 
                                AND fRole.`value` = fRoleAdditionalRoles.DotNetDataObjectid
                                AND fRole.DataObjectid = UNHEX(@id)
                            INNER JOIN Fields fFunction 
                                ON fFunction.FieldTypeid = UNHEX('<%ParticipantContainer.Function.MySql%>') 
                                AND dAdditionalRoles.id = fFunction.DataObjectid
                            INNER JOIN Fields fRoleField 
                                ON fRoleField.FieldTypeid = UNHEX('<%ParticipantContainer.Character.MySql%>') 
                                AND dAdditionalRoles.id = fRoleField.DataObjectid
                            INNER JOIN Roles r 
                                ON fRoleField.`value` = r.`id`
                            INNER JOIN Fields fParticipant 
                                ON fParticipant.FieldTypeid = UNHEX('<%ParticipantContainer.Participant.MySql%>') 
                                AND dAdditionalRoles.id = fParticipant.DataObjectid
                            INNER JOIN Fields fParticipantName 
                                ON fParticipantName.FieldTypeid = UNHEX('<%Participant.FullName.MySql%>') 
                                AND fParticipant.`value` = fParticipantName.DotNetDataObjectid
                            WHERE dAdditionalRoles.`status` = 1 AND dAdditionalRoles.templateId = UNHEX('<%ParticipantContainer.DataObjectType.MySql%>');

                        ");

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                string participant = null;
                                if (!result.IsDBNull(0))
                                {
                                    participant = result.GetStringLoose(0);
                                }

                                int? function = null;
                                if (!result.IsDBNull(1) && int.TryParse(result.GetStringLoose(1), out int f))
                                {
                                    function = f;
                                }

                                string character = null;
                                if (!result.IsDBNull(2))
                                {
                                    character = result.GetStringLoose(2);
                                }

                                var keyCharacter = false;
                                if (!result.IsDBNull(3) && int.TryParse(result.GetStringLoose(3), out int kc))
                                {
                                    keyCharacter = kc == 1;
                                }

                                roles.Add(new Tuple<string, int?, string, bool>(participant, function, character, keyCharacter));
                            }
                        }
                    }

                    if (roles.Any())
                    {
                        summary.TotalParticipants = roles.Count;
                        summary.Characters = roles.Where(r => r.Item4).Select(r => r.Item3).Where(e => !string.IsNullOrWhiteSpace(e)).Distinct().OrderBy(e => e).ToList();
                        summary.Director = string.Join(", ", roles.Where(r => r.Item2.HasValue && r.Item2.Value == DirectorFunctionKey).Select(r => r.Item1).Where(e => !string.IsNullOrWhiteSpace(e)).Distinct().OrderBy(e => e));
                        summary.AssociateDirector = roles.Where(r => r.Item2.HasValue && r.Item2.Value == AssociateDirectorFunctionKey).Select(r => r.Item1).Where(e => !string.IsNullOrWhiteSpace(e)).Distinct().OrderBy(e => e).ToList();
                        summary.Writer = string.Join(", ", roles.Where(r => r.Item2.HasValue && r.Item2.Value == WriterFunctionKey).Select(r => r.Item1).Where(e => !string.IsNullOrWhiteSpace(e)).Distinct().OrderBy(e => e));
                        summary.StageManager = roles.Where(r => r.Item2.HasValue && r.Item2.Value == StageManagerFunctionKey).Select(r => r.Item1).Where(e => !string.IsNullOrWhiteSpace(e)).Distinct().OrderBy(e => e).ToList();
                    }

                    var songs = new List<string>();

                    using (var cmd = conn.CreateCommand())
                    {
                        var idParam = new MySqlParameter("@id", MySqlDbType.String);
                        idParam.Value = getGuidForMySql(segmentDataObjectId);

                        var usageParam = new MySqlParameter("@usage", MySqlDbType.Int32);
                        usageParam.Value = FeatureAudioTypeKey;

                        cmd.Transaction = transaction;
                        cmd.Parameters.Add(idParam);
                        cmd.Parameters.Add(usageParam);
                        cmd.CommandText = TableFields.Format(@"

                            SELECT fAudioTitle.`value`
                            FROM Fields fAudio
                            INNER JOIN DataObjects dAudioContainers ON fAudio.`value` = dAudioContainers.collection
						    INNER JOIN Fields fAudioRef ON fAudioRef.FieldTypeid = UNHEX('<%AudioContainer.Audio.MySql%>') AND fAudioRef.DataObjectid = dAudioContainers.id
                            INNER JOIN Fields fAudioUsage ON fAudioUsage.FieldTypeid = UNHEX('<%Audio.Usage.MySql%>') AND fAudioUsage.DotNetDataObjectid = fAudioRef.`value` AND fAudioUsage.`value` = @usage
							INNER JOIN Fields fAudioTitle ON fAudioTitle.FieldTypeid = UNHEX('<%Audio.Title.MySql%>') AND fAudioTitle.DotNetDataObjectid = fAudioUsage.DotNetDataObjectid
                            WHERE fAudio.FieldTypeid = UNHEX('<%Segment.Audio.MySql%>') AND fAudio.DataObjectid = UNHEX(@id);
                        ");

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                if (!result.IsDBNull(0))
                                {
                                    var title = result.GetStringLoose(0);

                                    if (!string.IsNullOrWhiteSpace(title))
                                    {
                                        songs.Add(title);
                                    }
                                }
                            }
                        }
                    }

                    summary.Songs = songs;

                    var goals = new List<string>();

                    using (var cmd = conn.CreateCommand())
                    {
                        var idParam = new MySqlParameter("@id", MySqlDbType.String);
                        idParam.Value = getGuidForMySql(segmentDataObjectId);

                        cmd.Transaction = transaction;
                        cmd.Parameters.Add(idParam);
                        // Taxonomy goals first; the legacy primary and secondary lists are only
                        // read for segments the backfill has not reached yet. Secondary was
                        // never included here before, which is why it never showed in the rail.
                        cmd.CommandText = TableFields.Format(@"

                            SELECT GetTaxonomyGoalPaths( COALESCE(fTaxonomy.`value`, '') ),
                                   GetGoalNamesForSet(UNHEX('F5A52ADF2D1ED542A32D1FFA187E4148'), fPrimary.`value`),
                                   GetGoalNamesForSet(UNHEX('1EF10E3F7F812D428B91BE4F2FAC7F79'), fSecondary.`value`)
                            FROM Fields fGoal
                            LEFT JOIN Fields fTaxonomy  ON fTaxonomy.FieldTypeid  = UNHEX('<%Goal.TaxonomyGoals.MySql%>')  AND fGoal.`value` = fTaxonomy.DotNetDataObjectid  AND fTaxonomy.`value`  IS NOT NULL AND fTaxonomy.`value`  != ''
                            LEFT JOIN Fields fPrimary   ON fPrimary.FieldTypeid   = UNHEX('<%Goal.Goals.MySql%>')          AND fGoal.`value` = fPrimary.DotNetDataObjectid   AND fPrimary.`value`   IS NOT NULL AND fPrimary.`value`   != ''
                            LEFT JOIN Fields fSecondary ON fSecondary.FieldTypeid = UNHEX('<%Goal.SecondaryGoals.MySql%>') AND fGoal.`value` = fSecondary.DotNetDataObjectid AND fSecondary.`value` IS NOT NULL AND fSecondary.`value` != ''
                            WHERE fGoal.FieldTypeid = UNHEX('<%Segment.Goals.MySql%>') AND fGoal.DataObjectid = UNHEX(@id);

                        ");

                        using (var result = cmd.ExecuteReader())
                        {
                            if (result.Read())
                            {
                                var taxonomyGoals = readGoalNames(result, 0);

                                if (taxonomyGoals.Any())
                                {
                                    goals.AddRange(taxonomyGoals);
                                }
                                else
                                {
                                    goals.AddRange(readGoalNames(result, 1));
                                    goals.AddRange(readGoalNames(result, 2));
                                }
                            }
                        }
                    }

                    if (goals.Any())
                    {
                        summary.Goals = goals.Where(e => !string.IsNullOrWhiteSpace(e)).Distinct().OrderBy(e => e);
                    }
                }
            }

            return summary;

            /*
           summary.UsageCount = 0;
           summary.SeasonCount = 0;

           using (var conn = CreateConnection())
           {
               conn.Open();
               try
               {


                   using (var cmd = conn.CreateCommand())
                   {
                       cmd.CommandText = string.Format(@"

                           SELECT COUNT(DISTINCT(CONCAT( MySqlToDotNetGuid(d.Collectionsilo), '_', MySqlToDotNetGuid(d.Collectionid))))
                           FROM `Fields` f
                           INNER JOIN `DataObjects` d ON d.`id` = f.`DataObjectid`
                           WHERE `FieldTypeId` = UNHEX('13789E25C11B6D4C9881F0D2F8097B23') -- version rundown
                           AND `value` IN (
                               SELECT CONVERT( CONCAT( MySqlToDotNetGuid(d.Collectionsilo), '_', MySqlToDotNetGuid(d.Collectionid)) USING latin1 )
                               FROM `Fields` f
                               INNER JOIN `DataObjects` d ON d.`id` = f.`DataObjectid`
                               WHERE `FieldTypeId` = UNHEX('FCF38A5D8F24DE45999F4B696ED146A6') -- segment container video
                               AND `value` = CONVERT( '{0}' USING latin1 )
                           );

                       ", segmentDataObjectId.ToString("D"));

                       using (var result = cmd.ExecuteReader())
                       {
                           while (result.Read())
                           {
                               if (!result.IsDBNull(0))
                               {
                                   var ucStr = result.GetStringLoose(0);

                                   if (int.TryParse(ucStr, out int i))
                                   {
                                       summary.UsageCount = i;
                                   }
                               }
                           }
                       }
                   }

                   using (var cmd = conn.CreateCommand())
                   {
                       cmd.CommandText = string.Format(@"

                           SELECT COUNT(*)
                           FROM
                           (
                               SELECT fSeries.`value` as `series`, fSeason.`value` as `season`
                               FROM `Fields` f
                               INNER JOIN `Fields` fSeries ON f.`DataObjectid` = fSeries.`DataObjectid` AND fSeries.`FieldTypeId` = UNHEX('055FAF03F762FD4BA0887CE22AA114FA') -- series
                               INNER JOIN `Fields` fSeason ON f.`DataObjectid` = fSeason.`DataObjectid` AND fSeason.`FieldTypeId` = UNHEX('742ADEB365019148B0011A5FBB708632') -- season
                               WHERE f.`FieldTypeId` = UNHEX('C691F2EC93BFB5429891DEED0C27A560') -- versions
                               AND f.`value` IN (
                                   SELECT DISTINCT(CONVERT(CONCAT( MySqlToDotNetGuid(d.Collectionsilo), '_', MySqlToDotNetGuid(d.Collectionid)) USING latin1 )) 
                                   FROM `Fields` f
                                   INNER JOIN `DataObjects` d ON d.`id` = f.`DataObjectid`
                                   WHERE `FieldTypeId` = UNHEX('13789E25C11B6D4C9881F0D2F8097B23') -- version rundown
                                   AND `value` IN (
                                       SELECT CONVERT( CONCAT( MySqlToDotNetGuid(d.Collectionsilo), '_', MySqlToDotNetGuid(d.Collectionid)) USING latin1 )
                                       FROM `Fields` f
                                       INNER JOIN `DataObjects` d ON d.`id` = f.`DataObjectid`
                                       WHERE `FieldTypeId` = UNHEX('FCF38A5D8F24DE45999F4B696ED146A6') -- segment container video
                                       AND `value` = CONVERT( '{0}' USING latin1 )
                                   )
                               )
                               GROUP BY 1,2
                           ) as s;

                       ", segmentDataObjectId.ToString("D"));

                       using (var result = cmd.ExecuteReader())
                       {
                           while (result.Read())
                           {
                               if (!result.IsDBNull(0))
                               {
                                   var ucStr = result.GetStringLoose(0);

                                   if (int.TryParse(ucStr, out int i))
                                   {
                                       summary.SeasonCount = i;
                                   }
                               }
                           }
                       }
                   }
               }
               catch(Exception ex)
               {
                   Console.WriteLine(ex.Message);
                   Console.WriteLine(ex.StackTrace);
               }
           }
           */
        }
    }
}
