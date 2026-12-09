CREATE OR REPLACE VIEW `vw_PRODUCTION_file`
AS
SELECT
e.`id` as `SourceSystemID`,
e.`title` as `AssetName`,
'PROGRAM' as `AssetType`,
'EPISODE' as `AssetSubtype`,
e.`productionType` as `Productiontype`,


NULL as `ReUsePlatform`,
NULL as `Network`,


e.`totalElapsedTime` as `TotalElapsedTime`,

e.`season` as `ProductionSeason`,
sc.`sequence` as `ShowSegmentSeq`,
s.`id` as `SegmentID`,
NULL as `Original SegmentID`,
s.`title` as `Segment Title`,
s.`elapsedTime` as `ElapsedTime`,
s.`segmentType` as `SegmentType`,


NULL as `DeliveryPlatform`,          -- PLATFORM???
NULL as `DeliveryNetwork`,           -- production_air_dates.NETWORK
NULL as `NetworkAirDate`,            -- production_air_dates.AIR_DATE
NULL as `DistributionDate`,          -- production_distribution.DISTRIBUTION_DATE
NULL as `Country`,                   -- id matches cv_intlcountry
NULL as `ReUse Count (WGA)`,         -- ????
NULL as `Season Count (AFTRA)`,	     -- ????
NULL as `FINAL_AIR_FLAG`,            -- FINAL AIR FLAG?
NULL as `PRODUCTION_STATUS`          -- id matches cv_productionstatus


FROM vw_episodes e
INNER JOIN vw_segment_container sc ON sc.`Collectionsilo` = CONVERT( LEFT(e.`rundown`, 36) USING utf8mb4 ) AND sc.`CollectionId` = CONVERT( RIGHT(e.`rundown`, 36) USING utf8mb4 )
INNER JOIN vw_segments s on CONVERT( sc.`video` USING utf8mb4 ) = s.`DataObjectid`;