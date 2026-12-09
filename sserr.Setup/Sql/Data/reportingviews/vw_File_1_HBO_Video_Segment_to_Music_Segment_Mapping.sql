CREATE OR REPLACE VIEW vw_File_1_HBO_Video_Segment_to_Music_Segment_Mapping
AS
SELECT
e.`season` as `Season`,
e.`distribution` as `DistributionId`,
e.`id` as `SourceSystemID`,
CONCAT(ser.`id`, LPAD(s.`season`, 4, '0'), s.`itemNo`) as `SegmentID`,
a.`id` as `MUSIC_ID`
FROM vw_episodes e
INNER JOIN vw_segment_container sc ON sc.`Collectionsilo` = CONVERT( LEFT(e.`rundown`, 36) USING utf8mb4 ) AND sc.`CollectionId` = CONVERT( RIGHT(e.`rundown`, 36) USING utf8mb4 )
INNER JOIN vw_segments s on CONVERT( sc.`video` USING utf8mb4 ) = s.`DataObjectid`
INNER JOIN vw_series ser ON CONVERT( s.series USING utf8) = ser.DataObjectid
INNER JOIN vw_audio_container ac ON CONVERT( s.audio_silo USING utf8mb4 ) = ac.Collectionsilo AND CONVERT( s.audio_id USING utf8mb4 ) = ac.CollectionId
INNER JOIN vw_audio a ON CONVERT( ac.audio USING utf8mb4 ) = a.DataObjectId;