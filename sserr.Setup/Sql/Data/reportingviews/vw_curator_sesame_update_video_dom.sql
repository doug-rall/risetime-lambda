CREATE OR REPLACE VIEW vw_curator_sesame_update_video_dom
AS
SELECT
CONCAT(ser.`id`, LPAD(segs.`season`, 4, '0'), segs.`itemNo`) as `SES_Item_Id`,  -- SAM ID
CONCAT(ser.`id`, "-", LPAD(segs.`season`, 4, '0'), "-", segs.`itemNo`) as `SES_Dis_Id`,   -- SAM ID with hyphens
ser.`name` as `SES_Brand`,    -- 
'' as `SES_Sub_Brand`,
'' as `SES_Initiative`,
ser.`name` as `SES_Series`,
segs.`season` as `SES_Prod_Season`,        -- Segment season
segs.`itemNo` as `SES_Prod_Item`,          -- Segment itemNo
segs.`title` as `SES_Title`,              -- Segment Title
segs.`synopsis` as `SES_Synopsis`,        -- Segment Synopsis
segs.`segmentType` as `SES_Seg_Type`,     -- Segment Type
segs.`status` as `SES_Seg_Status`,        -- Segment Status

( SELECT TRIM( LEADING ';' FROM GROUP_CONCAT(DISTINCT(SES_Goal_Level1) SEPARATOR ';'))
FROM vw_hier_goals
where goals.goals LIKE CONCAT( '%"', description, '"%' )) as `SES_Goal_Level1`,  -- 

( SELECT TRIM( LEADING ';' FROM GROUP_CONCAT(DISTINCT(SES_Goal_Level2) SEPARATOR ';'))
FROM vw_hier_goals
where goals.goals LIKE CONCAT( '%"', description, '"%' )) as `SES_Goal_Level2`,  -- 

( SELECT TRIM( LEADING ';' FROM GROUP_CONCAT(DISTINCT(SES_Goal_Level3) SEPARATOR ';'))
FROM vw_hier_goals
where goals.goals LIKE CONCAT( '%"', description, '"%' )) as `SES_Goal_Level3`,  -- 

( SELECT TRIM( LEADING ';' FROM GROUP_CONCAT(DISTINCT(SES_Goal_Level4) SEPARATOR ';'))
FROM vw_hier_goals
where goals.goals LIKE CONCAT( '%"', description, '"%' )) as `SES_Goal_Level4`,  -- 

( SELECT TRIM( LEADING ';' FROM GROUP_CONCAT(DISTINCT(SES_Goal_Level5) SEPARATOR ';'))
FROM vw_hier_goals
where goals.goals LIKE CONCAT( '%"', description, '"%' )) as `SES_Goal_Level5`,  -- 

