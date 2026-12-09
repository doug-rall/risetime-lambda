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
        public List<FunctionVocabularyItem> GetFunctionsWithGuild()
        {
            var functions = new List<FunctionVocabularyItem>();

            var functionSetIdparam = new MySqlParameter("@functionSetId", MySqlDbType.String);
            functionSetIdparam.Value = getGuidForMySql(new Guid("167cd72a-d7be-e911-bf57-129d27a4875a"));

            var guildSetIdparam = new MySqlParameter("@guildSetId", MySqlDbType.String);
            guildSetIdparam.Value = getGuidForMySql(new Guid("619ee7a0-c5ba-e911-bf57-129d27a4875a"));

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"SELECT
	                                        `functions`.setId,
	                                        `functions`.`order`,
	                                        `functions`.`key`,
	                                        `functions`.`value`,
	                                        `functions`.`fieldTypeId`,
	                                        `functions`.description,
	                                        'Functions' AS `title`,
	                                        `functions`.isActive,
	                                        `guilds`.`key`
                                        FROM (
	                                        SELECT 
		                                        setId,
		                                        `order`, 
		                                        `value`, 
		                                        description, 
		                                        isActive,
		                                        FieldTypeId AS `fieldTypeid`, 
		                                        CAST(`key` AS UNSIGNED) AS `key`
	                                        FROM KeyValuePair 
	                                        WHERE setId = UNHEX(@functionSetId)
                                        ) `functions`
                                        LEFT JOIN FunctionGuild fg ON `functions`.`key` = fg.FunctionId
                                        LEFT JOIN (
	                                        SELECT 
		                                        CAST(`key` AS UNSIGNED) AS `key`
	                                        FROM KeyValuePair 
	                                        WHERE setId = UNHEX(@guildSetId)
                                        ) `guilds` ON fg.GuildId = `guilds`.`key`;";

                    cmd.Parameters.Add(functionSetIdparam);
                    cmd.Parameters.Add(guildSetIdparam);

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            var setId = result.GetGuid(0);
                            var order = result.GetInt32(1);
                            var key = result.GetInt32(2);
                            var value = result.GetStringLoose(3);
                            var fieldTypeId = result.GetGuid(4);
                            var description = result.IsDBNull(5) ? null : result.GetStringLoose(5);
                            var title = result.GetStringLoose(6);
                            var isActive = result.GetInt32(7);

                            var guildKey = result.IsDBNull(8) ? new Nullable<int>() : result.GetInt32(8);

                            var function = functions.FirstOrDefault(f => f.key == key);

                            if (function == null)
                            {
                                functions.Add(new FunctionVocabularyItem()
                                {
                                    setId = setId,
                                    order = order,
                                    key = key,
                                    value = value,
                                    fieldTypeId = fieldTypeId,
                                    description = description,
                                    title = title,
                                    isActive = isActive,
                                    associations = guildKey.HasValue ? new List<int>() { guildKey.Value } : new List<int>()
                                });
                            }
                            else
                            {
                                if (guildKey.HasValue && !function.associations.Any(a => a == guildKey.Value))
                                {
                                    function.associations.Add(guildKey.Value);
                                }
                            }
                        }
                    }
                }
            }

            return functions.OrderBy(f => f.value).ToList();
        }
    }
}
