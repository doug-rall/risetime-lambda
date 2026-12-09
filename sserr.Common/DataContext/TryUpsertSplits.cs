using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;

namespace sserr.Common
{
    public partial class DataContext
    {
        public bool TryUpsertSplits(Guid audioGuid, bool useFormula, Collection collection, string username, out Exception exception)
        {
            var fieldUpdateProto = "UPDATE Fields SET `value` = '{0}' WHERE FieldTypeid = UNHEX('{1}') AND DataObjectid = UNHEX('{2}');";
            var doUpdateProto = "UPDATE DataObjects SET `Modified` = utc_timestamp(), `ModifiedBy` = '{0}' WHERE id = UNHEX('{1}');";

            var fieldsToUpdate = new List<string>();

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (var cmd = conn.CreateCommand())
                        {
                            var audioGuidParam = new MySqlParameter("@id", MySqlDbType.String);
                            audioGuidParam.Value = getGuidForMySql(audioGuid);

                            var useFormulaParam = new MySqlParameter("@formula", MySqlDbType.String);
                            useFormulaParam.Value = useFormula.ToString().ToLower();

                            cmd.Transaction = transaction;

                            cmd.Parameters.Add(audioGuidParam);
                            cmd.Parameters.Add(useFormulaParam);

                            cmd.CommandText = TableFields.Format(@"

                                UPDATE Fields SET `value` = @formula WHERE FieldTypeid = UNHEX('<%Audio.UseDefaultSplitsFormula.MySql%>') AND DataObjectid = UNHEX(@id);

                            ");

                            cmd.ExecuteNonQuery();
                        }

                        foreach (var dataObject in collection.dataObjects)
                        {
                            fieldsToUpdate.Add(string.Format(fieldUpdateProto, getFieldValueAllowForNulls("wrt_share", dataObject), TableFields.AudioSplit.Wrt_share.MySql, getGuidForMySql(dataObject.id)));
                            fieldsToUpdate.Add(string.Format(fieldUpdateProto, getFieldValueAllowForNulls("percentOwn", dataObject), TableFields.AudioSplit.PercentOwn.MySql, getGuidForMySql(dataObject.id)));
                            fieldsToUpdate.Add(string.Format(fieldUpdateProto, getFieldValueAllowForNulls("percent_us_perf", dataObject), TableFields.AudioSplit.Percent_us_perf.MySql, getGuidForMySql(dataObject.id)));
                            fieldsToUpdate.Add(string.Format(fieldUpdateProto, getFieldValueAllowForNulls("percent_intl_perf", dataObject), TableFields.AudioSplit.Percent_intl_perf.MySql, getGuidForMySql(dataObject.id)));
                            fieldsToUpdate.Add(string.Format(fieldUpdateProto, getFieldValueAllowForNulls("percent_coll_mech", dataObject), TableFields.AudioSplit.Percent_coll_mech.MySql, getGuidForMySql(dataObject.id)));
                            fieldsToUpdate.Add(string.Format(fieldUpdateProto, getFieldValueAllowForNulls("percent_pay_mech", dataObject), TableFields.AudioSplit.Percent_pay_mech.MySql, getGuidForMySql(dataObject.id)));
                            fieldsToUpdate.Add(string.Format(fieldUpdateProto, getFieldValueAllowForNulls("percent_int_pty", dataObject), TableFields.AudioSplit.Percent_int_pty.MySql, getGuidForMySql(dataObject.id)));
                            fieldsToUpdate.Add(string.Format(fieldUpdateProto, getFieldValueAllowForNulls("ipiCae", dataObject), TableFields.AudioSplit.IpiCae.MySql, getGuidForMySql(dataObject.id)));
                        }

                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.CommandText = string.Join("\n", fieldsToUpdate) +
                                              string.Format(doUpdateProto, username.Replace("'", "''"), getGuidForMySql(audioGuid));

                            cmd.ExecuteNonQuery();
                        }

                        exception = null;

                        transaction.Commit();

                        return true;
                    }
                    catch (Exception ex)
                    {
                        exception = ex;

                        return false;
                    }
                }
            }
        }

        private string getFieldValueAllowForNulls(string key, DataObject dataObject)
        {
            var value = getFieldValue(key, dataObject);

            if (value == "null")
            {
                return null;
            }

            return value;
        }
    }
}
