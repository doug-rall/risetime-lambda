using System;
using System.Collections.Generic;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<DataObject> GetDataObjectsByTemplateId(Guid objectTypeId, bool getQueryFields = false, int depth = 0)
        {
            var predicate = string.Format("d.templateId = {0}", ConvertGuidForMySql(objectTypeId));

            return _loadDataObjects(predicate, false, getQueryFields, out int count, depth);
        }
    }
}
