ALTER TABLE input_data.rundown ADD COLUMN `RightSegmentID` BIGINT;

UPDATE input_data.rundown
SET `RightSegmentID` =  CAST(CONCAT( PRODUCTION_SEASON, LPAD( PRODUCTION_ITEM, 4 ,0 ) ) AS UNSIGNED);

ALTER TABLE input_data.seg_part_function_class ADD COLUMN `SEGMENTID` BIGINT;

UPDATE input_data.seg_part_function_class
SET `SEGMENTID` = CONCAT(LPAD(SERIES_ID, 3,'0'), LPAD(PRODUCTION_SEASON, 4, '0'), LPAD(PRODUCTION_ITEM, 4, '0'));

ALTER TABLE input_data.seg_part_function_class ADD COLUMN `RightSegmentID` BIGINT;

UPDATE input_data.seg_part_function_class
SET `RightSegmentID` = RIGHT(SEGMENTID, 6);

ALTER TABLE input_data.key_character_ids ADD COLUMN `SERIES_ID` BIGINT;

UPDATE input_data.key_character_ids SET `SERIES_ID` = 1;

INSERT INTO `key_character_ids` ( `KEY_CHARACTER_ID`, `SERIES_ID` ) VALUES 
(320,161),
(3184,161),
(7945,161),
(7947,161),
(7948,161),
(7949,161),
(7950,161),
(7951,161),
(7952,161),
(7979,161),
(7980,161),
(7982,161),
(7984,161),
(7990,161);

CREATE INDEX IDX_cv_characters_CHARACTER_ID ON input_data.cv_characters (`CHARACTER_ID`) USING BTREE;
CREATE INDEX IDX_cv_productiontype_PRODUCTION_TYPE_ID ON input_data.cv_productiontype (`PRODUCTION_TYPE_ID`) USING BTREE;
CREATE INDEX IDX_cv_series_SERIES_ID ON input_data.cv_series (`SERIES_ID`) USING BTREE;
CREATE INDEX IDX_cv_productionstatus_PRODUCTION_STATUS_ID ON input_data.cv_productionstatus (`PRODUCTION_STATUS_ID`) USING BTREE;
CREATE INDEX IDX_cv_languages_LANGUAGES_ID ON input_data.cv_languages (`LANGUAGES_ID`) USING BTREE;
CREATE INDEX IDX_cv_segmentparticipantfunctions_FUNCTIONS_ID ON input_data.cv_segmentparticipantfunctions (`FUNCTIONS_ID`) USING BTREE;
CREATE INDEX IDX_cv_segmentparticipantfunctions_FUNCTIONS_DESC ON input_data.cv_segmentparticipantfunctions (`FUNCTIONS_DESC`(50)) USING BTREE;
CREATE INDEX IDX_cv_segmenttypes_SEGMENT_TYPE_ID ON input_data.cv_segmenttypes (`SEGMENT_TYPE_ID`) USING BTREE;
CREATE INDEX IDX_segment_music_MUSIC_ID ON input_data.segment_music (`MUSIC_ID`) USING BTREE;
CREATE INDEX IDX_segment_music_SegmentID ON input_data.segment_music (`SegmentID`) USING BTREE;
CREATE INDEX IDX_segments_SEGMENT_TYPE_ID ON input_data.segments (`SEGMENT_TYPE_ID`(11)) USING BTREE;
CREATE INDEX IDX_segments_SERIES_ID ON input_data.segments (`SERIES_ID`) USING BTREE;
CREATE INDEX IDX_segments_LANGUAGES_ID ON input_data.segments (`LANGUAGES_ID`) USING BTREE;

CREATE INDEX IDX_music_MUSIC_ID ON input_data.music (`MUSIC_ID`) USING BTREE;
CREATE INDEX IDX_segments_SegmentID ON input_data.segments (`SegmentID`) USING BTREE;

CREATE INDEX IDX_participant_PARTICIPANT_ID ON input_data.participant (`PARTICIPANT_ID`) USING BTREE;
CREATE INDEX IDX_productions_PRODUCTION_ID ON input_data.productions (`PRODUCTION_ID`) USING BTREE;
CREATE INDEX IDX_production_distribution_PRODUCTION_ID ON input_data.production_distribution (`PRODUCTION_ID`) USING BTREE;
CREATE INDEX IDX_production_BROADCAST_SEASON ON input_data.productions (`BROADCAST_SEASON`) USING BTREE;
CREATE INDEX IDX_rundown_RUNDOWN_ID ON input_data.rundown (`RUNDOWN_ID`) USING BTREE;
CREATE INDEX IDX_rundown_RightSegmentID ON input_data.rundown (`RightSegmentID`) USING BTREE;
CREATE INDEX IDX_rundown_PRODUCTON_ID ON input_data.rundown (`PRODUCTION_ID`) USING BTREE;
CREATE INDEX IDX_rundown_PRODUCTION_SEASON ON input_data.rundown (`PRODUCTION_SEASON`) USING BTREE;

