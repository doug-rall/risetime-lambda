INSERT IGNORE INTO Collections
( `silo`, `id`, `status` )
SELECT 
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `silo`,
tsadoi.CollectionId as `id`,
1 as `status`
FROM input_data.temp_audio_contributor_dataObject_ids tsadoi
GROUP BY tsadoi.CollectionId;

INSERT IGNORE INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT 
tsadoi.`ContributorContainerDataObjectId` as `id`,
UNHEX('185EB80A420F11EABF57129D27A4875A') as `templateId`,
1 as `status`,
tsadoi.CollectionId as `Collectionid`,
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `Collectionsilo`
FROM input_data.temp_audio_contributor_dataObject_ids tsadoi;

INSERT IGNORE INTO Fields
( `FieldTypeid`,`DataObjectid`,`id`,`value` )
SELECT t.`FieldTypeId`,
       t.`DataObjectid`,
       unhex(MD5(UUID())) AS `id`,
       t.`value`
FROM
(
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName ='contributor_container' AND FieldTypeName ='contributor') AS `FieldTypeid`,
t.ContributorContainerDataObjectId as `DataObjectid`,
LOWER(CONCAT(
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
) AS `value`
FROM input_data.temp_audio_contributor_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName ='contributor_container' AND FieldTypeName ='function') AS `FieldTypeid`,
t.ContributorContainerDataObjectId as `DataObjectid`,
t.FUNCTIONS_ID AS `value`
FROM input_data.temp_audio_contributor_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName ='contributor_container' AND FieldTypeName ='publisher') AS `FieldTypeid`,
t.ContributorContainerDataObjectId as `DataObjectid`,
t.PUBLISHER_ID AS `value`
FROM input_data.temp_audio_contributor_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName ='contributor_container' AND FieldTypeName ='society') AS `FieldTypeid`,
t.ContributorContainerDataObjectId as `DataObjectid`,
(SELECT `key` FROM sserr_dev.KeyValuePair WHERE `value` = t.SOCIETY) AS `value`
FROM input_data.temp_audio_contributor_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName ='contributor_container' AND FieldTypeName ='copyrightOwner') AS `FieldTypeid`,
t.ContributorContainerDataObjectId as `DataObjectid`,
t.COPYRIGHT_OWNER AS `value`
FROM input_data.temp_audio_contributor_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName ='contributor_container' AND FieldTypeName ='hasContract') AS `FieldTypeid`,
t.ContributorContainerDataObjectId as `DataObjectid`,
'true' AS `value`
FROM input_data.temp_audio_contributor_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName ='contributor_container' AND FieldTypeName ='guild') AS `FieldTypeid`,
t.ContributorContainerDataObjectId as `DataObjectid`,
(SELECT IFNULL(GuildId, 4) FROM sserr_dev.FunctionGuild WHERE FunctionId = t.FUNCTIONS_ID) AS `value`
FROM input_data.temp_audio_contributor_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName ='contributor_container' AND FieldTypeName ='performanceClass') AS `FieldTypeid`,
t.ContributorContainerDataObjectId as `DataObjectid`,
NULL AS `value`
FROM input_data.temp_audio_contributor_dataObject_ids t
) t 
WHERE NOT EXISTS (
	SELECT 1 FROM Fields WHERE FieldTypeid = t.`FieldTypeid` AND DataObjectid = t.`DataObjectid`
)
GROUP BY t.`FieldTypeid`,t.`DataObjectid`,t.`value`;

UPDATE Fields f
INNER JOIN input_data.temp_audio_contributor_dataObject_ids tsadoi ON tsadoi.`AudioDataObjectId` = f.DataObjectId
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
WHERE FieldTypeid = (SELECT FieldTypeid FROM temp_fieldtype_ids WHERE DataObjectName = 'audio' AND FieldTypeName = 'contributors');
