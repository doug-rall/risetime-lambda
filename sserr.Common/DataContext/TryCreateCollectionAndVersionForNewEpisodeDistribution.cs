using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;

namespace sserr.Common
{
    public partial class DataContext
    {
        public bool TryCreateCollectionAndVersionForNewEpisodeDistribution(int distributionType, int platformId, Guid distributorGuid, Guid seriesGuid, int seasonNum, Guid? versionId, string orderId, List<int> languageIds, string username, out string distroIdentity, out Guid distroGuid, out Exception exception)
        {
            distroIdentity = string.Empty;
            distroGuid = Guid.Empty;

            var collectionCreateHeader = "INSERT INTO Collections (`silo`, `id`, `status`) VALUES {0};";
            var collectionCreateProto = "(UNHEX('DFCB1778E31DB547A952C189B4A3A071'), UNHEX('{0}'), 1)";
            var doCreateHeader = "INSERT INTO DataObjects ( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` ) VALUES {0};";
            var doCreateProto = "(UNHEX('{0}'), UNHEX('{1}'), 1, UNHEX('{2}'), UNHEX('DFCB1778E31DB547A952C189B4A3A071'), '{3}', utc_timestamp(), '{3}', utc_timestamp())";
            var fieldCreateHeader = "INSERT INTO Fields ( `FieldTypeid`, `DataObjectid`, `id`, `value` ) VALUES {0};";
            var fieldCreateProto = "( UNHEX('{0}'), UNHEX('{1}'), UNHEX('{2}'), {3} )";

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        int? distributorId = null;
                        int? episodeNumber = null;
                        int? seriesNum = null;
                        Guid? seasonGuid = null;

                        var collectionsToCreate = new List<string>();
                        var doObjectsToCreate = new List<string>();
                        var fieldsToCreate = new List<string>();
                        var fieldsToUpdate = new List<string>();

                        if (!versionId.HasValue)
                        {
                            versionId = Guid.NewGuid();
                        }

                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;

                            var seriesGuidParam = new MySqlParameter("@seriesGuid", MySqlDbType.VarString);
                            seriesGuidParam.Value = seriesGuid;
                            cmd.Parameters.Add(seriesGuidParam);

                            var seasonNumParam = new MySqlParameter("@seasonNum", MySqlDbType.Int32);
                            seasonNumParam.Value = seasonNum;
                            cmd.Parameters.Add(seasonNumParam);

                            var distributorGuidParam = new MySqlParameter("@distributorGuid", MySqlDbType.VarString);
                            distributorGuidParam.Value = getGuidForMySql(distributorGuid);
                            cmd.Parameters.Add(distributorGuidParam);

                            cmd.CommandText = @"
                                           SELECT
	                                            MAX( CAST( fShowNumber.`value` AS UNSIGNED) ) + 1  as `showNumber`,
                                                fDistributor.`value` as `distributorId`
                                            FROM DataObjects dataObjs
                                            LEFT OUTER JOIN `Fields` fSeason ON fSeason.FieldTypeid = UNHEX('742ADEB365019148B0011A5FBB708632') and fSeason.DataObjectid = dataObjs.id
                                            LEFT OUTER JOIN `Fields` fSeries ON fSeries.FieldTypeid = UNHEX('055FAF03F762FD4BA0887CE22AA114FA') and fSeries.DataObjectid = dataObjs.id
                                            LEFT OUTER JOIN `Fields` fShowNumber ON fShowNumber.FieldTypeid = UNHEX('25472CF3ED64B94EA7B16F6CB5098DEB') and fShowNumber.DataObjectid = dataObjs.id
                                            LEFT OUTER JOIN `Fields` fDistributor ON fDistributor.FieldTypeid = UNHEX('50D3106DD24F324183B771652E06C4E4') and fDistributor.DataObjectid = UNHEX(@distributorGuid)
                                            WHERE fSeason.`value` = @seasonNum AND fSeries.`value` = @seriesGuid;
                                        ";

                            using (var result = cmd.ExecuteReader())
                            {
                                if (result.Read())
                                {
                                    episodeNumber = result.GetInt32(0);
                                    distributorId = result.GetInt32(1);
                                }
                            }
                        }

                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;

