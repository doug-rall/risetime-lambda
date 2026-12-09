using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public class SeasonVersion
        {
            public Guid Id { get; set; }
            public Guid CollectionSilo { get; set; }
            public Guid CollectionId { get; set; }
            public string PlatformId { get; set; }
            public string Platform { get; set; }
            public string DistributorGuid { get; set; }
            public string Distributor { get; set; }
            public string SortByDate { get; set; }
        }

        public IEnumerable<IEnumerable<string>> FindSeasonVersions(string series, int season)
        {
            var list = new List<List<string>>();

            using (var conn = CreateConnection())
            {
                conn.Open();

                var episodes = new List<Tuple<Guid, Guid, Guid>>();

                using (var cmd = conn.CreateCommand())
                {
                    var seriesParam = new MySqlParameter("@series", MySqlDbType.String);
                    seriesParam.Value = series;
                    cmd.Parameters.Add(seriesParam);

                    var seasonParam = new MySqlParameter("@season", MySqlDbType.String);
                    seasonParam.Value = season.ToString();
                    cmd.Parameters.Add(seasonParam);

                    cmd.CommandText = string.Format(@"

                                        SELECT d.id,
	                                           `episodes`.`VersionCollectionsilo`,
	                                           `episodes`.`VersionCollectionid`
                                        FROM DataObjects d 
                                        INNER JOIN (
	                                        SELECT `fSeries`.DataObjectid,
		                                           `fIgnore`.`value` AS `ignore`,
                                                   CASE 
				                                        WHEN NULLIF(`fVersion`.`value`, ' ') IS NULL THEN NULL
                                                        ELSE UNHEX(CONCAT(
				                                          SUBSTRING(REPLACE(LEFT(`fVersion`.`value`, 36), '-', ''), 7, 2),
				                                          SUBSTRING(REPLACE(LEFT(`fVersion`.`value`, 36), '-', ''), 5, 2),
				                                          SUBSTRING(REPLACE(LEFT(`fVersion`.`value`, 36), '-', ''), 3, 2),
				                                          SUBSTRING(REPLACE(LEFT(`fVersion`.`value`, 36), '-', ''), 1, 2),
				                                          SUBSTRING(REPLACE(LEFT(`fVersion`.`value`, 36), '-', ''), 11, 2),
				                                          SUBSTRING(REPLACE(LEFT(`fVersion`.`value`, 36), '-', ''), 9, 2),
				                                          SUBSTRING(REPLACE(LEFT(`fVersion`.`value`, 36), '-', ''), 15, 2),
				                                          SUBSTRING(REPLACE(LEFT(`fVersion`.`value`, 36), '-', ''), 13, 2),
				                                          SUBSTRING(REPLACE(LEFT(`fVersion`.`value`, 36), '-', ''), 17, 17)
			                                            )) 
		                                           END AS `VersionCollectionsilo`,
                                                   CASE 
				                                        WHEN NULLIF(`fVersion`.`value`, ' ') IS NULL THEN NULL
                                                        ELSE UNHEX(CONCAT(
				                                          SUBSTRING(REPLACE(RIGHT(`fVersion`.`value`, 36), '-', ''), 7, 2),
				                                          SUBSTRING(REPLACE(RIGHT(`fVersion`.`value`, 36), '-', ''), 5, 2),
				                                          SUBSTRING(REPLACE(RIGHT(`fVersion`.`value`, 36), '-', ''), 3, 2),
				                                          SUBSTRING(REPLACE(RIGHT(`fVersion`.`value`, 36), '-', ''), 1, 2),
				                                          SUBSTRING(REPLACE(RIGHT(`fVersion`.`value`, 36), '-', ''), 11, 2),
				                                          SUBSTRING(REPLACE(RIGHT(`fVersion`.`value`, 36), '-', ''), 9, 2),
				                                          SUBSTRING(REPLACE(RIGHT(`fVersion`.`value`, 36), '-', ''), 15, 2),
				                                          SUBSTRING(REPLACE(RIGHT(`fVersion`.`value`, 36), '-', ''), 13, 2),
				                                          SUBSTRING(REPLACE(RIGHT(`fVersion`.`value`, 36), '-', ''), 17, 17)
			                                            )) 
			                                        END AS `VersionCollectionid`
	                                        FROM Fields `fSeries`
	                                        LEFT OUTER JOIN Fields `fSeason` ON `fSeries`.DataObjectid = `fSeason`.DataObjectid 
		                                        AND `fSeason`.FieldTypeid = UNHEX('742ADEB365019148B0011A5FBB708632')
	                                        LEFT OUTER JOIN Fields `fVersion` ON `fSeries`.DataObjectid = `fVersion`.DataObjectid 
		                                        AND `fVersion`.FieldTypeid = UNHEX('C691F2EC93BFB5429891DEED0C27A560')
	                                        LEFT OUTER JOIN Fields `fIgnore` ON `fSeries`.DataObjectid = `fIgnore`.DataObjectid 
		                                        AND `fIgnore`.FieldTypeid = UNHEX('91EE1008193F11EBA41E121E89D0A793')
	                                        WHERE `fSeries`.FieldTypeid = UNHEX('055FAF03F762FD4BA0887CE22AA114FA') AND `fSeries`.`value` = @series
		                                        AND `fSeason`.`value` = @season
                                        ) `episodes` ON d.id = `episodes`.`DataObjectid`
                                        WHERE d.`status` = 1 AND `episodes`.`ignore` = 'true';

                    ");

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            // all episodes must contain a version if not, do not display any data
                            if (!result.IsDBNull(1) && !result.IsDBNull(1) && !result.IsDBNull(2))
                            {
                                var id = result.GetGuid(0);
                                var versionCollectionSilo = result.GetGuid(1);
                                var versionCollectionId = result.GetGuid(2);

                                episodes.Add(new Tuple<Guid, Guid, Guid>(id, versionCollectionId, versionCollectionSilo));
                            }
                            else
                            {
                                episodes = new List<Tuple<Guid, Guid, Guid>>();

                                break;
                            }
                        }
                    }
                }

                if (episodes.Count > 0)
                {
                    var versions = new List<SeasonVersion>();

                    using (var cmd = conn.CreateCommand())
                    {
                        var silos = episodes.Select(e => e.Item3).Distinct();
                        var silosJoined = string.Join(',', silos.Select(s => DataContext.ConvertGuidForMySql(s)));

                        var ids = episodes.Select(e => e.Item2).Distinct();
                        var idsJoined = string.Join(',', ids.Select(id => DataContext.ConvertGuidForMySql(id)));

                        cmd.CommandText = string.Format(@"

                                        SELECT d.id,
	                                           d.Collectionsilo,
                                               d.Collectionid,
                                               `versions`.`platformId`,
                                               `versions`.`platform`,
                                               `versions`.`distributorGuid`,
                                               `versions`.`distributor`,
                                               `versions`.`samId`,
                                               `versions`.`sortByDate`
                                        FROM DataObjects d
                                        INNER JOIN (
                                            SELECT `fPlatformId`.DataObjectid AS `id`, 
												   `fPlatformId`.`value` AS `platformId`, 
                                                   `fPlatform`.`value` AS `platform`,
                                                   `fDistributorGuid`.`value` AS `distributorGuid`,
												   `fDistributor`.`value` AS `distributor`,
                                                   `fSamId`.`value` AS `samId`,
                                                   `fSortByDate`.`value` AS `sortByDate`
	                                        FROM Fields `fPlatformId`
                                            LEFT OUTER JOIN Fields `fDistributorGuid` ON `fPlatformId`.DataObjectid = `fDistributorGuid`.DataObjectid 
		                                        AND `fDistributorGuid`.FieldTypeid = UNHEX('C8654165B9B511EAA41E121E89D0A793')
                                            LEFT OUTER JOIN Fields `fIgnore` ON `fPlatformId`.DataObjectid = `fIgnore`.DataObjectid 
		                                        AND `fIgnore`.FieldTypeid = UNHEX('048FB605193F11EBA41E121E89D0A793')
                                            LEFT OUTER JOIN Fields `fSortByDate` ON `fPlatformId`.DataObjectid = `fSortByDate`.DataObjectid 
		                                        AND `fSortByDate`.FieldTypeid = UNHEX('35E2FBF71EBC11EBA41E121E89D0A793')
											LEFT OUTER JOIN Fields `fDistributor` ON `fDistributor`.FieldTypeid = UNHEX('25C8067EC5BAD540969E1649BA3EF2D1')
												AND `fDistributor`.DataObjectid = UNHEX(CONCAT(
													SUBSTRING(UPPER(REPLACE(`fDistributorGuid`.`value`, '-', '')), 7, 2),
													SUBSTRING(UPPER(REPLACE(`fDistributorGuid`.`value`, '-', '')), 5, 2),
													SUBSTRING(UPPER(REPLACE(`fDistributorGuid`.`value`, '-', '')), 3, 2),
													SUBSTRING(UPPER(REPLACE(`fDistributorGuid`.`value`, '-', '')), 1, 2),
													SUBSTRING(UPPER(REPLACE(`fDistributorGuid`.`value`, '-', '')), 11, 2),
													SUBSTRING(UPPER(REPLACE(`fDistributorGuid`.`value`, '-', '')), 9, 2),
													SUBSTRING(UPPER(REPLACE(`fDistributorGuid`.`value`, '-', '')), 15, 2),
													SUBSTRING(UPPER(REPLACE(`fDistributorGuid`.`value`, '-', '')), 13, 2),
													SUBSTRING(UPPER(REPLACE(`fDistributorGuid`.`value`, '-', '')), 17, 17)
												))
											LEFT OUTER JOIN KeyValuePair `fPlatform` ON `fPlatform`.setId = UNHEX('46AAA7D49F21F8498BD6A0D09A0A90F4') 
												AND `fPlatform`.`key` = `fPlatformId`.`value`
	                                        LEFT OUTER JOIN Fields `fSamId` ON `fPlatformId`.DataObjectid = `fSamId`.DataObjectid 
		                                        AND `fSamId`.FieldTypeid = UNHEX('7A07F5B8C0BBD046BA4E34421AE8B876')
                                            WHERE `fPlatformId`.FieldTypeid = UNHEX('8BEFB308B9B611EAA41E121E89D0A793') AND `fIgnore`.`value` = 'true'
                                        ) `versions` ON d.id = `versions`.`id`
                                        WHERE d.Collectionsilo IN (
	                                            {0}
                                            ) AND d.Collectionid IN (
	                                            {1}
                                            )
                                        ORDER BY d.Created;

                        ", silosJoined, idsJoined);

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                versions.Add(new SeasonVersion()
                                {
                                    Id = result.GetGuid(0),
                                    CollectionSilo = result.GetGuid(1),
                                    CollectionId = result.GetGuid(2),
                                    PlatformId = result.IsDBNull(3) ? null : result.GetStringLoose(3),
                                    Platform = result.IsDBNull(4) ? null : result.GetStringLoose(4),
                                    DistributorGuid = result.IsDBNull(5) ? null : result.GetStringLoose(5),
                                    Distributor = result.IsDBNull(6) ? null : result.GetStringLoose(6),
                                    SortByDate = result.IsDBNull(8) ? null : result.GetStringLoose(8)
                                });
                            }
                        }

                        var groupByVersion = versions.GroupBy(v => new { v.CollectionSilo, v.CollectionId }).Select(grp => new { Key = grp.Key, Items = grp.ToList() });
                        var groupByPlatformAndDistributor = versions.GroupBy(v => new { v.PlatformId, v.DistributorGuid }).Select(grp => new { Key = grp.Key, Items = grp.ToList() });


                        foreach (var platformAndDistributorGroup in groupByPlatformAndDistributor)
                        {
                            if (groupByVersion.All(gbv => gbv.Items.Any(i => i.PlatformId == platformAndDistributorGroup.Key.PlatformId && i.DistributorGuid == platformAndDistributorGroup.Key.DistributorGuid)))
                            {
                                list.Add(new List<string>() { Convert.ToString(platformAndDistributorGroup.Key.PlatformId), platformAndDistributorGroup.Items.First().Platform, platformAndDistributorGroup.Key.DistributorGuid, platformAndDistributorGroup.Items.First().Distributor, platformAndDistributorGroup.Items.First().SortByDate });
                            }
                        }
                    }
                }
            }

            return list;
        }
    }
}
