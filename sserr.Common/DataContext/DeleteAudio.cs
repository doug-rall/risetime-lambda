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
        public string DeleteAudio(Guid id)
        {
            //ensure that no audio containers exist 

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    using (var cmd = conn.CreateCommand())
                    {
                        var dotnetidParam = new MySqlParameter("@dotnetid", MySqlDbType.String);
                        dotnetidParam.Value = id.ToString("D");
                        cmd.Parameters.Add(dotnetidParam);
                        cmd.CommandText = "SELECT COUNT(*) FROM `Fields` WHERE `FieldTypeid` = UNHEX('DB8AA96D2EB6B74FBB01793A8CF1A8BB') AND `value` = @dotnetid";

                        var result = cmd.ExecuteScalar();

                        if (Convert.ToInt32(result) != 0)
                        {
                            // return "Audio containers exist.";
                        }
                    }

                    //delete
                    Guid? contributors_id = null;
                    Guid? contributors_silo = null;
                    Guid? splits_id = null;
                    Guid? splits_silo = null;
                    //vwf_audio_contributors
                    //LEFT OUTER JOIN `Fields` fContributors ON fContributors.FieldTypeid = UNHEX('7E98FFC2A391114F887092F977B3FCC1') and fContributors.DataObjectid = dataObjs.id
                    //LEFT OUTER JOIN `Fields` fSplits ON fSplits.FieldTypeid = UNHEX('A89B687F4F6111EABF57129D27A4875A') and fSplits.DataObjectid = dataObjs.id
                    using (var cmd = conn.CreateCommand())
                    {
                        var dotnetidParam = new MySqlParameter("@id", MySqlDbType.String);
                        dotnetidParam.Value = getGuidForMySql(id);
                        cmd.Parameters.Add(dotnetidParam);

                        cmd.Transaction = transaction;
                        cmd.CommandText = @"
                                            SELECT `value` FROM `Fields` 
                                            WHERE FieldTypeid = UNHEX('7E98FFC2A391114F887092F977B3FCC1')
                                            AND DataObjectid = UNHEX( @id );
                                ";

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
                                            contributors_id = gId;
                                            contributors_silo = gSilo;
                                        }
                                    }
                                }
                            }
                        }
                    }

                    using (var cmd = conn.CreateCommand())
                    {
                        var dotnetidParam = new MySqlParameter("@id", MySqlDbType.String);
                        dotnetidParam.Value = getGuidForMySql(id);
                        cmd.Parameters.Add(dotnetidParam);

                        cmd.Transaction = transaction;
                        cmd.CommandText = @"
                                            SELECT `value` FROM `Fields` 
                                            WHERE FieldTypeid = UNHEX('A89B687F4F6111EABF57129D27A4875A')
                                            AND DataObjectid = UNHEX( @id );
                                ";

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
                                            splits_id = gId;
                                            splits_silo = gSilo;
                                        }
                                    }
                                }
                            }
                        }
                    }

                    string retValue = null;

                    if (retValue == null && contributors_id.HasValue && contributors_silo.HasValue)
                    {
                        retValue = DeleteDataObjectCollection(conn, transaction, contributors_silo.Value, contributors_id.Value, false);
                    }

                    if (retValue == null && splits_id.HasValue && splits_silo.HasValue)
                    {
                        retValue = DeleteDataObjectCollection(conn, transaction, splits_silo.Value, splits_id.Value, false);
                    }

                    if (retValue == null)
                    {
                        retValue = DeleteDataObject(conn, transaction, id);
                    }
                    else
                    {
                        transaction.Rollback();
                    }

                    return retValue;
                }
            }
        }

        public List<DeletionResult> DeleteAudios(List<Guid> ids)
        {
            if (ids == null || ids.Count == 0)
            {
                return null;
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
                            var result = new DeletionResult
                            {
                                Id = id,
                                Success = true,
                                Title = null,
                                Message = ""
                            };

                            // Fetch Audio Title
                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.Transaction = transaction;

                                var idParam = new MySqlParameter("@id", MySqlDbType.String);
                                idParam.Value = getGuidForMySql(id);
                                cmd.Parameters.Add(idParam);

                                cmd.CommandText = @"
                                    SELECT `value`
                                    FROM `Fields`
                                    WHERE FieldTypeid = UNHEX('<%Audio.Title.MySql%>') 
                                      AND DataObjectid = UNHEX(@id);
                                ";

                                using (var reader = cmd.ExecuteReader())
                                {
                                    if (reader.Read() && !reader.IsDBNull(0))
                                    {
                                        result.Title = reader.GetStringLoose(0);
                                    }
                                }
                            }

                            // Fetch Contributors and Splits
                            Guid? contributorsId = null, contributorsSilo = null;
                            Guid? splitsId = null, splitsSilo = null;

                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.Transaction = transaction;

                                var idParam = new MySqlParameter("@id", MySqlDbType.String);
                                idParam.Value = getGuidForMySql(id);
                                cmd.Parameters.Add(idParam);

                                cmd.CommandText = @"
                                    SELECT FieldTypeid, `value`
                                    FROM `Fields`
                                    WHERE DataObjectid = UNHEX(@id)
                                      AND FieldTypeid IN (
                                          UNHEX('<%Audio.Contributors.MySql%>'), 
                                          UNHEX('<%Audio.Splits.MySql%>')
                                      );
                                ";

                                using (var reader = cmd.ExecuteReader())
                                {
                                    while (reader.Read())
                                    {
                                        var fieldTypeId = reader.GetGuid(0);
                                        var value = reader.GetStringLoose(1);
                                        var parts = value.Split('_');
                                        if (parts.Length == 2 &&
                                            Guid.TryParse(parts[0], out var silo) &&
                                            Guid.TryParse(parts[1], out var objId))
                                        {
                                            if (fieldTypeId == TableFields.Audio.Contributors.Guid)
                                            {
                                                contributorsId = objId;
                                                contributorsSilo = silo;
                                            }
                                            else if (fieldTypeId == TableFields.Audio.Splits.Guid)
                                            {
                                                splitsId = objId;
                                                splitsSilo = silo;
                                            }
                                        }
                                    }
                                }
                            }

                            // Delete Contributors
                            if (contributorsId.HasValue && contributorsSilo.HasValue)
                            {
                                var deleteResult = DeleteDataObjectCollection(conn, transaction, contributorsSilo.Value, contributorsId.Value, false);
                                if (deleteResult != null)
                                {
                                    result.Success = false;
                                    result.Message = $"Failed to delete contributors: {deleteResult}";
                                }
                            }

                            // Delete Splits
                            if (splitsId.HasValue && splitsSilo.HasValue)
                            {
                                var deleteResult = DeleteDataObjectCollection(conn, transaction, splitsSilo.Value, splitsId.Value, false);
                                if (deleteResult != null)
                                {
                                    result.Success = false;
                                    result.Message = $"Failed to delete splits: {deleteResult}";
                                }
                            }

                            // Delete Audio
                            if (result.Success)
                            {
                                var deleteResult = DeleteDataObject(conn, transaction, id, false);
                                if (deleteResult != null)
                                {
                                    result.Success = false;
                                    result.Message = $"Failed to delete audio: {deleteResult}";
                                }
                            }

                            results.Add(result);
                        }

                        // Commit or Rollback
                        if (results.All(r => r.Success))
                        {
                            transaction.Commit();
                        }
                        else
                        {
                            transaction.Rollback();
                        }

                        return results;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw new Exception("Error during audio deletion.", ex);
                    }
                }
            }
        }

        public List<DeletionResult> DeleteAudioss(List<Guid> ids)
        {
            var results = new List<DeletionResult>();

            if (ids == null || ids.Count == 0)
            {
                return results;
            }

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        // Batch check for containers
                        var idPlaceholders = string.Join(",", ids.Select((_, i) => $"@id{i}"));
                        var parameters = ids.Select((id, i) => new MySqlParameter($"@id{i}", MySqlDbType.String) { Value = id.ToString("D") }).ToArray();

                        var containerCheckQuery = $@"
                            SELECT `value`
                            FROM `Fields`
                            WHERE `FieldTypeid` = UNHEX('DB8AA96D2EB6B74FBB01793A8CF1A8BB')
                            AND `value` IN ({idPlaceholders});
                        ";

                        var idsWithContainers = new HashSet<string>();

                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;
                            cmd.CommandText = containerCheckQuery;
                            cmd.Parameters.AddRange(parameters);

                            using (var reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    idsWithContainers.Add(reader.GetStringLoose(0));
                                }
                            }
                        }

                        // Process each ID
                        foreach (var id in ids)
                        {
                            if (idsWithContainers.Contains(id.ToString("D")))
                            {
                                results.Add(new DeletionResult
                                {
                                    Id = id,
                                    Success = false,
                                    Message = "Audio containers exist. Deletion skipped."
                                });
                                continue; // Skip to the next ID
                            }

                            try
                            {
                                // Perform deletion for IDs without containers
                                var retVal = DeleteDataObject(conn, transaction, id);
                                results.Add(new DeletionResult
                                {
                                    Id = id,
                                    Success = string.IsNullOrEmpty(retVal),
                                    Message = string.IsNullOrEmpty(retVal) ? "Deleted successfully." : retVal
                                });
                            }
                            catch (Exception ex)
                            {
                                results.Add(new DeletionResult
                                {
                                    Id = id,
                                    Success = false,
                                    Message = $"Error during deletion: {ex.Message}"
                                });
                            }
                        }

                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        foreach (var id in ids)
                        {
                            results.Add(new DeletionResult
                            {
                                Id = id,
                                Success = false,
                                Message = $"Transaction failed: {ex.Message}"
                            });
                        }
                    }
                }
            }

            return results;
        }
    }
}
