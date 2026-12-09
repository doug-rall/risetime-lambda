CREATE OR REPLACE VIEW vw_File_3_Music_Participants_Data
AS
SELECT
e.`season` as `Season`,
e.`distribution` as `DistributionId`,
e.`id` as `SourceSystemID`,
CONCAT(ser.`id`, LPAD(s.`season`, 4, '0'), s.`itemNo`) as `SegmentID`,
a.`id` as `MUSIC_ID`,
p.`id` as `PARTICIPANT_ID`,
pc.`performanceClass` as `PERFORMANCE_CLASS_DESC`,	
pc.`paycode` as `PAY_CODE`
FROM vw_episodes e
INNER JOIN vw_segment_container sc ON sc.`Collectionsilo` = CONVERT( LEFT(e.`rundown`, 36) USING utf8mb4 ) AND sc.`CollectionId` = CONVERT( RIGHT(e.`rundown`, 36) USING utf8mb4 )
INNER JOIN vw_segments s on CONVERT( sc.`video` USING utf8mb4 ) = s.`DataObjectid`
INNER JOIN vw_series ser ON CONVERT( s.series USING utf8) = ser.DataObjectid
INNER JOIN vw_audio_container ac ON CONVERT( s.audio_silo USING utf8mb4 ) = ac.Collectionsilo AND CONVERT( s.audio_id USING utf8mb4 ) = ac.CollectionId
INNER JOIN vw_audio a ON CONVERT( ac.audio USING utf8mb4 ) = a.DataObjectId
INNER JOIN  vw_roles rol ON rol.`DataObjectId` = CONVERT( s.`roles` USING utf8mb4 )
INNER JOIN vw_participant_container pc ON CONVERT( rol.`roles_silo` USING utf8mb4 ) = pc.`Collectionsilo` AND CONVERT( rol.`roles_id` USING utf8mb4 ) = pc.`CollectionId`
INNER JOIN vw_participants p ON p.`DataObjectId` = CONVERT( pc.`participant` USING utf8mb4 )
WHERE pc.`function` IN ( 'ACTOR/MUSICIAN', 'LYRICIST', 'COMPOSER', 'MUSICIAN' );