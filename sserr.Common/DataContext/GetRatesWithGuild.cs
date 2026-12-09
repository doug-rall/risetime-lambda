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
        public List<FunctionVocabularyItem> GetRatesWithGuild()
        {
            var rates = new List<FunctionVocabularyItem>();

            var rateSetIdparam = new MySqlParameter("@rateSetId", MySqlDbType.String);
            rateSetIdparam.Value = getGuidForMySql(new Guid("4a1b1c14-d8be-e911-bf57-129d27a4875a"));

            var guildSetIdparam = new MySqlParameter("@guildSetId", MySqlDbType.String);
            guildSetIdparam.Value = getGuidForMySql(new Guid("619ee7a0-c5ba-e911-bf57-129d27a4875a"));

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"SELECT
	                                        `rates`.setId,
	                                        `rates`.`order`,
	                                        `rates`.`key`,
	                                        `rates`.`value`,
	                                        `rates`.`fieldTypeId`,
	                                        `rates`.description,
	                                        'rates' AS `title`,
	                                        `rates`.isActive,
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
	                                        WHERE setId = UNHEX(@rateSetId)
                                        ) `rates`
                                        LEFT JOIN RateGuild rg ON `rates`.`key` = rg.RateId
                                        LEFT JOIN (
	                                        SELECT 
		                                        CAST(`key` AS UNSIGNED) AS `key`
	                                        FROM KeyValuePair 
	                                        WHERE setId = UNHEX(@guildSetId)
                                        ) `guilds` ON rg.GuildId = `guilds`.`key`;";

                    cmd.Parameters.Add(rateSetIdparam);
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

                            int? guildKey = GetSafeInt(result, 8);

                            if (guildKey.HasValue && guildKey.Value == -1)
                            {
                                guildKey = null;
                            }

                            var rate = rates.FirstOrDefault(f => f.key == key);

                            if (rate == null)
                            {
                                rates.Add(new FunctionVocabularyItem()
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
                                if (guildKey.HasValue && !rate.associations.Any(a => a == guildKey.Value))
                                {
                                    rate.associations.Add(guildKey.Value);
                                }
                            }
                        }
                    }
                }
            }

            return rates.OrderBy(f => f.value).ToList();
        }
    }
}
