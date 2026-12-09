CREATE OR REPLACE VIEW `vw_SEGMENTS_file`
AS
SELECT
CONCAT(ser.`id`, LPAD(s.`season`, 4, '0'), s.`itemNo`) as `SourceSystemID`,
sc.`sequence` as `ShowSegmentSeq`,
s.`title` as `AssetName`,
'SEGMENT' as `AssetType`,
s.`segmentType` as `SegmentType`,

NULL as `INITIALPLATFORM`,
NULL as `REUSEPLATFORM`,
NULL as `Network`,

s.`season` as `ProductionSeason`,
e.`id` as `EpisodeID`,
s.`elapsedTime` as `ElapsedTime`,

p.`id` as `TalentID`,          
p.`fullName` as `PARTICIPANT_NAME`,
pc.`performanceClass` as `PerformanceClass`,
pc.`character` as `CharacterName`,
pc.`performanceDate` as `PerformanceDate`,
pc.`paycode` as `PayCode`,
IF( pc.`particpantType` = 'Muppet', 'Y', 'N') as `Muppet`,
t.`guild` as `Guild`,

NULL as `DeliveryPlatform`,       -- PLATFORM??? matched from same as e
NULL as `DeliveryNetwork`,        -- production_air_dates.NETWORK
NULL as `NetworkAirDate`,         -- production_air_dates.AIR_DATE
NULL as `DistributionDate`,       -- production_distribution.DISTRIBUTION_DATE
NULL as `COUNTRY`,				  -- id matches cv_intlcountry
s.`prodDate` as `PRODUCTION_DATE`          

FROM vw_episodes e
INNER JOIN vw_segment_container sc ON sc.`Collectionsilo` = CONVERT( LEFT(e.`rundown`, 36) USING utf8mb4 ) AND sc.`CollectionId` = CONVERT( RIGHT(e.`rundown`, 36) USING utf8mb4 )
INNER JOIN vw_segments s on CONVERT( sc.`video` USING utf8mb4 ) = s.`DataObjectid`
INNER JOIN vw_series ser ON CONVERT( s.series USING utf8) = ser.DataObjectid
INNER JOIN vw_roles rol ON rol.`DataObjectId` = CONVERT( s.`roles` USING utf8mb4 )
INNER JOIN vw_participant_container pc ON CONVERT( rol.`roles_silo` USING utf8mb4 ) = pc.`Collectionsilo` AND CONVERT( rol.`roles_id` USING utf8mb4 ) = pc.`CollectionId`
INNER JOIN vw_participants p ON p.`DataObjectId` = CONVERT( pc.`participant` USING utf8mb4 )
INNER JOIN vw_talent t ON t.`participantId` = p.`id`;