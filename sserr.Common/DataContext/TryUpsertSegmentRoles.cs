using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        // Atomically persists a participant-collection write for a video segment: the
        // keyCharacters/additionalRoles collection, the segment's roles record, and (only
        // when the segment is newly pointed at that roles record) the segment itself — all
        // inside a single Serializable transaction. This replaces the previous client-side
        // chain of separate upsertCollection -> upsertDataObject(roles) -> upsertDataObject(segment)
        // HTTP calls, whose non-atomic failure could leave the roles record referencing a
        // participant collection that was never committed (a dangling keyCharacters_id/roles_id).
        //
        // Orchestrates the same internal upsert helpers the individual upserts use, so the
        // write semantics and the series-scoped CRUD authorization are unchanged.
        //
        // Takes one collection for a single add/edit, or both (keyCharacters + additionalRoles) for
        // Import Participants, so an import is just as all-or-nothing as a single add.
        public bool TryUpsertSegmentRoles(APIGatewayProxyRequest.ProxyRequestContext requestContext, IList<Collection> collections, DataObject roles, DataObject segment, string username, out Exception exception)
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
                        LambdaLogger.Log($"INFO=TryUpsertSegmentRoles start user={username} connectionId={_getConnectionId(conn, transaction)} collections={string.Join(",", collections.Select(c => $"{c.silo}_{c.id}({c.dataObjects?.Count})"))} roles={roles.id} segment={segment?.id}");

                        // Mirror the per-object checks the standalone upsertCollection/upsertDataObject enforce.
                        // The participant collection and roles record don't carry a series field of their
                        // own - they're scoped to the segment they belong to, so the segment's own series
                        // field is what a create-time fallback check needs.
                        step = "authorize";
                        if (collections.Any(c => !_userCanUpdateCollection(requestContext, conn, transaction, username, c.silo, c.id, segment?.fields))
                            || !_userCanUpdateDataObject(requestContext, conn, transaction, username, roles.id, segment?.fields)
                            || (segment != null && !_userCanUpdateDataObject(requestContext, conn, transaction, username, segment.id, segment.fields)))
                        {
                            throw new UnauthorizedException(_describeDeniedSeries(conn, transaction, segment?.id, segment?.fields));
                        }
                        LambdaLogger.Log($"INFO=TryUpsertSegmentRoles step={step} done elapsedMs={timer.ElapsedMilliseconds}");

                        foreach (var collection in collections)
                        {
                            step = "collection-internal";
                            _upsertCollectionInternal(conn, transaction, collection, username, out Guid? segmentContainerForModifiedId);
                            LambdaLogger.Log($"INFO=TryUpsertSegmentRoles step={step} collection={collection.id} done elapsedMs={timer.ElapsedMilliseconds}");

                            step = "collection";
                            _upsertCollection(conn, transaction, collection, username, segmentContainerForModifiedId);
                            LambdaLogger.Log($"INFO=TryUpsertSegmentRoles step={step} collection={collection.id} done elapsedMs={timer.ElapsedMilliseconds}");
                        }

                        step = "roles";
                        var upsertedRoles = _upsertDataObjectInternal(conn, transaction, roles, username);
                        _upsertDataObject(conn, transaction, upsertedRoles, username);
                        LambdaLogger.Log($"INFO=TryUpsertSegmentRoles step={step} done elapsedMs={timer.ElapsedMilliseconds}");

                        if (segment != null)
                        {
                            step = "segment";
                            var upsertedSegment = _upsertDataObjectInternal(conn, transaction, segment, username);
                            _upsertDataObject(conn, transaction, upsertedSegment, username);
                            LambdaLogger.Log($"INFO=TryUpsertSegmentRoles step={step} done elapsedMs={timer.ElapsedMilliseconds}");
                        }

                        step = "commit";
                        transaction.Commit();
                        LambdaLogger.Log($"INFO=TryUpsertSegmentRoles committed elapsedMs={timer.ElapsedMilliseconds}");

                        exception = null;
                        return true;
                    }
                    catch (UnauthorizedException)
                    {
                        // Let the handler translate this into a 401, matching the standalone upsert path.
                        transaction.Rollback();
                        throw;
                    }
                    catch (Exception ex)
                    {
                        exception = ex;

                        LambdaLogger.Log($"ERROR=TryUpsertSegmentRoles failed step={step} elapsedMs={timer.ElapsedMilliseconds} user={username} mysqlError={(ex as MySqlException)?.Number} connectionState={conn.State} exception={ex}");
                        _logLockDiagnostics();

                        // A command timeout leaves the connection closed; Rollback() would then throw and
                        // mask the original error. The server rolls the transaction back when the connection drops.
                        try { transaction.Rollback(); } catch (Exception rollbackEx) { LambdaLogger.Log($"WARN=TryUpsertSegmentRoles rollback failed: {rollbackEx.Message}"); }
                        return false;
                    }
                }
            }
        }

        private static string _getConnectionId(System.Data.Common.DbConnection conn, System.Data.Common.DbTransaction transaction)
        {
            try
            {
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = "SELECT CONNECTION_ID()";
                    return cmd.ExecuteScalar()?.ToString();
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        // Best-effort snapshot of what else the database is doing, taken on a separate connection
        // because the failed one may be dead. Each query is independent so one unsupported view
        // doesn't hide the others. Must never throw.
        private void _logLockDiagnostics()
        {
            try
            {
                using (var diag = new MySqlConnection(_connectionString))
                {
                    diag.Open();

                    _logDiagnosticQuery(diag, "innodb_trx",
                        @"SELECT trx_mysql_thread_id, trx_state, trx_started, trx_wait_started, trx_rows_locked, trx_isolation_level, LEFT(trx_query, 200)
                          FROM information_schema.innodb_trx ORDER BY trx_started LIMIT 20");

                    _logDiagnosticQuery(diag, "lock_waits",
                        @"SELECT waiting_pid, waiting_query, wait_age_secs, blocking_pid, blocking_query, blocking_trx_age
                          FROM sys.innodb_lock_waits LIMIT 20");

                    _logDiagnosticQuery(diag, "processlist",
                        @"SELECT id, user, time, state, LEFT(info, 200)
                          FROM information_schema.processlist WHERE command <> 'Sleep' AND id <> CONNECTION_ID() ORDER BY time DESC LIMIT 20");
                }
            }
            catch (Exception ex)
            {
                LambdaLogger.Log($"WARN=lock diagnostics unavailable: {ex.Message}");
            }
        }

        private static void _logDiagnosticQuery(MySqlConnection conn, string name, string sql)
        {
            try
            {
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = sql;
                    cmd.CommandTimeout = 5;

                    using (var reader = cmd.ExecuteReader())
                    {
                        var rows = 0;

                        while (reader.Read())
                        {
                            var values = new object[reader.FieldCount];
                            reader.GetValues(values);
                            LambdaLogger.Log($"INFO=diag {name}: {string.Join(" | ", values)}");
                            ++rows;
                        }

                        if (rows == 0)
                        {
                            LambdaLogger.Log($"INFO=diag {name}: (none)");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LambdaLogger.Log($"WARN=diag {name} failed: {ex.Message}");
            }
        }
    }
}
