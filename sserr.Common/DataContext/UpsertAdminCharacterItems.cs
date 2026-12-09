using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace sserr.Common
{
    public partial class DataContext
    {
        public int UpsertAdminCharacterItems(AdminCharacterItem item)
        {
            int id = -1;

            var characterIdParam = new MySqlParameter("@characterid", MySqlDbType.Int32);
            characterIdParam.Value = item.characterid;

            var nameParam = new MySqlParameter("@name", MySqlDbType.String);
            nameParam.Value = item.name;

            var isKeyCharacterParam = new MySqlParameter("@isKeyCharacter", MySqlDbType.Int32);
            isKeyCharacterParam.Value = item.isKeyCharacter;

            var isActiveParam = new MySqlParameter("@isActive", MySqlDbType.Int32);
            isActiveParam.Value = item.isActive;

            if (item.characterid == -1)
            {
                using (var conn = CreateConnection())
                {
                    conn.Open();

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = @"INSERT INTO `Roles` (`name`, `isKeyCharacter`, `isActive`) 
                                            VALUES ( @name, @isKeyCharacter, @isActive ); 
                                            SELECT LAST_INSERT_ID();";

                        cmd.Parameters.Add(nameParam);
                        cmd.Parameters.Add(isKeyCharacterParam);
                        cmd.Parameters.Add(isActiveParam);

                        using (var result = cmd.ExecuteReader())
                        {
                            if (result.Read())
                            {
                                id = result.GetInt32(0);
                            }
                        }
                    }
                }
            }
            else
            {
                id = item.characterid;

                Database.ExecuteSqlRaw("UPDATE `Roles` SET `name` = @name, `isKeyCharacter` = @isKeyCharacter, `isActive` = @isActive WHERE `id` = @characterid", nameParam, characterIdParam, isKeyCharacterParam, isActiveParam);

            }

            return id;
        }
    }
}
