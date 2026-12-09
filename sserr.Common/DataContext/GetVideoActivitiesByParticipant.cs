using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public class VideoActivitySegmentDetails //guid|DATE|SERIES|SEASON|ITEM|TYPE|TITLE|RATE|PAYCODE|ROLE|ELAP TIME
    {
        public string Id { get; set; }
		public string SamId { get; set; }
        public string ProdDate { get; set; }
        public string Series { get; set; }
        public string Season { get; set; }
        public string ItemNo { get; set; }
        public string Type { get; set; }
        public string Title { get; set; }
        public string ElapsedTime { get; set; }
        public string RoleId { get; set; }
        public string Notes { get; set; }
        public string LegalNotes { get; set; }
        public string SeriesId { get; set; }
        public List<VideoActivitySegmentDetailMapping> Mappings { get; set; }
    }

    public class VideoActivitySegmentDetailMapping
    {
        public string Function { get; set; }
        public string Guild { get; set; }
        public string Rate { get; set; }
    }

    public partial class DataContext
    {
        public IEnumerable<IEnumerable<string>> GetVideoActivitiesByParticipant(int participantId)
        {
            var retList = new List<IEnumerable<string>>();

            var participantIdParam = new MySqlParameter("@participantId", MySqlDbType.Int32);
            participantIdParam.Value = participantId;

            var roleMappings = new List<Tuple<string, string, string, string, string>>();

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = TableFields.Format(@"

                        SELECT CONVERT(LOWER(CONCAT(
		                        MID(HEX(`DataObjectid`), 7, 2),
		                        MID(HEX(`DataObjectid`), 5, 2),
		                        MID(HEX(`DataObjectid`), 3, 2),
		                        LEFT(HEX(`DataObjectid`), 2), '-',
		                        MID(HEX(`DataObjectid`), 11, 2),
		                        MID(HEX(`DataObjectid`), 9, 2), '-',
		                        MID(HEX(`DataObjectid`), 15, 2),
		                        MID(HEX(`DataObjectid`), 13, 2), '-',
		                        MID(HEX(`DataObjectid`), 17, 4), '-',
		                        RIGHT(HEX(`DataObjectid`), 12))) USING latin1
	                           ) AS `RoleId`,
                               r.`role`,
                               COALESCE(r.`paycode`, '') AS `paycode`,
                               r.`function`,
                               r.`guild`
                        FROM Fields f
                        INNER JOIN (
	                        SELECT CONVERT(LOWER(CONCAT('7817cbdf-1de3-47b5-a952-c189b4a3a071_',
			                        MID(HEX(d.`Collectionid`), 7, 2),
			                        MID(HEX(d.`Collectionid`), 5, 2),
			                        MID(HEX(d.`Collectionid`), 3, 2),
			                        LEFT(HEX(d.`Collectionid`), 2), '-',
			                        MID(HEX(d.`Collectionid`), 11, 2),
			                        MID(HEX(d.`Collectionid`), 9, 2), '-',
			                        MID(HEX(d.`Collectionid`), 15, 2),
			                        MID(HEX(d.`Collectionid`), 13, 2), '-',
			                        MID(HEX(d.`Collectionid`), 17, 4), '-',
			                        RIGHT(HEX(d.`Collectionid`), 12))) USING latin1
		                           ) AS `rolescollectionid`,
		                           (SELECT r.`name` FROM Fields fCharacter INNER JOIN Roles r ON r.`id` = fCharacter.`value` WHERE fCharacter.DataObjectid = d.id AND fCharacter.FieldTypeid = UNHEX('<%ParticipantContainer.Character.MySql%>')) AS `role`,
		                           (SELECT kvp.`value` FROM Fields fPaycode INNER JOIN KeyValuePair kvp ON kvp.`key` = fPaycode.`value` AND kvp.setId = UNHEX('9B002D233F5283C690B8C9749EF5D336') WHERE fPaycode.DataObjectid = d.id AND fPaycode.FieldTypeid = UNHEX('<%ParticipantContainer.Paycode.MySql%>')) AS `paycode`,
                                   (SELECT fFunction.`value` FROM Fields fFunction WHERE fFunction.DataObjectid = d.id AND fFunction.FieldTypeid = UNHEX('<%ParticipantContainer.Function.MySql%>')) AS `function`,
                                   (SELECT fGuild.`value` FROM Fields fGuild WHERE fGuild.DataObjectid = d.id AND fGuild.FieldTypeid = UNHEX('<%ParticipantContainer.Guild.MySql%>')) AS `guild`	                        
                            FROM Fields f
	                        INNER JOIN DataObjects d ON f.DataObjectid = d.id
	                        WHERE FieldTypeid = UNHEX('<%ParticipantContainer.Participant.MySql%>') AND d.`status` = 1
		                        AND `value` = (
			                        SELECT CONVERT(LOWER(CONCAT(
					                        MID(HEX(`DataObjectid`), 7, 2),
					                        MID(HEX(`DataObjectid`), 5, 2),
					                        MID(HEX(`DataObjectid`), 3, 2),
					                        LEFT(HEX(`DataObjectid`), 2), '-',
					                        MID(HEX(`DataObjectid`), 11, 2),
					                        MID(HEX(`DataObjectid`), 9, 2), '-',
					                        MID(HEX(`DataObjectid`), 15, 2),
					                        MID(HEX(`DataObjectid`), 13, 2), '-',
					                        MID(HEX(`DataObjectid`), 17, 4), '-',
					                        RIGHT(HEX(`DataObjectid`), 12))) USING latin1
				                           ) AS `ParticipantId`
			                        FROM Fields WHERE FieldTypeid = UNHEX('<%Participant.Id.MySql%>') AND `value` = @participantId
		                        )
                        ) AS `r` ON r.`rolescollectionid` = f.value
                        WHERE f.FieldTypeid = UNHEX('<%Role.Roles.MySql%>') OR f.FieldTypeid = UNHEX('<%Role.KeyCharacters.MySql%>');

                    ");

                    cmd.Parameters.Add(participantIdParam);

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            var roleId = result.GetStringLoose(0);
                            var role = result.GetStringLoose(1);
                            var paycode = result.GetStringLoose(2);
                            var function = !result.IsDBNull(3) ? result.GetStringLoose(3) : null;
                            var guild = !result.IsDBNull(4) ? result.GetStringLoose(4) : null;

                            roleMappings.Add(new Tuple<string, string, string, string, string>(roleId, role, paycode, function, guild));
                        }
                    }
                }

                var segmentDetails = new List<VideoActivitySegmentDetails>();

                using (var cmd = conn.CreateCommand())
                {
                    var roleIds = string.Join(',', roleMappings.Select(e => "'" + e.Item1 + "'"));

                    if (string.IsNullOrWhiteSpace(roleIds))
                    {
                        return retList;
                    }

                    //guid|DATE|SERIES|SEASON|ITEM|TYPE|TITLE|RATE|PAYCODE|ROLE|ELAP TIME
                    cmd.CommandText = TableFields.Format(string.Format(@"

						SELECT `segments`.`id`,
							   `segments`.`prodDate`,
							   `segments`.`seriesName`,
							   `segments`.`season`,
							   `segments`.`itemNo`,
							   `segments`.`type`,
							   `segments`.`title`,
							   `segments`.`elapsedTime`,
							   `segments`.`roleId`,
							   `segments`.`seriesId`,
							   GROUP_CONCAT(`contracts`.`function`, ':', `contracts`.`guild`, ':', `contracts`.`rate` SEPARATOR ',') AS `mapping`,
							   `segments`.`samId`,
							   `segments`.`notes`,
							   `segments`.`legalNotes`
						FROM (
							SELECT LOWER(CONCAT(
		                        MID(HEX(dataObjs.id), 7, 2),
		                        MID(HEX(dataObjs.id), 5, 2),
		                        MID(HEX(dataObjs.id), 3, 2),
		                        LEFT(HEX(dataObjs.id), 2), '-',
		                        MID(HEX(dataObjs.id), 11, 2),
		                        MID(HEX(dataObjs.id), 9, 2), '-',
		                        MID(HEX(dataObjs.id), 15, 2),
		                        MID(HEX(dataObjs.id), 13, 2), '-',
		                        MID(HEX(dataObjs.id), 17, 4), '-',
		                        RIGHT(HEX(dataObjs.id), 12)
                               )) AS `id`,
                               (SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Segment.ProdDate.MySql%>') AND DataObjectid = dataObjs.id) AS `prodDate`,
                               (SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Series.Name.MySql%>') 
                                    AND DataObjectid = (
	                                    SELECT UNHEX( CONCAT(
		                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 7, 2),
		                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 5, 2),
		                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 3, 2),
		                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 1, 2),
		                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 11, 2),
		                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 9, 2),
		                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 15, 2),
		                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 13, 2),
		                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 17, 17)
                                               )) 
                                        FROM Fields 
                                        WHERE FieldTypeid = UNHEX('<%Segment.Series.MySql%>') AND DataObjectid = dataObjs.id 
                                    )
                                ) AS `seriesName`,
                                (SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Segment.Season.MySql%>') AND DataObjectid = dataObjs.id) AS `season`,                                
								(SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Segment.SamId.MySql%>') AND DataObjectid = dataObjs.id) AS `samId`,
                                (SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Segment.Notes.MySql%>') AND DataObjectid = dataObjs.id) AS `notes`,
                                (SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Segment.LegalNotes.MySql%>') AND DataObjectid = dataObjs.id) AS `legalNotes`,
                                (SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Segment.ItemNo.MySql%>') AND DataObjectid = dataObjs.id) AS `itemNo`,
                                (SELECT kvp.`value` FROM Fields stf INNER JOIN `KeyValuePair` kvp ON kvp.setId = UNHEX('3099BCF9EEA5D74C8A301405C4D41773') AND kvp.`key` = stf.`value` WHERE stf.FieldTypeid = UNHEX('<%Segment.SegmentType.MySql%>') AND stf.DataObjectid = dataObjs.id) AS `type`,
                                (SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Segment.Title.MySql%>') AND DataObjectid = dataObjs.id) AS `title`,
                                (SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Segment.ElapsedTime.MySql%>') AND DataObjectid = dataObjs.id) AS `elapsedTime`,
                                `value` AS `roleId`,
                                (SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Segment.Series.MySql%>') AND DataObjectid = dataObjs.id) AS `seriesId`
							FROM (
								SELECT DataObjectId AS `id`, `value`
								FROM Fields 
								WHERE `value` IN ( {0} ) 
									AND FieldTypeid = UNHEX('<%Segment.Roles.MySql%>')
							) dataObjs
						) `segments`
						LEFT JOIN (
							SELECT
							     (SELECT `value`
							      FROM Fields
							      WHERE FieldTypeid = UNHEX('<%Contract.Function.MySql%>')
								    AND DataObjectid = `contracts`.id ) AS `function`,

							     (SELECT `value`
							      FROM Fields
							      WHERE FieldTypeid = UNHEX('<%Contract.Guild.MySql%>')
								    AND DataObjectid = `contracts`.id ) AS `guild`,
			
							     (SELECT rates.`value`
							      FROM Fields f
								  INNER JOIN KeyValuePair rates ON f.`value` = rates.`key`
									AND rates.setId = UNHEX('141C1B4ABED811E9BF57129D27A4875A')
							      WHERE f.FieldTypeid = UNHEX('<%Contract.Rate.MySql%>')
								    AND f.DataObjectid = `contracts`.id ) AS `rate`,

							     (SELECT `value`
							      FROM Fields
							      WHERE FieldTypeid = UNHEX('<%Contract.Season.MySql%>')
								    AND DataObjectid = `contracts`.id ) AS `season`,

							     (SELECT `value`
							      FROM Fields
							      WHERE FieldTypeid = UNHEX('<%Contract.Series.MySql%>')
								    AND DataObjectid = `contracts`.id ) AS `series`,

							     (SELECT `value`
							      FROM Fields
							      WHERE FieldTypeid = UNHEX('<%Contract.Type.MySql%>')
								    AND DataObjectid = `contracts`.id ) AS `type`
							FROM DataObjects `contracts`
							INNER JOIN (
								SELECT
									(SELECT UNHEX( 
											CONCAT(	
												SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 7, 2),
												SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 5, 2),
												SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 3, 2),
												SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 1, 2),
												SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 11, 2),
												SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 9, 2),
												SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 15, 2),
												SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 13, 2),
												SUBSTRING(UPPER(REPLACE(LEFT(`value`,36), '-', '')), 17, 17)
											)
										)
										FROM Fields
										WHERE FieldTypeid = UNHEX('<%Talent.Contracts.MySql%>') AND DataObjectid = f.DataObjectid
									) AS `contracts_silo`, 
									(SELECT UNHEX( 
											CONCAT(	
												SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 7, 2),
												SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 5, 2),
												SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 3, 2),
												SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 1, 2),
												SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 11, 2),
												SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 9, 2),
												SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 15, 2),
												SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 13, 2),
												SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 17, 17)
											)
										)
										FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.Contracts.MySql%>') AND DataObjectid = f.DataObjectid 
									) AS `contracts_id`
								FROM Fields f
								WHERE f.FieldTypeid = UNHEX('<%Talent.ParticipantId.MySql%>') AND f.`value` = @participantId
								GROUP BY f.`value`
							)  `talent` ON `talent`.contracts_silo = `contracts`.Collectionsilo AND `talent`.contracts_id = `contracts`.Collectionid
							WHERE `contracts`.`status` = 1
						) `contracts` ON `segments`.`seriesId` = `contracts`.`series` AND `segments`.`season` = `contracts`.`season` AND `contracts`.`type` = 0
						GROUP BY `segments`.`id`,
								 `segments`.`prodDate`,
								 `segments`.`seriesName`,
								 `segments`.`season`,
								 `segments`.`itemNo`,
								 `segments`.`type`,
								 `segments`.`title`,
								 `segments`.`elapsedTime`,
								 `segments`.`roleId`,
								 `segments`.`seriesId`,
								 `segments`.`samId`,
								 `segments`.`notes`,
								 `segments`.`legalNotes`;
        
                    ", roleIds));

					cmd.Parameters.Add(participantIdParam);

					using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            var segmentDetail = new VideoActivitySegmentDetails()
                            {
                                Id = result.IsDBNull(0) ? null : result.GetStringLoose(0),
                                ProdDate = result.IsDBNull(1) ? null : result.GetStringLoose(1),
                                Series = result.IsDBNull(2) ? null : result.GetStringLoose(2),
                                Season = result.IsDBNull(3) ? null : result.GetStringLoose(3),
                                ItemNo = result.IsDBNull(4) ? null : result.GetStringLoose(4),
                                Type = result.IsDBNull(5) ? null : result.GetStringLoose(5),
                                Title = result.IsDBNull(6) ? null : result.GetStringLoose(6),
                                ElapsedTime = result.IsDBNull(7) ? null : result.GetStringLoose(7),
                                RoleId = result.IsDBNull(8) ? null : result.GetStringLoose(8),
                                SeriesId = result.IsDBNull(9) ? null : result.GetStringLoose(9),
                                SamId = result.IsDBNull(11) ? null : result.GetStringLoose(11),
                                Notes = result.IsDBNull(12) ? null : result.GetStringLoose(12),
                                LegalNotes = result.IsDBNull(13) ? null : result.GetStringLoose(13),
                                Mappings = new List<VideoActivitySegmentDetailMapping>()
                            };

							if (!result.IsDBNull(10))
                            {
								var splits = result.GetStringLoose(10).Split(',');

								if (splits.Length > 0)
								{
									foreach (var str in splits)
									{
										var innerSplits = str.Split(':');

										if (innerSplits.Length == 3)
										{
											segmentDetail.Mappings.Add(new VideoActivitySegmentDetailMapping()
											{
												Function = innerSplits[0],
												Guild = innerSplits[1],
												Rate = innerSplits[2]
											});
										}
										else
										{
											var a = 0;
										}
									}
								}
							}

							segmentDetails.Add(segmentDetail);
						}
                    }

					foreach (var sd in segmentDetails)
                    {
                        var character = string.Empty;
                        var rate = string.Empty;
                        var paycode = string.Empty;

                        var roleMap = roleMappings.FirstOrDefault(e => e.Item1 == sd.RoleId);

                        if (roleMap != null)
                        {
                            character = roleMap.Item2;
                            paycode = roleMap.Item3;

							var rateMatch = sd.Mappings.FirstOrDefault(m => m.Function == roleMap.Item4 && m.Guild == roleMap.Item5);

							if (rateMatch != null)
							{
								rate = rateMatch.Rate;
							}
						}

						//guid|SAMID|DATE|SERIES|SEASON|ITEM|TYPE|TITLE|RATE|PAYCODE|ROLE|ELAP TIME|NOTES|LEGAL NOTES
						retList.Add(new List<string>() { sd.Id, sd.SamId, sd.ProdDate, sd.Series, sd.Season, sd.ItemNo, sd.Type, sd.Title, rate, paycode, character, sd.ElapsedTime, sd.Notes, sd.LegalNotes });
					}
                }
            }

            return retList;
        }
    }
}
