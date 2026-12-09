using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;

namespace sserr.Common
{
    public partial class DataContext
    {
        public List<Split> CalculateSplits(Guid audioGuid, bool useFormula = true)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    //using (var cmd = conn.CreateCommand())
                    //{
                    //    var audioGuidParam = new MySqlParameter("@id", MySqlDbType.String);
                    //    audioGuidParam.Value = getGuidForMySql(audioGuid);

                    //    var useFormulaParam = new MySqlParameter("@formula", MySqlDbType.String);
                    //    useFormulaParam.Value = useFormula.ToString().ToLower();

                    //    cmd.Transaction = transaction;

                    //    cmd.Parameters.Add(audioGuidParam);
                    //    cmd.Parameters.Add(useFormulaParam);

                    //    cmd.CommandText = TableFields.Format(@"

                    //        UPDATE Fields SET `value` = @formula WHERE FieldTypeid = UNHEX('<%Audio.UseDefaultSplitsFormula.MySql%>') AND DataObjectid = UNHEX(@id);

                    //    ");

                    //    cmd.ExecuteNonQuery();
                    //}

                    if (useFormula)
                    {
                        var audioDetails = getAudioDetails(conn, transaction, audioGuid);

                        if (audioDetails.ContributorsCollectionId.HasValue && audioDetails.ContributorsCollectionSilo.HasValue && audioDetails.SplitsCollectionId.HasValue && audioDetails.SplitsCollectionSilo.HasValue)
                        {
                            var contributors = getContributors(conn, transaction, audioDetails.ContributorsCollectionId.Value, audioDetails.ContributorsCollectionSilo.Value);
                            var splits = getSplits(conn, transaction, audioDetails.SplitsCollectionId.Value, audioDetails.SplitsCollectionSilo.Value);

                            sortSplits(splits, contributors);
                            recalculateSplits(splits);

                            transaction.Commit();

                            return splits;
                        }
                    }

                    transaction.Commit();

                    return null;
                }
            }
        }
    }
}
