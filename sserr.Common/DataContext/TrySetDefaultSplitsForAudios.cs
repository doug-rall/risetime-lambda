using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        private const int AudioStatusLockedKey = 5;
        public bool TrySetDefaultSplitsForAudios(List<Guid> audioGuids, bool isAdmin, string username, out Exception exception)
        {
            // check is admin and audio status
            var collectionCreateHeader = "INSERT INTO Collections (`silo`, `id`, `status`) VALUES {0};";
            var collectionCreateProto = "(UNHEX('DFCB1778E31DB547A952C189B4A3A071'), UNHEX('{0}'), 1)";
            var fieldUpdateProto = "UPDATE Fields SET `value` = '{0}' WHERE FieldTypeid = UNHEX('{1}') AND DataObjectid = UNHEX('{2}');";
            var doUpdateProto = "UPDATE DataObjects SET `Modified` = utc_timestamp(), `ModifiedBy` = '{0}' WHERE id = UNHEX('{1}');";

            var collectionsToCreate = new List<string>();
            var fieldsToUpdate = new List<string>();
            var doObjectsToUpdate = new List<string>();

            try
            {
                using (var conn = CreateConnection())
                {
                    conn.Open();

                    foreach (var audioGuid in audioGuids)
                    {
                        using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                        {
                            try
                            {
                                var audioDetails = getAudioDetails(conn, transaction, audioGuid);

                                if (!isAdmin && audioDetails.Status == AudioStatusLockedKey)
                                {
                                    exception = new Exception("List contains locked audio");

                                    return false;
                                }

                                List<Contributor> contributors;
                                if (!audioDetails.ContributorsCollectionId.HasValue)
                                {
                                    contributors = new List<Contributor>();
                                    audioDetails.ContributorsCollectionId = Guid.NewGuid();

                                    collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(audioDetails.ContributorsCollectionId.Value)));
                                    fieldsToUpdate.Add(string.Format(fieldUpdateProto, "7817cbdf-1de3-47b5-a952-c189b4a3a071_" + audioDetails.ContributorsCollectionId.Value.ToString(), TableFields.Audio.Contributors.MySql, getGuidForMySql(audioGuid)));
                                }
                                else
                                {
                                    contributors = getContributors(conn, transaction, audioDetails.ContributorsCollectionId.Value, audioDetails.ContributorsCollectionSilo.Value);
                                }

                                sortContributors(contributors);

                                List<Split> splits;
                                if (!audioDetails.SplitsCollectionId.HasValue)
                                {
                                    splits = new List<Split>();
                                    audioDetails.SplitsCollectionId = Guid.NewGuid();

                                    collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(audioDetails.SplitsCollectionId.Value)));
                                    fieldsToUpdate.Add(string.Format(fieldUpdateProto, "7817cbdf-1de3-47b5-a952-c189b4a3a071_" + audioDetails.SplitsCollectionId.Value.ToString(), TableFields.Audio.Splits.MySql, getGuidForMySql(audioGuid)));
                                }
                                else
                                {
                                    splits = getSplits(conn, transaction, audioDetails.SplitsCollectionId.Value, audioDetails.SplitsCollectionSilo.Value);
                                }

                                sortSplits(splits, contributors);

                                // generate split sort order UPDATE statements
                                foreach (var split in splits)
                                {
                                    fieldsToUpdate.Add(string.Format(fieldUpdateProto, split.SortId.ToString(), TableFields.AudioSplit.SortId.MySql, getGuidForMySql(split.Id)));
                                }

                                recalculateSplits(splits);

                                foreach (var split in splits)
                                {
                                    fieldsToUpdate.Add(string.Format(fieldUpdateProto, split.WriterShare.ToString(), TableFields.AudioSplit.Wrt_share.MySql, getGuidForMySql(split.Id)));
                                    fieldsToUpdate.Add(string.Format(fieldUpdateProto, split.PercentOwn.ToString(), TableFields.AudioSplit.PercentOwn.MySql, getGuidForMySql(split.Id)));
                                    fieldsToUpdate.Add(string.Format(fieldUpdateProto, split.PercentUsPerf.ToString(), TableFields.AudioSplit.Percent_us_perf.MySql, getGuidForMySql(split.Id)));
                                    fieldsToUpdate.Add(string.Format(fieldUpdateProto, split.PercentIntlPerf.ToString(), TableFields.AudioSplit.Percent_intl_perf.MySql, getGuidForMySql(split.Id)));
                                    fieldsToUpdate.Add(string.Format(fieldUpdateProto, split.PercentCollMech.ToString(), TableFields.AudioSplit.Percent_coll_mech.MySql, getGuidForMySql(split.Id)));
                                    fieldsToUpdate.Add(string.Format(fieldUpdateProto, split.PercentPayMech.ToString(), TableFields.AudioSplit.Percent_pay_mech.MySql, getGuidForMySql(split.Id)));
                                    fieldsToUpdate.Add(string.Format(fieldUpdateProto, split.PercentIntPty, TableFields.AudioSplit.Percent_int_pty.MySql, getGuidForMySql(split.Id)));
                                    fieldsToUpdate.Add(string.Format(fieldUpdateProto, "0", TableFields.AudioSplit.IpiCae.MySql, getGuidForMySql(split.Id)));
                                }

                                fieldsToUpdate.Add(string.Format(fieldUpdateProto, "true", TableFields.Audio.UseDefaultSplitsFormula.MySql, getGuidForMySql(audioGuid)));
                                doObjectsToUpdate.Add(string.Format(doUpdateProto, username.Replace("'", "''"), getGuidForMySql(audioGuid)));
                            }
                            catch (Exception ex)
                            {
                                exception = ex;

                                return false;
                            }
                        }
                    }

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = (collectionsToCreate.Any() ? string.Format(collectionCreateHeader, string.Join(",\n", collectionsToCreate)) : string.Empty) +
                                          string.Join("\n", fieldsToUpdate) +
                                          string.Join("\n", doObjectsToUpdate);

                        cmd.ExecuteNonQuery();
                    }

                    exception = null;

                    return true;
                }
            }
            catch (Exception ex)
            {
                exception = ex;

                return false;
            }
        }
    }
}