CREATE INDEX IDX_seg_part_function_class_RightSegmentID ON input_data.seg_part_function_class (`RightSegmentID`) USING BTREE;
CREATE INDEX IDX_seg_part_function_class_SERIES_ID ON input_data.seg_part_function_class (`SERIES_ID`) USING BTREE;
CREATE INDEX IDX_seg_part_function_class_PARTICIPANT_ID ON input_data.seg_part_function_class (`PARTICIPANT_ID`) USING BTREE;
CREATE INDEX IDX_seg_part_function_class_PERFORMANCE_CLASS_ID ON input_data.seg_part_function_class (`PERFORMANCE_CLASS_ID`) USING BTREE;
CREATE INDEX IDX_seg_part_function_class_FUNCTIONS_ID ON input_data.seg_part_function_class (`FUNCTIONS_ID`) USING BTREE;
CREATE INDEX IDX_seg_part_function_class_SegmentId ON input_data.seg_char_participant_class (`SegmentId`) USING BTREE;
CREATE INDEX IDX_seg_part_function_class_COMPOSITE on input_data.seg_part_function_class (`PARTICIPANT_ID`, `PERFORMANCE_CLASS_ID`, `FUNCTIONS_ID`, `SegmentId`) USING BTREE;

CREATE INDEX IDX_seg_char_participant_class_PARTICIPANT_ID ON input_data.seg_char_participant_class (`PARTICIPANT_ID`) USING BTREE;
CREATE INDEX IDX_seg_char_participant_class_PERFORMANCE_CLASS_ID ON input_data.seg_char_participant_class (`PERFORMANCE_CLASS_ID`) USING BTREE;
CREATE INDEX IDX_seg_char_participant_class_FUNCTIONS_ID ON input_data.seg_char_participant_class (`FUNCTIONS_ID`) USING BTREE;
CREATE INDEX IDX_seg_char_participant_class_CHARACTER_ID ON input_data.seg_char_participant_class (`CHARACTER_ID`) USING BTREE;
CREATE INDEX IDX_seg_char_participant_class_SegmentId ON input_data.seg_char_participant_class (`SegmentId`) USING BTREE;
CREATE INDEX IDX_seg_char_participant_class_COMPOSITE on input_data.seg_char_participant_class (`PARTICIPANT_ID`, `PERFORMANCE_CLASS_ID`, `FUNCTIONS_ID`, `SegmentId`) USING BTREE;

-- CREATE INDEX IDX_temp_fieldtype_ids_DataObjectName_FieldTypeName ON temp_fieldtype_ids (DataObjectName(30), FieldTypeName(30)) USING BTREE;

CREATE TABLE IF NOT EXISTS input_data.temp_contracts
(
  `CONTRACT_ID` int NOT NULL AUTO_INCREMENT,
  `PARTICIPANT_ID` int,
  `GUILD_CODE` text,
  `SERIES_ID` int,
  `SEASON` int,
  `FUNCTIONS_ID` int,
  `RATE` text,
  PRIMARY KEY (`CONTRACT_ID`)
);

DELETE FROM input_data.temp_contracts;

CREATE TABLE IF NOT EXISTS input_data.talent
(
  `TALENT_ID` int NOT NULL AUTO_INCREMENT,
  `PARTICIPANT_ID` int,
  `GUILD_CODE` text,
  `FUNCTIONS_ID` int,
  `SERIES_ID` int,
  `MAX_SEASON` int,
  PRIMARY KEY (`TALENT_ID`)
);

DELETE FROM input_data.talent;

CREATE TABLE IF NOT EXISTS input_data.temp_episode_dataObject_ids
(
        `PRODUCTION_ID` int,
        `DataObjectId` varbinary(16)
);

DELETE FROM input_data.temp_episode_dataObject_ids;

CREATE TABLE IF NOT EXISTS input_data.temp_segment_dataObject_ids
(
        `SegmentID` BIGINT,
		`RightSegmentId` BIGINT,
        `DataObjectId` varbinary(16)
);

DELETE FROM input_data.temp_segment_dataObject_ids;

CREATE TABLE IF NOT EXISTS input_data.temp_audio_dataObject_ids
(
        `MusicID` int,
        `DataObjectId` varbinary(16)
);

DELETE FROM input_data.temp_audio_dataObject_ids;

CREATE TABLE IF NOT EXISTS input_data.temp_participant_dataObject_ids
(
	`PARTICIPANT_ID` int,
	`DataObjectId` varbinary(16)
);

DELETE FROM input_data.temp_participant_dataObject_ids;

CREATE TABLE input_data.temp_episode_segment_dataObject_ids
(
	`EpisodeDataObjectId` varbinary(16),
	`PRODUCTION_ID` int,
	`SegmentID` BIGINT,
	`RightSegmentId` BIGINT,
	`SegmentDataObjectId` varbinary(16),
	`SegmentContainerDataObjectId` varbinary(16),
	`CollectionId` varbinary(16),
	`ORDER_IN_PRODUCTION`int
);

