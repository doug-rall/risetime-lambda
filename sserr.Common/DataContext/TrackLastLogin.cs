using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace sserr.Common
{
    public partial class DataContext
    {
        // One row per user, keyed on lower-cased email. Needs the PRIMARY KEY from
        // sserr.Setup/Sql/ChangeScripts/Features/last_logins_fix.sql for ON DUPLICATE KEY to fire.
        public bool TrackLastLogin(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return false;
            }

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "INSERT INTO LastLogins (`email`, `date`) VALUES (@email, utc_timestamp()) " +
                                      "ON DUPLICATE KEY UPDATE `date` = utc_timestamp();";

                    var emailParam = new MySqlParameter("@email", MySqlDbType.String);
                    emailParam.Value = email.Trim().ToLowerInvariant();
                    cmd.Parameters.Add(emailParam);

                    cmd.ExecuteNonQuery();
                }
            }

            return true;
        }
    }
}
