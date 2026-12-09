DROP FUNCTION IF EXISTS DotNetToMySqlGuid;

DELIMITER $$
CREATE FUNCTION DotNetToMySqlGuid(
	guid CHAR(36)
)
RETURNS BINARY(16)
DETERMINISTIC
BEGIN
	SET @gStr := REPLACE(guid, '-', '');

	RETURN UNHEX(CONCAT(
              SUBSTRING(@gStr, 7, 2),
              SUBSTRING(@gStr, 5, 2),
              SUBSTRING(@gStr, 3, 2),
              SUBSTRING(@gStr, 1, 2),
              SUBSTRING(@gStr, 11, 2),
              SUBSTRING(@gStr, 9, 2),
              SUBSTRING(@gStr, 15, 2),
              SUBSTRING(@gStr, 13, 2),
              SUBSTRING(@gStr, 17, 17)
       ));
END $$
DELIMITER ;

DROP FUNCTION IF EXISTS MySqlToDotNetGuid;

DELIMITER $$
CREATE FUNCTION MySqlToDotNetGuid(
	guid BINARY(16)
)
RETURNS CHAR(36)
DETERMINISTIC
BEGIN
	SET @gStr := HEX(guid);

	RETURN LOWER(CONCAT(
	MID(@gStr, 7,2),
	MID(@gStr, 5,2),
	MID(@gStr, 3,2),
	LEFT(@gStr, 2),'-',
	MID(@gStr, 11,2),
	MID(@gStr, 9,2),'-',
	MID(@gStr, 15,2),
	MID(@gStr, 13,2),'-',
	MID(@gStr, 17,4), '-',
	RIGHT(@gStr, 12)));
END $$
DELIMITER ;


START TRANSACTION;


