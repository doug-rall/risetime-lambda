CREATE OR REPLACE VIEW vw_File_2_HBO_Core_Music_Segment_Data
AS
SELECT
e.`season` as `Season`,
e.`distribution` as `DistributionId`,
a.`title` as `Music Title`,
a.`id` as `Music ID`,
a.`subtitle` as `Music Sub Title #1`,
'' as `Music Sub Title #2`,	
'' as `Music Sub Title #3`,	
ser.`name` as `Original Series`,
NULL as `Music Tape Library`,	
a.`source` as `Music Source`,
a.`usage` as `Music Usage`,
a.`notes` as `NOTES`,
a.`recordingRights` as `Recording Rights`,
a.`recordedTime` as `Recorded Time`,
a.`recordedDate` as `Recorded Date`,
a.`season` as `Season Produced`,
NULL as `Season Arranger Last Paid`,
a.`purpose` as `PURPOSE`,
NULL as `Season Theme Last Paid`,
a.`pagesOfMusic` as `Pages of Music`,
a.`copyrightDate` as `Copyright Date`,
a.`copyrightRegNo` as `Copyright Reg. No`,
NULL as `ISWC Code`,
a.`isrcCode` as `ISRC Code`,
NULL as `Work ID`,
a.`keywords` as `KEYWORDS`
FROM vw_episodes e
INNER JOIN vw_segment_container sc ON sc.`Collectionsilo` = CONVERT( LEFT(e.`rundown`, 36) USING utf8mb4 ) AND sc.`CollectionId` = CONVERT( RIGHT(e.`rundown`, 36) USING utf8mb4 )
INNER JOIN vw_segments s on CONVERT( sc.`video` USING utf8mb4 ) = s.`DataObjectid`
INNER JOIN vw_audio_container ac ON CONVERT( s.audio_silo USING utf8mb4 ) = ac.Collectionsilo AND CONVERT( s.audio_id USING utf8mb4 ) = ac.CollectionId
INNER JOIN vw_audio a ON CONVERT( ac.audio USING utf8mb4 ) = a.DataObjectId
LEFT OUTER JOIN vw_series ser ON CONVERT( a.`originalSeries` USING utf8) = ser.DataObjectid;