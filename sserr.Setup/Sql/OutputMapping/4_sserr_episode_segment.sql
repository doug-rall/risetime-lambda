INSERT INTO Collections
( `silo`, `id`, `status` )
SELECT 
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `silo`,
tesdoi.CollectionId as `id`,
1 as `status`
FROM input_data.temp_episode_segment_dataObject_ids tesdoi
GROUP BY tesdoi.CollectionId;

#INSERT INTO DataObjects with segment container template id
INSERT INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT 
tesdoi.SegmentContainerDataObjectId as `id`,
UNHEX('D84E44D8DCBC484FA664BD513030E323') as `templateId`,
1 as `status`,
null as `Collectionid`,
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `Collectionsilo`
FROM input_data.temp_episode_segment_dataObject_ids tesdoi;

INSERT INTO Fields
( `FieldTypeid`, `DataObjectid`, `id`, `value` )
SELECT t.`FieldTypeId`,
       t.`DataObjectid`,
        unhex(MD5(UUID())) AS `id`,
       t.`value`
FROM
(
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment_container' AND FieldTypeName = 'video') AS `FieldTypeid`,
t.SegmentContainerDataObjectId as `DataObjectid`,
LOWER(CONCAT(
	MID(HEX(t.SegmentDataObjectId), 7,2),
	MID(HEX(t.SegmentDataObjectId), 5,2),
	MID(HEX(t.SegmentDataObjectId), 3,2),
	LEFT(HEX(t.SegmentDataObjectId), 2),'-',
	MID(HEX(t.SegmentDataObjectId), 11,2),
	MID(HEX(t.SegmentDataObjectId), 9,2),'-',
	MID(HEX(t.SegmentDataObjectId), 15,2),
	MID(HEX(t.SegmentDataObjectId), 13,2),'-',
	MID(HEX(t.SegmentDataObjectId), 17,4), '-', 
	RIGHT(HEX(t.SegmentDataObjectId), 12))
) AS `value`
FROM input_data.temp_episode_segment_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment_container' AND FieldTypeName = 'id') AS `FieldTypeid`,
t.SegmentContainerDataObjectId as `DataObjectid`,
null AS `value`
FROM input_data.temp_episode_segment_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment_container' AND FieldTypeName = 'lastModified') AS `FieldTypeid`,
t.SegmentContainerDataObjectId as `DataObjectid`,
null AS `value`
FROM input_data.temp_episode_segment_dataObject_ids t
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment_container' AND FieldTypeName = 'sequence') AS `FieldTypeid`,
t.SegmentContainerDataObjectId as `DataObjectid`,
r.`ORDER_IN_PRODUCTION` AS `value`
FROM input_data.temp_episode_segment_dataObject_ids t
INNER JOIN input_data.rundown r ON t.RightSegmentID = r.RightSegmentId AND t.ORDER_IN_PRODUCTION = r.ORDER_IN_PRODUCTION AND r.PRODUCTION_ID = t.PRODUCTION_ID
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'segment_container' AND FieldTypeName = 'elapsedTime') AS `FieldTypeid`,
t.SegmentContainerDataObjectId as `DataObjectid`,
r.`ELAPSED_TIME` AS `value`
FROM input_data.temp_episode_segment_dataObject_ids t
INNER JOIN input_data.rundown r ON t.RightSegmentID = r.RightSegmentId AND t.ORDER_IN_PRODUCTION = r.ORDER_IN_PRODUCTION AND t.PRODUCTION_ID = r.PRODUCTION_ID
) t GROUP BY t.`FieldTypeid`, t.`DataObjectid`, t.`value`;

UPDATE DataObjects d
INNER JOIN input_data.temp_episode_segment_dataObject_ids tesdoi ON d.id = tesdoi.SegmentContainerDataObjectId
SET d.collectionid = tesdoi.collectionid;

UPDATE Fields f
INNER JOIN input_data.temp_episode_segment_dataObject_ids tesdoi ON tesdoi.EpisodeDataObjectId = f.DataObjectId
SET f.value = CONCAT('7817cbdf-1de3-47b5-a952-c189b4a3a071_', LOWER(CONCAT(
	MID(HEX(tesdoi.collectionid), 7,2),
	MID(HEX(tesdoi.collectionid), 5,2),
	MID(HEX(tesdoi.collectionid), 3,2),
	LEFT(HEX(tesdoi.collectionid), 2),'-',
	MID(HEX(tesdoi.collectionid), 11,2),
	MID(HEX(tesdoi.collectionid), 9,2),'-',
	MID(HEX(tesdoi.collectionid), 15,2),
	MID(HEX(tesdoi.collectionid), 13,2),'-',
	MID(HEX(tesdoi.collectionid), 17,4), '-', 
	RIGHT(HEX(tesdoi.collectionid), 12))
))
WHERE FieldTypeid = (SELECT FieldTypeid FROM temp_fieldtype_ids WHERE DataObjectName = 'episode' AND FieldTypeName = 'rundown');




