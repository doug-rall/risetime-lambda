using System;
using System.Collections.Generic;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<DataObject> GetDataObjectsIn(List<string> terms, Guid inField)
        {
            var predicate = string.Format(@"
                id IN (
                    SELECT DataObjectid
                    FROM Fields
                    WHERE FieldTypeid = {0} AND `value` IN ({1})
                    GROUP BY DataObjectid
                )
            ", ConvertGuidForMySql(inField), string.Join(',', terms.Select(t => string.Format("'{0}'", t))));

            return _loadDataObjects(predicate, false, false, out int count);
        }
    }
}
