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
        public bool TryCreateEpisodeDistributionAndVersion(Guid episodeId, Guid? versionId, bool copyVersion, List<int> languageIds, DataObject distribution, string username, out string identity, out string samId, out Guid distroId, out Exception exception)
        {
            samId = null;
            identity = null;
            distroId = Guid.NewGuid();

            var platformId = distribution.fields.FirstOrDefault(e => e.FieldType.key == "platform").value;
            var internalOrderId = distribution.fields.FirstOrDefault(e => e.FieldType.key == "internalOrderID").value;
            var internalOrderIdEscaped = internalOrderId == null ? string.Empty : MySql.Data.MySqlClient.MySqlHelper.EscapeString(internalOrderId);
            var notes = MySql.Data.MySqlClient.MySqlHelper.EscapeString(distribution.fields.FirstOrDefault(e => e.FieldType.key == "notes").value); // these are designated as version tech notes

            var collectionCreateHeader = "INSERT INTO Collections (`silo`, `id`, `status`) VALUES {0};";
            var collectionCreateProto = "(UNHEX('DFCB1778E31DB547A952C189B4A3A071'), UNHEX('{0}'), 1)";
            var doCreateHeader = "INSERT INTO DataObjects ( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` ) VALUES {0};";
            var doCreateProto = "(UNHEX('{0}'), UNHEX('{1}'), 1, UNHEX('{2}'), UNHEX('DFCB1778E31DB547A952C189B4A3A071'), '{3}', utc_timestamp(), '{3}', utc_timestamp())";
            var fieldCreateHeader = "INSERT INTO Fields ( `FieldTypeid`, `DataObjectid`, `id`, `value` ) VALUES {0};";
            var fieldCreateProto = "( UNHEX('{0}'), UNHEX('{1}'), UNHEX('{2}'), {3} )";
            var fieldUpdateProto = "UPDATE Fields SET `value` = '{0}' WHERE FieldTypeid = UNHEX('{1}') AND DataObjectid = UNHEX('{2}');";

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        int? collectionType = null;
                        int? seriesId = null;
                        int? seasonNum = null;
                        int? distributorId = null;
                        Guid? seriesGuid = null;
                        string episodeNumber = null;
                        Guid? distributionsCollectionId = null;
                        Guid? versionsCollectionId = null;
                        var distributorGuid = distribution.fields.FirstOrDefault(e => e.FieldType.key == "distributor").value;

                        using (var cmd = conn.CreateCommand())
                        {
                            var idParam = new MySqlParameter("@id", MySqlDbType.String);
                            idParam.Value = getGuidForMySql(episodeId);
                            cmd.Parameters.Add(idParam);

                            var distributorIdParam = new MySqlParameter("@distributorId", MySqlDbType.String);
                            distributorIdParam.Value = getGuidForMySql(new Guid(distributorGuid));
                            cmd.Parameters.Add(distributorIdParam);

                            cmd.CommandText = @"
                                                    SELECT
                                                        fSeason.`value` as `season`,
                                                        fSeries.`value` as `series`,
                                                        fShowNumber.`value` as `showNumber`,
                                                        fDistributions.`value` as `distributions`,
                                                        fVersions.`value` as `versions`,
                                                        Distributor.`value` as `distributorId`,
                                                        Series.`value` as `seriesId`,
                                                        fCollectionType.`value` as `collectionType`
                                                    FROM DataObjects dataObjs
                                                    LEFT OUTER JOIN `Fields` fSeason ON fSeason.FieldTypeid = UNHEX('742ADEB365019148B0011A5FBB708632') and fSeason.DataObjectid = dataObjs.id
                                                    LEFT OUTER JOIN `Fields` fSeries ON fSeries.FieldTypeid = UNHEX('055FAF03F762FD4BA0887CE22AA114FA') and fSeries.DataObjectid = dataObjs.id
                                                    LEFT OUTER JOIN `Fields` fShowNumber ON fShowNumber.FieldTypeid = UNHEX('25472CF3ED64B94EA7B16F6CB5098DEB') and fShowNumber.DataObjectid = dataObjs.id
                                                    LEFT OUTER JOIN `Fields` fDistributions ON fDistributions.FieldTypeid = UNHEX('DFC2C96FD4B97F49B1864692618D462B') and fDistributions.DataObjectid = dataObjs.id
                                                    LEFT OUTER JOIN `Fields` fVersions ON fVersions.FieldTypeid = UNHEX('C691F2EC93BFB5429891DEED0C27A560') and fVersions.DataObjectid = dataObjs.id
                                                    LEFT OUTER JOIN `Fields` Distributor ON Distributor.FieldTypeid = UNHEX('50D3106DD24F324183B771652E06C4E4') and Distributor.DataObjectid = UNHEX(@distributorId)
                                                    LEFT OUTER JOIN `Fields` Series ON Series.FieldTypeid = UNHEX('862E2ABDCA7911E9BF57129D27A4875A')
                                                    LEFT OUTER JOIN `Fields` fCollectionType ON fCollectionType.FieldTypeid = UNHEX('18210A9C57D31A4D9D07849337B9608B') AND fCollectionType.DataObjectid = dataObjs.id
                                                        and Series.DataObjectid = UNHEX(
	                                                    UPPER(CONCAT(      
		                                                        SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 7, 2),
		                                                        SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 5, 2),
		                                                        SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 3, 2),
		                                                        SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 1, 2),
		                                                        SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 11, 2),
		                                                        SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 9, 2),
		                                                        SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 15, 2),
		                                                        SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 13, 2),
		                                                        SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 17, 17)
	                                                    ))
                                                    )
                                                    WHERE dataObjs.id = UNHEX(@id);
                                               ";

                            using (var result = cmd.ExecuteReader())
                            {
                                if (result.Read())
                                {
                                    if (!result.IsDBNull(0))
                                    {
                                        seasonNum = result.GetInt32(0);
                                    }

                                    if (!result.IsDBNull(1) && Guid.TryParse(result.GetStringLoose(1), out Guid serId))
                                    {
                                        seriesGuid = serId;
                                    }

                                    if (!result.IsDBNull(2))
                                    {
                                        episodeNumber = result.GetStringLoose(2);
                                    }

                                    if (!result.IsDBNull(3))
                                    {
                                        var value = result.GetStringLoose(3);

                                        var splits = value.Split("_");

                                        if (splits.Length == 2 && Guid.TryParse(splits[1], out Guid id))
                                        {

                                            distributionsCollectionId = id;
                                        }
                                    }

                                    if (!result.IsDBNull(4))
                                    {
                                        var value = result.GetStringLoose(4);

                                        var splits = value.Split("_");

                                        if (splits.Length == 2 && Guid.TryParse(splits[1], out Guid id))
                                        {
                                            versionsCollectionId = id;
                                        }
                                    }

                                    if (!result.IsDBNull(5))
                                    {
                                        distributorId = result.GetInt32(5);
                                    }

                                    if (!result.IsDBNull(6))
                                    {
                                        seriesId = result.GetInt32(6);
                                    }

                                    if (!result.IsDBNull(7))
                                    {
                                        collectionType = result.GetInt32(7);
                                    }
                                }
                            }
                        }

                        var collectionsToCreate = new List<string>();
                        var doObjectsToCreate = new List<string>();
                        var fieldsToCreate = new List<string>();
                        var fieldsToUpdate = new List<string>();

                        if (seasonNum.HasValue && seriesGuid.HasValue && seriesId.HasValue && distributorId.HasValue && !string.IsNullOrWhiteSpace(episodeNumber))
                        {
                            var distroIdentity = -1;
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
                                        distroIdentity = result.GetInt32(0);
                                        identity = Convert.ToString(distroIdentity).PadLeft(8, '0');
                                        success = true;
                                    }
                                }
                            }

                            if (success)
                            {
                                // check if version exists, if not create data object, generate version id
                                if (versionId.HasValue && copyVersion)
                                {
                                    int? autoIncrementVersionId = null;
                                    var rundownList = new List<Tuple<string, string, Guid>>();

                                    var versionIdParam = new MySqlParameter("@versionId", MySqlDbType.String);
                                    versionIdParam.Value = getGuidForMySql(versionId.Value);

                                    using (var cmd = conn.CreateCommand())
                                    {
                                        cmd.Transaction = transaction;
                                        cmd.Parameters.Add(versionIdParam);
                                        cmd.CommandText = @"

	                                            SELECT 
		                                            (SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('BCDF57700CCC5941969D7F7F023E3277') AND DataObjectid = d.id) AS `sequence`,
		                                            (SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('BED83305EE31CB4C937CA2EC668FD4C5') AND DataObjectid = d.id) AS `elapsedTime`,
		                                            (SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('FCF38A5D8F24DE45999F4B696ED146A6') AND DataObjectid = d.id) AS `segmentGuid`
	                                            FROM DataObjects d
	                                            INNER JOIN (
		                                            SELECT 
		                                               `value` AS `rundown_collection_id`, 
		                                               UNHEX( 
			                                            CONCAT(	
				                                            SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 7, 2),
				                                            SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 5, 2),
				                                            SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 3, 2),
				                                            SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 1, 2),
				                                            SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 11, 2),
				                                            SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 9, 2),
				                                            SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 15, 2),
				                                            SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 13, 2),
				                                            SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 17, 17)
			                                            )
		                                               ) AS `rundown_id`,
		                                               UNHEX( 
			                                            CONCAT(	
				                                            SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 7, 2),
				                                            SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 5, 2),
				                                            SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 3, 2),
				                                            SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 1, 2),
				                                            SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 11, 2),
				                                            SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 9, 2),
				                                            SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 15, 2),
				                                            SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 13, 2),
				                                            SUBSTRING(UPPER(REPLACE(LEFT(`value`,36), '-', '')), 17, 17)
			                                            )
		                                               ) AS `rundown_silo`
		                                            FROM Fields
		                                            WHERE FieldTypeid = UNHEX('13789E25C11B6D4C9881F0D2F8097B23') AND DataObjectid = UNHEX(@versionId)
	                                            ) r ON d.Collectionsilo = r.`rundown_silo` AND d.Collectionid = r.`rundown_id` AND d.`status` = 1

                                        ";

                                        using (var result = cmd.ExecuteReader())
                                        {
                                            while (result.Read())
                                            {
                                                var sequence = result.IsDBNull(0) ? null : result.GetStringLoose(0);
                                                var elapsedTime = result.IsDBNull(1) ? null : result.GetStringLoose(1);
                                                var segmentGuid = new Guid(result.GetStringLoose(2));

                                                rundownList.Add(new Tuple<string, string, Guid>(sequence, elapsedTime, segmentGuid));
                                            }
                                        }
                                    }

                                    using (var cmd = conn.CreateCommand())
                                    {
                                        cmd.Transaction = transaction;

                                        var versionCollectionSiloParam = new MySqlParameter("@versionCollectionSilo", MySqlDbType.VarString);
                                        versionCollectionSiloParam.Value = getGuidForMySql(new Guid("7817cbdf-1de3-47b5-a952-c189b4a3a071"));

                                        var versionCollectionIdParam = new MySqlParameter("@versionCollectionId", MySqlDbType.VarString);
                                        versionCollectionIdParam.Value = getGuidForMySql(versionsCollectionId.Value);

                                        cmd.Parameters.Add(versionCollectionSiloParam);
                                        cmd.Parameters.Add(versionCollectionIdParam);

                                        cmd.CommandText = @"SELECT CAST(COUNT(*) + 1 AS UNSIGNED)
                                                            FROM `DataObjects` 
                                                            WHERE `Collectionsilo` = UNHEX( @versionCollectionSilo ) 
                                                            AND `CollectionId` = UNHEX( @versionCollectionId )";

                                        using (var result = cmd.ExecuteReader())
                                        {
                                            if (result.Read())
                                            {
                                                autoIncrementVersionId = result.GetInt32(0);
                                            }
                                        }
                                    }

                                    versionId = Guid.NewGuid(); // assign new version id since we are not pointing to supplied version just copying from it
                                    samId = string.Format("{0:000}{1:0000}{2:0000}{3:000}D{4:000}", seriesId, seasonNum, episodeNumber, Convert.ToInt32(platformId), autoIncrementVersionId.Value);

                                    //version record.
                                    doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(versionId.Value), "7533E3690440C243A50F957B13280E5D", getGuidForMySql(versionsCollectionId.Value), username.Replace("'", "''")));
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "6791DDBBAFED11EAA41E121E89D0A793", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + autoIncrementVersionId.Value.ToString() + "'")); //VersionID = auto - increment
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "875B583FB66E56458BD72BFE99E104A2", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'1'")); //fVersionType = 'Episode'
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "B8F057734EC8FE4A863BA984FE1F1D57", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + episodeId.ToString() + "'")); //CollectionID = Collection / CollectionID( from b)
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "59F19B82ADD482479B4AD09516ED36F6", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "NULL")); //fOriginalAudioID
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "5C8C283B70E7F84784FA175172D5F9FF", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "NULL")); //fOriginalVideoID
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "262AB8EC5D664F448C2A66ADB1156126", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + distroId.ToString() + "'")); //DistributionID = Distribution / DistributionID
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "7A07F5B8C0BBD046BA4E34421AE8B876", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + samId + "'")); //SAMID = Distribution / SAMID
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "44CFE435BD0C6C4291E8DBF548990271", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'3'")); //VersionStatus = “New”
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "95F6B131614CDA4B96E5F9A288780AF3", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + notes + "'")); //fTechNotes
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "C8654165B9B511EAA41E121E89D0A793", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + distributorGuid + "'")); //fDistributor
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "8BEFB308B9B611EAA41E121E89D0A793", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + platformId + "'")); //fPlatform
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "026FC1493B72E6D0C5E3B05C7893C096", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'[" + string.Join(",", languageIds) + "]'")); //Language = Collection / Language
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "048FB605193F11EBA41E121E89D0A793", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'true'")); //fIgnore
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "35E2FBF71EBC11EBA41E121E89D0A793", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + DateTime.Now.ToString("yyyy-MM-dd H:mm:ss") + "'")); //fSortByDate

                                    // create rundown collection and segment containers if any exist
                                    if (rundownList.Count > 0)
                                    {
                                        // create new rundown collection
                                        var rundownCollectionId = Guid.NewGuid();

                                        collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(rundownCollectionId)));

                                        foreach (var rundown in rundownList)
                                        {
                                            // for each rundown segment create data object using rundown collection id & fields
                                            var rundownId = Guid.NewGuid();

                                            doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(rundownId), "D84E44D8DCBC484FA664BD513030E323", getGuidForMySql(rundownCollectionId), username.Replace("'", "''")));
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "CE82DAFE3D83154490B7A3E558C39663", getGuidForMySql(rundownId), getGuidForMySql(Guid.NewGuid()), "NULL")); //id
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "EC0D6AA393A2524B82E98B4F70E25020", getGuidForMySql(rundownId), getGuidForMySql(Guid.NewGuid()), "NULL")); //lastModified
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "BCDF57700CCC5941969D7F7F023E3277", getGuidForMySql(rundownId), getGuidForMySql(Guid.NewGuid()), "'" + rundown.Item1 + "'")); //sequence
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "BED83305EE31CB4C937CA2EC668FD4C5", getGuidForMySql(rundownId), getGuidForMySql(Guid.NewGuid()), "'" + rundown.Item2 + "'")); //elapsedTime
                                            fieldsToCreate.Add(string.Format(fieldCreateProto, "FCF38A5D8F24DE45999F4B696ED146A6", getGuidForMySql(rundownId), getGuidForMySql(Guid.NewGuid()), "'" + rundown.Item3.ToString() + "'")); //segmentGuid
                                        }

                                        // update version rundown field with silo_id value
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "13789E25C11B6D4C9881F0D2F8097B23", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'7817cbdf-1de3-47b5-a952-c189b4a3a071_" + rundownCollectionId.ToString() + "'")); //fRundown
                                    }
                                    else
                                    {
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, "13789E25C11B6D4C9881F0D2F8097B23", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "NULL")); //fRundown
                                    }
                                }
                                else if (versionId.HasValue)
                                {
                                    using (var cmd = conn.CreateCommand())
                                    {
                                        cmd.Transaction = transaction;

                                        var versionIdParam = new MySqlParameter("@versionId", MySqlDbType.VarString);
                                        versionIdParam.Value = getGuidForMySql(versionId.Value);

                                        cmd.Parameters.Add(versionIdParam);

                                        cmd.CommandText = @"

                                                            SELECT
                                                            fVersionSamId.`value`
                                                            FROM DataObjects dataObjs
                                                            LEFT OUTER JOIN `Fields` fVersionSamId ON fVersionSamId.FieldTypeid = UNHEX('7A07F5B8C0BBD046BA4E34421AE8B876') and fVersionSamId.DataObjectid = dataObjs.id
                                                            WHERE dataObjs.id = UNHEX(@versionId);

                                        ";

                                        using (var result = cmd.ExecuteReader())
                                        {
                                            if (result.Read())
                                            {
                                                samId = result.GetStringLoose(0);
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    int autoIncrementVersionId = 1;

                                    versionsCollectionId = Guid.NewGuid();

                                    collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(versionsCollectionId.Value)));
                                    fieldsToUpdate.Add(string.Format(fieldUpdateProto, "7817cbdf-1de3-47b5-a952-c189b4a3a071_" + versionsCollectionId.ToString(), "C691F2EC93BFB5429891DEED0C27A560", getGuidForMySql(episodeId)));

                                    versionId = Guid.NewGuid(); // assign new version id since we are not pointing to supplied version just copying from it
                                    samId = string.Format("{0:000}{1:0000}{2:0000}{3:000}D{4:000}", seriesId, seasonNum, episodeNumber, Convert.ToInt32(platformId), autoIncrementVersionId);

                                    //version record.
                                    doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(versionId.Value), "7533E3690440C243A50F957B13280E5D", getGuidForMySql(versionsCollectionId.Value), username.Replace("'", "''")));
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "6791DDBBAFED11EAA41E121E89D0A793", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + autoIncrementVersionId.ToString() + "'")); //VersionID = auto - increment
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "875B583FB66E56458BD72BFE99E104A2", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'1'")); //fVersionType = 'Episode'
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "B8F057734EC8FE4A863BA984FE1F1D57", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + episodeId.ToString() + "'")); //CollectionID = Collection / CollectionID( from b)
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "59F19B82ADD482479B4AD09516ED36F6", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "NULL")); //fOriginalAudioID
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "5C8C283B70E7F84784FA175172D5F9FF", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "NULL")); //fOriginalVideoID
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "262AB8EC5D664F448C2A66ADB1156126", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + distroId.ToString() + "'")); //DistributionID = Distribution / DistributionID
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "7A07F5B8C0BBD046BA4E34421AE8B876", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + samId + "'")); //SAMID = Distribution / SAMID
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "44CFE435BD0C6C4291E8DBF548990271", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'3'")); //VersionStatus = “New”
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "95F6B131614CDA4B96E5F9A288780AF3", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + notes + "'")); //fTechNotes
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "C8654165B9B511EAA41E121E89D0A793", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + distributorGuid + "'")); //fDistributor
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "8BEFB308B9B611EAA41E121E89D0A793", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + platformId + "'")); //fPlatform
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "026FC1493B72E6D0C5E3B05C7893C096", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'[" + string.Join(",", languageIds) + "]'")); //Language = Collection / Language
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "048FB605193F11EBA41E121E89D0A793", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'true'")); //fIgnore
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "35E2FBF71EBC11EBA41E121E89D0A793", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'" + DateTime.Now.ToString("yyyy-MM-dd H:mm:ss") + "'")); //fSortByDate

                                    var rundownCollectionId = Guid.NewGuid();

                                    collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(rundownCollectionId)));
                                    fieldsToCreate.Add(string.Format(fieldCreateProto, "13789E25C11B6D4C9881F0D2F8097B23", getGuidForMySql(versionId.Value), getGuidForMySql(Guid.NewGuid()), "'7817cbdf-1de3-47b5-a952-c189b4a3a071_" + rundownCollectionId.ToString() + "'")); //fRundown
                                }

                                // check if distro collection exists, create if it doesn't
                                if (!distributionsCollectionId.HasValue)
                                {
                                    distributionsCollectionId = Guid.NewGuid();

                                    collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(distributionsCollectionId.Value)));
                                    fieldsToUpdate.Add(string.Format(fieldUpdateProto, "7817cbdf-1de3-47b5-a952-c189b4a3a071_" + distributionsCollectionId.ToString(), "DFC2C96FD4B97F49B1864692618D462B", getGuidForMySql(episodeId)));
                                }

                                // distribution record always needs to be created
                                doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(distroId), "0DB1A08D3B25F8448A18796C84F6638C", getGuidForMySql(distributionsCollectionId.Value), username.Replace("'", "''")));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "C091C814315918438E9794840C59226A", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'" + identity + "'")); //i.DistributionID = auto - increment
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "14987ACDDD25684D90244B622148C14C", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'" + internalOrderIdEscaped + "'")); //fInternalOrderID
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "DFFB1E5EF7A311EAA41E121E89D0A793", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fpackageTitle
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "AC44302C7C8317418966BF74694E47D7", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionTitle
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "BD83EDF4BCF6B04180CD42C8B6F2A7E1", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'" + DateTime.Now.ToShortDateString() + "'")); //ii.OrderDate = CurDate
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "8AC5CE4A6F3CDA46961D193FCEA1B0CB", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionDate
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "44973584A650834EB1468072E7B22C2B", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'" + collectionType + "'")); //iii.DistributionType = “Episode”
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "82C0BC5C2B545C4E842673D13A8D926E", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'1'")); //iv.DistributionStatus = “New Order”
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "3A2788FEBF4DBF42B9C76E9C1D637E1F", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'" + platformId + "'")); //v.Platform = Season / OriginalUsePlatform
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "1A5F6742FE4B2B4C81BF71E6DA94D9B2", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'" + distributorGuid + "'")); //vi.Distributor = Season / OriginalDistributor
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "D6B98A6AEC250F4AB2168772F9E2678C", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'" + seriesGuid.ToString() + "'")); //vii.Series = Season / Series
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "DF575DBB6EEB4147911547F9DAF295AA", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'" + seasonNum.ToString() + "'")); //viii.Season = Season / Season
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "D88E5E77459B72479B15296DAFAB7477", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'" + episodeNumber.ToString() + "'")); //ix.EpisodeNumber = Season /
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "F247BB3CD4BA104F93F87039E0FB2858", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fExternalEpisode
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "943424B3FDAA0C43A0CACFEBE199325F", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "'" + samId + "'")); //fSAMID
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "66BAD7F928A0A6488164442009AC2677", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fFirstAirOrPublishDate
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "7AD01673D28BC94DB5F2125D032A0672", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionEndDate
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "24242F15B7E8F44E82647F031A9D5B98", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionNotes
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "EE77ED66E87A11EAA41E121E89D0A793", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fEpisodeTitle
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "E9278FD5E87A11EAA41E121E89D0A793", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fNumberOfSegments
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "A893FB16B7E911EAA41E121E89D0A793", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fRuntime
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "3711D4D9FE9211EAA41E121E89D0A793", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fCompletionDate
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "F75FFCC0DB5011EAA41E121E89D0A793", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fPackage
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "C6BDFF9D805411EBAC3D12FB3F6016FB", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fTechNotes
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "D1D217EF805411EBAC3D12FB3F6016FB", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fLanguages
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "A4890AC67D72EE75888C965FEFF39D05", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fDistributionLegalNotes
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "ADF099AFF2753F782066B9EE09517D92", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fKeywords
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "869C906242D3984B09CA1A406647B25D", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fSynopsis
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "03338F5320230C98408F5EB4319025DA", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fSummary
                                fieldsToCreate.Add(string.Format(fieldCreateProto, "5CCCE22CF13BBF1F27169732BDC83FA5", getGuidForMySql(distroId), getGuidForMySql(Guid.NewGuid()), "NULL")); //fCollectionNotes

                                using (var cmd = conn.CreateCommand())
                                {
                                    var updateEpisodeModified = string.Format("\nUPDATE DataObjects SET `Modified` = utc_timestamp(), `ModifiedBy` = '{0}' WHERE id = UNHEX('{1}');", username.Replace("'", "''"), getGuidForMySql(episodeId));

                                    cmd.CommandText = (collectionsToCreate.Count > 0 ? string.Format(collectionCreateHeader, string.Join(",\n", collectionsToCreate)) : "") +
                                                      string.Format(doCreateHeader, string.Join(",\n", doObjectsToCreate)) +
                                                      string.Format(fieldCreateHeader, string.Join(",\n", fieldsToCreate)) +
                                                      string.Join("\n", fieldsToUpdate) +
                                                      updateEpisodeModified;

                                    cmd.ExecuteNonQuery();
                                }

                                exception = null;
                                transaction.Commit();
                                return true;
                            }
                            else
                            {
                                exception = new Exception("Unable to assign distribution identity");
                                transaction.Rollback();
                                return false;
                            }
                        }
                        else
                        {
                            exception = new Exception("Unable to find seasonId && seriesGuid && seriesId && distributorId && episodeNumber");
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
