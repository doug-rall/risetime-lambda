using System;
using System.Collections.Generic;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<DataObject> GetDefaultDataObjectsByTemplateId(Guid objectTypeId, int limit = 25, bool getQueryFields = false, int depth = 0)
        {
            var predicate = string.Format("templateId = {0} ORDER BY Modified DESC", ConvertGuidForMySql(objectTypeId));

            return _loadDataObjects(predicate, false, getQueryFields, out int count, depth, false, limit);
        }
    }
}