COALESCE(idsd.`theme`, '') as `SES_Theme`,        -- 
idsd.`scene` as `SES_Scene`,        -- 
segs.`language` as `SES_Language`,                -- Segment Language
segs.`elapsedTime` as `SES_Elaps_Time`,           -- Segment Elapsed Time
segs.`keywords` as `SES_Keywords`,                -- Segment Keywords
'CAS-TECHNICAL OPERATIONS' as `SES_FulAppGrp`,    -- 
(  
	SELECT TRIM( LEADING ';' FROM GROUP_CONCAT(DISTINCT(pc.`character`) SEPARATOR ';'))
	FROM vw_roles rol
	INNER JOIN vw_participant_container pc ON CONVERT( rol.`keyCharacters_silo` USING utf8mb4 ) = pc.`Collectionsilo` AND CONVERT( rol.`keyCharacters_id` USING utf8mb4 ) = pc.`CollectionId`
	WHERE pc.`function` = 'CAST/MUPPET' AND rol.`DataObjectId` = CONVERT( segs.`roles` USING utf8mb4 )
) as `SES_Character`,    -- 
(  
	SELECT TRIM( LEADING ';' FROM GROUP_CONCAT(DISTINCT(fullName) SEPARATOR ';'))
	FROM vw_roles rol
	INNER JOIN vw_participant_container pc ON CONVERT( rol.`roles_silo` USING utf8mb4 ) = pc.`Collectionsilo` AND CONVERT( rol.`roles_id` USING utf8mb4 ) = pc.`CollectionId`
	INNER JOIN vw_participants p ON p.`DataObjectId` = CONVERT( pc.`participant` USING utf8mb4 )
	WHERE pc.`function` = 'WRITER' AND rol.`DataObjectId` = CONVERT( segs.`roles` USING utf8mb4 )
) as `SES_Writer2`,      -- 
NULL as `SES_Reel_Info`,    --
(  
	SELECT TRIM( LEADING ';' FROM GROUP_CONCAT(DISTINCT(fullName) SEPARATOR ';'))
	FROM vw_roles rol
	INNER JOIN vw_participant_container pc ON CONVERT( rol.`roles_silo` USING utf8mb4 ) = pc.`Collectionsilo` AND CONVERT( rol.`roles_id` USING utf8mb4 ) = pc.`CollectionId`
	INNER JOIN vw_participants p ON p.`DataObjectId` = CONVERT( pc.`participant` USING utf8mb4 )
	WHERE pc.`function` = 'CELEBRITY' AND rol.`DataObjectId` = CONVERT( segs.`roles` USING utf8mb4 )
) as `SES_Celebrity2`,   --
(  
	SELECT TRIM( LEADING ';' FROM GROUP_CONCAT(DISTINCT(fullName) SEPARATOR ';'))
	FROM vw_roles rol
	INNER JOIN vw_participant_container pc ON CONVERT( rol.`keyCharacters_silo` USING utf8mb4 ) = pc.`Collectionsilo` AND CONVERT( rol.`keyCharacters_id` USING utf8mb4 ) = pc.`CollectionId`
	INNER JOIN vw_participants p ON p.`DataObjectId` = CONVERT( pc.`participant` USING utf8mb4 )
	WHERE pc.`function` = 'CAST/MUPPET' AND rol.`DataObjectId` = CONVERT( segs.`roles` USING utf8mb4 )
) as `SES_Cast_Mupet2`,  --
(  
	SELECT TRIM( LEADING ';' FROM GROUP_CONCAT(DISTINCT(fullName) SEPARATOR ';'))
	FROM vw_roles rol
	INNER JOIN vw_participant_container pc ON CONVERT( rol.`keyCharacters_silo` USING utf8mb4 ) = pc.`Collectionsilo` AND CONVERT( rol.`keyCharacters_id` USING utf8mb4 ) = pc.`CollectionId`
	INNER JOIN vw_participants p ON p.`DataObjectId` = CONVERT( pc.`participant` USING utf8mb4 )
	WHERE pc.`function` = 'CAST/ACTOR' AND rol.`DataObjectId` = CONVERT( segs.`roles` USING utf8mb4 )
) as `SES_Cast_Actor2`,  --
a.title as `SES_Music2`,       --
(  
	SELECT TRIM( LEADING ';' FROM GROUP_CONCAT(DISTINCT(fullName) SEPARATOR ';'))
	FROM vw_roles rol
	INNER JOIN vw_participant_container pc ON CONVERT( rol.`roles_silo` USING utf8mb4 ) = pc.`Collectionsilo` AND CONVERT( rol.`roles_id` USING utf8mb4 ) = pc.`CollectionId`
	INNER JOIN vw_participants p ON p.`DataObjectId` = CONVERT( pc.`participant` USING utf8mb4 )
	WHERE pc.`function` = 'COMPOSER' AND rol.`DataObjectId` = CONVERT( segs.`roles` USING utf8mb4 )
) as `SES_Composer2`,    --
(  
	SELECT TRIM( LEADING ';' FROM GROUP_CONCAT(DISTINCT(fullName) SEPARATOR ';'))
	FROM vw_roles rol
	INNER JOIN vw_participant_container pc ON CONVERT( rol.`roles_silo` USING utf8mb4 ) = pc.`Collectionsilo` AND CONVERT( rol.`roles_id` USING utf8mb4 ) = pc.`CollectionId`
	INNER JOIN vw_participants p ON p.`DataObjectId` = CONVERT( pc.`participant` USING utf8mb4 )
	WHERE pc.`function` = 'PRODUCER' AND rol.`DataObjectId` = CONVERT( segs.`roles` USING utf8mb4 )
) as `SES_Producer`,     --
NULL as `SES_Publisher2`,   --
(  
	SELECT TRIM( LEADING ';' FROM GROUP_CONCAT(DISTINCT(fullName) SEPARATOR ';'))
	FROM vw_roles rol
	INNER JOIN vw_participant_container pc ON CONVERT( rol.`roles_silo` USING utf8mb4 ) = pc.`Collectionsilo` AND CONVERT( rol.`roles_id` USING utf8mb4 ) = pc.`CollectionId`
	INNER JOIN vw_participants p ON p.`DataObjectId` = CONVERT( pc.`participant` USING utf8mb4 )
	WHERE pc.`function` = 'LYRICIST' AND rol.`DataObjectId` = CONVERT( segs.`roles` USING utf8mb4 )
) as `SES_Lyricist`,     -- 
'' as `SES_Territory`,    -- 
'SEGMENT' as `SES_Asset_Comp`, -- 
'VIDEO' as `SES_Asset_Grp`,    -- 
NULL as `SES_Checksum`,        --
segs.Modified 
FROM vw_segments segs
INNER JOIN vw_series ser ON CONVERT( segs.series USING utf8) = ser.DataObjectid
LEFT OUTER JOIN vw_goals goals ON CONVERT( segs.goals USING utf8) = goals.DataObjectId
LEFT OUTER JOIN vw_input_data_segment_data idsd ON idsd.`PRODUCTION_SEASON` = segs.`season` AND idsd.`PRODUCTION_ITEM` = segs.`itemNo`
LEFT OUTER JOIN vw_audio_container ac ON ac.Collectionsilo = CONVERT( segs.audio_silo USING utf8) AND ac.CollectionId = CONVERT( segs.audio_id USING utf8)
LEFT OUTER JOIN vw_audio a ON a.DataObjectid = CONVERT( ac.audio USING utf8)
;