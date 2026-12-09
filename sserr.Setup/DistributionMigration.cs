using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace sserr.Setup
{
    [AttributeUsage(AttributeTargets.Class)]
    public class ObjectTypeAttribute : System.Attribute
    {
        public string ObjectTypeId { get; }

        public ObjectTypeAttribute(string guidStr)
        {
            ObjectTypeId = guidStr;
        }
    }

    [AttributeUsage(AttributeTargets.Property)]
    public class FieldTypeAttribute : System.Attribute
    {
        public string FieldTypeId { get; }

        public FieldTypeAttribute(string guidStr)
        {
            FieldTypeId = guidStr;
        }
    }

    public interface IDataObject
    {
        Guid DataObjectId { get; }
        Guid? CollectionId { get; }
        Guid? Collectionsilo { get; }

        string CreatedBy { get; }
        DateTime? Created { get; }
        string ModifiedBy { get; }
        DateTime? Modified { get; }

        IDictionary<string, string> OriginalObject { get; }
        IDictionary<string, string> CloneToDictionary();
    }


    public abstract class DataObjectBase : IDataObject
    {
        public Guid DataObjectId { get; set; }
        public Guid? CollectionId { get; set; }
        public Guid? Collectionsilo { get; set; }

        public string CreatedBy { get; set; }
        public DateTime? Created { get; set; }
        public string ModifiedBy { get; set; }
        public DateTime? Modified { get; set; }

        public IDictionary<string, string> OriginalObject { get; set; }

        public DataObjectBase(Guid dataObjectId, Guid? collectionsilo = null, Guid? collectionId = null)
        {
            DataObjectId = dataObjectId;
            Collectionsilo = collectionsilo;
            CollectionId = collectionId;
        }

        public void BeginTrackObjectChanges()
        {
            OriginalObject = CloneToDictionary();
        }

        public IDictionary<string, string> CloneToDictionary()
        {
            var dict = new Dictionary<string, string>();

            foreach (var prop in this.GetType().GetProperties())
            {
                dict.Add(prop.Name, (prop.GetValue(this) ?? string.Empty).ToString());
            }

            return dict;
        }
    }

    [ObjectType("58B0A30750EF1748859904A1BE5F0563")]
    public class Episode : DataObjectBase
    {
        /*


            collectionID	139148BD1BA60040A365711F9E2A4CDA
collectionType	18210A9C57D31A4D9D07849337B9608B
distributions	DFC2C96FD4B97F49B1864692618D462B
id	94351C1B99E40445B6C6B6CC5EF3B334
keywords	ABAB78CB65E65E4BADB5F7500D5B6E0A
language	347B68B387638C439277589ADA2908BB
lastModified	B7D4523A26123A47A6F757BBB9FEB17C
notes	86364285116ED14EAD8E0012D4DB3412
numberOfSegments	61C0200F4E002B4AB274A75171371BFB
prodStatus	832E7352FE10744A9ADBAE6C36E88D45
productionType	D4A918B40458734F962670A5894D913B
rundown	8BD8E0B0BDE33A4EA2864280C3A4CD79
season	742ADEB365019148B0011A5FBB708632
series	055FAF03F762FD4BA0887CE22AA114FA
showNumber	25472CF3ED64B94EA7B16F6CB5098DEB
summary	5B3835AA0D826B4F939F68323B48DBC8
synopsis	1F19E4A24AC6084485F2545B518450B0
theme	D30D5CAADBA5D7438445576DFAF84D28
title	5897CD1A4B6E994185F5CC578F6AA700
totalElapsedTime	4BCB2729150D5F47B6C7E44E2FCB8D45
versions	C691F2EC93BFB5429891DEED0C27A560

        */


        public int? collectionType_id { get; set; }
        public string collectionType { get; set; }
        public string distribution { get; set; }
        public string id { get; set; }
        public string keywords { get; set; }
        public int? language_id { get; set; }
        public string language { get; set; }
        public string notes { get; set; }
        public string numberOfSegments { get; set; }
        public int? prodStatus_id { get; set; }
        public string prodStatus { get; set; }
        public int? productionType_id { get; set; }
        public string productionType { get; set; }
        public Guid? rundown_silo { get; set; }
        public Guid? rundown_id { get; set; }
        public int? season { get; set; }
        public Guid? series { get; set; }
        public int? seriesId { get; set; }
        public int? showNumber { get; set; }
        public string summary { get; set; }
        public string synopsis { get; set; }
        public int? theme_id { get; set; }
        public string theme { get; set; }
        public string title { get; set; }
        public string totalElapsedTime { get; set; }

        [FieldType("DFC2C96FD4B97F49B1864692618D462B")]
        public string distributions { get; set; }

        [FieldType("C691F2EC93BFB5429891DEED0C27A560")]
        public string versions { get; set; }

        [FieldType("91EE1008193F11EBA41E121E89D0A793")]
        public string isCanonical { get; set; }

        public Episode(Guid dataObjectId, Guid? collectionsilo = null, Guid? collectionId = null) : base(dataObjectId, collectionsilo, collectionId)
        {
        }


        public string EpisodeKey => string.Format("{0:000}{1:0000}{2:0000}", seriesId.Value, season.Value, showNumber.Value);
    }

    public class EpisodeVersion : DataObjectBase
    {
        public int? PRODUCTION_ID { get; set; }
        public int? BROADCAST_SEASON { get; set; }
        public int? SERIES_ID { get; set; }
        public int? PRODUCTION_STATUS_ID { get; set; }
        public int? PRODUCTION_TYPE_ID { get; set; }
        public string EDITED_FLAG { get; set; }
        public string COMMENTS { get; set; }
        public string REPEAT_NUMBER { get; set; }
        public int? SHOW_NUMBER { get; set; }
        public string ORIGINAL_SHOW_NUMBER { get; set; }
        public string PRODUCTION_TITLE { get; set; }
        public string SCRIPT_DUE_DATE { get; set; }
        public string DATE_TAPED { get; set; }
        public string DATE_EDITED { get; set; }
        public string EDITED_TIME { get; set; }
        public string EDITED_FRAMES { get; set; }
        public string RUN_TIME { get; set; }
        public string AFTRA_ADVANCE { get; set; }
        public string ADVANCE_ADJUSTMENTS { get; set; }
        public string ROUND_NUMBER { get; set; }
        public string BUDGET_CODE { get; set; }
        public string HV_RELEASE_DATE { get; set; }
        public string CO_PRO_NUMBER_OF_SHOWS { get; set; }
        public string WANG_FILE { get; set; }
        public string REPEAT_SHOW_FLAG { get; set; }
        public string DVD_FLAG { get; set; }
        public string HOME_VIDEO_HISTORY { get; set; }
        public string SCRIPT_FILE_NAME { get; set; }
        public string SCRIPT_FILE_LOCATION { get; set; }
        public string COMMENTS2 { get; set; }
        public string MODIFIED_BY { get; set; }
        public string MODIFIED_DATE { get; set; }
        public string FINAL_AIR_FLAG { get; set; }
        public int? LANGUAGES_ID { get; set; }
        public string KEYWORDS { get; set; }
        public string SYNOPSIS { get; set; }
        public string VERSION_NOTES { get; set; }
        public string SUMMARY { get; set; }

        public EpisodeVersion(Guid dataObjectId, Guid? collectionsilo = null, Guid? collectionId = null) : base(dataObjectId, collectionsilo, collectionId)
        {
        }
    }

    [ObjectType("7533E3690440C243A50F957B13280E5D")]
    public class VersionObject : DataObjectBase
    {
        [FieldType("B8F057734EC8FE4A863BA984FE1F1D57")]
        public string collectionId { get; set; }

        [FieldType("262AB8EC5D664F448C2A66ADB1156126")]
        public string distribution { get; set; }

        [FieldType("C8654165B9B511EAA41E121E89D0A793")]
        public string distributor { get; set; }

        [FieldType("4B2E7BC3605AAB4EA2DF00B7DCDE3C17")]
        public string languages { get; set; }

        [FieldType("59F19B82ADD482479B4AD09516ED36F6")]
        public string originalAudioId { get; set; }

        [FieldType("5C8C283B70E7F84784FA175172D5F9FF")]
        public string originalVideoId { get; set; }

        [FieldType("8BEFB308B9B611EAA41E121E89D0A793")]
        public string platform { get; set; }

        [FieldType("13789E25C11B6D4C9881F0D2F8097B23")]
        public string rundown { get; set; }

        [FieldType("7A07F5B8C0BBD046BA4E34421AE8B876")]
        public string samId { get; set; }

        [FieldType("95F6B131614CDA4B96E5F9A288780AF3")]
        public string techNotes { get; set; }

        [FieldType("6791DDBBAFED11EAA41E121E89D0A793")]
        public string versionid { get; set; }

        [FieldType("44CFE435BD0C6C4291E8DBF548990271")]
        public string versionStatus { get; set; }

        [FieldType("875B583FB66E56458BD72BFE99E104A2")]
        public string versionType { get; set; }

        [FieldType("048FB605193F11EBA41E121E89D0A793")]
        public string isCanonical { get; set; }

        public VersionObject(Guid dataObjectId, Guid? collectionsilo = null, Guid? collectionId = null) : base(dataObjectId, collectionsilo, collectionId)
        {
        }
    }

    [ObjectType("D84E44D8DCBC484FA664BD513030E323")]
    public class SegmentContainer : DataObjectBase
    {
        [FieldType("BCDF57700CCC5941969D7F7F023E3277")]
        public int? sequence { get; set; }

        [FieldType("BED83305EE31CB4C937CA2EC668FD4C5")]
        public TimeSpan? elapsedTime { get; set; }

        [FieldType("CE82DAFE3D83154490B7A3E558C39663")]
        public int? id { get; set; }

        [FieldType("EC0D6AA393A2524B82E98B4F70E25020")]
        public DateTime? lastModified { get; set; }

        [FieldType("FCF38A5D8F24DE45999F4B696ED146A6")]
        public Guid? video { get; set; }

        public SegmentContainer(Guid dataObjectId, Guid? collectionsilo = null, Guid? collectionId = null) : base(dataObjectId, collectionsilo, collectionId)
        {
        }
    }

    [ObjectType("0DB1A08D3B25F8448A18796C84F6638C")]
    public class Distribution : DataObjectBase
    {
        [FieldType("3711D4D9FE9211EAA41E121E89D0A793")]
        public string completionDate { get; set; }

        [FieldType("8AC5CE4A6F3CDA46961D193FCEA1B0CB")]
        public string distributionDate { get; set; }

        [FieldType("7AD01673D28BC94DB5F2125D032A0672")]
        public string distributionEndDate { get; set; }

        [FieldType("44973584A650834EB1468072E7B22C2B")]
        public string distributionType { get; set; }

        [FieldType("1A5F6742FE4B2B4C81BF71E6DA94D9B2")]
        public string distributor { get; set; }

        [FieldType("D88E5E77459B72479B15296DAFAB7477")]
        public string episodeNumber { get; set; }

        [FieldType("EE77ED66E87A11EAA41E121E89D0A793")]
        public string episodeTitle { get; set; }

        [FieldType("F247BB3CD4BA104F93F87039E0FB2858")]
        public string externalEpisode { get; set; }

        [FieldType("66BAD7F928A0A6488164442009AC2677")]
        public string firstAirOrPublishDate { get; set; }

        [FieldType("C091C814315918438E9794840C59226A")]
        public string id { get; set; }

        [FieldType("14987ACDDD25684D90244B622148C14C")]
        public string internalOrderId { get; set; }

        [FieldType("24242F15B7E8F44E82647F031A9D5B98")]
        public string notes { get; set; }

        [FieldType("E9278FD5E87A11EAA41E121E89D0A793")]
        public string numberOfSegments { get; set; }

        [FieldType("BD83EDF4BCF6B04180CD42C8B6F2A7E1")]
        public string orderDate { get; set; }

        [FieldType("F75FFCC0DB5011EAA41E121E89D0A793")]
        public string package { get; set; }

        [FieldType("DFFB1E5EF7A311EAA41E121E89D0A793")]
        public string packageTitle { get; set; }

        [FieldType("3A2788FEBF4DBF42B9C76E9C1D637E1F")]
        public string platform { get; set; }

        [FieldType("A893FB16B7E911EAA41E121E89D0A793")]
        public string runtime { get; set; }

        [FieldType("943424B3FDAA0C43A0CACFEBE199325F")]
        public string samId { get; set; }

        [FieldType("DF575DBB6EEB4147911547F9DAF295AA")]
        public string season { get; set; }

        [FieldType("D6B98A6AEC250F4AB2168772F9E2678C")]
        public string series { get; set; }

        [FieldType("82C0BC5C2B545C4E842673D13A8D926E")]
        public string status { get; set; }

        [FieldType("AC44302C7C8317418966BF74694E47D7")]
        public string title { get; set; }

        public Distribution(Guid dataObjectId, Guid? collectionsilo = null, Guid? collectionId = null) : base(dataObjectId, collectionsilo, collectionId)
        {
        }
    }

    [ObjectType("CEE54CC0003BE3439794F15266919314")]
    public class Distributor : DataObjectBase
    {
        [FieldType("50D3106DD24F324183B771652E06C4E4")]
        public string id { get; set; }

        [FieldType("25C8067EC5BAD540969E1649BA3EF2D1")]
        public string title { get; set; }

        [FieldType("432DA7822C33024B94AB90A910CAE1EA")]
        public string platform { get; set; }

        [FieldType("17C5C71D8B88E742A5042BA215AE002E")]
        public string techRequirements { get; set; }

        public Distributor(Guid dataObjectId, Guid? collectionsilo = null, Guid? collectionId = null) : base(dataObjectId, collectionsilo, collectionId)
        {
        }
    }


    public static class DistributionMigration
    {
        public static Guid? getGuid(System.Data.Common.DbDataReader reader, int column)
        {
            if (!reader.IsDBNull(column) && Guid.TryParse(reader.GetString(column), out Guid g))
            {
                return g;
            }

            return null;
        }

        public static int? getInt(System.Data.Common.DbDataReader reader, int column)
        {
            if (!reader.IsDBNull(column) && int.TryParse(reader.GetString(column), out int i))
            {
                return i;
            }

            return null;
        }

        public static DateTime? getDateTime(System.Data.Common.DbDataReader reader, int column)
        {
            if (!reader.IsDBNull(column) && DateTime.TryParse(reader.GetString(column), out DateTime dt))
            {
                return dt;
            }

            return null;
        }

        public static TimeSpan? getTimeSpan(System.Data.Common.DbDataReader reader, int column)
        {
            if (!reader.IsDBNull(column) && TimeSpan.TryParse(reader.GetString(column), out TimeSpan ts))
            {
                return ts;
            }

            return null;
        }

        public static string getString(System.Data.Common.DbDataReader reader, int column)
        {
            if (!reader.IsDBNull(column))
            {
                return reader.GetString(column);
            }

            return null;
        }

        public static void createMigration()
        {
            sserr.Common.Config.LoadDevelopmentDefaults();

            using (var dataContext = new sserr.Common.DataContext())
            {
                var allEpisodesByDataObjectId = new Dictionary<Guid, Episode>();
                var allEpisodeVersions = new List<EpisodeVersion>();

                var allDistributors = new List<Distributor>();
                var distributorDictByPlatform = new Dictionary<int, Distributor>();
                var defaultDistributor = new Distributor(Guid.NewGuid(), null, null)
                {
                    id = 0.ToString("000"),
                    platform = "0",
                    techRequirements = string.Empty,
                    title = "N/A"
                };

                allDistributors.Add(defaultDistributor);

                distributorDictByPlatform.Add(42, new Distributor(Guid.NewGuid(), null, null)
                {
                    id = (distributorDictByPlatform.Values.Count + 1).ToString("000"),
                    platform = "42",
                    techRequirements = string.Empty,
                    title = "HBO"
                });

                allDistributors.Add(distributorDictByPlatform[42]);

                distributorDictByPlatform.Add(6, new Distributor(Guid.NewGuid(), null, null)
                {
                    id = (distributorDictByPlatform.Values.Count + 1).ToString("000"),
                    platform = "6",
                    techRequirements = string.Empty,
                    title = "PBS"
                });

                allDistributors.Add(distributorDictByPlatform[6]);

                distributorDictByPlatform.Add(2, new Distributor(Guid.NewGuid(), null, null)
                {
                    id = (distributorDictByPlatform.Values.Count + 1).ToString("000"),
                    platform = "2",
                    techRequirements = string.Empty,
                    title = "Foreign"
                });

                allDistributors.Add(distributorDictByPlatform[2]);

                distributorDictByPlatform.Add(21, distributorDictByPlatform[2]);

                using (var conn = dataContext.Database.GetDbConnection())
                {
                    conn.Open();

                    var seriesIdDict = new Dictionary<Guid, int>();

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = @"
                                                        SELECT
                                                            LOWER(CONCAT(
                                                                MID(HEX(`DataObjectId`), 7,2),
                                                                MID(HEX(`DataObjectId`), 5,2),
                                                                MID(HEX(`DataObjectId`), 3,2),
                                                                LEFT(HEX(`DataObjectId`), 2),'-',
                                                                MID(HEX(`DataObjectId`), 11,2),
                                                                MID(HEX(`DataObjectId`), 9,2),'-',
                                                                MID(HEX(`DataObjectId`), 15,2),
                                                                MID(HEX(`DataObjectId`), 13,2),'-',
                                                                MID(HEX(`DataObjectId`), 17,4), '-', 
                                                                RIGHT(HEX(`DataObjectId`), 12))) as `DataObjectId`,
                                                            `value`
                                                        FROM `Fields`   
                                                        WHERE `FieldTypeid` = UNHEX('862E2ABDCA7911E9BF57129D27A4875A');
                        ";
                        cmd.CommandTimeout = 0;

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                if (!result.IsDBNull(0) && Guid.TryParse(result.GetString(0), out Guid g))
                                {
                                    seriesIdDict.Add(g, result.GetInt32(1));
                                }
                            }
                        }
                    }

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = @"
                                                        SELECT
                                                            LOWER(CONCAT(
                                                                MID(HEX(dataObjs.id), 7,2),
                                                                MID(HEX(dataObjs.id), 5,2),
                                                                MID(HEX(dataObjs.id), 3,2),
                                                                LEFT(HEX(dataObjs.id), 2),'-',
                                                                MID(HEX(dataObjs.id), 11,2),
                                                                MID(HEX(dataObjs.id), 9,2),'-',
                                                                MID(HEX(dataObjs.id), 15,2),
                                                                MID(HEX(dataObjs.id), 13,2),'-',
                                                                MID(HEX(dataObjs.id), 17,4), '-', 
                                                                RIGHT(HEX(dataObjs.id), 12))) as `DataObjectId`,
                                                            LOWER(CONCAT(
                                                                MID(HEX(dataObjs.Collectionid), 7,2),
                                                                MID(HEX(dataObjs.Collectionid), 5,2),
                                                                MID(HEX(dataObjs.Collectionid), 3,2),
                                                                LEFT(HEX(dataObjs.Collectionid), 2),'-',
                                                                MID(HEX(dataObjs.Collectionid), 11,2),
                                                                MID(HEX(dataObjs.Collectionid), 9,2),'-',
                                                                MID(HEX(dataObjs.Collectionid), 15,2),
                                                                MID(HEX(dataObjs.Collectionid), 13,2),'-',
                                                                MID(HEX(dataObjs.Collectionid), 17,4), '-', 
                                                                RIGHT(HEX(dataObjs.Collectionid), 12))) as `Collectionid`,
                                                            LOWER(CONCAT(
                                                                MID(HEX(dataObjs.Collectionsilo), 7,2),
                                                                MID(HEX(dataObjs.Collectionsilo), 5,2),
                                                                MID(HEX(dataObjs.Collectionsilo), 3,2),
                                                                LEFT(HEX(dataObjs.Collectionsilo), 2),'-',
                                                                MID(HEX(dataObjs.Collectionsilo), 11,2),
                                                                MID(HEX(dataObjs.Collectionsilo), 9,2),'-',
                                                                MID(HEX(dataObjs.Collectionsilo), 15,2),
                                                                MID(HEX(dataObjs.Collectionsilo), 13,2),'-',
                                                                MID(HEX(dataObjs.Collectionsilo), 17,4), '-', 
                                                                RIGHT(HEX(dataObjs.Collectionsilo), 12))) as `Collectionsilo`,
                                                            fCollectionType.`value` as `collectionType_id`,
                                                            kvpCollectionType.`value` as `collectionType`,
                                                            fDistribution.`value` as `distribution`,
                                                            fId.`value` as `id`,
                                                            fKeywords.`value` as `keywords`,
                                                            fLanguage.`value` as `language_id`,
                                                            kvpLanguage.`value` as `language`,
                                                            fNotes.`value` as `notes`,
                                                            fNumberOfSegments.`value` as `numberOfSegments`,
                                                            fProdStatus.`value` as `prodStatus_id`,
                                                            kvpProdStatus.`value` as `prodStatus`,
                                                            fProductionType.`value` as `productionType_id`,
                                                            kvpProductionType.`value` as `productionType`,
                                                            LEFT(fRundown.`value`, 36) as `rundown_silo`,
                                                            RIGHT(fRundown.`value`, 36) as `rundown_id`,
                                                            fSeason.`value` as `season`,
                                                            fSeries.`value` as `series`,
                                                            fShowNumber.`value` as `showNumber`,
                                                            fSummary.`value` as `summary`,
                                                            fSynopsis.`value` as `synopsis`,
                                                            fTheme.`value` as `theme_id`,
                                                            kvpTheme.`value` as `theme`,
                                                            fTitle.`value` as `title`,
                                                            fTotalElapsedTime.`value` as `totalElapsedTime`,
                                                            dataObjs.`CreatedBy`, 
                                                            dataObjs.`Created`, 
                                                            dataObjs.`ModifiedBy`, 
                                                            dataObjs.`Modified`
                                                            FROM DataObjects dataObjs
                                                            LEFT OUTER JOIN `Fields` fCollectionType ON fCollectionType.FieldTypeid = UNHEX('18210A9C57D31A4D9D07849337B9608B') and fCollectionType.DataObjectid = dataObjs.id
                                                            LEFT OUTER JOIN `KeyValuePair` kvpCollectionType ON kvpCollectionType.setId = UNHEX('C5354FB82C6F16438612C528AE736B6A') AND kvpCollectionType.`key` = fCollectionType.`value`
                                                            LEFT OUTER JOIN `Fields` fDistribution ON fDistribution.FieldTypeid = UNHEX('2B00827B1C93FD42AEEB654A34DB7F15') and fDistribution.DataObjectid = dataObjs.id
                                                            LEFT OUTER JOIN `Fields` fId ON fId.FieldTypeid = UNHEX('94351C1B99E40445B6C6B6CC5EF3B334') and fId.DataObjectid = dataObjs.id
                                                            LEFT OUTER JOIN `Fields` fKeywords ON fKeywords.FieldTypeid = UNHEX('ABAB78CB65E65E4BADB5F7500D5B6E0A') and fKeywords.DataObjectid = dataObjs.id
                                                            LEFT OUTER JOIN `Fields` fLanguage ON fLanguage.FieldTypeid = UNHEX('347B68B387638C439277589ADA2908BB') and fLanguage.DataObjectid = dataObjs.id
                                                            LEFT OUTER JOIN `KeyValuePair` kvpLanguage ON kvpLanguage.setId = UNHEX('88220CDDB1A6AC42A1002E48AA43E220') AND kvpLanguage.`key` = fLanguage.`value`
                                                            LEFT OUTER JOIN `Fields` fNotes ON fNotes.FieldTypeid = UNHEX('86364285116ED14EAD8E0012D4DB3412') and fNotes.DataObjectid = dataObjs.id
                                                            LEFT OUTER JOIN `Fields` fNumberOfSegments ON fNumberOfSegments.FieldTypeid = UNHEX('61C0200F4E002B4AB274A75171371BFB') and fNumberOfSegments.DataObjectid = dataObjs.id
                                                            LEFT OUTER JOIN `Fields` fProdStatus ON fProdStatus.FieldTypeid = UNHEX('832E7352FE10744A9ADBAE6C36E88D45') and fProdStatus.DataObjectid = dataObjs.id
                                                            LEFT OUTER JOIN `KeyValuePair` kvpProdStatus ON kvpProdStatus.setId = UNHEX('44CBA34674F937468035A2CC6F3AA11E') AND kvpProdStatus.`key` = fProdStatus.`value`
                                                            LEFT OUTER JOIN `Fields` fProductionType ON fProductionType.FieldTypeid = UNHEX('D4A918B40458734F962670A5894D913B') and fProductionType.DataObjectid = dataObjs.id
                                                            LEFT OUTER JOIN `KeyValuePair` kvpProductionType ON kvpProductionType.setId = UNHEX('46AAA7D49F21F8498BD6A0D09A0A90F4') AND kvpProductionType.`key` = fProductionType.`value`
                                                            LEFT OUTER JOIN `Fields` fRundown ON fRundown.FieldTypeid = UNHEX('8BD8E0B0BDE33A4EA2864280C3A4CD79') and fRundown.DataObjectid = dataObjs.id
                                                            LEFT OUTER JOIN `Fields` fSeason ON fSeason.FieldTypeid = UNHEX('742ADEB365019148B0011A5FBB708632') and fSeason.DataObjectid = dataObjs.id
                                                            LEFT OUTER JOIN `Fields` fSeries ON fSeries.FieldTypeid = UNHEX('055FAF03F762FD4BA0887CE22AA114FA') and fSeries.DataObjectid = dataObjs.id
                                                            LEFT OUTER JOIN `Fields` fShowNumber ON fShowNumber.FieldTypeid = UNHEX('25472CF3ED64B94EA7B16F6CB5098DEB') and fShowNumber.DataObjectid = dataObjs.id
                                                            LEFT OUTER JOIN `Fields` fSummary ON fSummary.FieldTypeid = UNHEX('5B3835AA0D826B4F939F68323B48DBC8') and fSummary.DataObjectid = dataObjs.id
                                                            LEFT OUTER JOIN `Fields` fSynopsis ON fSynopsis.FieldTypeid = UNHEX('1F19E4A24AC6084485F2545B518450B0') and fSynopsis.DataObjectid = dataObjs.id
                                                            LEFT OUTER JOIN `Fields` fTheme ON fTheme.FieldTypeid = UNHEX('D30D5CAADBA5D7438445576DFAF84D28') and fTheme.DataObjectid = dataObjs.id
                                                            LEFT OUTER JOIN `KeyValuePair` kvpTheme ON kvpTheme.setId = UNHEX('8609AE950FD55F4B9F435E82E272A6FE') AND kvpTheme.`key` = fTheme.`value`
                                                            LEFT OUTER JOIN `Fields` fTitle ON fTitle.FieldTypeid = UNHEX('5897CD1A4B6E994185F5CC578F6AA700') and fTitle.DataObjectid = dataObjs.id
                                                            LEFT OUTER JOIN `Fields` fTotalElapsedTime ON fTotalElapsedTime.FieldTypeid = UNHEX('4BCB2729150D5F47B6C7E44E2FCB8D45') and fTotalElapsedTime.DataObjectid = dataObjs.id
                                                            WHERE dataObjs.status = 1
                                                            AND dataObjs.templateId = UNHEX('58B0A30750EF1748859904A1BE5F0563')
                                                            AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);
                                                   ";
                        cmd.CommandTimeout = 0;

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                var episode = new Episode(getGuid(result, 0).Value, getGuid(result, 2), getGuid(result, 1))
                                {
                                    //DataObjectId = getGuid(result, 0).Value,
                                    //CollectionId = getGuid(result, 1),
                                    //Collectionsilo = getGuid(result, 2),
                                    collectionType_id = getInt(result, 3),
                                    collectionType = getString(result, 4),
                                    distribution = getString(result, 5),
                                    id = getString(result, 6),
                                    keywords = getString(result, 7),
                                    language_id = getInt(result, 8),
                                    language = getString(result, 9),
                                    notes = getString(result, 10),
                                    numberOfSegments = getString(result, 11),
                                    prodStatus_id = getInt(result, 12),
                                    prodStatus = getString(result, 13),
                                    productionType_id = getInt(result, 14),
                                    productionType = getString(result, 15),
                                    rundown_silo = getGuid(result, 16),
                                    rundown_id = getGuid(result, 17),
                                    season = getInt(result, 18),
                                    series = getGuid(result, 19),
                                    seriesId = seriesIdDict[getGuid(result, 19).Value],
                                    showNumber = getInt(result, 20),
                                    summary = getString(result, 21),
                                    synopsis = getString(result, 22),
                                    theme_id = getInt(result, 23),
                                    theme = getString(result, 24),
                                    title = getString(result, 25),
                                    totalElapsedTime = getString(result, 26),
                                    CreatedBy = getString(result, 27),
                                    Created = getDateTime(result, 28),
                                    ModifiedBy = getString(result, 29),
                                    Modified = getDateTime(result, 30),
                                };

                                episode.BeginTrackObjectChanges();

                                allEpisodesByDataObjectId.Add(episode.DataObjectId, episode);
                            }
                        }
                    }
                }



                using (var conn = dataContext.Database.GetDbConnection())
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = @"
                                                SELECT
                                                    `PRODUCTION_ID`,
                                                    `BROADCAST_SEASON`,
                                                    `SERIES_ID`,
                                                    `PRODUCTION_STATUS_ID`,
                                                    `PRODUCTION_TYPE_ID`,
                                                    `EDITED_FLAG`,
                                                    `COMMENTS`,
                                                    `REPEAT_NUMBER`,
                                                    `SHOW_NUMBER`,
                                                    `ORIGINAL_SHOW_NUMBER`,
                                                    `PRODUCTION_TITLE`,
                                                    `SCRIPT_DUE_DATE`,
                                                    `DATE_TAPED`,
                                                    `DATE_EDITED`,
                                                    `EDITED_TIME`,
                                                    `EDITED_FRAMES`,
                                                    `RUN_TIME`,
                                                    `AFTRA_ADVANCE`,
                                                    `ADVANCE_ADJUSTMENTS`,
                                                    `ROUND_NUMBER`,
                                                    `BUDGET_CODE`,
                                                    `HV_RELEASE_DATE`,
                                                    `CO_PRO_NUMBER_OF_SHOWS`,
                                                    `WANG_FILE`,
                                                    `REPEAT_SHOW_FLAG`,
                                                    `DVD_FLAG`,
                                                    `HOME_VIDEO_HISTORY`,
                                                    `SCRIPT_FILE_NAME`,
                                                    `SCRIPT_FILE_LOCATION`,
                                                    `COMMENTS2`,
                                                    `MODIFIED_BY`,
                                                    `MODIFIED_DATE`,
                                                    `FINAL_AIR_FLAG`,
                                                    `LANGUAGES_ID`,
                                                    `KEYWORDS`,
                                                    `SYNOPSIS`,
                                                    `VERSION_NOTES`,
                                                    `SUMMARY`
                                            FROM input_data.EpisodeVersions;
                        ";
                        cmd.CommandTimeout = 0;

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                var episodeVersion = new EpisodeVersion(Guid.NewGuid(), null, null)
                                {
                                    PRODUCTION_ID = getInt(result, 0),
                                    BROADCAST_SEASON = getInt(result, 1),
                                    SERIES_ID = getInt(result, 2),
                                    PRODUCTION_STATUS_ID = getInt(result, 3),
                                    PRODUCTION_TYPE_ID = getInt(result, 4),
                                    EDITED_FLAG = getString(result, 5),
                                    COMMENTS = getString(result, 6),
                                    REPEAT_NUMBER = getString(result, 7),
                                    SHOW_NUMBER = getInt(result, 8),
                                    ORIGINAL_SHOW_NUMBER = getString(result, 9),
                                    PRODUCTION_TITLE = getString(result, 10),
                                    SCRIPT_DUE_DATE = getString(result, 11),
                                    DATE_TAPED = getString(result, 12),
                                    DATE_EDITED = getString(result, 13),
                                    EDITED_TIME = getString(result, 14),
                                    EDITED_FRAMES = getString(result, 15),
                                    RUN_TIME = getString(result, 16),
                                    AFTRA_ADVANCE = getString(result, 17),
                                    ADVANCE_ADJUSTMENTS = getString(result, 18),
                                    ROUND_NUMBER = getString(result, 19),
                                    BUDGET_CODE = getString(result, 20),
                                    HV_RELEASE_DATE = getString(result, 21),
                                    CO_PRO_NUMBER_OF_SHOWS = getString(result, 22),
                                    WANG_FILE = getString(result, 23),
                                    REPEAT_SHOW_FLAG = getString(result, 24),
                                    DVD_FLAG = getString(result, 25),
                                    HOME_VIDEO_HISTORY = getString(result, 26),
                                    SCRIPT_FILE_NAME = getString(result, 27),
                                    SCRIPT_FILE_LOCATION = getString(result, 28),
                                    COMMENTS2 = getString(result, 29),
                                    MODIFIED_BY = getString(result, 30),
                                    MODIFIED_DATE = getString(result, 31),
                                    FINAL_AIR_FLAG = getString(result, 32),
                                    LANGUAGES_ID = getInt(result, 33),
                                    KEYWORDS = getString(result, 34),
                                    SYNOPSIS = getString(result, 35),
                                    VERSION_NOTES = getString(result, 36),
                                    SUMMARY = getString(result, 37)
                                };

                                allEpisodeVersions.Add(episodeVersion);
                            }
                        }
                    }
                }

                var allEpisodesByEpisodeKey = new Dictionary<string, IList<Episode>>();

                foreach (var episode in allEpisodesByDataObjectId.Values)
                {
                    if (allEpisodesByEpisodeKey.TryGetValue(episode.EpisodeKey, out IList<Episode> episodes))
                    {
                        episodes.Add(episode);
                    }
                    else
                    {
                        allEpisodesByEpisodeKey.Add(episode.EpisodeKey, new List<Episode>() { episode });
                    }
                }


                var allSegmentContainerByDataObjectId = new Dictionary<Guid, SegmentContainer>();

                using (var conn = dataContext.Database.GetDbConnection())
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = @"

                                SELECT
                                LOWER(CONCAT(
                                    MID(HEX(dataObjs.id), 7,2),
                                    MID(HEX(dataObjs.id), 5,2),
                                    MID(HEX(dataObjs.id), 3,2),
                                    LEFT(HEX(dataObjs.id), 2),'-',
                                    MID(HEX(dataObjs.id), 11,2),
                                    MID(HEX(dataObjs.id), 9,2),'-',
                                    MID(HEX(dataObjs.id), 15,2),
                                    MID(HEX(dataObjs.id), 13,2),'-',
                                    MID(HEX(dataObjs.id), 17,4), '-', 
                                    RIGHT(HEX(dataObjs.id), 12))) as `DataObjectId`,
                                LOWER(CONCAT(
                                    MID(HEX(dataObjs.Collectionid), 7,2),
                                    MID(HEX(dataObjs.Collectionid), 5,2),
                                    MID(HEX(dataObjs.Collectionid), 3,2),
                                    LEFT(HEX(dataObjs.Collectionid), 2),'-',
                                    MID(HEX(dataObjs.Collectionid), 11,2),
                                    MID(HEX(dataObjs.Collectionid), 9,2),'-',
                                    MID(HEX(dataObjs.Collectionid), 15,2),
                                    MID(HEX(dataObjs.Collectionid), 13,2),'-',
                                    MID(HEX(dataObjs.Collectionid), 17,4), '-', 
                                    RIGHT(HEX(dataObjs.Collectionid), 12))) as `Collectionid`,
                                LOWER(CONCAT(
                                    MID(HEX(dataObjs.Collectionsilo), 7,2),
                                    MID(HEX(dataObjs.Collectionsilo), 5,2),
                                    MID(HEX(dataObjs.Collectionsilo), 3,2),
                                    LEFT(HEX(dataObjs.Collectionsilo), 2),'-',
                                    MID(HEX(dataObjs.Collectionsilo), 11,2),
                                    MID(HEX(dataObjs.Collectionsilo), 9,2),'-',
                                    MID(HEX(dataObjs.Collectionsilo), 15,2),
                                    MID(HEX(dataObjs.Collectionsilo), 13,2),'-',
                                    MID(HEX(dataObjs.Collectionsilo), 17,4), '-', 
                                    RIGHT(HEX(dataObjs.Collectionsilo), 12))) as `Collectionsilo`,
                                fSequence.`value` as `sequence`,
                                fElapsedTime.`value` as `elapsedTime`,
                                fId.`value` as `id`,
                                fLastModified.`value` as `lastModified`,
                                fVideo.`value` as `video`,
                                dataObjs.`CreatedBy`, 
                                dataObjs.`Created`, 
                                dataObjs.`ModifiedBy`, 
                                dataObjs.`Modified`
                                FROM DataObjects dataObjs
                                LEFT OUTER JOIN `Fields` fSequence ON fSequence.FieldTypeid = UNHEX('BCDF57700CCC5941969D7F7F023E3277') and fSequence.DataObjectid = dataObjs.id
                                LEFT OUTER JOIN `Fields` fElapsedTime ON fElapsedTime.FieldTypeid = UNHEX('BED83305EE31CB4C937CA2EC668FD4C5') and fElapsedTime.DataObjectid = dataObjs.id
                                LEFT OUTER JOIN `Fields` fId ON fId.FieldTypeid = UNHEX('CE82DAFE3D83154490B7A3E558C39663') and fId.DataObjectid = dataObjs.id
                                LEFT OUTER JOIN `Fields` fLastModified ON fLastModified.FieldTypeid = UNHEX('EC0D6AA393A2524B82E98B4F70E25020') and fLastModified.DataObjectid = dataObjs.id
                                LEFT OUTER JOIN `Fields` fVideo ON fVideo.FieldTypeid = UNHEX('FCF38A5D8F24DE45999F4B696ED146A6') and fVideo.DataObjectid = dataObjs.id
                                WHERE dataObjs.status = 1
                                AND dataObjs.templateId = UNHEX('D84E44D8DCBC484FA664BD513030E323')
                                AND (dataObjs.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') OR dataObjs.Collectionsilo IS NULL);

                        ";
                        cmd.CommandTimeout = 0;

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                var segmentContainer = new SegmentContainer(getGuid(result, 0).Value, getGuid(result, 2), getGuid(result, 1))
                                {
                                    //DataObjectId = getGuid(result, 0).Value,
                                    //CollectionId = getGuid(result, 1),
                                    //Collectionsilo = getGuid(result, 2),
                                    sequence = getInt(result, 3),
                                    elapsedTime = getTimeSpan(result, 4),
                                    id = getInt(result, 5),
                                    lastModified = getDateTime(result, 6),
                                    video = getGuid(result, 7),
                                    CreatedBy = getString(result, 8),
                                    Created = getDateTime(result, 9),
                                    ModifiedBy = getString(result, 10),
                                    Modified = getDateTime(result, 11),
                                };

                                allSegmentContainerByDataObjectId.Add(segmentContainer.DataObjectId, segmentContainer);
                            }
                        }
                    }
                }

                var seasonRangeDict = new Dictionary<int, Tuple<int, int>>();

                using (var conn = dataContext.Database.GetDbConnection())
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = @"

                            SELECT `season`, `startRange`, `endRange` 
                            FROM input_data.ShowRanges;

                        ";

                        cmd.CommandTimeout = 0;

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                var season = getInt(result, 0);
                                var startRange = getInt(result, 1);
                                var endRange = getInt(result, 2);

                                if (season.HasValue && startRange.HasValue && endRange.HasValue)
                                {
                                    seasonRangeDict.Add(season.Value, new Tuple<int, int>(startRange.Value, endRange.Value));
                                }
                            }
                        }
                    }
                }







                var username = "";
                var collectionsToCreate = new HashSet<Guid>();
                var doObjectsToCreate = new List<string>();
                var fieldsToCreate = new List<string>();
                var fieldsToUpdate = new List<string>();

                var versions = new List<VersionObject>();
                var episodesToDelete = new Dictionary<Guid, Episode>();
                var updatedEpisodes = new Dictionary<Guid, Episode>();

                var consoleOutput = new List<string>();

                foreach (var kvp in allEpisodesByEpisodeKey)
                {
                    var episode = kvp.Value != null ? kvp.Value.FirstOrDefault() : null;

                    if (episode != null)
                    {
                        var versionCollectionSilo = new Guid("7817cbdf-1de3-47b5-a952-c189b4a3a071");

                        if (!episode.rundown_silo.HasValue || !episode.rundown_id.HasValue)
                        {
                            var str = "Episode missing rundown DataObjectId=" + sserr.Common.DataContext.getGuidForMySql(episode.DataObjectId) + " Series=" + episode.seriesId.Value + " Season=" + episode.season.Value + " ShowNumber=" + episode.showNumber;
                            consoleOutput.Add(str);
                            Console.WriteLine(str);
                        }

                        var rundownSilo = episode.rundown_silo.HasValue ? episode.rundown_silo.Value : versionCollectionSilo;
                        var rundownId = episode.rundown_id.HasValue ? episode.rundown_id.Value : Guid.NewGuid();

                        if (!episode.rundown_id.HasValue)
                        {
                            collectionsToCreate.Add(rundownId);
                        }

                        var segContainers = allSegmentContainerByDataObjectId.Values.Where(e => e.CollectionId == rundownId && e.Collectionsilo == rundownSilo);

                        var versionGuid = Guid.NewGuid();

                        var versionCollectionId = Guid.NewGuid();

                        var isCanonical = false;

                        if (episode.seriesId.HasValue && episode.seriesId.Value == 1 && episode.season.HasValue && episode.showNumber.HasValue && seasonRangeDict.TryGetValue(episode.season.Value, out Tuple<int, int> showRange))
                        {
                            if (showRange.Item1 <= episode.showNumber.Value && showRange.Item2 >= episode.showNumber.Value)
                            {
                                isCanonical = true;
                            }
                        }









                        episode.versions = versionCollectionSilo.ToString("D") + "_" + versionCollectionId.ToString("D");
                        episode.isCanonical = isCanonical ? "true" : "false";

                        if (!updatedEpisodes.ContainsKey(episode.DataObjectId))
                        {
                            updatedEpisodes.Add(episode.DataObjectId, episode);
                        }

                        var seriesNum = episode.seriesId;
                        var seasonNum = episode.season.Value;
                        var episodeNumberString = string.Format("{0:0000}", episode.showNumber.Value);
                        var versionNumber = 1;

                        var rundownIdByPlatformId = new Dictionary<int, Tuple<Guid, Guid>>();

                        collectionsToCreate.Add(versionCollectionId);

                        if (episode.productionType_id.HasValue)
                        {
                            Guid? distributorGuid = null;

                            if (distributorDictByPlatform.TryGetValue(episode.productionType_id.Value, out Distributor distributor))
                            {
                                distributorGuid = distributor.DataObjectId;
                            }
                            else
                            {
                                distributorGuid = defaultDistributor.DataObjectId;
                            }

                            var primaryVersion = new VersionObject(Guid.NewGuid(), versionCollectionSilo, versionCollectionId)
                            {
                                collectionId = episode.DataObjectId.ToString("D"),
                                distribution = null,
                                distributor = distributorGuid.HasValue ? distributorGuid.Value.ToString("D") : null,
                                languages = "[" + episode.language_id + "]",
                                originalAudioId = null,
                                originalVideoId = null,
                                platform = episode.productionType_id.Value.ToString(),
                                rundown = rundownSilo.ToString("D") + "_" + rundownId.ToString("D"),
                                samId = string.Format("{0:000}{1:0000}{2}{3:000}D", seriesNum, seasonNum, episodeNumberString, episode.productionType_id.Value),
                                techNotes = episode.notes,
                                versionid = versionNumber.ToString(),
                                versionStatus = "2",
                                versionType = "1",
                                isCanonical = isCanonical ? "true" : "false"
                            };

                            if (!rundownIdByPlatformId.ContainsKey(episode.productionType_id.Value))
                            {
                                rundownIdByPlatformId.Add(episode.productionType_id.Value, new Tuple<Guid, Guid>(rundownSilo, rundownId));
                            }
                            else
                            {
                                var str = string.Format("Duplicate Platform for Series={0} Season={1} ShowNumber={2} Platform={3}", episode.seriesId, episode.season, episode.showNumber, episode.productionType_id.Value);
                                consoleOutput.Add(str);
                                Console.WriteLine(str);
                            }

                            versions.Add(primaryVersion);

                            var matchedEpisodesList = kvp.Value.ToList();
                            for (var i = 1; i < matchedEpisodesList.Count(); ++i)
                            {
                                ++versionNumber;
                                var episodeToDelete = matchedEpisodesList[i];

                                Guid? distributorEpisodeToDeleteGuid = null;

                                if (distributorDictByPlatform.TryGetValue(episodeToDelete.productionType_id.Value, out Distributor distributorEpisodeToDelete))
                                {
                                    distributorEpisodeToDeleteGuid = distributorEpisodeToDelete.DataObjectId;
                                }
                                else
                                {
                                    distributorEpisodeToDeleteGuid = defaultDistributor.DataObjectId;
                                }


                                var clonedRundownId = episodeToDelete.rundown_id.HasValue ? episodeToDelete.rundown_id.Value : Guid.NewGuid();

                                var secondaryVersion = new VersionObject(Guid.NewGuid(), versionCollectionSilo, versionCollectionId)
                                {
                                    collectionId = episode.DataObjectId.ToString("D"),
                                    distribution = null,
                                    distributor = distributorEpisodeToDeleteGuid.HasValue ? distributorEpisodeToDeleteGuid.ToString() : null,
                                    languages = "[" + episodeToDelete.language_id + "]",
                                    originalAudioId = null,
                                    originalVideoId = null,
                                    platform = episodeToDelete.productionType_id.Value.ToString(),
                                    rundown = versionCollectionSilo.ToString("D") + "_" + clonedRundownId.ToString("D"),
                                    samId = string.Format("{0:000}{1:0000}{2}{3:000}D", seriesNum, seasonNum, episodeNumberString, episodeToDelete.productionType_id.Value),
                                    techNotes = episodeToDelete.notes,
                                    versionid = versionNumber.ToString(),
                                    versionStatus = "2",
                                    versionType = "1",
                                    isCanonical = isCanonical ? "true" : "false"
                                };

                                if (!rundownIdByPlatformId.ContainsKey(episodeToDelete.productionType_id.Value))
                                {
                                    rundownIdByPlatformId.Add(episodeToDelete.productionType_id.Value, new Tuple<Guid, Guid>(versionCollectionSilo, clonedRundownId));
                                }
                                else
                                {
                                    var str = string.Format("Duplicate Platform for Series={0} Season={1} ShowNumber={2} Platform={3}", episodeToDelete.seriesId, episodeToDelete.season, episodeToDelete.showNumber, episodeToDelete.productionType_id.Value);
                                    consoleOutput.Add(str);
                                    Console.WriteLine(str);
                                }

                                versions.Add(secondaryVersion);

                                episodesToDelete.Add(episodeToDelete.DataObjectId, episodeToDelete);
                            }


                            var matchingEpisodeVersions = allEpisodeVersions.Where(e => e.SERIES_ID == episode.seriesId
                                                                                     && e.BROADCAST_SEASON == episode.season
                                                                                     && e.SHOW_NUMBER == episode.showNumber
                                                                                  ); //&& e.PRODUCTION_ID == kvp.Value

                            foreach (var episodeVersion in matchingEpisodeVersions)
                            {
                                if (rundownIdByPlatformId.TryGetValue(episodeVersion.PRODUCTION_TYPE_ID.Value, out Tuple<Guid, Guid> tpl))
                                {







                                    var parentSegContainers = allSegmentContainerByDataObjectId.Values.Where(e => e.CollectionId == tpl.Item2 && e.Collectionsilo == tpl.Item1);

                                    if (TryCloneRundown(versionCollectionSilo, parentSegContainers, username, doObjectsToCreate, collectionsToCreate, fieldsToCreate, out Guid clonedRundownId))
                                    {
                                        ++versionNumber;

                                        if (episodeVersion.PRODUCTION_TYPE_ID.HasValue)
                                        {
                                            Guid? distributorVersionGuid = null;

                                            if (distributorDictByPlatform.TryGetValue(episodeVersion.PRODUCTION_TYPE_ID.Value, out Distributor distributorVersion))
                                            {
                                                distributorVersionGuid = distributorVersion.DataObjectId;
                                            }
                                            else
                                            {
                                                distributorVersionGuid = defaultDistributor.DataObjectId;
                                            }

                                            var episodeVersionVersion = new VersionObject(Guid.NewGuid(), versionCollectionSilo, versionCollectionId)
                                            {
                                                collectionId = episode.DataObjectId.ToString("D"),
                                                distribution = null,
                                                distributor = distributorVersionGuid.HasValue ? distributorVersionGuid.Value.ToString("D") : null,
                                                languages = "[" + episodeVersion.LANGUAGES_ID.Value + "]",
                                                originalAudioId = null,
                                                originalVideoId = null,
                                                platform = episodeVersion.PRODUCTION_TYPE_ID.Value.ToString(),
                                                rundown = versionCollectionSilo.ToString("D") + "_" + clonedRundownId.ToString("D"),
                                                samId = string.Format("{0:000}{1:0000}{2}{3:000}D{4}", seriesNum, seasonNum, episodeNumberString, episodeVersion.PRODUCTION_TYPE_ID.Value, episodeVersion.EDITED_FLAG),
                                                techNotes = episodeVersion.VERSION_NOTES,
                                                versionid = versionNumber.ToString(),
                                                versionStatus = "2",
                                                versionType = "1",
                                                isCanonical = "false"
                                            };

                                            versions.Add(episodeVersionVersion);
                                        }
                                    }
                                }
                                else
                                {
                                    var str = string.Format("No matching rundown for platform Series={0} Season={1} ShowNumber={2} Platform={3}", episode.seriesId, episode.season, episode.showNumber, episodeVersion.PRODUCTION_TYPE_ID.Value);
                                    consoleOutput.Add(str);
                                    Console.WriteLine(str);
                                }
                            }
                        }
                    }
                    else
                    {
                        throw new Exception();
                    }
                }

                if (TryCreateInsertsForDataObjects(username, versions.Select(e => e as IDataObject).Union(allDistributors), doObjectsToCreate, collectionsToCreate, fieldsToCreate))
                {
                    if (TryCreateUpsertVersions(username, updatedEpisodes.Values, fieldsToCreate, fieldsToUpdate))
                    {
                        if (TryCreateDeletesForDataObjects(episodesToDelete.Values, out List<string> deletes))
                        {
                            if (TryEmitFullScript(doObjectsToCreate, collectionsToCreate, fieldsToCreate, fieldsToUpdate, deletes, out string fullscript))
                            {
                                File.WriteAllText(@"DistributionMigration.sql", fullscript);
                            }
                        }
                    }
                }

                File.WriteAllLines(@"DistributionMigration_log.txt", consoleOutput);
            }
        }

        public const string scriptHeader = @"START TRANSACTION;

                                            DELETE FROM `Fields` WHERE `FieldTypeid` = UNHEX('C691F2EC93BFB5429891DEED0C27A560');

                                            DELETE FROM `Fields` WHERE `FieldTypeid` = UNHEX('91EE1008193F11EBA41E121E89D0A793');

                                            {0}

                                            {1}

                                            {2}

                                            {3}

                                            {4}

                                            COMMIT;";

        public const string doCreateHeader = "INSERT INTO DataObjects ( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` ) VALUES {0};";
        public const string doCreateProto = "(UNHEX('{0}'), UNHEX('{1}'), 1, {2}, {3}, '{4}', utc_timestamp(), '{4}', utc_timestamp())";
        public const string fieldCreateHeader = "INSERT INTO Fields ( `FieldTypeid`, `DataObjectid`, `id`, `value` ) VALUES {0};";
        public const string fieldCreateProto = "( UNHEX('{0}'), UNHEX('{1}'), UNHEX('{2}'), {3} )";
        public const string fieldUpdateHeader = "";
        public const string fieldUpdateProto = "UPDATE Fields SET `value` = {0} WHERE `FieldTypeid` = UNHEX('{1}') AND `DataObjectid` = UNHEX('{2}')";
        public const string collectionCreateHeader = "INSERT INTO Collections (`silo`, `id`, `status`) VALUES {0};";
        public const string collectionCreateProto = "( UNHEX('DFCB1778E31DB547A952C189B4A3A071'), UNHEX('{0}'), 1)";

        public const string dataObjectDeleteProto = "DELETE FROM Fields WHERE `DataObjectid` = UNHEX('{0}');\nDELETE FROM DataObjects WHERE `id` = UNHEX('{0}');";

        private static bool TryCloneRundown(Guid siloId, IEnumerable<SegmentContainer> segmentContainers, string username, List<string> dataObjectsToCreate, HashSet<Guid> collectionsToCreate, List<string> fieldsToCreate, out Guid rundownId)
        {
            rundownId = Guid.NewGuid();
            collectionsToCreate.Add(rundownId);
            var copiedSegmentContainers = new List<SegmentContainer>();

            foreach (var segmentContainer in segmentContainers)
            {
                var copiedSegmentContainer = new SegmentContainer(Guid.NewGuid(), siloId, rundownId)
                {
                    elapsedTime = segmentContainer.elapsedTime,
                    id = segmentContainer.id,
                    lastModified = segmentContainer.lastModified,
                    sequence = segmentContainer.sequence,
                    video = segmentContainer.video
                };

                //copiedSegmentContainer.BeginTrackObjectChanges();

                copiedSegmentContainers.Add(copiedSegmentContainer);
            }

            if (TryCreateInsertsForDataObjects(username, copiedSegmentContainers, dataObjectsToCreate, collectionsToCreate, fieldsToCreate))
            {
                return true;
            }

            return false;
        }

        private static bool TryCreateInsertsForDataObjects(string username, IEnumerable<IDataObject> dataObjects, List<string> dataObjectsToCreate, HashSet<Guid> collectionsToCreate, List<string> fieldsToCreate)
        {
            foreach (var dataObject in dataObjects)
            {
                var dataObjectType = dataObject.GetType();

                var objectTypeId = dataObjectType.GetCustomAttributes(true).Where(e => e is ObjectTypeAttribute).Select(e => (e as ObjectTypeAttribute).ObjectTypeId).FirstOrDefault();

                if (objectTypeId != null)
                {
                    var collectionIdStr = dataObject.CollectionId.HasValue ? "UNHEX('" + sserr.Common.DataContext.getGuidForMySql(dataObject.CollectionId.Value) + "')" : "NULL";
                    var collectionsiloStr = dataObject.Collectionsilo.HasValue ? "UNHEX('" + sserr.Common.DataContext.getGuidForMySql(dataObject.Collectionsilo.Value) + "')" : (dataObject.CollectionId.HasValue ? "UNHEX('DFCB1778E31DB547A952C189B4A3A071')" : "NULL");

                    dataObjectsToCreate.Add(string.Format(doCreateProto, sserr.Common.DataContext.getGuidForMySql(dataObject.DataObjectId), objectTypeId, collectionIdStr, collectionsiloStr, username));

                    if (dataObject.CollectionId.HasValue)
                    {
                        collectionsToCreate.Add(dataObject.CollectionId.Value);
                    }

                    foreach (var prop in dataObjectType.GetProperties())
                    {
                        var fieldTypeId = prop.GetCustomAttributes(true).Where(e => e is FieldTypeAttribute).Select(e => (e as FieldTypeAttribute).FieldTypeId).FirstOrDefault();

                        if (fieldTypeId != null)
                        {
                            var val = prop.GetValue(dataObject);

                            fieldsToCreate.Add(string.Format(fieldCreateProto, fieldTypeId, sserr.Common.DataContext.getGuidForMySql(dataObject.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), val != null ? "'" + val.ToString().Replace("'", "''") + "'" : "NULL"));
                        }
                    }
                }
                else
                {
                    return false;
                }
            }

            return true;
        }

        private static bool TryCreateDeletesForDataObjects(IEnumerable<IDataObject> deletedDataObjects, out List<string> deletes)
        {
            deletes = new List<string>();

            foreach (var deletedDataObject in deletedDataObjects)
            {
                deletes.Add(string.Format(dataObjectDeleteProto, sserr.Common.DataContext.getGuidForMySql(deletedDataObject.DataObjectId)));
            }

            return true;
        }

        private static bool TryCreateUpsertVersions(string username, IEnumerable<IDataObject> updatedDataObjects, List<string> fieldsToCreate, List<string> fieldsToUpdate)
        {
            foreach (var dataObject in updatedDataObjects)
            {
                var episode = dataObject as Episode;

                fieldsToCreate.Add(string.Format(fieldCreateProto, "C691F2EC93BFB5429891DEED0C27A560", sserr.Common.DataContext.getGuidForMySql(dataObject.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "'" + episode.versions + "'"));

                fieldsToCreate.Add(string.Format(fieldCreateProto, "91EE1008193F11EBA41E121E89D0A793", sserr.Common.DataContext.getGuidForMySql(dataObject.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "'" + episode.isCanonical + "'"));
            }

            return true;
        }

        private static bool TryCreateUpsertForDataObjects(string username, IEnumerable<IDataObject> updatedDataObjects, List<string> fieldsToCreate, List<string> fieldsToUpdate)
        {
            foreach (var dataObject in updatedDataObjects)
            {
                if (dataObject.OriginalObject != null)
                {
                    foreach (var kvp in dataObject.CloneToDictionary())
                    {
                        if (dataObject.OriginalObject.TryGetValue(kvp.Key, out string origValue))
                        {
                            if (string.Compare(kvp.Value, origValue, StringComparison.InvariantCultureIgnoreCase) != 0)
                            {
                                var dataObjectType = dataObject.GetType();
                                var prop = dataObjectType.GetProperty(kvp.Key);

                                if (prop != null)
                                {
                                    var fieldTypeIdStr = prop.GetCustomAttributes(true).Where(e => e is FieldTypeAttribute).Select(e => (e as FieldTypeAttribute).FieldTypeId).FirstOrDefault();


                                    //if (Guid.TryParse(fieldTypeIdStr, out Guid fieldTypeId))
                                    if (!string.IsNullOrWhiteSpace(fieldTypeIdStr))
                                    {
                                        if (fieldTypeIdStr == "C691F2EC93BFB5429891DEED0C27A560")
                                        {
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, fieldTypeIdStr, sserr.Common.DataContext.getGuidForMySql(dataObject.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), kvp.Value != null ? "'" + kvp.Value + "'" : "NULL"));
                                        }
                                        else
                                        {
                                            fieldsToUpdate.Add(string.Format(fieldUpdateProto, kvp.Value != null ? "'" + kvp.Value + "'" : "NULL", fieldTypeIdStr, sserr.Common.DataContext.getGuidForMySql(dataObject.DataObjectId)));
                                        }
                                    }
                                }
                            }
                        }
                        else
                        {
                            var dataObjectType = dataObject.GetType();
                            var prop = dataObjectType.GetProperty(kvp.Key);

                            if (prop != null)
                            {
                                var fieldTypeIdStr = prop.GetCustomAttributes(true).Where(e => e is FieldTypeAttribute).Select(e => (e as FieldTypeAttribute).FieldTypeId).FirstOrDefault();

                                //if (Guid.TryParse(fieldTypeIdStr, out Guid fieldTypeId))
                                if (!string.IsNullOrWhiteSpace(fieldTypeIdStr))
                                {
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, fieldTypeIdStr, sserr.Common.DataContext.getGuidForMySql(dataObject.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), kvp.Value != null ? "'" + kvp.Value + "'" : "NULL"));
                                }
                            }
                        }
                    }
                }
            }

            return true;
        }

        public static List<List<T>> Split<T>(List<T> source, int size)
        {
            return source
                .Select((x, i) => new { Index = i, Value = x })
                .GroupBy(x => x.Index / size)
                .Select(x => x.Select(v => v.Value).ToList())
                .ToList();
        }

        public static bool TryEmitFullScript(List<string> dataObjectsToCreate, HashSet<Guid> collectionsToCreate, List<string> fieldsToCreate, List<string> fieldsToUpdate, List<string> deletes, out string fullScript)
        {
            var collectionsSql = "";
            var dataObjectsSql = "";
            var fieldsToCreateSql = "";
            var fieldsToUpdateSql = "";
            var deletesSql = "";

            if (collectionsToCreate.Any())
            {
                collectionsSql += "\n\n" + string.Format(collectionCreateHeader, string.Join(",\n", collectionsToCreate.Select(e => string.Format(collectionCreateProto, sserr.Common.DataContext.getGuidForMySql(e)))));
            }

            if (dataObjectsToCreate.Any())
            {
                var splits = Split<string>(dataObjectsToCreate, 10000);

                foreach (var split in splits)
                {
                    dataObjectsSql += "\n\n" + string.Format(doCreateHeader, string.Join(",\n", split));
                }
            }

            if (fieldsToCreate.Any())
            {
                var splits = Split<string>(fieldsToCreate, 10000);

                foreach (var split in splits)
                {
                    fieldsToCreateSql += "\n\n" + string.Format(fieldCreateHeader, string.Join(",\n", split));
                }
            }

            if (fieldsToUpdate.Any())
            {
                var splits = Split<string>(fieldsToUpdate, 10000);

                foreach (var split in splits)
                {
                    fieldsToUpdateSql += "\n\n" + string.Join("\n", split.Select(e => e + ";"));
                }
            }

            if (deletes.Any())
            {
                var splits = Split<string>(deletes, 10000);

                foreach (var split in splits)
                {
                    deletesSql += "\n\n" + string.Join("\n", split);
                }
            }

            fullScript = string.Format(scriptHeader,
                collectionsSql,
                dataObjectsSql,
                fieldsToCreateSql,
                fieldsToUpdateSql,
                deletesSql);
            return true;
        }
    }
}
