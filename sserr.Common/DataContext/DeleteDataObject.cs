using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public string DeleteDataObject(DbConnection conn, DbTransaction transaction, Guid id, bool selfCommit = true)
        {
            try
            {
                using (var cmd = conn.CreateCommand())
                {
                    var idParam = new MySqlParameter("@id", MySqlDbType.String);
                    idParam.Value = getGuidForMySql(id);
                    cmd.Parameters.Add(idParam);

                    cmd.Transaction = transaction;
                    cmd.CommandText = @"DELETE FROM `Fields` WHERE `DataObjectid` = UNHEX( @id );";

                    var cnt = cmd.ExecuteNonQuery();
                }

                using (var cmd = conn.CreateCommand())
                {
                    var idParam = new MySqlParameter("@id", MySqlDbType.String);
                    idParam.Value = getGuidForMySql(id);
                    cmd.Parameters.Add(idParam);

                    cmd.Transaction = transaction;
                    cmd.CommandText = @"DELETE FROM `DataObjects` WHERE `id` = UNHEX( @id );";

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

        public string DeleteDataObjects(DbConnection conn, DbTransaction transaction, List<Guid> ids, bool selfCommit = true)
        {
            try
            {
                if (ids == null || ids.Count == 0)
                {
                    return null;
                }

                var idList = ids
                    .Select(id => $"UNHEX('{getGuidForMySql(id)}')")
                    .ToList();

                var batchCondition = string.Join(", ", idList);

                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = $"DELETE FROM `Fields` WHERE `DataObjectid` IN ({batchCondition});";

                    var cnt = cmd.ExecuteNonQuery();
                }

                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = $"DELETE FROM `DataObjects` WHERE `id` IN ({batchCondition});";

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
    }
}
