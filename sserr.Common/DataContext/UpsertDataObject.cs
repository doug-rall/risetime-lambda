using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Amazon.Runtime.Internal;
using Google.Protobuf.WellKnownTypes;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public DataObject UpsertDataObject(DataObject dataObject, APIGatewayProxyRequest.ProxyRequestContext requestContext, string userName, bool saveChanges = true)
        {
            var timer = Stopwatch.StartNew();
            var step = "open";

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        LambdaLogger.Log($"INFO=UpsertDataObject start user={userName} connectionId={_getConnectionId(conn, transaction)} dataObject={dataObject.id} template={dataObject.templateId} fields={dataObject.fields?.Count}");

                        step = "authorize";
                        if (!_userCanUpdateDataObject(requestContext, conn, transaction, userName, dataObject.id, dataObject.fields))
                        {
                            throw new UnauthorizedException(_describeDeniedSeries(conn, transaction, dataObject.id, dataObject.fields));
                        }
                        LambdaLogger.Log($"INFO=UpsertDataObject step={step} done elapsedMs={timer.ElapsedMilliseconds}");

                        step = "internal";
                        var upDo = _upsertDataObjectInternal(conn, transaction, dataObject, userName);
                        LambdaLogger.Log($"INFO=UpsertDataObject step={step} done elapsedMs={timer.ElapsedMilliseconds}");

                        if (saveChanges)
                        {
                            step = "upsert";
                            _upsertDataObject(conn, transaction, upDo, userName);
                            LambdaLogger.Log($"INFO=UpsertDataObject step={step} done elapsedMs={timer.ElapsedMilliseconds}");

                            step = "commit";
                            transaction.Commit();
                            LambdaLogger.Log($"INFO=UpsertDataObject committed elapsedMs={timer.ElapsedMilliseconds}");
                        }

                        return dataObject;
                    }
                    catch (Exception ex)
                    {
                        if (!(ex is UnauthorizedException))
                        {
                            LambdaLogger.Log($"ERROR=UpsertDataObject failed step={step} elapsedMs={timer.ElapsedMilliseconds} user={userName} dataObject={dataObject.id} mysqlError={(ex as MySql.Data.MySqlClient.MySqlException)?.Number} connectionState={conn.State} exception={ex}");
                            _logLockDiagnostics();
                        }

                        // A command timeout leaves the connection closed; Rollback() would then throw and
                        // mask the original error. The server rolls the transaction back when the connection drops.
                        try { transaction.Rollback(); } catch (Exception rollbackEx) { LambdaLogger.Log($"WARN=UpsertDataObject rollback failed: {rollbackEx.Message}"); }
                        throw;
                    }
                }
            }
        }

        private void _upsertDataObject(DbConnection conn, DbTransaction transaction, DataObject dataObject, string username)
        {
            var query = string.Format(@"INSERT INTO DataObjects ( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
                                        VALUES (UNHEX('{0}'), UNHEX('{1}'), {2}, {3}, UNHEX('DFCB1778E31DB547A952C189B4A3A071'), '{4}', utc_timestamp(), '{4}', utc_timestamp())
                                        ON DUPLICATE KEY UPDATE `status` = {2}, `ModifiedBy` = '{4}', `Modified` = utc_timestamp();", getGuidForMySql(dataObject.id), getGuidForMySql(dataObject.templateId), (int)dataObject.status, "NULL", username.Replace("'", "''"));

            foreach (var field in dataObject.fields)
            {
                query += getFieldUpsertQuery(dataObject.id, field);
            }

            //query += string.Format(@"UPDATE DataObjects d
            //                         INNER JOIN Fields f ON d.id = f.DataObjectid
            //                         INNER JOIN FieldTypes ft ON f.FieldTypeid = ft.id
            //                         SET d.Modified = utc_timestamp(), d.ModifiedBy = '{0}'
            //                         WHERE ft.controlType = 9 AND f.`value` = '{1}';", username, dataObject.id);

            query += getLastModifiedQueries(dataObject.id, username);

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = query;

                LambdaLogger.Log($"INFO=Executing _upsertDataObject query=${query}");

                cmd.ExecuteNonQuery();
            }
        }

        // missing talent contracts, reps, bens
        // missing segment goals
        private string getLastModifiedQueries(Guid dataObjectId, string username)
        {
            var query = TableFields.Format(string.Format(@"
                UPDATE DataObjects seg 
                INNER JOIN Fields seg_role ON seg.id = seg_role.DataObjectid AND seg_role.FieldTypeid = UNHEX('<%Segment.Roles.MySql%>')
                INNER JOIN Fields roles ON roles.DotNetDataObjectid = seg_role.`value`
	                AND ( 
		                roles.FieldTypeid = UNHEX('<%Role.KeyCharacters.MySql%>') OR roles.FieldTypeid = UNHEX('<%Role.Roles.MySql%>')
	                )
                INNER JOIN DataObjects seg_participant ON roles.`value` = seg_participant.collection AND seg_participant.id = UNHEX('{0}')
                SET seg.Modified = utc_timestamp(),
                    seg.ModifiedBy = '{1}';

                UPDATE DataObjects e
                INNER JOIN Fields fEpisodeDistributions ON e.id = fEpisodeDistributions.DataObjectid AND fEpisodeDistributions.FieldTypeid = UNHEX('<%Episode.Distributions.MySql%>')
                INNER JOIN DataObjects d ON d.collection = fEpisodeDistributions.`value` AND d.id = UNHEX('{0}')
                SET e.Modified = utc_timestamp(),
                    e.ModifiedBy = '{1}'
                WHERE e.templateId = UNHEX('58B0A30750EF1748859904A1BE5F0563');
            ", getGuidForMySql(dataObjectId), username.Replace("'", "''")));

            return query;
        }

        private string getFieldUpsertQuery(Guid dataObjectId, Field field)
        {
            if (!string.IsNullOrWhiteSpace(field.value) && field.FieldType.controlType == FieldControlType.role && field.value.Contains("|"))
            {
                var splits = field.value.Split("|");

                if (splits.Length == 2)
                {
                    if (!string.IsNullOrWhiteSpace(splits[1]))
                    {
                        var roleName = splits[1].Replace("'", "''");

                        return string.Format(@"
                            INSERT INTO Roles(`name`, `isKeyCharacter`, `isNonCharacter`, `isActive`, `adHoc`)
                            SELECT '{3}', 0, 0, 0, 1 
                            FROM DUAL 
                            WHERE NOT EXISTS (
	                            SELECT * 
                                FROM Roles 
                                WHERE `name` = '{3}' 
                                LIMIT 1
                            );
                            INSERT INTO Fields ( `FieldTypeid`, `DataObjectid`, `id`, `value` ) 
                            SELECT UNHEX('{0}'), UNHEX('{1}'), UNHEX('{2}'), r.`id`
                            FROM Roles r
                            WHERE r.`name` = '{3}'
                            LIMIT 1
                            ON DUPLICATE KEY UPDATE `value` = r.`id`;
                        ", getGuidForMySql(field.FieldType.id), getGuidForMySql(dataObjectId), getGuidForMySql(field.id), roleName);
                    }

                    field.value = null;

                    return _getFieldUpsertQuery(dataObjectId, field);
                }

                return _getFieldUpsertQuery(dataObjectId, field);
            }

            if (!string.IsNullOrWhiteSpace(field.value) && field.FieldType.id == TableFields.Distribution.Distributor.Guid)
            {
                return string.Format(@"

                    UPDATE Fields fVersionDistributor
                    INNER JOIN Fields fVersionSamId ON fVersionDistributor.DataObjectid = fVersionSamId.DataObjectid
                    INNER JOIN Fields fDistributionSamId ON fDistributionSamId.`value` = fVersionSamId.`value`
                    SET fVersionDistributor.`value` = '{1}'
                    WHERE fDistributionSamId.DataObjectid = UNHEX('{0}')
                      AND fDistributionSamId.FieldTypeid = UNHEX('943424B3FDAA0C43A0CACFEBE199325F')
                      AND fVersionSamId.FieldTypeid = UNHEX('7A07F5B8C0BBD046BA4E34421AE8B876')
                      AND fVersionDistributor.FieldTypeid = UNHEX('C8654165B9B511EAA41E121E89D0A793');

                ", getGuidForMySql(dataObjectId), field.value) + _getFieldUpsertQuery(dataObjectId, field);
            }

            return _getFieldUpsertQuery(dataObjectId, field);
        }

        private string _getFieldUpsertQuery(Guid dataObjectId, Field field)
        {
            var value = string.IsNullOrWhiteSpace(field.value) ? "NULL" : "'" + field.value.Replace("'", "''") + "'";

            return string.Format(@"INSERT INTO Fields ( `FieldTypeid`, `DataObjectid`, `id`, `value` ) 
                                   VALUES ( UNHEX('{0}'), UNHEX('{1}'), UNHEX('{2}'), {3} )
                                   ON DUPLICATE KEY UPDATE `value` = {3};", getGuidForMySql(field.FieldType.id), getGuidForMySql(dataObjectId), getGuidForMySql(field.id), value);
        }

        private DataObject _upsertDataObjectInternal(DbConnection conn, DbTransaction transaction, DataObject dataObject, string userName)
        {
            var oldDo = _getDataObject(conn, transaction, dataObject.id);

            if (oldDo == null)
            {
                var list = new List<Field>();

                foreach (var field in dataObject.fields)
                {
                    if (field.FieldType != null && field.FieldType.id != TableFields.Segment.SamId.Guid && field.FieldType.id != TableFields.Segment.Id.Guid)
                    {
                        setIdentityField(conn, transaction, field, dataObject.fields, out Field compositeIdentifier, out Field segmentSamId);
                        list.Add(new Field()
                        {
                            DataObject = dataObject,
                            FieldType = field.FieldType,
                            id = field.id,
                            value = field.value,
                            valueCollection = null,
                            valueObject = null
                        });

                        if (compositeIdentifier != null)
                        {
                            list.Add(new Field()
                            {
                                DataObject = dataObject,
                                FieldType = compositeIdentifier.FieldType,
                                id = Guid.NewGuid(),
                                value = compositeIdentifier.value,
                                valueCollection = null,
                                valueObject = null
                            });
                        }

                        if (segmentSamId != null)
                        {
                            list.Add(new Field()
                            {
                                DataObject = dataObject,
                                FieldType = segmentSamId.FieldType,
                                id = Guid.NewGuid(),
                                value = segmentSamId.value,
                                valueCollection = null,
                                valueObject = null
                            });
                        }
                    }
                }

                dataObject.fields = list;
                dataObject.Created = DateTime.UtcNow;
                dataObject.Modified = DateTime.UtcNow;
                dataObject.ModifiedBy = userName;

                return dataObject;
            }
            else
            {
                //update
                var list = new List<Field>();

                foreach (var field in dataObject.fields)
                {
                    if (field.FieldType != null)
                    {
                        list.Add(new Field(field.value, field.FieldType, dataObject));
                    }
                }

                foreach (var newF in list)
                {
                    var fieldTypeId = newF.FieldType.id;

                    var field = oldDo.fields.SingleOrDefault(e => e.FieldType.id == fieldTypeId);

                    if (field == null)
                    {
                        oldDo.fields.Append(newF);
                    }
                    else
                    {
                        field.value = newF.value;
                    }
                }

                oldDo.status = dataObject.status;
                oldDo.Modified = DateTime.UtcNow;
                oldDo.ModifiedBy = userName;

                return oldDo;
            }
        }

        // DataObject field types that carry a series directly (i.e. can be checked against
        // UserSeriesPermissions without any other DataObject in between).
        private static readonly Guid[] SeriesScopedFieldTypeIds = new[]
        {
            TableFields.Episode.Series.Guid,
            TableFields.Segment.Series.Guid,
            TableFields.Distribution.Series.Guid,
            TableFields.Contract.Series.Guid,
            TableFields.Audio.OriginalSeries.Guid
        };

        // A FullAccess row (SeriesDataObjectid is NULL) means every series, so it can't be matched
        // against a specific series like the other rows.
        private bool _userHasFullSeriesAccess(DbConnection conn, DbTransaction transaction, string username)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = string.Format("SELECT 1 FROM UserSeriesPermissions WHERE email = '{0}' AND FullAccess = 1 LIMIT 1;", username.Replace("'", "''"));

                using (var result = cmd.ExecuteReader())
                {
                    return result.Read();
                }
            }
        }

        // The DB-based series lookups below key off a row that already exists in DataObjects/
        // Collections. For a brand-new record there's nothing to look up yet, so fall back to
        // checking the series being submitted in this same request against UserSeriesPermissions.
        private bool _userCanCreateWithSubmittedSeries(DbConnection conn, DbTransaction transaction, string username, IEnumerable<Field> submittedFields)
        {
            var seriesField = submittedFields?.FirstOrDefault(f => f.FieldType != null && SeriesScopedFieldTypeIds.Contains(f.FieldType.id) && !string.IsNullOrWhiteSpace(f.value));

            if (seriesField == null)
            {
                return false;
            }

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = TableFields.Format(string.Format(@"
                    SELECT p.SeriesDotNetDataObjectid
                    FROM UserSeriesPermissions p
                    WHERE p.SeriesDotNetDataObjectid = '{0}' AND p.email = '{1}'
                    LIMIT 1;
                ", seriesField.value.Replace("'", "''"), username.Replace("'", "''")));

                using (var result = cmd.ExecuteReader())
                {
                    return result.Read() && !result.IsDBNull(0);
                }
            }
        }

        // Builds the message shown to a user whose upsert was refused by the series permission check.
        // Best effort: names the series when it can be worked out from the submitted fields (new
        // record) or the existing record, otherwise falls back to wording that doesn't need one.
        private string _describeDeniedSeries(DbConnection conn, DbTransaction transaction, Guid? id, IEnumerable<Field> submittedFields)
        {
            const string suffix = "Ask an administrator to add the series to your account if you need to make changes.";

            try
            {
                var seriesField = submittedFields?.FirstOrDefault(f => f.FieldType != null && SeriesScopedFieldTypeIds.Contains(f.FieldType.id) && !string.IsNullOrWhiteSpace(f.value));

                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;

                    if (seriesField != null)
                    {
                        cmd.CommandText = TableFields.Format(string.Format(@"
                            SELECT fName.`value`
                            FROM Fields fName
                            WHERE fName.DotNetDataObjectid = '{0}' AND fName.FieldTypeid = UNHEX('<%Series.Name.MySql%>')
                            LIMIT 1;
                        ", seriesField.value.Replace("'", "''")));
                    }
                    else if (id.HasValue)
                    {
                        cmd.CommandText = TableFields.Format(string.Format(@"
                            SELECT fName.`value`
                            FROM Fields fSeries
                            INNER JOIN Fields fName ON fName.DotNetDataObjectid = fSeries.`value` AND fName.FieldTypeid = UNHEX('<%Series.Name.MySql%>')
                            WHERE fSeries.DataObjectid = UNHEX('{0}') AND fSeries.FieldTypeid IN (
                                UNHEX('<%Episode.Series.MySql%>'),
                                UNHEX('<%Segment.Series.MySql%>'),
                                UNHEX('<%Distribution.Series.MySql%>'),
                                UNHEX('<%Contract.Series.MySql%>'),
                                UNHEX('<%Audio.OriginalSeries.MySql%>')
                            )
                            LIMIT 1;
                        ", getGuidForMySql(id.Value)));
                    }
                    else
                    {
                        return "You don't have permission to make changes to this series. " + suffix;
                    }

                    using (var result = cmd.ExecuteReader())
                    {
                        if (result.Read() && !result.IsDBNull(0) && !string.IsNullOrWhiteSpace(result.GetStringLoose(0)))
                        {
                            return $"You don't have permission to make changes to the series \"{result.GetStringLoose(0)}\". " + suffix;
                        }
                    }
                }
            }
            catch
            {
                // the message is a nicety; never let it mask the real denial
            }

            return "You don't have permission to make changes to this series. " + suffix;
        }

        private bool _userCanUpdateDataObject(APIGatewayProxyRequest.ProxyRequestContext requestContext, DbConnection conn, DbTransaction transaction, string username, Guid id, IEnumerable<Field> submittedFieldsForCreate = null)
        {
            if (requestContext == null)
            {
                return false;
            }

            if (sserr.Common.Admin.IsTalentAdmin(requestContext))
            {
                return true;
            }

            if (_userHasFullSeriesAccess(conn, transaction, username))
            {
                return true;
            }

            var userCanUpdate = false;

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = TableFields.Format(string.Format(@"

                    -- MISSING segment goals, any others?*

                    -- SHORTCIRCUIT to speed up processing time
                    -- i.e.

                    SELECT 
                        COALESCE(
                            (
                                -- DataObject contains series field
                                -- e.g., segment, audio, contract, distribution, episode
                                -- NOT talent since those records can have zero to many series and series is more based on contract data

                                SELECT t.series_id
                                FROM UserSeriesPermissions p
                                INNER JOIN Fields pSeriesId ON pSeriesId.DataObjectid = p.SeriesDataObjectid AND pSeriesId.FieldTypeid = UNHEX('<%Series.Id.MySql%>')
                                INNER JOIN (
	                                SELECT CAST(fSeriesId.`value` AS UNSIGNED) AS series_id
	                                FROM DataObjects d
	                                INNER JOIN Fields fSeries ON d.id = fSeries.DataObjectid AND fSeries.FieldTypeid IN (
                                        UNHEX('<%Episode.Series.MySql%>'),
                                        UNHEX('<%Segment.Series.MySql%>'),
                                        UNHEX('<%Distribution.Series.MySql%>'),
                                        UNHEX('<%Contract.Series.MySql%>'),
                                        UNHEX('<%Audio.OriginalSeries.MySql%>')
	                                )
	                                INNER JOIN Fields fSeriesId ON fSeries.`value` = fSeriesId.DotNetDataObjectid AND fSeriesId.FieldTypeid = UNHEX('<%Series.Id.MySql%>')
	                                WHERE d.id = UNHEX('{0}')
                                ) t ON CAST(pSeriesId.`value` AS UNSIGNED) = t.series_id
                                WHERE p.email = '{1}'
                                LIMIT 1
                            ),
                            (
                                -- Segment Participant DataObject whose grandparent (Segment DataObject) contains series field

                                -- could abstract this more but only talent contracts, reps, bens fall under this category, right?*

                                SELECT t.series_id
                                FROM UserSeriesPermissions p
                                INNER JOIN Fields pSeriesId ON pSeriesId.DataObjectid = p.SeriesDataObjectid AND pSeriesId.FieldTypeid = UNHEX('<%Series.Id.MySql%>')
                                INNER JOIN (
	                                SELECT CAST(series_id.`value` AS UNSIGNED) AS series_id
	                                FROM DataObjects seg
	                                INNER JOIN Fields seg_series ON seg.id = seg_series.DataObjectid AND seg_series.FieldTypeid = UNHEX('<%Segment.Series.MySql%>')
	                                INNER JOIN Fields series_id ON seg_series.`value` = series_id.DotNetDataObjectid AND series_id.FieldTypeid = UNHEX('<%Series.Id.MySql%>')
	                                INNER JOIN Fields seg_role ON seg.id = seg_role.DataObjectid AND seg_role.FieldTypeid = UNHEX('<%Role.Roles.MySql%>')
	                                INNER JOIN Fields roles ON roles.DotNetDataObjectid = seg_role.`value`
		                                AND ( 
			                                roles.FieldTypeid = UNHEX('<%Role.KeyCharacters.MySql%>') OR roles.FieldTypeid = UNHEX('<%Role.Roles.MySql%>')
		                                )
	                                INNER JOIN DataObjects seg_participant ON roles.`value` = seg_participant.collection AND seg_participant.id = UNHEX('{0}')
                                ) t ON CAST(pSeriesId.`value` AS UNSIGNED) = t.series_id
                                WHERE p.email = '{1}'
                                LIMIT 1
                            )
                        );

                ", getGuidForMySql(id), username.Replace("'", "''")));

                using (var result = cmd.ExecuteReader())
                {
                    if (result.Read() && !result.IsDBNull(0) && Int32.TryParse(result.GetStringLoose(0), out int seriesId))
                    {
                        userCanUpdate = true;
                    }
                }
            }

            if (!userCanUpdate)
            {
                userCanUpdate = _userCanCreateWithSubmittedSeries(conn, transaction, username, submittedFieldsForCreate);
            }

            return userCanUpdate;
        }
    }
}
