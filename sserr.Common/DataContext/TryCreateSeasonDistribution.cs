using DocumentFormat.OpenXml.Bibliography;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public class EpisodeForSeasonDistribution
        {
            public Guid Id { get; set; }
            public Guid VersionCollectionId { get; set; }
            public Guid? DistributionCollectionId { get; set; }
            public int Number { get; set; }
            public int SeriesNumber { get; set; }
            public int DistributorNumber { get; set; }
            public string Languages { get; set; }
            public string VersionSamId { get; set; }
            public Guid? VersionRundownCollectionId { set; get; }
            public int VersionNo { get; set; }
            public int EpisodeType { get; set; }
        }

        public bool TryCreateSeasonDistribution(bool copyVersion, string[] version, int platform, Guid distributor, Guid series, int season, string orderId, List<int> languageIds, string techNotes, string username, out List<string> idRange, out Exception exception)
        {
            Amazon.Lambda.Core.LambdaLogger.Log("Enter TryCreateSeasonDistribution|" + DateTime.Now.ToString());

            idRange = new List<string>();
            orderId = string.IsNullOrWhiteSpace(orderId) ? "NULL" : "'" + MySql.Data.MySqlClient.MySqlHelper.EscapeString(orderId) + "'";

            var collectionCreateHeader = "INSERT INTO Collections (`silo`, `id`, `status`) VALUES {0};";
            var collectionCreateProto = "(UNHEX('DFCB1778E31DB547A952C189B4A3A071'), UNHEX('{0}'), 1)";
            var doCreateHeader = "INSERT INTO DataObjects ( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` ) VALUES {0};";
            var doCreateProto = "(UNHEX('{0}'), UNHEX('{1}'), 1, UNHEX('{2}'), UNHEX('DFCB1778E31DB547A952C189B4A3A071'), '{3}', '{4}', '{3}', '{4}')";
            var fieldCreateHeader = "INSERT INTO Fields ( `FieldTypeid`, `DataObjectid`, `id`, `value` ) VALUES {0};";
            var fieldCreateProto = "( UNHEX('{0}'), UNHEX('{1}'), UNHEX('{2}'), {3} )";
            var fieldUpdateProto = "UPDATE Fields SET `value` = '{0}' WHERE FieldTypeid = UNHEX('{1}') AND DataObjectid = UNHEX('{2}');";
            var doUpdateProto = "UPDATE DataObjects SET `Modified` = '{0}', `ModifiedBy` = '{1}' WHERE id = UNHEX('{2}');";

            try
            {
                var versionPlatformId = version[0];
                var versionDistributorGuid = version[2];

                if (!string.IsNullOrWhiteSpace(versionPlatformId) && !string.IsNullOrWhiteSpace(versionDistributorGuid))
                {
                    using (var conn = CreateConnection())
                    {
                        conn.Open();

                        using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                        {
                            var episodes = new List<EpisodeForSeasonDistribution>();

                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.Transaction = transaction;

                                var seriesParam = new MySqlParameter("@series", MySqlDbType.String);
                                seriesParam.Value = series;
                                cmd.Parameters.Add(seriesParam);

                                var seasonParam = new MySqlParameter("@season", MySqlDbType.String);
                                seasonParam.Value = season.ToString();
                                cmd.Parameters.Add(seasonParam);

                                cmd.CommandText = string.Format(@"

                                    SELECT `fSeries`.`DataObjectid` AS `id`,
	                                       `fShowNumber`.`value` AS `showNumber`,
		                                    RIGHT(`fVersion`.`value`, 36) AS `VersionCollectionid`,
		                                    RIGHT(`fDistribution`.`value`, 36) AS `DistributionCollectionid`,
                                            `fCollectionType`.`value` AS `collectionType`
                                    FROM Fields `fSeries`
                                    INNER JOIN Fields `fSeason` ON `fSeries`.DataObjectid = `fSeason`.DataObjectid 
	                                    AND `fSeason`.FieldTypeid = UNHEX('742ADEB365019148B0011A5FBB708632')
                                    INNER JOIN Fields `fVersion` ON `fSeries`.DataObjectid = `fVersion`.DataObjectid 
	                                    AND `fVersion`.FieldTypeid = UNHEX('C691F2EC93BFB5429891DEED0C27A560')
                                    INNER JOIN Fields `fDistribution` ON `fSeries`.DataObjectid = `fDistribution`.DataObjectid 
	                                    AND `fDistribution`.FieldTypeid = UNHEX('DFC2C96FD4B97F49B1864692618D462B')
                                    INNER JOIN Fields `fShowNumber` ON `fSeries`.DataObjectid = `fShowNumber`.DataObjectid 
	                                    AND `fShowNumber`.FieldTypeid = UNHEX('25472CF3ED64B94EA7B16F6CB5098DEB')
                                    INNER JOIN Fields `fIgnore` ON `fSeries`.DataObjectid = `fIgnore`.DataObjectid 
	                                    AND `fIgnore`.FieldTypeid = UNHEX('91EE1008193F11EBA41E121E89D0A793')
                                    INNER JOIN Fields `fCollectionType` ON `fSeries`.DataObjectid = `fCollectionType`.DataObjectid 
                                        AND `fCollectionType`.FieldTypeid = UNHEX('18210A9C57D31A4D9D07849337B9608B')
                                    WHERE `fSeries`.FieldTypeid = UNHEX('055FAF03F762FD4BA0887CE22AA114FA') AND `fSeries`.`value` = @series
	                                    AND `fSeason`.`value` = @season AND `fIgnore`.`value` = 'true';

                                ");

                                Amazon.Lambda.Core.LambdaLogger.Log("TryCreateSeasonDistribution Execute Episode Compilation|" + DateTime.Now.ToString());

                                using (var result = cmd.ExecuteReader())
                                {
                                    while (result.Read())
                                    {
                                        if (!result.IsDBNull(0) && !result.IsDBNull(1) && !result.IsDBNull(2) && Guid.TryParse(result.GetStringLoose(2), out Guid guid) && !result.IsDBNull(4))
                                        {
                                            var episode = new EpisodeForSeasonDistribution()
                                            {
                                                Id = result.GetGuid(0),
                                                Number = result.GetInt32(1),
                                                VersionCollectionId = guid,
                                                EpisodeType = result.GetInt32(4)

                                            };

                                            if (!result.IsDBNull(3) && Guid.TryParse(result.GetStringLoose(3), out Guid g))
                                            {
                                                episode.DistributionCollectionId = g;
                                            }

                                            episodes.Add(episode);
                                        }
                                        else
                                        {
                                            exception = new Exception("Unable to determine episode or version data");

                                            transaction.Rollback();
                                            return false;
                                        }
                                    }
                                }

                                Amazon.Lambda.Core.LambdaLogger.Log("TryCreateSeasonDistribution Episode Compilation Executed|" + DateTime.Now.ToString());
                            }

                            if (episodes.Count > 0)
                            {
                                episodes = episodes.OrderBy(e => e.Number).ToList();

                                using (var cmd = conn.CreateCommand())
                                {
                                    cmd.Transaction = transaction;

                                    var seriesGuidparam = new MySqlParameter("@seriesGuid", MySqlDbType.VarString);
                                    seriesGuidparam.Value = getGuidForMySql(series);
                                    cmd.Parameters.Add(seriesGuidparam);

                                    var platformParam = new MySqlParameter("@platform", MySqlDbType.String);
                                    platformParam.Value = versionPlatformId;
                                    cmd.Parameters.Add(platformParam);

                                    var distributorParam = new MySqlParameter("@distributor", MySqlDbType.String);
                                    distributorParam.Value = versionDistributorGuid;
                                    cmd.Parameters.Add(distributorParam);

                                    var distributorGuidparam = new MySqlParameter("@distributorGuid", MySqlDbType.VarString);
                                    distributorGuidparam.Value = getGuidForMySql(new Guid(versionDistributorGuid));
                                    cmd.Parameters.Add(distributorGuidparam);

                                    cmd.CommandText = string.Format(@"

                                            SELECT    `fCollection`.`value` AS `episodeId`,
		                                              `fSeriesNo`.`value`,
		                                              `fDistributorNo`.`value`,
		                                              `fVersionSamId`.`value`,
		                                              `fVersionLanguages`.`value`,
		                                               RIGHT(`fVersionRundown`.`value`, 36) AS `rundownCollectionid`,
                                                       `fVersionNo`.`value`
                                            FROM DataObjects d 
                                            INNER JOIN Fields `fVersionPlatform` ON `fVersionPlatform`.DataObjectid = d.id 
	                                            AND `fVersionPlatform`.FieldTypeid = UNHEX('8BEFB308B9B611EAA41E121E89D0A793')
	                                            AND `fVersionPlatform`.`value` = @platform
                                            INNER JOIN Fields `fVersionDistributor` ON `fVersionDistributor`.DataObjectid = d.id 
	                                            AND `fVersionDistributor`.FieldTypeid = UNHEX('C8654165B9B511EAA41E121E89D0A793')
	                                            AND `fVersionDistributor`.`value` = @distributor
                                            INNER JOIN Fields `fCollection` ON `fCollection`.DataObjectid = d.id AND `fCollection`.FieldTypeid = UNHEX('B8F057734EC8FE4A863BA984FE1F1D57')
                                            INNER JOIN Fields `fVersionRundown` ON `fVersionRundown`.DataObjectid = d.id AND `fVersionRundown`.FieldTypeid = UNHEX('13789E25C11B6D4C9881F0D2F8097B23')
                                            INNER JOIN Fields `fVersionLanguages` ON `fVersionLanguages`.DataObjectid = d.id AND `fVersionLanguages`.FieldTypeid = UNHEX('026FC1493B72E6D0C5E3B05C7893C096')
                                            INNER JOIN Fields `fIgnore` ON `fIgnore`.DataObjectid = d.id 
	                                            AND `fIgnore`.FieldTypeid = UNHEX('048FB605193F11EBA41E121E89D0A793')
	                                            AND `fIgnore`.`value` = 'true'
                                            INNER JOIN Fields `fSeriesNo` ON `fSeriesNo`.FieldTypeid = UNHEX('862E2ABDCA7911E9BF57129D27A4875A') 
	                                            AND `fSeriesNo`.DataObjectid = UNHEX(@seriesGuid)
                                            INNER JOIN Fields `fDistributorNo` ON `fDistributorNo`.FieldTypeid = UNHEX('50D3106DD24F324183B771652E06C4E4') 
	                                            AND `fDistributorNo`.DataObjectid = UNHEX(@distributorGuid)
                                            INNER JOIN Fields `fVersionSamId` ON `fVersionSamId`.DataObjectid = d.id AND `fVersionSamId`.FieldTypeid = UNHEX('7A07F5B8C0BBD046BA4E34421AE8B876')
                                            INNER JOIN Fields `fVersionNo` ON `fVersionNo`.DataObjectid = d.id AND `fVersionNo`.FieldTypeid = UNHEX('6791DDBBAFED11EAA41E121E89D0A793')
                                            WHERE d.`status` = 1 AND d.Collectionid IN ({0});

                                    ", string.Join(',', episodes.Select(e => DataContext.ConvertGuidForMySql(e.VersionCollectionId))));

                                    Amazon.Lambda.Core.LambdaLogger.Log("TryCreateSeasonDistribution Execute Version Compilation|" + DateTime.Now.ToString());

                                    using (var result = cmd.ExecuteReader())
                                    {
                                        while (result.Read())
                                        {
                                            if (!result.IsDBNull(0) && Guid.TryParse(result.GetStringLoose(0), out Guid guid))
                                            {
                                                var episode = episodes.FirstOrDefault(e => e.Id == guid);

                                                if (episode != null)
                                                {
                                                    if (!result.IsDBNull(1) && !result.IsDBNull(2) && !result.IsDBNull(3) && !result.IsDBNull(6))
                                                    {
                                                        var samId = result.GetStringLoose(3);
                                                        var versionNo = result.GetInt32(6);

                                                        if (string.IsNullOrWhiteSpace(episode.VersionSamId))
                                                        {
                                                            episode.SeriesNumber = result.GetInt32(1);
                                                            episode.DistributorNumber = result.GetInt32(2);
                                                            episode.VersionSamId = samId;
                                                            episode.Languages = null;
                                                            episode.VersionNo = versionNo;

                                                            if (!result.IsDBNull(5) && Guid.TryParse(result.GetStringLoose(5), out Guid g))
                                                            {
                                                                episode.VersionRundownCollectionId = g;
                                                            }
                                                        }
                                                        else if (versionNo < episode.VersionNo)
                                                        {
                                                            episode.VersionSamId = samId;
                                                            episode.VersionNo = versionNo;
                                                        }
                                                    }
                                                    else
                                                    {
                                                        exception = new Exception("Unable to determine distributor number, SAM ID, or series number");

                                                        transaction.Rollback();
                                                        return false;
                                                    }
                                                }
                                                else
                                                {
                                                    exception = new Exception("Unable to find episode from version data");

                                                    transaction.Rollback();
                                                    return false;
                                                }
                                            }
                                            else
                                            {
                                                exception = new Exception("Unable to determine episode from version data");

                                                transaction.Rollback();
                                                return false;
                                            }
                                        }
                                    }

                                    Amazon.Lambda.Core.LambdaLogger.Log("TryCreateSeasonDistribution Episode Compilation Executed|" + DateTime.Now.ToString());
                                }

                                var collectionsToCreate = new List<string>();
                                var doObjectsToCreate = new List<string>();
                                var fieldsToCreate = new List<string>();
                                var fieldsToUpdate = new List<string>();
                                var doObjectsToUpdate = new List<string>();

                                var rundownList = new List<Tuple<Guid, Guid, string, string, Guid>>();

                                if (copyVersion)
                                {
                                    var ids = episodes.Where(e => e.VersionRundownCollectionId.HasValue).Select(e => e.VersionRundownCollectionId).Distinct();

                                    if (ids.Count() > 0)
                                    {
                                        var idsJoined = string.Join(',', ids.Select(id => DataContext.ConvertGuidForMySql(id.Value)));

                                        using (var cmd = conn.CreateCommand())
                                        {
                                            cmd.Transaction = transaction;
                                            cmd.CommandText = string.Format(@"

	                                        SELECT 
	                                            d.Collectionsilo,
                                                d.Collectionid,
	                                            (SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('BCDF57700CCC5941969D7F7F023E3277') AND DataObjectid = d.id) AS `sequence`,
	                                            (SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('BED83305EE31CB4C937CA2EC668FD4C5') AND DataObjectid = d.id) AS `elapsedTime`,
	                                            (SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('FCF38A5D8F24DE45999F4B696ED146A6') AND DataObjectid = d.id) AS `segmentGuid`
                                            FROM DataObjects d
                                            WHERE d.`status` = 1 
                                                AND d.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071')
                                                AND d.Collectionid IN ({0}); 

                                        ", idsJoined);

                                            using (var result = cmd.ExecuteReader())
                                            {
                                                while (result.Read())
                                                {
                                                    var rundownCollectionSilo = result.GetGuid(0);
                                                    var rundownCollectionId = result.GetGuid(1);
                                                    var sequence = result.IsDBNull(2) ? null : result.GetStringLoose(2);
                                                    var elapsedTime = result.IsDBNull(3) ? null : result.GetStringLoose(3);
                                                    var segmentGuid = new Guid(result.GetStringLoose(4));

                                                    rundownList.Add(new Tuple<Guid, Guid, string, string, Guid>(rundownCollectionSilo, rundownCollectionId, sequence, elapsedTime, segmentGuid));
                                                }
                                            }
                                        }
                                    }
                                }

                                int secondsToAdd = 1;

                                Amazon.Lambda.Core.LambdaLogger.Log("TryCreateSeasonDistribution Execute Clone Logic|" + DateTime.Now.ToString());

                                for (var i = 0; i < episodes.Count(); i++)
                                {
                                    var episode = episodes[i];

                                    int versionIdentity = 0;
                                    string distroIdentity = string.Empty;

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

                                    var versionCollectionIdparam = new MySqlParameter("@collectionid", MySqlDbType.VarString);
                                    versionCollectionIdparam.Value = getGuidForMySql(episode.VersionCollectionId);

                                    using (var cmd = conn.CreateCommand())
                                    {
                                        cmd.Transaction = transaction;

                                        cmd.Parameters.Add(distroIdFieldTypeIdparam);
                                        cmd.Parameters.Add(versionCollectionIdparam);

                                        cmd.CommandText = @"

                                                SELECT 
	                                                identity AS `distributor-number`,
                                                    (
		                                                SELECT MAX(CAST(f.`value` AS UNSIGNED)) + 1
		                                                FROM Fields f
		                                                INNER JOIN DataObjects d ON f.DataObjectid = d.id
		                                                WHERE f.FieldTypeid = UNHEX('6791DDBBAFED11EAA41E121E89D0A793')
			                                                AND d.Collectionid = UNHEX( @collectionid ) AND d.Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071')
                                                    ) AS `version-number`
                                                FROM FieldTypes 
                                                WHERE id = UNHEX( @id );

                                        ";

                                        using (var result = cmd.ExecuteReader())
                                        {
                                            if (result.Read())
                                            {
                                                if (!result.IsDBNull(0) && !result.IsDBNull(1))
                                                {
                                                    distroIdentity = Convert.ToString(result.GetInt32(0)).PadLeft(8, '0');
                                                    versionIdentity = result.GetInt32(1);
                                                    success = true;
                                                }
                                            }
                                        }
                                    }

                                    if (success)
                                    {
                                        string samId = episode.VersionSamId;
                                        var distroGuid = Guid.NewGuid();
                                        var versionGuid = Guid.NewGuid();

                                        var episodeNumber = string.Format("{0:0000}", episode.Number);

                                        if (copyVersion)
                                        {
                                            samId = string.Format("{0:000}{1:0000}{2}{3:000}D{4:000}", episode.SeriesNumber, season, episodeNumber, Convert.ToInt32(platform), versionIdentity);

                                            // version
                                            doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(versionGuid), "7533E3690440C243A50F957B13280E5D", getGuidForMySql(episode.VersionCollectionId), username.Replace("'", "''"), DateTime.Now.AddSeconds(secondsToAdd).ToString("yyyy-MM-dd H:mm:ss")));
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "6791DDBBAFED11EAA41E121E89D0A793", getGuidForMySql(versionGuid), getGuidForMySql(Guid.NewGuid()), "'" + versionIdentity.ToString() + "'")); //VersionID = auto - increment
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "875B583FB66E56458BD72BFE99E104A2", getGuidForMySql(versionGuid), getGuidForMySql(Guid.NewGuid()), "'1'")); //fVersionType = 'Episode'
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "B8F057734EC8FE4A863BA984FE1F1D57", getGuidForMySql(versionGuid), getGuidForMySql(Guid.NewGuid()), "'" + episode.Id.ToString() + "'")); //CollectionID = Collection / CollectionID( from b)
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "59F19B82ADD482479B4AD09516ED36F6", getGuidForMySql(versionGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fOriginalAudioID
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "5C8C283B70E7F84784FA175172D5F9FF", getGuidForMySql(versionGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fOriginalVideoID
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "262AB8EC5D664F448C2A66ADB1156126", getGuidForMySql(versionGuid), getGuidForMySql(Guid.NewGuid()), "'" + distroGuid.ToString() + "'")); //DistributionID = Distribution / DistributionID
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "7A07F5B8C0BBD046BA4E34421AE8B876", getGuidForMySql(versionGuid), getGuidForMySql(Guid.NewGuid()), "'" + samId + "'")); //SAMID = Distribution / SAMID
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "44CFE435BD0C6C4291E8DBF548990271", getGuidForMySql(versionGuid), getGuidForMySql(Guid.NewGuid()), "'1'")); //VersionStatus = “New”
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "95F6B131614CDA4B96E5F9A288780AF3", getGuidForMySql(versionGuid), getGuidForMySql(Guid.NewGuid()), "'" + techNotes + "'")); //fTechNotes
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "C8654165B9B511EAA41E121E89D0A793", getGuidForMySql(versionGuid), getGuidForMySql(Guid.NewGuid()), "'" + distributor.ToString() + "'")); //fDistributor
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "8BEFB308B9B611EAA41E121E89D0A793", getGuidForMySql(versionGuid), getGuidForMySql(Guid.NewGuid()), "'" + platform.ToString() + "'")); //fPlatform
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "026FC1493B72E6D0C5E3B05C7893C096", getGuidForMySql(versionGuid), getGuidForMySql(Guid.NewGuid()), "'[" + string.Join(",", languageIds) + "]'")); //Language = Collection / Language
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "048FB605193F11EBA41E121E89D0A793", getGuidForMySql(versionGuid), getGuidForMySql(Guid.NewGuid()), "'true'")); //fIgnore
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "35E2FBF71EBC11EBA41E121E89D0A793", getGuidForMySql(versionGuid), getGuidForMySql(Guid.NewGuid()), "'" + DateTime.Now.ToString("yyyy-MM-dd H:mm:ss") + "'")); //fSortByDate

                                            var rundowns = rundownList.Where(r => episode.VersionRundownCollectionId.HasValue && r.Item2 == episode.VersionRundownCollectionId.Value);

                                            if (rundowns.Count() > 0)
                                            {
                                                var rundownCollectionId = Guid.NewGuid();

                                                collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(rundownCollectionId)));

                                                foreach (var rundown in rundowns)
                                                {
                                                    var rundownId = Guid.NewGuid();

                                                    doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(rundownId), "D84E44D8DCBC484FA664BD513030E323", getGuidForMySql(rundownCollectionId), username.Replace("'", "''"), DateTime.Now.AddSeconds(secondsToAdd).ToString("yyyy-MM-dd H:mm:ss")));
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "CE82DAFE3D83154490B7A3E558C39663", getGuidForMySql(rundownId), getGuidForMySql(Guid.NewGuid()), "NULL")); //id
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "EC0D6AA393A2524B82E98B4F70E25020", getGuidForMySql(rundownId), getGuidForMySql(Guid.NewGuid()), "NULL")); //lastModified
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "BCDF57700CCC5941969D7F7F023E3277", getGuidForMySql(rundownId), getGuidForMySql(Guid.NewGuid()), "'" + rundown.Item3 + "'")); //sequence
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "BED83305EE31CB4C937CA2EC668FD4C5", getGuidForMySql(rundownId), getGuidForMySql(Guid.NewGuid()), "'" + rundown.Item4 + "'")); //elapsedTime
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "FCF38A5D8F24DE45999F4B696ED146A6", getGuidForMySql(rundownId), getGuidForMySql(Guid.NewGuid()), "'" + rundown.Item5.ToString() + "'")); //segmentGuid
                                                }

                                                // update version rundown field with silo_id value
                                                fieldsToCreate.Add(string.Format(fieldCreateProto, "13789E25C11B6D4C9881F0D2F8097B23", getGuidForMySql(versionGuid), getGuidForMySql(Guid.NewGuid()), "'7817cbdf-1de3-47b5-a952-c189b4a3a071_" + rundownCollectionId.ToString() + "'")); //fRundown
                                            }
                                            else
                                            {
                                                fieldsToCreate.Add(string.Format(fieldCreateProto, "13789E25C11B6D4C9881F0D2F8097B23", getGuidForMySql(versionGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fRundown
                                            }
                                        }

                                        if (!episode.DistributionCollectionId.HasValue)
                                        {
                                            episode.DistributionCollectionId = Guid.NewGuid();

                                            collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(episode.DistributionCollectionId.Value)));
                                            fieldsToUpdate.Add(string.Format(fieldUpdateProto, "7817cbdf-1de3-47b5-a952-c189b4a3a071_" + episode.DistributionCollectionId.Value.ToString(), "DFC2C96FD4B97F49B1864692618D462B", getGuidForMySql(episode.Id)));
                                        }

                                        // distribution 
                                        doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(distroGuid), "0DB1A08D3B25F8448A18796C84F6638C", getGuidForMySql(episode.DistributionCollectionId.Value), username.Replace("'", "''"), DateTime.Now.AddSeconds(secondsToAdd).ToString("yyyy-MM-dd H:mm:ss")));
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "C091C814315918438E9794840C59226A", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + distroIdentity + "'")); //i.DistributionID = auto - increment
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "14987ACDDD25684D90244B622148C14C", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), orderId)); //fInternalOrderID
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "AC44302C7C8317418966BF74694E47D7", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionTitle
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "BD83EDF4BCF6B04180CD42C8B6F2A7E1", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + DateTime.Now.ToShortDateString() + "'")); //ii.OrderDate = CurDate
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "8AC5CE4A6F3CDA46961D193FCEA1B0CB", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionDate
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "44973584A650834EB1468072E7B22C2B", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + episode.EpisodeType.ToString() + "'")); //iii.DistributionType = “Season”
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "82C0BC5C2B545C4E842673D13A8D926E", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'2'")); //iv.DistributionStatus = “Order In Process”
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "3A2788FEBF4DBF42B9C76E9C1D637E1F", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + platform.ToString() + "'")); //v.Platform = Season / OriginalUsePlatform
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "1A5F6742FE4B2B4C81BF71E6DA94D9B2", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + distributor.ToString() + "'")); //vi.Distributor = Season / OriginalDistributor
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "D6B98A6AEC250F4AB2168772F9E2678C", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + series.ToString() + "'")); //vii.Series = Season / Series
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "DF575DBB6EEB4147911547F9DAF295AA", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + season.ToString() + "'")); //viii.Season = Season / Season
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "D88E5E77459B72479B15296DAFAB7477", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + episodeNumber + "'")); //ix.EpisodeNumber = Season /
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "F247BB3CD4BA104F93F87039E0FB2858", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fExternalEpisode
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "943424B3FDAA0C43A0CACFEBE199325F", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + samId + "'")); //fSAMID
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "66BAD7F928A0A6488164442009AC2677", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fFirstAirOrPublishDate
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "24242F15B7E8F44E82647F031A9D5B98", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionNotes
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "A4890AC67D72EE75888C965FEFF39D05", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionLegalNotes
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "EE77ED66E87A11EAA41E121E89D0A793", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fEpisodeTitle
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "E9278FD5E87A11EAA41E121E89D0A793", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fNumberOfSegments
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "A893FB16B7E911EAA41E121E89D0A793", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fRuntime
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "7AD01673D28BC94DB5F2125D032A0672", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionEndDate
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "F75FFCC0DB5011EAA41E121E89D0A793", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fPackage
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "DFFB1E5EF7A311EAA41E121E89D0A793", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fPackageTitle
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "3711D4D9FE9211EAA41E121E89D0A793", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fCompletionDate
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "C6BDFF9D805411EBAC3D12FB3F6016FB", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fTechNotes
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "D1D217EF805411EBAC3D12FB3F6016FB", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fLanguages
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "ADF099AFF2753F782066B9EE09517D92", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fKeywords
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "869C906242D3984B09CA1A406647B25D", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fSynopsis
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "03338F5320230C98408F5EB4319025DA", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fSummary
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "5CCCE22CF13BBF1F27169732BDC83FA5", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fCollectionNotes

                                        // update episode last modified
                                        doObjectsToUpdate.Add(string.Format(doUpdateProto, DateTime.Now.AddSeconds(secondsToAdd).ToString("yyyy-MM-dd H:mm:ss"), username.Replace("'", "''"), getGuidForMySql(episode.Id)));

                                        if (i == 0)
                                        {
                                            idRange.Add(distroIdentity);
                                        }
                                        else if (i == episodes.Count() - 1)
                                        {
                                            idRange.Add(distroIdentity);
                                        }
                                    }
                                    else
                                    {
                                        exception = new Exception("Unable to determine distribution or version number");

                                        transaction.Rollback();
                                        return false;
                                    }

                                    secondsToAdd++;
                                }

                                Amazon.Lambda.Core.LambdaLogger.Log("TryCreateSeasonDistribution Clone Logic Executed|" + DateTime.Now.ToString());

                                using (var cmd = conn.CreateCommand())
                                {
                                    cmd.Transaction = transaction;
                                    cmd.CommandText = (collectionsToCreate.Count > 0 ? string.Format(collectionCreateHeader, string.Join(",\n", collectionsToCreate)) : "") +
                                                      string.Format(doCreateHeader, string.Join(",\n", doObjectsToCreate)) +
                                                      string.Format(fieldCreateHeader, string.Join(",\n", fieldsToCreate)) +
                                                      string.Join("\n", fieldsToUpdate) +
                                                      string.Join("\n", doObjectsToUpdate);

                                    cmd.ExecuteNonQuery();

                                    Amazon.Lambda.Core.LambdaLogger.Log("TryCreateSeasonDistribution Inserts Executed|" + DateTime.Now.ToString());
                                }

                                exception = null;

                                transaction.Commit();
                                return true;
                            }
                            else
                            {
                                exception = new Exception("Unable to find episode information");

                                transaction.Rollback();
                                return false;
                            }
                        }
                    }
                }
                else
                {
                    throw new Exception("No version information found");
                }
            }
            catch (Exception ex)
            {
                exception = ex;

                return false;
            }
        }
    }
}
