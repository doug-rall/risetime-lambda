using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;

namespace sserr.Common
{
    public partial class DataContext
    {
        public bool TryCreateNewSeason(Guid seriesId, Guid seasonId, string techNotes, string username, out Exception exception)
        {
            var collectionCreateHeader = "INSERT INTO Collections (`silo`, `id`, `status`) VALUES {0};";
            var collectionCreateProto = "(UNHEX('DFCB1778E31DB547A952C189B4A3A071'), UNHEX('{0}'), 1)";
            var doCreateHeader = "INSERT INTO DataObjects ( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` ) VALUES {0};";
            var doCreateProto = "(UNHEX('{0}'), UNHEX('{1}'), 1, {2}, UNHEX('DFCB1778E31DB547A952C189B4A3A071'), '{3}', '{4}', '{3}', '{4}')";
            var fieldCreateHeader = "INSERT INTO Fields ( `FieldTypeid`, `DataObjectid`, `id`, `value` ) VALUES {0};";
            var fieldCreateProto = "( UNHEX('{0}'), UNHEX('{1}'), UNHEX('{2}'), {3} )";

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        int? originalUsePlatformId = null;
                        int? originalDistributorId = null;
                        Guid? originalDistributorGuid = null;
                        int? languageId = null;
                        int? episodeCount = null;
                        int? episodeStartNumber = 1;
                        int? seasonNum = null;
                        int? seriesNum = null;
                        string? funders = null;

                        //get season object episode count
                        using (var cmd = conn.CreateCommand())
                        {
                            var idParam = new MySqlParameter("@id", MySqlDbType.String);
                            idParam.Value = getGuidForMySql(seasonId);
                            cmd.Parameters.Add(idParam);

                            cmd.CommandText = @"
                                                    SELECT
                                                        fOriginalUsePlatform.`value` as `OriginalUsePlatform`,
                                                        fOriginalDistributor.`value` as `OriginalDistributor`,
                                                        fEpisodeCount.`value` as `EpisodeCount`,
                                                        fEpisodeStartNumber.`value` as `EpisodeStartNumber`,
                                                        fSeason.`value` as `SeasonNum`,
                                                        fDistributor.`value` as `OriginalDistributorId`,
                                                        fFunder.`value` as `Funder`
                                                    FROM DataObjects dataObjs
                                                    LEFT OUTER JOIN `Fields` fSeason ON fSeason.FieldTypeid = UNHEX('B30D6948CA7E11E9BF57129D27A4875A') and fSeason.DataObjectid = dataObjs.id
                                                    LEFT OUTER JOIN `Fields` fOriginalUsePlatform ON fOriginalUsePlatform.FieldTypeid = UNHEX('41D61052F3D71541ADEFE304E1147191') and fOriginalUsePlatform.DataObjectid = dataObjs.id
                                                    LEFT OUTER JOIN `Fields` fOriginalDistributor ON fOriginalDistributor.FieldTypeid = UNHEX('9F18683229A8C6439A9414C06A938D79') and fOriginalDistributor.DataObjectid = dataObjs.id
                                                    LEFT OUTER JOIN `Fields` fEpisodeCount ON fEpisodeCount.FieldTypeid = UNHEX('CD510120E2898D40B85B5F8587D578DA') and fEpisodeCount.DataObjectid = dataObjs.id
                                                    LEFT OUTER JOIN `Fields` fEpisodeStartNumber ON fEpisodeStartNumber.FieldTypeid = UNHEX('63916C8353E2FC46A28EF6B73A7368DB') and fEpisodeStartNumber.DataObjectid = dataObjs.id
                                                    LEFT OUTER JOIN `Fields` fFunder ON fFunder.FieldTypeid = UNHEX('5E5A89264156F705F2A1EFF1043148E1') AND fFunder.DataObjectid = dataObjs.id
                                                    LEFT OUTER JOIN `Fields` fDistributor ON fDistributor.FieldTypeid = UNHEX('50D3106DD24F324183B771652E06C4E4') 
	                                                    and fDistributor.DataObjectid = UNHEX(UPPER(CONCAT(      
	                                                      SUBSTRING(REPLACE(fOriginalDistributor.`value`, '-', ''), 7, 2),
	                                                      SUBSTRING(REPLACE(fOriginalDistributor.`value`, '-', ''), 5, 2),
	                                                      SUBSTRING(REPLACE(fOriginalDistributor.`value`, '-', ''), 3, 2),
	                                                      SUBSTRING(REPLACE(fOriginalDistributor.`value`, '-', ''), 1, 2),
	                                                      SUBSTRING(REPLACE(fOriginalDistributor.`value`, '-', ''), 11, 2),
	                                                      SUBSTRING(REPLACE(fOriginalDistributor.`value`, '-', ''), 9, 2),
	                                                      SUBSTRING(REPLACE(fOriginalDistributor.`value`, '-', ''), 15, 2),
	                                                      SUBSTRING(REPLACE(fOriginalDistributor.`value`, '-', ''), 13, 2),
	                                                      SUBSTRING(REPLACE(fOriginalDistributor.`value`, '-', ''), 17, 17)
                                                    )))
                                                    WHERE dataObjs.id = UNHEX(@id);
                                               ";

                            using (var result = cmd.ExecuteReader())
                            {
                                if (result.Read())
                                {
                                    if (!result.IsDBNull(0) && int.TryParse(result.GetStringLoose(0), out int oup))
                                    {
                                        originalUsePlatformId = oup;
                                    }

                                    if (!result.IsDBNull(1) && Guid.TryParse(result.GetStringLoose(1), out Guid od))
                                    {
                                        originalDistributorGuid = od;
                                    }

                                    if (!result.IsDBNull(2))
                                    {
                                        episodeCount = result.GetInt32(2);
                                    }

                                    if (!result.IsDBNull(3))
                                    {
                                        episodeStartNumber = result.GetInt32(3);
                                    }

                                    if (!result.IsDBNull(4))
                                    {
                                        seasonNum = result.GetInt32(4);
                                    }

                                    if (!result.IsDBNull(5))
                                    {
                                        originalDistributorId = result.GetInt32(5);
                                    }

                                    if (!result.IsDBNull(6))
                                    {
                                        funders = result.GetStringLoose(6);
                                    }
                                }
                            }
                        }

                        using (var cmd = conn.CreateCommand())
                        {
                            var idParam = new MySqlParameter("@id", MySqlDbType.String);
                            idParam.Value = getGuidForMySql(seriesId);
                            cmd.Parameters.Add(idParam);

                            cmd.CommandText = @"
                                                    SELECT
                                                    fLanguage.`value` as `language_id`,
                                                    fSeriesId.`value` as `seriesId`
                                                    FROM DataObjects dataObjs
                                                    LEFT OUTER JOIN `Fields` fLanguage ON fLanguage.FieldTypeid = UNHEX('DAC83EF2CAA5B783D7D6F113F457451E') and fLanguage.DataObjectid = dataObjs.id 
                                                    LEFT OUTER JOIN `Fields` fSeriesId ON fSeriesId.FieldTypeid = UNHEX('862E2ABDCA7911E9BF57129D27A4875A') and fSeriesId.DataObjectid = dataObjs.id 
                                                    WHERE dataObjs.id = UNHEX(@id);
                                               ";

                            using (var result = cmd.ExecuteReader())
                            {
                                if (result.Read())
                                {
                                    if (!result.IsDBNull(0))
                                    {
                                        languageId = result.GetInt32(0);
                                    }
                                    else
                                    {
                                        exception = new ArgumentException("language missing from series.");
                                        return false;
                                    }

                                    if (!result.IsDBNull(1))
                                    {
                                        seriesNum = result.GetInt32(1);
                                    }
                                }
                            }
                        }

                        if (originalUsePlatformId.HasValue && originalDistributorId.HasValue && originalDistributorGuid.HasValue && episodeCount.HasValue && episodeStartNumber.HasValue && seriesNum.HasValue && seasonNum.HasValue)
                        {
                            var language = languageId.HasValue ? "'" + languageId.Value.ToString() + "'" : "NULL";
                            var languageArr = languageId.HasValue ? "'[" + languageId.Value.ToString() + "]'" : "NULL";
                            var collectionsToCreate = new List<string>();
                            var doObjectsToCreate = new List<string>();
                            var fieldsToCreate = new List<string>();

                            int secondsToAdd = 1;
                            for (var i = episodeStartNumber - 1; i < episodeCount + (episodeStartNumber - 1); ++i)
                            {
                                var versionNumber = 1;
                                var episodeNumber = string.Format("{0:0000}", i + 1);
                                var versionSamId = string.Format("{0:000}{1:0000}{2}{3:000}D{4:000}", seriesNum, seasonNum, episodeNumber, originalUsePlatformId.Value, versionNumber);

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
                                    //distribution record
                                    var newDistributionCollectionId = Guid.NewGuid();
                                    var distroId = Guid.NewGuid();

                                    collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(newDistributionCollectionId)));
                                    doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(distroId), "0DB1A08D3B25F8448A18796C84F6638C", "UNHEX('" + sserr.Common.DataContext.getGuidForMySql(newDistributionCollectionId) + "')", username.Replace("'", "''"), DateTime.Now.AddSeconds(secondsToAdd).ToString("yyyy-MM-dd H:mm:ss")));
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "C091C814315918438E9794840C59226A", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'" + distroIdentity + "'")); //i.DistributionID = auto - increment
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "14987ACDDD25684D90244B622148C14C", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fInternalOrderID
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "DFFB1E5EF7A311EAA41E121E89D0A793", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fPackageTitle
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "AC44302C7C8317418966BF74694E47D7", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionTitle
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "BD83EDF4BCF6B04180CD42C8B6F2A7E1", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'" + DateTime.Now.ToShortDateString() + "'")); //ii.OrderDate = CurDate
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "8AC5CE4A6F3CDA46961D193FCEA1B0CB", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionDate
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "44973584A650834EB1468072E7B22C2B", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'6'")); //iii.DistributionType = “Season”
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "82C0BC5C2B545C4E842673D13A8D926E", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'1'")); //iv.DistributionStatus = “New Order”
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "3A2788FEBF4DBF42B9C76E9C1D637E1F", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'" + originalUsePlatformId.Value.ToString() + "'")); //v.Platform = Season / OriginalUsePlatform
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "1A5F6742FE4B2B4C81BF71E6DA94D9B2", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'" + originalDistributorGuid.Value.ToString() + "'")); //vi.Distributor = Season / OriginalDistributor
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "D6B98A6AEC250F4AB2168772F9E2678C", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'" + seriesId.ToString() + "'")); //vii.Series = Season / Series
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "DF575DBB6EEB4147911547F9DAF295AA", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'" + seasonNum.ToString() + "'")); //viii.Season = Season / Season
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "D88E5E77459B72479B15296DAFAB7477", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'" + episodeNumber + "'")); //ix.EpisodeNumber = Season /
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "F247BB3CD4BA104F93F87039E0FB2858", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fExternalEpisode
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "943424B3FDAA0C43A0CACFEBE199325F", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'" + versionSamId + "'")); //fSAMID
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "66BAD7F928A0A6488164442009AC2677", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fFirstAirOrPublishDate
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "7AD01673D28BC94DB5F2125D032A0672", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionEndDate
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "24242F15B7E8F44E82647F031A9D5B98", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionNotes
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "A4890AC67D72EE75888C965FEFF39D05", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionLegalNotes
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "EE77ED66E87A11EAA41E121E89D0A793", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fEpisodeTitle
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "E9278FD5E87A11EAA41E121E89D0A793", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fNumberOfSegments
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "A893FB16B7E911EAA41E121E89D0A793", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fRuntime
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "3711D4D9FE9211EAA41E121E89D0A793", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fCompletionDate
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "F75FFCC0DB5011EAA41E121E89D0A793", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fPackage
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "C6BDFF9D805411EBAC3D12FB3F6016FB", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fTechNotes
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "D1D217EF805411EBAC3D12FB3F6016FB", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fLanguages
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "ADF099AFF2753F782066B9EE09517D92", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fKeywords
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "869C906242D3984B09CA1A406647B25D", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fSynopsis
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "03338F5320230C98408F5EB4319025DA", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fSummary
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "5CCCE22CF13BBF1F27169732BDC83FA5", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fCollectionNotes
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "F0633DDEA5556EB1B2D955C6701EBF2D", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), string.IsNullOrWhiteSpace(funders) ? "NULL" : "'" + funders + "'")); //fFunder

                                    //version record
                                    var versionId = Guid.NewGuid();
                                    var newVersionCollectionId = Guid.NewGuid();
                                    var episodeId = Guid.NewGuid();

                                    collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(newVersionCollectionId)));
                                    doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(versionId), "7533E3690440C243A50F957B13280E5D", "UNHEX('" + sserr.Common.DataContext.getGuidForMySql(newVersionCollectionId) + "')", username.Replace("'", "''"), DateTime.Now.AddSeconds(secondsToAdd).ToString("yyyy-MM-dd H:mm:ss")));
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "6791DDBBAFED11EAA41E121E89D0A793", getGuidForMySql(versionId), getGuidForMySql(Guid.NewGuid()), "'" + versionNumber.ToString() + "'")); //VersionID = auto - increment
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "875B583FB66E56458BD72BFE99E104A2", getGuidForMySql(versionId), getGuidForMySql(Guid.NewGuid()), "'1'")); //fVersionType
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "B8F057734EC8FE4A863BA984FE1F1D57", getGuidForMySql(versionId), getGuidForMySql(Guid.NewGuid()), "'" + episodeId.ToString() + "'")); //CollectionID = Collection / CollectionID( from b)
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "59F19B82ADD482479B4AD09516ED36F6", getGuidForMySql(versionId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fOriginalAudioID
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "5C8C283B70E7F84784FA175172D5F9FF", getGuidForMySql(versionId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fOriginalVideoID
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "262AB8EC5D664F448C2A66ADB1156126", getGuidForMySql(versionId), getGuidForMySql(Guid.NewGuid()), "'" + distroId.ToString() + "'")); //DistributionID = Distribution / DistributionID
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "7A07F5B8C0BBD046BA4E34421AE8B876", getGuidForMySql(versionId), getGuidForMySql(Guid.NewGuid()), "'" + versionSamId + "'")); //SAMID = Distribution / SAMID
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "026FC1493B72E6D0C5E3B05C7893C096", getGuidForMySql(versionId), getGuidForMySql(Guid.NewGuid()), languageArr)); //Language = Collection / Language
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "44CFE435BD0C6C4291E8DBF548990271", getGuidForMySql(versionId), getGuidForMySql(Guid.NewGuid()), "'3'")); //VersionStatus = “New”
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "95F6B131614CDA4B96E5F9A288780AF3", getGuidForMySql(versionId), getGuidForMySql(Guid.NewGuid()), "'" + techNotes + "'")); //fTechNotes
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "13789E25C11B6D4C9881F0D2F8097B23", getGuidForMySql(versionId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fRundown
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "C8654165B9B511EAA41E121E89D0A793", getGuidForMySql(versionId), getGuidForMySql(Guid.NewGuid()), "'" + originalDistributorGuid.Value.ToString() + "'")); //fDistributor
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "8BEFB308B9B611EAA41E121E89D0A793", getGuidForMySql(versionId), getGuidForMySql(Guid.NewGuid()), "'" + originalUsePlatformId.Value.ToString() + "'")); //fPlatform
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "048FB605193F11EBA41E121E89D0A793", getGuidForMySql(versionId), getGuidForMySql(Guid.NewGuid()), "'true'")); //fIgnore
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "35E2FBF71EBC11EBA41E121E89D0A793", getGuidForMySql(versionId), getGuidForMySql(Guid.NewGuid()), "'" + DateTime.Now.ToString("yyyy-MM-dd H:mm:ss") + "'")); //fSortByDate
                                    //episode
                                    doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(episodeId), "58B0A30750EF1748859904A1BE5F0563", "NULL", username.Replace("'", "''"), DateTime.Now.AddSeconds(secondsToAdd).ToString("yyyy-MM-dd H:mm:ss")));
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "18210A9C57D31A4D9D07849337B9608B", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'1'")); //CollectionType = Episode
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "94351C1B99E40445B6C6B6CC5EF3B334", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fId
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "139148BD1BA60040A365711F9E2A4CDA", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'" + string.Format("{0:000}{1:0000}{2:0000}", seriesNum, seasonNum, (i + 1)) + "'")); //CollectionType = Episode
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "ABAB78CB65E65E4BADB5F7500D5B6E0A", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fKeywords
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "D254E088DFCBB1BBDEC518B1CF39AE07", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), language)); //Language = Series / Language
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "86364285116ED14EAD8E0012D4DB3412", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fNotes
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "61C0200F4E002B4AB274A75171371BFB", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fNumberOfSegments
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "832E7352FE10744A9ADBAE6C36E88D45", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'9'")); //CollectionStatus = ‘Pre - Production’
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "D4A918B40458734F962670A5894D913B", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'" + originalUsePlatformId.Value.ToString() + "'")); //Platform = OriginalUsePlatform
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "742ADEB365019148B0011A5FBB708632", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'" + seasonNum.ToString() + "'")); //Season = Season / Season
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "055FAF03F762FD4BA0887CE22AA114FA", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'" + seriesId.ToString() + "'")); //Series = Season / Series
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "25472CF3ED64B94EA7B16F6CB5098DEB", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'" + episodeNumber + "'")); //Episode Number = Season / EpisodeStartNumber( +1 in loop )
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "5B3835AA0D826B4F939F68323B48DBC8", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fSummary
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "1F19E4A24AC6084485F2545B518450B0", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fSynopsis
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "D30D5CAADBA5D7438445576DFAF84D28", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fTheme
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "5897CD1A4B6E994185F5CC578F6AA700", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'" + string.Format("Untitled Episode #{0}", episodeNumber) + "'")); //Title = “Untitled Episode #” + Season/EpisodeStartNumber (+1 in loop)
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "4BCB2729150D5F47B6C7E44E2FCB8D45", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fTotalElapsedTime
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "C691F2EC93BFB5429891DEED0C27A560", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'7817cbdf-1de3-47b5-a952-c189b4a3a071_" + newVersionCollectionId.ToString("D") + "'")); //fVersions
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "DFC2C96FD4B97F49B1864692618D462B", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'7817cbdf-1de3-47b5-a952-c189b4a3a071_" + newDistributionCollectionId.ToString("D") + "'")); //fDistributions
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "91EE1008193F11EBA41E121E89D0A793", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "'true'")); //fIgnore
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "1E72DB29F4038F4CE3AD3A461BD132D6", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fVideoId
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "2ADCC6FC031A994CA2C7C2342DB1023B", getGuidForMySql(episodeId), getGuidForMySql(Guid.NewGuid()), string.IsNullOrWhiteSpace(funders) ? "NULL" : "'" + funders + "'")); //fFunder
                                }
                                else
                                {
                                    exception = new ArgumentException("Unable to get distribution id.");
                                    transaction.Rollback();
                                    return false;
                                }

                                secondsToAdd++;
                            }

                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.CommandText = string.Format(collectionCreateHeader, string.Join(",\n", collectionsToCreate)) +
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
                            exception = new ArgumentException("Unable to find series and season data.");
                            transaction.Rollback();
                            return false;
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
