using System;
using System.Collections.Generic;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<DataObject> GetDataObjectsWithFieldLike(Guid fieldTypeId, string likeField, bool getQueryFields = false, int depth = 0)
        {
            var predicate = string.Format(@"
                id IN (
                    SELECT DataObjectid
                    FROM Fields
                    WHERE FieldTypeid = {0} AND `value` LIKE '%{1}%'
                    GROUP BY DataObjectid
                )
            ", ConvertGuidForMySql(fieldTypeId), likeField.Replace("'", "''"));

            return _loadDataObjects(predicate, false, getQueryFields, out int count, depth);
        }
    }
}