DROP TABLE IF EXISTS `temp_versions`;


CREATE TABLE `temp_versions`
SELECT 
    unhex(MD5(UUID())) 'id',
	'1' as 'versionId',
    '1' as 'versionType',
	unhex(MD5(UUID())) 'versionCollectionId',
    e.`DataObjectId` as `episodeDataObjectId`,
	e.`id` as 'SAMID',
    '2' as 'language',
    '2' as 'versionStatus',
    null as 'techNotes',
    Concat( LOWER(CONCAT(
				MID(HEX(e.`rundown_silo`), 7,2),
				MID(HEX(e.`rundown_silo`), 5,2),
				MID(HEX(e.`rundown_silo`), 3,2),
				LEFT(HEX(e.`rundown_silo`), 2),'-',
				MID(HEX(e.`rundown_silo`), 11,2),
				MID(HEX(e.`rundown_silo`), 9,2),'-',
				MID(HEX(e.`rundown_silo`), 15,2),
				MID(HEX(e.`rundown_silo`), 13,2),'-',
				MID(HEX(e.`rundown_silo`), 17,4), '-', 
				RIGHT(HEX(e.`rundown_silo`), 12))), 
				'_',
				LOWER(CONCAT(
				MID(HEX(e.`rundown_id`), 7,2),
				MID(HEX(e.`rundown_id`), 5,2),
				MID(HEX(e.`rundown_id`), 3,2),
				LEFT(HEX(e.`rundown_id`), 2),'-',
				MID(HEX(e.`rundown_id`), 11,2),
				MID(HEX(e.`rundown_id`), 9,2),'-',
				MID(HEX(e.`rundown_id`), 15,2),
				MID(HEX(e.`rundown_id`), 13,2),'-',
				MID(HEX(e.`rundown_id`), 17,4), '-', 
				RIGHT(HEX(e.`rundown_id`), 12)))
    ) AS `rundown`,
    
    IF(`season` = 1, 
    LOWER(CONCAT(
				MID('D5ECF7AC12638A4B910153F9B2C55FD2', 7,2),
				MID('D5ECF7AC12638A4B910153F9B2C55FD2', 5,2),
				MID('D5ECF7AC12638A4B910153F9B2C55FD2', 3,2),
				LEFT('D5ECF7AC12638A4B910153F9B2C55FD2', 2),'-',
				MID('D5ECF7AC12638A4B910153F9B2C55FD2', 11,2),
				MID('D5ECF7AC12638A4B910153F9B2C55FD2', 9,2),'-',
				MID('D5ECF7AC12638A4B910153F9B2C55FD2', 15,2),
				MID('D5ECF7AC12638A4B910153F9B2C55FD2', 13,2),'-',
				MID('D5ECF7AC12638A4B910153F9B2C55FD2', 17,4), '-', 
				RIGHT('D5ECF7AC12638A4B910153F9B2C55FD2', 12))),       -- HBO
    LOWER(CONCAT(
				MID('498C631BF8122849B5CD56EBC06484A9', 7,2),   -- HBO MAX
				MID('498C631BF8122849B5CD56EBC06484A9', 5,2),
				MID('498C631BF8122849B5CD56EBC06484A9', 3,2),
				LEFT('498C631BF8122849B5CD56EBC06484A9', 2),'-',
				MID('498C631BF8122849B5CD56EBC06484A9', 11,2),
				MID('498C631BF8122849B5CD56EBC06484A9', 9,2),'-',
				MID('498C631BF8122849B5CD56EBC06484A9', 15,2),
				MID('498C631BF8122849B5CD56EBC06484A9', 13,2),'-',
				MID('498C631BF8122849B5CD56EBC06484A9', 17,4), '-', 
				RIGHT('498C631BF8122849B5CD56EBC06484A9', 12)))) as 'Distributor',		
    '42' as 'platform',
    'true' as 'isCanonical'
FROM vwfx_episodes e;





INSERT IGNORE INTO Collections
( `silo`, `id`, `status` )
SELECT UNHEX('DFCB1778E31DB547A952C189B4A3A071') `silo`, 
		tv.`versionCollectionId`, 
		1 `status`
FROM temp_versions tv;


INSERT IGNORE INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT 
tv.`id` as `id`,
UNHEX('7533E3690440C243A50F957B13280E5D') as `templateId`,
1 as `status`,
tv.`versionCollectionId` as `Collectionid`,
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `Collectionsilo`
FROM temp_versions tv;





















INSERT IGNORE INTO Fields
( `FieldTypeid`, `DataObjectid`, `id`, `value` )
SELECT t.`FieldTypeId`,
       t.`DataObjectid`,
        unhex(MD5(UUID())) AS `id`,
       t.`value`
