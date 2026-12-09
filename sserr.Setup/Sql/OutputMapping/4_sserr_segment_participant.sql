INSERT INTO Collections
( `silo`, `id`, `status` )
SELECT 
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `silo`,
tspdoi.KeyCharacterCollectionId as `id`,
1 as `status`
FROM input_data.temp_segment_participant_dataObject_ids tspdoi
GROUP BY tspdoi.KeyCharacterCollectionId;

INSERT INTO Collections
( `silo`, `id`, `status` )
SELECT 
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `silo`,
tspdoi.NonKeyCharacterCollectionId as `id`,
1 as `status`
FROM input_data.temp_segment_participant_dataObject_ids tspdoi
GROUP BY tspdoi.NonKeyCharacterCollectionId;

INSERT INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT 
tspdoi.ParticipantContainerDataObjectId as `id`,
UNHEX('A8534EB010A8DD44819C60D7FFD49873') as `templateId`,
1 as `status`,
tspdoi.KeyCharacterCollectionId as `Collectionid`,
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `Collectionsilo`
FROM input_data.temp_segment_participant_dataObject_ids tspdoi
WHERE tspdoi.IsKeyCharacter = 1;

INSERT INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT 
tspdoi.ParticipantContainerDataObjectId as `id`,
UNHEX('A8534EB010A8DD44819C60D7FFD49873') as `templateId`,
1 as `status`,
tspdoi.NonKeyCharacterCollectionId as `Collectionid`,
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `Collectionsilo`
FROM input_data.temp_segment_participant_dataObject_ids tspdoi
WHERE tspdoi.IsKeyCharacter = 0;

INSERT INTO Fields
( `FieldTypeid`, `DataObjectid`, `id`, `value` )
SELECT t.`FieldTypeId`,
       t.`DataObjectid`,
        unhex(MD5(UUID())) AS `id`,
       t.`value`
FROM
(
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'participant_container' AND FieldTypeName = 'participant') AS `FieldTypeid`,
t.ParticipantContainerDataObjectId as `DataObjectid`,
LOWER(CONCAT(
	MID(HEX(t.ParticipantDataObjectId), 7,2),
	MID(HEX(t.ParticipantDataObjectId), 5,2),
	MID(HEX(t.ParticipantDataObjectId), 3,2),
	LEFT(HEX(t.ParticipantDataObjectId), 2),'-',
	MID(HEX(t.ParticipantDataObjectId), 11,2),
	MID(HEX(t.ParticipantDataObjectId), 9,2),'-',
	MID(HEX(t.ParticipantDataObjectId), 15,2),
	MID(HEX(t.ParticipantDataObjectId), 13,2),'-',
	MID(HEX(t.ParticipantDataObjectId), 17,4), '-', 
	RIGHT(HEX(t.ParticipantDataObjectId), 12))
) AS `value`
FROM input_data.temp_segment_participant_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'participant_container' AND FieldTypeName = 'lastModified') AS `FieldTypeid`,
t.ParticipantContainerDataObjectId as `DataObjectid`,
null AS `value`
FROM input_data.temp_segment_participant_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'participant_container' AND FieldTypeName = 'character') AS `FieldTypeid`,
t.ParticipantContainerDataObjectId as `DataObjectid`,
(SELECT `name` FROM sow3_talent.Roles WHERE id = t.CHARACTER_ID) AS `value`
FROM input_data.temp_segment_participant_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'participant_container' AND FieldTypeName = 'performanceDate') AS `FieldTypeid`,
t.ParticipantContainerDataObjectId as `DataObjectid`,
t.PERFORMANCE_DATE AS `value`
FROM input_data.temp_segment_participant_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'participant_container' AND FieldTypeName = 'function') AS `FieldTypeid`,
t.ParticipantContainerDataObjectId as `DataObjectid`,
t.FUNCTIONS_ID AS `value`
FROM input_data.temp_segment_participant_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'participant_container' AND FieldTypeName = 'performanceClass') AS `FieldTypeid`,
t.ParticipantContainerDataObjectId as `DataObjectid`,
t.PERFORMANCE_CLASS_ID AS `value`
FROM input_data.temp_segment_participant_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'participant_container' AND FieldTypeName = 'guild') AS `FieldTypeid`,
t.ParticipantContainerDataObjectId as `DataObjectid`,
IFNULL(fg.GuildId, 4) AS `value`
FROM input_data.temp_segment_participant_dataObject_ids t
LEFT JOIN sow3_talent.FunctionGuild fg ON t.FUNCTIONS_ID = fg.FunctionId
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'participant_container' AND FieldTypeName = 'hasContract') AS `FieldTypeid`,
t.ParticipantContainerDataObjectId as `DataObjectid`,
'true' AS `value`
FROM input_data.temp_segment_participant_dataObject_ids t
) t GROUP BY t.`FieldTypeid`, t.`DataObjectid`, t.`value`;

