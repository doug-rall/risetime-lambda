INSERT INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT 
tcdoi.DataObjectId as `id`,
UNHEX('57952E34BAE411E9BF57129D27A4875A') as `templateId`,
1 as `status`,
null as `Collectionid`,
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `Collectionsilo`
FROM input_data.temp_contracts_dataObject_ids tcdoi;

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
(SELECT DataObjectId FROM input_data.temp_contracts_dataObject_ids tcdoi WHERE tcdoi.`ContractId` = t.`CONTRACT_ID`) AS `DataObjectid`,
t.CONTRACT_ID AS `value`
FROM input_data.temp_contracts t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'contract' AND FieldTypeName = 'guild') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_contracts_dataObject_ids tcdoi WHERE tcdoi.`ContractId` = t.`CONTRACT_ID`) AS `DataObjectid`,
t.GUILD_CODE AS `value`
FROM input_data.temp_contracts t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'contract' AND FieldTypeName = 'series') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_contracts_dataObject_ids tcdoi WHERE tcdoi.`ContractId` = t.`CONTRACT_ID`) AS `DataObjectid`,
(SELECT LOWER(CONCAT(
	MID(HEX(DataObjectId), 7,2),
	MID(HEX(DataObjectId), 5,2),
	MID(HEX(DataObjectId), 3,2),
	LEFT(HEX(DataObjectId), 2),'-',
	MID(HEX(DataObjectId), 11,2),
	MID(HEX(DataObjectId), 9,2),'-',
	MID(HEX(DataObjectId), 15,2),
	MID(HEX(DataObjectId), 13,2),'-',
	MID(HEX(DataObjectId), 17,4), '-', 
	RIGHT(HEX(DataObjectId), 12))
) FROM input_data.temp_series_dataObject_ids WHERE SERIES_ID = t.SERIES_ID) AS `value`
FROM input_data.temp_contracts t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'contract' AND FieldTypeName = 'season') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_contracts_dataObject_ids tcdoi WHERE tcdoi.`ContractId` = t.`CONTRACT_ID`) AS `DataObjectid`,
t.`SEASON` AS `value`
FROM input_data.temp_contracts t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'contract' AND FieldTypeName = 'function') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_contracts_dataObject_ids tcdoi WHERE tcdoi.`ContractId` = t.`CONTRACT_ID`) AS `DataObjectid`,
(SELECT FUNCTIONS_DESC FROM input_data.cv_segmentparticipantfunctions cvspf WHERE t.`FUNCTIONS_ID` = cvspf.FUNCTIONS_ID ) AS `value`
FROM input_data.temp_contracts t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'contract' AND FieldTypeName = 'noOfSegments') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_contracts_dataObject_ids tcdoi WHERE tcdoi.`ContractId` = t.`CONTRACT_ID`) AS `DataObjectid`,
NULL AS `value`
FROM input_data.temp_contracts t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'contract' AND FieldTypeName = 'rate') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_contracts_dataObject_ids tcdoi WHERE tcdoi.`ContractId` = t.`CONTRACT_ID`) AS `DataObjectid`,
t.RATE AS `value`
FROM input_data.temp_contracts t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'contract' AND FieldTypeName = 'lastModified') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_contracts_dataObject_ids tcdoi WHERE tcdoi.`ContractId` = t.`CONTRACT_ID`) AS `DataObjectid`,
NULL AS `value`
FROM input_data.temp_contracts t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'contract' AND FieldTypeName = 'temp') AS `FieldTypeid`,
(SELECT DataObjectId FROM input_data.temp_contracts_dataObject_ids tcdoi WHERE tcdoi.`ContractId` = t.`CONTRACT_ID`) AS `DataObjectid`,
'false' AS `value`
FROM input_data.temp_contracts t
) t GROUP BY t.`FieldTypeid`, t.`DataObjectid`, t.`value`;