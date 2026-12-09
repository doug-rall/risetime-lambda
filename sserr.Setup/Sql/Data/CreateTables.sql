-- MySQL dump 10.13  Distrib 8.0.16, for macos10.14 (x86_64)
--
-- Host: <db-host>    Database: sserr_dev
-- ------------------------------------------------------
-- Server version	5.6.40-log


/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
 SET NAMES utf8 ;
/*!40103 SET @OLD_TIME_ZONE=@@TIME_ZONE */;
/*!40103 SET TIME_ZONE='+00:00' */;
/*!40014 SET @OLD_UNIQUE_CHECKS=@@UNIQUE_CHECKS, UNIQUE_CHECKS=0 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;
/*!40111 SET @OLD_SQL_NOTES=@@SQL_NOTES, SQL_NOTES=0 */;

--
-- Table structure for table `Collections`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `Collections` (
  `silo` varbinary(16) NOT NULL,
  `id` varbinary(16) NOT NULL,
  `status` int(11) NOT NULL,
  PRIMARY KEY (`id`,`silo`)
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `DataObjectTypes`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `DataObjectTypes` (
  `id` varbinary(16) NOT NULL,
  `collectionChildType` varbinary(16) NOT NULL,
  `inlineStyle` text,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `DataObjects`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `DataObjects` (
  `id` varbinary(16) NOT NULL,
  `templateId` varbinary(16) NOT NULL,
  `status` int(11) NOT NULL,
  `Collectionid` varbinary(16) DEFAULT NULL,
  `Collectionsilo` varbinary(16) DEFAULT NULL,
  `CreatedBy` varchar(128) DEFAULT NULL,
  `Created` TIMESTAMP DEFAULT '1970-01-01 00:00:01',
  `ModifiedBy` varchar(128) DEFAULT NULL,
  `Modified` TIMESTAMP DEFAULT '1970-01-01 00:00:01',
  PRIMARY KEY (`id`),
  KEY `IX_DataObjects_Collectionid_Collectionsilo` (`Collectionid`,`Collectionsilo`),
  CONSTRAINT `FK_DataObjects_Collections_Collectionid_Collectionsilo` FOREIGN KEY (`Collectionid`, `Collectionsilo`) REFERENCES `Collections` (`id`, `silo`)
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

ALTER TABLE `DataObjects`
ADD COLUMN `collection` varchar(73) AS (
	CONVERT( CONCAT(
 			    LOWER(CONCAT(
 				    MID(HEX(Collectionsilo), 7,2),
 				    MID(HEX(Collectionsilo), 5,2),
 				    MID(HEX(Collectionsilo), 3,2),
 				    LEFT(HEX(Collectionsilo), 2),'-',
 				    MID(HEX(Collectionsilo), 11,2),
 				    MID(HEX(Collectionsilo), 9,2),'-',
 				    MID(HEX(Collectionsilo), 15,2),
 				    MID(HEX(Collectionsilo), 13,2),'-',
 				    MID(HEX(Collectionsilo), 17,4), '-', 
 				    RIGHT(HEX(Collectionsilo), 12))),
 			    '_',
 			    LOWER(CONCAT(
 				    MID(HEX(Collectionid), 7,2),
 				    MID(HEX(Collectionid), 5,2),
 				    MID(HEX(Collectionid), 3,2),
 				    LEFT(HEX(Collectionid), 2),'-',
 				    MID(HEX(Collectionid), 11,2),
 				    MID(HEX(Collectionid), 9,2),'-',
 				    MID(HEX(Collectionid), 15,2),
 				    MID(HEX(Collectionid), 13,2),'-',
 				    MID(HEX(Collectionid), 17,4), '-', 
 				    RIGHT(HEX(Collectionid), 12)))
                     ) USING latin1 )
);

ALTER TABLE DataObjects ADD INDEX `IDX_DataObjects_collection` (`collection`);

--
-- Table structure for table `FieldTypes`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `FieldTypes` (
  `id` varbinary(16) NOT NULL,
  `key` text NOT NULL,
  `templateGuid` text,
  `label` text,
  `disabled` int(11) NOT NULL,
  `hidden` int(11) NOT NULL,
  `required` int(11) NOT NULL,
  `fullTextSearchable` int(11) NOT NULL,
  `order` int(11) NOT NULL,
  `controlType` int(11) NOT NULL,
  `type` int(11) NOT NULL,
  `optionSet` varbinary(16) DEFAULT NULL,
  `pattern` text,
  `inlineStyle` text,
  `identity` int(11) NOT NULL,
  `ObjectTypeid` varbinary(16) DEFAULT NULL,
  `queryText` text NULL,
  PRIMARY KEY (`id`),
  KEY `IX_FieldTypes_ObjectTypeid` (`ObjectTypeid`),
  CONSTRAINT `FK_FieldTypes_DataObjectTypes_ObjectTypeid` FOREIGN KEY (`ObjectTypeid`) REFERENCES `DataObjectTypes` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `Fields`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `Fields` (
  `FieldTypeid` varbinary(16) DEFAULT NULL,
  `DataObjectid` varbinary(16) DEFAULT NULL,
  `id` varbinary(16) NOT NULL,
  `value` text,
  `Collectionid` varbinary(16) DEFAULT NULL,
  `Collectionsilo` varbinary(16) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `IX_Fields_DataObjectid` (`DataObjectid`),
  KEY `IX_Fields_FieldTypeid` (`FieldTypeid`),
  KEY `IX_Fields_Collectionid_Collectionsilo` (`Collectionid`,`Collectionsilo`),
  CONSTRAINT `FK_Fields_Collections_Collectionid_Collectionsilo` FOREIGN KEY (`Collectionid`, `Collectionsilo`) REFERENCES `Collections` (`id`, `silo`),
  CONSTRAINT `FK_Fields_DataObjects_DataObjectid` FOREIGN KEY (`DataObjectid`) REFERENCES `DataObjects` (`id`),
  CONSTRAINT `FK_Fields_FieldTypes_FieldTypeid` FOREIGN KEY (`FieldTypeid`) REFERENCES `FieldTypes` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;


CREATE INDEX IDX_fields_dataObjects on Fields (`FieldTypeid`, `DataObjectid`) USING BTREE;

-- Reference values are 36 chars (guid) or 73 chars (silo_collection), so 80 holds them whole.
-- Used by the "touch Modified" UPDATEs in _upsertCollection, which filter on Fields.value.
SET @x := (SELECT COUNT(*) FROM information_schema.statistics WHERE table_schema = DATABASE() AND table_name = 'Fields' AND index_name = 'IX_Fields_value');
SET @sql := IF(@x > 0, 'SELECT ''IX_Fields_value exists.''', 'CREATE INDEX `IX_Fields_value` ON `Fields` (`value`(80))');
PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;

ALTER TABLE Fields
ADD COLUMN DotNetDataObjectid varchar(36) AS (
	CONVERT( LOWER(CONCAT(
  		     MID(HEX(DataObjectid), 7,2),
  		     MID(HEX(DataObjectid), 5,2),
  		     MID(HEX(DataObjectid), 3,2),
  		     LEFT(HEX(DataObjectid), 2),'-',
  		     MID(HEX(DataObjectid), 11,2),
  		     MID(HEX(DataObjectid), 9,2),'-',
  		     MID(HEX(DataObjectid), 15,2),
  		     MID(HEX(DataObjectid), 13,2),'-',
  		     MID(HEX(DataObjectid), 17,4), '-', 
  		     RIGHT(HEX(DataObjectid), 12))) USING latin1)
);

ALTER TABLE Fields ADD INDEX `IDX_Fields_DotNetDataObjectid` (`DotNetDataObjectid`);

--
-- Table structure for table `KeyValuePair`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `KeyValuePair` (
  `setId` varbinary(16) NOT NULL,
  `order` int(11) DEFAULT NULL,
  `key` varchar(767) NOT NULL,
  `value` varchar(767) NOT NULL,
  `FieldTypeid` varbinary(16) DEFAULT NULL,
  `isActive` int(11) DEFAULT NULL,

  `description` varchar(32765) DEFAULT NULL,

  -- Hierarchy, used by taxonomy sets such as goals. Flat sets leave these NULL.
  -- `code` is the node identity within the set; `key` is what segments store.
  `parentKey` int(11) DEFAULT NULL,
  `code` varchar(64) DEFAULT NULL,
  `formerLabel` varchar(767) DEFAULT NULL,
  `isHistoric` tinyint(1) DEFAULT NULL,
  `externalId` varchar(32) DEFAULT NULL,

  PRIMARY KEY (`setId`,`key`,`value`),
  KEY `IX_KeyValuePair_FieldTypeid` (`FieldTypeid`),
  KEY `IX_KeyValuePair_setId_code` (`setId`,`code`),
  CONSTRAINT `FK_KeyValuePair_FieldTypes_FieldTypeid` FOREIGN KEY (`FieldTypeid`) REFERENCES `FieldTypes` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `LogEntry`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `LogEntry` (
  `id` varbinary(16) NOT NULL,
  `source` text,
  `userAgent` text,
  `exceptionmessage` text,
  `stacktrace` text,
  `created` datetime NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `Roles`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `Roles` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `name` text,
  `isKeyCharacter` bit(1) NOT NULL,
  `isNonCharacter` int NOT NULL,
  `isActive` int(11) DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=8016 DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `RuleSets`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `RuleSets` (
  `id` varbinary(16) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `Rules`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `Rules` (
  `id` varbinary(16) NOT NULL,
  `memberName` text,
  `operation` text,
  `targetValue` text,
  `RuleSetid` varbinary(16) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `IX_Rules_RuleSetid` (`RuleSetid`),
  CONSTRAINT `FK_Rules_RuleSets_RuleSetid` FOREIGN KEY (`RuleSetid`) REFERENCES `RuleSets` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `temp_fieldtype_ids`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `temp_fieldtype_ids` (
  `DataObjectName` text,
  `FieldTypeName` text,
  `FieldTypeId` varbinary(16) NOT NULL,
  PRIMARY KEY (`FieldTypeId`)
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `participantguilds`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `participantguilds` (
  `id` varbinary(16) NOT NULL,
  `PARTICIPANT_ID` int(11) DEFAULT NULL,
  `GUILD` text,
  `FUNCTIONS` text,
  `MULTIPLE_GUILDS` bit(1) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `paycoderelations`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `paycoderelations` (
  `GUILD` text,
  `FUNCTIONS_DESC` text,
  `PERFORMANCE_CLASS_DESC` text,
  `PAY_CODE` text
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `LastLogins`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `LastLogins` (
	`date` datetime NOT NULL, 
	`email` text NOT NULL, 
	`id` varbinary(16) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;


--
-- Table structure for table `SegmentIdentities`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `SegmentIdentities` (
  `series` int(11) NOT NULL,
  `season` int(11) NOT NULL,
  `identity` int(11) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `SeriesIdentities`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `SeriesIdentities` (
  `series` int(11) NOT NULL,
  `identity` int(11) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `EpisodeIdentities`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `EpisodeIdentities` (
  `series` int(11) NOT NULL,
  `season` int(11) NOT NULL,
  `production_type_id` int(11) NOT NULL,
  `identity` int(11) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `cv_series`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `cv_series` (
  `SERIES_ID` int(11) DEFAULT NULL,
  `SERIES_NAME` text,
  KEY `IDX_cv_series_SERIES_ID` (`SERIES_ID`) USING BTREE
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `cv_productiontype`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `cv_productiontype` (
  `PRODUCTION_TYPE_ID` int(11) DEFAULT NULL,
  `PRODUCTION_TYPE_DESC` text,
  KEY `IDX_cv_productiontype_PRODUCTION_TYPE_ID` (`PRODUCTION_TYPE_ID`) USING BTREE
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `ControlledVocabularySets`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `ControlledVocabularySets` (
		`setId` varbinary(16),
        `title` text,
        PRIMARY KEY (`setId`)
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `GuildFunctionPerformanceClass`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `GuildFunctionPerformanceClass`
 (
        `SegmentType` varchar(255),
        `Guild` varchar(255),
        `Function` varchar(255),
        `PerformanceClass` varchar(255),
		PRIMARY KEY (`SegmentType`, `Guild`, `Function`, `PerformanceClass`)
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;


--
-- Table structure for table `GuildFunctionPerformanceClass`
--

/*!40101 SET @saved_cs_client     = @@character_set_client */;
 SET character_set_client = utf8mb4 ;
CREATE TABLE IF NOT EXISTS `SearchFieldTypes`
 (
  `DataObjectTypeId` varbinary(16) NOT NULL,
  `id` varbinary(16) NOT NULL,
  `label` text,
  `controlType` int(11) NOT NULL,
  PRIMARY KEY (`DataObjectTypeId`, `id`)
) ENGINE=InnoDB DEFAULT CHARSET=latin1;
/*!40101 SET character_set_client = @saved_cs_client */;

CREATE TABLE IF NOT EXISTS `advanced_search_columns` (
  `Id` varbinary(16) DEFAULT NULL,
  `SearchId` int(11) DEFAULT NULL,
  `DataType` int(11) DEFAULT NULL,
  `ControlType` varchar(128) DEFAULT NULL,
  `Name` varchar(128) NOT NULL,
  `SetId` varbinary(16) DEFAULT NULL,
  `Query` text
) ENGINE=InnoDB DEFAULT CHARSET=latin1;

CREATE TABLE `applied_updates` (
  `UpdateId` varbinary(16) NOT NULL,
  `Name` varchar(256) DEFAULT NULL,
  `Description` varchar(4096) DEFAULT NULL,
  `UpdateTime` timestamp NULL DEFAULT NULL,
  PRIMARY KEY (`UpdateId`)
) ENGINE=InnoDB DEFAULT CHARSET=latin1;

CREATE TABLE `PublisherPerformingRights` (
  `PublisherId` int(11) NOT NULL,
  `PerformingRightId` int(11) NOT NULL,
  PRIMARY KEY (`PublisherId`,`PerformingRightId`)
) ENGINE=InnoDB DEFAULT CHARSET=latin1;


/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

-- Dump completed on 2019-05-30 14:56:04