DELETE FROM input_data.temp_episode_segment_dataObject_ids;

CREATE TABLE input_data.temp_segment_audio_dataObject_ids
(
		`SegmentID` BIGINT,
		`SegmentDataObjectId` varbinary(16),
		`MUSIC_ID` int,
		`AudioDataObjectId` varbinary(16),
		`AudioContainerDataObjectId` varbinary(16),
		`CollectionId` varbinary(16)
);

DELETE FROM input_data.temp_segment_audio_dataObject_ids;

CREATE TABLE input_data.temp_segment_goal_dataObject_ids
(
		`SegmentDataObjectId` varbinary(16),
		`GoalDataObjectId` varbinary(16),
		`GoalValues` text
);

DELETE FROM input_data.temp_segment_goal_dataObject_ids;

CREATE TABLE IF NOT EXISTS input_data.temp_segment_participant_dataObject_ids
(
	`SegmentId` BIGINT,
	`SegmentDataObjectId` varbinary(16),
	`Participant_ID` int,
	`Functions_ID` int,
	`Performance_Class_ID` int,
	`Character_ID` int,
	`ParticipantDataObjectId` varbinary(16),
	`KeyCharacterCollectionId` varbinary(16), 
	`NonKeyCharacterCollectionId` varbinary(16),
	`ParticipantContainerDataObjectId` varbinary(16),
	`PAYMENT_REASON_CODE` int,
	`PERFORMANCE_DATE` text,
	`IsKeyCharacter` bit,
	`RoleDataObjectId` varbinary(16)
);

DELETE FROM input_data.temp_segment_participant_dataObject_ids;

CREATE TABLE IF NOT EXISTS input_data.temp_segment_participant_dataObject_ids_collection_ids
(
	`SegmentID` BIGINT,
	`KeyCharacterCollectionId` varbinary(16),
	`NonKeyCharacterCollectionId` varbinary(16)
);

DELETE FROM input_data.temp_segment_participant_dataObject_ids_collection_ids;

CREATE TABLE IF NOT EXISTS input_data.temp_audio_contributor_dataObject_ids
(
	`MUSIC_ID` BIGINT,
	`AudioDataObjectId` varbinary(16),
	`PARTICIPANT_ID` int,
	`FUNCTIONS_ID` int,
	`PERFORMANCE_CLASS_ID` int,
	`PUBLISHER_ID` int,
	`SOCIETY` text,
	`COPYRIGHT_OWNER` text, 
	`ParticipantDataObjectId` varbinary(16),
	`CollectionId` varbinary(16),
	`ContributorContainerDataObjectId` varbinary(16)
);

DELETE FROM input_data.temp_audio_contributor_dataObject_ids;

CREATE TABLE IF NOT EXISTS input_data.temp_audio_split_dataObject_ids
(
	  `MUSIC_PUBLISHING_SPLIT_ID` int(11) DEFAULT NULL,
	  `MUSIC_ID` int(11) DEFAULT NULL,
	  `PARTICIPANT_ID` int(11) DEFAULT NULL,
	  `AudioDataObjectId` varbinary(16) DEFAULT NULL,
	  `ParticipantDataObjectId` varbinary(16) DEFAULT NULL,
	  `ContributorDataObjectId` varbinary(16) DEFAULT NULL,
	  `SplitDataObjectId` varbinary(16) DEFAULT NULL,
	  `CollectionId` varbinary(16) DEFAULT NULL,
	  `FUNCTIONS_ID` int
);

DELETE FROM input_data.temp_audio_split_dataObject_ids;

CREATE TABLE IF NOT EXISTS input_data.temp_talent_dataObject_ids
(
	`TalentId` int,
	`DataObjectId` varbinary(16)
);

DELETE FROM input_data.temp_talent_dataObject_ids;


CREATE TABLE IF NOT EXISTS input_data.temp_contracts_dataObject_ids
(
	`ContractId` int,
	`DataObjectId` varbinary(16)
);

DELETE FROM input_data.temp_contracts_dataObject_ids;

CREATE TABLE input_data.temp_talent_participants_dataObject_ids
(
		`TalentId` int,
		`TalentDataObjectId` varbinary(16),
		`ParticipantId` int,
		`ParticipantDataObjectId` varbinary(16)
);

DELETE FROM input_data.temp_talent_participants_dataObject_ids;

CREATE TABLE input_data.temp_talent_contract_dataObject_ids
(
		`ParticipantId` int,
		`CollectionId` varbinary(16)
);

DELETE FROM input_data.temp_talent_contract_dataObject_ids;

CREATE TABLE IF NOT EXISTS input_data.temp_series_dataObject_ids
(
	`SERIES_ID` int,
	`DataObjectId` varbinary(16)
);

DELETE FROM input_data.temp_series_dataObject_ids;

CREATE TABLE IF NOT EXISTS input_data.temp_seasons_dataObject_ids
(
	`SERIES_ID` int,
    `SeriesDataObjectId` varbinary(16),
	`SEASON` int,
	`SeasonDataObjectId` varbinary(16),
    `CollectionId` varbinary(16)
);

