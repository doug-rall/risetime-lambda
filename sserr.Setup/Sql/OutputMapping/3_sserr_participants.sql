
INSERT IGNORE INTO Collections
( `silo`, `id`, `status` )
SELECT c.silo, c.id, c.status
FROM sow3_talent.Collections c
INNER JOIN sow3_talent.DataObjects dos ON dos.Collectionid = c.id AND dos.Collectionsilo = c.silo
WHERE dos.`templateId` = UNHEX('BA9C566DEA0C6D4D8462BE84A41A12EF');



INSERT IGNORE INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT 
`id`, 
`templateId`, 
`status`, 
`Collectionid`, 
`Collectionsilo`
FROM sow3_talent.DataObjects
WHERE `templateId` = UNHEX('BA9C566DEA0C6D4D8462BE84A41A12EF');


INSERT IGNORE INTO Fields
( `FieldTypeid`, `DataObjectid`, `id`, `value` )
SELECT t.`FieldTypeId`,
       t.`DataObjectid`,
       t.`id`,
       t.`value`
FROM sow3_talent.Fields t
WHERE `DataObjectid` IN (
	SELECT `id`
	FROM sow3_talent.DataObjects
	WHERE `templateId` = UNHEX('BA9C566DEA0C6D4D8462BE84A41A12EF')
);



INSERT IGNORE INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT 
tpdoi.DataObjectId as `id`,
UNHEX('BA9C566DEA0C6D4D8462BE84A41A12EF') as `templateId`,
1 as `status`,
null as `Collectionid`,
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `Collectionsilo`
FROM input_data.temp_participant_dataObject_ids tpdoi;

INSERT IGNORE INTO Fields
( `FieldTypeid`, `DataObjectid`, `id`, `value` )
SELECT t.`FieldTypeId`,
       t.`DataObjectid`,
        unhex(MD5(UUID())) AS `id`,
       t.`value`
FROM
(
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'participant' AND FieldTypeName = 'fullName') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_participant_dataObject_ids tpdoi WHERE tpdoi.`PARTICIPANT_ID` = t.`PARTICIPANT_ID`) AS `DataObjectid`,
CONCAT_WS(' ',
        IF(LENGTH(`LAST_NAME`),`LAST_NAME`,NULL),
        IF(LENGTH(`FIRST_NAME`),`FIRST_NAME`,NULL),
        IF(LENGTH(`MIDDLE_INITIAL`),`MIDDLE_INITIAL`,NULL)
) AS `value`
FROM input_data.participant t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'participant' AND FieldTypeName = 'lastName') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_participant_dataObject_ids tpdoi WHERE tpdoi.`PARTICIPANT_ID` = t.`PARTICIPANT_ID`) AS `DataObjectid`,
t.LAST_NAME AS `value`
FROM input_data.participant t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'participant' AND FieldTypeName = 'firstName') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_participant_dataObject_ids tpdoi WHERE tpdoi.`PARTICIPANT_ID` = t.`PARTICIPANT_ID`) AS `DataObjectid`,
t.FIRST_NAME AS `value`
FROM input_data.participant t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'participant' AND FieldTypeName = 'middleInitial') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_participant_dataObject_ids tpdoi WHERE tpdoi.`PARTICIPANT_ID` = t.`PARTICIPANT_ID`) AS `DataObjectid`,
t.MIDDLE_INITIAL AS `value`
FROM input_data.participant t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'participant' AND FieldTypeName = 'id') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_participant_dataObject_ids tpdoi WHERE tpdoi.`PARTICIPANT_ID` = t.`PARTICIPANT_ID`) AS `DataObjectid`,
t.`PARTICIPANT_ID` AS `value`
FROM input_data.participant t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'participant' AND FieldTypeName = 'status') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_participant_dataObject_ids tpdoi WHERE tpdoi.`PARTICIPANT_ID` = t.`PARTICIPANT_ID`) AS `DataObjectid`,
'ACTIVE' AS `value`
FROM input_data.participant t
) t 
WHERE t.DataObjectid NOT IN (
	SELECT DataObjectid FROM DataObjects WHERE templateId = UNHEX('BA9C566DEA0C6D4D8462BE84A41A12EF')
)
GROUP BY t.`FieldTypeid`, t.`DataObjectid`, t.`value`;
