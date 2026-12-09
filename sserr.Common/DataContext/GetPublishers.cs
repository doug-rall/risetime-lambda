using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public List<ControlledVocabularyItem> GetPublishers(int participantId, string series, int season, bool onlyContracted)
        {
            string query;

            if (!onlyContracted)
            {
                query = @"SELECT UNHEX(REPLACE( UUID(), '-', '' )) AS `id`, 
		                         kvp.setId as `setId`, 
		                         kvp.`order` AS `order`, 
		                         CAST(kvp.`key` AS UNSIGNED) AS `key`,
		                         kvp.`value` AS `value`, 
		                         kvp.FieldTypeId AS `fieldTypeId`, 
		                         GROUP_CONCAT(pro.`value` ORDER BY pro.`value` SEPARATOR ', ') AS `description`, 
		                         'Publishers' AS `title`, 
		                         kvp.isActive AS `isActive` 
                         FROM KeyValuePair kvp 
                         LEFT JOIN PublisherPerformingRights p ON kvp.`key` = p.PublisherId
                         LEFT JOIN KeyValuePair pro ON p.PerformingRightId = pro.`key`
                         WHERE kvp.setId = UNHEX('96B09F06476611EABF57129D27A4875A')
	                        AND pro.setId = UNHEX('CCD0148D420F11EABF57129D27A4875A') AND pro.isActive = 1
                        GROUP BY kvp.setId, 
		                         kvp.`order`, 
		                         kvp.`key`,
		                         kvp.`value`, 
		                         kvp.FieldTypeId, 
		                         kvp.isActive
                         ORDER BY `value`";
            }
            else
            {
                query = string.Format(@"SELECT UNHEX(REPLACE( UUID(), '-', '' )) AS `id`, 
	                                            kvp.setId as `setId`, 
	                                            kvp.`order` AS `order`, 
	                                            CAST(kvp.`key` AS UNSIGNED) AS `key`,
	                                            kvp.`value` AS `value`, 
	                                            kvp.FieldTypeId AS `fieldTypeId`, 
	                                            GROUP_CONCAT(DISTINCT pro.`value` ORDER BY pro.`value` SEPARATOR ', ') AS `description`,  
	                                            'Publishers' AS `title`, 
	                                            kvp.isActive AS `isActive`  
                                         FROM (
	                                            SELECT
	                                                (
			                                            SELECT `value`
                                                        FROM Fields
                                                        WHERE FieldTypeid = UNHEX('FBFBA8C9476011EABF57129D27A4875A') AND DataObjectid = dataObjs.id
	                                                ) AS `publisher`,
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
                                         INNER JOIN KeyValuePair kvp ON kvp.`key` = c.`publisher`
                                         LEFT JOIN PublisherPerformingRights p ON kvp.`key` = p.PublisherId
                                         LEFT JOIN KeyValuePair pro ON p.PerformingRightId = pro.`key`
										 WHERE kvp.setId = UNHEX('96B09F06476611EABF57129D27A4875A') AND c.season = '{2}' AND c.series = '{1}' and c.`type` = '{3}' 
                                            AND pro.setId = UNHEX('CCD0148D420F11EABF57129D27A4875A') AND pro.isActive = 1
                                         GROUP BY kvp.setId, 
		                                          kvp.`order`, 
		                                          kvp.`key`,
		                                          kvp.`value`, 
		                                          kvp.FieldTypeId, 
		                                          kvp.isActive;",
                                         participantId.ToString().Replace("'", "''"), series.Replace("'", "''"), season, ((int)ContractType.AudioContributor).ToString());
            }

            return ControlledVocabularyItems.FromSqlRaw(query).ToList();
        }
    }
}
