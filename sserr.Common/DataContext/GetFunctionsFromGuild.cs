using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System.Collections.Generic;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<ControlledVocabularyItem> GetFunctionsFromGuild(int guild)
        {
            var guildParam = new MySqlParameter("@guild", MySqlDbType.Int32);
            guildParam.Value = guild;

            var query = @"
                SELECT
	                UNHEX(REPLACE( UUID(), '-', '' )) AS `id`, 
	                `functions`.setId AS `setId`,
	                `functions`.`order` AS `order`, 
	                CAST(`functions`.`key` AS UNSIGNED) AS `key`,
	                `functions`.`value` AS `value`, 
	                `functions`.FieldTypeId AS `fieldTypeId`, 
	                `functions`.description AS `description`, 
	                NULL AS `title`, 
	                `functions`.isActive AS `isActive` 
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
	                WHERE setId = UNHEX('2AD77C16BED711E9BF57129D27A4875A')
                ) `functions`
                INNER JOIN FunctionGuild fg ON `functions`.`key` = fg.FunctionId
                WHERE fg.GuildId = @guild AND `functions`.isActive = 1;
            ";

            return ControlledVocabularyItems.FromSqlRaw(query, guildParam).ToList();
        }
    }
}
