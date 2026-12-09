using MySql.Data.MySqlClient;
using System;
using System.Data.Common;

namespace sserr.Common
{
    public partial class DataContext
    {
        private int getNextIdentityForFieldType(DbConnection conn, DbTransaction transaction, Guid fieldType)
        {
            var ident = -1;

            var param = new MySqlParameter("@id", MySqlDbType.VarString);
            param.Value = getGuidForMySql(fieldType);

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.Parameters.Add(param);
                cmd.CommandText = "UPDATE FieldTypes SET identity = identity + 1 WHERE id = UNHEX( @id )";

                cmd.ExecuteNonQuery();
            }

            var success = false;
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.Parameters.Add(param);
                cmd.CommandText = "SELECT identity FROM FieldTypes WHERE id = UNHEX( @id )";

                using (var result = cmd.ExecuteReader())
                {
                    if (result.Read())
                    {
                        ident = result.GetInt32(0);
                        success = true;
                    }
                }
            }

            if (success)
            {
                return ident;
            }

            return -1;
        }
    }
}
