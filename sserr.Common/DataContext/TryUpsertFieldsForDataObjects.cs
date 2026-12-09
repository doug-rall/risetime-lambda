using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;


namespace sserr.Common
{
    public partial class DataContext
    {

        // CHECK selectsToRun !fu.Item3.HasValue vs. fu.Item3.HasValue...

        //// Example of in-memory filtering based on permissions
        //var permittedUpdates = new List<Tuple<Guid, Guid, string>>(); // Holds updates allowed based on permissions
        //foreach (var update in updates)
        //{
        //    // Assuming a method CheckPermission that determines if the update is allowed
        //    if (CheckPermission(update, userPermissions))
        //    {
        //        permittedUpdates.Add(update);
        //    }
        //}

        //// Preparing batch update command
        //var updatesToRun = new StringBuilder();
        //foreach (var update in permittedUpdates)
        //{
        //    // Append each allowed update to the command text
        //    updatesToRun.AppendLine($@"
        //        UPDATE Fields 
        //        SET `value` = '{update.Item3}' 
        //        WHERE FieldTypeid = UNHEX('{ConvertGuidForMySql(update.Item2)}') 
        //        AND DataObjectid = UNHEX('{ConvertGuidForMySql(update.Item1)}');");
        //}

        //// Execute batch update in a single transaction
        //// ...

        //// Return the list of updated record IDs or detailed status as needed


        public List<Guid> TryUpsertFieldsForDataObjects(List<Tuple<Guid, string, Guid?>> fieldUpdates, List<Guid> dataObjectIds, string username, out Exception exception)
        {
            try
            {
                var selectsToRun = string.Empty;
                var arr = dataObjectIds.Select(e => ConvertGuidForMySql(e));
                var ids = string.Join(",", arr);

                foreach (var fu in fieldUpdates)
                {
                    if (!fu.Item3.HasValue) // marked distro as complete should only run if status is not complete already so we don't overwrite date fields
                    {
                        selectsToRun += string.Format(@"
                        SELECT DataObjectid, FieldTypeid, '{0}' 
                        FROM Fields 
                        WHERE (`value` IS NULL OR `value` != '{0}') AND FieldTypeid = UNHEX('{1}') AND DataObjectid IN ( {2} );
                    ", fu.Item2, getGuidForMySql(fu.Item1), ids);
                    }
                }

                if (selectsToRun != string.Empty)
                {
                    var updates = new List<Tuple<Guid, Guid, string>>();

                    using (var conn = CreateConnection())
                    {
                        conn.Open();

                        using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                        {
                            try
                            {
                                using (var cmd = conn.CreateCommand())
                                {
                                    cmd.Transaction = transaction;
                                    cmd.CommandText = selectsToRun;

                                    using (var result = cmd.ExecuteReader())
                                    {
                                        while (result.Read())
                                        {
                                            if (!result.IsDBNull(0) && !result.IsDBNull(1) && !result.IsDBNull(2))
                                            {
                                                updates.Add(new Tuple<Guid, Guid, string>(result.GetGuid(0), result.GetGuid(1), result.GetStringLoose(2)));
                                            }
                                        }
                                    }
                                }

                                var updatesToRun = string.Empty;

                                foreach (var u in updates)
                                {
                                    updatesToRun += string.Format(@"
                                        UPDATE Fields 
                                        SET `value` = '{0}' 
                                        WHERE FieldTypeid = UNHEX('{1}') AND DataObjectid = UNHEX('{2}');", u.Item3, getGuidForMySql(u.Item2), getGuidForMySql(u.Item1));

                                    var relatedUpdates = fieldUpdates.Where(fu => fu.Item3.HasValue && fu.Item3 == u.Item2); // find distro completion and distribution date updates if status passes check

                                    foreach (var ru in relatedUpdates)
                                    {
                                        updatesToRun += string.Format(@"
                                        UPDATE Fields 
                                        SET `value` = '{0}' 
                                        WHERE FieldTypeid = UNHEX('{1}') AND DataObjectid = UNHEX('{2}');", ru.Item2, getGuidForMySql(ru.Item1), getGuidForMySql(u.Item1));
                                    }
                                }

                                if (updatesToRun != string.Empty)
                                {
                                    var distinctDataObjectIds = string.Join(',', updates.Select(u => ConvertGuidForMySql(u.Item1)).Distinct());
                                    updatesToRun += string.Format("UPDATE DataObjects SET Modified = utc_timestamp(), ModifiedBy = '{0}' WHERE id IN ( {1} );", username.Replace("'", "''"), distinctDataObjectIds);

                                    using (var cmd = conn.CreateCommand())
                                    {
                                        cmd.Transaction = transaction;
                                        cmd.CommandText = updatesToRun;
                                        cmd.ExecuteNonQuery();
                                    }
                                }

                                exception = null;

                                transaction.Commit();
                                return updates.Select(u => u.Item1).ToList();
                            }
                            catch (Exception ex)
                            {
                                exception = ex;

                                transaction.Rollback();
                                return null;
                            }
                        }
                    }
                }

                exception = null;

                return null;
            }
            catch (Exception ex)
            {
                exception = ex;

                return null;
            }
        }
    }
}