                            var seriesGuidParam = new MySqlParameter("@seriesGuid", MySqlDbType.VarString);
                            seriesGuidParam.Value = getGuidForMySql(seriesGuid);
                            cmd.Parameters.Add(seriesGuidParam);

                            cmd.CommandText = @"
                                                SELECT
                                                fId.`value`
                                                FROM DataObjects dataObjs
                                                LEFT OUTER JOIN `Fields` fId ON fId.FieldTypeid = UNHEX('862E2ABDCA7911E9BF57129D27A4875A') and fId.DataObjectid = dataObjs.id
                                                WHERE dataObjs.id = UNHEX(@seriesGuid);";

                            using (var result = cmd.ExecuteReader())
                            {
                                if (result.Read())
                                {
                                    seriesNum = result.GetInt32(0);
                                }
                            }
                        }

                        Guid? seasonsCollectionSiloGuid = null;
                        Guid? seasonsCollectionIdGuid = null;

                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;

                            var seriesGuidParam = new MySqlParameter("@seriesGuid", MySqlDbType.VarString);
                            seriesGuidParam.Value = getGuidForMySql(seriesGuid);
                            cmd.Parameters.Add(seriesGuidParam);

                            cmd.CommandText = @"
                                                SELECT
                                                fSeasons.`value`
                                                FROM DataObjects dataObjs
                                                LEFT OUTER JOIN `Fields` fSeasons ON fSeasons.FieldTypeid = UNHEX('AD444BAACA7E11E9BF57129D27A4875A') and fSeasons.DataObjectid = dataObjs.id
                                                WHERE dataObjs.id = UNHEX(@seriesGuid);
                                               ";

