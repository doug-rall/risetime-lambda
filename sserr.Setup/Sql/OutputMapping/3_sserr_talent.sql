DROP TABLE IF EXISTS temp_talent;

CREATE TABLE temp_talent
SELECT 	unhex(MD5(UUID())) AS `id`,
	s.PARTICIPANT_ID, 
    s.SERIES_ID, 
    s.PRODUCTION_SEASON, 
    s.FUNCTIONS_ID, 
    s.GuildId,
	( SELECT DISTINCT(contracts_id) FROM sow3_talent.vwfx_talent t WHERE p.DataObjectId = t.`profile` ) as `contracts_id`,
    p.fullName,
    p.lastName,
    p.firstName,
    p.DataObjectId as `profileDataObjectId`,
    s.`PublisherId`,
	p.status_id,
	p.ipiCae
FROM (
	SELECT s.SERIES_ID
		  ,MAX(s.PRODUCTION_SEASON) AS `PRODUCTION_SEASON`
		  ,s.PARTICIPANT_ID
		  ,s.FUNCTIONS_ID
		  ,s.`PublisherId`
		  ,IFNULL(fg.GuildId, 4) as `GuildId`
	FROM (
		SELECT PARTICIPANT_ID, SERIES_ID, PRODUCTION_SEASON, FUNCTIONS_ID, NULL as `PublisherId`
		FROM input_data.seg_part_function_class
		UNION
		SELECT mp.PARTICIPANT_ID, m.SERIES_CREATED_FOR AS `SERIES_ID`, m.SEASON_PRODUCED AS `PRODUCTION_SEASON`, kvp.`key` AS `FUNCTIONS_ID`, mp.PUBLISHER_ID
		FROM input_data.music_part_class_publisher mp
		INNER JOIN input_data.music m ON mp.MUSIC_ID = m.MUSIC_ID
		INNER JOIN input_data.cv_segmentparticipantperformanceclassification cv ON mp.PERFORMANCE_CLASS_ID = cv.PERFORMANCE_CLASS_ID
		INNER JOIN KeyValuePair kvp ON kvp.`value` = cv.PERFORMANCE_CLASS_DESC AND kvp.setId = UNHEX('2AD77C16BED711E9BF57129D27A4875A')
		WHERE m.SEASON_PRODUCED != ''
	) s
	LEFT JOIN sow3_talent.FunctionGuild fg ON s.FUNCTIONS_ID = fg.FunctionId
	GROUP BY s.PARTICIPANT_ID, s.SERIES_ID, s.FUNCTIONS_ID, fg.GuildId
) s
INNER JOIN sow3_talent.vwfx_participants p ON s.PARTICIPANT_ID = p.id;

UPDATE temp_talent a
INNER JOIN (
		SELECT id, UNHEX(MD5(UUID())) AS `contracts_id`, profileDataObjectId
		FROM temp_talent
		WHERE contracts_id IS NULL
		GROUP BY profileDataObjectId
) b ON a.profileDataObjectId = b.profileDataObjectId
SET a.contracts_id = b.contracts_id;

INSERT IGNORE INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT 
tt.`id` as `id`,
UNHEX('DA63CDD5BAC311E9BF57129D27A4875A') as `templateId`,
1 as `status`,
null as `Collectionid`,
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `Collectionsilo`
FROM temp_talent tt;

INSERT IGNORE INTO Fields
( `FieldTypeid`, `DataObjectid`, `id`, `value` )
SELECT t.`FieldTypeId`,
       t.`DataObjectid`,
        unhex(MD5(UUID())) AS `id`,
       t.`value`
