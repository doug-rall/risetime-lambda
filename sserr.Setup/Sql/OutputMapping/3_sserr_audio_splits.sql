INSERT INTO Collections
( `silo`, `id`, `status` )
SELECT 
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `silo`,
taasdoi.CollectionId as `id`,
1 as `status`
FROM input_data.temp_audio_audio_split_dataObject_ids taasdoi
GROUP BY taasdoi.CollectionId;

INSERT INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT 
tadoi.DataObjectId as `id`,
UNHEX('1DE1996F4E9911EABF57129D27A4875A') as `templateId`,
1 as `status`,
taasdoi.`CollectionId` as `Collectionid`,
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `Collectionsilo`
FROM input_data.temp_audio_split_dataObject_ids tadoi
INNER JOIN input_data.temp_audio_audio_split_dataObject_ids taasdoi ON  taasdoi.`MUSIC_ID` = tadoi.`MusicID`;

INSERT INTO Fields
( `FieldTypeid`, `DataObjectid`, `id`, `value` )
SELECT t.`FieldTypeId`,
       t.`DataObjectid`,
        unhex(MD5(UUID())) AS `id`,
       t.`value`
FROM
(
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'id') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_split_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID` AND tadoi.`PUBLISHER_ID` = t.`PUBLISHER_ID` AND tadoi.`PARTICIPANT_ID` = t.`PARTICIPANT_ID` AND tadoi.`PERFORMANCE_CLASS_ID` = t.`PERFORMANCE_CLASS_ID`) AS `DataObjectid`,
null AS `value`
FROM input_data.music_splits t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'participantId') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_split_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID` AND tadoi.`PUBLISHER_ID` = t.`PUBLISHER_ID` AND tadoi.`PARTICIPANT_ID` = t.`PARTICIPANT_ID` AND tadoi.`PERFORMANCE_CLASS_ID` = t.`PERFORMANCE_CLASS_ID`) AS `DataObjectid`,
t.`PARTICIPANT_ID` AS `value`
FROM input_data.music_splits t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'performanceClass') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_split_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID` AND tadoi.`PUBLISHER_ID` = t.`PUBLISHER_ID` AND tadoi.`PARTICIPANT_ID` = t.`PARTICIPANT_ID` AND tadoi.`PERFORMANCE_CLASS_ID` = t.`PERFORMANCE_CLASS_ID`) AS `DataObjectid`,
t.`PERFORMANCE_CLASS_ID` AS `value`
FROM input_data.music_splits t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'perf_rts') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_split_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID` AND tadoi.`PUBLISHER_ID` = t.`PUBLISHER_ID` AND tadoi.`PARTICIPANT_ID` = t.`PARTICIPANT_ID` AND tadoi.`PERFORMANCE_CLASS_ID` = t.`PERFORMANCE_CLASS_ID`) AS `DataObjectid`,
null AS `value`
FROM input_data.music_splits t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'wrt_share') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_split_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID` AND tadoi.`PUBLISHER_ID` = t.`PUBLISHER_ID` AND tadoi.`PARTICIPANT_ID` = t.`PARTICIPANT_ID` AND tadoi.`PERFORMANCE_CLASS_ID` = t.`PERFORMANCE_CLASS_ID`) AS `DataObjectid`,
t.`WRITER_SHARE` AS `value`
FROM input_data.music_splits t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'percentOwn') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_split_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID` AND tadoi.`PUBLISHER_ID` = t.`PUBLISHER_ID` AND tadoi.`PARTICIPANT_ID` = t.`PARTICIPANT_ID` AND tadoi.`PERFORMANCE_CLASS_ID` = t.`PERFORMANCE_CLASS_ID`) AS `DataObjectid`,
t.`OWNERSHIP_PERCENT` AS `value`
FROM input_data.music_splits t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'percent_us_perf') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_split_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID` AND tadoi.`PUBLISHER_ID` = t.`PUBLISHER_ID` AND tadoi.`PARTICIPANT_ID` = t.`PARTICIPANT_ID` AND tadoi.`PERFORMANCE_CLASS_ID` = t.`PERFORMANCE_CLASS_ID`) AS `DataObjectid`,
t.`US_PERF_COLLECTION_PERCENT` AS `value`
FROM input_data.music_splits t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'percent_intl_perf') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_split_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID` AND tadoi.`PUBLISHER_ID` = t.`PUBLISHER_ID` AND tadoi.`PARTICIPANT_ID` = t.`PARTICIPANT_ID` AND tadoi.`PERFORMANCE_CLASS_ID` = t.`PERFORMANCE_CLASS_ID`) AS `DataObjectid`,
t.`INTL_PERF_PAYMENT_PERCENT` AS `value`
FROM input_data.music_splits t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'percent_coll_mech') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_split_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID` AND tadoi.`PUBLISHER_ID` = t.`PUBLISHER_ID` AND tadoi.`PARTICIPANT_ID` = t.`PARTICIPANT_ID` AND tadoi.`PERFORMANCE_CLASS_ID` = t.`PERFORMANCE_CLASS_ID`) AS `DataObjectid`,
t.`MECH_COLLECTION_PERCENT` AS `value`
FROM input_data.music_splits t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'percent_pay_mech') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_split_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID` AND tadoi.`PUBLISHER_ID` = t.`PUBLISHER_ID` AND tadoi.`PARTICIPANT_ID` = t.`PARTICIPANT_ID` AND tadoi.`PERFORMANCE_CLASS_ID` = t.`PERFORMANCE_CLASS_ID`) AS `DataObjectid`,
t.`MECH_PAYMENT_PERCENT` AS `value`
FROM input_data.music_splits t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'percent_int_pty') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_audio_split_dataObject_ids tadoi WHERE tadoi.`MusicID` = t.`MUSIC_ID` AND tadoi.`PUBLISHER_ID` = t.`PUBLISHER_ID` AND tadoi.`PARTICIPANT_ID` = t.`PARTICIPANT_ID` AND tadoi.`PERFORMANCE_CLASS_ID` = t.`PERFORMANCE_CLASS_ID`) AS `DataObjectid`,
t.`INT_PTY` AS `value`
FROM input_data.music_splits t
) t GROUP BY t.`FieldTypeid`, t.`DataObjectid`, t.`value`;


UPDATE DataObjects dos
INNER JOIN (			
	SELECT DataObjectid, TIMESTAMPADD( SECOND, CAST( `value` AS UNSIGNED ), '1970-01-01 00:00:01') as `idstamp`
	from Fields 
WHERE FieldTypeid = UNHEX('AF3D89B44EA311EABF57129D27A4875A') ) as t ON dos.id = t.DataObjectid
SET dos.Modified = t.idstamp;