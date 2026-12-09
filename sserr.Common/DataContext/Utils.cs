using System;
using System.Security.Cryptography;
using System.Text;

namespace sserr.Common
{
    public partial class DataContext
    {
        public static string ConvertGuidForMySql(Guid g)
        {
            return "UNHEX( '" + getGuidForMySql(g) + "' )";
        }

        public static string getGuidForMySql(Guid g)
        {
            //"UNHEX( '2EE4E5EF 5CB1 604A 899ABCF4D8473397' )" };
            //{        efe5e42e b15c 4a60 899abcf4d8473397}

            //var guid = new Guid("efe5e42eb15c4a60899abcf4d8473397");
            var gStr = g.ToString("N").ToUpper();

            var outStr = gStr.Substring(6, 2) +
                        gStr.Substring(4, 2) +
                        gStr.Substring(2, 2) +
                        gStr.Substring(0, 2) +
                        gStr.Substring(10, 2) +
                        gStr.Substring(8, 2) +
                        gStr.Substring(14, 2) +
                        gStr.Substring(12, 2) +
                        gStr.Substring(16, 16);

            return outStr;
            //return "2EE4E5EF5CB1604A899ABCF4D8473397";
        }

        public static Guid getDotNetGuidFromMySqlGuid(string s)
        {
            var str = s.Substring(6, 2) +
                      s.Substring(4, 2) +
                      s.Substring(2, 2) +
                      s.Substring(0, 2) + '-' +
                      s.Substring(10, 2) +
                      s.Substring(8, 2) + '-' +
                      s.Substring(14, 2) +
                      s.Substring(12, 2) + '-' +
                      s.Substring(16, 4) + '-' +
                      s.Substring(s.Length - 12);

            return new Guid(str);
        }

        public static Guid GetGuidFromString(string str)
        {
            HashAlgorithm algorithm = MD5.Create();
            return new Guid(algorithm.ComputeHash(Encoding.UTF8.GetBytes(str)));
        }

        /// <summary>
        /// Reads a nullable integer column that the connector may hand back as a string.
        /// </summary>
        public static int? readNullableInt(System.Data.Common.DbDataReader reader, int ordinal)
        {
            if (reader.IsDBNull(ordinal))
            {
                return null;
            }

            return int.TryParse(Convert.ToString(reader.GetValue(ordinal)), out int value) ? value : (int?)null;
        }
    }
}
