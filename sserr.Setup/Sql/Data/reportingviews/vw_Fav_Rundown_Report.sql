DROP PROCEDURE IF EXISTS `vwfx_fav_rundown_report_for_all_series`;
DROP PROCEDURE IF EXISTS `vwfx_fav_rundown_report_for_all_production_types`;
DROP PROCEDURE IF EXISTS `vwfx_fav_rundown_report_for_all_shows`;
DROP PROCEDURE IF EXISTS `vwfx_fav_rundown_report_by_show_list`;
DROP PROCEDURE IF EXISTS `vwfx_fav_rundown_report_for_temp`;

DROP TABLE IF EXISTS `vwfx_rundown_report_table`;

CREATE TABLE IF NOT EXISTS `vwfx_rundown_report_table` (
	  `Series` VARCHAR(310),
      `Show` VARCHAR(40),
      `ProductionType` VARCHAR(300), 
      `Title` VARCHAR(790),
      `No.` VARCHAR(40),
	  `episodeSeason` VARCHAR(40),
      `Segment` VARCHAR(950),
      `SegmentType` VARCHAR(290),
      `ProdNumber` VARCHAR(90),
      `Song` VARCHAR(10),
      `Music` VARCHAR(10),
      `Elapsed` VARCHAR(80), 
      `Accum` VARCHAR(80),
      `Status` VARCHAR(60),
      `Type` VARCHAR(290),
      `Chars` VARCHAR(1950)
	);

CREATE OR REPLACE VIEW `vwf_rundown_report`
AS
SELECT *
FROM `vwfx_rundown_report_table`;


