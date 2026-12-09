using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<ControlledVocabularyItem> GetOptionSetWithLike(Guid optionSetId, string term)
        {
            string query = string.Format(@"SELECT
                        UNHEX( REPLACE( UUID(), '-', '' ) ) AS `id`, 
	                    k.setId AS `setId`,
	                    k.`order` AS `order`, 
	                    CAST( k.`key` AS UNSIGNED ) AS `key`,
	                    k.`value` AS `value`, 
	                    k.FieldTypeId AS `fieldTypeId`, 
	                    k.description AS `description`, 
	                    NULL AS `title`, 
	                    k.isActive AS `isActive` 
                    FROM KeyValuePair k 
                    WHERE k.setId = UNHEX('{0}') AND k.isActive = 1 AND k.`value` LIKE '%{1}%';", getGuidForMySql(optionSetId), term);

            return ControlledVocabularyItems.FromSqlRaw(query).ToList();
        }
    }
}
