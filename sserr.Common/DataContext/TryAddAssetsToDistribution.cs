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
        private const int distributionNewOrderStatus = 1;
        private const int distributionOrderInProcessStatus = 2;
        private const int distributionLockedStatus = 4;
        private const int distributionCompleteStatus = 5;

        public bool TryAddAssetsToDistribution(Guid distributionGuid, string username, AssetPackageAssets assets, out Exception exception)
        {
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
                        int? status = null;
                        Guid? packageId = null;
                        Guid? videoAssetsCollId = null;
                        Guid? episodeAssetsCollId = null;
                        var collectionsToCreate = new List<string>();
                        var doObjectsToCreate = new List<string>();
                        var fieldsToCreate = new List<string>();

                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;

                            var distributionGuidParam = new MySqlParameter("@distributionGuid", MySqlDbType.VarString);
                            distributionGuidParam.Value = getGuidForMySql(distributionGuid);
                            cmd.Parameters.Add(distributionGuidParam);

                            cmd.CommandText = @"

                                SELECT `fDistribution`.`packageGuid`, `fPackageReferenceFields`.`videosCollectionGuid`, `fPackageReferenceFields`.`episodesCollectionGuid`, `fDistribution`.`status`
                                FROM (
									SELECT  `fPackage`.`value` AS `packageGuid`,
											UNHEX(CONCAT(      
												SUBSTRING(REPLACE(`fPackage`.`value`, '-', ''), 7, 2),
												SUBSTRING(REPLACE(`fPackage`.`value`, '-', ''), 5, 2),
												SUBSTRING(REPLACE(`fPackage`.`value`, '-', ''), 3, 2),
												SUBSTRING(REPLACE(`fPackage`.`value`, '-', ''), 1, 2),
												SUBSTRING(REPLACE(`fPackage`.`value`, '-', ''), 11, 2),
												SUBSTRING(REPLACE(`fPackage`.`value`, '-', ''), 9, 2),
												SUBSTRING(REPLACE(`fPackage`.`value`, '-', ''), 15, 2),
												SUBSTRING(REPLACE(`fPackage`.`value`, '-', ''), 13, 2),
												SUBSTRING(REPLACE(`fPackage`.`value`, '-', ''), 17, 17)
											)) AS `PackageDataObjectid`,
											`fDistributionStatus`.`value` AS `status`
                                    FROM Fields `fPackage`
                                    LEFT OUTER JOIN Fields `fDistributionStatus` ON `fPackage`.DataObjectid = `fDistributionStatus`.DataObjectid AND `fDistributionStatus`.FieldTypeid = UNHEX('82C0BC5C2B545C4E842673D13A8D926E')
                                    WHERE `fPackage`.FieldTypeid = UNHEX('F75FFCC0DB5011EAA41E121E89D0A793') AND `fPackage`.DataObjectid = UNHEX(@distributionGuid)
                                ) `fDistribution`
                                INNER JOIN (
                                	SELECT
										COALESCE(`fVideos`.DataObjectid, `fEpisodes`.DataObjectid) AS `DataObjectid`,
										RIGHT(`fVideos`.`value`, 36) AS `videosCollectionGuid`,
										RIGHT(`fEpisodes`.`value`, 36) AS `episodesCollectionGuid`
									FROM
									Fields `fVideos`
									LEFT OUTER JOIN Fields `fEpisodes` ON `fVideos`.DataObjectid = `fEpisodes`.DataObjectid 
										AND `fEpisodes`.FieldTypeid = UNHEX('371FE5EBDB5311EAA41E121E89D0A793')
									WHERE `fVideos`.FieldTypeid = UNHEX('330821ABDB5311EAA41E121E89D0A793') 
                                ) `fPackageReferenceFields` ON `fPackageReferenceFields`.`DataObjectid` = `fDistribution`.`PackageDataObjectid`;
                            ";

                            using (var result = cmd.ExecuteReader())
                            {
                                if (result.Read())
                                {
                                    if (!result.IsDBNull(0) && Guid.TryParse(result.GetStringLoose(0), out Guid pg))
                                    {
                                        packageId = pg;
                                    }

                                    if (!result.IsDBNull(1) && Guid.TryParse(result.GetStringLoose(1), out Guid vg))
                                    {
                                        videoAssetsCollId = vg;
                                    }

                                    if (!result.IsDBNull(2) && Guid.TryParse(result.GetStringLoose(2), out Guid eg))
                                    {
                                        episodeAssetsCollId = eg;
                                    }


                                    if (!result.IsDBNull(3) && int.TryParse(result.GetStringLoose(3), out int i))
                                    {
                                        status = i;
                                    }
                                }
                            }
                        }

                        if (status == distributionLockedStatus || status == distributionCompleteStatus)
                        {
                            throw new Exception("Cannot add asset, distribution is locked or completed");
                        }

                        if (!packageId.HasValue)
                        {
                            packageId = Guid.NewGuid();
                            fieldsToCreate.Add(string.Format(fieldCreateProto, "F75FFCC0DB5011EAA41E121E89D0A793", getGuidForMySql(distributionGuid), getGuidForMySql(Guid.NewGuid()), "'" + packageId.Value.ToString("D") + "'"));
                            doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(packageId.Value), "F8873410DB5211EAA41E121E89D0A793", "NULL", username.Replace("'", "''")));

                            if (assets.episodes.Count > 0)
                            {
                                episodeAssetsCollId = Guid.NewGuid();
                                collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(episodeAssetsCollId.Value)));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "371FE5EBDB5311EAA41E121E89D0A793", getGuidForMySql(packageId.Value), getGuidForMySql(Guid.NewGuid()), "'7817cbdf-1de3-47b5-a952-c189b4a3a071_" + episodeAssetsCollId.Value.ToString("D") + "'"));
                            }

                            if (assets.videos.Count > 0)
                            {
                                videoAssetsCollId = Guid.NewGuid();
                                collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(videoAssetsCollId.Value)));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "330821ABDB5311EAA41E121E89D0A793", getGuidForMySql(packageId.Value), getGuidForMySql(Guid.NewGuid()), "'7817cbdf-1de3-47b5-a952-c189b4a3a071_" + videoAssetsCollId.Value.ToString("D") + "'"));
                            }
                        }

                        if (assets.episodes.Count > 0)
                        {
                            if (!episodeAssetsCollId.HasValue)
                            {
                                episodeAssetsCollId = Guid.NewGuid();
                                collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(episodeAssetsCollId.Value)));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "371FE5EBDB5311EAA41E121E89D0A793", getGuidForMySql(packageId.Value), getGuidForMySql(Guid.NewGuid()), "'7817cbdf-1de3-47b5-a952-c189b4a3a071_" + episodeAssetsCollId.Value.ToString("D") + "'"));
                            }

                            foreach (var g in assets.episodes)
                            {
                                var id = Guid.NewGuid();
                                doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(id), "6BA22075DCD611EAA41E121E89D0A793", getGuidForMySql(episodeAssetsCollId.Value), username.Replace("'", "''")));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "2495769CDCD711EAA41E121E89D0A793", getGuidForMySql(id), getGuidForMySql(Guid.NewGuid()), "'" + g.ToString("D") + "'"));
                            }
                        }

                        if (assets.videos.Count > 0)
                        {
                            if (!videoAssetsCollId.HasValue)
                            {
                                videoAssetsCollId = Guid.NewGuid();
                                collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(videoAssetsCollId.Value)));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "330821ABDB5311EAA41E121E89D0A793", getGuidForMySql(packageId.Value), getGuidForMySql(Guid.NewGuid()), "'7817cbdf-1de3-47b5-a952-c189b4a3a071_" + videoAssetsCollId.Value.ToString("D") + "'"));
                            }

                            foreach (var g in assets.videos)
                            {
                                var id = Guid.NewGuid();
                                doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(id), "6BA22075DCD611EAA41E121E89D0A793", getGuidForMySql(videoAssetsCollId.Value), username.Replace("'", "''")));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "2495769CDCD711EAA41E121E89D0A793", getGuidForMySql(id), getGuidForMySql(Guid.NewGuid()), "'" + g.ToString("D") + "'"));
                            }
                        }

                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.CommandText = (collectionsToCreate.Any() ? string.Format(collectionCreateHeader, string.Join(",\n", collectionsToCreate)) : string.Empty) +
                                              string.Format(doCreateHeader, string.Join(",\n", doObjectsToCreate)) +
                                              string.Format(fieldCreateHeader, string.Join(",\n", fieldsToCreate)) +
                                              string.Format("UPDATE DataObjects SET `Modified` = utc_timestamp(), `ModifiedBy` = '{0}' WHERE id = UNHEX('{1}');", username.Replace("'", "''"), getGuidForMySql(distributionGuid)) +
                                              (status.HasValue && status.Value == distributionNewOrderStatus && (assets.episodes.Any() || assets.videos.Any()) ?
                                                    string.Format("UPDATE Fields SET `value` = {0} WHERE FieldTypeid = UNHEX('82C0BC5C2B545C4E842673D13A8D926E') AND DataObjectid = UNHEX('{1}')", distributionOrderInProcessStatus, getGuidForMySql(distributionGuid)) : string.Empty);

                            cmd.ExecuteNonQuery();
                        }

                        exception = null;
                        transaction.Commit();
                        return true;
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
