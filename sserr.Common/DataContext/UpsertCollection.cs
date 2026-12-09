using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public void UpsertCollection(Collection collection, APIGatewayProxyRequest.ProxyRequestContext requestContext, string userName, bool saveChanges = true)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        var submittedFields = (collection.fields ?? Enumerable.Empty<Field>())
                            .Concat(collection.dataObjects?.Where(d => d.fields != null).SelectMany(d => d.fields) ?? Enumerable.Empty<Field>());

                        if (!_userCanUpdateCollection(requestContext, conn, transaction, userName, collection.silo, collection.id, submittedFields))
                        {
                            throw new UnauthorizedException(_describeDeniedSeries(conn, transaction, null, submittedFields));
                        }

                        _upsertCollectionInternal(conn, transaction, collection, userName, out Guid? segmentContainerForModifiedId);

                        if (saveChanges)
                        {
                            _upsertCollection(conn, transaction, collection, userName, segmentContainerForModifiedId);
                            transaction.Commit();
                        }
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw ex;
                    }
                }
            }
        }

        private void _upsertCollection(DbConnection conn, DbTransaction transaction, Collection collection, string username, Guid? segmentContainerForModifiedId)
        {
            var query = string.Format(@"INSERT INTO Collections (`silo`, `id`, `status`)
                                        VALUES (UNHEX('{0}'), UNHEX('{1}'), {2})
                                        ON DUPLICATE KEY UPDATE `silo` = UNHEX('{0}'), `status` = {2};", getGuidForMySql(collection.silo), getGuidForMySql(collection.id), (int)collection.status);

            foreach (var dataObject in collection.dataObjects)
            {
                query += string.Format(@"INSERT INTO DataObjects ( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )
                                         VALUES (UNHEX('{0}'), UNHEX('{1}'), {2}, UNHEX('{3}'), UNHEX('{4}'), '{5}', utc_timestamp(), '{5}', utc_timestamp())
                                         ON DUPLICATE KEY UPDATE `status` = {2}, `ModifiedBy` = '{5}', `Modified` = utc_timestamp();",
                                         getGuidForMySql(dataObject.id), getGuidForMySql(dataObject.templateId), (int)dataObject.status, getGuidForMySql(collection.id), getGuidForMySql(collection.silo), username.Replace("'", "''"));

                foreach (var field in dataObject.fields)
                {
                    query += getFieldUpsertQuery(dataObject.id, field);
                }
            }

            query += string.Format(@"
                       UPDATE DataObjects d
                       INNER JOIN Fields f ON d.id = f.DataObjectid
                       INNER JOIN FieldTypes ft ON f.FieldTypeid = ft.id
                       SET d.Modified = utc_timestamp(), d.ModifiedBy = '{1}'
                       WHERE ( ft.controlType = 10 OR ft.controlType = 15 ) AND f.`value` = '{0}';

                       UPDATE DataObjects d 
                       INNER JOIN Fields f ON d.id = f.DataObjectid
                       INNER JOIN FieldTypes ft on f.FieldTypeid = ft.id
                       SET d.Modified = utc_timestamp(), d.ModifiedBy = '{1}'
                       WHERE ft.controlType = 9 AND f.`value` IN (
                           SELECT `id` FROM (
	                           SELECT CONVERT(LOWER(CONCAT(
		                           MID(HEX(d.id), 7, 2),
		                           MID(HEX(d.id), 5, 2),
		                           MID(HEX(d.id), 3, 2),
		                           LEFT(HEX(d.id), 2), '-',
		                           MID(HEX(d.id), 11, 2),
		                           MID(HEX(d.id), 9, 2), '-',
		                           MID(HEX(d.id), 15, 2),
		                           MID(HEX(d.id), 13, 2), '-',
		                           MID(HEX(d.id), 17, 4), '-',
		                           RIGHT(HEX(d.id), 12)
	                               )) using latin1) as `id`
                               FROM DataObjects d
	                           INNER JOIN Fields f ON d.id = f.DataObjectid
	                           INNER JOIN FieldTypes ft ON f.FieldTypeid = ft.id
	                           WHERE ft.controlType = 10 AND f.`value` = '{0}'
                           ) t
                       );

                       UPDATE DataObjects d
                       INNER JOIN Fields f ON f.DataObjectid = d.id
                       INNER JOIN FieldTypes ft on f.FieldTypeid = ft.id
                       SET d.Modified = utc_timestamp(), d.ModifiedBy = '{1}'
                       WHERE ft.controlType = 10 AND f.`value` IN (
	                       SELECT `id` FROM (
		                       SELECT CONCAT(
			                       CONVERT(LOWER(CONCAT(
				                       MID(HEX(d.Collectionsilo), 7, 2),
				                       MID(HEX(d.Collectionsilo), 5, 2),
				                       MID(HEX(d.Collectionsilo), 3, 2),
				                       LEFT(HEX(d.Collectionsilo), 2), '-',
				                       MID(HEX(d.Collectionsilo), 11, 2),
                                       MID(HEX(d.Collectionsilo), 9, 2), '-',
				                       MID(HEX(d.Collectionsilo), 15, 2),
				                       MID(HEX(d.Collectionsilo), 13, 2), '-',
				                       MID(HEX(d.Collectionsilo), 17, 4), '-',
				                       RIGHT(HEX(d.Collectionsilo), 12)
			                       )) using latin1), '_',
			                       CONVERT(LOWER(CONCAT(
				                       MID(HEX(d.Collectionid), 7, 2),
				                       MID(HEX(d.Collectionid), 5, 2),
				                       MID(HEX(d.Collectionid), 3, 2),
				                       LEFT(HEX(d.Collectionid), 2), '-',
				                       MID(HEX(d.Collectionid), 11, 2),
				                       MID(HEX(d.Collectionid), 9, 2), '-',
				                       MID(HEX(d.Collectionid), 15, 2),
				                       MID(HEX(d.Collectionid), 13, 2), '-',
				                       MID(HEX(d.Collectionid), 17, 4), '-',
				                       RIGHT(HEX(d.Collectionid), 12)
			                       )) using latin1)
                                   ) as `id`
		                       FROM DataObjects d
		                       INNER JOIN Fields f ON d.id = f.DataObjectid
		                       INNER JOIN FieldTypes ft ON f.FieldTypeid = ft.id
		                       WHERE ft.controlType = 10 AND f.`value` =  '{0}'
	                       ) t
                    );
            ", collection.silo + "_" + collection.id, username.Replace("'", "''"));

            if (segmentContainerForModifiedId.HasValue)
            {
                query += TableFields.Format(string.Format(@"


                                    UPDATE `DataObjects`
                                    SET `Modified` = utc_timestamp(), `ModifiedBy` = '{2}'
                                    WHERE `id` IN ( 
                                        SELECT s.`DataObjectid`
                                        FROM
                                        (
                                            SELECT f.`DataObjectid` as `DataObjectid`
                                            FROM `Fields` f
                                            WHERE f.`FieldTypeid` = UNHEX('<%Episode.Versions.MySql%>')
                                            AND f.`value` = (
                                                SELECT CONVERT( CONCAT( '{0}_', MySqlToDotNetGuid(d.Collectionid)) using latin1 )
                                                FROM `Fields` f
                                                INNER JOIN `DataObjects` d ON f.`DataObjectid` = d.`id`
                                                WHERE f.`FieldTypeid` = UNHEX('<%Version.Rundown.MySql%>')
                                                AND f.`value` = (
                                                    SELECT CONVERT( CONCAT( '{0}_', MySqlToDotNetGuid(Collectionid)) using latin1 )
                                                    FROM `DataObjects`
                                                    WHERE `id` = DotNetToMySqlGuid('{1}')
                                                )
                                            )
                                        ) as s
                                    );

                                    UPDATE `DataObjects`
                                    SET `Modified` = utc_timestamp(), `ModifiedBy` = '{2}'
                                     WHERE `id` IN ( 
                                        SELECT s.`DataObjectid`
                                        FROM (
	                                        SELECT `DataObjectid`
	                                        FROM Fields
                                            WHERE FieldTypeid = UNHEX('<%Distribution.SAMID.MySql%>') AND `value` IN
	                                        (
		                                        SELECT `value` as `DataObjectid`
		                                        FROM `Fields`
		                                        WHERE `FieldTypeid` = UNHEX('<%Version.SAMID.MySql%>')
		                                        AND `DataObjectid` =
		                                        (
			                                        SELECT `DataObjectid`
			                                        FROM `Fields` f
			                                        WHERE f.`FieldTypeid` = UNHEX('<%Version.Rundown.MySql%>')
			                                        AND f.`value` = (
                                                        SELECT CONVERT( CONCAT( '{0}_', MySqlToDotNetGuid(Collectionid)) using latin1 )
                                                        FROM `DataObjects`
                                                        WHERE `id` = DotNetToMySqlGuid('{1}')
                                                    )
		                                        )
		                                        AND `value` IS NOT NULL
	                                        )
                                        ) as s
                                    );


                ", TableFields.DefaultSilo.Guid.ToString("D"), segmentContainerForModifiedId.Value.ToString("D"), username.Replace("'", "''")));
            }

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = query;

                LambdaLogger.Log($"INFO=Executing _upsertCollection query=${query}");

                cmd.ExecuteNonQuery();
            }
        }

        private void _upsertCollectionInternal(DbConnection conn, DbTransaction transaction, Collection collection, string userName, out Guid? segmentContainerForModifiedId)
        {
            segmentContainerForModifiedId = null;

            var oldCollection = _getCollection(conn, transaction, collection.id, collection.silo);

            if (oldCollection == null)
            {
                var doList = new List<DataObject>();

                foreach (var dataObject in collection.dataObjects)
                {
                    if (!segmentContainerForModifiedId.HasValue && dataObject.templateId == TableFields.SegmentContainer.DataObjectType.Guid)
                    {
                        segmentContainerForModifiedId = dataObject.id;
                    }

                    doList.Add(_upsertDataObjectInternal(conn, transaction, dataObject, userName));
                }

                collection.dataObjects = doList;
            }
            else
            {
                //update
                foreach (var dataObject in collection.dataObjects)
                {
                    if (!segmentContainerForModifiedId.HasValue && dataObject.templateId == TableFields.SegmentContainer.DataObjectType.Guid)
                    {
                        segmentContainerForModifiedId = dataObject.id;
                    }

                    dataObject.Modified = DateTime.UtcNow;

                    var obj = oldCollection.dataObjects.Where(e => e.id == dataObject.id).FirstOrDefault();

                    if (obj != null)
                    {
                        foreach (var field in dataObject.fields)
                        {
                            var oldField = obj.fields.Where(e => e.FieldType.id == field.FieldType.id).FirstOrDefault();

                            if (oldField == null)
                            {
                                if (field.FieldType != null && field.FieldType.controlType != FieldControlType.compositeidentity)
                                {
                                    Field segmentSamId;
                                    Field compositeIdentifier = null;

                                    field.DataObject = dataObject;
                                    //field.id = Guid.NewGuid();

                                    setIdentityField(conn, transaction, field, dataObject.fields, out compositeIdentifier, out segmentSamId);
                                    dataObject.fields.Add(field);

                                    if (compositeIdentifier != null)
                                    {
                                        dataObject.fields.Add(compositeIdentifier);
                                    }

                                }
                                else
                                {
                                    throw new Exception("missing field " + field.FieldType.id);
                                }
                            }
                        }

                        obj.status = dataObject.status;
                    }
                    else
                    {
                        var objRes = _getDataObject(conn, transaction, dataObject.id);

                        if (objRes == null)
                        {
                            foreach (var field in dataObject.fields)
                            {
                                if (field.FieldType != null && field.FieldType.controlType != FieldControlType.compositeidentity)
                                {
                                    Field segmentSamId;
                                    Field compositeIdentifier;

                                    field.DataObject = dataObject;
                                    //field.id = Guid.NewGuid();

                                    setIdentityField(conn, transaction, field, dataObject.fields, out compositeIdentifier, out segmentSamId);
                                }
                                else
                                {
                                    throw new Exception("missing field " + field.FieldType.id);
                                }
                            }

                            oldCollection.dataObjects.Add(dataObject);
                        }
                        else
                        {
                            oldCollection.dataObjects.Add(objRes);
                        }
                    }
                }

                oldCollection.fields = collection.fields;
                oldCollection.status = collection.status;
            }
        }

        private bool _userCanUpdateCollection(APIGatewayProxyRequest.ProxyRequestContext requestContext, DbConnection conn, DbTransaction transaction, string username, Guid silo, Guid id, IEnumerable<Field> submittedFieldsForCreate = null)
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

                    -- MISSING any others?*

                    -- SHORTCIRCUIT to speed up processing time
                    -- i.e.

                    SELECT 
                        COALESCE(
                            (
                                -- direct parent of Collection that contains a series
                                -- e.g., segment audio collection, audio contributor collection, audio split collection, episode distribution collection

                                -- NOT talent child collections since talent records can have zero to many series and series is more based on contract data

                                SELECT t.series_id
                                FROM UserSeriesPermissions p
                                INNER JOIN Fields pSeriesId ON pSeriesId.DataObjectid = p.SeriesDataObjectid AND pSeriesId.FieldTypeid = UNHEX('<%Series.Id.MySql%>')
                                INNER JOIN (
	                                SELECT CAST(fSeriesId.`value` AS UNSIGNED) AS series_id
	                                FROM DataObjects d
	                                INNER JOIN Fields f ON d.id = f.DataObjectid
	                                INNER JOIN FieldTypes ft ON f.FieldTypeid = ft.id
	                                INNER JOIN Fields fSeries ON f.DataObjectid = fSeries.DataObjectid AND fSeries.FieldTypeid IN (
                                        UNHEX('<%Episode.Series.MySql%>'),
                                        UNHEX('<%Segment.Series.MySql%>'),
                                        UNHEX('<%Distribution.Series.MySql%>'),
                                        UNHEX('<%Audio.OriginalSeries.MySql%>')
	                                )
	                                INNER JOIN Fields fSeriesId ON fSeries.`value` = fSeriesId.DotNetDataObjectid AND fSeriesId.FieldTypeid = UNHEX('<%Series.Id.MySql%>')
	                                WHERE ( ft.controlType = 10 OR ft.controlType = 15 ) AND f.`value` = '{0}'
                                ) t ON CAST(pSeriesId.`value` AS UNSIGNED) = t.series_id
                                WHERE p.email = '{1}'
                                LIMIT 1
                            ),
                            (
                                -- grandparent of Collection (parent is intermediary DataObject) that contains a series
                                -- e.g., segment -> roles -> key character or additional participant collections, distribution -> asset package-> version\episode or video collections
        
                                SELECT t.series_id
                                FROM UserSeriesPermissions p
                                INNER JOIN Fields pSeriesId ON pSeriesId.DataObjectid = p.SeriesDataObjectid AND pSeriesId.FieldTypeid = UNHEX('<%Series.Id.MySql%>')
                                INNER JOIN (
	                                SELECT CAST(fSeriesId.`value` AS UNSIGNED) AS series_id
	                                FROM DataObjects d 
	                                INNER JOIN Fields f ON d.id = f.DataObjectid
	                                INNER JOIN FieldTypes ft on f.FieldTypeid = ft.id
	                                INNER JOIN Fields fSeries ON f.DataObjectid = fSeries.DataObjectid AND fSeries.FieldTypeid IN (
                                        UNHEX('<%Episode.Series.MySql%>'),
                                        UNHEX('<%Segment.Series.MySql%>'),
                                        UNHEX('<%Distribution.Series.MySql%>'),
                                        UNHEX('<%Audio.OriginalSeries.MySql%>')
	                                )
	                                INNER JOIN Fields fSeriesId ON fSeries.`value` = fSeriesId.DotNetDataObjectid AND fSeriesId.FieldTypeid = UNHEX('<%Series.Id.MySql%>')
	                                WHERE ft.controlType = 9 AND f.`value` IN (
	                                   SELECT `id` FROM (
		                                   SELECT CONVERT(LOWER(CONCAT(
			                                   MID(HEX(d.id), 7, 2),
			                                   MID(HEX(d.id), 5, 2),
			                                   MID(HEX(d.id), 3, 2),
			                                   LEFT(HEX(d.id), 2), '-',
			                                   MID(HEX(d.id), 11, 2),
			                                   MID(HEX(d.id), 9, 2), '-',
			                                   MID(HEX(d.id), 15, 2),
			                                   MID(HEX(d.id), 13, 2), '-',
			                                   MID(HEX(d.id), 17, 4), '-',
			                                   RIGHT(HEX(d.id), 12)
			                                   )) using latin1) as `id`
		                                   FROM DataObjects d
		                                   INNER JOIN Fields f ON d.id = f.DataObjectid
		                                   INNER JOIN FieldTypes ft ON f.FieldTypeid = ft.id
		                                   WHERE ft.controlType = 10 AND f.`value` = '{0}'
		                                ) t
	                                )
                                ) t ON CAST(pSeriesId.`value` AS UNSIGNED) = t.series_id
                                WHERE p.email = '{1}'
                                LIMIT 1
                            ),
                            (
                                -- grandparent of Collection (parent is intermediary Collection) that contains a series
                                -- i.e. episode -> versions -> rundown collection

                                SELECT t.series_id
                                FROM UserSeriesPermissions p
                                INNER JOIN Fields pSeriesId ON pSeriesId.DataObjectid = p.SeriesDataObjectid AND pSeriesId.FieldTypeid = UNHEX('<%Series.Id.MySql%>')
                                INNER JOIN (
	                                SELECT CAST(fSeriesId.`value` AS UNSIGNED) AS series_id
	                                FROM DataObjects d
	                                INNER JOIN Fields f ON f.DataObjectid = d.id
	                                INNER JOIN FieldTypes ft on f.FieldTypeid = ft.id
	                                INNER JOIN Fields fSeries ON f.DataObjectid = fSeries.DataObjectid AND fSeries.FieldTypeid IN (
                                        UNHEX('<%Episode.Series.MySql%>'),
                                        UNHEX('<%Segment.Series.MySql%>'),
                                        UNHEX('<%Distribution.Series.MySql%>'),
                                        UNHEX('<%Audio.OriginalSeries.MySql%>')
	                                )
	                                INNER JOIN Fields fSeriesId ON fSeries.`value` = fSeriesId.DotNetDataObjectid AND fSeriesId.FieldTypeid = UNHEX('<%Series.Id.MySql%>')
	                                WHERE ft.controlType = 10 AND f.`value` IN (
	                                   SELECT `id` FROM (
		                                   SELECT CONCAT(
			                                   CONVERT(LOWER(CONCAT(
				                                   MID(HEX(d.Collectionsilo), 7, 2),
				                                   MID(HEX(d.Collectionsilo), 5, 2),
				                                   MID(HEX(d.Collectionsilo), 3, 2),
				                                   LEFT(HEX(d.Collectionsilo), 2), '-',
				                                   MID(HEX(d.Collectionsilo), 11, 2),
				                                   MID(HEX(d.Collectionsilo), 9, 2), '-',
				                                   MID(HEX(d.Collectionsilo), 15, 2),
				                                   MID(HEX(d.Collectionsilo), 13, 2), '-',
				                                   MID(HEX(d.Collectionsilo), 17, 4), '-',
				                                   RIGHT(HEX(d.Collectionsilo), 12)
			                                   )) using latin1), '_',
			                                   CONVERT(LOWER(CONCAT(
				                                   MID(HEX(d.Collectionid), 7, 2),
				                                   MID(HEX(d.Collectionid), 5, 2),
				                                   MID(HEX(d.Collectionid), 3, 2),
				                                   LEFT(HEX(d.Collectionid), 2), '-',
				                                   MID(HEX(d.Collectionid), 11, 2),
				                                   MID(HEX(d.Collectionid), 9, 2), '-',
				                                   MID(HEX(d.Collectionid), 15, 2),
				                                   MID(HEX(d.Collectionid), 13, 2), '-',
				                                   MID(HEX(d.Collectionid), 17, 4), '-',
				                                   RIGHT(HEX(d.Collectionid), 12)
			                                   )) using latin1)
			                                   ) as `id`
		                                   FROM DataObjects d
		                                   INNER JOIN Fields f ON d.id = f.DataObjectid
		                                   INNER JOIN FieldTypes ft ON f.FieldTypeid = ft.id
		                                   WHERE ft.controlType = 10 AND f.`value` =  '{0}'
	                                   ) t
                                   )
                                ) t ON CAST(pSeriesId.`value` AS UNSIGNED) = t.series_id
                                WHERE p.email = '{1}'
                                LIMIT 1
                            )
                        );

                ", silo + "_" + id, username.Replace("'", "''")));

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
