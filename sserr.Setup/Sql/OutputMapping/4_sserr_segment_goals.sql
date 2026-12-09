INSERT INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT 
GoalDataObjectId as `id`,
UNHEX('1F6D88567E3DF24FB9C8A031DB41D33A') as `templateId`,
1 as `status`,
null as `Collectionid`,
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `Collectionsilo`
FROM input_data.temp_segment_goal_dataObject_ids;

INSERT INTO Fields
( `FieldTypeid`, `DataObjectid`, `id`, `value` )

SELECT t.`FieldTypeId`,
       t.`DataObjectid`,
        unhex(MD5(UUID())) AS `id`,
       t.`value`
FROM
(
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'goals' AND FieldTypeName = 'goals') AS `FieldTypeid`,
t.GoalDataObjectId as `DataObjectid`,
t.GoalValues AS `value`
FROM input_data.temp_segment_goal_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'goals' AND FieldTypeName = 'secondaryGoals') AS `FieldTypeid`,
t.GoalDataObjectId as `DataObjectid`,
null AS `value`
FROM input_data.temp_segment_goal_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'goals' AND FieldTypeName = 'lastModified') AS `FieldTypeid`,
t.GoalDataObjectId as `DataObjectid`,
null AS `value`
FROM input_data.temp_segment_goal_dataObject_ids t
) t GROUP BY t.`FieldTypeid`, t.`DataObjectid`, t.`value`;

UPDATE Fields f
INNER JOIN input_data.temp_segment_goal_dataObject_ids tsgdoi ON tsgdoi.SegmentDataObjectId = f.DataObjectId
SET f.value = LOWER(CONCAT(
	MID(HEX(tsgdoi.GoalDataObjectId), 7,2),
	MID(HEX(tsgdoi.GoalDataObjectId), 5,2),
	MID(HEX(tsgdoi.GoalDataObjectId), 3,2),
	LEFT(HEX(tsgdoi.GoalDataObjectId), 2),'-',
	MID(HEX(tsgdoi.GoalDataObjectId), 11,2),
	MID(HEX(tsgdoi.GoalDataObjectId), 9,2),'-',
	MID(HEX(tsgdoi.GoalDataObjectId), 15,2),
	MID(HEX(tsgdoi.GoalDataObjectId), 13,2),'-',
	MID(HEX(tsgdoi.GoalDataObjectId), 17,4), '-', 
	RIGHT(HEX(tsgdoi.GoalDataObjectId), 12))
)
WHERE FieldTypeid = (SELECT FieldTypeid FROM temp_fieldtype_ids WHERE DataObjectName = 'segment' AND FieldTypeName = 'goals');