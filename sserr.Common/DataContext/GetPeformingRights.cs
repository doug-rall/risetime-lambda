using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System.Collections.Generic;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<ControlledVocabularyItem> GetPeformingRights(int publisher)
        {
            var publisherParam = new MySqlParameter("@publisher", MySqlDbType.Int32);
            publisherParam.Value = publisher;

            var query = @"
                SELECT
	                UNHEX(REPLACE( UUID(), '-', '' )) AS `id`, 
	                `rights`.setId AS `setId`,
	                `rights`.`order` AS `order`, 
	                CAST(`rights`.`key` AS UNSIGNED) AS `key`,
	                `rights`.`value` AS `value`, 
	                `rights`.FieldTypeId AS `fieldTypeId`, 
	                `rights`.description AS `description`, 
	                NULL AS `title`, 
	                `rights`.isActive AS `isActive` 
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
	                WHERE setId = UNHEX('CCD0148D420F11EABF57129D27A4875A')
                ) `rights`
                INNER JOIN PublisherPerformingRights t ON `rights`.`key` = t.PerformingRightId
                WHERE t.PublisherId = @publisher AND `rights`.isActive = 1;
            ";

            return ControlledVocabularyItems.FromSqlRaw(query, publisherParam).ToList();
        }
    }
}