DELETE FROM input_data.temp_seasons_dataObject_ids;

INSERT INTO `input_data`.`temp_contracts`
(`PARTICIPANT_ID`,`GUILD_CODE`,`SERIES_ID`,`SEASON`,`FUNCTIONS_ID`,`RATE`)
SELECT `PARTICIPANT_ID`,`GUILD_CODE`,`SERIES_ID`,`SEASON`,`FUNCTIONS_ID`,`RATE` 
FROM input_data.contracts
WHERE PARTICIPANT_ID IN ( SELECT PARTICIPANT_ID FROM input_data.participant )
ORDER BY `PARTICIPANT_ID`, `SERIES_ID`, `SEASON` DESC;

INSERT INTO input_data.temp_episode_dataObject_ids
( `PRODUCTION_ID`, `DataObjectId` )
select 
distinct(PRODUCTION_ID) as `PRODUCTION_ID`,
unhex(MD5(UUID())) as `DataObjectId`
from input_data.productions;

CREATE INDEX IDX_temp_episode_dataObject_ids_PRODUCTION_ID ON input_data.temp_episode_dataObject_ids (`PRODUCTION_ID`) USING BTREE;

INSERT INTO input_data.temp_segment_dataObject_ids
( `SegmentID`, `RightSegmentId`, `DataObjectId` )
SELECT 
DISTINCT(SEGMENTID) AS `SegmentID`,
CAST(RIGHT( SegmentID, 6 ) AS UNSIGNED),
UNHEX(MD5(UUID())) AS `DataObjectId`
FROM input_data.segments;

CREATE INDEX IDX_temp_segment_dataObject_ids_RightSegmentId ON input_data.temp_segment_dataObject_ids  (`RightSegmentId`) USING BTREE;
CREATE INDEX IDX_temp_segment_dataObject_ids_SegmentID ON input_data.temp_segment_dataObject_ids (`SegmentID`) USING BTREE;

INSERT INTO input_data.temp_audio_dataObject_ids
( `MusicID`, `DataObjectId` )
select 
distinct(`MUSIC_ID`) as `MusicID`,
unhex(MD5(UUID())) as `DataObjectId`
from input_data.music;

CREATE INDEX IDX_temp_audio_dataObject_ids_MusicID  ON input_data.temp_audio_dataObject_ids (`MusicID`) USING BTREE;

INSERT INTO input_data.temp_participant_dataObject_ids
( `PARTICIPANT_ID`, `DataObjectId` )
select 
id as `PARTICIPANT_ID`,
DataObjectId as `DataObjectId`
from sserr_dev.vwfx_participants;

CREATE INDEX IDX_temp_participant_dataObject_ids_PARTICIPANT_ID ON input_data.temp_participant_dataObject_ids (`PARTICIPANT_ID`) USING BTREE;
CREATE INDEX IDX_temp_participant_dataObject_ids_DataObjectId ON input_data.temp_participant_dataObject_ids (`DataObjectId`(16)) USING BTREE;

INSERT INTO input_data.temp_episode_segment_dataObject_ids
( `EpisodeDataObjectId`, `PRODUCTION_ID`, `SegmentID`, `RightSegmentId`, `SegmentDataObjectId`, `SegmentContainerDataObjectId`, `CollectionId`, `ORDER_IN_PRODUCTION` )
SELECT  tedoi.DataObjectId as EpisodeDataObjectId, 
        tedoi.PRODUCTION_ID, 
        tsdoi.SegmentID, 
		tsdoi.RightSegmentId,
        tsdoi.DataObjectId as SegmentDataObjectId, 
        unhex(MD5(UUID())) as SegmentContainerDataObjectId, 
        unhex(MD5(UUID())) AS `CollectionId`,
		r.ORDER_IN_PRODUCTION
FROM input_data.rundown r
INNER JOIN input_data.temp_segment_dataObject_ids tsdoi ON tsdoi.RightSegmentID = r.RightSegmentId
INNER JOIN input_data.temp_episode_dataObject_ids tedoi ON tedoi.PRODUCTION_ID = r.PRODUCTION_ID;
	
UPDATE input_data.temp_episode_segment_dataObject_ids a
INNER JOIN (
		SELECT EpisodeDataObjectId, 
			   unhex(MD5(UUID())) AS `CollectionId`
		FROM input_data.temp_episode_segment_dataObject_ids
		GROUP BY EpisodeDataObjectId
) b ON a.EpisodeDataObjectId = b.EpisodeDataObjectId
SET a.CollectionId = b.CollectionId;	

INSERT INTO input_data.temp_segment_audio_dataObject_ids
( `SegmentID`, `SegmentDataObjectId`, `MUSIC_ID`, `AudioDataObjectId`, `AudioContainerDataObjectId`, `CollectionId` )
SELECT  sm.SegmentID,
		tsdoi.DataObjectId as SegmentDataObjectId, 
		sm.MUSIC_ID, 
		tadoi.DataObjectId as AudioDataObjectId, 
		unhex(MD5(UUID())) as `AudioContainerDataObjectId`, 
		unhex(MD5(UUID())) AS `CollectionId` 
