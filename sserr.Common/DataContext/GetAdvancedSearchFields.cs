using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<Tuple<Guid, string, int>> GetAdvancedSearchFields(Guid objectTypeId)
        {
            var objectType = this.DataObjectTypes.Include(e => e.fieldTypes).FirstOrDefault(c => c.id == objectTypeId);

            if (objectType != null)
            {
                var retList = new List<Tuple<Guid, string, int>>();
                foreach (var ot in objectType.fieldTypes)
                {
                    retList.Add(new Tuple<Guid, string, int>(ot.id, ot.label, (int)ot.controlType));
                }

                var searchFields = this.SearchFieldTypes.Where(c => c.DataObjectTypeId == objectTypeId);
                foreach (var searchField in searchFields)
                {
                    retList.Add(new Tuple<Guid, string, int>(searchField.id, searchField.label, (int)searchField.controlType));
                }

                return retList;
            }
            else
            {
                throw new ArgumentException("unknown data type: " + objectTypeId.ToString());
            }
        }
    }
}
