START TRANSACTION;

DROP PROCEDURE IF EXISTS `refresh_table`;

DELIMITER $$
CREATE PROCEDURE `refresh_table` (IN templateId VARBINARY(16))
BEGIN

	IF templateId = UNHEX('65F1746D2D8A43428845E18511EB8065') THEN
		 REPLACE INTO `vfwx_audio_table`
			( `DataObjectId`, `CollectionId`, `Collectionsilo`, `recordingRights_id`, `recordingRights`, `isrcCode`, `recordedDate`, `pagesOfMusic`, `source_id`, `source`, `Keywords`, `subtitle`, `copyrightRegNo`, `contributors_silo`, `contributors_id`, `recordedTime`, `originalSeries`, `originalSeriesName`, `purpose_id`, `purpose`, `title`, `id`, `notes`, `season`, `copyrightDate`, `usage_id`, `usage`, `status`, `status_id`, `splits_silo`, `splits_id`, `arrangerLastPaid`, `musicSubTitle2`, `musicSubTitle3`, `seasonThemeLastPaid`, `iswcCode`, `workId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
			SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `recordingRights_id`, `recordingRights`, `isrcCode`, `recordedDate`, `pagesOfMusic`, `source_id`, `source`, `Keywords`, `subtitle`, `copyrightRegNo`, `contributors_silo`, `contributors_id`, `recordedTime`, `originalSeries`, `originalSeriesName`, `purpose_id`, `purpose`, `title`, `id`, `notes`, `season`, `copyrightDate`, `usage_id`, `usage`, `status`, `status_id`, `splits_silo`, `splits_id`, `arrangerLastPaid`, `musicSubTitle2`, `musicSubTitle3`, `seasonThemeLastPaid`, `iswcCode`, `workId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
			FROM `vwfx_audio`;

		DELETE t FROM `vfwx_audio_table` t
		INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
		WHERE d.status != 1;
	END IF;

	IF templateId = UNHEX('AB632309CDEF094CA30A619BA52AC72C') THEN
		 REPLACE INTO `vfwx_audio_container_table`
			( `DataObjectId`, `CollectionId`, `Collectionsilo`, `sequence`, `elapsedTime`, `audio`, `id`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`  )
			SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `sequence`, `elapsedTime`, `audio`, `id`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` 
			FROM `vwfx_audio_container`;

		DELETE t FROM `vfwx_audio_container_table` t
		INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
		WHERE d.status != 1;
	END IF;

	IF templateId = UNHEX('185EB80A420F11EABF57129D27A4875A') THEN
		 REPLACE INTO `vfwx_audio_contributor_table`
			( `DataObjectId`, `CollectionId`, `Collectionsilo`, `publishers`, `publishers_id`, `contributor`, `guild`, `guild_id`, `function`, `function_id`, `contracted`, `copyrightOwner`, `perfRts`, `perfRts_id`, `performanceClass`, `performanceClass_id`, `sortId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
			SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `publishers`, `publishers_id`, `contributor`, `guild`, `guild_id`, `function`, `function_id`, `contracted`, `copyrightOwner`, `perfRts`, `perfRts_id`, `performanceClass`, `performanceClass_id`, `sortId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
			FROM `vwfx_audio_contributor`;

		DELETE t FROM `vfwx_audio_contributor_table` t
		INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
		WHERE d.status != 1;
	END IF;

	IF templateId = UNHEX('1DE1996F4E9911EABF57129D27A4875A') THEN
		 REPLACE INTO `vfwx_audio_splits_table`
			( `DataObjectId`, `CollectionId`, `Collectionsilo`, `id`, `participantId`, `performanceClass`, `performanceClass_id`, `publisher`, `publisher_id`, `contributor`, `perf_rts`, `perf_rts_id`, `wrt_share`, `percentOwn`, `percent_us_perf`, `percent_intl_perf`, `percent_coll_mech`, `percent_pay_mech`, `percent_int_pty`, `sortId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
			SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `id`, `participantId`, `performanceClass`, `performanceClass_id`, `publisher`, `publisher_id`, `contributor`, `perf_rts`, `perf_rts_id`, `wrt_share`, `percentOwn`, `percent_us_perf`, `percent_intl_perf`, `percent_coll_mech`, `percent_pay_mech`, `percent_int_pty`, `sortId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
			FROM `vwfx_audio_splits`;

		DELETE t FROM `vfwx_audio_splits_table` t
		INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
		WHERE d.status != 1;
	END IF;
	
	IF templateId = UNHEX('F58D9113A83E11EBA705126CC98F7A19') THEN
		 REPLACE INTO `vfwx_beneficiary_table`
			( `DataObjectId`, `CollectionId`, `Collectionsilo`, `address`, `email`, `estateName`, `executor`, `id`, `phone`, `split`, `taxId`, `type`, `street1`, `street2`, `street3`, `city`, `state`, `zip`, `country`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
			SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `address`, `email`, `estateName`, `executor`, `id`, `phone`, `split`, `taxId`, `type`, `street1`, `street2`, `street3`, `city`, `state`, `zip`, `country`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
			FROM `vwfx_beneficiary`;

		DELETE t FROM `vfwx_beneficiary_table` t
		INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
		WHERE d.status != 1;
	END IF;

	IF templateId = UNHEX('57952E34BAE411E9BF57129D27A4875A') THEN
		 REPLACE INTO `vfwx_contract_table`
			( `DataObjectId`, `CollectionId`, `Collectionsilo`, `function_id`, `function`, `guild_id`, `guild`, `id`, `noOfSegments`, `platform`, `rate_id`, `rate`, `publisher_id`, `publisher`, `season`, `series`, `temp`, `type`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
			SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `function_id`, `function`, `guild_id`, `guild`, `id`, `noOfSegments`, `platform`, `rate_id`, `rate`, `publisher_id`, `publisher`, `season`, `series`, `temp`, `type`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
			FROM `vwfx_contract`;

		DELETE t FROM `vfwx_contract_table` t
		INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
		WHERE d.status != 1;
	END IF;
    
	IF templateId = UNHEX('0DB1A08D3B25F8448A18796C84F6638C') THEN
		 REPLACE INTO `vfwx_distribution_table`
			( `DataObjectId`, `CollectionId`, `Collectionsilo`, `DistributionID`, `InternalOrderID`, `DistributionTitle`, `OrderDate`, `DistributionDate`, `DistributionType_id`, `DistributionType`, `DistributionStatus_id`, `DistributionStatus`, `Platform`, `Distributor`, `Series`, `Season`, `EpisodeNumber`, `ExternalEpisode`, `SAMID`, `FirstAirOrPublishDate`, `DistributionEndDate`, `DistributionNotes`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
            		SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `DistributionID`, `InternalOrderID`, `DistributionTitle`, `OrderDate`, `DistributionDate`, `DistributionType_id`, `DistributionType`, `DistributionStatus_id`, `DistributionStatus`, `Platform`, `Distributor`, `Series`, `Season`, `EpisodeNumber`, `ExternalEpisode`, `SAMID`, `FirstAirOrPublishDate`, `DistributionEndDate`, `DistributionNotes`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
            		FROM `vwfx_distribution`;

	    DELETE t FROM `vfwx_distribution_table` t
		INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
		WHERE d.status != 1;
	END IF;
    
    	IF templateId = UNHEX('CEE54CC0003BE3439794F15266919314') THEN
         	 REPLACE INTO `vfwx_distributor_table`
            		( `DataObjectId`, `CollectionId`, `Collectionsilo`, `DistributorID`, `DistributorName`, `DistributionPlatformID`, `ContentTemplateID`, `TechRequirements`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
            		SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `DistributorID`, `DistributorName`, `DistributionPlatformID`, `ContentTemplateID`, `TechRequirements`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
            		FROM `vwfx_distributor`;

			DELETE t FROM `vfwx_distributor_table` t
			INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
			WHERE d.status != 1;
    	END IF;
    
	IF templateId = UNHEX('58B0A30750EF1748859904A1BE5F0563') THEN
		 REPLACE INTO `vfwx_episodes_table`
			( `DataObjectId`, `CollectionId`, `Collectionsilo`, `collectionType`, `collectionType_id`, `distribution`, `id`, `keywords`, `language`, `language_id`, `notes`, `numberOfSegments`, `prodStatus`, `prodStatus_id`, `productionType`, `productionType_id`, `rundown_silo`, `rundown_id`, `season`, `series`, `showNumber`, `summary`, `synopsis`, `theme`, `theme_id`, `title`, `totalElapsedTime`, `versions_silo`, `versions_id`, `distributions_silo`, `distributions_id`, `episodeCollectionId`, `isCanonical`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
           		SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `collectionType`, `collectionType_id`, `distribution`, `id`, `keywords`, `language`, `language_id`, `notes`, `numberOfSegments`, `prodStatus`, `prodStatus_id`, `productionType`, `productionType_id`, `rundown_silo`, `rundown_id`, `season`, `series`, `showNumber`, `summary`, `synopsis`, `theme`, `theme_id`, `title`, `totalElapsedTime`, `versions_silo`, `versions_id`, `distributions_silo`, `distributions_id`, `episodeCollectionId`, `isCanonical`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
            		FROM `vwfx_episodes`;

		DELETE t FROM `vfwx_episodes_table` t
		INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
		WHERE d.status != 1;
	END IF;

	IF templateId = UNHEX('1F6D88567E3DF24FB9C8A031DB41D33A') THEN
		 REPLACE INTO `vfwx_goals_table`
			( `DataObjectId`, `CollectionId`, `Collectionsilo`, `secondaryGoals`, `secondaryGoals_ids`, `goals`, `goals_ids`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
			SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `secondaryGoals`, `secondaryGoals_ids`, `goals`, `goals_ids`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
			FROM `vwfx_goals`;

		DELETE t FROM `vfwx_goals_table` t
		INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
		WHERE d.status != 1;
	END IF;

	IF templateId = UNHEX('BA9C566DEA0C6D4D8462BE84A41A12EF') THEN
		 REPLACE INTO `vfwx_participants_table`
			( `DataObjectId`, `CollectionId`, `Collectionsilo`, `id`, `middleInitial`, `fullName`, `lastName`, `firstName`, `status`, `status_id`, `ipiCae`, `aka`, `aliasFName`, `aliasLName`, `email`, `hireDate`, `hireType_id`, `hireType`, `phone`, `isStaff`, `loanoutAddress`, `loanoutCompany`, `loanoutContact`, `loanoutEIN`, `loanoutEmail`, `loanoutPhone`, `agentAttached`, `businessRepAttached`, `legalRepAttached`, `isMinor`, `street1`, `street2`, `street3`, `city`, `state`, `zip`, `country`, `countryName`, `payeeName`, `paymentMode`, `pension`, `notes`, `hasLoanoutAddress`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
			SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `id`, `middleInitial`, `fullName`, `lastName`, `firstName`, `status`, `status_id`, `ipiCae`, `aka`, `aliasFName`, `aliasLName`, `email`, `hireDate`, `hireType_id`, `hireType`, `phone`, `isStaff`, `loanoutAddress`, `loanoutCompany`, `loanoutContact`, `loanoutEIN`, `loanoutEmail`, `loanoutPhone`, `agentAttached`, `businessRepAttached`, `legalRepAttached`, `isMinor`, `street1`, `street2`, `street3`, `city`, `state`, `zip`, `country`, `countryName`, `payeeName`, `paymentMode`, `pension`, `notes`, `hasLoanoutAddress`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
			FROM `vwfx_participants`;

		DELETE t FROM `vfwx_participants_table` t
		INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
		WHERE d.status != 1;
	END IF;

	IF templateId = UNHEX('A8534EB010A8DD44819C60D7FFD49873') THEN
		 REPLACE INTO `vfwx_participant_container_table`
			( `DataObjectId`, `CollectionId`, `Collectionsilo`, `character`, `function`, `function_id`, `participant`, `particpantType`, `paycode`, `paycode_id`, `performanceClass`, `performanceClass_id`, `performanceDate`, `performanceROB`, `guild`, `guild_id`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
			SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `character`, `function`, `function_id`, `participant`, `particpantType`, `paycode`, `paycode_id`, `performanceClass`, `performanceClass_id`, `performanceDate`, `performanceROB`, `guild`, `guild_id`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
			FROM `vwfx_participant_container`;
            
         REPLACE INTO `vwf_roles_participant_container_table`
            ( `rolesDataObjectId`, `rolesCollectionId`, `rolesCollectionsilo`, `keyCharacters_silo`, `keyCharacters_id`, `roles_silo`, `roles_id`, `participantDataObjectId`, `CollectionId`, `Collectionsilo`, `character`, `function`, `function_id`, `participant`, `particpantType`, `paycode`, `paycode_id`, `performanceClass`, `performanceClass_id`, `performanceDate`, `performanceROB`, `guild`, `guild_id` )
            SELECT `rolesDataObjectId`, `rolesCollectionId`, `rolesCollectionsilo`, `keyCharacters_silo`, `keyCharacters_id`, `roles_silo`, `roles_id`, `participantDataObjectId`, `CollectionId`, `Collectionsilo`, `character`, `function`, `function_id`, `participant`, `particpantType`, `paycode`, `paycode_id`, `performanceClass`, `performanceClass_id`, `performanceDate`, `performanceROB`, `guild`, `guild_id` 
            FROM `vwfx_roles_participant_container`;

		DELETE t FROM `vfwx_participant_container_table` t
		INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
		WHERE d.status != 1;

		DELETE t FROM `vwf_roles_participant_container_table` t
		INNER JOIN `DataObjects` d ON t.`rolesDataObjectId` = d.`id`
		WHERE d.status != 1;
	END IF;
	
	IF templateId = UNHEX('3AA61CD4A83F11EBA705126CC98F7A19') THEN
		 REPLACE INTO `vfwx_representitive_table`
			( `DataObjectId`, `CollectionId`, `Collectionsilo`, `address`, `communications`, `companyName`, `contact`, `email`, `id`, `phone`, `type`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
			SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `address`, `communications`, `companyName`, `contact`, `email`, `id`, `phone`, `type`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
			FROM `vwfx_representitive`;

		DELETE t FROM `vfwx_representitive_table` t
		INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
		WHERE d.status != 1;
	END IF;

	IF templateId = UNHEX('DF5CA2283F851C418A02F34EFAE9C91B') THEN
		 REPLACE INTO `vfwx_roles_table`
		 	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `keyCharacters_silo`, `keyCharacters_id`, `roles_silo`, `roles_id`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
			SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `keyCharacters_silo`, `keyCharacters_id`, `roles_silo`, `roles_id`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
			FROM `vwfx_roles`;
            
         REPLACE INTO `vwf_roles_participant_container_table`
            ( `rolesDataObjectId`, `rolesCollectionId`, `rolesCollectionsilo`, `keyCharacters_silo`, `keyCharacters_id`, `roles_silo`, `roles_id`, `participantDataObjectId`, `CollectionId`, `Collectionsilo`, `character`, `function`, `function_id`, `participant`, `particpantType`, `paycode`, `paycode_id`, `performanceClass`, `performanceClass_id`, `performanceDate`, `performanceROB`, `guild`, `guild_id` )
            SELECT `rolesDataObjectId`, `rolesCollectionId`, `rolesCollectionsilo`, `keyCharacters_silo`, `keyCharacters_id`, `roles_silo`, `roles_id`, `participantDataObjectId`, `CollectionId`, `Collectionsilo`, `character`, `function`, `function_id`, `participant`, `particpantType`, `paycode`, `paycode_id`, `performanceClass`, `performanceClass_id`, `performanceDate`, `performanceROB`, `guild`, `guild_id` 
            FROM `vwfx_roles_participant_container`;

		DELETE t FROM `vfwx_roles_table` t
		INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
		WHERE d.status != 1;

		DELETE t FROM `vwf_roles_participant_container_table` t
		INNER JOIN `DataObjects` d ON t.`rolesDataObjectId` = d.`id`
		WHERE d.status != 1;
	END IF;

	IF templateId = UNHEX('4B0D4148CA7E11E9BF57129D27A4875A') THEN
		 REPLACE INTO `vfwx_season_table`
		 	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `season`, `videoCount`, `audioCount`, `participantCount`, `collectionCount`, `OriginalUsePlatform`, `OriginalDistributor`, `EpisodeCount`, `EpisodeStartNumber`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
			SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `season`, `videoCount`, `audioCount`, `participantCount`, `collectionCount`, `OriginalUsePlatform`, `OriginalDistributor`, `EpisodeCount`, `EpisodeStartNumber`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
			FROM `vwfx_season`;

		DELETE t FROM `vfwx_season_table` t
		INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
		WHERE d.status != 1;
	END IF;

	IF templateId = UNHEX('3919DCC6ED98D649A392AE80D35958CC') THEN
		 REPLACE INTO `vfwx_segments_table`
			( `DataObjectId`, `CollectionId`, `Collectionsilo`, `status`, `status_id`, `goals`, `notes`, `series`, `seasonCount`, `audio_silo`, `audio_id`, `segmentType`, `segmentType_id`, `synopsis`, `usageCount`, `season`, `writer`, `hasMusic`, `keywords`, `language`, `language_id`, `roles`, `prodDate`, `hasSong`, `elapsedTime`, `hasHomeVideo`, `id`, `summary`, `title`, `itemNo`, `SAMID`, `seriesName`, `seriesId`, `country`, `country_id`, `alternateTitle`, `originalReferenceNumber`, `company`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
			SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `status`, `status_id`, `goals`, `notes`, `series`, `seasonCount`, `audio_silo`, `audio_id`, `segmentType`, `segmentType_id`, `synopsis`, `usageCount`, `season`, `writer`, `hasMusic`, `keywords`, `language`, `language_id`, `roles`, `prodDate`, `hasSong`, `elapsedTime`, `hasHomeVideo`, `id`, `summary`, `title`, `itemNo`, `SAMID`, `seriesName`, `seriesId`, `country`, `country_id`, `alternateTitle`, `originalReferenceNumber`, `company`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
			FROM `vwfx_segments`;

		DELETE t FROM `vfwx_segments_table` t
		INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
		WHERE d.status != 1;
	END IF;

	IF templateId = UNHEX('D84E44D8DCBC484FA664BD513030E323') THEN
		 REPLACE INTO `vfwx_segment_container_table`
		 	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `sequence`, `elapsedTime`, `id`, `video`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
			SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `sequence`, `elapsedTime`, `id`, `video`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
			FROM `vwfx_segment_container`;

		DELETE t FROM `vfwx_segment_container_table` t
		INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
		WHERE d.status != 1;
	END IF;

	IF templateId = UNHEX('9FE61BC5CA7811E9BF57129D27A4875A') THEN
		 REPLACE INTO `vfwx_series_table`
			( `DataObjectId`, `CollectionId`, `Collectionsilo`, `currentSeason`, `originalUse`, `originalUse_id`, `name`, `firstSeason`, `firstProductionYear`, `id`, `language`, `language_id`, `seasons_silo`, `seasons_id`, `performanceClasses`, `segmentTypes`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
			SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `currentSeason`, `originalUse`, `originalUse_id`, `name`, `firstSeason`, `firstProductionYear`, `id`, `language`, `language_id`, `seasons_silo`, `seasons_id`, `performanceClasses`, `segmentTypes`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
			FROM `vwfx_series`;

		DELETE t FROM `vfwx_series_table` t
		INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
		WHERE d.status != 1;
	END IF;

    	IF templateId = UNHEX('DA63CDD5BAC311E9BF57129D27A4875A') THEN
		 REPLACE INTO `vfwx_talent_table`
			( `DataObjectId`, `CollectionId`, `Collectionsilo`, `activity`, `contracts_silo`, `contracts_id`, `fname`, `guild`, `guild_id`, `function`, `function_id`, `lname`, `name`, `participantId`, `profile`, `publisher`, `publisher_id`, `season`, `series`, `status`, `status_id`, `aka`, `aliasFName`, `aliasLName`, `email`, `hireDate`, `hireType`, `phone`, `ipiCae`, `middleInitial`, `representatives`, `beneficiaries`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
			SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `activity`, `contracts_silo`, `contracts_id`, `fname`, `guild`, `guild_id`, `function`, `function_id`, `lname`, `name`, `participantId`, `profile`, `publisher`, `publisher_id`, `season`, `series`, `status`, `status_id`, `aka`, `aliasFName`, `aliasLName`, `email`, `hireDate`, `hireType`, `phone`, `ipiCae`, `middleInitial`, `representatives`, `beneficiaries`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
			FROM `vwfx_talent`;

			DELETE t FROM `vfwx_talent_table` t
			INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
			WHERE d.status != 1;
	END IF;
    
    	IF templateId = UNHEX('7533E3690440C243A50F957B13280E5D') THEN
         	 REPLACE INTO `vfwx_versions_table`
            		( `DataObjectId`, `CollectionId`, `Collectionsilo`, `VersionType`, `VersionCollectionID`, `OriginalAudioID`, `OriginalVideoID`, `DistributionID`, `SAMID`, `Language`, `VersionStatus`, `TechNotes`, `rundown_silo`, `rundown_id`, `Distributor`, `Platform`, `PlatformDescription`, `IsCanonical`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
            		SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `VersionType`, `VersionCollectionID`, `OriginalAudioID`, `OriginalVideoID`, `DistributionID`, `SAMID`, `Language`, `VersionStatus`, `TechNotes`, `rundown_silo`, `rundown_id`, `Distributor`, `Platform`, `PlatformDescription`, `IsCanonical`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
            		FROM `vwfx_versions`;

			DELETE t FROM `vfwx_versions_table` t
			INNER JOIN `DataObjects` d ON t.`DataObjectId` = d.`id`
			WHERE d.status != 1;
    	END IF;

END $$
DELIMITER ;










DROP TABLE IF EXISTS `vfwx_DataObjects`;

CREATE TABLE IF NOT EXISTS `vfwx_DataObjects` (
	`TemplateId` VARBINARY(16),
	`Modified` timestamp NULL,
	PRIMARY KEY (`TemplateId`)
);

DROP TRIGGER IF EXISTS `trg_rpt_DataObjects_au`;

DELIMITER $$
CREATE TRIGGER `trg_rpt_DataObjects_au`
AFTER UPDATE
ON `DataObjects` FOR EACH ROW
BEGIN
    REPLACE INTO `vfwx_DataObjects`
	(`TemplateId`, `Modified`) VALUES
	( new.`templateId`, CURRENT_TIMESTAMP );
END $$
DELIMITER ;

DROP TRIGGER IF EXISTS `trg_rpt_DataObjects_ai`;

DELIMITER $$
CREATE TRIGGER `trg_rpt_DataObjects_ai`
AFTER INSERT
ON `DataObjects` FOR EACH ROW
BEGIN
    REPLACE INTO `vfwx_DataObjects`
	(`TemplateId`, `Modified`) VALUES
	( new.`templateId`, CURRENT_TIMESTAMP );
END $$
DELIMITER ;

DROP TRIGGER IF EXISTS `trg_rpt_Fields_au`;

DELIMITER $$
CREATE TRIGGER `trg_rpt_Fields_au`
AFTER UPDATE
ON `Fields` FOR EACH ROW
BEGIN
    REPLACE INTO `vfwx_DataObjects`
	SELECT dataObj.`templateId` as `TemplateId`, CURRENT_TIMESTAMP as `Modified`
	FROM `DataObjects` dataObj
	WHERE dataObj.`id` = new.`DataObjectId`;
END $$
DELIMITER ;

DROP TRIGGER IF EXISTS `trg_rpt_Fields_ai`;

DELIMITER $$
CREATE TRIGGER `trg_rpt_Fields_ai`
AFTER INSERT
ON `Fields` FOR EACH ROW
BEGIN
    REPLACE INTO `vfwx_DataObjects`
	SELECT dataObj.`templateId` as `TemplateId`, CURRENT_TIMESTAMP as `Modified`
	FROM `DataObjects` dataObj
	WHERE dataObj.`id` = new.`DataObjectId`;
END $$
DELIMITER ;













DROP PROCEDURE IF EXISTS refresh_tables_from_vfwx_DataObjects;

DELIMITER //
CREATE PROCEDURE refresh_tables_from_vfwx_DataObjects ()
BEGIN

IF (SELECT COUNT(*) FROM vfwx_DataObjects) > 0 THEN
	SELECT @p2 := GROUP_CONCAT(DISTINCT(HEX(TemplateId)))
	FROM vfwx_DataObjects;

	 label1: LOOP
		SET @p4 = POSITION( ',' IN @p2 );
		
		IF @p4 != 0 THEN
			SET @p3 = SUBSTRING_INDEX( @p2, ',', 1 );
			SET @p2 = SUBSTRING( @p2, @p4 + 1 );
		ELSE
			SET @p3 = @p2;
		END IF;
		
		SELECT CONCAT( 'Refreshing ', @p3, '.' );
		
		SET @s = CONCAT('CALL `refresh_table`( UNHEX( ''', @p3 ,''' ) );');

		PREPARE stmt1 FROM @s;
		EXECUTE stmt1;
		DEALLOCATE PREPARE stmt1;
		
		DELETE FROM `vfwx_DataObjects` WHERE `TemplateId` = UNHEX( @p3 );

		IF @p4 != 0 THEN
			ITERATE label1;
		END IF;

		LEAVE label1;
	  END LOOP label1;
      
	END IF;
END//
DELIMITER ;



DROP PROCEDURE IF EXISTS refresh_all_reporting_tables;

DELIMITER //
CREATE PROCEDURE refresh_all_reporting_tables ()
BEGIN


    

    INSERT INTO `vfwx_db_job_status`
    ( `Job`, `Action`, `Timestamp`)
    SELECT 'nightly-report-cluster', 'START', CURRENT_TIMESTAMP;
    


	TRUNCATE TABLE `vfwx_audio_table`;

	INSERT IGNORE INTO `vfwx_audio_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `recordingRights_id`, `recordingRights`, `isrcCode`, `recordedDate`, `pagesOfMusic`, `source_id`, `source`, `Keywords`, `subtitle`, `copyrightRegNo`, `contributors_silo`, `contributors_id`, `recordedTime`, `originalSeries`, `originalSeriesName`, `purpose_id`, `purpose`, `title`, `id`, `notes`, `season`, `copyrightDate`, `usage_id`, `usage`, `status`, `status_id`, `splits_silo`, `splits_id`, `arrangerLastPaid`, `musicSubTitle2`, `musicSubTitle3`, `seasonThemeLastPaid`, `iswcCode`, `workId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `recordingRights_id`, `recordingRights`, `isrcCode`, `recordedDate`, `pagesOfMusic`, `source_id`, `source`, `Keywords`, `subtitle`, `copyrightRegNo`, `contributors_silo`, `contributors_id`, `recordedTime`, `originalSeries`, `originalSeriesName`, `purpose_id`, `purpose`, `title`, `id`, `notes`, `season`, `copyrightDate`, `usage_id`, `usage`, `status`, `status_id`, `splits_silo`, `splits_id`, `arrangerLastPaid`, `musicSubTitle2`, `musicSubTitle3`, `seasonThemeLastPaid`, `iswcCode`, `workId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_audio`;


	TRUNCATE TABLE `vfwx_audio_container_table`;

	INSERT IGNORE INTO `vfwx_audio_container_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `sequence`, `elapsedTime`, `audio`, `id`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `sequence`, `elapsedTime`, `audio`, `id`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_audio_container`;


	TRUNCATE TABLE `vfwx_audio_contributor_table`;

	INSERT IGNORE INTO `vfwx_audio_contributor_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `publishers`, `publishers_id`, `contributor`, `guild`, `guild_id`, `function`, `function_id`, `contracted`, `copyrightOwner`, `perfRts`, `perfRts_id`, `performanceClass`, `performanceClass_id`, `sortId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `publishers`, `publishers_id`, `contributor`, `guild`, `guild_id`, `function`, `function_id`, `contracted`, `copyrightOwner`, `perfRts`, `perfRts_id`, `performanceClass`, `performanceClass_id`, `sortId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_audio_contributor`;


	TRUNCATE TABLE `vfwx_audio_splits_table`;

	INSERT IGNORE INTO `vfwx_audio_splits_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `id`, `participantId`, `performanceClass`, `performanceClass_id`, `publisher`, `publisher_id`, `contributor`, `perf_rts`, `perf_rts_id`, `wrt_share`, `percentOwn`, `percent_us_perf`, `percent_intl_perf`, `percent_coll_mech`, `percent_pay_mech`, `percent_int_pty`, `sortId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `id`, `participantId`, `performanceClass`, `performanceClass_id`, `publisher`, `publisher_id`, `contributor`, `perf_rts`, `perf_rts_id`, `wrt_share`, `percentOwn`, `percent_us_perf`, `percent_intl_perf`, `percent_coll_mech`, `percent_pay_mech`, `percent_int_pty`, `sortId`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_audio_splits`;
	
	TRUNCATE TABLE `vfwx_beneficiary_table`;

	INSERT IGNORE INTO `vfwx_beneficiary_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `address`, `email`, `estateName`, `executor`, `id`, `phone`, `split`, `taxId`, `type`, `street1`, `street2`, `street3`, `city`, `state`, `zip`, `country`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `address`, `email`, `estateName`, `executor`, `id`, `phone`, `split`, `taxId`, `type`, `street1`, `street2`, `street3`, `city`, `state`, `zip`, `country`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_beneficiary`;
	
	TRUNCATE TABLE `vfwx_contract_table`;

	INSERT IGNORE INTO `vfwx_contract_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `function_id`, `function`, `guild_id`, `guild`, `id`, `noOfSegments`, `platform`, `rate_id`, `rate`, `publisher_id`, `publisher`, `season`, `series`, `temp`, `type`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `function_id`, `function`, `guild_id`, `guild`, `id`, `noOfSegments`, `platform`, `rate_id`, `rate`, `publisher_id`, `publisher`, `season`, `series`, `temp`, `type`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_contract`;


	TRUNCATE TABLE `vfwx_distribution_table`;

	INSERT IGNORE INTO `vfwx_distribution_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `DistributionID`, `InternalOrderID`, `DistributionTitle`, `OrderDate`, `DistributionDate`, `DistributionType_id`, `DistributionType`, `DistributionStatus_id`, `DistributionStatus`, `Platform`, `Distributor`, `Series`, `Season`, `EpisodeNumber`, `ExternalEpisode`, `SAMID`, `FirstAirOrPublishDate`, `DistributionEndDate`, `DistributionNotes`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
    	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `DistributionID`, `InternalOrderID`, `DistributionTitle`, `OrderDate`, `DistributionDate`, `DistributionType_id`, `DistributionType`, `DistributionStatus_id`, `DistributionStatus`, `Platform`, `Distributor`, `Series`, `Season`, `EpisodeNumber`, `ExternalEpisode`, `SAMID`, `FirstAirOrPublishDate`, `DistributionEndDate`, `DistributionNotes`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
    	FROM `vwfx_distribution`;
    
    
	TRUNCATE TABLE `vfwx_distributor_table`;

	INSERT IGNORE INTO `vfwx_distributor_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `DistributorID`, `DistributorName`, `DistributionPlatformID`, `ContentTemplateID`, `TechRequirements`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `DistributorID`, `DistributorName`, `DistributionPlatformID`, `ContentTemplateID`, `TechRequirements`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_distributor`;
    

	TRUNCATE TABLE `vfwx_episodes_table`;

	INSERT IGNORE INTO `vfwx_episodes_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `collectionType`, `collectionType_id`, `distribution`, `id`, `keywords`, `language`, `language_id`, `notes`, `numberOfSegments`, `prodStatus`, `prodStatus_id`, `productionType`, `productionType_id`, `rundown_silo`, `rundown_id`, `season`, `series`, `showNumber`, `summary`, `synopsis`, `theme`, `theme_id`, `title`, `totalElapsedTime`, `versions_silo`, `versions_id`, `distributions_silo`, `distributions_id`, `episodeCollectionId`, `isCanonical`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `collectionType`, `collectionType_id`, `distribution`, `id`, `keywords`, `language`, `language_id`, `notes`, `numberOfSegments`, `prodStatus`, `prodStatus_id`, `productionType`, `productionType_id`, `rundown_silo`, `rundown_id`, `season`, `series`, `showNumber`, `summary`, `synopsis`, `theme`, `theme_id`, `title`, `totalElapsedTime`, `versions_silo`, `versions_id`, `distributions_silo`, `distributions_id`, `episodeCollectionId`, `isCanonical`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_episodes`;


	TRUNCATE TABLE `vfwx_goals_table`;

	INSERT IGNORE INTO `vfwx_goals_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `secondaryGoals`, `secondaryGoals_ids`, `goals`, `goals_ids`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `secondaryGoals`, `secondaryGoals_ids`, `goals`, `goals_ids`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_goals`;


	TRUNCATE TABLE `vfwx_participants_table`;

	INSERT IGNORE INTO `vfwx_participants_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `id`, `middleInitial`, `fullName`, `lastName`, `firstName`, `status`, `status_id`, `ipiCae`, `aka`, `aliasFName`, `aliasLName`, `email`, `hireDate`, `hireType_id`, `hireType`, `phone`, `isStaff`, `loanoutAddress`, `loanoutCompany`, `loanoutContact`, `loanoutEIN`, `loanoutEmail`, `loanoutPhone`, `agentAttached`, `businessRepAttached`, `legalRepAttached`, `isMinor`, `street1`, `street2`, `street3`, `city`, `state`, `zip`, `country`, `countryName`, `payeeName`, `paymentMode`, `pension`, `notes`, `hasLoanoutAddress`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `id`, `middleInitial`, `fullName`, `lastName`, `firstName`, `status`, `status_id`, `ipiCae`, `aka`, `aliasFName`, `aliasLName`, `email`, `hireDate`, `hireType_id`, `hireType`, `phone`, `isStaff`, `loanoutAddress`, `loanoutCompany`, `loanoutContact`, `loanoutEIN`, `loanoutEmail`, `loanoutPhone`, `agentAttached`, `businessRepAttached`, `legalRepAttached`, `isMinor`, `street1`, `street2`, `street3`, `city`, `state`, `zip`, `country`, `countryName`, `payeeName`, `paymentMode`, `pension`, `notes`, `hasLoanoutAddress`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_participants`;


	TRUNCATE TABLE `vfwx_participant_container_table`;

	INSERT IGNORE INTO `vfwx_participant_container_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `character`, `function`, `function_id`, `participant`, `particpantType`, `paycode`, `paycode_id`, `performanceClass`, `performanceClass_id`, `performanceDate`, `performanceROB`, `guild`, `guild_id`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `character`, `function`, `function_id`, `participant`, `particpantType`, `paycode`, `paycode_id`, `performanceClass`, `performanceClass_id`, `performanceDate`, `performanceROB`, `guild`, `guild_id`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_participant_container`;


	TRUNCATE TABLE `vfwx_representitive_table`;

	INSERT IGNORE INTO `vfwx_representitive_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `address`, `communications`, `companyName`, `contact`, `email`, `id`, `phone`, `type`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `address`, `communications`, `companyName`, `contact`, `email`, `id`, `phone`, `type`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_representitive`;


	TRUNCATE TABLE `vfwx_roles_table`;

	INSERT IGNORE INTO `vfwx_roles_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `keyCharacters_silo`, `keyCharacters_id`, `roles_silo`, `roles_id`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `keyCharacters_silo`, `keyCharacters_id`, `roles_silo`, `roles_id`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_roles`;
    
    
    TRUNCATE TABLE `vwf_roles_participant_container_table`;

    INSERT IGNORE INTO `vwf_roles_participant_container_table`
    ( `rolesDataObjectId`, `rolesCollectionId`, `rolesCollectionsilo`, `keyCharacters_silo`, `keyCharacters_id`, `roles_silo`, `roles_id`, `participantDataObjectId`, `CollectionId`, `Collectionsilo`, `character`, `function`, `function_id`, `participant`, `particpantType`, `paycode`, `paycode_id`, `performanceClass`, `performanceClass_id`, `performanceDate`, `performanceROB`, `guild`, `guild_id` )
    SELECT `rolesDataObjectId`, `rolesCollectionId`, `rolesCollectionsilo`, `keyCharacters_silo`, `keyCharacters_id`, `roles_silo`, `roles_id`, `participantDataObjectId`, `CollectionId`, `Collectionsilo`, `character`, `function`, `function_id`, `participant`, `particpantType`, `paycode`, `paycode_id`, `performanceClass`, `performanceClass_id`, `performanceDate`, `performanceROB`, `guild`, `guild_id` 
    FROM `vwfx_roles_participant_container`;


	TRUNCATE TABLE `vfwx_season_table`;

	INSERT IGNORE INTO `vfwx_season_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `season`, `videoCount`, `audioCount`, `participantCount`, `collectionCount`, `OriginalUsePlatform`, `OriginalDistributor`, `EpisodeCount`, `EpisodeStartNumber`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `season`, `videoCount`, `audioCount`, `participantCount`, `collectionCount`, `OriginalUsePlatform`, `OriginalDistributor`, `EpisodeCount`, `EpisodeStartNumber`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_season`;



	TRUNCATE TABLE `vfwx_segments_table`;

	INSERT IGNORE INTO `vfwx_segments_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `status`, `status_id`, `goals`, `notes`, `series`, `seasonCount`, `audio_silo`, `audio_id`, `segmentType`, `segmentType_id`, `synopsis`, `usageCount`, `season`, `writer`, `hasMusic`, `keywords`, `language`, `language_id`, `roles`, `prodDate`, `hasSong`, `elapsedTime`, `hasHomeVideo`, `id`, `summary`, `title`, `itemNo`, `SAMID`, `seriesName`, `seriesId`, `country`, `country_id`, `alternateTitle`, `originalReferenceNumber`, `company`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `status`, `status_id`, `goals`, `notes`, `series`, `seasonCount`, `audio_silo`, `audio_id`, `segmentType`, `segmentType_id`, `synopsis`, `usageCount`, `season`, `writer`, `hasMusic`, `keywords`, `language`, `language_id`, `roles`, `prodDate`, `hasSong`, `elapsedTime`, `hasHomeVideo`, `id`, `summary`, `title`, `itemNo`, `SAMID`, `seriesName`, `seriesId`, `country`, `country_id`, `alternateTitle`, `originalReferenceNumber`, `company`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_segments`;


	TRUNCATE TABLE `vfwx_segment_container_table`;

	INSERT IGNORE INTO `vfwx_segment_container_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `sequence`, `elapsedTime`, `id`, `video`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `sequence`, `elapsedTime`, `id`, `video`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_segment_container`;


	TRUNCATE TABLE `vfwx_series_table`;

	INSERT IGNORE INTO `vfwx_series_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `currentSeason`, `originalUse`, `originalUse_id`, `name`, `firstSeason`, `firstProductionYear`, `id`, `language`, `language_id`, `seasons_silo`, `seasons_id`, `performanceClasses`, `segmentTypes`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `currentSeason`, `originalUse`, `originalUse_id`, `name`, `firstSeason`, `firstProductionYear`, `id`, `language`, `language_id`, `seasons_silo`, `seasons_id`, `performanceClasses`, `segmentTypes`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_series`;


	TRUNCATE TABLE `vfwx_talent_table`;

	INSERT IGNORE INTO `vfwx_talent_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `activity`, `contracts_silo`, `contracts_id`, `fname`, `guild`, `guild_id`, `function`, `function_id`, `lname`, `name`, `participantId`, `profile`, `publisher`, `publisher_id`, `season`, `series`, `status`, `status_id`, `aka`, `aliasFName`, `aliasLName`, `email`, `hireDate`, `hireType`, `phone`, `ipiCae`, `middleInitial`, `representatives`, `beneficiaries`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `activity`, `contracts_silo`, `contracts_id`, `fname`, `guild`, `guild_id`, `function`, `function_id`, `lname`, `name`, `participantId`, `profile`, `publisher`, `publisher_id`, `season`, `series`, `status`, `status_id`, `aka`, `aliasFName`, `aliasLName`, `email`, `hireDate`, `hireType`, `phone`, `ipiCae`, `middleInitial`, `representatives`, `beneficiaries`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_talent`;
    
    
	TRUNCATE TABLE `vfwx_versions_table`;

	INSERT IGNORE INTO `vfwx_versions_table`
	( `DataObjectId`, `CollectionId`, `Collectionsilo`, `VersionType`, `VersionCollectionID`, `OriginalAudioID`, `OriginalVideoID`, `DistributionID`, `SAMID`, `Language`, `VersionStatus`, `TechNotes`, `rundown_silo`, `rundown_id`, `Distributor`, `Platform`, `PlatformDescription`, `IsCanonical`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
	SELECT `DataObjectId`, `CollectionId`, `Collectionsilo`, `VersionType`, `VersionCollectionID`, `OriginalAudioID`, `OriginalVideoID`, `DistributionID`, `SAMID`, `Language`, `VersionStatus`, `TechNotes`, `rundown_silo`, `rundown_id`, `Distributor`, `Platform`, `PlatformDescription`, `IsCanonical`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified`
	FROM `vwfx_versions`;
    
    
    
    INSERT INTO `vfwx_db_job_status`
    ( `Job`, `Action`, `Timestamp`)
    SELECT 'nightly-report-cluster', 'COMPLETE', CURRENT_TIMESTAMP;
    
    

END//
DELIMITER ;




COMMIT;
