DROP PROCEDURE IF EXISTS `vwfx_music_cue_sheet_for_all_series`;
DROP PROCEDURE IF EXISTS `vwfx_music_cue_sheet_for_all_production_types`;
DROP PROCEDURE IF EXISTS `vwfx_music_cue_sheet_for_all_shows`;
DROP PROCEDURE IF EXISTS `wvfx_music_cue_sheet_by_show_list`;
DROP PROCEDURE IF EXISTS `vwfx_music_cue_sheet_for_temp`;

DROP PROCEDURE IF EXISTS music_cue_sheet_report;
DROP PROCEDURE IF EXISTS music_cue_sheet_report_by_season;
DROP PROCEDURE IF EXISTS music_cue_sheet_report_by_show_list;
DROP PROCEDURE IF EXISTS music_cue_sheet_report_for_temp;
DROP PROCEDURE IF EXISTS music_get_musician_data_by_music_id_and_segment_id;

-- DROP TABLE IF EXISTS `music_cue_sheet_temp_temp`;

-- DROP TABLE IF EXISTS `vwfx_music_cue_sheet_report_table`;

CREATE TABLE IF NOT EXISTS `vwfx_music_cue_sheet_report_table` (
	  `Series` VARCHAR(130),
      `ShowNumber` VARCHAR(40),
	  `ShowTitle` VARCHAR(550),
      `ProductionType` VARCHAR(300), 
	  `episodeSeason` VARCHAR(40),
	  `segmentTitle`  VARCHAR(790),
      `recordedtime` VARCHAR(80),
      `broadcastseason` VARCHAR(40),
      `MusicTitle` VARCHAR(1170),
      `Usage` VARCHAR(270),
      `Source` VARCHAR(150),
      `Time` VARCHAR(80),
      `CTW` VARCHAR(20),
      `ProdNo` VARCHAR(40),
      `SEQ` VARCHAR(40), 
      `Class` VARCHAR(250),
      `Musician` VARCHAR(290),
      `Publishers` VARCHAR(300),
      `PRA` VARCHAR(60),
	  `musicId` VARCHAR(50)
	);

CREATE OR REPLACE VIEW `vwf_music_cue_sheet_report`
AS
SELECT *
FROM `vwfx_music_cue_sheet_report_table`;