                            using (var result = cmd.ExecuteReader())
                            {
                                if (result.Read())
                                {
                                    if (!result.IsDBNull(0))
                                    {
                                        var splits = result.GetStringLoose(0).Split('_');

                                        if (splits.Length == 2 && Guid.TryParse(splits[0], out Guid siloG) && Guid.TryParse(splits[1], out Guid idG))
                                        {
                                            seasonsCollectionSiloGuid = siloG;
                                            seasonsCollectionIdGuid = idG;
                                        }
                                    }
                                }

                            }
                        }

                        if (seasonsCollectionSiloGuid.HasValue && seasonsCollectionIdGuid.HasValue)
                        {
                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.Transaction = transaction;

                                var seasonsCollectionSiloParam = new MySqlParameter("@seasonsCollectionSiloGuid", MySqlDbType.VarString);
                                seasonsCollectionSiloParam.Value = getGuidForMySql(seasonsCollectionSiloGuid.Value);
                                cmd.Parameters.Add(seasonsCollectionSiloParam);

                                var seasonsCollectionIdParam = new MySqlParameter("@seasonsCollectionIdGuid", MySqlDbType.VarString);
                                seasonsCollectionSiloParam.Value = getGuidForMySql(seasonsCollectionIdGuid.Value);
                                cmd.Parameters.Add(seasonsCollectionIdParam);

                                var seasonNumParam = new MySqlParameter("@seasonNum", MySqlDbType.Int32);
                                seasonNumParam.Value = seasonNum;
                                cmd.Parameters.Add(seasonNumParam);

                                cmd.CommandText = @"

                                                SELECT
                                                    LOWER(CONCAT(
		                                            MID(HEX(`id`), 7, 2),
		                                            MID(HEX(`id`), 5, 2),
		                                            MID(HEX(`id`), 3, 2),
		                                            LEFT(HEX(`id`), 2), '-',
		                                            MID(HEX(`id`), 11, 2),
		                                            MID(HEX(`id`), 9, 2), '-',
		                                            MID(HEX(`id`), 15, 2),
		                                            MID(HEX(`id`), 13, 2), '-',
		                                            MID(HEX(`id`), 17, 4), '-',
		                                            RIGHT(HEX(`id`), 12)))
                                                FROM
                                                DataObjects
                                                WHERE Collectionid = UNHEX(@seasonsCollectionIdGuid)
                                                AND Collectionsilo = UNHEX(@seasonsCollectionSiloGuid)
                                                AND id in (
	                                                SELECT `DataObjectId`
	                                                FROM `Fields`
	                                                WHERE `FieldTypeid` = UNHEX('B30D6948CA7E11E9BF57129D27A4875A')
	                                                AND `value` = @seasonNum )

                                        ";

                                using (var result = cmd.ExecuteReader())
                                {
                                    if (result.Read())
                                    {
                                        if (!result.IsDBNull(0) && Guid.TryParse(result.GetStringLoose(0), out Guid seaG))
                                        {
                                            seasonGuid = seaG;
                                        }
                                    }
                                }
                            }
                        }

                        if (episodeNumber.HasValue && seriesNum.HasValue && distributorId.HasValue)
                        {
                            var distroIdFieldTypeIdparam = new MySqlParameter("@id", MySqlDbType.VarString);
                            distroIdFieldTypeIdparam.Value = getGuidForMySql(new Guid("14c891c0-5931-4318-8e97-94840c59226a"));

                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.Transaction = transaction;
                                cmd.Parameters.Add(distroIdFieldTypeIdparam);
                                cmd.CommandText = "UPDATE FieldTypes SET identity = identity + 1 WHERE id = UNHEX( @id )";

                                cmd.ExecuteNonQuery();
                            }

                            var success = false;
                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.Transaction = transaction;
                                cmd.Parameters.Add(distroIdFieldTypeIdparam);
                                cmd.CommandText = "SELECT identity FROM FieldTypes WHERE id = UNHEX( @id )";

                                using (var result = cmd.ExecuteReader())
                                {
                                    if (result.Read())
                                    {
                                        distroIdentity = Convert.ToString(result.GetInt32(0)).PadLeft(8, '0');
                                        success = true;
                                    }
                                }
                            }

                            if (success)
                            {
                                var versionNumber = 1;
                                var languages = "'[" + string.Join(",", languageIds) + "]'";
                                var versionsCollectionId = Guid.NewGuid();
                                collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(versionsCollectionId)));

                                var distributionsCollectionId = Guid.NewGuid();
                                collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(distributionsCollectionId)));

                                distroGuid = Guid.NewGuid();

                                var episodeId = Guid.NewGuid();
                                var episodeNumberString = string.Format("{0:0000}", episodeNumber);
                                var versionSamId = string.Format("{0:000}{1:0000}{2}{3:000}D{4:000}", seriesNum, seasonNum, episodeNumberString, platformId, versionNumber);
                                orderId = string.IsNullOrWhiteSpace(orderId) ? "NULL" : "'" + MySql.Data.MySqlClient.MySqlHelper.EscapeString(orderId) + "'";

                                //version record.
                                doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(versionId.Value), "7533E3690440C243A50F957B13280E5D", getGuidForMySql(versionsCollectionId), username.Replace("'", "''")));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "6791DDBBAFED11EAA41E121E89D0A793", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + versionNumber.ToString() + "'")); //VersionID = auto - increment
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "875B583FB66E56458BD72BFE99E104A2", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'1'")); //fVersionType = 'Episode'
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "B8F057734EC8FE4A863BA984FE1F1D57", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + episodeId.ToString() + "'")); //CollectionID = Collection / CollectionID
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "59F19B82ADD482479B4AD09516ED36F6", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "NULL")); //fOriginalAudioID
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "5C8C283B70E7F84784FA175172D5F9FF", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "NULL")); //fOriginalVideoID
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "262AB8EC5D664F448C2A66ADB1156126", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + distroGuid.ToString() + "'")); //DistributionID = Distribution / DistributionID
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "7A07F5B8C0BBD046BA4E34421AE8B876", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + versionSamId + "'")); //SAMID = Distribution / SAMID
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "44CFE435BD0C6C4291E8DBF548990271", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'3'")); //VersionStatus = “New”
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "95F6B131614CDA4B96E5F9A288780AF3", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "NULL")); //fTechNotes
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "13789E25C11B6D4C9881F0D2F8097B23", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "NULL")); //fRundown
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "C8654165B9B511EAA41E121E89D0A793", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + distributorGuid + "'")); //fDistributor
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "8BEFB308B9B611EAA41E121E89D0A793", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + platformId + "'")); //fPlatform
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "026FC1493B72E6D0C5E3B05C7893C096", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), languages)); //Language = Collection / Language
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "048FB605193F11EBA41E121E89D0A793", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'true'")); //fIgnore
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "35E2FBF71EBC11EBA41E121E89D0A793", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + DateTime.Now.ToString("yyyy-MM-dd H:mm:ss") + "'")); //fSortByDate

                                // distribution record always needs to be created
                                doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(distroGuid), "0DB1A08D3B25F8448A18796C84F6638C", getGuidForMySql(distributionsCollectionId), username.Replace("'", "''")));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "C091C814315918438E9794840C59226A", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + distroIdentity + "'")); //i.DistributionID = auto - increment
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "14987ACDDD25684D90244B622148C14C", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), orderId)); //fInternalOrderID
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "AC44302C7C8317418966BF74694E47D7", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionTitle
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "BD83EDF4BCF6B04180CD42C8B6F2A7E1", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + DateTime.Now.ToShortDateString() + "'")); //ii.OrderDate = CurDate
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "8AC5CE4A6F3CDA46961D193FCEA1B0CB", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionDate
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "44973584A650834EB1468072E7B22C2B", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + distributionType.ToString() + "'")); //iii.DistributionType = “Episode”
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "82C0BC5C2B545C4E842673D13A8D926E", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'1'")); //iv.DistributionStatus = “New Order”
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "3A2788FEBF4DBF42B9C76E9C1D637E1F", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + platformId + "'")); //v.Platform = Season / OriginalUsePlatform
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "1A5F6742FE4B2B4C81BF71E6DA94D9B2", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + distributorGuid + "'")); //vi.Distributor = Season / OriginalDistributor
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "D6B98A6AEC250F4AB2168772F9E2678C", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + seriesGuid.ToString() + "'")); //vii.Series = Season / Series
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "DF575DBB6EEB4147911547F9DAF295AA", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + seasonNum + "'")); //viii.Season = Season / Season
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "D88E5E77459B72479B15296DAFAB7477", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + episodeNumberString + "'")); //ix.EpisodeNumber = Season /
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "F247BB3CD4BA104F93F87039E0FB2858", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fExternalEpisode
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "943424B3FDAA0C43A0CACFEBE199325F", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + versionSamId + "'")); //fSAMID
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "66BAD7F928A0A6488164442009AC2677", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fFirstAirOrPublishDate
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "24242F15B7E8F44E82647F031A9D5B98", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionNotes
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "A4890AC67D72EE75888C965FEFF39D05", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionLegalNotes
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "EE77ED66E87A11EAA41E121E89D0A793", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fEpisodeTitle
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "E9278FD5E87A11EAA41E121E89D0A793", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fNumberOfSegments
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "A893FB16B7E911EAA41E121E89D0A793", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fRuntime
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "C6BDFF9D805411EBAC3D12FB3F6016FB", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fTechNotes
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "D1D217EF805411EBAC3D12FB3F6016FB", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fLanguages
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "ADF099AFF2753F782066B9EE09517D92", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fKeywords
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "869C906242D3984B09CA1A406647B25D", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fSynopsis
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "03338F5320230C98408F5EB4319025DA", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fSummary
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "5CCCE22CF13BBF1F27169732BDC83FA5", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fCollectionNotes

                                //hidden
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "7AD01673D28BC94DB5F2125D032A0672", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionEndDate
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "F75FFCC0DB5011EAA41E121E89D0A793", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fPackage
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "DFFB1E5EF7A311EAA41E121E89D0A793", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fPackageTitle
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "3711D4D9FE9211EAA41E121E89D0A793", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fCompletionDate

                                //episode
                                var language = languageIds.Count > 0 ? "'" + languageIds[0].ToString() + "'" : "NULL";

                                doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(episodeId), "58B0A30750EF1748859904A1BE5F0563", "NULL", username.Replace("'", "''")));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "18210A9C57D31A4D9D07849337B9608B", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'1'")); //CollectionType = Episode
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "139148BD1BA60040A365711F9E2A4CDA", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'" + string.Format("{0:000}{1:0000}{2:0000}", seriesNum, seasonNum, episodeNumber) + "'")); //CollectionType = Episode
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "94351C1B99E40445B6C6B6CC5EF3B334", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fSAMId
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "ABAB78CB65E65E4BADB5F7500D5B6E0A", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fKeywords
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "D254E088DFCBB1BBDEC518B1CF39AE07", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), language)); //Language = Series / Language
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "86364285116ED14EAD8E0012D4DB3412", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fNotes
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "61C0200F4E002B4AB274A75171371BFB", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fNumberOfSegments
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "832E7352FE10744A9ADBAE6C36E88D45", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'9'")); //CollectionStatus = ‘Pre - Production’
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "D4A918B40458734F962670A5894D913B", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'" + platformId.ToString() + "'")); //Platform = OriginalUsePlatform
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "742ADEB365019148B0011A5FBB708632", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'" + seasonNum + "'")); //Season = Season / Season
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "055FAF03F762FD4BA0887CE22AA114FA", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'" + seriesGuid.ToString() + "'")); //Series = Season / Series
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "25472CF3ED64B94EA7B16F6CB5098DEB", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'" + episodeNumberString + "'")); //Episode Number = Season / EpisodeStartNumber( +1 in loop )
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "5B3835AA0D826B4F939F68323B48DBC8", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fSummary
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "1F19E4A24AC6084485F2545B518450B0", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fSynopsis
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "D30D5CAADBA5D7438445576DFAF84D28", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fTheme
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "5897CD1A4B6E994185F5CC578F6AA700", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'" + string.Format("Untitled Episode #{0}", episodeNumberString) + "'")); //Title = “Untitled Episode #” + Season/EpisodeStartNumber (+1 in loop)
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "4BCB2729150D5F47B6C7E44E2FCB8D45", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fTotalElapsedTime
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "C691F2EC93BFB5429891DEED0C27A560", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'7817cbdf-1de3-47b5-a952-c189b4a3a071_" + versionsCollectionId.ToString("D") + "'")); //fVersions
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "DFC2C96FD4B97F49B1864692618D462B", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'7817cbdf-1de3-47b5-a952-c189b4a3a071_" + distributionsCollectionId.ToString("D") + "'")); //fDistributions
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "91EE1008193F11EBA41E121E89D0A793", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'true'")); //fIgnore
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "1E72DB29F4038F4CE3AD3A461BD132D6", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fVideoId

                                using (var cmd = conn.CreateCommand())
                                {
                                    cmd.CommandText = string.Format(collectionCreateHeader, string.Join(",\n", collectionsToCreate)) +
                                                      string.Format(doCreateHeader, string.Join(",\n", doObjectsToCreate)) +
                                                      string.Format(fieldCreateHeader, string.Join(",\n", fieldsToCreate)) +
                                                      string.Join("\n", fieldsToUpdate);

                                    cmd.ExecuteNonQuery();
                                }

                                exception = null;
                                transaction.Commit();
                                return true;
                            }
                            else
                            {
                                throw new Exception("Unable to set distribution identity");
                            }
                        }
                        else
                        {
                            throw new Exception(string.Format("Unable to find necessary values episodeNumber={0}, seriesNum={1}, seasonGuid={2}, distributorId={3}", episodeNumber, seriesNum, seasonGuid, distributorId));
                        }
                    }
                    catch (Exception ex)
                    {
                        exception = ex;
                        transaction.Rollback();
                        return false;
                    }
                }
            }
        }
    }
}