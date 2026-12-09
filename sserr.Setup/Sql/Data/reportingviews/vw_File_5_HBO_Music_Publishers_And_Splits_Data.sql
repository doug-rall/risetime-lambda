CREATE OR REPLACE VIEW vw_File_5_HBO_Music_Publishers_And_Splits_Data
AS
SELECT
e.`season` as `Season`,
e.`distribution` as `DistributionId`,
a.`id` as `MUSIC_ID`,
NULL as `PUBLISHER_ID`,
NULL as `PUBLISHER`,
p.`id` as `PARTICIPANT_ID`,
NULL as `PERFORMANCE_CLASS_ID`,
pc.`performanceClass` as `PERFORMANCE_CLASS`,
NULL as `INTERESTED_PARTY_FLAG`,
NULL as `US_PERF_COLLECTION_PERCENT`,
NULL as `INTL_PERF_COLLECTION_PERCENT`,
NULL as `INTL_PERF_PAYMENT_PERCENT`,
NULL as `MECH_COLLECTION_PERCENT`,
NULL as `MECH_PAYMENT_PERCENT`,
NULL as `OWNERSHIP_PERCENT`,
NULL as `ADMINISTRATOR_FLAG`,
NULL as `WRITER_SHARE`,
NULL as `INT_PTY`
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