FROM
(
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'version' AND FieldTypeName = 'collectionID') AS `FieldTypeid`,
tv.`id` AS `DataObjectid`,
tv.`versionCollectionId` AS `value`
FROM temp_versions tv
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'version' AND FieldTypeName = 'distribution') AS `FieldTypeid`,
tv.`id` AS `DataObjectid`,
null AS `value`
FROM temp_versions tv
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'version' AND FieldTypeName = 'distributor') AS `FieldTypeid`,
tv.`id` AS `DataObjectid`,
tv.`Distributor` AS `value`
FROM temp_versions tv
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'version' AND FieldTypeName = 'languages') AS `FieldTypeid`,
tv.`id` AS `DataObjectid`,
CONCAT( '[', tv.`language`, ']' ) AS `value`
FROM temp_versions tv
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'version' AND FieldTypeName = 'neglectForSeason') AS `FieldTypeid`,
tv.`id` AS `DataObjectid`,
null AS `value`
FROM temp_versions tv
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'version' AND FieldTypeName = 'originalAudioID') AS `FieldTypeid`,
tv.`id` AS `DataObjectid`,
null AS `value`
FROM temp_versions tv
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'version' AND FieldTypeName = 'originalVideoID') AS `FieldTypeid`,
tv.`id` AS `DataObjectid`,
null AS `value`
FROM temp_versions tv
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'version' AND FieldTypeName = 'platform') AS `FieldTypeid`,
tv.`id` AS `DataObjectid`,
tv.`platform` AS `value`
FROM temp_versions tv
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'version' AND FieldTypeName = 'rundown') AS `FieldTypeid`,
tv.`id` AS `DataObjectid`,
tv.`rundown` AS `value`
FROM temp_versions tv
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'version' AND FieldTypeName = 'samID') AS `FieldTypeid`,
tv.`id` AS `DataObjectid`,
tv.`SAMID` AS `value`
FROM temp_versions tv
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'version' AND FieldTypeName = 'sortByDate') AS `FieldTypeid`,
tv.`id` AS `DataObjectid`,
null AS `value`
FROM temp_versions tv
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'version' AND FieldTypeName = 'techNotes') AS `FieldTypeid`,
tv.`id` AS `DataObjectid`,
NULL AS `value`
FROM temp_versions tv
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'version' AND FieldTypeName = 'versionId') AS `FieldTypeid`,
tv.`id` AS `DataObjectid`,
tv.`versionId` AS `value`
FROM temp_versions tv
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'version' AND FieldTypeName = 'versionStatus') AS `FieldTypeid`,
tv.`id` AS `DataObjectid`,
tv.`versionStatus` AS `value`
FROM temp_versions tv
UNION
SELECT 
(SELECT FieldTypeId FROM temp_fieldtype_ids WHERE DataObjectName = 'version' AND FieldTypeName = 'versionType') AS `FieldTypeid`,
tv.`id` AS `DataObjectid`,
tv.`versionType` AS `value`
FROM temp_versions tv
) t GROUP BY t.`FieldTypeid`, t.`DataObjectid`, t.`value`;


UPDATE Fields f
INNER JOIN temp_versions tv ON tv.`episodeDataObjectId` = f.`DataObjectid`
SET `value` = CONCAT( '7817cbdf-1de3-47b5-a952-c189b4a3a071_',
				LOWER(CONCAT(
				MID(HEX(tv.`versionCollectionId`), 7,2),
				MID(HEX(tv.`versionCollectionId`), 5,2),
				MID(HEX(tv.`versionCollectionId`), 3,2),
				LEFT(HEX(tv.`versionCollectionId`), 2),'-',
				MID(HEX(tv.`versionCollectionId`), 11,2),
				MID(HEX(tv.`versionCollectionId`), 9,2),'-',
				MID(HEX(tv.`versionCollectionId`), 15,2),
				MID(HEX(tv.`versionCollectionId`), 13,2),'-',
				MID(HEX(tv.`versionCollectionId`), 17,4), '-', 
				RIGHT(HEX(tv.`versionCollectionId`), 12))))
WHERE f.`FieldTypeid` = UNHEX('C691F2EC93BFB5429891DEED0C27A560');


-- insert distributors
INSERT IGNORE INTO DataObjects
( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo` )
SELECT `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo`
FROM sserr_dev.DataObjects dos
WHERE dos.templateId = UNHEX('CEE54CC0003BE3439794F15266919314');

INSERT IGNORE INTO Fields
( `FieldTypeid`, `DataObjectid`, `id`, `value`, `Collectionid`, `Collectionsilo` )
SELECT `FieldTypeid`, `DataObjectid`, `id`, `value`, `Collectionid`, `Collectionsilo`
FROM sserr_dev.Fields f
WHERE f.DataObjectid IN (
	SELECT id
	FROM sserr_dev.DataObjects dos
	WHERE dos.templateId = UNHEX('CEE54CC0003BE3439794F15266919314')
);



