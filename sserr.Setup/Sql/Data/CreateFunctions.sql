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

