using System.Collections.Generic;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        private string createCompositeIdentity(Field compositeIdentifier, IEnumerable<Field> fields)
        {
            if (!string.IsNullOrWhiteSpace(compositeIdentifier.FieldType.pattern))
            {
                var parameters = fields.ToDictionary(e => e.FieldType.key, e => e.value);

                return parameters.Aggregate(compositeIdentifier.FieldType.pattern, (current, parameter) => current.Replace(parameter.Key, parameter.Value.ToString()));
            }

            return null;
        }
    }
}