DELIMITER //
CREATE PROCEDURE `vwfx_fav_rundown_report_for_all_series` ()
BEGIN
	DECLARE series_name TEXT;
	DECLARE p2 TEXT;
	DECLARE p3 TEXT;
	DECLARE p4 INT;

	SET SESSION group_concat_max_len = 18446744073709551615;

	CREATE TABLE IF NOT EXISTS `vwfx_rundown_report_calls` (
	  `CallText` TEXT
	);

	TRUNCATE TABLE `vwfx_rundown_report_calls`;

	TRUNCATE TABLE `vwfx_rundown_report_table`;

	SET series_name = (SELECT GROUP_CONCAT(DISTINCT(REPLACE(ser.name, '''', '''''')) SEPARATOR ';')
						FROM vwf_series ser);

	SET p2 = series_name;

 label1: LOOP
    SET p4 = POSITION( ';' IN p2 );
    
    IF p4 != 0 THEN
		SET p3 = SUBSTRING_INDEX( p2, ';', 1 );
		SET p2 = SUBSTRING( p2, p4 + 1 );
    ELSE
		SET p3 = p2;
    END IF;
    
	IF p3 IS NOT NULL THEN
		SET @all_series = CONCAT('CALL vwfx_fav_rundown_report_for_all_production_types( ''', p3, ''' );');

		INSERT INTO vwfx_rundown_report_calls ( `CallText` ) VALUES ( @all_series );

		PREPARE all_series_stmt1 FROM @all_series;
		EXECUTE all_series_stmt1;
		DEALLOCATE PREPARE all_series_stmt1;
	END IF;

    IF p4 != 0 THEN
		ITERATE label1;
    END IF;

    LEAVE label1;
  END LOOP label1;
END//
DELIMITER ;



DELIMITER //
CREATE PROCEDURE `vwfx_fav_rundown_report_for_all_production_types` (IN series_name varchar(128))
BEGIN
	DECLARE productionType TEXT;
	DECLARE p2 TEXT;
	DECLARE p3 TEXT;
	DECLARE p4 INT;

	SET productionType = ( SELECT GROUP_CONCAT(DISTINCT(e.productionType))
							FROM vwf_episodes e
							INNER JOIN vwf_series ser ON e.series = ser.DataObjectid
							WHERE ser.name = series_name );

	SET p2 = productionType;

 label1: LOOP
    SET p4 = POSITION( ',' IN p2 );
    
    IF p4 != 0 THEN
		SET p3 = SUBSTRING_INDEX( p2, ',', 1 );
		SET p2 = SUBSTRING( p2, p4 + 1 );
    ELSE
		SET p3 = p2;
    END IF;
    
	IF p3 IS NOT NULL THEN
		SET @all_production_types = CONCAT('CALL vwfx_fav_rundown_report_for_all_shows( ''', series_name ,''', ''', p3 ,''' );');

		PREPARE all_production_types_stmt1 FROM @all_production_types;
		EXECUTE all_production_types_stmt1;
		DEALLOCATE PREPARE all_production_types_stmt1;
	END IF;

    IF p4 != 0 THEN
		ITERATE label1;
    END IF;

    LEAVE label1;
  END LOOP label1;
	

END//
DELIMITER ;



DELIMITER //
CREATE PROCEDURE `vwfx_fav_rundown_report_for_all_shows` (IN series_name varchar(128), IN productionType varchar(128))
BEGIN
	DECLARE showList TEXT;

	SET showList = (SELECT GROUP_CONCAT(e.showNumber)
	FROM vwf_episodes e
	INNER JOIN vwf_series ser ON e.series = ser.DataObjectid
	WHERE ser.name = series_name AND e.productionType = productionType );

	CALL `vwfx_fav_rundown_report_by_show_list`( series_name, productionType, showList );

END//
DELIMITER ;



DELIMITER //
CREATE PROCEDURE `vwfx_fav_rundown_report_by_show_list` (IN series_name varchar(128), IN productionType varchar(128), IN showlist TEXT)
BEGIN
	DECLARE p2 TEXT;
	DECLARE p3 TEXT;
	DECLARE p4 INT;

    SET p2 = showlist;

 label1: LOOP
    SET p4 = POSITION( ',' IN p2 );
    
    IF p4 != 0 THEN
		SET p3 = SUBSTRING_INDEX( p2, ',', 1 );
		SET p2 = SUBSTRING( p2, p4 + 1 );
    ELSE
		SET p3 = p2;
    END IF;
    
	IF p3 IS NOT NULL THEN
		SET @by_show_list = CONCAT('CALL vwfx_fav_rundown_report_for_temp( ''', series_name ,''', ''', productionType ,''', ', p3 ,' );');

		PREPARE by_show_list_stmt1 FROM @by_show_list;
		EXECUTE by_show_list_stmt1;
		DEALLOCATE PREPARE by_show_list_stmt1;
	END IF;

    IF p4 != 0 THEN
		ITERATE label1;
    END IF;

    LEAVE label1;
  END LOOP label1;
END//
DELIMITER ;


DELIMITER $$
CREATE DEFINER=`admin`@`%` PROCEDURE `vwfx_fav_rundown_report_for_temp`(IN series_name varchar(128), IN productionType varchar(128), IN showNumber INT)
BEGIN

	INSERT INTO `vwfx_rundown_report_table`
    (`Series`, `Show`, `ProductionType`, `Title`, `No.`, `EpisodeSeason`, `Segment`, `SegmentType`, `ProdNumber`, `Song`, `Music`, `Elapsed`, `Accum`, `Status`, `Type`, `Chars`)
	SELECT
	fav.`Series`,
	fav.`Show`,
	fav.`ProductionType`,
	fav.`Title`,
	fav.`No.`,
	fav.`EpisodeSeason`,
	fav.`Segment`,
	fav.`SegmentType`,
	fav.`ProdNumber`,
	fav.`Song`,
	fav.`Music`,
	fav.`Elapsed`,
	CONCAT( 
			LPAD( fav.`cumulative_seconds` DIV (60 * 60), 2, '0'), ":",
			LPAD( fav.`cumulative_seconds` DIV 60, 2, '0'), ":",
			LPAD( MOD( fav.`cumulative_seconds`, 60 ) , 2, '0')
		) as `Accum`,
	fav.`Status`,
	fav.`Type`,
	fav.`Chars`
	FROM
	(
		SELECT
		a.`Series`,
		a.`Show`,
		a.`ProductionType`,
		a.`Title`,
		a.`No.`,
		a.`EpisodeSeason`,
		a.`Segment`,
		a.`SegmentType`,
		a.`ProdNumber`,
		a.`Song`,
		a.`Music`,
		a.`Elapsed`,
		@running_total := @running_total + a.`elapsed_seconds` AS `cumulative_seconds`,
		a.`Status`,
		a.`Type`,
		a.`Chars`
		FROM
		(
			SELECT
			ser.name as `Series`,
			e.`showNumber` as `Show`,
			e.`productionType` as `ProductionType`,
			e.`title` as `Title`,
			sc.`sequence` * 1 as `No.`,
			e.`season` as `EpisodeSeason`,
			s.`title` as `Segment`,
			s.`segmentType` as `SegmentType`,
			CONCAT(s.`season`, ' - ', s.`itemNo`) as `ProdNumber`,
			IF( s.`hasSong` = 'true', 'Y', 'N') as `Song`,
			IF(s.`hasMusic` = 'true', 'Y', 'N') as `Music`,
			sc.`elapsedTime` as `Elapsed`,
				( SUBSTRING_INDEX(sc.`elapsedTime`, ":", 1) * 60 * 60 ) +
				( SUBSTRING_INDEX( SUBSTRING_INDEX(sc.`elapsedTime`, ":", -2), ":", 1) * 60 ) +
				( SUBSTRING_INDEX(sc.`elapsedTime`, ":", -1) * 1 ) as `elapsed_seconds`,
			s.`status` as `Status`,
			s.`segmentType` as `Type`,
			(  
				SELECT GROUP_CONCAT(DISTINCT(pc.`character`) SEPARATOR '\t')
				FROM vwf_roles rol
				INNER JOIN vwf_participant_container pc ON rol.`keyCharacters_silo` = pc.`Collectionsilo` AND rol.`keyCharacters_id` = pc.`CollectionId`
				WHERE (pc.`function` = 'CAST/MUPPET' OR pc.`function` = 'CELEBRITY') AND rol.`DataObjectId` = s.`roles`
			) as `Chars`
			FROM vwf_episodes e
			INNER JOIN vwf_segment_container sc ON sc.`Collectionsilo` = e.`rundown_silo` AND sc.`CollectionId` = e.`rundown_id`
			INNER JOIN vwf_segments s on sc.`video` = s.`DataObjectid`
			INNER JOIN vwf_series ser ON s.series = ser.DataObjectid
			WHERE e.`productionType` = productionType AND e.`showNumber` = showNumber AND ser.name = series_name
			ORDER BY `No.`
		) as a
		JOIN (SELECT @running_total:=0) r
	) as fav;
END$$
DELIMITER ;