INSERT INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT 
tspdoi.RoleDataObjectId as `id`,
UNHEX('DF5CA2283F851C418A02F34EFAE9C91B') as `templateId`,
1 as `status`,
null as `Collectionid`,
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `Collectionsilo`
FROM input_data.temp_segment_participant_dataObject_ids tspdoi
GROUP BY tspdoi.RoleDataObjectId;

INSERT INTO Fields
( `FieldTypeid`, `DataObjectid`, `id`, `value` )
SELECT t.`FieldTypeId`,
       t.`DataObjectid`,
       unhex(MD5(UUID())) AS `id`,
       t.`value`
FROM
(
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'roles' AND FieldTypeName = 'roles') AS `FieldTypeid`,
t.RoleDataObjectId AS `DataObjectid`,
CONCAT('7817cbdf-1de3-47b5-a952-c189b4a3a071_', LOWER(CONCAT(
	MID(HEX(t.NonKeyCharacterCollectionId), 7,2),
	MID(HEX(t.NonKeyCharacterCollectionId), 5,2),
	MID(HEX(t.NonKeyCharacterCollectionId), 3,2),
	LEFT(HEX(t.NonKeyCharacterCollectionId), 2),'-',
	MID(HEX(t.NonKeyCharacterCollectionId), 11,2),
	MID(HEX(t.NonKeyCharacterCollectionId), 9,2),'-',
	MID(HEX(t.NonKeyCharacterCollectionId), 15,2),
	MID(HEX(t.NonKeyCharacterCollectionId), 13,2),'-',
	MID(HEX(t.NonKeyCharacterCollectionId), 17,4), '-', 
	RIGHT(HEX(t.NonKeyCharacterCollectionId), 12))
)) AS `value`
FROM input_data.temp_segment_participant_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'roles' AND FieldTypeName = 'keyCharacters') AS `FieldTypeid`,
t.RoleDataObjectId as `DataObjectid`,
CONCAT('7817cbdf-1de3-47b5-a952-c189b4a3a071_', LOWER(CONCAT(
	MID(HEX(t.KeyCharacterCollectionId), 7,2),
	MID(HEX(t.KeyCharacterCollectionId), 5,2),
	MID(HEX(t.KeyCharacterCollectionId), 3,2),
	LEFT(HEX(t.KeyCharacterCollectionId), 2),'-',
	MID(HEX(t.KeyCharacterCollectionId), 11,2),
	MID(HEX(t.KeyCharacterCollectionId), 9,2),'-',
	MID(HEX(t.KeyCharacterCollectionId), 15,2),
	MID(HEX(t.KeyCharacterCollectionId), 13,2),'-',
	MID(HEX(t.KeyCharacterCollectionId), 17,4), '-', 
	RIGHT(HEX(t.KeyCharacterCollectionId), 12))
)) AS `value`
FROM input_data.temp_segment_participant_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'roles' AND FieldTypeName = 'lastModified') AS `FieldTypeid`,
t.RoleDataObjectId as `DataObjectid`,
null AS `value`
FROM input_data.temp_segment_participant_dataObject_ids t
) t GROUP BY t.`FieldTypeid`, t.`DataObjectid`, t.`value`;

UPDATE Fields f
INNER JOIN input_data.temp_segment_participant_dataObject_ids tspdoi ON tspdoi.SegmentDataObjectId = f.DataObjectId
SET f.value = LOWER(CONCAT(
	MID(HEX(tspdoi.RoleDataObjectId), 7,2),
	MID(HEX(tspdoi.RoleDataObjectId), 5,2),
	MID(HEX(tspdoi.RoleDataObjectId), 3,2),
	LEFT(HEX(tspdoi.RoleDataObjectId), 2),'-',
	MID(HEX(tspdoi.RoleDataObjectId), 11,2),
	MID(HEX(tspdoi.RoleDataObjectId), 9,2),'-',
	MID(HEX(tspdoi.RoleDataObjectId), 15,2),
	MID(HEX(tspdoi.RoleDataObjectId), 13,2),'-',
	MID(HEX(tspdoi.RoleDataObjectId), 17,4), '-', 
	RIGHT(HEX(tspdoi.RoleDataObjectId), 12))
)
WHERE FieldTypeid = (SELECT FieldTypeid FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'roles');
