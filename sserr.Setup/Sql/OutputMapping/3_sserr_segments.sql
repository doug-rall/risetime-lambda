INSERT INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT 
sdoi.DataObjectId as `id`,
UNHEX('3919DCC6ED98D649A392AE80D35958CC') as `templateId`,
1 as `status`,
null as `Collectionid`,
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `Collectionsilo`
FROM input_data.temp_segment_dataObject_ids sdoi;

INSERT INTO Fields
( `FieldTypeid`, `DataObjectid`, `id`, `value` )
SELECT t.`FieldTypeId`,
       t.`DataObjectid`,
        unhex(MD5(UUID())) AS `id`,
       t.`value`
FROM
(
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'series') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
'cc0eb77c-acee-e911-bf57-129d27a4875a' AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'samId') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
CONCAT( LPAD( t.SERIES_ID, 3, 0 ), LPAD( t.PRODUCTION_SEASON, 4, 0 ), LPAD( t.PRODUCTION_ITEM, 4, 0 ) ) AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'title') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
t.TITLE AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'segmentType') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
t.SEGMENT_TYPE_ID AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'keywords') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
t.KEYWORDS AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'synopsis') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
t.SYNOPSIS AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'summary') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
t.SUMMARY AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'notes') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
t.TECH_COMMENT AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'season') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
t.PRODUCTION_SEASON AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'id') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
CONCAT(LEFT(RIGHT(t.SegmentID, 6), 2), '-', RIGHT(RIGHT(t.SegmentID, 6), 4)) AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'itemNo') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
LPAD( t.PRODUCTION_ITEM, 4 ,0 ) AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'prodDate') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
CASE 
	WHEN t.PRODUCTION_DATE = '' OR t.PRODUCTION_DATE IS NULL
	THEN NULL
	ELSE CONCAT( '["', t.PRODUCTION_DATE, '"]' ) 
END AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'status') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
'10' AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'language') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
t.LANGUAGES_ID AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'elapsedTime') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
t.ELAPSED_TIME AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'hasMusic') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
IF( t.MUSIC = 'Y', 'true', 'false' ) AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'hasSong') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
IF( t.SONG = 'Y', 'true', 'false' ) AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'usageCount') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
t.REUSE_COUNT AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'usage2') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
NULL AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'seasonCount') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
t.FIRST_SHOW_SEQ AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'lastModified') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
NULL AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'goals') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
NULL AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'audio') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
NULL AS `value`
FROM input_data.segments t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'roles') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_segment_dataObject_ids sdoi WHERE sdoi.SegmentID = t.SegmentID) AS `DataObjectid`,
NULL AS `value`
FROM input_data.segments t
) t GROUP BY t.`FieldTypeid`, t.`DataObjectid`, t.`value`;

UPDATE DataObjects dos
INNER JOIN (			
	SELECT DataObjectid, TIMESTAMPADD( SECOND, CAST( REPLACE(`value`, '-', '') AS UNSIGNED ), '1970-01-01 00:00:01') as `idstamp`
	FROM Fields 
	WHERE FieldTypeid = UNHEX('D8EA6547657FF449AFAAE9890A425D84') ) as t ON dos.id = t.DataObjectid
SET dos.Modified = t.idstamp;