FROM
(
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'talent' AND FieldTypeName = 'id') AS `FieldTypeid`,
tt.`id` AS `DataObjectid`,
tt.PARTICIPANT_ID AS `value`
FROM temp_talent tt
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'talent' AND FieldTypeName = 'name') AS `FieldTypeid`,
tt.`id` AS `DataObjectid`,
tt.fullName AS `value`
FROM temp_talent tt
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'talent' AND FieldTypeName = 'lname') AS `FieldTypeid`,
tt.`id` AS `DataObjectid`,
tt.lastName AS `value`
FROM temp_talent tt
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'talent' AND FieldTypeName = 'fname') AS `FieldTypeid`,
tt.`id` AS `DataObjectid`,
tt.firstName AS `value`
FROM temp_talent tt
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'talent' AND FieldTypeName = 'guild') AS `FieldTypeid`,
tt.`id` AS `DataObjectid`,
tt.GuildId AS `value`
FROM temp_talent tt
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'talent' AND FieldTypeName = 'series') AS `FieldTypeid`,
tt.`id` AS `DataObjectid`,
'cc0eb77c-acee-e911-bf57-129d27a4875a' AS `value`
FROM temp_talent tt
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'talent' AND FieldTypeName = 'season') AS `FieldTypeid`,
tt.`id` AS `DataObjectid`,
tt.`PRODUCTION_SEASON` AS `value`
FROM temp_talent tt
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'talent' AND FieldTypeName = 'contracts') AS `FieldTypeid`,
tt.`id` AS `DataObjectid`,
CONCAT( '7817cbdf-1de3-47b5-a952-c189b4a3a071_', 
	(SELECT LOWER(CONCAT(
	MID(HEX(tt.`contracts_id`), 7,2),
	MID(HEX(tt.`contracts_id`), 5,2),
	MID(HEX(tt.`contracts_id`), 3,2),
	LEFT(HEX(tt.`contracts_id`), 2),'-',
	MID(HEX(tt.`contracts_id`), 11,2),
	MID(HEX(tt.`contracts_id`), 9,2),'-',
	MID(HEX(tt.`contracts_id`), 15,2),
	MID(HEX(tt.`contracts_id`), 13,2),'-',
	MID(HEX(tt.`contracts_id`), 17,4), '-', 
	RIGHT(HEX(tt.`contracts_id`), 12))))
    ) AS `value`
FROM temp_talent tt
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'talent' AND FieldTypeName = 'activity') AS `FieldTypeid`,
tt.`id` AS `DataObjectid`,
NULL AS `value`
FROM temp_talent tt
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'talent' AND FieldTypeName = 'profile') AS `FieldTypeid`,
tt.`id` AS `DataObjectid`,
(SELECT LOWER(CONCAT(
	MID(HEX(tt.`profileDataObjectId`), 7,2),
	MID(HEX(tt.`profileDataObjectId`), 5,2),
	MID(HEX(tt.`profileDataObjectId`), 3,2),
	LEFT(HEX(tt.`profileDataObjectId`), 2),'-',
	MID(HEX(tt.`profileDataObjectId`), 11,2),
	MID(HEX(tt.`profileDataObjectId`), 9,2),'-',
	MID(HEX(tt.`profileDataObjectId`), 15,2),
	MID(HEX(tt.`profileDataObjectId`), 13,2),'-',
	MID(HEX(tt.`profileDataObjectId`), 17,4), '-', 
	RIGHT(HEX(tt.`profileDataObjectId`), 12)))) AS `value`
FROM temp_talent tt
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'talent' AND FieldTypeName = 'lastModified') AS `FieldTypeid`,
tt.`id` AS `DataObjectid`,
NULL AS `value`
FROM temp_talent tt
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'talent' AND FieldTypeName = 'function') AS `FieldTypeid`,
tt.`id` AS `DataObjectid`,
tt.`FUNCTIONS_ID` AS `value`
FROM temp_talent tt
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'talent' AND FieldTypeName = 'publisher') AS `FieldTypeid`,
tt.`id` AS `DataObjectid`,
tt.`PublisherId` AS `value`
FROM temp_talent tt
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'talent' AND FieldTypeName = 'status') AS `FieldTypeid`,
tt.`id` AS `DataObjectid`,
tt.status_id AS `value`
FROM temp_talent tt
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'talent' AND FieldTypeName = 'ipiCae') AS `FieldTypeid`,
tt.`id` AS `DataObjectid`,
tt.ipiCae AS `value`
FROM temp_talent tt
) t GROUP BY t.`FieldTypeid`, t.`DataObjectid`, t.`value`;
