using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System.Collections.Generic;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public List<AdvancedSearchTerm> GetAdvancedSearchTerms(int searchId)
        {
            var terms = new List<AdvancedSearchTerm>();

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    var searchIdParam = new MySqlParameter("@searchId", MySqlDbType.Int32);
                    searchIdParam.Value = searchId;

                    cmd.Parameters.Add(searchIdParam);
                    cmd.CommandText = @"SELECT 
	                                    LOWER(CONCAT(
		                                    MID(HEX(c.`Id`), 7,2),
		                                    MID(HEX(c.`Id`), 5,2),
		                                    MID(HEX(c.`Id`), 3,2),
		                                    LEFT(HEX(c.`Id`), 2),'-',
		                                    MID(HEX(c.`Id`), 11,2),
		                                    MID(HEX(c.`Id`), 9,2),'-',
		                                    MID(HEX(c.`Id`), 15,2),
		                                    MID(HEX(c.`Id`), 13,2),'-',
		                                    MID(HEX(c.`Id`), 17,4), '-', 
		                                    RIGHT(HEX(c.`Id`), 12))) AS `Id`,
	                                    c.`DataType`,
	                                    c.`Name`,
                                        c.`ControlType`,
	                                    LOWER(CONCAT(
		                                    MID(HEX(c.`SetId`), 7,2),
		                                    MID(HEX(c.`SetId`), 5,2),
		                                    MID(HEX(c.`SetId`), 3,2),
		                                    LEFT(HEX(c.`SetId`), 2),'-',
		                                    MID(HEX(c.`SetId`), 11,2),
		                                    MID(HEX(c.`SetId`), 9,2),'-',
		                                    MID(HEX(c.`SetId`), 15,2),
		                                    MID(HEX(c.`SetId`), 13,2),'-',
		                                    MID(HEX(c.`SetId`), 17,4), '-', 
		                                    RIGHT(HEX(c.`SetId`), 12))) as `SetId`,
                                        -- A hierarchical set repeats leaf labels across the tree, so the
                                        -- term list shows the breadcrumb where there is one. Without it
                                        -- the picker offers two entries both reading 'Observation'.
                                        COALESCE(pp.`pathLabel`, p.`value`) AS `Option`,
                                        p.`key` AS `Key`
                                    FROM `advanced_search_columns` c
                                    LEFT JOIN `KeyValuePair` p ON c.`SetId` = p.`setId`
                                    LEFT JOIN `vw_KeyValuePairPath` pp ON pp.`setId` = p.`setId` AND pp.`key` = p.`key`
                                    WHERE c.`SearchId` = @searchId AND (p.isActive = 1 OR p.`key` IS NULL)
                                    ORDER BY c.`Name`, COALESCE(p.`code`, p.`value`);";

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            var id = result.GetStringLoose(0);
                            var dataType = result.GetInt32(1);
                            var name = result.GetStringLoose(2);
                            var controlType = result.GetStringLoose(3);
                            var setId = result.IsDBNull(4) ? null : result.GetStringLoose(4);
                            var option = result.IsDBNull(5) ? null : result.GetStringLoose(5);
                            var optionKey = result.IsDBNull(6) ? null : result.GetStringLoose(6);
                            option = option + "|" + optionKey;

                            var term = terms.FirstOrDefault(t => t.Id == id);

                            if (term == null)
                            {
                                terms.Add(new AdvancedSearchTerm()
                                {
                                    Id = id,
                                    DataType = dataType,
                                    Name = name,
                                    ControlType = controlType,
                                    SetId = setId,
                                    Options = option == null ? new List<string>() : new List<string>() { option }
                                });
                            }
                            else
                            {
                                if (option != null && !term.Options.Any(o => o == option))
                                {
                                    term.Options.Add(option);
                                }
                            }
                        }
                    }
                }
            }

            return terms;
        }
    }
}
