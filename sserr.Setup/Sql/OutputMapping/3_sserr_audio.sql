INSERT INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT 
tadoi.DataObjectId as `id`,
UNHEX('65F1746D2D8A43428845E18511EB8065') as `templateId`,
1 as `status`,
null as `Collectionid`,
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `Collectionsilo`
FROM input_data.temp_audio_dataObject_ids tadoi;

INSERT INTO Fields
( `FieldTypeid`, `DataObjectid`, `id`, `value` )
SELECT t.`FieldTypeId`,
       t.`DataObjectid`,
       unhex(MD5(UUID())) AS `id`,
       t.`value`
FROM
(
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'notes') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
t.NOTES AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'isrcCode') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
t.ISRC_CODE AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'title') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
t.MUSIC_TITLE AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'recordingRights') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
(SELECT `key` FROM `KeyValuePair` kvp WHERE kvp.`setId` = UNHEX('6AD25A44B54AC14EAD2920EDF2902E97') AND kvp.`value` = t.RECORDING_RIGHTS) AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'recordedTime') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
t.RECORDED_TIME AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'pagesOfMusic') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
t.PAGES_OF_MUSICS AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'copyrightRegNo') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
t.COPYRIGHT_NUMBER AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'id') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
t.MUSIC_ID AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'usage') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
(SELECT `key` FROM `KeyValuePair` kvp WHERE kvp.`setId` = UNHEX('6C422304B0C498409982B8412A8907C7') AND kvp.`value` = t.MUSIC_TYPE_DESC) AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'usage2') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
NULL AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'lastModified') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
NULL AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'purpose') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
(SELECT `key` FROM `KeyValuePair` kvp WHERE kvp.`setId` = UNHEX('0D272639993F574D89E38FB41948DE7C') AND kvp.`value` = t.PURPOSE) AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'keywords') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
t.KEYWORDS AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'recordedDate') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
t.RECORDING_DATE AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'subtitle') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
t.MUSIC_SUB_TITLE AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'copyrightDate') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
t.COPYRIGHT_DATE AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'source') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
(SELECT `key` FROM `KeyValuePair` kvp WHERE kvp.`setId` = UNHEX('60BED551D52DF24DA91BEA7AAA337C23') AND kvp.`value` = t.SOURCE) AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'originalSeries') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
'cc0eb77c-acee-e911-bf57-129d27a4875a' AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'season') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
t.SEASON_PRODUCED AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'status') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
'5' AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'contributors') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
NULL AS `value`
FROM input_data.music t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'splits') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID`) AS `DataObjectid`,
NULL AS `value`
FROM input_data.music t
) t GROUP BY t.`FieldTypeid`, t.`DataObjectid`, t.`value`;


UPDATE DataObjects dos
INNER JOIN (			
	SELECT DataObjectid, TIMESTAMPADD( SECOND, CAST( `value` AS UNSIGNED ), '1970-01-01 00:00:01') as `idstamp`
	from Fields 
WHERE FieldTypeid = UNHEX('C1F6632B919F124FA2DAEFED72F4F311') ) as t ON dos.id = t.DataObjectid
SET dos.Modified = t.idstamp;
