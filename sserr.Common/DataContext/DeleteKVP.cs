using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;

namespace sserr.Common
{
    public partial class DataContext
    {
        public string DeleteKVP(Guid setId, string key)
        {
            try
            {
                using (var conn = CreateConnection())
                {
                    conn.Open();

                    using (var cmd = conn.CreateCommand())
                    {
                        var idParam = new MySqlParameter("@setId", MySqlDbType.String);
                        idParam.Value = getGuidForMySql(setId);
                        cmd.Parameters.Add(idParam);

                        var keyParam = new MySqlParameter("@key", MySqlDbType.String);
                        keyParam.Value = key;
                        cmd.Parameters.Add(keyParam);

                        cmd.CommandText = @"DELETE FROM `KeyValuePair` WHERE `setId` = UNHEX( @setId ) AND `key` = @key;";

                        var cnt = cmd.ExecuteNonQuery();
                        return null;
                    }
                }
            }
            catch (Exception ex)
            {
                return ex.Message + ex.StackTrace;
            }
        }
    }
}
