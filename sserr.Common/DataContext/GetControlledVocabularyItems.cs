using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using static sserr.Common.TableFields;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<TaxonomyVocabularyItem> GetControlledVocabularyItems(Guid setId)
        {
            //var setIdparam = new MySqlParameter("@setId", MySqlDbType.Binary);
            //setIdparam.Value = setId.ToByteArray();

            var setIdparam = new MySqlParameter("@setId", MySqlDbType.String);
            setIdparam.Value = getGuidForMySql(setId);

            var query = string.Format(@"SELECT UNHEX(REPLACE( UUID(), '-', '' )) AS `id`,
                                                kvp.setId as `setId`,
                                                kvp.order AS `order`,
                                                CAST(kvp.`key` AS UNSIGNED) AS `key`,
                                                kvp.value AS `value`,
                                                kvp.FieldTypeId AS `fieldTypeId`,
                                                kvp.description AS `description`,
                                                cvs.title AS `title`,
                                                kvp.isActive AS `isActive`,
                                                kvp.parentKey AS `parentKey`,
                                                kvp.code AS `code`,
                                                p.pathLabel AS `pathLabel`,
                                                kvp.formerLabel AS `formerLabel`,
                                                kvp.isHistoric AS `isHistoric`
                                         FROM KeyValuePair kvp
                                         INNER JOIN ControlledVocabularySets cvs ON cvs.setId = kvp.setId
                                         LEFT JOIN `vw_KeyValuePairPath` p ON p.`setId` = kvp.`setId` AND p.`key` = kvp.`key`
                                         WHERE kvp.setId = UNHEX(@setId)
                                         ORDER BY kvp.`value`");

            return TaxonomyVocabularyItems.FromSqlRaw(query, setIdparam).ToList();
        }
    }
}
