using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public string DeleteDataObjectCollection(System.Data.Common.DbConnection conn, System.Data.Common.DbTransaction transaction, Guid silo, Guid id, bool selfCommit = true)
        {
            try
            {
                using (var cmd = conn.CreateCommand())
                {
                    var idParam = new MySqlParameter("@id", MySqlDbType.String);
                    idParam.Value = getGuidForMySql(id);
                    cmd.Parameters.Add(idParam);

                    var siloIdParam = new MySqlParameter("@siloid", MySqlDbType.String);
                    siloIdParam.Value = getGuidForMySql(silo);
                    cmd.Parameters.Add(siloIdParam);

                    cmd.Transaction = transaction;
                    cmd.CommandText = @"
            
                                          DELETE f
                                          FROM `Fields` f
                                          INNER JOIN `DataObjects` d ON d.`id` = f.`DataObjectid`
                                          WHERE d.`Collectionid` = UNHEX( @id ) 
                                          AND d.`Collectionsilo` = UNHEX( @siloid );
                    ";

                    var cnt = cmd.ExecuteNonQuery();
                }

                using (var cmd = conn.CreateCommand())
                {
                    var idParam = new MySqlParameter("@id", MySqlDbType.String);
                    idParam.Value = getGuidForMySql(id);
                    cmd.Parameters.Add(idParam);

                    var siloIdParam = new MySqlParameter("@siloid", MySqlDbType.String);
                    siloIdParam.Value = getGuidForMySql(silo);
                    cmd.Parameters.Add(siloIdParam);

                    cmd.Transaction = transaction;
                    cmd.CommandText = @"
                                            DELETE FROM `DataObjects` 
                                            WHERE `Collectionid` = UNHEX( @id ) 
                                            AND `Collectionsilo` = UNHEX( @siloid );";

                    var cnt = cmd.ExecuteNonQuery();
                }

                using (var cmd = conn.CreateCommand())
                {
                    var idParam = new MySqlParameter("@id", MySqlDbType.String);
                    idParam.Value = getGuidForMySql(id);
                    cmd.Parameters.Add(idParam);

                    var siloIdParam = new MySqlParameter("@siloid", MySqlDbType.String);
                    siloIdParam.Value = getGuidForMySql(silo);
                    cmd.Parameters.Add(siloIdParam);

                    cmd.Transaction = transaction;
                    cmd.CommandText = @"
                                            DELETE FROM `Collections` 
                                            WHERE `id` = UNHEX( @id ) 
                                            AND `silo` = UNHEX( @siloid );
                    ";

                    var cnt = cmd.ExecuteNonQuery();
                }

                if (selfCommit)
                {
                    transaction.Commit();
                }
                return null;
            }
            catch (Exception ex)
            {
                if (selfCommit)
                {
                    transaction.Rollback();
                }
                return ex.Message + ex.StackTrace;
            }
        }

        public string DeleteDataObjectCollections(System.Data.Common.DbConnection conn, System.Data.Common.DbTransaction transaction, List<(Guid silo, Guid id)> siloIdPairs, bool selfCommit = true)
        {
            try
            {
                if (siloIdPairs == null || siloIdPairs.Count == 0)
                {
                    return null;
                }

                var idSiloPairs = siloIdPairs
                    .Select(pair => $"(UNHEX('{getGuidForMySql(pair.id)}'), UNHEX('{getGuidForMySql(pair.silo)}'))")
                    .ToList();

                var batchCondition = string.Join(", ", idSiloPairs);

                var deleteFieldsSql = $@"
                    DELETE f
                    FROM `Fields` f
                    INNER JOIN `DataObjects` d ON d.`id` = f.`DataObjectid`
                    WHERE (d.`Collectionid`, d.`Collectionsilo`) IN ({batchCondition});
                ";

                var deleteDataObjectsSql = $@"
                    DELETE FROM `DataObjects`
                    WHERE (`Collectionid`, `Collectionsilo`) IN ({batchCondition});
                ";

                var deleteCollectionsSql = $@"
                    DELETE FROM `Collections`
                    WHERE (`id`, `silo`) IN ({batchCondition});
                ";

                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;

                    // Delete Fields
                    cmd.CommandText = deleteFieldsSql;
                    cmd.ExecuteNonQuery();

                    // Delete DataObjects
                    cmd.CommandText = deleteDataObjectsSql;
                    cmd.ExecuteNonQuery();

                    // Delete Collections
                    cmd.CommandText = deleteCollectionsSql;
                    cmd.ExecuteNonQuery();
                }

                if (selfCommit)
                {
                    transaction.Commit();
                }

                return null;
            }
            catch (Exception ex)
            {
                if (selfCommit)
                {
                    transaction.Rollback();
                }

                return ex.Message + ex.StackTrace;
            }
        }

    }
}

