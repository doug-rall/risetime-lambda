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
        public string DeleteDistributions(List<Guid> ids, string user)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();

                string retValue = null;

                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    foreach (var id in ids)
                    {
                        if (retValue == null)
                        {
                            var versionId = Guid.Empty;

                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.Transaction = transaction;

                                var idParam = new MySqlParameter("@id", MySqlDbType.String);
                                idParam.Value = getGuidForMySql(id);
                                cmd.Parameters.Add(idParam);

                                cmd.CommandText = TableFields.Format(@"


                                    SELECT v.version_id,
	                                       COUNT(fDistributionSamId.id) AS matches
                                    FROM (
	                                    SELECT d.id AS version_id, 
		                                       fDistributionSamId.`value` AS sam_id
	                                    FROM Fields fDistributionSamId 
	                                    INNER JOIN Fields fVersionSamId ON fVersionSamId.`value` = fDistributionSamId.`value`
		                                    AND fVersionSamId.FieldTypeid = UNHEX('<%Version.SAMID.MySql%>')
	                                    INNER JOIN DataObjects d ON fVersionSamId.DataObjectid = d.id AND d.`status` = 1
	                                    WHERE fDistributionSamId.FieldTypeid = UNHEX('<%Distribution.SAMID.MySql%>')
		                                    AND fDistributionSamId.DataObjectid = UNHEX(@id)
                                    ) v
                                    LEFT JOIN Fields fDistributionSamId ON v.sam_id = fDistributionSamId.`value`
	                                    AND fDistributionSamId.FieldTypeid = UNHEX('<%Distribution.SAMID.MySql%>')
                                        AND fDistributionSamId.DataObjectid != UNHEX(@id)
                                    GROUP BY v.version_id;


                                ");

                                using (var result = cmd.ExecuteReader())
                                {
                                    if (result.Read())
                                    {
                                        if (!result.IsDBNull(0))
                                        {
                                            if (result.GetInt32(1) == 0)
                                            {
                                                versionId = result.GetGuid(0);
                                            }
                                        }
                                    }
                                }
                            }

                            if (versionId != Guid.Empty)
                            {
                                //CREATE TABLE IF NOT EXISTS `DeletedVersions` (
                                // `id` varbinary(16),
                                // `SES_Item_Id` text, 
                                // `SES_Language` text, 
                                // `SES_Series` text, 
                                // `SES_Prod_Season` text, 
                                // `SES_Show_No` text,
                                // `SES_Prod_Dist_Type` text, 
                                // `SES_Title` text, 
                                // `Modified` datetime,
                                // `ModifiedBy` varchar(128),
                                // `Created` datetime,
                                // `CreatedBy` varchar(128),
                                // `Deleted` datetime,
                                // `DeletedBy` varchar(128),
                                // PRIMARY KEY(`id`)
                                //);

                                using (var cmd = conn.CreateCommand())
                                {
                                    var idParam = new MySqlParameter("@id", MySqlDbType.String);
                                    idParam.Value = getGuidForMySql(versionId);
                                    cmd.Parameters.Add(idParam);

                                    var userParam = new MySqlParameter("@user", MySqlDbType.String);
                                    userParam.Value = user;
                                    cmd.Parameters.Add(userParam);

                                    cmd.Transaction = transaction;
                                    cmd.CommandText = TableFields.Format(@"
                                        INSERT INTO DeletedVersions
                                        (`id`,
                                        `SES_Item_Id`,
                                        `SES_Language`,
                                        `SES_Series`,
                                        `SES_Prod_Season`,
                                        `SES_Show_No`,
                                        `SES_Prod_Dist_Type`,
                                        `SES_Title`,
                                        `Modified`,
                                        `ModifiedBy`,
                                        `Created`,
                                        `CreatedBy`,
                                        `Deleted`,
                                        `DeletedBy`)
                                        SELECT
	                                        ver.id,
	                                        fSamId.`value` as `SES_Item_Id`,
                                            REPLACE(IF(REPLACE(REPLACE(GetLanguageNames(IF(REPLACE(REPLACE(fLanguageId.`value`, ']', ''), '[', '') != '', REPLACE(REPLACE(fLanguageId.`value`, ']', ''), '[', ''), NULL)), ']', ''), '[', '') != '', REPLACE(REPLACE(GetLanguageNames(IF(REPLACE(REPLACE(fLanguageId.`value`, ']', ''), '[', '') != '', REPLACE(REPLACE(fLanguageId.`value`, ']', ''), '[', ''), NULL)), ']', ''), '[', ''), NULL), '""', '') as `SES_Language`,
	                                        fSeriesName.`value` as `SES_Series`,
	                                        fEpSeason.`value` as `SES_Prod_Season`,
	                                        fEpShowNo.`value` as `SES_Show_No`,
                                            Platforms.`value` as `SES_Prod_Dist_Type`,
	                                        fEpTitle.`value` as `SES_Title`,
	                                        ver.Modified,
	                                        ver.ModifiedBy,
	                                        ver.Created,
	                                        ver.CreatedBy,
	                                        utc_timestamp() AS `Deleted`,
                                            @user AS `DeletedBy`
                                        FROM DataObjects ver
                                        LEFT JOIN Fields fEpVersion ON ver.collection = fEpVersion.`value` AND fEpVersion.FieldTypeid = UNHEX('<%Episode.Versions.MySql%>')
                                        LEFT JOIN Fields fEpSeries ON fEpVersion.DataObjectid = fEpSeries.DataObjectid AND fEpSeries.FieldTypeid = UNHEX('<%Episode.Series.MySql%>')
                                        LEFT JOIN Fields fSeriesName ON fEpSeries.`value` = fSeriesName.DotNetDataObjectid AND fSeriesName.FieldTypeid = UNHEX('3E2C0B70CA7A11E9BF57129D27A4875A')
                                        LEFT JOIN Fields fEpSeason ON fEpVersion.DataObjectid = fEpSeason.DataObjectid AND fEpSeason.FieldTypeid = UNHEX('<%Episode.Season.MySql%>')
                                        LEFT JOIN Fields fEpShowNo ON fEpVersion.DataObjectid = fEpShowNo.DataObjectid AND fEpShowNo.FieldTypeid = UNHEX('<%Episode.ShowNumber.MySql%>')
                                        LEFT JOIN Fields fEpTitle ON fEpVersion.DataObjectid = fEpTitle.DataObjectid AND fEpTitle.FieldTypeid = UNHEX('<%Episode.Title.MySql%>')
                                        LEFT JOIN Fields fPlatformId ON ver.id = fPlatformId.DataObjectid AND fPlatformId.FieldTypeid = UNHEX('<%Version.Platform.MySql%>')
                                        LEFT JOIN KeyValuePair Platforms ON fPlatformId.`value` = Platforms.`key` AND Platforms.setId = UNHEX('46AAA7D49F21F8498BD6A0D09A0A90F4')
                                        LEFT JOIN Fields fLanguageId ON ver.id = fLanguageId.DataObjectid AND fLanguageId.FieldTypeid = UNHEX('<%Version.Language.MySql%>')
                                        LEFT JOIN Fields fSamId ON ver.id = fSamId.DataObjectid AND fSamId.FieldTypeid = UNHEX('<%Version.SAMID.MySql%>')
                                        WHERE ver.templateId = UNHEX('<%Version.DataObjectType.MySql%>') AND ver.id = UNHEX( @id )
                                    ");

                                    cmd.ExecuteNonQuery();
                                }

                                retValue = DeleteDataObject(conn, transaction, versionId, false);
                            }

                            if (retValue == null)
                            {
                                retValue = DeleteDataObject(conn, transaction, id, false);
                            }
                        }
                    }

                    if (retValue == null)
                    {
                        transaction.Commit();
                    }
                    else
                    {
                        transaction.Rollback();
                    }

                    return retValue;
                }
            }
        }

        public List<DeletionResult> DeleteDistributionsWithChecks(List<Guid> distributionIds, string user)
        {
            var results = new List<DeletionResult>();

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {

                        string query = TableFields.Format(string.Format(@"

                            SELECT 
                                v.version_id,
                                v.sam_id,
                                COUNT(d.id) AS rundown_cnt,
                                COUNT(fDistSamIdOther.id) AS distro_matches,
                                v.dist_id AS distribution_id
                            FROM (
                                SELECT 
                                    fDistSamId.DataObjectid AS dist_id,
                                    d.id AS version_id,
                                    fDistSamId.`value` AS sam_id
                                FROM Fields fDistSamId
                                INNER JOIN Fields fVersionSamId 
                                    ON fVersionSamId.`value` = fDistSamId.`value`
                                    AND fVersionSamId.FieldTypeid = UNHEX('<%Version.SAMID.MySql%>')
                                INNER JOIN DataObjects d 
                                    ON fVersionSamId.DataObjectid = d.id AND d.`status` = 1
                                WHERE fDistSamId.FieldTypeid = UNHEX('<%Distribution.SAMID.MySql%>')
                                  AND fDistSamId.DataObjectid IN ({0})
                            ) v
                            LEFT JOIN Fields fVersionRundown 
                                ON v.version_id = fVersionRundown.DataObjectid 
                                AND fVersionRundown.FieldTypeid = UNHEX('<%Version.Rundown.MySql%>')
                            LEFT JOIN DataObjects d 
                                ON fVersionRundown.`value` = d.collection 
                                AND d.`status` = 1
                            LEFT JOIN Fields fDistSamIdOther 
                                ON v.sam_id = fDistSamIdOther.`value`
                                AND fDistSamIdOther.FieldTypeid = UNHEX('<%Distribution.SAMID.MySql%>')
                                AND fDistSamIdOther.DataObjectid NOT IN ({0})
                            GROUP BY v.version_id, v.sam_id, v.dist_id;

                        ", string.Join(",", distributionIds.Select(id => $"UNHEX('{id:N}')"))));

                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.CommandText = query;

                            using (var reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    var distributionId = reader.GetGuid("distribution_id");
                                    var rundownCount = reader.GetInt32("rundown_cnt");
                                    var distroMatches = reader.GetInt32("distro_matches");
                                    var versionId = reader.GetGuid("version_id");

                                    if (rundownCount > 0)
                                    {
                                        results.Add(new DeletionResult
                                        {
                                            Id = distributionId,
                                            Success = false,
                                            Message = "Has rundowns"
                                        });
                                    }
                                    else if (distroMatches > 0)
                                    {
                                        // Delete only the distribution
                                        DeleteDataObject(conn, transaction, distributionId, false);
                                        results.Add(new DeletionResult
                                        {
                                            Id = distributionId,
                                            Success = true,
                                            Message = "Shared version, version retained"
                                        });
                                    }
                                    else
                                    {
                                        // Delete distribution, version, and rundown
                                        DeleteDataObject(conn, transaction, versionId, false);
                                        DeleteDataObject(conn, transaction, distributionId, false);
                                        results.Add(new DeletionResult
                                        {
                                            Id = distributionId,
                                            Success = true,
                                            Message = ""
                                        });
                                    }
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw ex;
                    }
                }
            }

            return results;
        }

        public List<DeletionResult> DeleteDistributionsWithChecks2(List<Guid> ids, string user)
        {
            var results = new List<DeletionResult>();

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        foreach (var id in ids)
                        {
                            Guid? versionId = null;
                            int matchCount = 0;
                            bool hasRundownData = false;

                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.Transaction = transaction;

                                var idParam = new MySqlParameter("@id", MySqlDbType.String) { Value = getGuidForMySql(id) };
                                cmd.Parameters.Add(idParam);

                                cmd.CommandText = TableFields.Format(@"
                            SELECT v.version_id,
                                   COUNT(fDistributionSamId.id) AS matches,
                                   EXISTS (
                                       SELECT 1
                                       FROM Fields fRundown
                                       WHERE fRundown.FieldTypeid = UNHEX('<%Version.Rundown.MySql%>')
                                         AND fRundown.DataObjectid = v.version_id
                                   ) AS hasRundownData
                            FROM (
                                SELECT d.id AS version_id,
                                       fDistributionSamId.`value` AS sam_id
                                FROM Fields fDistributionSamId 
                                INNER JOIN Fields fVersionSamId ON fVersionSamId.`value` = fDistributionSamId.`value`
                                    AND fVersionSamId.FieldTypeid = UNHEX('<%Version.SAMID.MySql%>')
                                INNER JOIN DataObjects d ON fVersionSamId.DataObjectid = d.id AND d.`status` = 1
                                WHERE fDistributionSamId.FieldTypeid = UNHEX('<%Distribution.SAMID.MySql%>')
                                  AND fDistributionSamId.DataObjectid = UNHEX(@id)
                            ) v
                            LEFT JOIN Fields fDistributionSamId ON v.sam_id = fDistributionSamId.`value`
                                AND fDistributionSamId.FieldTypeid = UNHEX('<%Distribution.SAMID.MySql%>')
                                AND fDistributionSamId.DataObjectid != UNHEX(@id)
                            GROUP BY v.version_id;");

                                using (var result = cmd.ExecuteReader())
                                {
                                    if (result.Read())
                                    {
                                        versionId = result.IsDBNull(0) ? (Guid?)null : result.GetGuid(0);
                                        matchCount = result.GetInt32(1);
                                        hasRundownData = result.GetBoolean(2);
                                    }
                                }
                            }

                            if (matchCount > 0)
                            {
                                results.Add(new DeletionResult
                                {
                                    Id = id,
                                    Success = false,
                                    Message = "Distribution has matching versions."
                                });
                                continue;
                            }

                            if (hasRundownData)
                            {
                                results.Add(new DeletionResult
                                {
                                    Id = id,
                                    Success = false,
                                    Message = "Version has associated rundown data."
                                });
                                continue;
                            }

                            if (versionId.HasValue)
                            {
                                // Archive the version
                                using (var cmd = conn.CreateCommand())
                                {
                                    cmd.Transaction = transaction;

                                    var versionIdParam = new MySqlParameter("@id", MySqlDbType.String) { Value = getGuidForMySql(versionId.Value) };
                                    var userParam = new MySqlParameter("@user", MySqlDbType.String) { Value = user };

                                    cmd.Parameters.Add(versionIdParam);
                                    cmd.Parameters.Add(userParam);

                                    cmd.CommandText = TableFields.Format(@"
                                INSERT INTO DeletedVersions
                                (`id`, `Deleted`, `DeletedBy`)
                                SELECT id, UTC_TIMESTAMP(), @user
                                FROM DataObjects
                                WHERE id = UNHEX(@id);");

                                    cmd.ExecuteNonQuery();
                                }

                                // Delete the version
                                var deleteResult = DeleteDataObject(conn, transaction, versionId.Value, false);

                                if (!string.IsNullOrEmpty(deleteResult))
                                {
                                    results.Add(new DeletionResult
                                    {
                                        Id = id,
                                        Success = false,
                                        Message = deleteResult
                                    });
                                    continue;
                                }
                            }

                            // Delete the distribution
                            var distributionDeleteResult = DeleteDataObject(conn, transaction, id, false);
                            if (string.IsNullOrEmpty(distributionDeleteResult))
                            {
                                results.Add(new DeletionResult
                                {
                                    Id = id,
                                    Success = true,
                                    Message = "Deleted successfully."
                                });
                            }
                            else
                            {
                                results.Add(new DeletionResult
                                {
                                    Id = id,
                                    Success = false,
                                    Message = distributionDeleteResult
                                });
                            }
                        }

                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        results.Add(new DeletionResult
                        {
                            Id = Guid.Empty, // Or some identifier for the batch
                            Success = false,
                            Message = $"Transaction failed: {ex.Message}"
                        });
                    }
                }
            }

            return results;
        }
    }
}