FROM input_data.segment_music sm
INNER JOIN input_data.temp_audio_dataObject_ids tadoi ON tadoi.MusicID = sm.MUSIC_ID
INNER JOIN input_data.temp_segment_dataObject_ids tsdoi ON tsdoi.SegmentID = sm.SegmentID
WHERE 1 AND sm.MUSIC_ID IS NOT NULL AND sm.SegmentID IS NOT NULL AND sm.MUSIC_ID != '' AND sm.SegmentID != ''
GROUP BY tsdoi.DataObjectId, sm.SegmentID, sm.MUSIC_ID, tadoi.DataObjectId;

UPDATE input_data.temp_segment_audio_dataObject_ids a
INNER JOIN (
		SELECT SegmentDataObjectId, unhex(MD5(UUID())) AS `CollectionId` FROM input_data.temp_segment_audio_dataObject_ids
		GROUP BY SegmentDataObjectId
) b ON a.SegmentDataObjectId = b.SegmentDataObjectId
SET a.CollectionId = b.CollectionId;

INSERT INTO input_data.temp_segment_goal_dataObject_ids
( `SegmentDataObjectId`, `GoalValues`, `GoalDataObjectId` )
SELECT t.DataObjectid as SegmentDataObjectId, CONCAT('[', GROUP_CONCAT('"',t.DESCRIPTION,'"'), ']') AS GoalValues, unhex(MD5(UUID())) AS GoalDataObjectId FROM (
        SELECT tsdoi.DataObjectid, g.DESCRIPTION 
        FROM input_data.temp_segment_dataObject_ids tsdoi
        INNER JOIN input_data.segment_goal sg ON tsdoi.SegmentID = sg.SEGMENTID
        INNER JOIN input_data.goals g ON sg.GOAL_NUMBER = g.GOAL_NUMBER
        GROUP BY tsdoi.DataObjectid, g.DESCRIPTION
) t
GROUP BY t.DataObjectid;

INSERT INTO input_data.temp_segment_participant_dataObject_ids
( `SegmentId`, `SegmentDataObjectId`, `Participant_ID`, `Functions_ID`, `Performance_Class_ID`, `Character_ID`, `ParticipantDataObjectId`, `KeyCharacterCollectionId`, `NonKeyCharacterCollectionId`, `ParticipantContainerDataObjectId`, `PAYMENT_REASON_CODE`, `PERFORMANCE_DATE`, `IsKeyCharacter` )
SELECT SEGMENTID
	  ,`SegmentDataObjectId`
      ,PARTICIPANT_ID
	  ,FUNCTIONS_ID
      ,PERFORMANCE_CLASS_ID
	  ,CHARACTER_ID
      ,`ParticipantDataObjectId`
	  ,NULL AS `KeyCharacterCollectionId`
	  ,NULL AS `NonKeyCharacterCollectionId`
	  ,UNHEX(MD5(UUID())) AS `ParticipantContainerDataObjectId`
	  ,PAYMENT_REASON_CODE
	  ,PERFORMANCE_DATE
	  ,(KEY_CHARACTER_ID IS NOT NULL) AS `IsKeyCharacter`
FROM (
	SELECT s.SEGMENTID
		  ,tsdoi.DataObjectId AS `SegmentDataObjectId`
		  ,s.PARTICIPANT_ID
		  ,s.FUNCTIONS_ID
		  ,s.PERFORMANCE_CLASS_ID
		  ,s.CHARACTER_ID
		  ,tpdoi.DataObjectId AS `ParticipantDataObjectId`
		  ,s.PAYMENT_REASON_CODE
		  ,s.PERFORMANCE_DATE
	FROM (
		SELECT `participants`.SEGMENTID
			  ,`participants`.PARTICIPANT_ID
			  ,`participants`.FUNCTIONS_ID
			  ,`participants`.PERFORMANCE_CLASS_ID
			  ,IFNULL(`characters`.CHARACTER_ID, 
				  CASE `participants`.FUNCTIONS_ID
					   WHEN 1 THEN 9000
					   WHEN 4 THEN 9001
					   WHEN 6 THEN 9003
					   WHEN 11 THEN 9006
				   END 
			  ) AS `CHARACTER_ID`
			  ,`participants`.PAYMENT_REASON_CODE
			  ,`participants`.PERFORMANCE_DATE
		FROM input_data.seg_part_function_class `participants`
		LEFT JOIN input_data.seg_char_participant_class `characters` 
			ON `participants`.SEGMENTID = `characters`.SEGMENTID 
			AND `participants`.PARTICIPANT_ID = `characters`.PARTICIPANT_ID
			AND `participants`.FUNCTIONS_ID = `characters`.FUNCTIONS_ID
			AND `participants`.PERFORMANCE_CLASS_ID = `characters`.PERFORMANCE_CLASS_ID
	) s
	INNER JOIN input_data.temp_segment_dataObject_ids tsdoi ON s.SEGMENTID = tsdoi.SegmentID
	INNER JOIN input_data.temp_participant_dataObject_ids tpdoi ON s.PARTICIPANT_ID = tpdoi.PARTICIPANT_ID
) s
LEFT JOIN input_data.key_character_ids k ON s.CHARACTER_ID = k.KEY_CHARACTER_ID AND k.SERIES_ID = 161;

