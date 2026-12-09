INSERT IGNORE INTO Collections
( `silo`, `id`, `status` )
SELECT 
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `silo`,
tasdoi.`CollectionId` as `id`,
1 as `status`
FROM input_data.temp_audio_split_dataObject_ids tasdoi
GROUP BY tasdoi.CollectionId;

INSERT IGNORE INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT 
tasdoi.`SplitDataObjectId` as `id`,
UNHEX('1DE1996F4E9911EABF57129D27A4875A') as `templateId`,
1 as `status`,
tasdoi.`CollectionId` as `Collectionid`,
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `Collectionsilo`
FROM input_data.temp_audio_split_dataObject_ids tasdoi;

INSERT IGNORE INTO Fields
( `FieldTypeid`, `DataObjectid`, `id`, `value` )
SELECT t.`FieldTypeId`,
       t.`DataObjectid`,
       UNHEX(MD5(UUID())) AS `id`,
       t.`value`
FROM
(
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'participant') AS `FieldTypeid`,
t.`SplitDataObjectId`  AS `DataObjectid`,
(CASE WHEN m.`PUBLISHER_ID` = 0 THEN CONVERT(LOWER(CONCAT(
	MID(HEX(t.ParticipantDataObjectId),7,2),
	MID(HEX(t.ParticipantDataObjectId),5,2),
	MID(HEX(t.ParticipantDataObjectId),3,2),
	LEFT(HEX(t.ParticipantDataObjectId),2),'-',
	MID(HEX(t.ParticipantDataObjectId),11,2),
	MID(HEX(t.ParticipantDataObjectId),9,2),'-',
	MID(HEX(t.ParticipantDataObjectId),15,2),
	MID(HEX(t.ParticipantDataObjectId),13,2),'-',
	MID(HEX(t.ParticipantDataObjectId),17,4),'-',
	RIGHT(HEX(t.ParticipantDataObjectId),12))
) USING latin1)
ELSE NULL END) AS `value`
FROM input_data.temp_audio_split_dataObject_ids t
INNER JOIN input_data.music_splits m ON t.MUSIC_PUBLISHING_SPLIT_ID = m.MUSIC_PUBLISHING_SPLIT_ID
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'performanceClass') AS `FieldTypeid`,
t.`SplitDataObjectId`  AS `DataObjectid`,
(CASE WHEN m.`PUBLISHER_ID` = 0 THEN t.FUNCTIONS_ID ELSE '72' END) AS `value`
FROM input_data.temp_audio_split_dataObject_ids t
INNER JOIN input_data.music_splits m ON t.MUSIC_PUBLISHING_SPLIT_ID = m.MUSIC_PUBLISHING_SPLIT_ID
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'perf_rts') AS `FieldTypeid`,
t.`SplitDataObjectId`  AS `DataObjectid`,
(SELECT `key` FROM sserr_dev.KeyValuePair WHERE `value` = s.SOCIETY) AS `value`
FROM input_data.temp_audio_split_dataObject_ids t
INNER JOIN input_data.music_splits m ON t.MUSIC_PUBLISHING_SPLIT_ID = m.MUSIC_PUBLISHING_SPLIT_ID
INNER JOIN  input_data.temp_audio_contributor_dataObject_ids s ON t.ContributorDataObjectId = s.ContributorContainerDataObjectId
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'wrt_share') AS `FieldTypeid`,
t.`SplitDataObjectId`  AS `DataObjectid`,
m.WRITER_SHARE AS `value`
FROM input_data.temp_audio_split_dataObject_ids t
INNER JOIN input_data.music_splits m ON t.MUSIC_PUBLISHING_SPLIT_ID = m.MUSIC_PUBLISHING_SPLIT_ID
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'percentOwn') AS `FieldTypeid`,
t.`SplitDataObjectId`  AS `DataObjectid`,
m.OWNERSHIP_PERCENT AS `value`
FROM input_data.temp_audio_split_dataObject_ids t
INNER JOIN input_data.music_splits m ON t.MUSIC_PUBLISHING_SPLIT_ID = m.MUSIC_PUBLISHING_SPLIT_ID
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'percent_us_perf') AS `FieldTypeid`,
t.`SplitDataObjectId`  AS `DataObjectid`,
m.US_PERF_COLLECTION_PERCENT AS `value`
FROM input_data.temp_audio_split_dataObject_ids t
INNER JOIN input_data.music_splits m ON t.MUSIC_PUBLISHING_SPLIT_ID = m.MUSIC_PUBLISHING_SPLIT_ID
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'percent_intl_perf') AS `FieldTypeid`,
t.`SplitDataObjectId`  AS `DataObjectid`,
m.INTL_PERF_COLLECTION_PERCENT AS `value`
FROM input_data.temp_audio_split_dataObject_ids t
INNER JOIN input_data.music_splits m ON t.MUSIC_PUBLISHING_SPLIT_ID = m.MUSIC_PUBLISHING_SPLIT_ID
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'percent_coll_mech') AS `FieldTypeid`,
t.`SplitDataObjectId`  AS `DataObjectid`,
m.MECH_COLLECTION_PERCENT AS `value`
FROM input_data.temp_audio_split_dataObject_ids t
INNER JOIN input_data.music_splits m ON t.MUSIC_PUBLISHING_SPLIT_ID = m.MUSIC_PUBLISHING_SPLIT_ID
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'percent_pay_mech') AS `FieldTypeid`,
t.`SplitDataObjectId`  AS `DataObjectid`,
m.MECH_PAYMENT_PERCENT AS `value`
FROM input_data.temp_audio_split_dataObject_ids t
INNER JOIN input_data.music_splits m ON t.MUSIC_PUBLISHING_SPLIT_ID = m.MUSIC_PUBLISHING_SPLIT_ID
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'percent_int_pty') AS `FieldTypeid`,
t.`SplitDataObjectId`  AS `DataObjectid`,
m.INT_PTY AS `value`
FROM input_data.temp_audio_split_dataObject_ids t
INNER JOIN input_data.music_splits m ON t.MUSIC_PUBLISHING_SPLIT_ID = m.MUSIC_PUBLISHING_SPLIT_ID
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'publisher') AS `FieldTypeid`,
t.`SplitDataObjectId`  AS `DataObjectid`,
(CASE WHEN m.`PUBLISHER_ID` = 0 THEN NULL
ELSE m.`PUBLISHER_ID` END) AS `value`
FROM input_data.temp_audio_split_dataObject_ids t
INNER JOIN input_data.music_splits m ON t.MUSIC_PUBLISHING_SPLIT_ID = m.MUSIC_PUBLISHING_SPLIT_ID
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'contributorGuid') AS `FieldTypeid`,
t.`SplitDataObjectId`  AS `DataObjectid`,
CONVERT(LOWER(CONCAT(
	MID(HEX(t.ContributorDataObjectId),7,2),
	MID(HEX(t.ContributorDataObjectId),5,2),
	MID(HEX(t.ContributorDataObjectId),3,2),
	LEFT(HEX(t.ContributorDataObjectId),2),'-',
	MID(HEX(t.ContributorDataObjectId),11,2),
	MID(HEX(t.ContributorDataObjectId),9,2),'-',
	MID(HEX(t.ContributorDataObjectId),15,2),
	MID(HEX(t.ContributorDataObjectId),13,2),'-',
	MID(HEX(t.ContributorDataObjectId),17,4),'-',
	RIGHT(HEX(t.ContributorDataObjectId),12))
) USING latin1) AS `value`
FROM input_data.temp_audio_split_dataObject_ids t
INNER JOIN input_data.music_splits m ON t.MUSIC_PUBLISHING_SPLIT_ID = m.MUSIC_PUBLISHING_SPLIT_ID
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'ipiCae') AS `FieldTypeid`,
t.`SplitDataObjectId`  AS `DataObjectid`,
'0' AS `value`
FROM input_data.temp_audio_split_dataObject_ids t
INNER JOIN input_data.music_splits m ON t.MUSIC_PUBLISHING_SPLIT_ID = m.MUSIC_PUBLISHING_SPLIT_ID
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_split' AND FieldTypeName = 'id') AS `FieldTypeid`,
t.`SplitDataObjectId`  AS `DataObjectid`,
t.MUSIC_PUBLISHING_SPLIT_ID AS `value`
FROM input_data.temp_audio_split_dataObject_ids t
) t 
WHERE NOT EXISTS (
	SELECT 1 FROM Fields WHERE FieldTypeid = t.`FieldTypeid` AND DataObjectid = t.`DataObjectid`
)
GROUP BY t.`FieldTypeid`, t.`DataObjectid`, t.`value`;

UPDATE Fields f
INNER JOIN input_data.temp_audio_split_dataObject_ids tsadoi ON tsadoi.`AudioDataObjectId` = f.DataObjectId
SET f.value = CONCAT('7817cbdf-1de3-47b5-a952-c189b4a3a071_', LOWER(CONCAT(
	MID(HEX(tsadoi.CollectionId), 7,2),
	MID(HEX(tsadoi.CollectionId), 5,2),
	MID(HEX(tsadoi.CollectionId), 3,2),
	LEFT(HEX(tsadoi.CollectionId), 2),'-',
	MID(HEX(tsadoi.CollectionId), 11,2),
	MID(HEX(tsadoi.CollectionId), 9,2),'-',
	MID(HEX(tsadoi.CollectionId), 15,2),
	MID(HEX(tsadoi.CollectionId), 13,2),'-',
	MID(HEX(tsadoi.CollectionId), 17,4), '-', 
	RIGHT(HEX(tsadoi.CollectionId), 12))
))
WHERE FieldTypeid = (SELECT FieldTypeid FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'splits');
