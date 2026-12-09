using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        private const int NotAvailableGuildKey = 4;

        public ControlledVocabularyItem GetGuildFromContract(int participantId, string series, int season, int function, bool onlyContracted, ContractType type)
        {
            string notAvailableQuery = @"SELECT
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
                    WHERE k.setId = UNHEX( 'A0E79E61BAC511E9BF57129D27A4875A' ) AND k.isActive = 1 AND k.`key` = 4;";

            if (!onlyContracted)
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
                    FROM FunctionGuild fg
                    INNER JOIN KeyValuePair k ON k.setId = UNHEX( 'A0E79E61BAC511E9BF57129D27A4875A' ) AND k.isActive = 1 AND k.`key` = fg.GuildId
                    WHERE fg.FunctionId = {0};", function);

                var cvi = ControlledVocabularyItems.FromSqlRaw(query).ToList();

                if (cvi != null && cvi.Count() > 0)
                {
                    return cvi.First();
                }

                cvi = ControlledVocabularyItems.FromSqlRaw(notAvailableQuery).ToList();

                if (cvi != null && cvi.Count() > 0)
                {
                    return cvi.First();
                }
                else
                {
                    return null;
                }
            }
            else
            {
                string query = string.Format(@"
                    SELECT 
                        UNHEX(REPLACE( UUID(), '-', '' )) AS `id`, 
	                    k.setId AS `setId`,
	                    k.`order` AS `order`, 
	                    CAST(k.`key` AS UNSIGNED) AS `key`,
	                    k.`value` AS `value`, 
	                    k.FieldTypeId AS `fieldTypeId`, 
	                    k.description AS `description`, 
	                    NULL AS `title`, 
	                    1 AS `isActive` 
                    FROM (
	                    SELECT
	                       (
			                    SELECT `value`
			                    FROM Fields
			                    WHERE FieldTypeid = UNHEX('9B5624EBBAE411E9BF57129D27A4875A') AND DataObjectid = dataObjs.id
	                       ) AS `function`,
					       (
								SELECT `value`
								FROM Fields
								WHERE FieldTypeid = UNHEX('88AE528EBAE411E9BF57129D27A4875A') AND DataObjectid = dataObjs.id 
						   ) AS `guild`,
	                       (
			                    SELECT `value` 
			                    FROM Fields 
			                    WHERE FieldTypeid = UNHEX('941DCF6DBAE411E9BF57129D27A4875A') AND DataObjectid = dataObjs.id
	                       ) AS `season`, 
	                       (
			                    SELECT `value` 
			                    FROM Fields 
			                    WHERE  FieldTypeid = UNHEX('8D1D77A2BAE411E9BF57129D27A4875A') AND DataObjectid = dataObjs.id
	                       ) AS `series`, 
	                       (
			                    SELECT `value` 
			                    FROM Fields 
			                    WHERE  FieldTypeid = UNHEX('D5C91F83476211EABF57129D27A4875A') AND DataObjectid = dataObjs.id
	                       ) AS `type`  
	                    FROM DataObjects dataObjs
	                    INNER JOIN (
		                    SELECT
		                       (
				                    SELECT UNHEX( 
								                    CONCAT(	
											                    SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 7, 2),
											                    SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 5, 2),
											                    SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 3, 2),
											                    SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 1, 2),
											                    SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 11, 2),
											                    SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 9, 2),
											                    SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 15, 2),
											                    SUBSTRING(UPPER(REPLACE(LEFT(`value`,36) , '-', '')), 13, 2),
											                    SUBSTRING(UPPER(REPLACE(LEFT(`value`,36), '-', '')), 17, 17)
								                    )
				                       )
				                    FROM Fields f 
				                    WHERE  FieldTypeid = UNHEX('4FD455F5BAC711E9BF57129D27A4875A') AND f.DataObjectid = d.DataObjectid
			                    ) AS `contracts_silo`, 
			                    (
				                    SELECT UNHEX( 
								                    CONCAT(	
											                    SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 7, 2),
											                    SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 5, 2),
											                    SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 3, 2),
											                    SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 1, 2),
											                    SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 11, 2),
											                    SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 9, 2),
											                    SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 15, 2),
											                    SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36) , '-', '')), 13, 2),
											                    SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 17, 17)
								                    )
					                    )
				                    FROM Fields f WHERE FieldTypeid = UNHEX('4FD455F5BAC711E9BF57129D27A4875A') and f.DataObjectid = d.DataObjectid 
			                    ) as `contracts_id`
		                    FROM Fields d
		                    WHERE FieldTypeid = UNHEX('8E3441DBBAC511E9BF57129D27A4875A') and `value` = '{0}' AND DataObjectid IN (
			                    SELECT DataObjectid 
			                    FROM Fields 
			                    WHERE FieldTypeid = UNHEX('9464E55EBAC511E9BF57129D27A4875A') AND `value` = '{1}'
		                    )
                    ) AS s ON s.contracts_silo = dataObjs.Collectionsilo AND s.contracts_id = dataObjs.Collectionid ) AS c
                    INNER JOIN KeyValuePair k ON k.`key` = c.`guild` AND k.setId = UNHEX('A0E79E61BAC511E9BF57129D27A4875A')
                    WHERE c.season = '{2}' AND c.series = '{1}' AND c.type = '{3}' AND c.`function` = '{4}'
                    GROUP BY  k.setId, k.`order`, k.`key`, k.`value`, k.FieldTypeId, k.description, k.isActive;
				", participantId.ToString().Replace("'", "''"), series.Replace("'", "''"), season, ((int)type).ToString(), function.ToString().Replace("'", "''"));

                var cvi = ControlledVocabularyItems.FromSqlRaw(query).ToList();

                // get rate associated with contract
                //		if guild count > 1 throw error... eventually put in a guild drop down if more than one exists...
                //		in that case we want to call get rate, or just wrap it all up here? or just do the one function call and be done?
                // pull alloted perfs


                if (cvi != null && cvi.Count() == 1)
                {
                    return cvi.First();
                }

                cvi = ControlledVocabularyItems.FromSqlRaw(notAvailableQuery).ToList();

                if (cvi != null && cvi.Count() == 1)
                {
                    return cvi.First();
                }
                else
                {
                    return null;
                }
            }
        }
    }
}
