using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        private void updateElapsedTimes(Guid dataObjectId, Field field, IList<Field> fields)
        {
            var status = fields.Where(e => e.FieldType.id == new Guid("ff4b5f24-9371-4eb5-b02c-d69abed81425")).Select(e => e.value).FirstOrDefault(); //video status

            if (string.Compare(status, "LOCKED", true) != 0)
            {
                var valueParam = new MySqlParameter("@value", MySqlDbType.VarString);
                valueParam.Value = dataObjectId.ToString();

                var elapsedTimeParam = new MySqlParameter("@elapsedTime", MySqlDbType.VarString);
                elapsedTimeParam.Value = field.value;

                using (var conn = CreateConnection())
                {
                    conn.Open();

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.Parameters.Add(elapsedTimeParam);
                        cmd.Parameters.Add(valueParam);

                        cmd.CommandText = @"UPDATE Fields
                                            SET `value` = @elapsedTime
                                            WHERE DataObjectid IN (
	                                            SELECT t.DataObjectid FROM (
		                                            SELECT DataObjectid FROM Fields WHERE `value` = @value AND FieldTypeid = UNHEX('FCF38A5D8F24DE45999F4B696ED146A6')
                                                ) t
                                            ) AND FieldTypeid = UNHEX('BED83305EE31CB4C937CA2EC668FD4C5');";

                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }
    }
}
