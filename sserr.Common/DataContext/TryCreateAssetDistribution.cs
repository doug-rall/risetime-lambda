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
        public bool TryCreateAssetDistribution(int distributionType, int platformId, Guid distributorGuid, string orderId, string packageTitle, string username, AssetPackageAssets assets, out string distroIdentity, out Guid distroGuid, out Exception exception)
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
                        var collectionsToCreate = new List<string>();
                        var doObjectsToCreate = new List<string>();
                        var fieldsToCreate = new List<string>();

                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;

                            var distributorGuidParam = new MySqlParameter("@distributorGuid", MySqlDbType.VarString);
                            distributorGuidParam.Value = getGuidForMySql(distributorGuid);
                            cmd.Parameters.Add(distributorGuidParam);

                            cmd.CommandText = @"
                                SELECT fDistributor.`value` as `distributorId`
                                FROM  `Fields` fDistributor
                                WHERE fDistributor.FieldTypeid = UNHEX('50D3106DD24F324183B771652E06C4E4') and fDistributor.DataObjectid = UNHEX(@distributorGuid);                                          
                            ";

                            using (var result = cmd.ExecuteReader())
                            {
                                if (result.Read())
                                {
                                    distributorId = result.GetInt32(0);
                                }
                            }
                        }

                        if (distributorId.HasValue)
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
                                distroGuid = Guid.NewGuid();

                                doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(distroGuid), "0DB1A08D3B25F8448A18796C84F6638C", "NULL", username.Replace("'", "''")));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "C091C814315918438E9794840C59226A", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + distroIdentity + "'")); //i.DistributionID = auto - increment
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "14987ACDDD25684D90244B622148C14C", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + orderId + "'")); //fInternalOrderID
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "DFFB1E5EF7A311EAA41E121E89D0A793", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + packageTitle.Replace("'", "''") + "'")); //fpackageTitle
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "AC44302C7C8317418966BF74694E47D7", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionTitle
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "BD83EDF4BCF6B04180CD42C8B6F2A7E1", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + DateTime.Now.ToShortDateString() + "'")); //ii.OrderDate = CurDate
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "8AC5CE4A6F3CDA46961D193FCEA1B0CB", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionDate
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "44973584A650834EB1468072E7B22C2B", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'5'")); //iii.DistributionType = “Asset Package”
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "82C0BC5C2B545C4E842673D13A8D926E", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), assets.videos.Count() > 0 || assets.episodes.Count() > 0 ? "'2'" : "'1'")); //iv.DistributionStatus = “Order In Process” || “New Order”
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "3A2788FEBF4DBF42B9C76E9C1D637E1F", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + platformId + "'")); //v.Platform = Season / OriginalUsePlatform
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "1A5F6742FE4B2B4C81BF71E6DA94D9B2", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + distributorGuid + "'")); //vi.Distributor = Season / OriginalDistributor
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "D6B98A6AEC250F4AB2168772F9E2678C", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //vii.Series = Season / Series
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "DF575DBB6EEB4147911547F9DAF295AA", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //viii.Season = Season / Season
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "7AD01673D28BC94DB5F2125D032A0672", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionEndDate
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "24242F15B7E8F44E82647F031A9D5B98", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionNotes
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "A4890AC67D72EE75888C965FEFF39D05", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionLegalNotes

                                var packageId = Guid.NewGuid();
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "F75FFCC0DB5011EAA41E121E89D0A793", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "'" + packageId.ToString("D") + "'")); //fPackage

                                // hidden
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "66BAD7F928A0A6488164442009AC2677", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fFirstAirOrPublishDate
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "D88E5E77459B72479B15296DAFAB7477", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //ix.EpisodeNumber = Season /
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "943424B3FDAA0C43A0CACFEBE199325F", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fSAMID
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "F247BB3CD4BA104F93F87039E0FB2858", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fExternalEpisode
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "EE77ED66E87A11EAA41E121E89D0A793", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fEpisodeTitle
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "E9278FD5E87A11EAA41E121E89D0A793", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fNumberOfSegments
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "A893FB16B7E911EAA41E121E89D0A793", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fRuntime
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "3711D4D9FE9211EAA41E121E89D0A793", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fCompletionDate
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "C6BDFF9D805411EBAC3D12FB3F6016FB", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fTechNotes
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "D1D217EF805411EBAC3D12FB3F6016FB", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fLanguages
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "ADF099AFF2753F782066B9EE09517D92", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fKeywords
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "869C906242D3984B09CA1A406647B25D", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fSynopsis
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "03338F5320230C98408F5EB4319025DA", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fSummary
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "5CCCE22CF13BBF1F27169732BDC83FA5", getGuidForMySql(distroGuid), getGuidForMySql(Guid.NewGuid()), "NULL")); //fCollectionNotes

                                //Package
                                doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(packageId), "F8873410DB5211EAA41E121E89D0A793", "NULL", username.Replace("'", "''")));

                                var episodeAssetsCollId = Guid.NewGuid();
                                collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(episodeAssetsCollId)));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "371FE5EBDB5311EAA41E121E89D0A793", getGuidForMySql(packageId), getGuidForMySql(Guid.NewGuid()), "'7817cbdf-1de3-47b5-a952-c189b4a3a071_" + episodeAssetsCollId.ToString("D") + "'"));

                                var videoAssetsCollId = Guid.NewGuid();
                                collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(videoAssetsCollId)));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "330821ABDB5311EAA41E121E89D0A793", getGuidForMySql(packageId), getGuidForMySql(Guid.NewGuid()), "'7817cbdf-1de3-47b5-a952-c189b4a3a071_" + videoAssetsCollId.ToString("D") + "'"));

                                foreach (var g in assets.episodes)
                                {
                                    var id = Guid.NewGuid();
                                    doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(id), "6BA22075DCD611EAA41E121E89D0A793", getGuidForMySql(episodeAssetsCollId), username.Replace("'", "''")));
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "2495769CDCD711EAA41E121E89D0A793", getGuidForMySql(id), getGuidForMySql(Guid.NewGuid()), "'" + g.ToString("D") + "'"));
                                }

                                foreach (var g in assets.videos)
                                {
                                    var id = Guid.NewGuid();
                                    doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(id), "6BA22075DCD611EAA41E121E89D0A793", getGuidForMySql(videoAssetsCollId), username.Replace("'", "''")));
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "2495769CDCD711EAA41E121E89D0A793", getGuidForMySql(id), getGuidForMySql(Guid.NewGuid()), "'" + g.ToString("D") + "'"));
                                }

                                using (var cmd = conn.CreateCommand())
                                {
                                    cmd.CommandText = (collectionsToCreate.Any() ? string.Format(collectionCreateHeader, string.Join(",\n", collectionsToCreate)) : string.Empty) +
                                                      string.Format(doCreateHeader, string.Join(",\n", doObjectsToCreate)) +
                                                      string.Format(fieldCreateHeader, string.Join(",\n", fieldsToCreate));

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
                            throw new Exception(string.Format("Unable to find distributorId={0}", distributorId));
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