DELIMITER //
CREATE PROCEDURE `vwfx_music_cue_sheet_for_all_series` ()
BEGIN
	DECLARE series_name TEXT;
	DECLARE p2 TEXT;
	DECLARE p3 TEXT;
	DECLARE p4 INT;

	SET SESSION group_concat_max_len = 18446744073709551615;

	CREATE TABLE IF NOT EXISTS `vwfx_music_cue_sheet_report_calls` (
	  `CallText` TEXT
	);

	-- TRUNCATE TABLE `vwfx_music_cue_sheet_report_calls`;

	-- TRUNCATE TABLE `vwfx_music_cue_sheet_report_table`;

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
		SET @all_series = CONCAT('CALL vwfx_music_cue_sheet_for_all_production_types( ''', p3, ''' );');

		INSERT INTO vwfx_music_cue_sheet_report_calls ( `CallText` ) VALUES ( @all_series );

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
CREATE PROCEDURE `vwfx_music_cue_sheet_for_all_production_types` (IN series_name varchar(128))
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
		SET @all_production_types = CONCAT('CALL vwfx_music_cue_sheet_for_all_shows( ''', series_name ,''', ''', p3 ,''' );');

		INSERT INTO vwfx_music_cue_sheet_report_calls ( `CallText` ) VALUES ( @all_production_types );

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
CREATE PROCEDURE `vwfx_music_cue_sheet_for_all_shows` (IN series_name varchar(128), IN productionType varchar(128))
BEGIN
	DECLARE showList TEXT;

	SET showList = (SELECT GROUP_CONCAT(e.showNumber)
	FROM vwf_episodes e
	INNER JOIN vwf_series ser ON e.series = ser.DataObjectid
	WHERE ser.name = series_name AND e.productionType = productionType );

	CALL `wvfx_music_cue_sheet_by_show_list`( series_name, productionType, showList );

END//
DELIMITER ;





















DELIMITER //
CREATE PROCEDURE `wvfx_music_cue_sheet_by_show_list` (IN series_name varchar(128), IN productionType varchar(128), IN showlist TEXT)
BEGIN

SET @p2 = showlist;

 label1: LOOP
    SET @p4 = POSITION( ',' IN @p2 );
    
    IF @p4 != 0 THEN
		SET @p3 = SUBSTRING_INDEX( @p2, ',', 1 );
		SET @p2 = SUBSTRING( @p2, @p4 + 1 );
    ELSE
		SET @p3 = @p2;
    END IF;
    
	if( @p3 IS NOT NULL AND @p3 != '' ) THEN
		SET @s = CONCAT('CALL vwfx_music_cue_sheet_for_temp( ''', series_name ,''', ''', productionType ,''', ', @p3 ,' );');

		IF NOT EXISTS (SELECT 1 FROM vwfx_music_cue_sheet_report_calls WHERE `CallText` = @s) THEN

			INSERT INTO vwfx_music_cue_sheet_report_calls ( `CallText` ) VALUES ( @s );

			PREPARE stmt1 FROM @s;
			EXECUTE stmt1;
			DEALLOCATE PREPARE stmt1;

		END IF;
	END IF;

    IF @p4 != 0 THEN
		ITERATE label1;
    END IF;

    LEAVE label1;
  END LOOP label1;

END//
DELIMITER ;


DELIMITER $$
CREATE DEFINER=`admin`@`%` PROCEDURE `vwfx_music_cue_sheet_for_temp`(IN series_name varchar(128), IN productionType varchar(128), IN showNumber INT)
BEGIN

	INSERT INTO `vwfx_music_cue_sheet_report_table`
    (`Series`, `ShowNumber`, `ShowTitle`, `ProductionType`, `episodeSeason`, `segmentTitle`, `recordedtime`, `broadcastseason`, `MusicTitle`, `Usage`, `Source`, `Time`, `CTW`, `ProdNo`, `SEQ`, `Class`, `Musician`, `Publishers`, `PRA`, `musicId` )
    SELECT 
	ser.name as `Series`,
	e.`showNumber` as `ShowNumber`, 
    e.`title` as `ShowTitle`,
	e.`productionType` as `ProductionType`,
	e.`season` as `episodeSeason`,
	s.`title` as `segmentTitle`,
    a.`recordedTime` as `recordedtime`,
    e.`season` as `broadcastseason`,
	a.`title` as `MusicTitle`, 
	a.`usage` as `Usage`, 
	a.`source` as `Source`, 
	a.`recordedTime` as `Time`, 
	s.`season` as `CTW`, 
	s.`itemNo` as `ProdNo`, 
	sc.`sequence` * 1 as `SEQ`, 
	acb.`function` as `Class`, 
	p.`fullName` as `Musician`, 
	acb.`publishers` as `Publishers`, 
	acb.`perfRts` as `PRA`,
	a.`id` as `musicId`
FROM vwf_episodes e
INNER JOIN vwf_segment_container sc ON sc.`Collectionsilo` = e.`rundown_silo` AND sc.`CollectionId` = e.`rundown_id`
INNER JOIN vwf_segments s on sc.`video` = s.`DataObjectid`
INNER JOIN vwf_series ser ON s.series = ser.DataObjectid
INNER JOIN vwf_audio_container ac ON ac.`CollectionId` = s.`audio_id` AND ac.`Collectionsilo` = s.`audio_silo`
INNER JOIN vwf_audio a ON ac.audio = a.DataObjectId
INNER JOIN vwf_audio_contributor acb ON a.`contributors_silo` = acb.`Collectionsilo` AND a.`contributors_id` = acb.`CollectionId`
INNER JOIN vwf_participants p ON p.`DataObjectId` = acb.`contributorContainer`
WHERE e.`productionType` = productionType AND e.`showNumber` = showNumber AND ser.name = series_name;

END$$
DELIMITER ;