CREATE INDEX IDX_temp_segment_participant_dataObject_ids_SegmentId ON input_data.temp_segment_participant_dataObject_ids (`SegmentId`) USING BTREE;
CREATE INDEX IDX_temp_segment_participant_dataObject_ids_PARTICIPANT_ID ON input_data.temp_segment_participant_dataObject_ids (`PARTICIPANT_ID`) USING BTREE;
CREATE INDEX IDX_temp_segment_participant_dataObject_ids_FUNCTIONS_ID ON input_data.temp_segment_participant_dataObject_ids (`FUNCTIONS_ID`) USING BTREE;
CREATE INDEX IDX_temp_segment_participant_dataObject_ids_PERFORMANCE_CLASS_ID ON input_data.temp_segment_participant_dataObject_ids (`PERFORMANCE_CLASS_ID`) USING BTREE;
CREATE INDEX IDX_temp_segment_participant_dataObject_ids_CHARACTER_ID ON input_data.temp_segment_participant_dataObject_ids (`CHARACTER_ID`) USING BTREE;
CREATE INDEX IDX_temp_segment_participant_dataObject_ids_SegmentDataObjectId ON input_data.temp_segment_participant_dataObject_ids (`SegmentDataObjectId`(16)) USING BTREE;
CREATE INDEX IDX_temp_segment_participant_dataObject_ids_COMPOSITE ON input_data.temp_segment_participant_dataObject_ids (`PARTICIPANT_ID`, `PERFORMANCE_CLASS_ID`, `FUNCTIONS_ID`, `SegmentId`) USING BTREE;

UPDATE input_data.temp_segment_participant_dataObject_ids a
INNER JOIN (
        SELECT SegmentDataObjectId, 
		       unhex(MD5(UUID())) AS `NewRoleDataObjectId`
        FROM input_data.temp_segment_participant_dataObject_ids
        GROUP BY SegmentDataObjectId
) b ON a.SegmentDataObjectId = b.SegmentDataObjectId
SET a.RoleDataObjectId = b.NewRoleDataObjectId;

INSERT INTO input_data.temp_segment_participant_dataObject_ids_collection_ids
( `SegmentID`, `KeyCharacterCollectionId`, `NonKeyCharacterCollectionId` )
SELECT 
        DISTINCT(SegmentID), 
        unhex(MD5(UUID())) AS `KeyCharacterCollectionId`,
        unhex(MD5(UUID())) AS `NonKeyCharacterCollectionId`
FROM temp_segment_participant_dataObject_ids;

CREATE INDEX IDX_tspdoici_SegmentId ON input_data.temp_segment_participant_dataObject_ids_collection_ids (`SegmentID`) USING BTREE;

UPDATE temp_segment_participant_dataObject_ids tspdo
INNER JOIN input_data.temp_segment_participant_dataObject_ids_collection_ids tspdoici ON tspdo.SegmentId = tspdoici.SegmentId
SET tspdo.`KeyCharacterCollectionId` = tspdoici.`KeyCharacterCollectionId`, tspdo.`NonKeyCharacterCollectionId` = tspdoici.`NonKeyCharacterCollectionId`;

CREATE INDEX IDX_temp_segment_participant_dataObject_ids_KCCID ON input_data.temp_segment_participant_dataObject_ids (`KeyCharacterCollectionId`(16)) USING BTREE;
CREATE INDEX IDX_temp_segment_participant_dataObject_ids_NKCCID ON input_data.temp_segment_participant_dataObject_ids (`NonKeyCharacterCollectionId`(16)) USING BTREE;

CREATE INDEX IDX_temp_episode_segment_dataObject_ids_PRODUCTION_ID ON input_data.temp_episode_segment_dataObject_ids (`PRODUCTION_ID`) USING BTREE;
CREATE INDEX IDX_temp_episode_segment_dataObject_ids_SegmentID ON input_data.temp_episode_segment_dataObject_ids (`SegmentID`) USING BTREE;
CREATE INDEX IDX_temp_episode_segment_dataObject_ids_RightSegmentID ON input_data.temp_episode_segment_dataObject_ids (`RightSegmentID`) USING BTREE;
CREATE INDEX IDX_temp_episode_segment_dataObject_ids_COMPOSITE ON input_data.temp_episode_segment_dataObject_ids (`RightSegmentID`, `ORDER_IN_PRODUCTION`) USING BTREE; 

