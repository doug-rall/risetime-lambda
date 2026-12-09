DROP TABLE IF EXISTS temp_contracts;

CREATE TABLE temp_contracts
SELECT 
	UNHEX(MD5(UUID())) AS `id`,
	s.PARTICIPANT_ID, 
    s.SERIES_ID, 
    s.PRODUCTION_SEASON, 
    s.FUNCTIONS_ID, 
    s.GuildId,
    s.`PublisherId`,
    ( SELECT DISTINCT(contracts_id) FROM temp_talent t WHERE p.DataObjectId = t.`profileDataObjectId` ) as `contracts_id`
FROM (
	SELECT s.PARTICIPANT_ID, s.SERIES_ID, s.PRODUCTION_SEASON, s.FUNCTIONS_ID, s.`PublisherId`, IFNULL(fg.GuildId, 4) as `GuildId`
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
	) as s   
    LEFT JOIN sserr_dev.FunctionGuild fg ON s.FUNCTIONS_ID = fg.FunctionId 
	GROUP BY s.PARTICIPANT_ID, s.SERIES_ID, s.PRODUCTION_SEASON, s.FUNCTIONS_ID, fg.GuildId, s.PublisherId
) as s
INNER JOIN sserr_dev.vwfx_participants p ON s.PARTICIPANT_ID = p.id;

INSERT IGNORE INTO Collections
( `silo`, `id`, `status` )
SELECT 
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `silo`,
tc.contracts_id as `id`,
1 as `status`
FROM temp_contracts tc
GROUP BY tc.contracts_id;

INSERT IGNORE INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT 
tc.id as `id`,
UNHEX('57952E34BAE411E9BF57129D27A4875A') as `templateId`,
1 as `status`,
tc.contracts_id as `Collectionid`,
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `Collectionsilo`
FROM temp_contracts tc;

INSERT INTO Fields
( `FieldTypeid`, `DataObjectid`, `id`, `value` )
SELECT t.`FieldTypeId`,
       t.`DataObjectid`,
        unhex(MD5(UUID())) AS `id`,
       t.`value`
FROM
(
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'contract' AND FieldTypeName = 'id') AS `FieldTypeid`,
t.id AS `DataObjectid`,
NULL AS `value`
FROM temp_contracts t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'contract' AND FieldTypeName = 'guild') AS `FieldTypeid`,
t.id AS `DataObjectid`,
t.GuildId AS `value`
FROM temp_contracts t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'contract' AND FieldTypeName = 'series') AS `FieldTypeid`,
t.id AS `DataObjectid`,
'cc0eb77c-acee-e911-bf57-129d27a4875a' AS `value`
FROM temp_contracts t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'contract' AND FieldTypeName = 'season') AS `FieldTypeid`,
t.id AS `DataObjectid`,
t.PRODUCTION_SEASON AS `value`
FROM temp_contracts t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'contract' AND FieldTypeName = 'function') AS `FieldTypeid`,
t.id AS `DataObjectid`,
t.FUNCTIONS_ID AS `value`
FROM temp_contracts t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'contract' AND FieldTypeName = 'noOfSegments') AS `FieldTypeid`,
t.id AS `DataObjectid`,
NULL AS `value`
FROM temp_contracts t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'contract' AND FieldTypeName = 'rate') AS `FieldTypeid`,
t.id AS `DataObjectid`,
'56' AS `value` -- venu contractinfo.csv has UNASSIGNED for all contracts
FROM temp_contracts t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'contract' AND FieldTypeName = 'lastModified') AS `FieldTypeid`,
t.id AS `DataObjectid`,
NULL AS `value`
FROM temp_contracts t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'contract' AND FieldTypeName = 'temp') AS `FieldTypeid`,
t.id AS `DataObjectid`,
'false' AS `value`
FROM temp_contracts t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'contract' AND FieldTypeName = 'publisher') AS `FieldTypeid`,
t.id AS `DataObjectid`,
t.`PublisherId` AS `value`
FROM temp_contracts t
) t GROUP BY t.`FieldTypeid`, t.`DataObjectid`, t.`value`;

SELECT @contractId := MAX(CAST(`value` AS UNSIGNED)) AS `contractId` FROM Fields WHERE FieldTypeid = UNHEX('7F3CD79DBAE411E9BF57129D27A4875A');

UPDATE Fields
SET `value` = CONVERT((SELECT @contractId := @contractId + 1) USING latin1) 
WHERE FieldTypeid = UNHEX('7F3CD79DBAE411E9BF57129D27A4875A')
	AND `value` IS NULL;