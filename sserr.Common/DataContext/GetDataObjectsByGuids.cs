using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<DataObject> GetDataObjectsByGuids(IEnumerable<Guid> guids, bool getQueryFields = false, int depth = 0)
        {
            var predicate = string.Format("id IN ( {0} )", string.Join(',', guids.Select(g => ConvertGuidForMySql(g))));

            return _loadDataObjects(predicate, false, getQueryFields, out int count, depth);
        }
    }
}
