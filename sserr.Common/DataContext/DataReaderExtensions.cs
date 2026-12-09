using System;
using System.Data;

namespace sserr.Common
{
    public static class DataReaderExtensions
    {
        // Newer MySql.Data throws InvalidCastException from GetString on non-text columns (e.g. int);
        // older versions converted. Callers rely on the conversion (int.TryParse(result.GetString(i), ...)).
        public static string GetStringLoose(this IDataRecord reader, int ordinal)
        {
            var value = reader.GetValue(ordinal);

            return value as string ?? Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
