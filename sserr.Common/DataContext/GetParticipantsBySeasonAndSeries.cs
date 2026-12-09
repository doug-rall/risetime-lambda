using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<IEnumerable<string>> GetParticipantsBySeasonAndSeries(string name, string series, int season, bool onlyContracted, ContractType type, bool getOptions = false, bool getQueryFields = false, int depth = 0)
        {
            var list = new List<List<string>>();
			var sql = TableFields.Format(string.Format(@"

				SELECT `profile`,
					   `name`,
                       `participant_id`,
					   `lname`,
					   `fname`,
                       `hireType`,
                       `contract`
				FROM (
					SELECT `profile`,
						   `name`,
						   `participant_id`,
						   `season`,
						   `series`,
						   `type`,
						   `lname`,
						   `fname`,
						   `hireType`,
                           `contract`
					FROM (
						SELECT `profile`, 
							   `name`,
							   `participant_id`,
							   `lname`,
							   `fname`,
							   `hireType`,
							   (
									SELECT `value` 
									FROM Fields 
									WHERE FieldTypeid = UNHEX('<%Contract.Season.MySql%>') AND DataObjectid = d.id
							   ) AS `season`, 
							   (
									SELECT `value` 
									FROM Fields 
									WHERE FieldTypeid = UNHEX('<%Contract.Series.MySql%>') AND DataObjectid = d.id
							   ) AS `series`,
							   (
									SELECT `value` 
									FROM Fields 
									WHERE FieldTypeid = UNHEX('<%Contract.Type.MySql%>') AND DataObjectid = d.id
							   ) AS `type`,
                               d.id AS `contract`
						FROM DataObjects d 
						INNER JOIN (
							SELECT `participant_id`,
                                   `name`,
								   `contracts_silo`,
								   `contracts_id`,
								   `profile`,
								   `lname`,
								   `fname`,
                                   `hireType`
							FROM (
								SELECT `name`,
                                       `participant_id`,
                                       UNHEX( 
										CONCAT(	
											SUBSTRING(UPPER(REPLACE(LEFT(`contracts_id`,36) , '-', '')), 7, 2),
											SUBSTRING(UPPER(REPLACE(LEFT(`contracts_id`,36) , '-', '')), 5, 2),
											SUBSTRING(UPPER(REPLACE(LEFT(`contracts_id`,36) , '-', '')), 3, 2),
											SUBSTRING(UPPER(REPLACE(LEFT(`contracts_id`,36) , '-', '')), 1, 2),
											SUBSTRING(UPPER(REPLACE(LEFT(`contracts_id`,36) , '-', '')), 11, 2),
											SUBSTRING(UPPER(REPLACE(LEFT(`contracts_id`,36) , '-', '')), 9, 2),
											SUBSTRING(UPPER(REPLACE(LEFT(`contracts_id`,36) , '-', '')), 15, 2),
											SUBSTRING(UPPER(REPLACE(LEFT(`contracts_id`,36) , '-', '')), 13, 2),
											SUBSTRING(UPPER(REPLACE(LEFT(`contracts_id`,36), '-', '')), 17, 17)
										)
									   ) AS `contracts_silo`,
                                       UNHEX( 
										CONCAT(	
											SUBSTRING(UPPER(REPLACE(RIGHT(`contracts_id`,36) , '-', '')), 7, 2),
											SUBSTRING(UPPER(REPLACE(RIGHT(`contracts_id`,36) , '-', '')), 5, 2),
											SUBSTRING(UPPER(REPLACE(RIGHT(`contracts_id`,36) , '-', '')), 3, 2),
											SUBSTRING(UPPER(REPLACE(RIGHT(`contracts_id`,36) , '-', '')), 1, 2),
											SUBSTRING(UPPER(REPLACE(RIGHT(`contracts_id`,36) , '-', '')), 11, 2),
											SUBSTRING(UPPER(REPLACE(RIGHT(`contracts_id`,36) , '-', '')), 9, 2),
											SUBSTRING(UPPER(REPLACE(RIGHT(`contracts_id`,36) , '-', '')), 15, 2),
											SUBSTRING(UPPER(REPLACE(RIGHT(`contracts_id`,36) , '-', '')), 13, 2),
											SUBSTRING(UPPER(REPLACE(RIGHT(`contracts_id`,36), '-', '')), 17, 17)
										)
									   ) AS `contracts_id`,
                                       `profile`,
                                       `lname`,
                                       `fname`,
                                       `hireType`
								FROM (
									SELECT COALESCE(fTalentName.`value`, '') AS `name`,
										   COALESCE(fTalentFriendlyName.`value`, '') AS `friendly_name`,
                                           COALESCE(fTalentId.`value`, '') AS `participant_id`,
                                           COALESCE(fTalentContractId.`value`, '') AS `contracts_id`,
                                           COALESCE(fTalentLastName.`value`, '') AS `lname`,
                                           COALESCE(fTalentFirstName.`value`, '') AS `fname`,
                                           COALESCE(fTalentHireType.`value`, '') AS `hireType`,
										   (
												SELECT `value`
												FROM Fields f
												INNER JOIN DataObjects d ON DotNetToMySqlGuid(f.`value`) = d.id AND d.`status` = 1
												WHERE f.FieldTypeid = UNHEX('<%Talent.Profile.MySql%>') AND f.DataObjectid = fTalentName.DataObjectid
										   ) AS `profile`
									FROM Fields fTalentName
                                    INNER JOIN Fields fTalentId ON fTalentName.DataObjectid = fTalentId.DataObjectid AND fTalentId.FieldTypeid = UNHEX('<%Talent.ParticipantId.MySql%>')
                                    INNER JOIN Fields fTalentContractId ON fTalentName.DataObjectid = fTalentContractId.DataObjectid AND fTalentContractId.FieldTypeid = UNHEX('<%Talent.Contracts.MySql%>')
                                    INNER JOIN Fields fTalentLastName ON fTalentName.DataObjectid = fTalentLastName.DataObjectid AND fTalentLastName.FieldTypeid = UNHEX('<%Talent.Lname.MySql%>')
                                    INNER JOIN Fields fTalentFirstName ON fTalentName.DataObjectid = fTalentFirstName.DataObjectid AND fTalentFirstName.FieldTypeid = UNHEX('<%Talent.Fname.MySql%>')
                                    INNER JOIN Fields fTalentHireType ON fTalentName.DataObjectid = fTalentHireType.DataObjectid AND fTalentHireType.FieldTypeid = UNHEX('<%Talent.HireType.MySql%>')
                                    INNER JOIN Fields fTalentFriendlyName ON fTalentName.DataObjectid = fTalentFriendlyName.DataObjectid AND fTalentFriendlyName.FieldTypeid = UNHEX('<%Talent.FriendlyName.MySql%>') AND fTalentFriendlyName.`value` LIKE '%{0}%'
									WHERE fTalentName.FieldTypeid = UNHEX('<%Talent.Name.MySql%>')
								) t
							) t
							WHERE t.`profile` IS NOT NULL
							GROUP BY `name`,
                                     `participant_id`,
									 `contracts_silo`,
									 `contracts_id`,
									 `profile`,
									 `lname`,
									 `fname`,
								     `hireType` 
						) t ON t.`contracts_silo` = d.`Collectionsilo` AND t.`contracts_id` = d.`Collectionid`
						WHERE d.`templateId` = UNHEX('<%Contract.DataObjectType.MySql%>')
					) c
					WHERE `season` = '{2}' AND `series` = '{1}' AND `type` = '{3}' AND (`hireType` IS NULL OR `hireType` = '' OR `hireType` NOT IN ( 6, 7 ) )
					GROUP BY `profile`,
							 `name`,
						     `participant_id`,
							 `season`,
							 `series`,
							 `type`,
							 `lname`,
							 `fname`,
                             `hireType`,
							 `contract`
				) p
				GROUP BY `profile`,
					     `name`,
                         `participant_id`,
					     `lname`,
					     `fname`,
                         `hireType` 

			", name.Replace("'", "''"), series.Replace("'", "''"), season, ((int)type).ToString()));

            if (!onlyContracted)
            {
                sql = TableFields.Format(string.Format(@"

					SELECT `profile`,
						   `name`,
						   `id`,
						   `lname`,
						   `fname`,
						   `hireType`,
						   NULL AS `contract`
					FROM (
						SELECT LOWER(
									CONCAT( 
										MID(HEX(DataObjectid), 7,2),
										MID(HEX(DataObjectid), 5,2),
										MID(HEX(DataObjectid), 3,2),
										LEFT(HEX(DataObjectid), 2),'-',
										MID(HEX(DataObjectid), 11,2),
										MID(HEX(DataObjectid), 9,2),'-',
										MID(HEX(DataObjectid), 15,2),
										MID(HEX(DataObjectid), 13,2),'-',
										MID(HEX(DataObjectid), 17,4), '-', 
										RIGHT(HEX(DataObjectid), 12)
									)
							   ) AS `profile`,
							   `name`,
							   `id`,
							   `lname`,
							   `fname`,
							   `hireType`
						FROM (		
							SELECT d.id AS DataObjectid,
								   COALESCE(fParticipantName.`value`, '')  AS `name`,
								   COALESCE(fParticipantFriendlyName.`value`, '') AS `friendly_name`, 
								   COALESCE(fParticipantId.`value`, '') AS `id`, 
								   COALESCE(fParticipantLastName.`value`, '') AS `lname`,
								   COALESCE(fParticipantFirstName.`value`, '') AS `fname`,
								   COALESCE(fParticipantHireType.`value`, '') AS `hireType` 
							FROM Fields fParticipantName
							INNER JOIN DataObjects d ON fParticipantName.DataObjectid = d.id AND d.`status` = 1
                            INNER JOIN Fields fParticipantFriendlyName ON d.id = fParticipantFriendlyName.DataObjectid AND fParticipantFriendlyName.FieldTypeid = UNHEX('<%Participant.FriendlyName.MySql%>') AND fParticipantFriendlyName.`value` LIKE '%{1}%'
                            INNER JOIN Fields fParticipantId ON d.id = fParticipantId.DataObjectid AND fParticipantId.FieldTypeid = UNHEX('<%Participant.Id.MySql%>')
                            INNER JOIN Fields fParticipantLastName ON d.id = fParticipantLastName.DataObjectid AND fParticipantLastName.FieldTypeid = UNHEX('<%Participant.LastName.MySql%>')
                            INNER JOIN Fields fParticipantFirstName ON d.id = fParticipantFirstName.DataObjectid AND fParticipantFirstName.FieldTypeid = UNHEX('<%Participant.FirstName.MySql%>')
							INNER JOIN Fields fParticipantHireType ON d.id = fParticipantHireType.DataObjectid AND fParticipantHireType.FieldTypeid = UNHEX('<%Participant.HireType.MySql%>')
							WHERE fParticipantName.FieldTypeid =  UNHEX('<%Participant.FullName.MySql%>')
						) p						
						WHERE DataObjectid NOT IN (
							SELECT UNHEX( 
										CONCAT(	
											SUBSTRING(UPPER(REPLACE(`profile`, '-', '')), 7, 2),
											SUBSTRING(UPPER(REPLACE(`profile`, '-', '')), 5, 2),
											SUBSTRING(UPPER(REPLACE(`profile`, '-', '')), 3, 2),
											SUBSTRING(UPPER(REPLACE(`profile`, '-', '')), 1, 2),
											SUBSTRING(UPPER(REPLACE(`profile`, '-', '')), 11, 2),
											SUBSTRING(UPPER(REPLACE(`profile`, '-', '')), 9, 2),
											SUBSTRING(UPPER(REPLACE(`profile`, '-', '')), 15, 2),
											SUBSTRING(UPPER(REPLACE(`profile`, '-', '')), 13, 2),
											SUBSTRING(UPPER(REPLACE(`profile`, '-', '')), 17, 17)
										)
								   )
							FROM ({0}) t
						)						
					) p {2};

				", sql, name.Replace("'", "''"), type == ContractType.AudioContributor ? " WHERE `hireType` IS NULL OR `hireType` = '' OR `hireType` NOT IN ( 6, 7 )" : ""));
            }
			else if (type == ContractType.VideoParticipant) 
            {
				sql += TableFields.Format(string.Format(@"

					UNION
					SELECT  fParticipantName.DotNetDataObjectid AS `profile`,
							fParticipantName.`value` AS `name`,
							fParticipantId.`value` AS `participant_id`,
							fParticipantLast.`value` AS `lname`,
							fParticipantFirst.`value` AS `fname`, 
							fParticipantHireType.`value` AS `hireType`,
							NULL AS `contract`
					FROM DataObjects d
					INNER JOIN Fields fParticipantName ON d.id = fParticipantName.DataObjectid AND fParticipantName.FieldTypeid = UNHEX('<%Participant.FullName.MySql%>') AND fParticipantName.`value` LIKE '%{0}%'
					INNER JOIN Fields fParticipantFirst ON d.id = fParticipantFirst.DataObjectid AND fParticipantFirst.FieldTypeid = UNHEX('<%Participant.FirstName.MySql%>')
					INNER JOIN Fields fParticipantLast ON d.id = fParticipantLast.DataObjectid AND fParticipantLast.FieldTypeid = UNHEX('<%Participant.LastName.MySql%>')
					INNER JOIN Fields fParticipantId ON d.id = fParticipantId.DataObjectid AND fParticipantId.FieldTypeid = UNHEX('<%Participant.Id.MySql%>')
					INNER JOIN Fields fParticipantHireType ON d.id = fParticipantHireType.DataObjectid AND fParticipantHireType.FieldTypeid = UNHEX('<%Participant.HireType.MySql%>') AND fParticipantHireType.`value` = 7
					WHERE d.id = UNHEX('CCB78D96E793BE5A440063A41B8574A0') AND d.`templateId` = UNHEX('<%Participant.DataObjectType.MySql%>') AND d.`status` = 1;

				", name.Replace("'", "''")));
			}

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = sql;

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            if (!result.IsDBNull(0) && Guid.TryParse(result.GetStringLoose(0), out Guid participantDataObjectId))
                            {
                                var lname = string.Empty;

                                if (!result.IsDBNull(3))
                                {
                                    lname = result.GetStringLoose(3);
                                }

                                var fname = string.Empty;

                                if (!result.IsDBNull(4))
                                {
                                    fname = result.GetStringLoose(4);
                                }

								var hireType = "0";

								if (!result.IsDBNull(5))
								{
									hireType = result.GetStringLoose(5);
								}

								var contract = string.Empty;

								if (!result.IsDBNull(6))
                                {
									try
									{
										contract = result.GetGuid(6).ToString();
									}
									catch { }
                                }

								list.Add(new List<string>() { participantDataObjectId.ToString(), result.GetStringLoose(1), result.GetStringLoose(2), lname, fname, hireType, contract });
                            }
                        }
                    }
                }
            }

            return list;
        }
    }
}
