using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<IEnumerable<string>> GetDeletes(Guid ot, out List<string> headers)
        {
            var retList = new List<IEnumerable<string>>();

            using (var conn = CreateConnection())
            {
                conn.Open();

                //guid|SES_Item_Id|SES_Language|SES_Series|SES_Prod_Season|SES_Show_No|SES_Prod_Dist_Type|SES_Title|Deleted|DeletedBy
                //guid|SES_Item_Id|SES_Dis_Id|SES_Series|SES_Prod_Season|SES_Prod_Item|SES_Title|SES_Seg_Type|SES_Language|SES_Elaps_Time|Deleted|DeletedBy
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = getDeletesQuery(ot, out headers);

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            var list = new List<string>();
                            for (int i = 0; i < result.FieldCount; ++i)
                            {
                                list.Add(result.IsDBNull(i) ? null : result.GetStringLoose(i));
                            }

                            retList.Add(list);
                        }
                    }
                }
            }

            return retList;
        }

        private string getDeletesQuery(Guid ot, out List<string> headers)
        {
            if (ot == TableFields.Version.DataObjectType.Guid)
            {
                headers = new List<string>() { "guid","SES_Item_Id", "SES_Language", "SES_Series", "SES_Prod_Season", "SES_Show_No", "SES_Prod_Dist_Type", "SES_Title", "Deleted", "DeletedBy" };

                return @"
                    SELECT `id`,
                           `SES_Item_Id`,
                           `SES_Language`,
                           `SES_Series`,
                           `SES_Prod_Season`,
                           `SES_Show_No`,
                           `SES_Prod_Dist_Type`,
                           `SES_Title`,
                           `Deleted`,
                           `DeletedBy`
                    FROM `DeletedVersions`;
                ";
            }
            else if (ot == TableFields.Segment.DataObjectType.Guid)
            {
                headers = new List<string>() { "guid", "SES_Item_Id", "SES_Dis_Id", "SES_Series", "SES_Prod_Season", "SES_Prod_Item", "SES_Title", "SES_Seg_Type", "SES_Language", "SES_Elaps_Time", "Deleted", "DeletedBy" };

                return @"
                    SELECT `id`,
                           `SES_Item_Id`,
                           `SES_Dis_Id`,
                           `SES_Series`,
                           `SES_Prod_Season`,
                           `SES_Prod_Item`,
                           `SES_Title`,
                           `SES_Seg_Type`,
                           `SES_Language`,
                           `SES_Elaps_Time`,
                           `Deleted`,
                           `DeletedBy`
                    FROM `DeletedSegments`;
                ";
            }

            throw new Exception("Object type not found");
        }
    }
}
