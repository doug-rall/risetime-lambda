using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IList<KeyValuePair> GetOptionSet(Guid optionSet)
        {
            return Options.Where(e => e.setId == optionSet).ToList();
        }
    }
}
