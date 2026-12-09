INSERT INTO Collections
( `silo`, `id`, `status` )
SELECT 
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `silo`,
tsadoi.CollectionId as `id`,
1 as `status`
FROM input_data.temp_segment_audio_dataObject_ids tsadoi
GROUP BY tsadoi.CollectionId;

INSERT INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT 
tsadoi.AudioContainerDataObjectId as `id`,
UNHEX('AB632309CDEF094CA30A619BA52AC72C') as `templateId`,
1 as `status`,
null as `Collectionid`,
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `Collectionsilo`
FROM input_data.temp_segment_audio_dataObject_ids tsadoi;

INSERT INTO Fields
( `FieldTypeid`, `DataObjectid`, `id`, `value` )
SELECT t.`FieldTypeId`,
       t.`DataObjectid`,
        unhex(MD5(UUID())) AS `id`,
       t.`value`
FROM
(
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_container' AND FieldTypeName = 'audio') AS `FieldTypeid`,
t.AudioContainerDataObjectId as `DataObjectid`,
LOWER(CONCAT(
	MID(HEX(t.AudioDataObjectId), 7,2),
	MID(HEX(t.AudioDataObjectId), 5,2),
	MID(HEX(t.AudioDataObjectId), 3,2),
	LEFT(HEX(t.AudioDataObjectId), 2),'-',
	MID(HEX(t.AudioDataObjectId), 11,2),
	MID(HEX(t.AudioDataObjectId), 9,2),'-',
	MID(HEX(t.AudioDataObjectId), 15,2),
	MID(HEX(t.AudioDataObjectId), 13,2),'-',
	MID(HEX(t.AudioDataObjectId), 17,4), '-', 
	RIGHT(HEX(t.AudioDataObjectId), 12))
) AS `value`
FROM input_data.temp_segment_audio_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_container' AND FieldTypeName = 'id') AS `FieldTypeid`,
t.AudioContainerDataObjectId as `DataObjectid`,
null AS `value`
FROM input_data.temp_segment_audio_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_container' AND FieldTypeName = 'lastModified') AS `FieldTypeid`,
t.AudioContainerDataObjectId as `DataObjectid`,
null AS `value`
FROM input_data.temp_segment_audio_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_container' AND FieldTypeName = 'sequence') AS `FieldTypeid`,
t.AudioContainerDataObjectId as `DataObjectid`,
(SELECT SEGMENT_MUSIC_SEQ_NUMBER FROM input_data.segment_music sm WHERE sm.SEGMENTID = t.SegmentID AND sm.MUSIC_ID = t.MUSIC_ID) AS `value`
FROM input_data.temp_segment_audio_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'audio_container' AND FieldTypeName = 'elapsedTime') AS `FieldTypeid`,
t.AudioContainerDataObjectId as `DataObjectid`,
(SELECT MUSIC_SHOW_TIME FROM input_data.segment_music sm WHERE sm.SEGMENTID = t.SegmentID AND sm.MUSIC_ID = t.MUSIC_ID) AS `value`
FROM input_data.temp_segment_audio_dataObject_ids t
) t GROUP BY t.`FieldTypeid`, t.`DataObjectid`, t.`value`;

UPDATE DataObjects d
INNER JOIN input_data.temp_segment_audio_dataObject_ids tsadoi ON d.id = tsadoi.AudioContainerDataObjectId
SET d.collectionid = tsadoi.collectionid;

UPDATE Fields f
INNER JOIN input_data.temp_segment_audio_dataObject_ids tsadoi ON tsadoi.SegmentDataObjectId= f.DataObjectId
SET f.value = CONCAT('7817cbdf-1de3-47b5-a952-c189b4a3a071_', LOWER(CONCAT(
	MID(HEX(tsadoi.collectionid), 7,2),
	MID(HEX(tsadoi.collectionid), 5,2),
	MID(HEX(tsadoi.collectionid), 3,2),
	LEFT(HEX(tsadoi.collectionid), 2),'-',
	MID(HEX(tsadoi.collectionid), 11,2),
	MID(HEX(tsadoi.collectionid), 9,2),'-',
	MID(HEX(tsadoi.collectionid), 15,2),
	MID(HEX(tsadoi.collectionid), 13,2),'-',
	MID(HEX(tsadoi.collectionid), 17,4), '-', 
	RIGHT(HEX(tsadoi.collectionid), 12))
))
WHERE FieldTypeid = (SELECT FieldTypeid FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'audio');