CREATE INDEX IDX_temp_segment_audio_dataObject_ids_SegmentID ON input_data.temp_segment_audio_dataObject_ids (`SegmentID`) USING BTREE;
CREATE INDEX IDX_temp_segment_audio_dataObject_ids_MUSIC_ID ON input_data.temp_segment_audio_dataObject_ids (`MUSIC_ID`) USING BTREE;

INSERT INTO input_data.temp_audio_contributor_dataObject_ids
( `MUSIC_ID`, `AudioDataObjectId`, `PARTICIPANT_ID`, `FUNCTIONS_ID`, `PERFORMANCE_CLASS_ID`, `PUBLISHER_ID`, `SOCIETY`, `COPYRIGHT_OWNER`, `ParticipantDataObjectId`, `CollectionId`, `ContributorContainerDataObjectId` )
SELECT s.MUSIC_ID
	  ,tadoi.DataObjectId  AS `AudioDataObjectId`
      ,s.PARTICIPANT_ID
	  ,s.FUNCTIONS_ID
	  ,s.PERFORMANCE_CLASS_ID
      ,s.PUBLISHER_ID
      ,s.SOCIETY
      ,s.COPYRIGHT_OWNER
      ,tpdoi.DataObjectId AS `ParticipantDataObjectId`
      ,NULL AS `CollectionId`
      ,UNHEX(MD5(UUID())) AS `ContributorContainerDataObjectId`
FROM (
	SELECT m.MUSIC_ID
		  ,m.PARTICIPANT_ID
		  ,CASE m.PERFORMANCE_CLASS_ID
			   WHEN 82 THEN 16
			   WHEN 84 THEN 17
			   WHEN 182 THEN 49
		   END AS `FUNCTIONS_ID`
		  ,m.PERFORMANCE_CLASS_ID
		  ,m2.PUBLISHER_ID
		  ,m2.SOCIETY
		  ,m2.COPYRIGHT_OWNER
	FROM input_data.music_participant_class m
	LEFT JOIN input_data.music_part_class_publisher m2 
		ON m.MUSIC_ID = m2.MUSIC_ID AND m.PERFORMANCE_CLASS_ID = m2.PERFORMANCE_CLASS_ID AND m.PARTICIPANT_ID = m2.PARTICIPANT_ID
) s
INNER JOIN input_data.temp_audio_dataObject_ids tadoi ON s.MUSIC_ID = tadoi.MusicID
INNER JOIN input_data.temp_participant_dataObject_ids tpdoi ON s.PARTICIPANT_ID = tpdoi.PARTICIPANT_ID;

UPDATE input_data.temp_audio_contributor_dataObject_ids a
INNER JOIN (
		SELECT AudioDataObjectId, UNHEX(MD5(UUID())) AS `CollectionId` FROM input_data.temp_audio_contributor_dataObject_ids
		GROUP BY AudioDataObjectId
) b ON a.AudioDataObjectId = b.AudioDataObjectId
SET a.CollectionId = b.CollectionId;

INSERT INTO input_data.temp_audio_split_dataObject_ids
( `MUSIC_PUBLISHING_SPLIT_ID`, `MUSIC_ID`, `PARTICIPANT_ID`, `AudioDataObjectId`, `ParticipantDataObjectId`, `ContributorDataObjectId`, `SplitDataObjectId`, `CollectionId`, `FUNCTIONS_ID`)
SELECT m.MUSIC_PUBLISHING_SPLIT_ID
	  ,m.MUSIC_ID
	  ,m.PARTICIPANT_ID
      ,tadoi.DataObjectId AS `AudioDataObjectId`
      ,tpdoi.DataObjectId AS `ParticipantDataObjectId`
      ,tacdi.ContributorContainerDataObjectId AS `ContributorDataObjectId`
      ,UNHEX(MD5(UUID())) AS `SplitDataObjectId`
      ,NULL AS `CollectionId`
	  ,tacdi.FUNCTIONS_ID
FROM input_data.music_splits m
INNER JOIN input_data.temp_audio_dataObject_ids tadoi ON m.MUSIC_ID = tadoi.MusicID
INNER JOIN input_data.temp_participant_dataObject_ids tpdoi ON m.PARTICIPANT_ID = tpdoi.PARTICIPANT_ID
INNER JOIN input_data.temp_audio_contributor_dataObject_ids tacdi 
	ON m.MUSIC_ID = tacdi.MUSIC_ID AND m.PARTICIPANT_ID = tacdi.PARTICIPANT_ID AND m.PERFORMANCE_CLASS_ID = tacdi.PERFORMANCE_CLASS_ID;

UPDATE input_data.temp_audio_split_dataObject_ids a
INNER JOIN (
		SELECT MUSIC_ID, UNHEX(MD5(UUID())) AS `CollectionId` FROM input_data.temp_audio_split_dataObject_ids
		GROUP BY MUSIC_ID
) b ON a.MUSIC_ID = b.MUSIC_ID
SET a.CollectionId = b.CollectionId;

