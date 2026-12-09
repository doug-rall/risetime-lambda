using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public string DeleteEpisode(Guid id, string user)
        {
            //just delete data object and collections with that do id
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        Guid? rundown_id = null;
                        Guid? rundown_silo = null;
                        Guid? versions_id = null;
                        Guid? versions_silo = null;
                        Guid? distributions_id = null;
                        Guid? distributions_silo = null;

                        using (var cmd = conn.CreateCommand())
                        {
                            var dotnetidParam = new MySqlParameter("@id", MySqlDbType.String);
                            dotnetidParam.Value = getGuidForMySql(id);
                            cmd.Parameters.Add(dotnetidParam);

                            cmd.Transaction = transaction;
                            cmd.CommandText = TableFields.Format(@"

                                SELECT fRundownId.`value`,
                                       fVersionsId.`value`,
                                       fDistributionsId.`value`
                                FROM DataObjects d
                                LEFT JOIN Fields fRundownId ON d.id = fRundownId.DataObjectid AND fRundownId.FieldTypeid = UNHEX('<%Episode.Rundown.MySql%>')
                                LEFT JOIN Fields fVersionsId ON d.id = fVersionsId.DataObjectid AND fVersionsId.FieldTypeid = UNHEX('<%Episode.Versions.MySql%>')
                                LEFT JOIN Fields fDistributionsId ON d.id = fDistributionsId.DataObjectid AND fDistributionsId.FieldTypeid = UNHEX('<%Episode.Distributions.MySql%>')
                                WHERE d.templateId = UNHEX('<%Episode.DataObjectType.MySql%>') AND d.id = UNHEX( @id );

                            ");

                            using (var result = cmd.ExecuteReader())
                            {
                                if (result.Read())
                                {
                                    if (!result.IsDBNull(0))
                                    {
                                        var kc = result.GetStringLoose(0);
                                        var usides = kc.Split('_');

                                        if (usides.Length == 2)
                                        {
                                            if (Guid.TryParse(usides[0], out Guid gSilo) && Guid.TryParse(usides[1], out Guid gId))
                                            {
                                                rundown_id = gId;
                                                rundown_silo = gSilo;
                                            }
                                        }
                                    }

                                    if (!result.IsDBNull(1))
                                    {
                                        var kc = result.GetStringLoose(1);
                                        var usides = kc.Split('_');

                                        if (usides.Length == 2)
                                        {
                                            if (Guid.TryParse(usides[0], out Guid gSilo) && Guid.TryParse(usides[1], out Guid gId))
                                            {
                                                versions_id = gId;
                                                versions_silo = gSilo;
                                            }
                                        }
                                    }

                                    if (!result.IsDBNull(2))
                                    {
                                        var kc = result.GetStringLoose(2);
                                        var usides = kc.Split('_');

                                        if (usides.Length == 2)
                                        {
                                            if (Guid.TryParse(usides[0], out Guid gSilo) && Guid.TryParse(usides[1], out Guid gId))
                                            {
                                                distributions_id = gId;
                                                distributions_silo = gSilo;
                                            }
                                        }
                                    }
                                }
                            }
                        }

                        string retVal = null;

                        if (retVal == null && rundown_id.HasValue && rundown_silo.HasValue)
                        {
                            retVal = DeleteDataObjectCollection(conn, transaction, rundown_silo.Value, rundown_id.Value, false);
                        }

                        if (retVal == null && versions_id.HasValue && versions_silo.HasValue)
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
                                idParam.Value = getGuidForMySql(versions_id.Value);
                                cmd.Parameters.Add(idParam);

                                var siloParam = new MySqlParameter("@silo", MySqlDbType.String);
                                siloParam.Value = getGuidForMySql(versions_silo.Value);
                                cmd.Parameters.Add(siloParam);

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
                                        WHERE ver.templateId = UNHEX('<%Version.DataObjectType.MySql%>') AND ver.Collectionid = UNHEX( @id ) AND ver.Collectionsilo = UNHEX( @silo );
                                    ");

                                cmd.ExecuteNonQuery();
                            }

                            retVal = DeleteDataObjectCollection(conn, transaction, versions_silo.Value, versions_id.Value, false);
                        }

                        if (retVal == null && distributions_id.HasValue && distributions_silo.HasValue)
                        {
                            retVal = DeleteDataObjectCollection(conn, transaction, distributions_silo.Value, distributions_id.Value, false);
                        }

                        if (retVal == null)
                        {
                            retVal = DeleteDataObject(conn, transaction, id, true);
                        }
                        else
                        {
                            transaction.Rollback();
                        }

                        return retVal;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return ex.Message + ex.StackTrace;
                    }
                }
            }
        }

        public List<DeletionResult> DeleteEpisodes(List<Guid> ids, string user)
        {
            if (ids == null || ids.Count == 0)
            {
                return new List<DeletionResult>();
            }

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
                            // Step 1: Retrieve episode details
                            var episodeData = GetEpisodeData(conn, transaction, id);

                            // Prepare to hold results for this episode
                            var episodeResult = new DeletionResult
                            {
                                Id = id,
                                Success = true,
                                Title = episodeData.Title,
                                Message = ""
                            };

                            string retVal;

                            // Step 2: Delete associated rundowns
                            if (episodeData.Rundown.HasValue)
                            {
                                retVal = DeleteDataObjectCollection(conn, transaction, episodeData.Rundown.Value.silo, episodeData.Rundown.Value.id, false);
                                if (retVal != null)
                                {
                                    episodeResult.Success = false;
                                    episodeResult.Message = $"Failed to delete rundown: {retVal}";
                                }
                            }

                            // Step 3: Archive and delete associated versions
                            if (episodeData.Versions.HasValue)
                            {
                                try
                                {
                                    archiveAndDeleteVersions(conn, transaction, new List<(Guid, Guid)> { episodeData.Versions.Value }, user);
                                }
                                catch (Exception ex)
                                {
                                    episodeResult.Success = false;
                                    episodeResult.Message = $"Failed to delete versions: {ex.Message}";
                                }
                            }

                            // Step 4: Delete associated distributions
                            if (episodeData.Distributions.HasValue)
                            {
                                retVal = DeleteDataObjectCollection(conn, transaction, episodeData.Distributions.Value.silo, episodeData.Distributions.Value.id, false);
                                if (retVal != null)
                                {
                                    episodeResult.Success = false;
                                    episodeResult.Message = $"Failed to delete distributions: {retVal}";
                                }
                            }

                            // Step 5: Delete the episode if all dependencies were successfully deleted
                            if (episodeResult.Success)
                            {
                                retVal = DeleteDataObject(conn, transaction, id, false);
                                if (retVal != null)
                                {
                                    episodeResult.Success = false;
                                    episodeResult.Message = $"Failed to delete episode: {retVal}";
                                }
                            }

                            // Add the result for this episode
                            results.Add(episodeResult);
                        }

                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        results.Add(new DeletionResult
                        {
                            Id = Guid.Empty,
                            Success = false,
                            Message = $"Error processing episodes: {ex.Message}"
                        });
                    }
                }
            }

            return results;
        }

        private (string Title, (Guid silo, Guid id)? Rundown, (Guid silo, Guid id)? Versions, (Guid silo, Guid id)? Distributions) GetEpisodeData(DbConnection conn, DbTransaction transaction, Guid id)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;

                cmd.CommandText = $@"
                    SELECT 
                        fEpisodeTitle.`value` AS Title,
                        fRundownId.`value` AS Rundown,
                        fVersionsId.`value` AS Versions,
                        fDistributionsId.`value` AS Distributions
                    FROM DataObjects d
                    LEFT JOIN Fields fRundownId ON d.id = fRundownId.DataObjectid AND fRundownId.FieldTypeid = UNHEX('<%Episode.Rundown.MySql%>')
                    LEFT JOIN Fields fVersionsId ON d.id = fVersionsId.DataObjectid AND fVersionsId.FieldTypeid = UNHEX('<%Episode.Versions.MySql%>')
                    LEFT JOIN Fields fDistributionsId ON d.id = fDistributionsId.DataObjectid AND fDistributionsId.FieldTypeid = UNHEX('<%Episode.Distributions.MySql%>')
                    LEFT JOIN Fields fEpisodeTitle ON d.id = fEpisodeTitle.DataObjectid AND fEpisodeTitle.FieldTypeid = UNHEX('<%Episode.Title.MySql%>')
                    WHERE d.id = UNHEX('{id:N}');
                ";

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        //string title = reader.IsDBNull(0) ? null : reader.GetStringLoose(0);
                        //var rundown = reader.IsDBNull(1) ? (Guid ?, Guid ?)null : parseKeyValue(reader.GetStringLoose(1));
                        //var versions = reader.IsDBNull(2) ? (Guid ?, Guid ?)null : parseKeyValue(reader.GetStringLoose(2));
                        //var distributions = reader.IsDBNull(3) ? (Guid ?, Guid ?)null : parseKeyValue(reader.GetStringLoose(3));

                        //return (title, rundown, versions, distributions);
                    }
                }
            }

            return (null, null, null, null);
        }

        public List<DeletionResult> DeleteEpisodes2(List<Guid> ids, string user)
        {
            if (ids == null || ids.Count == 0)
            {
                return null;
            }

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        // Prepare to hold all associated data to delete
                        var rundowns = new List<(Guid Silo, Guid Id)>();
                        var versions = new List<(Guid Silo, Guid Id)>();
                        var distributions = new List<(Guid Silo, Guid Id)>();

                        // Step 1: Gather associated data for all episode IDs
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;

                            var idList = string.Join(",", ids.Select(id => $"UNHEX('{getGuidForMySql(id)}')"));

                            cmd.CommandText = TableFields.Format($@"
                                SELECT 
                                    d.id,
                                    fRundownId.`value` AS Rundown,
                                    fVersionsId.`value` AS Versions,
                                    fDistributionsId.`value` AS Distributions,
                                    fEpisodeTitle.`value` AS Title
                                FROM DataObjects d
                                LEFT JOIN Fields fRundownId ON d.id = fRundownId.DataObjectid AND fRundownId.FieldTypeid = UNHEX('<%Episode.Rundown.MySql%>')
                                LEFT JOIN Fields fVersionsId ON d.id = fVersionsId.DataObjectid AND fVersionsId.FieldTypeid = UNHEX('<%Episode.Versions.MySql%>')
                                LEFT JOIN Fields fDistributionsId ON d.id = fDistributionsId.DataObjectid AND fDistributionsId.FieldTypeid = UNHEX('<%Episode.Distributions.MySql%>')
                                LEFT JOIN Fields fEpisodeTitle ON d.id = fEpisodeTitle.DataObjectid AND fEpisodeTitle.FieldTypeid = UNHEX('<%Episode.Title.MySql%>')
                                WHERE d.templateId = UNHEX('<%Episode.DataObjectType.MySql%>') AND d.id IN ({idList});
                            ");

                            using (var result = cmd.ExecuteReader())
                            {
                                while (result.Read())
                                {
                                    if (!result.IsDBNull(1)) // Rundown
                                    {
                                        var values = parseKeyValue(result.GetStringLoose(1));
                                        if (values.HasValue)
                                        {
                                            rundowns.Add(values.Value);
                                        }
                                    }

                                    if (!result.IsDBNull(2)) // Versions
                                    {
                                        var values = parseKeyValue(result.GetStringLoose(2));
                                        if (values.HasValue)
                                        {
                                            versions.Add(values.Value);
                                        }
                                    }

                                    if (!result.IsDBNull(3)) // Distributions
                                    {
                                        var values = parseKeyValue(result.GetStringLoose(3));
                                        if (values.HasValue)
                                        {
                                            distributions.Add(values.Value);
                                        }
                                    }
                                }
                            }
                        }

                        // Step 2: Delete associated rundowns
                        var retVal = DeleteDataObjectCollections(conn, transaction, rundowns, false);
                        if (retVal != null)
                        {
                            transaction.Rollback();
                            return new List<DeletionResult>()
                            {
                                new DeletionResult()
                                {
                                    Id = Guid.Empty,
                                    Success = false,
                                    Message = $"Error deleting rundowns {retVal}"
                                }
                            };
                        }

                        // Step 3: Archive and delete associated versions
                        archiveAndDeleteVersions(conn, transaction, versions, user);

                        // Step 4: Delete associated distributions
                        retVal = DeleteDataObjectCollections(conn, transaction, distributions, false);
                        if (retVal != null)
                        {
                            transaction.Rollback();
                            return new List<DeletionResult>()
                            {
                                new DeletionResult()
                                {
                                    Id = Guid.Empty,
                                    Success = false,
                                    Message = $"Error deleting distributions {retVal}"
                                }
                            };
                        }

                        // Step 5: Delete the episodes themselves
                        retVal = DeleteDataObjects(conn, transaction, ids, false);
                        if (retVal != null)
                        {
                            transaction.Rollback();
                            return new List<DeletionResult>()
                            {
                                new DeletionResult()
                                {
                                    Id = Guid.Empty,
                                    Success = false,
                                    Message = $"Error deleting episodes {retVal}"
                                }
                            };
                        }

                        transaction.Commit();
                        return new List<DeletionResult>()
                        {
                            new DeletionResult()
                            {
                                Id = Guid.Empty,
                                Success = false,
                                Message = ""
                            }
                        };
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        private (Guid Silo, Guid Id)? parseKeyValue(string value)
        {
            var parts = value.Split('_');
            if (parts.Length == 2 &&
                Guid.TryParse(parts[0], out Guid silo) &&
                Guid.TryParse(parts[1], out Guid id))
            {
                return (silo, id);
            }
            return null;
        }

        private void archiveAndDeleteVersions(
            System.Data.Common.DbConnection conn,
            System.Data.Common.DbTransaction transaction,
            List<(Guid silo, Guid id)> siloIdPairs,
            string user)
        {
            if (siloIdPairs == null || !siloIdPairs.Any())
            {
                throw new ArgumentException("No silo and ID pairs provided for deletion.");
            }

            // Archive all versions
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;

                var idSiloPairs = siloIdPairs
                    .Select(pair => $"(UNHEX('{getGuidForMySql(pair.id)}'), UNHEX('{getGuidForMySql(pair.silo)}'))")
                    .ToList();

                var batchCondition = string.Join(", ", idSiloPairs);

                cmd.CommandText = $@"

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
                    WHERE ver.templateId = UNHEX('<%Version.DataObjectType.MySql%>') AND (ver.Collectionid, ver.Collectionsilo) IN ({batchCondition})

                ";

                cmd.ExecuteNonQuery();
            }

            // Delete all versions
            var retVal = DeleteDataObjectCollections(conn, transaction, siloIdPairs, false);
            if (retVal != null)
            {
                throw new Exception($"Error deleting versions: {retVal}");
            }
        }

    }
}