set @x := (select count(*) from information_schema.statistics where table_name = 'DataObjects' and index_name = 'IDX_dataObjects_for_vwf' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_dataObjects_for_vwf exists.''', 'CREATE INDEX `IDX_dataObjects_for_vwf` ON `DataObjects` (`id`, `status`, `templateId`, `Collectionid`, `Collectionsilo`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

set @x := (select count(*) from information_schema.statistics where table_name = 'DataObjects' and index_name = 'IDX_dataObjects_for_vwf2' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_dataObjects_for_vwf2 exists.''', 'CREATE INDEX `IDX_dataObjects_for_vwf2` ON `DataObjects` (`id`, `status`, `templateId`, `Collectionid`, `Collectionsilo`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

set @x := (select count(*) from information_schema.statistics where table_name = 'Fields' and index_name = 'IDX_fields_for_vwf' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_fields_for_vwf exists.''', 'CREATE INDEX `IDX_fields_for_vwf` ON `Fields` (`FieldTypeid`, `DataObjectid`, `value`(1024)) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;







DROP FUNCTION IF EXISTS GetLanguageNames;

DELIMITER $$

CREATE FUNCTION GetLanguageNames(
    language_ids VARCHAR(1024)
) 
RETURNS VARCHAR(1024)
DETERMINISTIC
BEGIN
    DECLARE languageNames VARCHAR(1024) CHARSET utf8mb3;

    SET language_ids = REPLACE( language_ids, '[', '' );
    SET language_ids = REPLACE( language_ids, ']', '' );
    
    SET languageNames = '';
    
    label1: LOOP
        SET @idx = POSITION( ',' IN language_ids );
        
        IF @idx != 0 THEN
            SET @p3 = SUBSTRING_INDEX( language_ids, ',', 1 );
            SET language_ids = SUBSTRING( language_ids, @idx + 1 );
        ELSE
            SET @p3 = language_ids;
        END IF;
        
       SET @languageName = ( SELECT CONVERT(p.`pathLabel` USING utf8mb3) FROM vw_KeyValuePairPath p
       WHERE p.`setId` = UNHEX('F06D76BF8A364373B82397AC738E68AD')
       AND p.`key` = CAST( @p3 AS UNSIGNED) );
        
        SET @comma = '';
        IF languageNames != '' THEN
            SET @comma = ', ';
        END IF;
        
       SET languageNames = CONCAT( languageNames, @comma, '"', @languageName, '"');
        
        IF @idx != 0 THEN
            ITERATE label1;
        END IF;

        LEAVE label1;
    END LOOP label1;
    
    RETURN (CONCAT( '[ ', languageNames, ' ]'));
END$$
DELIMITER ;








DROP FUNCTION IF EXISTS GetPaymentMode;

DELIMITER $$

CREATE FUNCTION GetPaymentMode(
    id VARBINARY(16)
) 
RETURNS VARCHAR(1024)
DETERMINISTIC
BEGIN

RETURN (SELECT 
    kvp.`value`
    FROM (
        SELECT 
        `fHireType`.`DataObjectid`,
        CASE
                WHEN LTRIM(RTRIM(`value`)) = 2 THEN ( SELECT 3 )
                WHEN LTRIM(RTRIM(`value`)) = 3 THEN ( SELECT 3 )
                WHEN LTRIM(RTRIM(`value`)) = 4 THEN ( SELECT 3 )
                WHEN LTRIM(RTRIM(`value`)) = 5 THEN ( SELECT 3 )
                WHEN LTRIM(RTRIM(`value`)) = 1 AND EXISTS ( SELECT 1 FROM `Fields` WHERE `FieldTypeid` = UNHEX('94F51B06B29211EBA705126CC98F7A19') AND `DataObjectid` = `fHireType`.`DataObjectid` AND LTRIM(RTRIM(`value`)) = 'true' ) THEN ( SELECT 1 )
                WHEN LTRIM(RTRIM(`value`)) = 1 AND EXISTS ( SELECT 1 FROM `Fields` WHERE `FieldTypeid` = UNHEX('94F51B06B29211EBA705126CC98F7A19') AND `DataObjectid` = `fHireType`.`DataObjectid` AND LTRIM(RTRIM(`value`)) = 'false' ) THEN ( SELECT 2 )
            ELSE NULL
        END as `value`
        FROM `Fields` `fHireType`
        WHERE `fHireType`.FieldTypeid = UNHEX('EB7FC8CEAD0D11EBA705126CC98F7A19') 
        AND `fHireType`.DataObjectid = id
    ) as t
    INNER JOIN `KeyValuePair` kvp WHERE t.`value` = kvp.`key` AND kvp.`setId` = UNHEX('B594C3ACBFC511EBA705126CC98F7A19') );

END$$
DELIMITER ;














DROP FUNCTION IF EXISTS GetPayeeName;

DELIMITER $$

CREATE FUNCTION GetPayeeName(
    id VARBINARY(16)
) 
RETURNS VARCHAR(1024)
DETERMINISTIC
BEGIN
    
    
RETURN ( SELECT 
            CASE
                WHEN `value` = 1 THEN ( SELECT `value` FROM `Fields` WHERE `FieldTypeid` = UNHEX('A4FE91158302894D9CA89F44E9A915CD') AND `DataObjectid` = `fHireType`.`DataObjectid` )
                WHEN `value` = 2 THEN ( SELECT `value` FROM `Fields` WHERE `FieldTypeid` = UNHEX('A4FE91158302894D9CA89F44E9A915CD') AND `DataObjectid` = `fHireType`.`DataObjectid` )
                WHEN `value` = 3 THEN ( SELECT `value` FROM `Fields` WHERE `FieldTypeid` = UNHEX('2E5A9556B27E11EBA705126CC98F7A19') AND `DataObjectid` = `fHireType`.`DataObjectid` )
                WHEN `value` = 4 THEN ( 
                    SELECT GROUP_CONCAT(`value`)
                    FROM `Fields`
                    WHERE `FieldTypeid` = UNHEX('E8D88443B2B111EBA705126CC98F7A19')
                    AND `DataObjectid` IN (
                        SELECT DISTINCT(`DataObjectid`)
                        FROM
                        `Fields`
                        WHERE `FieldTypeid` = UNHEX('B9E234F0A84B11EBA705126CC98F7A19')
                        AND LTRIM(RTRIM(`value`)) = '1'
                        AND `DataObjectid` IN (
                            SELECT `id`
                            FROM DataObjects
                            WHERE `Collectionid` = (
                                SELECT
                                    UNHEX(CONCAT(      
                                          SUBSTRING(REPLACE(RIGHT(`value`, 36), ''-'', ''''), 7, 2),
                                          SUBSTRING(REPLACE(RIGHT(`value`, 36), ''-'', ''''), 5, 2),
                                          SUBSTRING(REPLACE(RIGHT(`value`, 36), ''-'', ''''), 3, 2),
                                          SUBSTRING(REPLACE(RIGHT(`value`, 36), ''-'', ''''), 1, 2),
                                          SUBSTRING(REPLACE(RIGHT(`value`, 36), ''-'', ''''), 11, 2),
                                          SUBSTRING(REPLACE(RIGHT(`value`, 36), ''-'', ''''), 9, 2),
                                          SUBSTRING(REPLACE(RIGHT(`value`, 36), ''-'', ''''), 15, 2),
                                          SUBSTRING(REPLACE(RIGHT(`value`, 36), ''-'', ''''), 13, 2),
                                          SUBSTRING(REPLACE(RIGHT(`value`, 36), ''-'', ''''), 17, 17)
                                   ))
                                FROM `Fields`
                                WHERE FieldTypeid = UNHEX('5CE9AF7EA83E11EBA705126CC98F7A19')
                                AND `DataObjectid` = 
                                (
                                    SELECT `DataObjectid`
                                    FROM `Fields` 
                                    WHERE FieldTypeid = UNHEX('5838CEF4BAC711E9BF57129D27A4875A')
                                    AND `value` = (
                                        SELECT CONVERT( LOWER(CONCAT(
                                            MID(HEX(`fHireType`.`DataObjectid`), 7,2),
                                            MID(HEX(`fHireType`.`DataObjectid`), 5,2),
                                            MID(HEX(`fHireType`.`DataObjectid`), 3,2),
                                            LEFT(HEX(`fHireType`.`DataObjectid`), 2),'-',
                                            MID(HEX(`fHireType`.`DataObjectid`), 11,2),
                                            MID(HEX(`fHireType`.`DataObjectid`), 9,2),'-',
                                            MID(HEX(`fHireType`.`DataObjectid`), 15,2),
                                            MID(HEX(`fHireType`.`DataObjectid`), 13,2),'-',
                                            MID(HEX(`fHireType`.`DataObjectid`), 17,4), '-', 
                                            RIGHT(HEX(`fHireType`.`DataObjectid`), 12)
                                        )) USING utf8mb3 ))
                                        LIMIT 1
                                    )
                                )
                            )
                        )
                )
                WHEN `value` = 5 THEN ( 
                    SELECT 
                        IF( COUNT(*) > 1, 'SEE BENEFICIARY LIST', GROUP_CONCAT(`value`) )
                    FROM `Fields`
                    WHERE `FieldTypeid` = UNHEX('E8D88443B2B111EBA705126CC98F7A19')
                    AND `DataObjectid` IN (
                        SELECT DISTINCT(`DataObjectid`)
                        FROM
                        `Fields`
                        WHERE `FieldTypeid` = UNHEX('B9E234F0A84B11EBA705126CC98F7A19')
                        AND LTRIM(RTRIM(`value`)) = '2'
                        AND `DataObjectid` IN (
                            SELECT `id`
                            FROM DataObjects
                            WHERE `Collectionid` = (
                                SELECT
                                    UNHEX(CONCAT(      
                                          SUBSTRING(REPLACE(RIGHT(`value`, 36), ''-'', ''''), 7, 2),
                                          SUBSTRING(REPLACE(RIGHT(`value`, 36), ''-'', ''''), 5, 2),
                                          SUBSTRING(REPLACE(RIGHT(`value`, 36), ''-'', ''''), 3, 2),
                                          SUBSTRING(REPLACE(RIGHT(`value`, 36), ''-'', ''''), 1, 2),
                                          SUBSTRING(REPLACE(RIGHT(`value`, 36), ''-'', ''''), 11, 2),
                                          SUBSTRING(REPLACE(RIGHT(`value`, 36), ''-'', ''''), 9, 2),
                                          SUBSTRING(REPLACE(RIGHT(`value`, 36), ''-'', ''''), 15, 2),
                                          SUBSTRING(REPLACE(RIGHT(`value`, 36), ''-'', ''''), 13, 2),
                                          SUBSTRING(REPLACE(RIGHT(`value`, 36), ''-'', ''''), 17, 17)
                                   ))
                                FROM `Fields`
                                WHERE FieldTypeid = UNHEX('5CE9AF7EA83E11EBA705126CC98F7A19')
                                AND `DataObjectid` = 
                                (
                                    SELECT `DataObjectid`
                                    FROM `Fields` 
                                    WHERE FieldTypeid = UNHEX('5838CEF4BAC711E9BF57129D27A4875A')
                                    AND `value` = (
                                        SELECT CONVERT( LOWER(CONCAT(
                                            MID(HEX(`fHireType`.`DataObjectid`), 7,2),
                                            MID(HEX(`fHireType`.`DataObjectid`), 5,2),
                                            MID(HEX(`fHireType`.`DataObjectid`), 3,2),
                                            LEFT(HEX(`fHireType`.`DataObjectid`), 2),'-',
                                            MID(HEX(`fHireType`.`DataObjectid`), 11,2),
                                            MID(HEX(`fHireType`.`DataObjectid`), 9,2),'-',
                                            MID(HEX(`fHireType`.`DataObjectid`), 15,2),
                                            MID(HEX(`fHireType`.`DataObjectid`), 13,2),'-',
                                            MID(HEX(`fHireType`.`DataObjectid`), 17,4), '-', 
                                            RIGHT(HEX(`fHireType`.`DataObjectid`), 12)
                                        )) USING utf8mb3 ))
                                    LIMIT 1
                                    )
                                )
                            )
                        )
                )
                ELSE NULL
            END
        FROM `Fields` `fHireType`
        WHERE `fHireType`.FieldTypeid = UNHEX('EB7FC8CEAD0D11EBA705126CC98F7A19') 
        AND `fHireType`.DataObjectid = id );

END$$
DELIMITER ;









    
-- The primary and secondary goal sets have separate key spaces that agree by accident up to
-- key 138 and diverge after it, so resolving a secondary key against the primary set returns
-- an unrelated goal. Callers must say which set they mean.
DROP FUNCTION IF EXISTS GetGoalNamesForSet;

DELIMITER $$

CREATE FUNCTION GetGoalNamesForSet(
	goal_set_id VARBINARY(16),
	goal_ids VARCHAR(1024)
)
RETURNS VARCHAR(1024)
DETERMINISTIC
BEGIN
    DECLARE goalNames VARCHAR(1024) CHARSET utf8mb3;

    IF goal_ids IS NULL OR goal_ids = '' THEN
		RETURN '[  ]';
    END IF;

    SET goal_ids = REPLACE( goal_ids, '[', '' );
    SET goal_ids = REPLACE( goal_ids, ']', '' );

    SET goalNames = '';

    label2: LOOP
		SET @idx = POSITION( ',' IN goal_ids );

		IF @idx != 0 THEN
			SET @p3 = SUBSTRING_INDEX( goal_ids, ',', 1 );
			SET goal_ids = SUBSTRING( goal_ids, @idx + 1 );
		ELSE
			SET @p3 = goal_ids;
		END IF;

		SET @goalName = ( SELECT CONVERT(`value` USING utf8mb3) FROM KeyValuePair
		WHERE `setId` = goal_set_id
		AND `key` = CAST( @p3 AS UNSIGNED) );

		IF @goalName IS NOT NULL THEN
			SET @comma = '';
			IF goalNames != '' THEN
				SET @comma = ', ';
			END IF;

			SET goalNames = CONCAT( goalNames, @comma, '"', @goalName, '"');
		END IF;

		IF @idx != 0 THEN
			ITERATE label2;
		END IF;

		LEAVE label2;
	END LOOP label2;

	RETURN (CONCAT( '[ ', goalNames, ' ]'));
END$$
DELIMITER ;


DROP FUNCTION IF EXISTS GetGoalNames;

DELIMITER $$

CREATE FUNCTION GetGoalNames(
	goal_ids VARCHAR(1024)
)
RETURNS VARCHAR(1024)
DETERMINISTIC
BEGIN
    DECLARE goalNames VARCHAR(1024) CHARSET utf8mb3;

    SET goal_ids = REPLACE( goal_ids, '[', '' );
    SET goal_ids = REPLACE( goal_ids, ']', '' );

    SET goalNames = '';

    label1: LOOP
		SET @idx = POSITION( ',' IN goal_ids );
		
		IF @idx != 0 THEN
			SET @p3 = SUBSTRING_INDEX( goal_ids, ',', 1 );
			SET goal_ids = SUBSTRING( goal_ids, @idx + 1 );
		ELSE
			SET @p3 = goal_ids;
		END IF;
        
	   SET @goalName = ( SELECT CONVERT(`value` USING utf8mb3) FROM KeyValuePair
       WHERE `setId` = UNHEX('F5A52ADF2D1ED542A32D1FFA187E4148') 
       AND `key` = CAST( @p3 AS UNSIGNED) );
        
        SET @comma = '';
        IF goalNames != '' THEN
			SET @comma = ', ';
        END IF;
        
       SET goalNames = CONCAT( goalNames, @comma, '"', @goalName, '"');
        
		IF @idx != 0 THEN
			ITERATE label1;
		END IF;

		LEAVE label1;
	END LOOP label1;
    
	RETURN (CONCAT( '[ ', goalNames, ' ]'));
END$$
DELIMITER ;


-- Breadcrumb for any hierarchical option set, computed from the parentKey chain rather than
-- stored: a stored copy would drift out of sync every time the tree is re-imported. Flat
-- option sets have no parentKey, so pathLabel there is just the row's own value.
DROP VIEW IF EXISTS `vw_KeyValuePairPath`;

CREATE VIEW `vw_KeyValuePairPath` AS
SELECT
    k0.`setId` AS `setId`,
    k0.`key`   AS `key`,
    CONCAT_WS(' > ', k5.`value`, k4.`value`, k3.`value`, k2.`value`, k1.`value`, k0.`value`) AS `pathLabel`
FROM `KeyValuePair` k0
LEFT JOIN `KeyValuePair` k1 ON k1.`setId` = k0.`setId` AND k1.`key` = k0.`parentKey`
LEFT JOIN `KeyValuePair` k2 ON k2.`setId` = k1.`setId` AND k2.`key` = k1.`parentKey`
LEFT JOIN `KeyValuePair` k3 ON k3.`setId` = k2.`setId` AND k3.`key` = k2.`parentKey`
LEFT JOIN `KeyValuePair` k4 ON k4.`setId` = k3.`setId` AND k4.`key` = k3.`parentKey`
LEFT JOIN `KeyValuePair` k5 ON k5.`setId` = k4.`setId` AND k5.`key` = k4.`parentKey`;


-- Sibling of GetGoalNames for the taxonomy set. Returns the full breadcrumb for each key
-- rather than the leaf label, because leaf labels repeat across the tree: there are two
-- goals named 'Observation' and twenty-six named for single letters.
DROP FUNCTION IF EXISTS GetTaxonomyGoalPaths;

DELIMITER $$

CREATE FUNCTION GetTaxonomyGoalPaths(
	goal_ids VARCHAR(4096)
)
RETURNS VARCHAR(8192)
DETERMINISTIC
BEGIN
    DECLARE goalPaths VARCHAR(8192) CHARSET utf8mb3;

    IF goal_ids IS NULL OR goal_ids = '' THEN
		RETURN '[  ]';
    END IF;

    SET goal_ids = REPLACE( goal_ids, '[', '' );
    SET goal_ids = REPLACE( goal_ids, ']', '' );

    SET goalPaths = '';

    label1: LOOP
		SET @idx = POSITION( ',' IN goal_ids );

		IF @idx != 0 THEN
			SET @p3 = SUBSTRING_INDEX( goal_ids, ',', 1 );
			SET goal_ids = SUBSTRING( goal_ids, @idx + 1 );
		ELSE
			SET @p3 = goal_ids;
		END IF;

		SET @goalPath = ( SELECT CONVERT(`pathLabel` USING utf8mb3) FROM `vw_KeyValuePairPath`
		WHERE `setId` = UNHEX('D4C6998BBB10BA45A6EED4515CDBA4A7')
		AND `key` = CAST( @p3 AS UNSIGNED) );

		IF @goalPath IS NOT NULL THEN
			SET @comma = '';
			IF goalPaths != '' THEN
				SET @comma = ', ';
			END IF;

			SET goalPaths = CONCAT( goalPaths, @comma, '"', @goalPath, '"');
		END IF;

		IF @idx != 0 THEN
			ITERATE label1;
		END IF;

		LEAVE label1;
	END LOOP label1;

	RETURN (CONCAT( '[ ', goalPaths, ' ]'));
END$$
DELIMITER ;






DROP FUNCTION IF EXISTS DotNetToMySqlGuid;

DELIMITER $$
CREATE FUNCTION DotNetToMySqlGuid(
	guid CHAR(36)
)
RETURNS BINARY(16)
DETERMINISTIC
BEGIN
	SET @gStr := REPLACE(guid, '-', '');

	RETURN UNHEX(CONCAT(      
              SUBSTRING(@gStr, 7, 2),
              SUBSTRING(@gStr, 5, 2),
              SUBSTRING(@gStr, 3, 2),
              SUBSTRING(@gStr, 1, 2),
              SUBSTRING(@gStr, 11, 2),
              SUBSTRING(@gStr, 9, 2),
              SUBSTRING(@gStr, 15, 2),
              SUBSTRING(@gStr, 13, 2),
              SUBSTRING(@gStr, 17, 17)
       ));
END $$
DELIMITER ;





DROP FUNCTION IF EXISTS MySqlToDotNetGuid;

DELIMITER $$
CREATE FUNCTION MySqlToDotNetGuid(
	guid BINARY(16)
)
RETURNS CHAR(36)
DETERMINISTIC
BEGIN
	SET @gStr := HEX(guid);

	RETURN LOWER(CONCAT(
	MID(@gStr, 7,2),
	MID(@gStr, 5,2),
	MID(@gStr, 3,2),
	LEFT(@gStr, 2),'-',
	MID(@gStr, 11,2),
	MID(@gStr, 9,2),'-',
	MID(@gStr, 15,2),
	MID(@gStr, 13,2),'-',
	MID(@gStr, 17,4), '-', 
	RIGHT(@gStr, 12)));
END $$
DELIMITER ;





























DROP TABLE IF EXISTS `vfwx_audio_table`;

CREATE TABLE IF NOT EXISTS `vfwx_audio_table` (
	`DataObjectId` VARBINARY(16),
	`CollectionId` VARBINARY(16),
	`Collectionsilo` VARBINARY(16),	
	`recordingRights_id` INT NULL,  -- 11
	`recordingRights` VARCHAR(128),  -- 11
	`isrcCode` VARCHAR(128), -- 15
	`recordedDate` VARCHAR(128), -- 10
	`pagesOfMusic` VARCHAR(128), -- 4
	`source_id` INT NULL, -- 15
	`source` VARCHAR(128), -- 15
	`Keywords` VARCHAR(1024), -- 114
	`subtitle` VARCHAR(1024), -- 70
	`copyrightRegNo` VARCHAR(128), -- 14
	`contributors_silo` VARBINARY(16),
	`contributors_id` VARBINARY(16),
	`recordedTime` VARCHAR(10),  -- 8
	`originalSeries` VARBINARY(16),
    `originalSeriesName`  VARCHAR(128),
	`purpose_id` INT NULL,  -- 13
	`purpose` VARCHAR(128),  -- 13
	`title` VARCHAR(1024), -- 117
	`id` INT, -- 5
	`notes` VARCHAR(1024), -- 165
	`season` INT NULL,  -- 2
	`copyrightDate` VARCHAR(12), -- 10
	`usage_id` INT NULL, -- 27
	`usage` VARCHAR(128), -- 27
	`status` VARCHAR(128), -- 27
	`status_id` INT NULL, -- 27
	`splits_silo` VARBINARY(16),
	`splits_id` VARBINARY(16),
	`arrangerLastPaid` INT NULL,
    `musicSubTitle2` VARCHAR(1024),
    `musicSubTitle3` VARCHAR(1024),
    `seasonThemeLastPaid` INT NULL,
    `iswcCode` VARCHAR(1024),
    `workId` VARCHAR(1024),
	`CreatedBy` VARCHAR(128), 
	`Created` timestamp, 
	`ModifiedBy` VARCHAR(128), 
	`Modified` timestamp,
	PRIMARY KEY (`DataObjectId`)
);

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_audio_table' and index_name = 'IDX_vfwx_audio_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_audio_table exists.''', 'CREATE INDEX `IDX_vfwx_audio_table` ON `vfwx_audio_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo`, `contributors_silo`, `contributors_id`, `originalSeries`, `splits_silo`, `splits_id`, `id`, `season` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

CREATE OR REPLACE VIEW `vwf_audio`
AS
SELECT vfwxat.*
FROM `vfwx_audio_table` vfwxat
INNER JOIN `DataObjects` dataObjs ON dataObjs.`id` = vfwxat.`DataObjectId`
WHERE dataObjs.`status` = 1;

CREATE OR REPLACE VIEW `vwfx_audio`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
fRecordingRights.`value` as `recordingRights_id`,
kvpRecordingRights.`value` as `recordingRights`,
fIsrcCode.`value` as `isrcCode`,
fRecordedDate.`value` as `recordedDate`,
fPagesOfMusic.`value` as `pagesOfMusic`,
fSource.`value` as `source_id`,
kvpSource.`value` as `source`,
fKeywords.`value` as `Keywords`,
fSubtitle.`value` as `subtitle`,
fCopyrightRegNo.`value` as `copyrightRegNo`,
DotNetToMySqlGuid(LEFT(fContributors.`value`, 36)) `contributors_silo`,
DotNetToMySqlGuid(RIGHT(fContributors.`value`, 36)) `contributors_id`,
fRecordedTime.`value` as `recordedTime`,
DotNetToMySqlGuid(fOriginalSeries.`value`) as `originalSeries`,
fOriginalSeriesName.`value` as `originalSeriesName`,
fPurpose.`value` as `purpose_id`,
kvpPurpose.`value` as `purpose`,
fTitle.`value` as `title`,
fId.`value` as `id`,
fNotes.`value` as `notes`,
IF( fSeason.`value` IS NULL OR fSeason.`value` = '', NULL, fSeason.`value`) as `season`,
fCopyrightDate.`value` as `copyrightDate`,
fUsage.`value` as `usage_id`,
kvpUsage.`value` as `usage`,
DotNetToMySqlGuid(LEFT(fSplits.`value`, 36)) `splits_silo`,
DotNetToMySqlGuid(RIGHT(fSplits.`value`, 36)) `splits_id`,
kvpStatus.`value` as `status`,
fStatus.`value` as `status_id`,
fArrangerLastPaid.`value` as `arrangerLastPaid`,
fMusicSubTitle2.`value` as `musicSubTitle2`,
fMusicSubTitle3.`value` as `musicSubTitle3`,
fSeasonThemeLastPaid.`value` as `seasonThemeLastPaid`,
fIswcCode.`value` as `iswcCode`,
fWorkId.`value` as `workId`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fRecordingRights ON fRecordingRights.FieldTypeid = UNHEX('2E2107A683678241B60B80F55CC6FC9A') and fRecordingRights.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpRecordingRights ON kvpRecordingRights.setId = UNHEX('6AD25A44B54AC14EAD2920EDF2902E97') AND kvpRecordingRights.`key` = fRecordingRights.`value`
LEFT OUTER JOIN `Fields` fIsrcCode ON fIsrcCode.FieldTypeid = UNHEX('2FBCE150FCFA3B46BDE6DFDA26A14D84') and fIsrcCode.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fRecordedDate ON fRecordedDate.FieldTypeid = UNHEX('3CD395D9ADCEBC4D914D8B63C25A0099') and fRecordedDate.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPagesOfMusic ON fPagesOfMusic.FieldTypeid = UNHEX('42B76F0033DD234CB36AEC78D50CD4C4') and fPagesOfMusic.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fSource ON fSource.FieldTypeid = UNHEX('49ACBD268B2F8446B58E545DF94D17D9') and fSource.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpSource ON kvpSource.setId = UNHEX('60BED551D52DF24DA91BEA7AAA337C23') AND kvpSource.`key` = fSource.`value`
LEFT OUTER JOIN `Fields` fKeywords ON fKeywords.FieldTypeid = UNHEX('504E5E69EF6AF7408C27F05C92A5D574') and fKeywords.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fSubtitle ON fSubtitle.FieldTypeid = UNHEX('6538847FB917EE4696305192525DE904') and fSubtitle.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fCopyrightRegNo ON fCopyrightRegNo.FieldTypeid = UNHEX('6C4B3E0829AE94478F5096DB36BFCB74') and fCopyrightRegNo.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fContributors ON fContributors.FieldTypeid = UNHEX('7E98FFC2A391114F887092F977B3FCC1') and fContributors.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fRecordedTime ON fRecordedTime.FieldTypeid = UNHEX('83DA3E3ABF5B9E498C89DB9C471C3EB0') and fRecordedTime.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fOriginalSeries ON fOriginalSeries.FieldTypeid = UNHEX('8F3EB9E2C94EB64C9BB22A87E6396D64') and fOriginalSeries.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fOriginalSeriesName ON fOriginalSeriesName.FieldTypeid = UNHEX('3E2C0B70CA7A11E9BF57129D27A4875A') and fOriginalSeriesName.DataObjectid = DotNetToMySqlGuid(fOriginalSeries.`value`)
LEFT OUTER JOIN `Fields` fPurpose ON fPurpose.FieldTypeid = UNHEX('A6A71F082767E441BE80C923808B7479') and fPurpose.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpPurpose ON kvpPurpose.setId = UNHEX('0D272639993F574D89E38FB41948DE7C') AND kvpPurpose.`key` = fPurpose.`value`
LEFT OUTER JOIN `Fields` fTitle ON fTitle.FieldTypeid = UNHEX('BD930DA2D5F1944F8345B5CAE2FB48F2') and fTitle.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fId ON fId.FieldTypeid = UNHEX('C1F6632B919F124FA2DAEFED72F4F311') and fId.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fNotes ON fNotes.FieldTypeid = UNHEX('C45CDDCD288547499F25172CE8FFF3ED') and fNotes.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fSeason ON fSeason.FieldTypeid = UNHEX('C6891DF83DD2FF4EAA6B52781290036D') and fSeason.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fCopyrightDate ON fCopyrightDate.FieldTypeid = UNHEX('CE295B3707983A44A6AE1DF8AEF5D501') and fCopyrightDate.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fUsage ON fUsage.FieldTypeid = UNHEX('D1F590B74958494B950DF1A119B6BC76') and fUsage.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpUsage ON kvpUsage.setId = UNHEX('6C422304B0C498409982B8412A8907C7') AND kvpUsage.`key` = fUsage.`value`
LEFT OUTER JOIN `Fields` fSplits ON fSplits.FieldTypeid = UNHEX('A89B687F4F6111EABF57129D27A4875A') and fSplits.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fStatus ON fStatus.FieldTypeid = UNHEX('FE7CA934CF2B11E9BF57129D27A4875A') and fStatus.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpStatus ON kvpStatus.setId = UNHEX('7BE9C24BCF2A11E9BF57129D27A4875A') AND kvpStatus.`key` = fStatus.`value`
LEFT OUTER JOIN `Fields` fArrangerLastPaid ON fArrangerLastPaid.FieldTypeid = UNHEX('6831653B6A3EFEE3E2694B12855088C0') and fArrangerLastPaid.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fMusicSubTitle2 ON fMusicSubTitle2.FieldTypeid = UNHEX('E9262537437A606999E67FF93AB70824') and fMusicSubTitle2.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fMusicSubTitle3 ON fMusicSubTitle3.FieldTypeid = UNHEX('EC425B8AE14C272C3E273F1C9D903349') and fMusicSubTitle3.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fSeasonThemeLastPaid ON fSeasonThemeLastPaid.FieldTypeid = UNHEX('D08C16E0C20E47A4C3BB9A4349B43128') and fSeasonThemeLastPaid.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fIswcCode ON fIswcCode.FieldTypeid = UNHEX('30DB2156FA4B2652A40EBBE336FBFC7D') and fIswcCode.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fWorkId ON fWorkId.FieldTypeid = UNHEX('073B9E648E5F86D6BBFED33CEE38B257') and fWorkId.DataObjectid = dataObjs.id
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('65F1746D2D8A43428845E18511EB8065')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_audio_table`;

INSERT IGNORE INTO `vfwx_audio_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`, `recordingRights_id`, `recordingRights`, `isrcCode`, `recordedDate`, `pagesOfMusic`, `source_id`, `source`, `Keywords`, `subtitle`, `copyrightRegNo`, `contributors_silo`, `contributors_id`, `recordedTime`, `originalSeries`, `originalSeriesName`, `purpose_id`, `purpose`, `title`, `id`, `notes`, `season`, `copyrightDate`, `usage_id`, `usage`, `status`, `status_id`, `splits_silo`, `splits_id`, `arrangerLastPaid`, `musicSubTitle2`, `musicSubTitle3`, `seasonThemeLastPaid`, `iswcCode`, `workId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `recordingRights_id`, `recordingRights`, `isrcCode`, `recordedDate`, `pagesOfMusic`, `source_id`, `source`, `Keywords`, `subtitle`, `copyrightRegNo`, `contributors_silo`, `contributors_id`, `recordedTime`, `originalSeries`, `originalSeriesName`, `purpose_id`, `purpose`, `title`, `id`, `notes`, `season`, `copyrightDate`, `usage_id`, `usage`, `status`, `status_id`, `splits_silo`, `splits_id`, `arrangerLastPaid`, `musicSubTitle2`, `musicSubTitle3`, `seasonThemeLastPaid`, `iswcCode`, `workId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_audio`;






DROP TABLE IF EXISTS `vfwx_audio_container_table`;

CREATE TABLE IF NOT EXISTS `vfwx_audio_container_table` (
	`DataObjectId` VARBINARY(16),
	`CollectionId` VARBINARY(16),
	`Collectionsilo` VARBINARY(16),
	`sequence` INT NULL,  -- 2
	`elapsedTime` VARCHAR(10),  -- 8
	`audio` VARBINARY(16),
	`id`  VARCHAR(128),  -- null
	`CreatedBy` VARCHAR(128), 
	`Created` timestamp, 
	`ModifiedBy` VARCHAR(128), 
	`Modified` timestamp,
	PRIMARY KEY (`DataObjectId`)
);

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_audio_container_table' and index_name = 'IDX_vfwx_audio_container_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_audio_container_table exists.''', 'CREATE INDEX `IDX_vfwx_audio_container_table` ON `vfwx_audio_container_table` ( `DataObjectId`, `CollectionId`,`Collectionsilo`, `sequence`,`audio` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

CREATE OR REPLACE VIEW `vwf_audio_container`
AS
SELECT *
FROM `vfwx_audio_container_table`;

CREATE OR REPLACE VIEW `vwfx_audio_container`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
IF( fSequence.`value` IS NULL OR fSequence.`value` = '', NULL, fSequence.`value`) as `sequence`,
fElapsedTime.`value` as `elapsedTime`,
DotNetToMySqlGuid(fAudio.`value`) as `audio`,
fId.`value` as `id`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fSequence ON fSequence.FieldTypeid = UNHEX('A4992C00C5A25F4B8E26EF5D484E7E9D') and fSequence.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fElapsedTime ON fElapsedTime.FieldTypeid = UNHEX('A5032B1B09C7A44B94EDE342C691DCB0') and fElapsedTime.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fAudio ON fAudio.FieldTypeid = UNHEX('DB8AA96D2EB6B74FBB01793A8CF1A8BB') and fAudio.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fId ON fId.FieldTypeid = UNHEX('F7A3CEA32D971A4FA7ACA153AB86E202') and fId.DataObjectid = dataObjs.id
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('AB632309CDEF094CA30A619BA52AC72C')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_audio_container_table`;

INSERT IGNORE INTO `vfwx_audio_container_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`, `sequence`, `elapsedTime`, `audio`, `id`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `sequence`, `elapsedTime`, `audio`, `id`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_audio_container`;





DROP TABLE IF EXISTS `vfwx_audio_contributor_table`;

CREATE TABLE IF NOT EXISTS `vfwx_audio_contributor_table` (
	`DataObjectId` VARBINARY(16),
	`CollectionId` VARBINARY(16),
	`Collectionsilo` VARBINARY(16),
	`publishers` VARCHAR(128), -- 30
	`publishers_id` INT NULL,
	`contributor` VARBINARY(16),
	`guild` VARCHAR(128), -- 8
	`guild_id` INT NULL,
	`function` VARCHAR(128),  -- 25
	`function_id` INT NULL,
	`contracted` VARCHAR(128), -- 4
	`copyrightOwner` VARCHAR(128), -- 1
	`perfRts` VARCHAR(128), -- 6
	`perfRts_id` INT NULL,
	`performanceClass` VARCHAR(128),
	`performanceClass_id` INT NULL,
	`sortId` INT NULL,
	`CreatedBy` VARCHAR(128), 
	`Created` timestamp, 
	`ModifiedBy` VARCHAR(128), 
	`Modified` timestamp,
	PRIMARY KEY (`DataObjectId`)
);


set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_audio_contributor_table' and index_name = 'IDX_vfwx_audio_contributor_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_audio_contributor_table exists.''', 'CREATE INDEX `IDX_vfwx_audio_contributor_table` ON `vfwx_audio_contributor_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo`, `contributor` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;



CREATE OR REPLACE VIEW `vwf_audio_contributor`
AS
SELECT *
FROM `vfwx_audio_contributor_table`;

CREATE OR REPLACE VIEW `vwfx_audio_contributor`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
kvpPublishers.`value` as `publishers`,
fPublishers.`value` as `publishers_id`,
DotNetToMySqlGuid(fContributor.`value`) as `contributor`,
kvpGuild.`value` as `guild`,
fGuild.`value` as `guild_id`,
kvpFunction.`value` as `function`,
fFunction.`value` as `function_id`,
fContracted.`value` as `contracted`,
fCopyrightOwner.`value` as `copyrightOwner`,
kvpPerfRts.`value` as `perfRts`,
fPerfRts.`value` as `perfRts_id`,
fPerformanceClass.`value` as `performanceClass_id`,
kvpPerformanceClass.`value` as `performanceClass`,
fSortId.`value` as `sortId`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fPublishers ON fPublishers.FieldTypeid = UNHEX('073DA165421111EABF57129D27A4875A') and fPublishers.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpPublishers ON kvpPublishers.setId = UNHEX('96B09F06476611EABF57129D27A4875A') AND kvpPublishers.`key` = fPublishers.`value`
LEFT OUTER JOIN `Fields` fContributor ON fContributor.FieldTypeid = UNHEX('1D9E51B4420E11EABF57129D27A4875A') and fContributor.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fGuild ON fGuild.FieldTypeid = UNHEX('45C5D5CF51D311EABF57129D27A4875A') and fGuild.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpGuild ON kvpGuild.setId = UNHEX('A0E79E61BAC511E9BF57129D27A4875A') AND kvpGuild.`key` = fGuild.`value`
LEFT OUTER JOIN `Fields` fFunction ON fFunction.FieldTypeid = UNHEX('6AA7982A420E11EABF57129D27A4875A') and fFunction.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpFunction ON kvpFunction.setId = UNHEX('2AD77C16BED711E9BF57129D27A4875A') AND kvpFunction.`key` = fFunction.`value`
LEFT OUTER JOIN `Fields` fContracted ON fContracted.FieldTypeid = UNHEX('71AEC5524E9011EABF57129D27A4875A') and fContracted.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fCopyrightOwner ON fCopyrightOwner.FieldTypeid = UNHEX('78930647444B11EABF57129D27A4875A') and fCopyrightOwner.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPerfRts ON fPerfRts.FieldTypeid = UNHEX('832D0F74420E11EABF57129D27A4875A') and fPerfRts.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fSortId ON fSortId.FieldTypeid = UNHEX('054B603B989611EB8886126CC98F7A19') and fSortId.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpPerfRts ON kvpPerfRts.setId = UNHEX('CCD0148D420F11EABF57129D27A4875A') AND kvpPerfRts.`key` = fPerfRts.`value`
LEFT OUTER JOIN `Fields` fPerformanceClass ON fPerformanceClass.FieldTypeid = UNHEX('926846FC6ACD11EAA41E121E89D0A793') and fPerformanceClass.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpPerformanceClass ON kvpPerformanceClass.setId = UNHEX('E6EFC2D9CE8C11E9BF57129D27A4875A') AND kvpPerformanceClass.`key` = fPerformanceClass.`value`
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('185EB80A420F11EABF57129D27A4875A')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_audio_contributor_table`;

INSERT IGNORE INTO `vfwx_audio_contributor_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`, `publishers`, `publishers_id`, `contributor`, `guild`, `guild_id`, `function`, `function_id`, `contracted`, `copyrightOwner`, `perfRts`, `perfRts_id`, `performanceClass`, `performanceClass_id`, `sortId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `publishers`, `publishers_id`, `contributor`, `guild`, `guild_id`, `function`, `function_id`, `contracted`, `copyrightOwner`, `perfRts`, `perfRts_id`, `performanceClass`, `performanceClass_id`, `sortId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_audio_contributor`;









DROP TABLE IF EXISTS `vfwx_audio_splits_table`;

CREATE TABLE IF NOT EXISTS `vfwx_audio_splits_table` (
	`DataObjectId` VARBINARY(16),
	`CollectionId` VARBINARY(16),
	`Collectionsilo` VARBINARY(16),
	`id` VARCHAR(128),  -- null
	`participantId` VARBINARY(16),
	`performanceClass` VARCHAR(128), -- 25
	`performanceClass_id` INT NULL,
	`publisher` VARCHAR(128), -- 25
	`publisher_id` INT NULL,
	`contributor` VARBINARY(16),
	`perf_rts` VARCHAR(128), -- 6
	`perf_rts_id` INT NULL, -- 6
	`wrt_share` VARCHAR(128), -- 1
	`percentOwn` VARCHAR(128), -- 5
	`percent_us_perf` VARCHAR(128), -- 5
	`percent_intl_perf` VARCHAR(128), -- 1
	`percent_coll_mech` VARCHAR(128), -- 5
	`percent_pay_mech` VARCHAR(128), -- 5
	`percent_int_pty` VARCHAR(128), -- 1
	`sortId` INT NULL,
	`CreatedBy` VARCHAR(128), 
	`Created` timestamp, 
	`ModifiedBy` VARCHAR(128), 
	`Modified` timestamp,
	PRIMARY KEY (`DataObjectId`)
);

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_audio_splits_table' and index_name = 'IDX_vfwx_audio_splits_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_audio_splits_table exists.''', 'CREATE INDEX `IDX_vfwx_audio_splits_table` ON `vfwx_audio_splits_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

CREATE OR REPLACE VIEW `vwf_audio_splits`
AS
SELECT *
FROM `vfwx_audio_splits_table`;

CREATE OR REPLACE VIEW `vwfx_audio_splits`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
fId.`value` as `id`,
DotNetToMySqlGuid(fParticipantId.`value`) as `participantId`,
fPerformanceClass.`value` as `performanceClass_id`,
kvpPerformanceClass.`value` as `performanceClass`,
fPublisher.`value` as `publisher_id`,
kvpPublisher.`value` as `publisher`,
DotNetToMySqlGuid(fContributor.`value`) as `contributor`,
fPerf_rts.`value` as `perf_rts_id`,
kvpPerf_rts.`value` as `perf_rts`,
fWrt_share.`value` as `wrt_share`,
fPercentOwn.`value` as `percentOwn`,
fPercent_us_perf.`value` as `percent_us_perf`,
fPercent_intl_perf.`value` as `percent_intl_perf`,
fPercent_coll_mech.`value` as `percent_coll_mech`,
fPercent_pay_mech.`value` as `percent_pay_mech`,
fPercent_int_pty.`value` as `percent_int_pty`,
fSortId.`value` as `sortId`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fId ON fId.FieldTypeid = UNHEX('E245F9C1706211EAA41E121E89D0A793') and fId.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fParticipantId ON fParticipantId.FieldTypeid = UNHEX('62A6B1364EA311EABF57129D27A4875A') and fParticipantId.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPerformanceClass ON fPerformanceClass.FieldTypeid = UNHEX('68B45C524EA311EABF57129D27A4875A') and fPerformanceClass.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpPerformanceClass ON kvpPerformanceClass.setId = UNHEX('2AD77C16BED711E9BF57129D27A4875A') AND kvpPerformanceClass.`key` = fPerformanceClass.`value`
LEFT OUTER JOIN `Fields` fPublisher ON fPublisher.FieldTypeid = UNHEX('BE773185535911EABF57129D27A4875A') and fPublisher.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpPublisher ON kvpPublisher.setId = UNHEX('96B09F06476611EABF57129D27A4875A') AND kvpPublisher.`key` = fPublisher.`value`
LEFT OUTER JOIN `Fields` fContributor ON fContributor.FieldTypeid = UNHEX('973E0F49536911EABF57129D27A4875A') and fContributor.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPerf_rts ON fPerf_rts.FieldTypeid = UNHEX('6EDE64184EA311EABF57129D27A4875A') and fPerf_rts.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpPerf_rts ON kvpPerf_rts.setId = UNHEX('CCD0148D420F11EABF57129D27A4875A') AND kvpPerf_rts.`key` = fPerf_rts.`value`
LEFT OUTER JOIN `Fields` fWrt_share ON fWrt_share.FieldTypeid = UNHEX('77ABBB2C4EA311EABF57129D27A4875A') and fWrt_share.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPercentOwn ON fPercentOwn.FieldTypeid = UNHEX('7E5C21FF4EA311EABF57129D27A4875A') and fPercentOwn.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPercent_us_perf ON fPercent_us_perf.FieldTypeid = UNHEX('8786EA7A4EA311EABF57129D27A4875A') and fPercent_us_perf.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPercent_intl_perf ON fPercent_intl_perf.FieldTypeid = UNHEX('8E63D32A4EA311EABF57129D27A4875A') and fPercent_intl_perf.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPercent_coll_mech ON fPercent_coll_mech.FieldTypeid = UNHEX('999604684EA311EABF57129D27A4875A') and fPercent_coll_mech.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPercent_pay_mech ON fPercent_pay_mech.FieldTypeid = UNHEX('A0B5732B4EA311EABF57129D27A4875A') and fPercent_pay_mech.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPercent_int_pty ON fPercent_int_pty.FieldTypeid = UNHEX('A81722404EA311EABF57129D27A4875A') and fPercent_int_pty.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fSortId ON fSortId.FieldTypeid = UNHEX('E4BE51CA964D11EB8886126CC98F7A19') and fSortId.DataObjectid = dataObjs.id
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('1DE1996F4E9911EABF57129D27A4875A')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_audio_splits_table`;

INSERT IGNORE INTO `vfwx_audio_splits_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`, `id`, `participantId`, `performanceClass`, `performanceClass_id`, `publisher`, `publisher_id`, `contributor`, `perf_rts`, `perf_rts_id`, `wrt_share`, `percentOwn`, `percent_us_perf`, `percent_intl_perf`, `percent_coll_mech`, `percent_pay_mech`, `percent_int_pty`, `sortId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `id`, `participantId`, `performanceClass`, `performanceClass_id`, `publisher`, `publisher_id`, `contributor`, `perf_rts`, `perf_rts_id`, `wrt_share`, `percentOwn`, `percent_us_perf`, `percent_intl_perf`, `percent_coll_mech`, `percent_pay_mech`, `percent_int_pty`, `sortId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_audio_splits`;




















DROP TABLE IF EXISTS `vfwx_beneficiary_table`;

CREATE TABLE IF NOT EXISTS `vfwx_beneficiary_table` (
    `DataObjectId` VARBINARY(16),
    `CollectionId` VARBINARY(16),
    `Collectionsilo` VARBINARY(16),
    
    `address` VARCHAR(128),
    `email` VARCHAR(128),
    `estateName` VARCHAR(128),
    `executor` VARCHAR(128),
    `id` VARCHAR(128),
    `phone` VARCHAR(128),
    `split` VARCHAR(128),
    `taxId` VARCHAR(128),
    `type` VARCHAR(128),
    
    `street1` VARCHAR(128),
    `street2` VARCHAR(128),
    `street3` VARCHAR(128),
    `city` VARCHAR(128),
    `state` VARCHAR(128),
    `zip` VARCHAR(128),
    `country` VARCHAR(128),
    
    `CreatedBy` VARCHAR(128), 
    `Created` timestamp, 
    `ModifiedBy` VARCHAR(128), 
    `Modified` timestamp,
    PRIMARY KEY (`DataObjectId`)
);

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_beneficiary_table' and index_name = 'IDX_vfwx_beneficiary_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_beneficiary_table exists.''', 'CREATE INDEX `IDX_vfwx_beneficiary_table` ON `vfwx_beneficiary_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

CREATE OR REPLACE VIEW `vwf_beneficiary`
AS
SELECT *
FROM `vfwx_beneficiary_table`;

CREATE OR REPLACE VIEW `vwfx_beneficiary`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
fAddress.`value` as `address`,
fEmail.`value` as `email`,
fEstateName.`value` as `estateName`,
fExecutor.`value` as `executor`,
fId.`value` as `id`,
fPhone.`value` as `phone`,
fSplit.`value` as `split`,
fTaxId.`value` as `taxId`,
fType.`value` as `type`,
fStreet1.`value` as `street1`,
fStreet2.`value` as `street2`,
fStreet3.`value` as `street3`,
fCity.`value` as `city`,
fState.`value` as `state`,
fZip.`value` as `zip`,
fCountry.`value` as `country`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fAddress ON fAddress.FieldTypeid = UNHEX('B3D336E6A84C11EBA705126CC98F7A19') and fAddress.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fEmail ON fEmail.FieldTypeid = UNHEX('FC6E016DA84C11EBA705126CC98F7A19') and fEmail.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fEstateName ON fEstateName.FieldTypeid = UNHEX('E8D88443B2B111EBA705126CC98F7A19') and fEstateName.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fExecutor ON fExecutor.FieldTypeid = UNHEX('40A6553CA84E11EBA705126CC98F7A19') and fExecutor.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fId ON fId.FieldTypeid = UNHEX('7FB55DF7A84C11EBA705126CC98F7A19') and fId.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPhone ON fPhone.FieldTypeid = UNHEX('E26CFEF3A84C11EBA705126CC98F7A19') and fPhone.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fSplit ON fSplit.FieldTypeid = UNHEX('8E8C981EA84D11EBA705126CC98F7A19') and fSplit.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fTaxId ON fTaxId.FieldTypeid = UNHEX('1992FDA2B2B111EBA705126CC98F7A19') and fTaxId.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fType ON fType.FieldTypeid = UNHEX('B9E234F0A84B11EBA705126CC98F7A19') and fType.DataObjectid = dataObjs.id

LEFT OUTER JOIN `Fields` fStreet1 ON fStreet1.FieldTypeid = UNHEX('075ED810B8C211EBA705126CC98F7A19') and fStreet1.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fStreet2 ON fStreet2.FieldTypeid = UNHEX('0BBB0976B8C211EBA705126CC98F7A19') and fStreet2.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fStreet3 ON fStreet3.FieldTypeid = UNHEX('251B1927CAB511EBA705126CC98F7A19') and fStreet3.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fCity ON fCity.FieldTypeid = UNHEX('0FB32BDDB8C211EBA705126CC98F7A19') and fCity.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fState ON fState.FieldTypeid = UNHEX('1331EF76B8C211EBA705126CC98F7A19') and fState.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fZip ON fZip.FieldTypeid = UNHEX('16A260D4B8C211EBA705126CC98F7A19') and fZip.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fCountry ON fCountry.FieldTypeid = UNHEX('1A37650DB8C211EBA705126CC98F7A19') and fCountry.DataObjectid = dataObjs.id
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('F58D9113A83E11EBA705126CC98F7A19')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_beneficiary_table`;


INSERT IGNORE INTO `vfwx_beneficiary_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`, `address`, `email`, `estateName`, `executor`, `id`, `phone`, `split`, `taxId`, `type`, `street1`, `street2`, `street3`, `city`, `state`, `zip`, `country`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `address`, `email`, `estateName`, `executor`, `id`, `phone`, `split`, `taxId`, `type`, `street1`, `street2`, `street3`, `city`, `state`, `zip`, `country`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_beneficiary`;

















DROP TABLE IF EXISTS `vfwx_contract_table`;

CREATE TABLE IF NOT EXISTS `vfwx_contract_table` (
	`DataObjectId` VARBINARY(16),
	`CollectionId` VARBINARY(16),
	`Collectionsilo` VARBINARY(16),
	`function_id` INT NULL, -- 25
	`function` VARCHAR(128), -- 25
	`guild_id` INT NULL,  -- 8
	`guild` VARCHAR(128),  -- 8
	`id` VARCHAR(128),  -- 5
	`noOfSegments` VARCHAR(128), -- NULL
	`paycode_id` INT NULL, -- 29
    `paycode` VARCHAR(128), -- 29
	`rate_id` INT NULL, -- 29
	`rate` VARCHAR(128), -- 29
	`publisher_id` INT NULL, -- 29
	`publisher` VARCHAR(128), -- 29
	`season` INT, -- 2
	`series` VARBINARY(16),
    `temp` VARCHAR(128),
    `type` VARCHAR(128),
    `nonResidual` VARCHAR(5),
    `isWgaWriter` VARCHAR(5),
    `CreatedBy` VARCHAR(128), 
	`Created` timestamp, 
	`ModifiedBy` VARCHAR(128), 
	`Modified` timestamp,
	PRIMARY KEY (`DataObjectId`)
);

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_contract_table' and index_name = 'IDX_vfwx_contract_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_contract_table exists.''', 'CREATE INDEX `IDX_vfwx_contract_table` ON `vfwx_contract_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo`, `season`, `series` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

CREATE OR REPLACE VIEW `vwf_contract`
AS
SELECT *
FROM `vfwx_contract_table`;

CREATE OR REPLACE VIEW `vwfx_contract`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
fFunction.`value` as `function_id`,
kvpFunction.`value` as `function`,
fGuild.`value` as `guild_id`,
kvpGuild.`value` as `guild`,
fId.`value` as `id`,
fNoOfSegments.`value` as `noOfSegments`,
fPaycode.`value` as `paycode_id`,
kvpPaycode.`value` as `paycode`,
fRate.`value` as `rate_id`,
kvpRate.`value` as `rate`,
fPublisher.`value` as `publisher_id`,
kvpPublisher.`value` as `publisher`,
fSeason.`value` as `season`,
DotNetToMySqlGuid(fSeries.`value`) as `series`,
fTemp.`value` as `temp`,
fType.`value` as `type`,
fNonResidual.`value` as `nonResidual`,
fIsWgaWriter.`value` as `isWgaWriter`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fFunction ON fFunction.FieldTypeid = UNHEX('9B5624EBBAE411E9BF57129D27A4875A') and fFunction.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpFunction ON kvpFunction.setId = UNHEX('2AD77C16BED711E9BF57129D27A4875A') AND kvpFunction.`key` = fFunction.`value`
LEFT OUTER JOIN `Fields` fGuild ON fGuild.FieldTypeid = UNHEX('88AE528EBAE411E9BF57129D27A4875A') and fGuild.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpGuild ON kvpGuild.setId = UNHEX('A0E79E61BAC511E9BF57129D27A4875A') AND kvpGuild.`key` = fGuild.`value`
LEFT OUTER JOIN `Fields` fId ON fId.FieldTypeid = UNHEX('7F3CD79DBAE411E9BF57129D27A4875A') and fId.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fNoOfSegments ON fNoOfSegments.FieldTypeid = UNHEX('A6B5A286BAE411E9BF57129D27A4875A') and fNoOfSegments.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPlatform ON fPlatform.FieldTypeid = UNHEX('97D97293BAE411E9BF57129D27A4875A') and fPlatform.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fRate ON fRate.FieldTypeid = UNHEX('A21B39DEBAE411E9BF57129D27A4875A') and fRate.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpRate ON kvpRate.setId = UNHEX('141C1B4ABED811E9BF57129D27A4875A') AND kvpRate.`key` = fRate.`value`
LEFT OUTER JOIN `Fields` fPublisher ON fPublisher.FieldTypeid = UNHEX('FBFBA8C9476011EABF57129D27A4875A') and fPublisher.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpPublisher ON kvpPublisher.setId = UNHEX('96B09F06476611EABF57129D27A4875A') AND kvpPublisher.`key` = fPublisher.`value`
LEFT OUTER JOIN `Fields` fSeason ON fSeason.FieldTypeid = UNHEX('941DCF6DBAE411E9BF57129D27A4875A') and fSeason.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fSeries ON fSeries.FieldTypeid = UNHEX('8D1D77A2BAE411E9BF57129D27A4875A') and fSeries.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fTemp ON fTemp.FieldTypeid = UNHEX('F4113EF5DD5B11E9BF57129D27A4875A') and fTemp.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fType ON fType.FieldTypeid = UNHEX('D5C91F83476211EABF57129D27A4875A') and fType.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPaycode ON fPaycode.FieldTypeid = UNHEX('B07AD004AA3ACBDAF35B50270AF39C46') and fPaycode.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpPaycode ON kvpPaycode.setId = UNHEX('9B002D233F5283C690B8C9749EF5D336') AND kvpPaycode.`key` = fPaycode.`value`
LEFT OUTER JOIN `Fields` fNonResidual ON fNonResidual.FieldTypeid = UNHEX('824B93C3398E90811B349B99D75EBCCA') and fNonResidual.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fIsWgaWriter ON fIsWgaWriter.FieldTypeid = UNHEX('D63090167BE8CC3A9B867ACE9999E014') and fIsWgaWriter.DataObjectid = dataObjs.id
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('57952E34BAE411E9BF57129D27A4875A')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL)
AND dataObjs.CollectionId IS NOT NULL;

TRUNCATE TABLE `vfwx_contract_table`;

INSERT IGNORE INTO `vfwx_contract_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`, `function_id`, `function`, `guild_id`, `guild`, `id`, `noOfSegments`, `paycode_id`, `paycode`, `rate_id`, `rate`, `publisher_id`, `publisher`, `season`, `series`, `temp`, `type`, `nonResidual`, `isWgaWriter`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `function_id`, `function`, `guild_id`, `guild`, `id`, `noOfSegments`, `paycode_id`, `paycode`, `rate_id`, `rate`, `publisher_id`, `publisher`, `season`, `series`, `temp`, `type`, `nonResidual`, `isWgaWriter`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_contract`;








DROP TABLE IF EXISTS `vfwx_distribution_table`;

CREATE TABLE IF NOT EXISTS `vfwx_distribution_table` (
	`DataObjectId` VARBINARY(16),
	`CollectionId` VARBINARY(16),
	`Collectionsilo` VARBINARY(16),
	`DistributionID` VARCHAR(16),  -- (8 digit numeric autonumber, zerofill, lets preseed with 0510000)
	`InternalOrderID` VARCHAR(128), -- (optional)
	`DistributionTitle` VARCHAR(256), -- (VARCHAR, optional, likely used for digital distribution)
	`OrderDate` VARCHAR(10), -- (date record is created)
	`DistributionDate` VARCHAR(10), -- - Date the DistributionStatus is set to Distribution Complete
	`DistributionType_id` INT, -- - Episode, Asset Package, Sequenced Collection (HV+Inter.), Marketing
	`DistributionType` VARCHAR(128), -- - Episode, Asset Package, Sequenced Collection (HV+Inter.), Marketing
	`DistributionStatus_id` INT, -- - Enum, default to New Order - New Order - Order in Process - Version Complete - Locked for Distribution - Distribution Complete - Canceled
	`DistributionStatus` VARCHAR(128), -- - Enum, default to New Order - New Order - Order in Process - Version Complete - Locked for Distribution - Distribution Complete - Canceled
	`Platform` VARBINARY(16), -- - ID/Name of platform (prefer to use ID, in case platform names change)
    `DistributorID` VARCHAR(8),
	`Distributor` VARCHAR(128),
	`Series` VARCHAR(128), -- - Name or ID
	`Season` INT NULL, -- - Season number (4 digit numeric)
	`EpisodeNumber` INT NULL, -- (for episode type only)
	`ExternalEpisode` VARCHAR(1024), -- (varchar for use when platform has diff episode numbers or IDs)
	`SAMID` VARCHAR(15), -- - Only applies to DistributionType = episode (built from form input)
	`FirstAirOrPublishDate` VARCHAR(10), -- - when episode or order will be aired for first time, in cases of YouTube or digital distribution, this would be same as the DistributionDate. Not required.
	`DistributionEndDate` VARCHAR(10), -- - (optional, if distribution has a finite end date)
	`DistributionNotes` VARCHAR(2048), -- - open text
	`CreatedBy` VARCHAR(128),  
	`Created` timestamp, 
	`ModifiedBy` VARCHAR(128), 
	`Modified` timestamp,
	PRIMARY KEY (`DataObjectId`)
);

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_distribution_table' and index_name = 'IDX_vfwx_distribution_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_distribution_table exists.''', 'CREATE INDEX `IDX_vfwx_distribution_table` ON `vfwx_distribution_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

CREATE OR REPLACE VIEW `vwf_distribution`
AS
SELECT *
FROM `vfwx_distribution_table`;

CREATE OR REPLACE  VIEW `vwfx_distribution`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
fDistributionID.`value` as `distributionID`,
fInternalOrderID.`value` as `internalOrderID`,
CASE
    WHEN fDistributionType.`value` = '2' THEN fPackageTitle.`value`
    ELSE fEpisodeTitle.`value`
END AS `distributionTitle`,
fOrderDate.`value` as `orderDate`,
fDistributionDate.`value` as `distributionDate`,
fDistributionType.`value` as `distributionType_id`,
kvpDistributionType.`value` as `distributionType`,
fDistributionStatus.`value` as `distributionStatus_id`,
kvpDistributionStatus.`value` as `distributionStatus`,
fPlatform.`value` as `platform`,
fDistributorId.`value` as `DistributorID`,
fDistributorName.`value` as `Distributor`,
fSeriesName.`value` as `series`,
fSeason.`value` as `season`,
fEpisodeNumber.`value` as `episodeNumber`,
fExternalEpisode.`value` as `externalEpisode`,
fSAMID.`value` as `SAMID`,
fFirstAirOrPublishDate.`value` as `firstAirOrPublishDate`,
fDistributionEndDate.`value` as `distributionEndDate`,
fDistributionNotes.`value` as `distributionNotes`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fDistributionID ON fDistributionID.FieldTypeid = UNHEX('C091C814315918438E9794840C59226A') and fDistributionID.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fInternalOrderID ON fInternalOrderID.FieldTypeid = UNHEX('14987ACDDD25684D90244B622148C14C') and fInternalOrderID.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPackageTitle ON fPackageTitle.FieldTypeid = UNHEX('DFFB1E5EF7A311EAA41E121E89D0A793') and fPackageTitle.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fOrderDate ON fOrderDate.FieldTypeid = UNHEX('BD83EDF4BCF6B04180CD42C8B6F2A7E1') and fOrderDate.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fDistributionDate ON fDistributionDate.FieldTypeid = UNHEX('8AC5CE4A6F3CDA46961D193FCEA1B0CB') and fDistributionDate.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fDistributionType ON fDistributionType.FieldTypeid = UNHEX('44973584A650834EB1468072E7B22C2B') and fDistributionType.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpDistributionType ON kvpDistributionType.setId = UNHEX('9A6322AFD346AA4481BD448FE08FD27D') AND kvpDistributionType.`key` = fDistributionType.`value`
LEFT OUTER JOIN `Fields` fDistributionStatus ON fDistributionStatus.FieldTypeid = UNHEX('82C0BC5C2B545C4E842673D13A8D926E') and fDistributionStatus.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpDistributionStatus ON kvpDistributionStatus.setId = UNHEX('459F0C39BA26E144AE3D46234781BABE') AND kvpDistributionStatus.`key` = fDistributionStatus.`value`
LEFT OUTER JOIN `Fields` fPlatform ON fPlatform.FieldTypeid = UNHEX('3A2788FEBF4DBF42B9C76E9C1D637E1F') and fPlatform.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fDistributor ON fDistributor.FieldTypeid = UNHEX('1A5F6742FE4B2B4C81BF71E6DA94D9B2') and fDistributor.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fDistributorId ON fDistributor.`value` = fDistributorId.DotNetDataObjectid AND fDistributorId.FieldTypeid = UNHEX('50D3106DD24F324183B771652E06C4E4')
LEFT OUTER JOIN `Fields` fDistributorName ON fDistributor.`value` = fDistributorName.DotNetDataObjectid AND fDistributorName.FieldTypeid = UNHEX('25C8067EC5BAD540969E1649BA3EF2D1')
LEFT OUTER JOIN `Fields` fSeries ON fSeries.FieldTypeid = UNHEX('D6B98A6AEC250F4AB2168772F9E2678C') and fSeries.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fSeriesName ON fSeriesName.FieldTypeid = UNHEX('3E2C0B70CA7A11E9BF57129D27A4875A') and fSeriesName.DotNetDataObjectid = fSeries.`value`
LEFT OUTER JOIN `Fields` fSeason ON fSeason.FieldTypeid = UNHEX('DF575DBB6EEB4147911547F9DAF295AA') and fSeason.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fEpisodeNumber ON fEpisodeNumber.FieldTypeid = UNHEX('D88E5E77459B72479B15296DAFAB7477') and fEpisodeNumber.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fExternalEpisode ON fExternalEpisode.FieldTypeid = UNHEX('F247BB3CD4BA104F93F87039E0FB2858') and fExternalEpisode.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fSAMID ON fSAMID.FieldTypeid = UNHEX('943424B3FDAA0C43A0CACFEBE199325F') and fSAMID.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fFirstAirOrPublishDate ON fFirstAirOrPublishDate.FieldTypeid = UNHEX('66BAD7F928A0A6488164442009AC2677') and fFirstAirOrPublishDate.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fDistributionEndDate ON fDistributionEndDate.FieldTypeid = UNHEX('7AD01673D28BC94DB5F2125D032A0672') and fDistributionEndDate.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fDistributionNotes ON fDistributionNotes.FieldTypeid = UNHEX('24242F15B7E8F44E82647F031A9D5B98') and fDistributionNotes.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fVersionId ON fVersionId.FieldTypeid = UNHEX('9D7E4186AD383848AAC3175F316D0FD3') and fVersionId.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fEpisodeDistribution ON fEpisodeDistribution.FieldTypeid = UNHEX('DFC2C96FD4B97F49B1864692618D462B') and fEpisodeDistribution.`value` = dataObjs.collection
LEFT OUTER JOIN `Fields` fEpisodeTitle ON fEpisodeTitle.FieldTypeid = UNHEX('5897CD1A4B6E994185F5CC578F6AA700') and fEpisodeTitle.DataObjectid = fEpisodeDistribution.DataObjectid
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('0DB1A08D3B25F8448A18796C84F6638C')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_distribution_table`;

INSERT IGNORE INTO `vfwx_distribution_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`, `DistributionID`, `InternalOrderID`, `DistributionTitle`, `OrderDate`, `DistributionDate`, `DistributionType_id`, `DistributionType`, `DistributionStatus_id`, `DistributionStatus`, `Platform`, `DistributorID`, `Distributor`, `Series`, `Season`, `EpisodeNumber`, `ExternalEpisode`, `SAMID`, `FirstAirOrPublishDate`, `DistributionEndDate`, `DistributionNotes`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `DistributionID`, `InternalOrderID`, `DistributionTitle`, `OrderDate`, `DistributionDate`, `DistributionType_id`, `DistributionType`, `DistributionStatus_id`, `DistributionStatus`, `Platform`, `DistributorID`, `Distributor`, `Series`, `Season`, `EpisodeNumber`, `ExternalEpisode`, `SAMID`, `FirstAirOrPublishDate`, `DistributionEndDate`, `DistributionNotes`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_distribution`;













DROP TABLE IF EXISTS `vfwx_distributor_table`;

CREATE TABLE IF NOT EXISTS `vfwx_distributor_table` (
	`DataObjectId` VARBINARY(16),
	`CollectionId` VARBINARY(16),
	`Collectionsilo` VARBINARY(16),
	`DistributorID` INT, -- (3 digit numeric, zerofill code starting with 001, may be assigned by admin)
	`DistributorName` VARBINARY(256),
	`DistributionPlatformID` VARBINARY(16), -- (PlatformID from platforms CV object)
	`ContentTemplateID` VARBINARY(16), -- (future use for bumpers, credits)
	`TechRequirements` VARCHAR(2048), -- (notes)
	`CreatedBy` VARCHAR(128),  
	`Created` timestamp, 
	`ModifiedBy` VARCHAR(128), 
	`Modified` timestamp,
	PRIMARY KEY (`DataObjectId`)
);

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_distributor_table' and index_name = 'IDX_vfwx_distributor_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_distributor_table exists.''', 'CREATE INDEX `IDX_vfwx_distributor_table` ON `vfwx_distributor_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

CREATE OR REPLACE VIEW `vwf_distributor`
AS
SELECT *
FROM `vfwx_distributor_table`;

CREATE OR REPLACE  VIEW `vwfx_distributor`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
fDistributorID.`value` as `DistributorID`,
fDistributorName.`value` as `DistributorName`,
fDistributionPlatformID.`value` as `DistributionPlatformID`,
fContentTemplateID.`value` as `ContentTemplateID`,
fTechRequirements.`value` as `TechRequirements`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fDistributorID ON fDistributorID.FieldTypeid = UNHEX('50D3106DD24F324183B771652E06C4E4') and fDistributorID.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fDistributorName ON fDistributorName.FieldTypeid = UNHEX('25C8067EC5BAD540969E1649BA3EF2D1') and fDistributorName.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fDistributionPlatformID ON fDistributionPlatformID.FieldTypeid = UNHEX('432DA7822C33024B94AB90A910CAE1EA') and fDistributionPlatformID.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fContentTemplateID ON fContentTemplateID.FieldTypeid = UNHEX('C6C66B85C4269B4CB848CC6847760788') and fContentTemplateID.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fTechRequirements ON fTechRequirements.FieldTypeid = UNHEX('17C5C71D8B88E742A5042BA215AE002E') and fTechRequirements.DataObjectid = dataObjs.id
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('CEE54CC0003BE3439794F15266919314')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_distributor_table`;

INSERT IGNORE INTO `vfwx_distributor_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`, `DistributorID`, `DistributorName`, `DistributionPlatformID`, `ContentTemplateID`, `TechRequirements`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `DistributorID`, `DistributorName`, `DistributionPlatformID`, `ContentTemplateID`, `TechRequirements`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_distributor`;














DROP TABLE IF EXISTS `vfwx_episodes_table`;

CREATE TABLE IF NOT EXISTS `vfwx_episodes_table` (
	`DataObjectId` VARBINARY(16),
	`CollectionId` VARBINARY(16),
	`Collectionsilo` VARBINARY(16),
	`collectionType` VARCHAR(128), -- 7
	`collectionType_id` INT NULL, -- 7
	`distribution` VARCHAR(128), -- NULL
	`id` VARCHAR(128), -- 15
	`keywords` VARCHAR(1024), -- 218
	`language` VARCHAR(128), -- 8
	`language_id` VARCHAR(128), -- 8
	`notes` VARCHAR(1024), -- 247
	`numberOfSegments` VARCHAR(128), -- 4
	`prodStatus` VARCHAR(128), -- 6
	`prodStatus_id` INT NULL, -- 6
	`productionType` VARCHAR(128), -- 30
	`productionType_id` INT NULL, -- 30
	`rundown_silo` VARBINARY(16),
	`rundown_id` VARBINARY(16),
	`season` INT, -- 2
	`series` VARBINARY(16), 
	`showNumber` VARCHAR(128), -- 4
	`summary` VARCHAR(4096), -- 1992
	`synopsis` VARCHAR(4096), -- 1425
	`theme` VARCHAR(128), -- NULL
	`theme_id` INT NULL, -- NULL
	`title` VARCHAR(1024), -- 79
	`totalElapsedTime` VARCHAR(128), -- 8
    `versions_silo` VARBINARY(16),
    `versions_id` VARBINARY(16),
    `distributions_silo` VARBINARY(16),
    `distributions_id` VARBINARY(16),
	`episodeCollectionId` VARBINARY(16),
    `isCanonical` VARCHAR(10),
	`CreatedBy` VARCHAR(128), 
	`Created` timestamp, 
	`ModifiedBy` VARCHAR(128), 
	`Modified` timestamp,
	PRIMARY KEY (`DataObjectId`)
);

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_episodes_table' and index_name = 'IDX_vfwx_episodes_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_episodes_table exists.''', 'CREATE INDEX `IDX_vfwx_episodes_table` ON `vfwx_episodes_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo`, `rundown_silo`, `rundown_id`, `season`, `series` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;



CREATE OR REPLACE VIEW `vwf_episodes`
AS
SELECT *
FROM `vfwx_episodes_table`;

CREATE OR REPLACE VIEW `vwfx_episodes`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
fCollectionType.`value` as `collectionType_id`,
kvpCollectionType.`value` as `collectionType`,
fDistribution.`value` as `distribution`,
fId.`value` as `id`,
fKeywords.`value` as `keywords`,
fLanguage.`value` as `language_id`,
kvpLanguage.`pathLabel` as `language`,
fNotes.`value` as `notes`,
fNumberOfSegments.`value` as `numberOfSegments`,
fProdStatus.`value` as `prodStatus_id`,
kvpProdStatus.`value` as `prodStatus`,
fProductionType.`value` as `productionType_id`,
kvpProductionType.`value` as `productionType`,
UNHEX(CONCAT(      
              SUBSTRING(REPLACE(LEFT(fRundown.`value`, 36), '-', ''), 7, 2),
              SUBSTRING(REPLACE(LEFT(fRundown.`value`, 36), '-', ''), 5, 2),
              SUBSTRING(REPLACE(LEFT(fRundown.`value`, 36), '-', ''), 3, 2),
              SUBSTRING(REPLACE(LEFT(fRundown.`value`, 36), '-', ''), 1, 2),
              SUBSTRING(REPLACE(LEFT(fRundown.`value`, 36), '-', ''), 11, 2),
              SUBSTRING(REPLACE(LEFT(fRundown.`value`, 36), '-', ''), 9, 2),
              SUBSTRING(REPLACE(LEFT(fRundown.`value`, 36), '-', ''), 15, 2),
              SUBSTRING(REPLACE(LEFT(fRundown.`value`, 36), '-', ''), 13, 2),
              SUBSTRING(REPLACE(LEFT(fRundown.`value`, 36), '-', ''), 17, 17)
       )) as `rundown_silo`,
UNHEX(CONCAT(      
              SUBSTRING(REPLACE(RIGHT(fRundown.`value`, 36), '-', ''), 7, 2),
              SUBSTRING(REPLACE(RIGHT(fRundown.`value`, 36), '-', ''), 5, 2),
              SUBSTRING(REPLACE(RIGHT(fRundown.`value`, 36), '-', ''), 3, 2),
              SUBSTRING(REPLACE(RIGHT(fRundown.`value`, 36), '-', ''), 1, 2),
              SUBSTRING(REPLACE(RIGHT(fRundown.`value`, 36), '-', ''), 11, 2),
              SUBSTRING(REPLACE(RIGHT(fRundown.`value`, 36), '-', ''), 9, 2),
              SUBSTRING(REPLACE(RIGHT(fRundown.`value`, 36), '-', ''), 15, 2),
              SUBSTRING(REPLACE(RIGHT(fRundown.`value`, 36), '-', ''), 13, 2),
              SUBSTRING(REPLACE(RIGHT(fRundown.`value`, 36), '-', ''), 17, 17)
       )) as `rundown_id`,
fSeason.`value` as `season`,
DotNetToMySqlGuid(fSeries.`value`) as `series`,
fShowNumber.`value` as `showNumber`,
fSummary.`value` as `summary`,
fSynopsis.`value` as `synopsis`,
fTheme.`value` as `theme_id`,
kvpTheme.`value` as `theme`,
fTitle.`value` as `title`,
fTotalElapsedTime.`value` as `totalElapsedTime`,
UNHEX(CONCAT(      
              SUBSTRING(REPLACE(LEFT(fVersions.`value`, 36), '-', ''), 7, 2),
              SUBSTRING(REPLACE(LEFT(fVersions.`value`, 36), '-', ''), 5, 2),
              SUBSTRING(REPLACE(LEFT(fVersions.`value`, 36), '-', ''), 3, 2),
              SUBSTRING(REPLACE(LEFT(fVersions.`value`, 36), '-', ''), 1, 2),
              SUBSTRING(REPLACE(LEFT(fVersions.`value`, 36), '-', ''), 11, 2),
              SUBSTRING(REPLACE(LEFT(fVersions.`value`, 36), '-', ''), 9, 2),
              SUBSTRING(REPLACE(LEFT(fVersions.`value`, 36), '-', ''), 15, 2),
              SUBSTRING(REPLACE(LEFT(fVersions.`value`, 36), '-', ''), 13, 2),
              SUBSTRING(REPLACE(LEFT(fVersions.`value`, 36), '-', ''), 17, 17)
       )) as `versions_silo`,
UNHEX(CONCAT(      
              SUBSTRING(REPLACE(RIGHT(fVersions.`value`, 36), '-', ''), 7, 2),
              SUBSTRING(REPLACE(RIGHT(fVersions.`value`, 36), '-', ''), 5, 2),
              SUBSTRING(REPLACE(RIGHT(fVersions.`value`, 36), '-', ''), 3, 2),
              SUBSTRING(REPLACE(RIGHT(fVersions.`value`, 36), '-', ''), 1, 2),
              SUBSTRING(REPLACE(RIGHT(fVersions.`value`, 36), '-', ''), 11, 2),
              SUBSTRING(REPLACE(RIGHT(fVersions.`value`, 36), '-', ''), 9, 2),
              SUBSTRING(REPLACE(RIGHT(fVersions.`value`, 36), '-', ''), 15, 2),
              SUBSTRING(REPLACE(RIGHT(fVersions.`value`, 36), '-', ''), 13, 2),
              SUBSTRING(REPLACE(RIGHT(fVersions.`value`, 36), '-', ''), 17, 17)
       )) as `versions_id`,
UNHEX(CONCAT(      
              SUBSTRING(REPLACE(LEFT(fDistributions.`value`, 36), '-', ''), 7, 2),
              SUBSTRING(REPLACE(LEFT(fDistributions.`value`, 36), '-', ''), 5, 2),
              SUBSTRING(REPLACE(LEFT(fDistributions.`value`, 36), '-', ''), 3, 2),
              SUBSTRING(REPLACE(LEFT(fDistributions.`value`, 36), '-', ''), 1, 2),
              SUBSTRING(REPLACE(LEFT(fDistributions.`value`, 36), '-', ''), 11, 2),
              SUBSTRING(REPLACE(LEFT(fDistributions.`value`, 36), '-', ''), 9, 2),
              SUBSTRING(REPLACE(LEFT(fDistributions.`value`, 36), '-', ''), 15, 2),
              SUBSTRING(REPLACE(LEFT(fDistributions.`value`, 36), '-', ''), 13, 2),
              SUBSTRING(REPLACE(LEFT(fDistributions.`value`, 36), '-', ''), 17, 17)
       )) as `distributions_silo`,
UNHEX(CONCAT(      
              SUBSTRING(REPLACE(RIGHT(fDistributions.`value`, 36), '-', ''), 7, 2),
              SUBSTRING(REPLACE(RIGHT(fDistributions.`value`, 36), '-', ''), 5, 2),
              SUBSTRING(REPLACE(RIGHT(fDistributions.`value`, 36), '-', ''), 3, 2),
              SUBSTRING(REPLACE(RIGHT(fDistributions.`value`, 36), '-', ''), 1, 2),
              SUBSTRING(REPLACE(RIGHT(fDistributions.`value`, 36), '-', ''), 11, 2),
              SUBSTRING(REPLACE(RIGHT(fDistributions.`value`, 36), '-', ''), 9, 2),
              SUBSTRING(REPLACE(RIGHT(fDistributions.`value`, 36), '-', ''), 15, 2),
              SUBSTRING(REPLACE(RIGHT(fDistributions.`value`, 36), '-', ''), 13, 2),
              SUBSTRING(REPLACE(RIGHT(fDistributions.`value`, 36), '-', ''), 17, 17)
       )) as `distributions_id`,
fEpisodeCollectionId.`value` as `episodeCollectionId`,
fIsCanonical.`value` as `isCanonical`,
fVideoId.`value` as `videoId`,
fEditedFlag.`value` as `editedFlag`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fCollectionType ON fCollectionType.FieldTypeid = UNHEX('18210A9C57D31A4D9D07849337B9608B') and fCollectionType.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpCollectionType ON kvpCollectionType.setId = UNHEX('C5354FB82C6F16438612C528AE736B6A') AND kvpCollectionType.`key` = fCollectionType.`value`
LEFT OUTER JOIN `Fields` fDistribution ON fDistribution.FieldTypeid = UNHEX('2B00827B1C93FD42AEEB654A34DB7F15') and fDistribution.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fId ON fId.FieldTypeid = UNHEX('94351C1B99E40445B6C6B6CC5EF3B334') and fId.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fKeywords ON fKeywords.FieldTypeid = UNHEX('ABAB78CB65E65E4BADB5F7500D5B6E0A') and fKeywords.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fLanguage ON fLanguage.FieldTypeid = UNHEX('D254E088DFCBB1BBDEC518B1CF39AE07') and fLanguage.DataObjectid = dataObjs.id
LEFT OUTER JOIN `vw_KeyValuePairPath` kvpLanguage ON kvpLanguage.setId = UNHEX('F06D76BF8A364373B82397AC738E68AD') AND kvpLanguage.`key` = IF( fLanguage.`value` REGEXP '^[0-9]+', CAST( SUBSTRING_INDEX( fLanguage.`value`, '|', 1 ) AS UNSIGNED ), NULL )
LEFT OUTER JOIN `Fields` fNotes ON fNotes.FieldTypeid = UNHEX('86364285116ED14EAD8E0012D4DB3412') and fNotes.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fNumberOfSegments ON fNumberOfSegments.FieldTypeid = UNHEX('61C0200F4E002B4AB274A75171371BFB') and fNumberOfSegments.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fProdStatus ON fProdStatus.FieldTypeid = UNHEX('832E7352FE10744A9ADBAE6C36E88D45') and fProdStatus.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpProdStatus ON kvpProdStatus.setId = UNHEX('44CBA34674F937468035A2CC6F3AA11E') AND kvpProdStatus.`key` = fProdStatus.`value`
LEFT OUTER JOIN `Fields` fProductionType ON fProductionType.FieldTypeid = UNHEX('D4A918B40458734F962670A5894D913B') and fProductionType.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpProductionType ON kvpProductionType.setId = UNHEX('46AAA7D49F21F8498BD6A0D09A0A90F4') AND kvpProductionType.`key` = fProductionType.`value`
LEFT OUTER JOIN `Fields` fRundown ON fRundown.FieldTypeid = UNHEX('8BD8E0B0BDE33A4EA2864280C3A4CD79') and fRundown.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fSeason ON fSeason.FieldTypeid = UNHEX('742ADEB365019148B0011A5FBB708632') and fSeason.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fSeries ON fSeries.FieldTypeid = UNHEX('055FAF03F762FD4BA0887CE22AA114FA') and fSeries.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fShowNumber ON fShowNumber.FieldTypeid = UNHEX('25472CF3ED64B94EA7B16F6CB5098DEB') and fShowNumber.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fSummary ON fSummary.FieldTypeid = UNHEX('5B3835AA0D826B4F939F68323B48DBC8') and fSummary.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fSynopsis ON fSynopsis.FieldTypeid = UNHEX('1F19E4A24AC6084485F2545B518450B0') and fSynopsis.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fTheme ON fTheme.FieldTypeid = UNHEX('D30D5CAADBA5D7438445576DFAF84D28') and fTheme.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpTheme ON kvpTheme.setId = UNHEX('8609AE950FD55F4B9F435E82E272A6FE') AND kvpTheme.`key` = fTheme.`value`
LEFT OUTER JOIN `Fields` fTitle ON fTitle.FieldTypeid = UNHEX('5897CD1A4B6E994185F5CC578F6AA700') and fTitle.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fTotalElapsedTime ON fTotalElapsedTime.FieldTypeid = UNHEX('4BCB2729150D5F47B6C7E44E2FCB8D45') and fTotalElapsedTime.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fVersions ON fVersions.FieldTypeid = UNHEX('C691F2EC93BFB5429891DEED0C27A560') and fVersions.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fDistributions ON fDistributions.FieldTypeid = UNHEX('DFC2C96FD4B97F49B1864692618D462B') and fDistributions.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fEpisodeCollectionId ON fEpisodeCollectionId.FieldTypeid = UNHEX('139148BD1BA60040A365711F9E2A4CDA') and fEpisodeCollectionId.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fIsCanonical ON fIsCanonical.FieldTypeid = UNHEX('91EE1008193F11EBA41E121E89D0A793') and fIsCanonical.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fVideoId ON fVideoId.FieldTypeid = UNHEX('1E72DB29F4038F4CE3AD3A461BD132D6') and fVideoId.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fEditedFlag ON fEditedFlag.FieldTypeid = UNHEX('2FB4746D3040B6B832EDE98581F70184') and fEditedFlag.DataObjectid = dataObjs.id
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('58B0A30750EF1748859904A1BE5F0563')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_episodes_table`;

INSERT IGNORE INTO `vfwx_episodes_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`,`collectionType`, `collectionType_id`, `distribution`, `id`, `keywords`, `language`, `language_id`, `notes`, `numberOfSegments`, `prodStatus`, `prodStatus_id`, `productionType`, `productionType_id`, `rundown_silo`, `rundown_id`, `season`, `series`, `showNumber`, `summary`, `synopsis`, `theme`, `theme_id`, `title`, `totalElapsedTime`, `versions_silo`, `versions_id`, `distributions_silo`, `distributions_id`, `episodeCollectionId`, `isCanonical`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`,`collectionType`, `collectionType_id`, `distribution`, `id`, `keywords`, `language`, `language_id`, `notes`, `numberOfSegments`, `prodStatus`, `prodStatus_id`, `productionType`, `productionType_id`, `rundown_silo`, `rundown_id`, `season`, `series`, `showNumber`, `summary`, `synopsis`, `theme`, `theme_id`, `title`, `totalElapsedTime`, `versions_silo`, `versions_id`, `distributions_silo`, `distributions_id`, `episodeCollectionId`, `isCanonical`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_episodes`;






    





DROP TABLE IF EXISTS `vfwx_goals_table`;

CREATE TABLE IF NOT EXISTS `vfwx_goals_table` (
	`DataObjectId` VARBINARY(16),
	`CollectionId` VARBINARY(16),
	`Collectionsilo` VARBINARY(16),
	`secondaryGoals` VARCHAR(1024), -- NULL
	`secondaryGoals_ids` VARCHAR(1024), -- NULL
	`goals` VARCHAR(1024), -- 295
	`goals_ids` VARCHAR(1024), -- 295
	`CreatedBy` VARCHAR(128), 
	`Created` timestamp, 
	`ModifiedBy` VARCHAR(128), 
	`Modified` timestamp,
	PRIMARY KEY (`DataObjectId`)
);


set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_goals_table' and index_name = 'IDX_vfwx_goals_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_goals_table exists.''', 'CREATE INDEX `IDX_vfwx_goals_table` ON `vfwx_goals_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;


CREATE OR REPLACE VIEW `vwf_goals`
AS
SELECT *
FROM `vfwx_goals_table`;

CREATE OR REPLACE VIEW `vwfx_goals`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
GetGoalNames(fSecondaryGoals.`value`) as `secondaryGoals`,
fSecondaryGoals.`value` as `secondaryGoals_ids`,
GetGoalNames(fGoals.`value`) as `goals`,
fGoals.`value` as `goals_ids`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fSecondaryGoals ON fSecondaryGoals.FieldTypeid = UNHEX('580FF222CF1BFE4D9EF3413417A53589') and fSecondaryGoals.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fGoals ON fGoals.FieldTypeid = UNHEX('885FD55A6B27DA408CFADC61505431BE') and fGoals.DataObjectid = dataObjs.id
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('1F6D88567E3DF24FB9C8A031DB41D33A')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_goals_table`;

INSERT IGNORE INTO `vfwx_goals_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`, `secondaryGoals`, `secondaryGoals_ids`, `goals`, `goals_ids`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `secondaryGoals`, `secondaryGoals_ids`, `goals`, `goals_ids`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_goals`;










DROP TABLE IF EXISTS `vfwx_participants_table`;

CREATE TABLE IF NOT EXISTS `vfwx_participants_table` (
	`DataObjectId` VARBINARY(16),
	`CollectionId` VARBINARY(16),
	`Collectionsilo` VARBINARY(16),
	`id` VARCHAR(128), -- 5
	`middleInitial` VARCHAR(128), -- 1
	`fullName` VARCHAR(128), -- 38
	`lastName` VARCHAR(128), -- 20
	`firstName` VARCHAR(128), -- 20
	`status` VARCHAR(128), -- 6
	`status_id` INT NULL, -- 6
	`ipiCae` VARCHAR(128),
    `aka` VARCHAR(128),
    `aliasFName` VARCHAR(128),
    `aliasLName` VARCHAR(128),
    `email` VARCHAR(128),
    `hireDate` VARCHAR(128),
    `hireType_id` INT,
    `hireType` VARCHAR(128),
    `phone` VARCHAR(128),
    `isStaff` VARCHAR(128),
    `loanoutAddress` VARCHAR(128),
    `loanoutCompany` VARCHAR(128),
    `loanoutContact` VARCHAR(128),
    `loanoutEIN` VARCHAR(128),
    `loanoutEmail` VARCHAR(128),
    `loanoutPhone` VARCHAR(128),
    
    `agentAttached` VARCHAR(128),
    `businessRepAttached` VARCHAR(128),
    `legalRepAttached` VARCHAR(128),
    `isMinor` VARCHAR(128),
    `street1` VARCHAR(128),
    `street2` VARCHAR(128),
    `street3` VARCHAR(128),
    `city` VARCHAR(128),
    `state` VARCHAR(128),
    `zip` VARCHAR(128),
    `country` VARCHAR(128),
    `countryName` VARCHAR(128),
    `payeeName` VARCHAR(128),
    `paymentMode` VARCHAR(128),
    `pension` VARCHAR(128),
    `notes` VARCHAR(4096),
    `legalNotes` VARCHAR(4096),
    `hasLoanoutAddress` VARCHAR(128),
    
	`CreatedBy` VARCHAR(128), 
	`Created` timestamp, 
	`ModifiedBy` VARCHAR(128), 
	`Modified` timestamp,
	PRIMARY KEY (`DataObjectId`)
);

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_participants_table' and index_name = 'IDX_vfwx_participants_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_participants_table exists.''', 'CREATE INDEX `IDX_vfwx_participants_table` ON `vfwx_participants_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

CREATE OR REPLACE VIEW `vwf_participants`
AS
SELECT *
FROM `vfwx_participants_table`;

CREATE OR REPLACE VIEW `vwfx_participants`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
fId.`value` as `id`,
fMiddleInitial.`value` as `middleInitial`,
fFullName.`value` as `fullName`,
fLastName.`value` as `lastName`,
fFirstName.`value` as `firstName`,
fStatus.`value` as `status_id`,
kvpStatus.`value` as `status`,
fIpiCae.`value` as `ipiCae`,
fAka.`value` as `aka`,
fAliasFName.`value` as `aliasFName`,
fAliasLName.`value` as `aliasLName`,
fEmail.`value` as `email`,
fHireDate.`value` as `hireDate`,
fHireType.`value` as `hireType_id`,
kvpHireType.`value` as `hireType`,
fPhone.`value` as `phone`,
fIsStaff.`value` as `isStaff`,
fLoanoutAddress.`value` as `loanoutAddress`,
fLoanoutCompany.`value` as `loanoutCompany`,
fLoanoutContact.`value` as `loanoutContact`,
fLoanoutEIN.`value` as `loanoutEIN`,
fLoanoutEmail.`value` as `loanoutEmail`,
fLoanoutPhone.`value` as `loanoutPhone`,
fAgentAttached.`value` as `agentAttached`,
fBusinessRepAttached.`value` as `businessRepAttached`,
fLegalRepAttached.`value` as `legalRepAttached`,
fIsMinor.`value` as `isMinor`,
fStreet1.`value` as `street1`,
fStreet2.`value` as `street2`,
fStreet3.`value` as `street3`,
fCity.`value` as `city`,
fState.`value` as `state`,
fZip.`value` as `zip`,
fCountry.`value` as `country`,
kvpCountry.`value` as `countryName`,
GetPayeeName(dataObjs.`id`) as `payeeName`,
-- fPaymentMode.`value` as `paymentMode`,
GetPaymentMode(dataObjs.`id`) as `paymentMode`,

fPension.`value` as `pension`,
fNotes.`value` as `notes`,
fLegalNotes.`value` as `legalNotes`,
fHasLoanoutAddress.`value` as `hasLoanoutAddress`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fId ON fId.FieldTypeid = UNHEX('01DC34FC2289A34EB6BEC7E68FEE1207') and fId.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fMiddleInitial ON fMiddleInitial.FieldTypeid = UNHEX('9BDA3ECC97EEC945891A447CCD842CA5') and fMiddleInitial.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fFullName ON fFullName.FieldTypeid = UNHEX('A4FE91158302894D9CA89F44E9A915CD') and fFullName.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fLastName ON fLastName.FieldTypeid = UNHEX('D31C95A538B19E4189C254F8230FAA49') and fLastName.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fFirstName ON fFirstName.FieldTypeid = UNHEX('D66D6CE621A87A47B163EB10404565B9') and fFirstName.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fStatus ON fStatus.FieldTypeid = UNHEX('CBB51A1BBED711E9BF57129D27A4875A') and fStatus.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpStatus ON kvpStatus.setId = UNHEX('5B4A6970BECF11E9BF57129D27A4875A') AND kvpStatus.`key` = fStatus.`value`
LEFT OUTER JOIN `Fields` fIpiCae ON fIpiCae.FieldTypeid = UNHEX('0CD8E03B832911EAA41E121E89D0A793') and fIpiCae.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fAka ON fAka.FieldTypeid = UNHEX('9262CE0AAD0C11EBA705126CC98F7A19') and fAka.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fAliasFName ON fAliasFName.FieldTypeid = UNHEX('8423FA36AD0C11EBA705126CC98F7A19') and fAliasFName.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fAliasLName ON fAliasLName.FieldTypeid = UNHEX('886F39D2AD0C11EBA705126CC98F7A19') and fAliasLName.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fEmail ON fEmail.FieldTypeid = UNHEX('9BEDFA00AD0C11EBA705126CC98F7A19') and fEmail.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fHireDate ON fHireDate.FieldTypeid = UNHEX('A0F1D40BAD0C11EBA705126CC98F7A19') and fHireDate.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fHireType ON fHireType.FieldTypeid = UNHEX('EB7FC8CEAD0D11EBA705126CC98F7A19') and fHireType.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpHireType ON kvpHireType.setId = UNHEX('4A3F18D1A83711EBA705126CC98F7A19') AND kvpHireType.`key` = fHireType.`value`
LEFT OUTER JOIN `Fields` fPhone ON fPhone.FieldTypeid = UNHEX('97FB7FE7AD0C11EBA705126CC98F7A19') and fPhone.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fIsStaff ON fIsStaff.FieldTypeid = UNHEX('94F51B06B29211EBA705126CC98F7A19') and fIsStaff.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fLoanoutAddress ON fLoanoutAddress.FieldTypeid = UNHEX('37684661B27E11EBA705126CC98F7A19') and fLoanoutAddress.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fLoanoutCompany ON fLoanoutCompany.FieldTypeid = UNHEX('2E5A9556B27E11EBA705126CC98F7A19') and fLoanoutCompany.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fLoanoutContact ON fLoanoutContact.FieldTypeid = UNHEX('334B5D8FB27E11EBA705126CC98F7A19') and fLoanoutContact.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fLoanoutEIN ON fLoanoutEIN.FieldTypeid = UNHEX('0338EB86B29211EBA705126CC98F7A19') and fLoanoutEIN.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fLoanoutEmail ON fLoanoutEmail.FieldTypeid = UNHEX('3F7D1057B27E11EBA705126CC98F7A19') and fLoanoutEmail.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fLoanoutPhone ON fLoanoutPhone.FieldTypeid = UNHEX('3B4695ACB27E11EBA705126CC98F7A19') and fLoanoutPhone.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fAgentAttached ON fAgentAttached.FieldTypeid = UNHEX('F31971ADBF8496508DF51F3B80C8226F') and fAgentAttached.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fBusinessRepAttached ON fBusinessRepAttached.FieldTypeid = UNHEX('AB7894628B291D052631C1DD2812BF24') and fBusinessRepAttached.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fLegalRepAttached ON fLegalRepAttached.FieldTypeid = UNHEX('A02894B366A06A673ADCFC122DAE5BDE') and fLegalRepAttached.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fIsMinor ON fIsMinor.FieldTypeid = UNHEX('C96625846A32CB98D58490308251B3EA') and fIsMinor.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fStreet1 ON fStreet1.FieldTypeid = UNHEX('3BA07376B8C211EBA705126CC98F7A19') and fStreet1.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fStreet2 ON fStreet2.FieldTypeid = UNHEX('3F305B80B8C211EBA705126CC98F7A19') and fStreet2.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fStreet3 ON fStreet3.FieldTypeid = UNHEX('5B31247BCAB511EBA705126CC98F7A19') and fStreet3.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fCity ON fCity.FieldTypeid = UNHEX('42AA7FB2B8C211EBA705126CC98F7A19') and fCity.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fState ON fState.FieldTypeid = UNHEX('460ECFE7B8C211EBA705126CC98F7A19') and fState.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fZip ON fZip.FieldTypeid = UNHEX('4A1C43DFB8C211EBA705126CC98F7A19') and fZip.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fCountry ON fCountry.FieldTypeid = UNHEX('4D94AED4B8C211EBA705126CC98F7A19') and fCountry.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpCountry ON kvpCountry.setId = UNHEX('70969E15518AE098571A2BD53E37394A') AND kvpCountry.`key` = fCountry.`value`

-- LEFT OUTER JOIN `Fields` fPayeeName ON fPayeeName.FieldTypeid = UNHEX('E9604233BD8211EBA705126CC98F7A19') and fPayeeName.DataObjectid = dataObjs.id
-- LEFT OUTER JOIN `Fields` fPaymentMode ON fPaymentMode.FieldTypeid = UNHEX('99946C48BD8711EBA705126CC98F7A19') and fPaymentMode.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPension ON fPension.FieldTypeid = UNHEX('21E3EA4ABD8711EBA705126CC98F7A19') and fPension.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fNotes ON fNotes.FieldTypeid = UNHEX('69871601BD8E11EBA705126CC98F7A19') and fNotes.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fLegalNotes ON fLegalNotes.FieldTypeid = UNHEX('EE7DC3F08775AA50E71E8E22856ECBCC') and fLegalNotes.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fHasLoanoutAddress ON fHasLoanoutAddress.FieldTypeid = UNHEX('8C00BD03D43E11EBA705126CC98F7A19') and fHasLoanoutAddress.DataObjectid = dataObjs.id      
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('BA9C566DEA0C6D4D8462BE84A41A12EF')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_participants_table`;

INSERT IGNORE INTO `vfwx_participants_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`, `id`, `middleInitial`, `fullName`, `lastName`, `firstName`, `status`, `status_id`, `ipiCae`, `aka`, `aliasFName`, `aliasLName`, `email`, `hireDate`, `hireType_id`, `hireType`, `phone`, `isStaff`, `loanoutAddress`, `loanoutCompany`, `loanoutContact`, `loanoutEIN`, `loanoutEmail`, `loanoutPhone`, `agentAttached`, `businessRepAttached`, `legalRepAttached`, `isMinor`, `street1`, `street2`, `street3`, `city`, `state`, `zip`, `country`, `countryName`, `payeeName`, `paymentMode`, `pension`, `notes`, `legalNotes`, `hasLoanoutAddress`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `id`, `middleInitial`, `fullName`, `lastName`, `firstName`, `status`, `status_id`, `ipiCae`, `aka`, `aliasFName`, `aliasLName`, `email`, `hireDate`, `hireType_id`, `hireType`, `phone`, `isStaff`, `loanoutAddress`, `loanoutCompany`, `loanoutContact`, `loanoutEIN`, `loanoutEmail`, `loanoutPhone`, `agentAttached`, `businessRepAttached`, `legalRepAttached`, `isMinor`, `street1`, `street2`, `street3`, `city`, `state`, `zip`, `country`, `countryName`, `payeeName`, `paymentMode`, `pension`, `notes`, `legalNotes`, `hasLoanoutAddress`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_participants`;




DROP TABLE IF EXISTS `vfwx_participant_container_table`;

CREATE TABLE IF NOT EXISTS `vfwx_participant_container_table` (
	`DataObjectId` VARBINARY(16),
	`CollectionId` VARBINARY(16),
	`Collectionsilo` VARBINARY(16),
	`character` VARCHAR(128), -- 30
	`function` VARCHAR(128), -- 18
	`function_id` INT NULL, -- 18
	`participant` VARBINARY(16),
	`particpantType` VARCHAR(128), -- null
	`paycode` VARCHAR(128), -- null 
	`paycode_id` INT NULL, -- 18
	`performanceClass` VARCHAR(128), -- 30
	`performanceClass_id` INT NULL, -- 30
	`performanceDate` VARCHAR(128), -- 10
	`performanceROB` VARCHAR(128), -- null
	`guild` VARCHAR(128),
	`guild_id` INT NULL,
	`CreatedBy` VARCHAR(128), 
	`Created` timestamp, 
	`ModifiedBy` VARCHAR(128), 
	`Modified` timestamp,
	PRIMARY KEY (`DataObjectId`)
);

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_participant_container_table' and index_name = 'IDX_vfwx_participant_container_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_participant_container_table exists.''', 'CREATE INDEX `IDX_vfwx_participant_container_table` ON `vfwx_participant_container_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo`, `participant` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

CREATE OR REPLACE VIEW `vwf_participant_container`
AS
SELECT *
FROM `vfwx_participant_container_table`;

CREATE OR REPLACE VIEW `vwfx_participant_container`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
r.`name` as `character`,
fFunction.`value` as `function_id`,
kvpFunction.`value` as `function`,
DotNetToMySqlGuid(fParticipant.`value`) as `participant`,
fParticpantType.`value` as `particpantType`,
fPaycode.`value` as `paycode`,
kvpPaycode.`value` as `paycode_id`,
fPerformanceClass.`value` as `performanceClass_id`,
kvpPerformanceClass.`value` as `performanceClass`,
fPerformanceDate.`value` as `performanceDate`,
fPerformanceROB.`value` as `performanceROB`,
fGuild.`value` as `guild_id`,
kvpGuild.`value` as `guild`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fCharacter ON fCharacter.FieldTypeid = UNHEX('E2D8B8DF108A1D47BF09DEB34966BC8C') and fCharacter.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Roles` r ON fCharacter.`value` = r.`id`
LEFT OUTER JOIN `Fields` fFunction ON fFunction.FieldTypeid = UNHEX('0A35223EEB95F444A7D003DE19644487') and fFunction.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpFunction ON kvpFunction.setId = UNHEX('2AD77C16BED711E9BF57129D27A4875A') AND kvpFunction.`key` = fFunction.`value`
LEFT OUTER JOIN `Fields` fParticipant ON fParticipant.FieldTypeid = UNHEX('EED27E7A8758524FB031846290EC4981') and fParticipant.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fParticpantType ON fParticpantType.FieldTypeid = UNHEX('2951154AED95AF49B1F0FAF63430A31D') and fParticpantType.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPaycode ON fPaycode.FieldTypeid = UNHEX('7A09FAB3735BCC41BE157AAE1E560E9D') and fPaycode.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpPaycode ON kvpPaycode.setId = UNHEX('9B002D233F5283C690B8C9749EF5D336') AND kvpPaycode.`key` = fPaycode.`value`
LEFT OUTER JOIN `Fields` fPerformanceClass ON fPerformanceClass.FieldTypeid = UNHEX('C05935678F97174A94CD2FBD272EBF2A') and fPerformanceClass.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpPerformanceClass ON kvpPerformanceClass.setId = UNHEX('E6EFC2D9CE8C11E9BF57129D27A4875A') AND kvpPerformanceClass.`key` = fPerformanceClass.`value`
LEFT OUTER JOIN `Fields` fPerformanceDate ON fPerformanceDate.FieldTypeid = UNHEX('707F80D6BAA5504FA914BAFAA144DE8E') and fPerformanceDate.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPerformanceROB ON fPerformanceROB.FieldTypeid = UNHEX('09E6DCA5C6CACB4BBBEA2C7B91A0B727') and fPerformanceROB.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fGuild ON fGuild.FieldTypeid = UNHEX('7DE6DA5DDC9211E9BF57129D27A4875A') and fGuild.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpGuild ON kvpGuild.setId = UNHEX('A0E79E61BAC511E9BF57129D27A4875A') AND kvpGuild.`key` = fGuild.`value`
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('A8534EB010A8DD44819C60D7FFD49873')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_participant_container_table`;

INSERT IGNORE INTO `vfwx_participant_container_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`, `character`, `function`, `function_id`, `participant`, `particpantType`, `paycode`, `paycode_id`,`performanceClass`, `performanceClass_id`, `performanceDate`, `performanceROB`, `guild`, `guild_id`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `character`, `function`, `function_id`, `participant`, `particpantType`, `paycode`, `paycode_id`,`performanceClass`, `performanceClass_id`, `performanceDate`, `performanceROB`, `guild`, `guild_id`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_participant_container`;












DROP TABLE IF EXISTS `vfwx_representitive_table`;

CREATE TABLE IF NOT EXISTS `vfwx_representitive_table` (
    `DataObjectId` VARBINARY(16),
    `CollectionId` VARBINARY(16),
    `Collectionsilo` VARBINARY(16),
    `address` VARCHAR(128),
    `communications` VARCHAR(128),
    `companyName` VARCHAR(128),
    `contact` VARCHAR(128),
    `email` VARCHAR(128),
    `id` VARCHAR(128),
    `phone` VARCHAR(128),
    `type` VARCHAR(128),
    `CreatedBy` VARCHAR(128), 
    `Created` timestamp, 
    `ModifiedBy` VARCHAR(128), 
    `Modified` timestamp,
    PRIMARY KEY (`DataObjectId`)
);

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_representitive_table' and index_name = 'IDX_vfwx_representitive_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_representitive_table exists.''', 'CREATE INDEX `IDX_vfwx_representitive_table` ON `vfwx_representitive_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

CREATE OR REPLACE VIEW `vwf_representitive`
AS
SELECT *
FROM `vfwx_representitive_table`;

CREATE OR REPLACE VIEW `vwfx_representitive`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
fAddress.`value` as `address`,
fCommunications.`value` as `communications`,
fCompanyName.`value` as `companyName`,
fContact.`value` as `contact`,
fEmail.`value` as `email`,
fId.`value` as `id`,
fPhone.`value` as `phone`,
fType.`value` as `type`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fAddress ON fAddress.FieldTypeid = UNHEX('CCE0DA5EA85111EBA705126CC98F7A19') and fAddress.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fCommunications ON fCommunications.FieldTypeid = UNHEX('B1F85B06A84D11EBA705126CC98F7A19') and fCommunications.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fCompanyName ON fCompanyName.FieldTypeid = UNHEX('B1F1A162A85111EBA705126CC98F7A19') and fCompanyName.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fContact ON fContact.FieldTypeid = UNHEX('0E4F851EA84C11EBA705126CC98F7A19') and fContact.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fEmail ON fEmail.FieldTypeid = UNHEX('F0894780A85111EBA705126CC98F7A19') and fEmail.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fId ON fId.FieldTypeid = UNHEX('830E6E86A85111EBA705126CC98F7A19') and fId.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPhone ON fPhone.FieldTypeid = UNHEX('ECEA8840A85111EBA705126CC98F7A19') and fPhone.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fType ON fType.FieldTypeid = UNHEX('873D9B6CA85111EBA705126CC98F7A19') and fType.DataObjectid = dataObjs.id
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('3AA61CD4A83F11EBA705126CC98F7A19')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_representitive_table`;

INSERT IGNORE INTO `vfwx_representitive_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`,  `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`,  `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_representitive`;














DROP TABLE IF EXISTS `vfwx_roles_table`;

CREATE TABLE IF NOT EXISTS `vfwx_roles_table` (
	`DataObjectId` VARBINARY(16),
	`CollectionId` VARBINARY(16),
	`Collectionsilo` VARBINARY(16),
	`keyCharacters_silo` VARBINARY(16),
	`keyCharacters_id` VARBINARY(16),
	`roles_silo` VARBINARY(16),
	`roles_id` VARBINARY(16),
	`CreatedBy` VARCHAR(128), 
	`Created` timestamp, 
	`ModifiedBy` VARCHAR(128), 
	`Modified` timestamp,
	PRIMARY KEY (`DataObjectId`)
);

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_roles_table' and index_name = 'IDX_vfwx_roles_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_roles_table exists.''', 'CREATE INDEX `IDX_vfwx_roles_table` ON `vfwx_roles_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo`, `keyCharacters_silo`, `keyCharacters_id`, `roles_silo`, `roles_id` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

CREATE OR REPLACE VIEW `vwf_roles`
AS
SELECT *
FROM `vfwx_roles_table`;

CREATE OR REPLACE VIEW `vwfx_roles`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
UNHEX(CONCAT(      
              SUBSTRING(REPLACE(LEFT(fKeyCharacters.`value`, 36), '-', ''), 7, 2),
              SUBSTRING(REPLACE(LEFT(fKeyCharacters.`value`, 36), '-', ''), 5, 2),
              SUBSTRING(REPLACE(LEFT(fKeyCharacters.`value`, 36), '-', ''), 3, 2),
              SUBSTRING(REPLACE(LEFT(fKeyCharacters.`value`, 36), '-', ''), 1, 2),
              SUBSTRING(REPLACE(LEFT(fKeyCharacters.`value`, 36), '-', ''), 11, 2),
              SUBSTRING(REPLACE(LEFT(fKeyCharacters.`value`, 36), '-', ''), 9, 2),
              SUBSTRING(REPLACE(LEFT(fKeyCharacters.`value`, 36), '-', ''), 15, 2),
              SUBSTRING(REPLACE(LEFT(fKeyCharacters.`value`, 36), '-', ''), 13, 2),
              SUBSTRING(REPLACE(LEFT(fKeyCharacters.`value`, 36), '-', ''), 17, 17)
       )) as `keyCharacters_silo`,
UNHEX(CONCAT(      
              SUBSTRING(REPLACE(RIGHT(fKeyCharacters.`value`, 36), '-', ''), 7, 2),
              SUBSTRING(REPLACE(RIGHT(fKeyCharacters.`value`, 36), '-', ''), 5, 2),
              SUBSTRING(REPLACE(RIGHT(fKeyCharacters.`value`, 36), '-', ''), 3, 2),
              SUBSTRING(REPLACE(RIGHT(fKeyCharacters.`value`, 36), '-', ''), 1, 2),
              SUBSTRING(REPLACE(RIGHT(fKeyCharacters.`value`, 36), '-', ''), 11, 2),
              SUBSTRING(REPLACE(RIGHT(fKeyCharacters.`value`, 36), '-', ''), 9, 2),
              SUBSTRING(REPLACE(RIGHT(fKeyCharacters.`value`, 36), '-', ''), 15, 2),
              SUBSTRING(REPLACE(RIGHT(fKeyCharacters.`value`, 36), '-', ''), 13, 2),
              SUBSTRING(REPLACE(RIGHT(fKeyCharacters.`value`, 36), '-', ''), 17, 17)
       )) as `keyCharacters_id`,
UNHEX(CONCAT(      
              SUBSTRING(REPLACE(LEFT(fRoles.`value`, 36), '-', ''), 7, 2),
              SUBSTRING(REPLACE(LEFT(fRoles.`value`, 36), '-', ''), 5, 2),
              SUBSTRING(REPLACE(LEFT(fRoles.`value`, 36), '-', ''), 3, 2),
              SUBSTRING(REPLACE(LEFT(fRoles.`value`, 36), '-', ''), 1, 2),
              SUBSTRING(REPLACE(LEFT(fRoles.`value`, 36), '-', ''), 11, 2),
              SUBSTRING(REPLACE(LEFT(fRoles.`value`, 36), '-', ''), 9, 2),
              SUBSTRING(REPLACE(LEFT(fRoles.`value`, 36), '-', ''), 15, 2),
              SUBSTRING(REPLACE(LEFT(fRoles.`value`, 36), '-', ''), 13, 2),
              SUBSTRING(REPLACE(LEFT(fRoles.`value`, 36), '-', ''), 17, 17)
       )) as `roles_silo`,
UNHEX(CONCAT(      
              SUBSTRING(REPLACE(RIGHT(fRoles.`value`, 36), '-', ''), 7, 2),
              SUBSTRING(REPLACE(RIGHT(fRoles.`value`, 36), '-', ''), 5, 2),
              SUBSTRING(REPLACE(RIGHT(fRoles.`value`, 36), '-', ''), 3, 2),
              SUBSTRING(REPLACE(RIGHT(fRoles.`value`, 36), '-', ''), 1, 2),
              SUBSTRING(REPLACE(RIGHT(fRoles.`value`, 36), '-', ''), 11, 2),
              SUBSTRING(REPLACE(RIGHT(fRoles.`value`, 36), '-', ''), 9, 2),
              SUBSTRING(REPLACE(RIGHT(fRoles.`value`, 36), '-', ''), 15, 2),
              SUBSTRING(REPLACE(RIGHT(fRoles.`value`, 36), '-', ''), 13, 2),
              SUBSTRING(REPLACE(RIGHT(fRoles.`value`, 36), '-', ''), 17, 17)
       )) as `roles_id`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fKeyCharacters ON fKeyCharacters.FieldTypeid = UNHEX('656BA779B7112B40B791D6EC09D639DB') and fKeyCharacters.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fRoles ON fRoles.FieldTypeid = UNHEX('644CDD7BB7988E49AB6D2D8C5374C937') and fRoles.DataObjectid = dataObjs.id
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('DF5CA2283F851C418A02F34EFAE9C91B')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_roles_table`;

INSERT IGNORE INTO `vfwx_roles_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`, `keyCharacters_silo`, `keyCharacters_id`, `roles_silo`, `roles_id`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `keyCharacters_silo`, `keyCharacters_id`, `roles_silo`, `roles_id`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_roles`;












DROP TABLE IF EXISTS `vwf_roles_participant_container_table`;

CREATE TABLE IF NOT EXISTS `vwf_roles_participant_container_table` (
    `rolesDataObjectId` VARBINARY(16),
    `rolesCollectionId` VARBINARY(16),
    `rolesCollectionsilo` VARBINARY(16),
    `keyCharacters_silo` VARBINARY(16),
    `keyCharacters_id` VARBINARY(16),
    `roles_silo`  VARBINARY(16),
    `roles_id` VARBINARY(16),
    `participantDataObjectId` VARBINARY(16),
    `CollectionId` VARBINARY(16),
    `Collectionsilo` VARBINARY(16),
    `character` VARCHAR(128),
    `function` VARCHAR(128),
    `function_id` INT NULL,
    `participant` VARBINARY(16),
    `particpantType` VARCHAR(128),
    `paycode` VARCHAR(128),
    `paycode_id` INT NULL,
    `performanceClass` VARCHAR(128),
    `performanceClass_id` INT NULL,
    `performanceDate` VARCHAR(128),
    `performanceROB` VARCHAR(128),
    `guild` VARCHAR(128),
    `guild_id` INT NULL,
    PRIMARY KEY (`rolesDataObjectId`, `participantDataObjectId`)
);

CREATE OR REPLACE VIEW `vwf_roles_participant_container`
AS
SELECT *
FROM `vwf_roles_participant_container_table`;

CREATE OR REPLACE VIEW `vwfx_roles_participant_container`
AS
 select 
`roles`.`DataObjectId` AS `rolesDataObjectId`,
`roles`.`CollectionId` AS `rolesCollectionId`,
`roles`.`Collectionsilo` AS `rolesCollectionsilo`,
`roles`.`keyCharacters_silo` AS `keyCharacters_silo`,
`roles`.`keyCharacters_id` AS `keyCharacters_id`,
`roles`.`roles_silo` AS `roles_silo`,
`roles`.`roles_id` AS `roles_id`,
`pr`.`DataObjectId` AS `participantDataObjectId`,
`pr`.`CollectionId` AS `CollectionId`,
`pr`.`Collectionsilo` AS `Collectionsilo`,
`pr`.`character` AS `character`,
`pr`.`function` AS `function`,
`pr`.`function_id` AS `function_id`,
`pr`.`participant` AS `participant`,
`pr`.`particpantType` AS `particpantType`,
`pr`.`paycode` AS `paycode`,
`pr`.`paycode_id` AS `paycode_id`,
`pr`.`performanceClass` AS `performanceClass`,
`pr`.`performanceClass_id` AS `performanceClass_id`,
`pr`.`performanceDate` AS `performanceDate`,
`pr`.`performanceROB` AS `performanceROB`,
`pr`.`guild` AS `guild`,
`pr`.`guild_id` AS `guild_id` 
from (
    `vwf_roles` `roles` inner join `vwf_participant_container` `pr` ON (`roles`.`roles_id` = `pr`.`CollectionId`) and (`roles`.`roles_silo` = `pr`.`Collectionsilo`)
) 
union 
select `roles`.`DataObjectId` AS `rolesDataObjectId`,
`roles`.`CollectionId` AS `rolesCollectionId`,
`roles`.`Collectionsilo` AS `rolesCollectionsilo`,
`roles`.`keyCharacters_silo` AS `keyCharacters_silo`,
`roles`.`keyCharacters_id` AS `keyCharacters_id`,
`roles`.`roles_silo` AS `roles_silo`,
`roles`.`roles_id` AS `roles_id`,
`pr`.`DataObjectId` AS `participantDataObjectId`,
`pr`.`CollectionId` AS `CollectionId`,
`pr`.`Collectionsilo` AS `Collectionsilo`,
`pr`.`character` AS `character`,
`pr`.`function` AS `function`,
`pr`.`function_id` AS `function_id`,
`pr`.`participant` AS `participant`,
`pr`.`particpantType` AS `particpantType`,
`pr`.`paycode` AS `paycode`,
`pr`.`paycode_id` AS `paycode_id`,
`pr`.`performanceClass` AS `performanceClass`,
`pr`.`performanceClass_id` AS `performanceClass_id`,
`pr`.`performanceDate` AS `performanceDate`,
`pr`.`performanceROB` AS `performanceROB`,
`pr`.`guild` AS `guild`,
`pr`.`guild_id` AS `guild_id` 
from (
    `vwf_roles` `roles` inner join `vwf_participant_container` `pr` ON (`roles`.`keyCharacters_id` = `pr`.`CollectionId`) and (`roles`.`keyCharacters_silo` = `pr`.`Collectionsilo`)
);

TRUNCATE TABLE `vwf_roles_participant_container_table`;

INSERT IGNORE INTO `vwf_roles_participant_container_table`
( `rolesDataObjectId`, `rolesCollectionId`, `rolesCollectionsilo`, `keyCharacters_silo`, `keyCharacters_id`, `roles_silo`, `roles_id`, `participantDataObjectId`, `CollectionId`, `Collectionsilo`, `character`, `function`, `function_id`, `participant`, `particpantType`, `paycode`, `paycode_id`, `performanceClass`, `performanceClass_id`, `performanceDate`, `performanceROB`, `guild`, `guild_id` )
SELECT `rolesDataObjectId`, `rolesCollectionId`, `rolesCollectionsilo`, `keyCharacters_silo`, `keyCharacters_id`, `roles_silo`, `roles_id`, `participantDataObjectId`, `CollectionId`, `Collectionsilo`, `character`, `function`, `function_id`, `participant`, `particpantType`, `paycode`, `paycode_id`, `performanceClass`, `performanceClass_id`, `performanceDate`, `performanceROB`, `guild`, `guild_id` 
FROM `vwfx_roles_participant_container`;














DROP TABLE IF EXISTS `vfwx_season_table`;

CREATE TABLE IF NOT EXISTS `vfwx_season_table` (
	`DataObjectId` VARBINARY(16),
	`CollectionId` VARBINARY(16),
	`Collectionsilo` VARBINARY(16),
	`season` INT,  -- 2
	`videoCount` VARCHAR(128),  -- 0
	`audioCount` VARCHAR(128),  -- 0
	`participantCount` VARCHAR(128), -- 0
	`collectionCount` VARCHAR(128), -- 0
	`OriginalUsePlatform` VARBINARY(16),
	`OriginalDistributor` VARBINARY(16),
	`EpisodeCount` INT,
	`EpisodeStartNumber` INT,
	`CreatedBy` VARCHAR(128), 
	`Created` timestamp, 
	`ModifiedBy` VARCHAR(128), 
	`Modified` timestamp,
	PRIMARY KEY (`DataObjectId`)
);

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_season_table' and index_name = 'IDX_vfwx_season_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_season_table exists.''', 'CREATE INDEX `IDX_vfwx_season_table` ON `vfwx_season_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo`, `season` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

CREATE OR REPLACE VIEW `vwf_season`
AS
SELECT *
FROM `vfwx_season_table`;

CREATE OR REPLACE VIEW `vwfx_season`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
fSeason.`value` as `season`,
fVideoCount.`value` as `videoCount`,
fAudioCount.`value` as `audioCount`,
fParticipantCount.`value` as `participantCount`,
fCollectionCount.`value` as `collectionCount`,
fOriginalUsePlatform.`value` as `OriginalUsePlatform`,
fOriginalDistributor.`value` as `OriginalDistributor`,
fEpisodeCount.`value` as `EpisodeCount`,
fEpisodeStartNumber.`value` as `EpisodeStartNumber`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fSeason ON fSeason.FieldTypeid = UNHEX('B30D6948CA7E11E9BF57129D27A4875A') and fSeason.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fVideoCount ON fVideoCount.FieldTypeid = UNHEX('B780D54ACA7E11E9BF57129D27A4875A') and fVideoCount.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fAudioCount ON fAudioCount.FieldTypeid = UNHEX('BB203643CA7E11E9BF57129D27A4875A') and fAudioCount.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fParticipantCount ON fParticipantCount.FieldTypeid = UNHEX('BF1F6E0CCA7E11E9BF57129D27A4875A') and fParticipantCount.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fCollectionCount ON fCollectionCount.FieldTypeid = UNHEX('C3833160CA7E11E9BF57129D27A4875A') and fCollectionCount.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fOriginalUsePlatform ON fOriginalUsePlatform.FieldTypeid = UNHEX('41D61052F3D71541ADEFE304E1147191') and fOriginalUsePlatform.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fOriginalDistributor ON fOriginalDistributor.FieldTypeid = UNHEX('9F18683229A8C6439A9414C06A938D79') and fOriginalDistributor.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fEpisodeCount ON fEpisodeCount.FieldTypeid = UNHEX('CD510120E2898D40B85B5F8587D578DA') and fEpisodeCount.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fEpisodeStartNumber ON fEpisodeStartNumber.FieldTypeid = UNHEX('63916C8353E2FC46A28EF6B73A7368DB') and fEpisodeStartNumber.DataObjectid = dataObjs.id
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('4B0D4148CA7E11E9BF57129D27A4875A')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_season_table`;

INSERT IGNORE INTO `vfwx_season_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`, `season`, `videoCount`, `audioCount`, `participantCount`, `collectionCount`, `OriginalUsePlatform`, `OriginalDistributor`, `EpisodeCount`, `EpisodeStartNumber`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `season`, `videoCount`, `audioCount`, `participantCount`, `collectionCount`, `OriginalUsePlatform`, `OriginalDistributor`, `EpisodeCount`, `EpisodeStartNumber`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_season`;













DROP TABLE IF EXISTS `vfwx_segments_table`;

CREATE TABLE IF NOT EXISTS `vfwx_segments_table` (
	`DataObjectId` VARBINARY(16),
	`CollectionId` VARBINARY(16),
	`Collectionsilo` VARBINARY(16),
	`status` VARCHAR(128), -- 6
	`status_id` INT NULL, -- 6
	`goals` VARBINARY(16),
	`notes` VARCHAR(1024), -- 217
	`series` VARBINARY(16),
	`seasonCount` VARCHAR(128), -- 2
	`audio_silo` VARBINARY(16),
	`audio_id` VARBINARY(16),
	`segmentType` VARCHAR(128), -- 29
	`segmentType_id` INT NULL, -- 29
	`synopsis` VARCHAR(4096), -- 1932
	`usageCount` VARCHAR(128), -- 3
	`season` INT, -- 2
	`writer` VARCHAR(128), -- null
	`hasMusic` VARCHAR(128), -- 5
	`keywords` VARCHAR(1024), -- 250
	`language` VARCHAR(128), -- 24
	`language_id` INT NULL, -- 24
	`roles` VARBINARY(16),
	`prodDate` VARCHAR(256), -- 14
	`hasSong` VARCHAR(128), -- 5
	`elapsedTime` VARCHAR(128), -- 8
	`hasHomeVideo` VARCHAR(128), -- null
	`id` VARCHAR(128), -- 7
	`summary` VARCHAR(4096), -- 2007
	`title` VARCHAR(128), -- 95
	`itemNo` VARCHAR(128), -- 4
	`seriesName` VARCHAR(128),
    	`seriesId` VARCHAR(128),
    	`SAMID` VARCHAR(128),
    	`country` VARCHAR(128), -- 24
	`country_id` INT NULL, -- 24
	`alternateTitle` VARCHAR(128),
	`originalReferenceNumber` VARCHAR(128),
	`company` VARCHAR(128),
	
	`CreatedBy` VARCHAR(128), 
	`Created` timestamp, 
	`ModifiedBy` VARCHAR(128), 
	`Modified` timestamp,
	PRIMARY KEY (`DataObjectId`)
);

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_segments_table' and index_name = 'IDX_vfwx_segments_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_segments_table exists.''', 'CREATE INDEX `IDX_vfwx_segments_table` ON `vfwx_segments_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo`, `goals`, `series`, `audio_silo`, `audio_id`, `season`, `roles` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

CREATE OR REPLACE VIEW `vwf_segments`
AS
SELECT *
FROM `vfwx_segments_table`;

CREATE OR REPLACE VIEW `vwfx_segments`
AS
SELECT 
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
fStatus.`value` as `status_id`,
kvpStatus.`value` as `status`,
DotNetToMySqlGuid(fGoals.`value`) as `goals`,
fNotes.`value` as `notes`,
DotNetToMySqlGuid(fSeries.`value`) as `series`,
fSeasonCount.`value` as `seasonCount`,
UNHEX(CONCAT(      
              SUBSTRING(REPLACE(LEFT(fAudio.`value`, 36), '-', ''), 7, 2),
              SUBSTRING(REPLACE(LEFT(fAudio.`value`, 36), '-', ''), 5, 2),
              SUBSTRING(REPLACE(LEFT(fAudio.`value`, 36), '-', ''), 3, 2),
              SUBSTRING(REPLACE(LEFT(fAudio.`value`, 36), '-', ''), 1, 2),
              SUBSTRING(REPLACE(LEFT(fAudio.`value`, 36), '-', ''), 11, 2),
              SUBSTRING(REPLACE(LEFT(fAudio.`value`, 36), '-', ''), 9, 2),
              SUBSTRING(REPLACE(LEFT(fAudio.`value`, 36), '-', ''), 15, 2),
              SUBSTRING(REPLACE(LEFT(fAudio.`value`, 36), '-', ''), 13, 2),
              SUBSTRING(REPLACE(LEFT(fAudio.`value`, 36), '-', ''), 17, 17)
       ))  as `audio_silo`,
UNHEX(CONCAT(      
              SUBSTRING(REPLACE(RIGHT(fAudio.`value`, 36), '-', ''), 7, 2),
              SUBSTRING(REPLACE(RIGHT(fAudio.`value`, 36), '-', ''), 5, 2),
              SUBSTRING(REPLACE(RIGHT(fAudio.`value`, 36), '-', ''), 3, 2),
              SUBSTRING(REPLACE(RIGHT(fAudio.`value`, 36), '-', ''), 1, 2),
              SUBSTRING(REPLACE(RIGHT(fAudio.`value`, 36), '-', ''), 11, 2),
              SUBSTRING(REPLACE(RIGHT(fAudio.`value`, 36), '-', ''), 9, 2),
              SUBSTRING(REPLACE(RIGHT(fAudio.`value`, 36), '-', ''), 15, 2),
              SUBSTRING(REPLACE(RIGHT(fAudio.`value`, 36), '-', ''), 13, 2),
              SUBSTRING(REPLACE(RIGHT(fAudio.`value`, 36), '-', ''), 17, 17)
       ))   as `audio_id`,
fSegmentType.`value` as `segmentType_id`,
kvpSegmentType.`value` as `segmentType`,
fSynopsis.`value` as `synopsis`,
fUsageCount.`value` as `usageCount`,
fSeason.`value` as `season`,
fWriter.`value` as `writer`,
fHasMusic.`value` as `hasMusic`,
fKeywords.`value` as `keywords`,
fLanguage.`value` as `language_id`,
kvpLanguage.`pathLabel` as `language`,
DotNetToMySqlGuid(fRoles.`value`) as `roles`,
fProdDate.`value` as `prodDate`,
fHasSong.`value` as `hasSong`,
fElapsedTime.`value` as `elapsedTime`,
fHasHomeVideo.`value` as `hasHomeVideo`,
fId.`value` as `id`,
fSummary.`value` as `summary`,
fTitle.`value` as `title`,
fItemNo.`value` as `itemNo`,
fSAMID.`value` as `SAMID`,
fSeriesName.`value` as `seriesName`,
fSeriesId.`value` as `seriesId`,
fCountryId.`value` as `country_id`,
kvpCountry.`value` as `country`,
fAlternateTitle.`value` as `alternateTitle`,
fOriginalReferenceNumber.`value` as `originalReferenceNumber`,
fCompany.`value` as `company`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM `DataObjects` dataObjs 
LEFT OUTER JOIN `Fields` fStatus ON fStatus.FieldTypeid = UNHEX('245F4BFF7193B54EB02CD69ABED81425') and fStatus.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpStatus ON kvpStatus.setId = UNHEX('C243E2F85D5C2947B9912D9870814214') AND kvpStatus.`key` = fStatus.`value`
LEFT OUTER JOIN `Fields` fGoals ON fGoals.FieldTypeid = UNHEX('2B3045E32F9C3C418D1E6283B2C147B1') and fGoals.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fNotes ON fNotes.FieldTypeid = UNHEX('30E6E8654D24254291C34C7D05C2DE30') and fNotes.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fSeries ON fSeries.FieldTypeid = UNHEX('423A6858B190234687E552AFCC8A1B20') and fSeries.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fSeasonCount ON fSeasonCount.FieldTypeid = UNHEX('4B4E734F5F28364A9A0EC1F90475826B') and fSeasonCount.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fAudio ON fAudio.FieldTypeid = UNHEX('6EA109DA64D2184ABD8BBEA72D308EE6') and fAudio.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fSegmentType ON fSegmentType.FieldTypeid = UNHEX('77199E1B48A9E44BB9A9C0E2472B3BCA') and fSegmentType.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `KeyValuePair` kvpSegmentType ON kvpSegmentType.setId = UNHEX('3099BCF9EEA5D74C8A301405C4D41773') AND kvpSegmentType.`key` = fSegmentType.`value`
LEFT OUTER JOIN `Fields` fSynopsis ON fSynopsis.FieldTypeid = UNHEX('78F901EF0D5A8945BA1D364C7E458A65') and fSynopsis.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fUsageCount ON fUsageCount.FieldTypeid = UNHEX('7A543C71814E0147AA79D23DB5C6C892') and fUsageCount.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fSeason ON fSeason.FieldTypeid = UNHEX('7BE4EF8F1D71F54F93523B30C304053A') and fSeason.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fWriter ON fWriter.FieldTypeid = UNHEX('7F61360FC15A31458C2337A9763AB8BA') and fWriter.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fHasMusic ON fHasMusic.FieldTypeid = UNHEX('850A958135D3FA47BE476DCBA6E3646F') and fHasMusic.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fKeywords ON fKeywords.FieldTypeid = UNHEX('8D913329B06DE44D9568AFF6B0CFBEF4') and fKeywords.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fLanguage ON fLanguage.FieldTypeid = UNHEX('C223CF9126DD26CBB867197CD7E035E0') and fLanguage.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `vw_KeyValuePairPath` kvpLanguage ON kvpLanguage.setId = UNHEX('F06D76BF8A364373B82397AC738E68AD') AND kvpLanguage.`key` = IF( fLanguage.`value` REGEXP '^[0-9]+', CAST( SUBSTRING_INDEX( fLanguage.`value`, '|', 1 ) AS UNSIGNED ), NULL )
LEFT OUTER JOIN `Fields` fRoles ON fRoles.FieldTypeid = UNHEX('A6F7E4BFAEB9534491DDEC615BA3CBB9') and fRoles.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fProdDate ON fProdDate.FieldTypeid = UNHEX('A7A36D2D0787E04E9521EC2934DC6782') and fProdDate.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fHasSong ON fHasSong.FieldTypeid = UNHEX('C99348C7D7AB414DB00C3ECCC74A15EF') and fHasSong.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fElapsedTime ON fElapsedTime.FieldTypeid = UNHEX('D32969EA8E4F7B4B91D035DC10ED9808') and fElapsedTime.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fHasHomeVideo ON fHasHomeVideo.FieldTypeid = UNHEX('D772929EE10E3E4A9CB7E73A1D50FF3E') and fHasHomeVideo.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fId ON fId.FieldTypeid = UNHEX('D8EA6547657FF449AFAAE9890A425D84') and fId.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fSummary ON fSummary.FieldTypeid = UNHEX('E55A7E09C749C9489EE4760805216C43') and fSummary.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fTitle ON fTitle.FieldTypeid = UNHEX('EA2D93B09398A64491D853449451D9C4') and fTitle.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fItemNo ON fItemNo.FieldTypeid = UNHEX('FE26CABE35D5B64E8895DD3B92ED136F') and fItemNo.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fSAMID ON fSAMID.FieldTypeid = UNHEX('A29FED5FEB9B11E9BF57129D27A4875A') and fSAMID.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fSeriesName ON fSeriesName.FieldTypeid = UNHEX('3E2C0B70CA7A11E9BF57129D27A4875A') and fSeriesName.DataObjectid = DotNetToMySqlGuid(fSeries.`value`)
LEFT OUTER JOIN `Fields` fSeriesId ON fSeriesId.FieldTypeid = UNHEX('862E2ABDCA7911E9BF57129D27A4875A') and fSeriesId.DataObjectid = DotNetToMySqlGuid(fSeries.`value`)
LEFT OUTER JOIN `Fields` fCountryId ON fCountryId.FieldTypeid = UNHEX('6C8C53654FA130C22DD136C73E40ED16') and fCountryId.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `KeyValuePair` kvpCountry ON kvpCountry.setId = UNHEX('70969E15518AE098571A2BD53E37394A') AND kvpCountry.`key` = fCountryId.`value`
LEFT OUTER JOIN `Fields` fAlternateTitle ON fAlternateTitle.FieldTypeid = UNHEX('7114200EE26356C6D74562061427D39D') and fAlternateTitle.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fOriginalReferenceNumber ON fOriginalReferenceNumber.FieldTypeid = UNHEX('F983202009ED2D000437E588F2B293C4') and fOriginalReferenceNumber.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fCompany ON fCompany.FieldTypeid = UNHEX('2C2DAD4A8CC5096152985530DC2F3FCF') and fCompany.DataObjectid = dataObjs.id 
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('3919DCC6ED98D649A392AE80D35958CC')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_segments_table`;

INSERT IGNORE INTO `vfwx_segments_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`, `status`, `status_id`, `goals`, `notes`, `series`, `seasonCount`, `audio_silo`, `audio_id`, `segmentType`, `segmentType_id`, `synopsis`, `usageCount`, `season`, `writer`, `hasMusic`, `keywords`, `language`, `language_id`, `roles`, `prodDate`, `hasSong`, `elapsedTime`, `hasHomeVideo`, `id`, `summary`, `title`, `itemNo`, `SAMID`, `seriesName`, `seriesId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `status`, `status_id`, `goals`, `notes`, `series`, `seasonCount`, `audio_silo`, `audio_id`, `segmentType`, `segmentType_id`, `synopsis`, `usageCount`, `season`, `writer`, `hasMusic`, `keywords`, `language`, `language_id`, `roles`, `prodDate`, `hasSong`, `elapsedTime`, `hasHomeVideo`, `id`, `summary`, `title`, `itemNo`, `SAMID`, `seriesName`, `seriesId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_segments`;






DROP TABLE IF EXISTS `vfwx_segment_container_table`;

CREATE TABLE IF NOT EXISTS `vfwx_segment_container_table` (
	`DataObjectId` VARBINARY(16),
	`CollectionId` VARBINARY(16),
	`Collectionsilo` VARBINARY(16),
	`sequence` VARCHAR(128), -- 4
	`elapsedTime` VARCHAR(10), -- 8
	`id` VARCHAR(128), -- 2
	`video` VARBINARY(16),
	`CreatedBy` VARCHAR(128), 
	`Created` timestamp, 
	`ModifiedBy` VARCHAR(128), 
	`Modified` timestamp,
	PRIMARY KEY (`DataObjectId`)
);

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_segment_container_table' and index_name = 'IDX_vfwx_segment_container_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_segment_container_table exists.''', 'CREATE INDEX `IDX_vfwx_segment_container_table` ON `vfwx_segment_container_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo`, `video` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

CREATE OR REPLACE VIEW `vwf_segment_container`
AS
SELECT vwfxsc.*
FROM `vfwx_segment_container_table` vwfxsc
INNER JOIN `DataObjects` dataObjs ON dataObjs.`id` = vwfxsc.`DataObjectId`
WHERE dataObjs.`status` = 1;

CREATE OR REPLACE VIEW `vwfx_segment_container`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
fSequence.`value` as `sequence`,
fElapsedTime.`value` as `elapsedTime`,
fId.`value` as `id`,
DotNetToMySqlGuid(fVideo.`value`) as `video`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fSequence ON fSequence.FieldTypeid = UNHEX('BCDF57700CCC5941969D7F7F023E3277') and fSequence.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fElapsedTime ON fElapsedTime.FieldTypeid = UNHEX('BED83305EE31CB4C937CA2EC668FD4C5') and fElapsedTime.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fId ON fId.FieldTypeid = UNHEX('CE82DAFE3D83154490B7A3E558C39663') and fId.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fVideo ON fVideo.FieldTypeid = UNHEX('FCF38A5D8F24DE45999F4B696ED146A6') and fVideo.DataObjectid = dataObjs.id
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('D84E44D8DCBC484FA664BD513030E323')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_segment_container_table`;

INSERT IGNORE INTO `vfwx_segment_container_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`, `sequence`, `elapsedTime`, `id`, `video`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `sequence`, `elapsedTime`, `id`, `video`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_segment_container`;







DROP TABLE IF EXISTS `vfwx_series_table`;

CREATE TABLE IF NOT EXISTS `vfwx_series_table` (
	`DataObjectId` VARBINARY(16),
	`CollectionId` VARBINARY(16),
	`Collectionsilo` VARBINARY(16),
	`currentSeason` VARCHAR(128), -- 2 
	`originalUse` VARCHAR(128), -- 0
	`originalUse_id` INT NULL, -- 0
	`name` VARCHAR(128), -- 43
	`firstSeason` VARCHAR(128), -- 1
	`firstProductionYear` VARCHAR(128), -- 0
	`id` VARCHAR(128), -- 3
	`language` VARCHAR(128), -- 7
	`language_id` INT NULL, -- 7
	`seasons_silo` VARBINARY(16),
	`seasons_id` VARBINARY(16),
	`performanceClasses` VARCHAR(1024), -- 89
	`segmentTypes` VARCHAR(4096), -- NULL
	`CreatedBy` VARCHAR(128), 
	`Created` timestamp, 
	`ModifiedBy` VARCHAR(128), 
	`Modified` timestamp,
	PRIMARY KEY (`DataObjectId`)
);

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_series_table' and index_name = 'IDX_vfwx_series_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_series_table exists.''', 'CREATE INDEX `IDX_vfwx_series_table` ON `vfwx_series_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo`, `seasons_silo`, `seasons_id` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

CREATE OR REPLACE VIEW `vwf_series`
AS
SELECT *
FROM `vfwx_series_table`;

CREATE OR REPLACE VIEW `vwfx_series`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
fCurrentSeason.`value` as `currentSeason`,
fOriginalUse.`value` as `originalUse_id`,
kvpOriginalUse.`value` as `originalUse`,
fName.`value` as `name`,
fFirstSeason.`value` as `firstSeason`,
fFirstProductionYear.`value` as `firstProductionYear`,
fId.`value`  as `id`,
fLanguage.`value` as `language_id`,
kvpLanguage.`pathLabel` as `language`,
UNHEX(CONCAT(      
              SUBSTRING(REPLACE(LEFT(fSeasons.`value`, 36), '-', ''), 7, 2),
              SUBSTRING(REPLACE(LEFT(fSeasons.`value`, 36), '-', ''), 5, 2),
              SUBSTRING(REPLACE(LEFT(fSeasons.`value`, 36), '-', ''), 3, 2),
              SUBSTRING(REPLACE(LEFT(fSeasons.`value`, 36), '-', ''), 1, 2),
              SUBSTRING(REPLACE(LEFT(fSeasons.`value`, 36), '-', ''), 11, 2),
              SUBSTRING(REPLACE(LEFT(fSeasons.`value`, 36), '-', ''), 9, 2),
              SUBSTRING(REPLACE(LEFT(fSeasons.`value`, 36), '-', ''), 15, 2),
              SUBSTRING(REPLACE(LEFT(fSeasons.`value`, 36), '-', ''), 13, 2),
              SUBSTRING(REPLACE(LEFT(fSeasons.`value`, 36), '-', ''), 17, 17)
       )) as `seasons_silo`,
UNHEX(CONCAT(      
              SUBSTRING(REPLACE(RIGHT(fSeasons.`value`, 36), '-', ''), 7, 2),
              SUBSTRING(REPLACE(RIGHT(fSeasons.`value`, 36), '-', ''), 5, 2),
              SUBSTRING(REPLACE(RIGHT(fSeasons.`value`, 36), '-', ''), 3, 2),
              SUBSTRING(REPLACE(RIGHT(fSeasons.`value`, 36), '-', ''), 1, 2),
              SUBSTRING(REPLACE(RIGHT(fSeasons.`value`, 36), '-', ''), 11, 2),
              SUBSTRING(REPLACE(RIGHT(fSeasons.`value`, 36), '-', ''), 9, 2),
              SUBSTRING(REPLACE(RIGHT(fSeasons.`value`, 36), '-', ''), 15, 2),
              SUBSTRING(REPLACE(RIGHT(fSeasons.`value`, 36), '-', ''), 13, 2),
              SUBSTRING(REPLACE(RIGHT(fSeasons.`value`, 36), '-', ''), 17, 17)
       )) as `seasons_id`,
fPerformanceClasses.`value` as `performanceClasses`,
fSegmentTypes.`value` as `segmentTypes`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fCurrentSeason ON fCurrentSeason.FieldTypeid = UNHEX('171EBE46CA7E11E9BF57129D27A4875A') and fCurrentSeason.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fOriginalUse ON fOriginalUse.FieldTypeid = UNHEX('224867CCCA7C11E9BF57129D27A4875A') and fOriginalUse.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpOriginalUse ON kvpOriginalUse.setId = UNHEX('46AAA7D49F21F8498BD6A0D09A0A90F4') AND kvpOriginalUse.`key` = fOriginalUse.`value`
LEFT OUTER JOIN `Fields` fName ON fName.FieldTypeid = UNHEX('3E2C0B70CA7A11E9BF57129D27A4875A') and fName.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fFirstSeason ON fFirstSeason.FieldTypeid = UNHEX('6D7B0F50CA7B11E9BF57129D27A4875A') and fFirstSeason.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fFirstProductionYear ON fFirstProductionYear.FieldTypeid = UNHEX('7B305DF4CA7B11E9BF57129D27A4875A') and fFirstProductionYear.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fId ON fId.FieldTypeid = UNHEX('862E2ABDCA7911E9BF57129D27A4875A') and fId.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fLanguage ON fLanguage.FieldTypeid = UNHEX('DAC83EF2CAA5B783D7D6F113F457451E') and fLanguage.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `vw_KeyValuePairPath` kvpLanguage ON kvpLanguage.setId = UNHEX('F06D76BF8A364373B82397AC738E68AD') AND kvpLanguage.`key` = IF( fLanguage.`value` REGEXP '^[0-9]+', CAST( SUBSTRING_INDEX( fLanguage.`value`, '|', 1 ) AS UNSIGNED ), NULL )
LEFT OUTER JOIN `Fields` fSeasons ON fSeasons.FieldTypeid = UNHEX('AD444BAACA7E11E9BF57129D27A4875A') and fSeasons.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fPerformanceClasses ON fPerformanceClasses.FieldTypeid = UNHEX('B9857D86CA7F11E9BF57129D27A4875A') and fPerformanceClasses.DataObjectid = dataObjs.id 
LEFT OUTER JOIN `Fields` fSegmentTypes ON fSegmentTypes.FieldTypeid = UNHEX('C3613503CA7D11E9BF57129D27A4875A') and fSegmentTypes.DataObjectid = dataObjs.id 
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('9FE61BC5CA7811E9BF57129D27A4875A')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_series_table`;

INSERT IGNORE INTO `vfwx_series_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`, `currentSeason`, `originalUse`, `originalUse_id`, `name`, `firstSeason`, `firstProductionYear`, `id`, `language`, `language_id`, `seasons_silo`, `seasons_id`, `performanceClasses`, `segmentTypes`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `currentSeason`, `originalUse`, `originalUse_id`, `name`, `firstSeason`, `firstProductionYear`, `id`, `language`, `language_id`, `seasons_silo`, `seasons_id`, `performanceClasses`, `segmentTypes`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_series`;







DROP TABLE IF EXISTS `vfwx_talent_table`;

CREATE TABLE IF NOT EXISTS `vfwx_talent_table` (
	`DataObjectId` VARBINARY(16),
	`CollectionId` VARBINARY(16),
	`Collectionsilo` VARBINARY(16),
	`activity` VARCHAR(128), -- NULL
	`contracts_silo` VARBINARY(16),
	`contracts_id` VARBINARY(16),
	`fname` VARCHAR(128), -- 21
	`guild` VARCHAR(128), -- 8
	`guild_id` INT NULL, -- 8
	`function` VARCHAR(128), -- 8
	`function_id` INT NULL, -- 8
	`lname` VARCHAR(128), -- 20
	`name` VARCHAR(128), -- 38
	`participantId` VARCHAR(128), -- 5
	`profile` VARBINARY(16),
	`publisher` VARCHAR(128), -- 8
	`publisher_id` INT NULL, -- 8
	`season` INT, -- 2
	`series` VARBINARY(16),
	`status` VARCHAR(128),  -- 6
	`status_id` INT NULL,  -- 6
    `aka` VARCHAR(128),
    `aliasFName` VARCHAR(128),
    `aliasLName` VARCHAR(128),
    `email` VARCHAR(128),
    `hireDate` VARCHAR(128),
    `hireType` VARCHAR(128),
    `phone` VARCHAR(128),
    `ipiCae` VARCHAR(128),
    `middleInitial` VARCHAR(128),
    `representatives` VARBINARY(16),
    `beneficiaries` VARBINARY(16),
	`CreatedBy` VARCHAR(128), 
	`Created` timestamp, 
	`ModifiedBy` VARCHAR(128), 
	`Modified` timestamp,
	PRIMARY KEY (`DataObjectId`)
);

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_talent_table' and index_name = 'IDX_vfwx_talent_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_talent_table exists.''', 'CREATE INDEX `IDX_vfwx_talent_table` ON `vfwx_talent_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo`, `contracts_silo`, `contracts_id`, `profile`, `season`, `series` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

CREATE OR REPLACE VIEW `vwf_talent`
AS
SELECT *
FROM `vfwx_talent_table`;

CREATE OR REPLACE VIEW `vwfx_talent`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
fActivity.`value` as `activity`,
UNHEX(CONCAT(      
              SUBSTRING(REPLACE(LEFT(fContracts.`value`, 36), '-', ''), 7, 2),
              SUBSTRING(REPLACE(LEFT(fContracts.`value`, 36), '-', ''), 5, 2),
              SUBSTRING(REPLACE(LEFT(fContracts.`value`, 36), '-', ''), 3, 2),
              SUBSTRING(REPLACE(LEFT(fContracts.`value`, 36), '-', ''), 1, 2),
              SUBSTRING(REPLACE(LEFT(fContracts.`value`, 36), '-', ''), 11, 2),
              SUBSTRING(REPLACE(LEFT(fContracts.`value`, 36), '-', ''), 9, 2),
              SUBSTRING(REPLACE(LEFT(fContracts.`value`, 36), '-', ''), 15, 2),
              SUBSTRING(REPLACE(LEFT(fContracts.`value`, 36), '-', ''), 13, 2),
              SUBSTRING(REPLACE(LEFT(fContracts.`value`, 36), '-', ''), 17, 17)
       )) as `contracts_silo`,
UNHEX(CONCAT(      
              SUBSTRING(REPLACE(RIGHT(fContracts.`value`, 36), '-', ''), 7, 2),
              SUBSTRING(REPLACE(RIGHT(fContracts.`value`, 36), '-', ''), 5, 2),
              SUBSTRING(REPLACE(RIGHT(fContracts.`value`, 36), '-', ''), 3, 2),
              SUBSTRING(REPLACE(RIGHT(fContracts.`value`, 36), '-', ''), 1, 2),
              SUBSTRING(REPLACE(RIGHT(fContracts.`value`, 36), '-', ''), 11, 2),
              SUBSTRING(REPLACE(RIGHT(fContracts.`value`, 36), '-', ''), 9, 2),
              SUBSTRING(REPLACE(RIGHT(fContracts.`value`, 36), '-', ''), 15, 2),
              SUBSTRING(REPLACE(RIGHT(fContracts.`value`, 36), '-', ''), 13, 2),
              SUBSTRING(REPLACE(RIGHT(fContracts.`value`, 36), '-', ''), 17, 17)
       )) as `contracts_id`,
fFname.`value` as `fname`,
fGuild.`value` as `guild_id`,
kvpGuild.`value` as `guild`,
fFunction.`value` as `function_id`,
kvpFunction.`value` as `function`,
fLname.`value` as `lname`,
fName.`value` as `name`,
fParticipantId.`value` as `participantId`,
DotNetToMySqlGuid(fProfile.`value`) as `profile`,
fPublisher.`value` as `publisher_id`,
kvpPublisher.`value` as `publisher`,
fSeason.`value` as `season`,
DotNetToMySqlGuid(fSeries.`value`) as `series`,
fStatus.`value` as `status_id`,
kvpStatus.`value` as `status`,
fAka.`value` as `aka`,
fAliasFName.`value` as `aliasFName`,
fAliasLName.`value` as `aliasLName`,
fEmail.`value` as `email`,
fHireDate.`value` as `hireDate`,
fHireType.`value` as `hireType`,
fPhone.`value` as `phone`,
fIpiCae.`value` as `ipiCae`,
fMiddleInitial.`value` as `middleInitial`,
DotNetToMySqlGuid(RIGHT(fRepresentatives.`value`, 36)) as `representatives`,
DotNetToMySqlGuid(RIGHT(fBeneficiaries.`value`, 36)) as `beneficiaries`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fActivity ON fActivity.FieldTypeid = UNHEX('543C56E5BAC711E9BF57129D27A4875A') and fActivity.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fContracts ON fContracts.FieldTypeid = UNHEX('4FD455F5BAC711E9BF57129D27A4875A') and fContracts.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fFname ON fFname.FieldTypeid = UNHEX('8F48E840BAC611E9BF57129D27A4875A') and fFname.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fGuild ON fGuild.FieldTypeid = UNHEX('81AB5200BAC511E9BF57129D27A4875A') and fGuild.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpGuild ON kvpGuild.setId = UNHEX('A0E79E61BAC511E9BF57129D27A4875A') AND kvpGuild.`key` = fGuild.`value`
LEFT OUTER JOIN `Fields` fFunction ON fFunction.FieldTypeid = UNHEX('AC5B288EBED711E9BF57129D27A4875A') and fFunction.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpFunction ON kvpFunction.setId = UNHEX('2AD77C16BED711E9BF57129D27A4875A') AND kvpFunction.`key` = fFunction.`value`
LEFT OUTER JOIN `Fields` fLname ON fLname.FieldTypeid = UNHEX('77F338A2BAC611E9BF57129D27A4875A') and fLname.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fName ON fName.FieldTypeid = UNHEX('9944AECDBAC611E9BF57129D27A4875A') and fName.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fParticipantId ON fParticipantId.FieldTypeid = UNHEX('8E3441DBBAC511E9BF57129D27A4875A') and fParticipantId.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fProfile ON fProfile.FieldTypeid = UNHEX('5838CEF4BAC711E9BF57129D27A4875A') and fProfile.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPublisher ON fPublisher.FieldTypeid = UNHEX('371331724F4F11EABF57129D27A4875A') and fPublisher.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpPublisher ON kvpPublisher.setId = UNHEX('96B09F06476611EABF57129D27A4875A') AND kvpPublisher.`key` = fPublisher.`value`
LEFT OUTER JOIN `Fields` fSeason ON fSeason.FieldTypeid = UNHEX('9A580C71BAC511E9BF57129D27A4875A') and fSeason.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fSeries ON fSeries.FieldTypeid = UNHEX('9464E55EBAC511E9BF57129D27A4875A') and fSeries.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fStatus ON fStatus.FieldTypeid = UNHEX('38260468BECF11E9BF57129D27A4875A') and fStatus.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpStatus ON kvpStatus.setId = UNHEX('5B4A6970BECF11E9BF57129D27A4875A') AND kvpStatus.`key` = fStatus.`value`
LEFT OUTER JOIN `Fields` fAka ON fAka.FieldTypeid = UNHEX('0589B663A83711EBA705126CC98F7A19') and fAka.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fAliasFName ON fAliasFName.FieldTypeid = UNHEX('FC694EC4A83611EBA705126CC98F7A19') and fAliasFName.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fAliasLName ON fAliasLName.FieldTypeid = UNHEX('0106DA17A83711EBA705126CC98F7A19') and fAliasLName.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fEmail ON fEmail.FieldTypeid = UNHEX('F1174D7DA84311EBA705126CC98F7A19') and fEmail.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fHireDate ON fHireDate.FieldTypeid = UNHEX('DE477C40A83B11EBA705126CC98F7A19') and fHireDate.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fHireType ON fHireType.FieldTypeid = UNHEX('E3DBAB3EA83611EBA705126CC98F7A19') and fHireType.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fPhone ON fPhone.FieldTypeid = UNHEX('0FB4B41AA84411EBA705126CC98F7A19') and fPhone.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fIpiCae ON fIpiCae.FieldTypeid = UNHEX('EC25DFCD832811EAA41E121E89D0A793') and fIpiCae.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fMiddleInitial ON fMiddleInitial.FieldTypeid = UNHEX('E812F04EA83611EBA705126CC98F7A19') and fMiddleInitial.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fRepresentatives ON fRepresentatives.FieldTypeid = UNHEX('250C30FFA83F11EBA705126CC98F7A19') and fRepresentatives.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fBeneficiaries ON fBeneficiaries.FieldTypeid = UNHEX('5CE9AF7EA83E11EBA705126CC98F7A19') and fBeneficiaries.DataObjectid = dataObjs.id
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('DA63CDD5BAC311E9BF57129D27A4875A')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_talent_table`;




INSERT IGNORE INTO `vfwx_talent_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`, `activity`, `contracts_silo`, `contracts_id`, `fname`, `guild`, `guild_id`, `function`, `function_id`, `lname`, `name`, `participantId`, `profile`, `publisher`, `publisher_id`, `season`, `series`, `status`, `status_id`, `aka`, `aliasFName`, `aliasLName`, `email`, `hireDate`, `hireType`, `phone`, `ipiCae`, `middleInitial`, `representatives`, `beneficiaries`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `activity`, `contracts_silo`, `contracts_id`, `fname`, `guild`, `guild_id`, `function`, `function_id`, `lname`, `name`, `participantId`, `profile`, `publisher`, `publisher_id`, `season`, `series`, `status`, `status_id`, `aka`, `aliasFName`, `aliasLName`, `email`, `hireDate`, `hireType`, `phone`, `ipiCae`, `middleInitial`, `representatives`, `beneficiaries`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_talent`;













DROP TABLE IF EXISTS `vfwx_versions_table`;

CREATE TABLE IF NOT EXISTS `vfwx_versions_table` (
	`DataObjectId` VARBINARY(16),
	`CollectionId` VARBINARY(16),
	`Collectionsilo` VARBINARY(16),
	`VersionType` INT, -- (episode, audio asset (segment), video asset (segment), home video)
	`VersionCollectionID` VARBINARY(16),  -- Tie each version to its parent collection the movie title
    `OriginalAudioID` VARBINARY(16), -- optional, used for audio versions only
	`OriginalVideoID` VARBINARY(16), -- optional, used for video versions only
	`DistributionID` VARBINARY(16), -- Tie each versions to its distribution order
	`SAMID` VARCHAR(32), -- Tie each version to physical file in curator
	`Language` VARCHAR(128), -- From CV
	`VersionStatus` INT, -- (previous collection workflow status should be assigned at Version level)
	`TechNotes` VARCHAR(2048), -- Specs on this version / langu
	`rundown_silo` VARBINARY(16),
    `rundown_id` VARBINARY(16),
    `DistributorID` VARCHAR(8),
	`Distributor` VARCHAR(128),
    `Platform` VARCHAR(128),
    `PlatformDescription` VARCHAR(128),
    `IsCanonical` VARCHAR(10),
	`CreatedBy` VARCHAR(128),  
	`Created` timestamp, 
	`ModifiedBy` VARCHAR(128), 
	`Modified` timestamp,
	PRIMARY KEY (`DataObjectId`)
);

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_versions_table' and index_name = 'IDX_vfwx_versions_table' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_versions_table exists.''', 'CREATE INDEX `IDX_vfwx_versions_table` ON `vfwx_versions_table` ( `DataObjectId`, `CollectionId`, `Collectionsilo` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

CREATE OR REPLACE VIEW `vwf_versions`
AS
SELECT *
FROM `vfwx_versions_table`;

CREATE OR REPLACE  VIEW `vwfx_versions`
AS
SELECT
dataObjs.id as `DataObjectId`,
dataObjs.Collectionid as `CollectionId`,
dataObjs.Collectionsilo as `Collectionsilo`,
fVersionId.`value` as `VersionId`,
fVersionType.`value` as `VersionType`,
DotNetToMySqlGuid(fCollectionID.`value`) as `VersionCollectionID`,
fOriginalAudioID.`value` as `OriginalAudioID`,
fOriginalVideoID.`value` as `OriginalVideoID`,
DotNetToMySqlGuid(fDistributionID.`value`) as `DistributionID`,
fSAMID.`value` as `SAMID`,
IF( REPLACE(REPLACE(fLanguage.`value`, ']', ''), '[', '') != '', REPLACE(REPLACE(fLanguage.`value`, ']', ''), '[', ''), NULL) as `Language`,
fVersionStatus.`value` as `VersionStatus`,
fTechNotes.`value` as `TechNotes`,
UNHEX(CONCAT(      
              SUBSTRING(REPLACE(LEFT(fRundown.`value`, 36), '-', ''), 7, 2),
              SUBSTRING(REPLACE(LEFT(fRundown.`value`, 36), '-', ''), 5, 2),
              SUBSTRING(REPLACE(LEFT(fRundown.`value`, 36), '-', ''), 3, 2),
              SUBSTRING(REPLACE(LEFT(fRundown.`value`, 36), '-', ''), 1, 2),
              SUBSTRING(REPLACE(LEFT(fRundown.`value`, 36), '-', ''), 11, 2),
              SUBSTRING(REPLACE(LEFT(fRundown.`value`, 36), '-', ''), 9, 2),
              SUBSTRING(REPLACE(LEFT(fRundown.`value`, 36), '-', ''), 15, 2),
              SUBSTRING(REPLACE(LEFT(fRundown.`value`, 36), '-', ''), 13, 2),
              SUBSTRING(REPLACE(LEFT(fRundown.`value`, 36), '-', ''), 17, 17)
       )) as `rundown_silo`,
UNHEX(CONCAT(      
              SUBSTRING(REPLACE(RIGHT(fRundown.`value`, 36), '-', ''), 7, 2),
              SUBSTRING(REPLACE(RIGHT(fRundown.`value`, 36), '-', ''), 5, 2),
              SUBSTRING(REPLACE(RIGHT(fRundown.`value`, 36), '-', ''), 3, 2),
              SUBSTRING(REPLACE(RIGHT(fRundown.`value`, 36), '-', ''), 1, 2),
              SUBSTRING(REPLACE(RIGHT(fRundown.`value`, 36), '-', ''), 11, 2),
              SUBSTRING(REPLACE(RIGHT(fRundown.`value`, 36), '-', ''), 9, 2),
              SUBSTRING(REPLACE(RIGHT(fRundown.`value`, 36), '-', ''), 15, 2),
              SUBSTRING(REPLACE(RIGHT(fRundown.`value`, 36), '-', ''), 13, 2),
              SUBSTRING(REPLACE(RIGHT(fRundown.`value`, 36), '-', ''), 17, 17)
       )) as `rundown_id`,
fDistributorId.`value` as `DistributorID`,
fDistributorName.`value` as `Distributor`,
fPlatform.`value` as `Platform`,
kvpPlatform.`value` as `PlatformDescription`,
fIsCanonical.`value` as `IsCanonical`,
dataObjs.`CreatedBy`, 
dataObjs.`Created`, 
dataObjs.`ModifiedBy`, 
dataObjs.`Modified`
FROM DataObjects dataObjs
LEFT OUTER JOIN `Fields` fVersionId ON fVersionId.FieldTypeid = UNHEX('6791DDBBAFED11EAA41E121E89D0A793') and fVersionId.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fVersionType ON fVersionType.FieldTypeid = UNHEX('875B583FB66E56458BD72BFE99E104A2') and fVersionType.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fCollectionID ON fCollectionID.FieldTypeid = UNHEX('B8F057734EC8FE4A863BA984FE1F1D57') and fCollectionID.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fOriginalAudioID ON fOriginalAudioID.FieldTypeid = UNHEX('59F19B82ADD482479B4AD09516ED36F6') and fOriginalAudioID.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fOriginalVideoID ON fOriginalVideoID.FieldTypeid = UNHEX('5C8C283B70E7F84784FA175172D5F9FF') and fOriginalVideoID.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fDistributionID ON fDistributionID.FieldTypeid = UNHEX('262AB8EC5D664F448C2A66ADB1156126') and fDistributionID.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fSAMID ON fSAMID.FieldTypeid = UNHEX('7A07F5B8C0BBD046BA4E34421AE8B876') and fSAMID.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fLanguage ON fLanguage.FieldTypeid = UNHEX('026FC1493B72E6D0C5E3B05C7893C096') and fLanguage.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fVersionStatus ON fVersionStatus.FieldTypeid = UNHEX('44CFE435BD0C6C4291E8DBF548990271') and fVersionStatus.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fTechNotes ON fTechNotes.FieldTypeid = UNHEX('95F6B131614CDA4B96E5F9A288780AF3') and fTechNotes.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fRundown ON fRundown.FieldTypeid = UNHEX('13789E25C11B6D4C9881F0D2F8097B23') and fRundown.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fDistributor ON fDistributor.FieldTypeid = UNHEX('C8654165B9B511EAA41E121E89D0A793') and fDistributor.DataObjectid = dataObjs.id
LEFT OUTER JOIN `Fields` fDistributorId ON fDistributor.`value` = fDistributorId.DotNetDataObjectid AND fDistributorId.FieldTypeid = UNHEX('50D3106DD24F324183B771652E06C4E4')
LEFT OUTER JOIN `Fields` fDistributorName ON fDistributor.`value` = fDistributorName.DotNetDataObjectid AND fDistributorName.FieldTypeid = UNHEX('25C8067EC5BAD540969E1649BA3EF2D1')
LEFT OUTER JOIN `Fields` fPlatform ON fPlatform.FieldTypeid = UNHEX('8BEFB308B9B611EAA41E121E89D0A793') and fPlatform.DataObjectid = dataObjs.id
LEFT OUTER JOIN `KeyValuePair` kvpPlatform ON kvpPlatform.setId = UNHEX('46AAA7D49F21F8498BD6A0D09A0A90F4') AND kvpPlatform.`key` = fPlatform.`value`
LEFT OUTER JOIN `Fields` fIsCanonical ON fIsCanonical.FieldTypeid = UNHEX('048FB605193F11EBA41E121E89D0A793') and fIsCanonical.DataObjectid = dataObjs.id
WHERE dataObjs.status = 1
AND dataObjs.templateId = UNHEX('7533E3690440C243A50F957B13280E5D')
AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

TRUNCATE TABLE `vfwx_versions_table`;

INSERT IGNORE INTO `vfwx_versions_table`
( `DataObjectId`, `CollectionId`, `Collectionsilo`, `VersionType`, `VersionCollectionID`, `OriginalAudioID`, `OriginalVideoID`, `DistributionID`, `SAMID`, `Language`, `VersionStatus`, `TechNotes`, `rundown_silo`, `rundown_id`, `DistributorID`, `Distributor`, `Platform`, `PlatformDescription`, `isCanonical`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `VersionType`, `VersionCollectionID`, `OriginalAudioID`, `OriginalVideoID`, `DistributionID`, `SAMID`, `Language`, `VersionStatus`, `TechNotes`, `rundown_silo`, `rundown_id`, `DistributorID`, `Distributor`, `Platform`, `PlatformDescription`, `isCanonical`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
FROM `vwfx_versions`;


















CREATE OR REPLACE VIEW `vwf_characters`
AS
SELECT 
`id` as `id`,
CAST( `name` as CHAR(255) ) as `name`,
`isKeyCharacter` as `isKeyCharacter`,
`isNonCharacter` as `isNonCharacter`,
`isActive` as `isActive`
FROM Roles;


set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_audio_table' and index_name = 'IDX_vfwx_audio_table_contributors' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_audio_table_contributors exists.''', 'CREATE INDEX `IDX_vfwx_audio_table_contributors` ON `vfwx_audio_table` (`contributors_silo`, `contributors_id`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;





set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_audio_contributor_table' and index_name = 'IDX_vfwx_audio_contributor_table_collection' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_audio_contributor_table_collection exists.''', 'CREATE INDEX `IDX_vfwx_audio_contributor_table_collection` ON `vfwx_audio_contributor_table` (`Collectionsilo`, `CollectionId`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_audio_contributor_table' and index_name = 'IDX_vfwx_audio_contributor_table_contributor' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_audio_contributor_table_contributor exists.''', 'CREATE INDEX `IDX_vfwx_audio_contributor_table_contributor` ON `vfwx_audio_contributor_table` (`contributor`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_audio_container_table' and index_name = 'IDX_vfwx_audio_container_table_collection' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_audio_container_table_collection exists.''', 'CREATE INDEX `IDX_vfwx_audio_container_table_collection` ON `vfwx_audio_container_table` (`CollectionId`, `Collectionsilo`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_audio_container_table' and index_name = 'IDX_vfwx_audio_container_table_audio' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_audio_container_table_audio exists.''', 'CREATE INDEX `IDX_vfwx_audio_container_table_audio` ON `vfwx_audio_container_table` (`audio`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;






set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_segment_container_table' and index_name = 'IDX_vfwx_segment_container_table_video' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_segment_container_table_video exists.''', 'CREATE INDEX `IDX_vfwx_segment_container_table_video` ON `vfwx_segment_container_table` (`video`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;


set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_segment_container_table' and index_name = 'IDX_vfwx_segment_container_table_collection' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_segment_container_table_collection exists.''', 'CREATE INDEX `IDX_vfwx_segment_container_table_collection` ON `vfwx_segment_container_table` (`Collectionsilo`, `Collectionid`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;





set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_versions_table' and index_name = 'IDX_vfwx_versions_table_rundown' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_versions_table_rundown exists.''', 'CREATE INDEX `IDX_vfwx_versions_table_rundown` ON `vfwx_versions_table` (`rundown_silo`, `rundown_id`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;




set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_segments_table' and index_name = 'IDX_vfwx_segments_table_audio' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_segments_table_audio exists.''', 'CREATE INDEX `IDX_vfwx_segments_table_audio` ON `vfwx_segments_table` (`audio_silo`, `audio_id`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;


set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_segments_table' and index_name = 'IDX_vfwx_segments_table_roles' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_segments_table_roles exists.''', 'CREATE INDEX `IDX_vfwx_segments_table_roles` ON `vfwx_segments_table` (`roles`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;






set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_versions_table' and index_name = 'IDX_vfwx_versions_table_collection' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_versions_table_collection exists.''', 'CREATE INDEX `IDX_vfwx_versions_table_collection` ON `vfwx_versions_table` (`CollectionId`, `Collectionsilo`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_versions_table' and index_name = 'IDX_vfwx_versions_table_rundown' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_versions_table_rundown exists.''', 'CREATE INDEX `IDX_vfwx_versions_table_rundown` ON `vfwx_versions_table` (`rundown_silo`, `rundown_id`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_versions_table' and index_name = 'IDX_vfwx_versions_table_samid' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_versions_table_samid exists.''', 'CREATE INDEX `IDX_vfwx_versions_table_samid` ON `vfwx_versions_table` (`samid`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;



set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_episodes_table' and index_name = 'IDX_vfwx_episodes_table_collection' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_episodes_table_collection exists.''', 'CREATE INDEX `IDX_vfwx_episodes_table_collection` ON `vfwx_episodes_table` (`CollectionId`, `Collectionsilo`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;


set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_episodes_table' and index_name = 'IDX_vfwx_episodes_table_series' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_episodes_table_series exists.''', 'CREATE INDEX `IDX_vfwx_episodes_table_series` ON `vfwx_episodes_table` (`series`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;





set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_participant_container_table' and index_name = 'IDX_vfwx_participant_container_table_collection' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_participant_container_table_collection exists.''', 'CREATE INDEX `IDX_vfwx_participant_container_table_collection` ON `vfwx_participant_container_table` (`CollectionId`, `Collectionsilo`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_participant_container_table' and index_name = 'IDX_vfwx_participant_container_table_participant' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_participant_container_table_participant exists.''', 'CREATE INDEX `IDX_vfwx_participant_container_table_participant` ON `vfwx_participant_container_table` (`participant`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;



set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_roles_table' and index_name = 'IDX_vfwx_roles_table_participant_keyCharacters' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_roles_table_participant_keyCharacters exists.''', 'CREATE INDEX `IDX_vfwx_roles_table_participant_keyCharacters` ON `vfwx_roles_table` (`keyCharacters_id`, `keyCharacters_silo` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;


set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_roles_table' and index_name = 'IDX_vfwx_roles_table_participant_roles' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_roles_table_participant_roles exists.''', 'CREATE INDEX `IDX_vfwx_roles_table_participant_roles` ON `vfwx_roles_table` (`roles_id`, `roles_silo` ) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;




set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_episodes_table' and index_name = 'IDX_vfwx_episodes_table_distributions' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_episodes_table_distributions exists.''', 'CREATE INDEX `IDX_vfwx_episodes_table_distributions` ON `vfwx_episodes_table` (`distributions_silo`, `distributions_id`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;


set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_episodes_table' and index_name = 'IDX_vfwx_episodes_table_series' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_episodes_table_series exists.''', 'CREATE INDEX `IDX_vfwx_episodes_table_series` ON `vfwx_episodes_table` (`series`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;




set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_contract_table' and index_name = 'IDX_vfwx_contract_table_id' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_contract_table_id exists.''', 'CREATE INDEX `IDX_vfwx_contract_table_id` ON `vfwx_contract_table` (`id`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;




set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_distribution_table' and index_name = 'IDX_vfwx_distribution_table_collection' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_distribution_table_collection exists.''', 'CREATE INDEX `IDX_vfwx_distribution_table_collection` ON `vfwx_distribution_table` (`CollectionId`, `Collectionsilo`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;

set @x := (select count(*) from information_schema.statistics where table_name = 'vfwx_distribution_table' and index_name = 'IDX_vfwx_distribution_table_samid' and table_schema = database());
set @sql := if( @x > 0, 'select ''IDX_vfwx_distribution_table_samid exists.''', 'CREATE INDEX `IDX_vfwx_distribution_table_samid` ON `vfwx_distribution_table` (`samid`) USING BTREE;');
PREPARE stmt FROM @sql;
EXECUTE stmt;



CREATE TABLE IF NOT EXISTS `vfwx_db_job_status` (
    `RowID` BIGINT NOT NULL AUTO_INCREMENT,
    `Job` CHAR(128),
    `Action` CHAR(128),
    `Timestamp` timestamp,
    PRIMARY KEY (`RowID`)
);





COMMIT;
