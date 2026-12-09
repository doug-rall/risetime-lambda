using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;

namespace sserr.Common
{
    public partial class DataContext
    {
        public DataObject GetTalentByProfileId(Guid profileId)
        {
            string talentId = null;
            var profileIdParam = new MySqlParameter("@profileId", MySqlDbType.String);
            profileIdParam.Value = profileId.ToString("D");

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.Parameters.Add(profileIdParam);
                    cmd.CommandText = @"

                        SELECT
                        LOWER(CONCAT(
	                        MID(HEX(f.DataObjectid), 7,2),
	                        MID(HEX(f.DataObjectid), 5,2),
	                        MID(HEX(f.DataObjectid), 3,2),
	                        LEFT(HEX(f.DataObjectid), 2),'-',
	                        MID(HEX(f.DataObjectid), 11,2),
	                        MID(HEX(f.DataObjectid), 9,2),'-',
	                        MID(HEX(f.DataObjectid), 15,2),
	                        MID(HEX(f.DataObjectid), 13,2),'-',
	                        MID(HEX(f.DataObjectid), 17,4), '-', 
	                        RIGHT(HEX(f.DataObjectid), 12))) as 'dataobjectid'
                        FROM DataObjects d
                        INNER JOIN Fields f ON d.id = f.DataObjectid AND f.FieldTypeid = UNHEX('5838CEF4BAC711E9BF57129D27A4875A') AND `value` = @profileId
                        WHERE d.`status` = 1 AND d.templateId = UNHEX('DA63CDD5BAC311E9BF57129D27A4875A');

                    ";

                    using (var result = cmd.ExecuteReader())
                    {
                        if (result.Read())
                        {
                            talentId = result.GetStringLoose(0);
                        }
                    }
                }
            }

            Guid id;
            if (talentId != null && Guid.TryParse(talentId, out id))
            {
                return GetDataObject(id);
            }

            return null;
        }
    }
}
