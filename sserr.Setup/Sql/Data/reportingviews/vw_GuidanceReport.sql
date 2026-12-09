CREATE OR REPLACE VIEW `vw_GuidanceReport`
AS
SELECT
s.`season` as `ProductionSeason`,
e.`productionType` as `ProductionType`,
ser.name as `Series`,
s.`title` as `Segment`,
s.`segmentType` as `SegmentType`,
CONCAT(s.`season`, s.`itemNo`) as `ProdNumber`,
CONCAT(LPAD(e.`showNumber`, 4, '0')) as `SegmentNumber`,
p.`fullName` as `TalentName`,
pc.`performanceClass` as `PerformanceClass`,
pc.`paycode`, 
t.`guild`,
pc.`function` as `Function`
FROM vw_episodes e
INNER JOIN vw_segment_container sc ON sc.`Collectionsilo` = CONVERT( LEFT(e.`rundown`, 36) USING utf8mb4 ) AND sc.`CollectionId` = CONVERT( RIGHT(e.`rundown`, 36) USING utf8mb4 )
INNER JOIN vw_segments s on CONVERT( sc.`video` USING utf8mb4 ) = s.`DataObjectid`
INNER JOIN vw_series ser ON CONVERT( s.series USING utf8) = ser.DataObjectid
INNER JOIN vw_roles rol ON rol.`DataObjectId` = CONVERT( s.`roles` USING utf8mb4 )
INNER JOIN vw_participant_container pc ON CONVERT( rol.`roles_silo` USING utf8mb4 ) = pc.`Collectionsilo` AND CONVERT( rol.`roles_id` USING utf8mb4 ) = pc.`CollectionId`
INNER JOIN vw_participants p ON p.`DataObjectId` = CONVERT( pc.`participant` USING utf8mb4 )
INNER JOIN vw_talent t ON t.`participantId` = p.`id` AND t.`Function` = pc.`function`
ORDER BY s.`season`, s.`itemNo`, p.`fullName`;