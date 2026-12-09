INSERT INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT 
edoi.DataObjectId as `id`,
UNHEX('58B0A30750EF1748859904A1BE5F0563') as `templateId`,
1 as `status`,
null as `Collectionid`,
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `Collectionsilo`
FROM input_data.temp_episode_dataObject_ids edoi;

INSERT INTO Fields
( `FieldTypeid`, `DataObjectid`, `id`, `value` )
SELECT t.`FieldTypeId`,
       t.`DataObjectid`,
        unhex(MD5(UUID())) AS `id`,
       t.`value`
FROM
(
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'totalElapsedTime') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
(SELECT SEC_TO_TIME(
    SUM(
		(CAST(SUBSTRING_INDEX(SUBSTRING_INDEX(r.ELAPSED_TIME, ':', 1), ':', - 1) AS UNSIGNED)) * 60 * 60 +
		(CAST(SUBSTRING_INDEX(SUBSTRING_INDEX(r.ELAPSED_TIME, ':', 2), ':', - 1) AS UNSIGNED)) * 60 +
		(CAST(SUBSTRING_INDEX(SUBSTRING_INDEX(r.ELAPSED_TIME, ':', 3), ':', - 1) AS UNSIGNED))
    )
)
FROM input_data.rundown r WHERE r.PRODUCTION_ID = t.PRODUCTION_ID) AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'keywords') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
t.KEYWORDS AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'productionType') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
t.PRODUCTION_TYPE_ID AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'summary') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
t.SUMMARY AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'showNumber') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
LPAD( t.SHOW_NUMBER, 4 ,0 ) AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'season') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
t.BROADCAST_SEASON AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'distributions') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
NULL AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'notes') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
t.VERSION_NOTES AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'series') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
'cc0eb77c-acee-e911-bf57-129d27a4875a' AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'prodStatus') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
NULL AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'title') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
t.PRODUCTION_TITLE AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'lastModified') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
'' AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'rundown') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
'' AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'id') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
t.COLLECTION_ID AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'collectionType') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
(SELECT `key` FROM `KeyValuePair` kvp WHERE kvp.`setId` = UNHEX('C5354FB82C6F16438612C528AE736B6A') AND kvp.`value` = 'EPISODE') AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'language') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
t.LANGUAGES_ID AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'synopsis') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
t.SYNOPSIS AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'numberOfSegments') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
(SELECT COUNT(r.RUNDOWN_ID) FROM input_data.rundown r WHERE r.PRODUCTION_ID = t.PRODUCTION_ID)  AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'theme') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
NULL AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'collectionID') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
NULL AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'neglectForSeason') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
NULL AS `value`
FROM input_data.productions t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'versions') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_episode_dataObject_ids edoi WHERE edoi.PRODUCTION_ID = t.PRODUCTION_ID) AS `DataObjectid`,
NULL AS `value`
FROM input_data.productions t
) t GROUP BY t.`FieldTypeid`, t.`DataObjectid`, t.`value`;

UPDATE DataObjects dos
INNER JOIN (			
	SELECT DataObjectid, TIMESTAMPADD( SECOND, (CAST(SUBSTRING(`value`, 1, 3) AS UNSIGNED) * 60 * 60) + (CAST(SUBSTRING(`value`, 4, 4) AS UNSIGNED) * 60 * 60) + CAST(SUBSTRING(`value`, 8, 4) AS UNSIGNED), '1970-01-01 00:00:01') as `idstamp` -- strip last character alpha from SAM ID
	FROM Fields 
	WHERE FieldTypeid = UNHEX('94351C1B99E40445B6C6B6CC5EF3B334') ) as t ON dos.id = t.DataObjectid
SET dos.Modified = t.idstamp;