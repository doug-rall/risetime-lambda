using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<PaycodeRelation> GetPaycodeRelations(string functionDesc)
        {
            var query = string.Format(@"SELECT UNHEX(REPLACE( UUID(), '-', '' )) AS `id`, PERFORMANCE_CLASS_DESC AS `PerformanceClass`, PAY_CODE AS `PayCode` 
                                        FROM paycoderelations 
                                        WHERE GUILD IN (
                                                SELECT DISTINCT GUILD 
                                                FROM paycoderelations
                                                WHERE functions_desc = '{0}'
                                        )
                                        GROUP BY PerformanceClass, PayCode
                                        ORDER BY PerformanceClass, PayCode", functionDesc);

            return PaycodeRelations.FromSqlRaw(query).ToList();
        }
    }
}
