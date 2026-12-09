using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<ControlledVocabulary> GetListOfControlledVocabularies()
        {
            var query = string.Format(@"SELECT UNHEX(REPLACE( UUID(), '-', '' )) AS `id`,
		                                        kvp.setId as `setId`, 
		                                        kvp.FieldTypeId AS `fieldTypeId`, 
		                                        cvs.title AS `title` 
                                         FROM KeyValuePair kvp 
                                         INNER JOIN `ControlledVocabularySets` cvs ON kvp.setId = cvs.setId
                                         GROUP BY kvp.setId, cvs.title
                                         ORDER BY cvs.title");

            return ControlledVocabularies.FromSqlRaw(query).ToList();
        }
    }
}
