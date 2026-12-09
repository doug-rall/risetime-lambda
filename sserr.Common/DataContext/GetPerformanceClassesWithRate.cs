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
        public List<FunctionVocabularyItem> GetPerformanceClassesWithRate()
        {
            var performanceClasses = new List<FunctionVocabularyItem>();

            var performanceClassSetIdparam = new MySqlParameter("@performanceClassSetId", MySqlDbType.String);
            performanceClassSetIdparam.Value = getGuidForMySql(new Guid("d9c2efe6-8cce-e911-bf57-129d27a4875a"));

            var rateSetIdparam = new MySqlParameter("@rateSetId", MySqlDbType.String);
            rateSetIdparam.Value = getGuidForMySql(new Guid("4a1b1c14-d8be-e911-bf57-129d27a4875a"));

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"SELECT
	                                        `performanceClasses`.setId,
	                                        `performanceClasses`.`order`,
	                                        `performanceClasses`.`key`,
	                                        `performanceClasses`.`value`,
	                                        `performanceClasses`.`fieldTypeId`,
	                                        `performanceClasses`.description,
	                                        'performanceClasses' AS `title`,
	                                        `performanceClasses`.isActive,
	                                        `rates`.`key`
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
	                                        WHERE setId = UNHEX(@performanceClassSetId)
                                        ) `performanceClasses`
                                        LEFT JOIN PerformanceClassRate pcr ON `performanceClasses`.`key` = pcr.PerformanceClassId
                                        LEFT JOIN (
	                                        SELECT 
		                                        CAST(`key` AS UNSIGNED) AS `key`
	                                        FROM KeyValuePair 
	                                        WHERE setId = UNHEX(@rateSetId)
                                        ) `rates` ON pcr.RateId = `rates`.`key`;";

                    cmd.Parameters.Add(performanceClassSetIdparam);
                    cmd.Parameters.Add(rateSetIdparam);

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

                            int? rateKey = GetSafeInt(result, 8);

                            if (rateKey.HasValue && rateKey.Value == -1)
                            {
                                rateKey = null;
                            }

                            var performanceClass = performanceClasses.FirstOrDefault(f => f.key == key);

                            if (performanceClass == null)
                            {
                                performanceClasses.Add(new FunctionVocabularyItem()
                                {
                                    setId = setId,
                                    order = order,
                                    key = key,
                                    value = value,
                                    fieldTypeId = fieldTypeId,
                                    description = description,
                                    title = title,
                                    isActive = isActive,
                                    associations = rateKey.HasValue ? new List<int>() { rateKey.Value } : new List<int>()
                                });
                            }
                            else
                            {
                                if (rateKey.HasValue && !performanceClass.associations.Any(a => a == rateKey.Value))
                                {
                                    performanceClass.associations.Add(rateKey.Value);
                                }
                            }
                        }
                    }
                }
            }

            return performanceClasses.OrderBy(f => f.value).ToList();
        }
    }
}