INSERT INTO `input_data`.`talent`
(`PARTICIPANT_ID`,`GUILD_CODE`,`FUNCTIONS_ID`,`SERIES_ID`,`MAX_SEASON`)
SELECT PARTICIPANT_ID, GUILD_CODE, FUNCTIONS_ID, SERIES_ID, MAX(SEASON) 
FROM input_data.temp_contracts
WHERE PARTICIPANT_ID IN ( SELECT PARTICIPANT_ID FROM input_data.participant )
GROUP BY PARTICIPANT_ID, SERIES_ID, GUILD_CODE, FUNCTIONS_ID
ORDER BY PARTICIPANT_ID, SERIES_ID, GUILD_CODE, FUNCTIONS_ID;

INSERT INTO input_data.temp_talent_dataObject_ids
(`DataObjectId`, `TalentId`)
SELECT unhex(MD5(UUID())),
       t.TALENT_ID
FROM input_data.talent t;

INSERT INTO input_data.temp_talent_participants_dataObject_ids
(`TalentId`, `TalentDataObjectId`, `ParticipantId`, `ParticipantDataObjectId`)
SELECT  t.TALENT_ID,
		ttdoi.DataObjectId AS `TalentDataObjectId`,
		t.PARTICIPANT_ID,
		tpdoi.DataObjectId as `ParticipantDataObjectId`
FROM input_data.talent t
INNER JOIN input_data.temp_talent_dataObject_ids ttdoi ON ttdoi.TalentId = t.TALENT_ID
INNER JOIN input_data.temp_participant_dataObject_ids tpdoi ON tpdoi.PARTICIPANT_ID = t.PARTICIPANT_ID;

INSERT INTO input_data.temp_contracts_dataObject_ids
(`DataObjectId`, `ContractId`)
SELECT unhex(MD5(UUID())),
       c.CONTRACT_ID
FROM input_data.temp_contracts c;

CREATE INDEX IDX_temp_contracts_dataObject_ids_ContractId ON input_data.temp_contracts_dataObject_ids (`ContractId`) USING BTREE;

INSERT INTO input_data.temp_talent_contract_dataObject_ids
(`ParticipantId`, `CollectionId`)
SELECT  t.PARTICIPANT_ID,
		UNHEX(MD5(UUID())) AS `CollectionId` 
FROM input_data.talent t
GROUP BY t.PARTICIPANT_ID;


CREATE INDEX IDX_temp_talent_contract_dataObject_ids_ParticipantId ON input_data.temp_talent_contract_dataObject_ids (`ParticipantId`) USING BTREE;

INSERT INTO input_data.temp_series_dataObject_ids
(`DataObjectId`, `SERIES_ID`)
SELECT unhex(MD5(UUID())),
       SERIES_ID
FROM input_data.cv_series;

INSERT INTO input_data.temp_seasons_dataObject_ids
(`SERIES_ID`, `SeriesDataObjectId`, `SEASON`, `SeasonDataObjectId`, `CollectionId`)
SELECT t.SERIES_ID, tsdoi.DataObjectId, t.Season, UNHEX(MD5(UUID())) AS `SeasonDataObjectId`, NULL AS `CollectionId` 
FROM (
	SELECT cvs.SERIES_ID, s.PRODUCTION_SEASON AS `Season`
	FROM input_data.cv_series cvs
	INNER JOIN input_data.segments s ON cvs.SERIES_ID = s.SERIES_ID
	GROUP BY cvs.SERIES_ID, s.PRODUCTION_SEASON
	UNION
	SELECT cvs.SERIES_ID, p.BROADCAST_SEASON AS `Season`
	FROM input_data.cv_series cvs
	INNER JOIN input_data.productions p ON cvs.SERIES_ID = p.SERIES_ID
	GROUP BY cvs.SERIES_ID, p.BROADCAST_SEASON
	UNION 
	SELECT cvs.SERIES_ID, sm.PRODUCTION_SEASON AS `Season`
	FROM input_data.cv_series cvs
	INNER JOIN input_data.segment_music sm ON cvs.SERIES_ID = sm.SERIES_ID
	GROUP BY cvs.SERIES_ID, sm.PRODUCTION_SEASON
	UNION
	SELECT cvs.SERIES_ID, spfc.PRODUCTION_SEASON AS `Season`
	FROM input_data.cv_series cvs
	INNER JOIN input_data.seg_part_function_class spfc ON cvs.SERIES_ID = spfc.SERIES_ID
	GROUP BY cvs.SERIES_ID, spfc.PRODUCTION_SEASON
    UNION 
    SELECT SERIES_ID, NULL AS `Season`
    FROM input_data.temp_series_dataObject_ids
) t
INNER JOIN input_data.temp_series_dataObject_ids tsdoi ON t.SERIES_ID = tsdoi.SERIES_ID;

UPDATE input_data.temp_seasons_dataObject_ids a
INNER JOIN (
		SELECT SERIES_ID, 
               UNHEX(MD5(UUID())) AS `CollectionId` 
        FROM input_data.temp_seasons_dataObject_ids
		GROUP BY SERIES_ID
) b ON a.SERIES_ID = b.SERIES_ID
SET a.CollectionId = b.CollectionId;
