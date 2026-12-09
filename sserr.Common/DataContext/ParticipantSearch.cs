using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System.Collections.Generic;

namespace sserr.Common
{
    public partial class DataContext
    {
        public List<string> ParticipantSearch(string firstName, string lastName, string middleInitial)
        {
            var participants = new List<string>();

            var firstNameParam = new MySqlParameter("@firstName", MySqlDbType.String);
            firstNameParam.Value = firstName;

            var lastNameParam = new MySqlParameter("@lastName", MySqlDbType.String);
            lastNameParam.Value = lastName;

            var middleInitialParam = new MySqlParameter("@middleInitial", MySqlDbType.String);
            middleInitialParam.Value = middleInitial;

            var hasMiddleInitialParam = new MySqlParameter("@hasMiddleInitial", MySqlDbType.Bit);
            hasMiddleInitialParam.Value = !string.IsNullOrEmpty(middleInitial);

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"SELECT 
	                                        (SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('A4FE91158302894D9CA89F44E9A915CD') AND DataObjectid = `first`.DataObjectid) AS `fullname`
                                        FROM Fields `first`
                                        INNER JOIN Fields `last` 
	                                        ON `first`.DataObjectid = `last`.DataObjectid AND `last`.FieldTypeid = UNHEX('D31C95A538B19E4189C254F8230FAA49')
                                        INNER JOIN Fields `mi` 
	                                        ON `first`.DataObjectid = `mi`.DataObjectid AND `mi`.FieldTypeid = UNHEX('9BDA3ECC97EEC945891A447CCD842CA5')
                                        WHERE `first`.FieldTypeid = UNHEX('D66D6CE621A87A47B163EB10404565B9') 
                                          AND (
	                                          ( !@hasMiddleInitial
		                                        AND `first`.`value` = @firstName
		                                        AND `last`.`value` = @lastName
	                                          )
	                                          OR ( 
		                                        @hasMiddleInitial
		                                        AND `first`.`value` = @firstName
		                                        AND `last`.`value` = @lastName
		                                        AND `mi`.`value` = @middleInitial
	                                          )
                                          );";

                    cmd.Parameters.Add(firstNameParam);
                    cmd.Parameters.Add(lastNameParam);
                    cmd.Parameters.Add(middleInitialParam);
                    cmd.Parameters.Add(hasMiddleInitialParam);

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            if (!result.IsDBNull(0))
                            {
                                participants.Add(result.GetStringLoose(0));
                            }
                        }
                    }
                }
            }

            return participants;
        }
    }
}
