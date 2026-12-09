using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        // Atomically persists a copied asset (a segment or music): the copied collections, the copied
        // intermediary records that point at them (e.g. the roles record) and the new asset, in ONE
        // Serializable transaction. The old client-side chain saved these as separate calls, and the
        // series permission check refused the new collections (nothing exists yet to find a series from),
        // which left an asset pointing at collections that were never saved.
        //
        // The new asset carries the series, so its fields are the create-time fallback for every check.
        // `upsertedParent` is the asset after the identity fields were assigned.
        public bool TryUpsertAssetCopy(APIGatewayProxyRequest.ProxyRequestContext requestContext, IList<Collection> collections, IList<DataObject> dataObjects, DataObject parent, string username, out DataObject upsertedParent, out Exception exception)
        {
            upsertedParent = null;

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    var step = "authorize";

                    try
                    {
                        LambdaLogger.Log($"INFO=TryUpsertAssetCopy start user={username} parent={parent.id} collections={string.Join(",", collections.Select(c => $"{c.silo}_{c.id}({c.dataObjects?.Count})"))} dataObjects={string.Join(",", dataObjects.Select(d => d.id))}");

                        if (collections.Any(c => !_userCanUpdateCollection(requestContext, conn, transaction, username, c.silo, c.id, parent.fields))
                            || dataObjects.Any(d => !_userCanUpdateDataObject(requestContext, conn, transaction, username, d.id, parent.fields))
                            || !_userCanUpdateDataObject(requestContext, conn, transaction, username, parent.id, parent.fields))
                        {
                            throw new UnauthorizedException(_describeDeniedSeries(conn, transaction, parent.id, parent.fields));
                        }

                        foreach (var collection in collections)
                        {
                            step = $"collection {collection.id}";
                            _upsertCollectionInternal(conn, transaction, collection, username, out Guid? segmentContainerForModifiedId);
                            _upsertCollection(conn, transaction, collection, username, segmentContainerForModifiedId);
                        }

                        foreach (var dataObject in dataObjects)
                        {
                            step = $"data object {dataObject.id}";
                            var upsertedChild = _upsertDataObjectInternal(conn, transaction, dataObject, username);
                            _upsertDataObject(conn, transaction, upsertedChild, username);
                        }

                        step = $"parent {parent.id}";
                        var upsertedAsset = _upsertDataObjectInternal(conn, transaction, parent, username);
                        _upsertDataObject(conn, transaction, upsertedAsset, username);

                        step = "commit";
                        transaction.Commit();
                        LambdaLogger.Log($"INFO=TryUpsertAssetCopy committed parent={parent.id}");

                        upsertedParent = upsertedAsset;
                        exception = null;
                        return true;
                    }
                    catch (UnauthorizedException)
                    {
                        // Let the handler translate this into a 403 with the message, like the standalone upserts.
                        transaction.Rollback();
                        throw;
                    }
                    catch (Exception ex)
                    {
                        exception = ex;

                        LambdaLogger.Log($"ERROR=TryUpsertAssetCopy failed step={step} user={username} exception={ex}");

                        try { transaction.Rollback(); } catch (Exception rollbackEx) { LambdaLogger.Log($"WARN=TryUpsertAssetCopy rollback failed: {rollbackEx.Message}"); }
                        return false;
                    }
                }
            }
        }
    }
}
