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
        public List<PublisherVocabularyItem> GetPublishersWithPerfomingRights()
        {
            var publishers = new List<PublisherVocabularyItem>();

            var publisherSetIdparam = new MySqlParameter("@publisherSetId", MySqlDbType.String);
            publisherSetIdparam.Value = getGuidForMySql(new Guid("069fb096-6647-ea11-bf57-129d27a4875a"));

            var performingRightSetIdparam = new MySqlParameter("@performingRightSetId", MySqlDbType.String);
            performingRightSetIdparam.Value = getGuidForMySql(new Guid("8d14d0cc-0f42-ea11-bf57-129d27a4875a"));

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"SELECT
	                                        `publishers`.setId,
                                            `publishers`.`order`,
                                            `publishers`.`key`,
                                            `publishers`.`value`,
                                            `publishers`.`fieldTypeId`,
                                            `publishers`.description,
                                            'Publishers' AS `title`,
                                            `publishers`.isActive,                      
                                            `performing_rights`.setId,
		                                    `performing_rights`.`order`, 
                                            `performing_rights`.`key`,
		                                    `performing_rights`.`value`, 
                                            `performing_rights`.`fieldTypeid`,
		                                    `performing_rights`.description, 
		                                    'Performing Rights' AS `title`,
		                                    `performing_rights`.isActive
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
	                                        WHERE setId = UNHEX(@publisherSetId)
                                        ) `publishers`
                                        LEFT JOIN PublisherPerformingRights ppr ON `publishers`.`key` = ppr.PublisherId
                                        LEFT JOIN (
	                                        SELECT 
                                                setId,
		                                        `order`, 
		                                        `value`, 
		                                        description, 
		                                        isActive,
		                                        FieldTypeId AS `fieldTypeid`, 
                                                CAST(`key` AS UNSIGNED) AS `key`
	                                        FROM KeyValuePair 
	                                        WHERE setId = UNHEX(@performingRightSetId)
                                        ) `performing_rights` ON ppr.PerformingRightId = `performing_rights`.`key`;";

                    cmd.Parameters.Add(publisherSetIdparam);
                    cmd.Parameters.Add(performingRightSetIdparam);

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

                            var perfRtsKey = result.IsDBNull(10) ? new Nullable<int>() : result.GetInt32(10);

                            var publisher = publishers.FirstOrDefault(p => p.key == key);

                            if (publisher == null)
                            {
                                var pvi = new PublisherVocabularyItem()
                                {
                                    setId = setId,
                                    order = order,
                                    key = key,
                                    value = value,
                                    fieldTypeId = fieldTypeId,
                                    description = description,
                                    title = title,
                                    isActive = isActive,
                                    societies = new List<ControlledVocabularyItem>()
                                };

                                if (perfRtsKey.HasValue)
                                {
                                    var perfRtsSetId = result.GetGuid(8);
                                    var perfRtsOrder = result.GetInt32(9);
                                    var perfRtsValue = result.GetStringLoose(11);
                                    var perfRtsFieldTypeId = result.GetGuid(12);
                                    var perfRtsDescription = result.IsDBNull(13) ? null : result.GetStringLoose(13);
                                    var perfRtsTitle = result.GetStringLoose(14);
                                    var perfRtsIsActive = result.GetInt32(15);

                                    pvi.societies.Add(new ControlledVocabularyItem()
                                    {
                                        setId = perfRtsSetId,
                                        order = perfRtsOrder,
                                        key = perfRtsKey.Value,
                                        value = perfRtsValue,
                                        fieldTypeId = perfRtsFieldTypeId,
                                        description = perfRtsDescription,
                                        title = perfRtsTitle,
                                        isActive = perfRtsIsActive,
                                        id = Guid.Empty
                                    });
                                }

                                publishers.Add(pvi);
                            }
                            else
                            {
                                if (perfRtsKey.HasValue && !publisher.societies.Any(a => a.key == perfRtsKey.Value))
                                {
                                    var perfRtsSetId = result.GetGuid(8);
                                    var perfRtsOrder = result.GetInt32(9);
                                    var perfRtsValue = result.GetStringLoose(11);
                                    var perfRtsFieldTypeId = result.GetGuid(12);
                                    var perfRtsDescription = result.IsDBNull(13) ? null : result.GetStringLoose(13);
                                    var perfRtsTitle = result.GetStringLoose(14);
                                    var perfRtsIsActive = result.GetInt32(15);

                                    publisher.societies.Add(new ControlledVocabularyItem()
                                    {
                                        setId = perfRtsSetId,
                                        order = perfRtsOrder,
                                        key = perfRtsKey.Value,
                                        value = perfRtsValue,
                                        fieldTypeId = perfRtsFieldTypeId,
                                        description = perfRtsDescription,
                                        title = perfRtsTitle,
                                        isActive = perfRtsIsActive,
                                        id = Guid.Empty
                                    });
                                }
                            }
                        }
                    }
                }
            }

            return publishers.OrderBy(p => p.value).ToList();
        }
    }
}
