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
        public string DeleteContributor(Guid id)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        var splitsToRemove = new List<Guid>();

                        using (var cmd = conn.CreateCommand())
                        {
                            var idParam = new MySqlParameter("@id", MySqlDbType.String);
                            idParam.Value = id.ToString("D");
                            cmd.Parameters.Add(idParam);

                            cmd.Transaction = transaction;
                            cmd.CommandText = TableFields.Format(@"

                                SELECT DataObjectid
                                FROM Fields
                                WHERE FieldTypeid = UNHEX('<%AudioSplit.Contributor.MySql%>') AND `value` = @id;

                            ");

                            using (var result = cmd.ExecuteReader())
                            {
                                while (result.Read())
                                {
                                    if (!result.IsDBNull(0))
                                    {
                                        splitsToRemove.Add(result.GetGuid(0));
                                    }
                                }
                            }
                        }

                        string retVal = null;

                        if (splitsToRemove.Any())
                        {
                            foreach (var split in splitsToRemove)
                            {
                                if (retVal == null)
                                {
                                    retVal = DeleteDataObject(conn, transaction, split, false);
                                }
                            }

                            Guid? contributorsCollectionId = null;
                            Guid? contributorsCollectionSilo = null;
                            Guid? splitsCollectionId = null;
                            Guid? splitsCollectionSilo = null;
                            var useDefaultSplitsFormula = false;

                            using (var cmd = conn.CreateCommand())
                            {
                                var idParam = new MySqlParameter("@id", MySqlDbType.String);
                                idParam.Value = getGuidForMySql(id);
                                cmd.Parameters.Add(idParam);

                                cmd.Transaction = transaction;
                                cmd.CommandText = TableFields.Format(@"
                                    SELECT c.Collectionid,
	                                       c.Collectionsilo,
	                                       DotNetToMySqlGuid(RIGHT(fAudioSplits.`value`, LOCATE('_', fAudioSplits.`value`) - 1)),
	                                       DotNetToMySqlGuid(LEFT(fAudioSplits.`value`, LOCATE('_', fAudioSplits.`value`) - 1)),
                                           fAudioFormula.`value`
                                    FROM (
	                                    SELECT d.Collectionid, d.Collectionsilo, CONVERT( CONCAT( MySqlToDotNetGuid(d.Collectionsilo), '_', MySqlToDotNetGuid(d.Collectionid)) USING latin1 ) AS `value`
	                                    FROM DataObjects d
	                                    WHERE d.id = UNHEX(@id)
                                    ) c
                                    INNER JOIN Fields fAudioContributor ON fAudioContributor.`value` = c.`value` AND fAudioContributor.FieldTypeid = UNHEX('<%Audio.Contributors.MySql%>')
                                    INNER JOIN Fields fAudioSplits ON fAudioContributor.DataObjectid = fAudioSplits.DataObjectid AND fAudioSplits.FieldTypeid = UNHEX('<%Audio.Splits.MySql%>')
                                    INNER JOIN Fields fAudioFormula ON fAudioContributor.DataObjectid = fAudioFormula.DataObjectid AND fAudioFormula.FieldTypeid = UNHEX('<%Audio.UseDefaultSplitsFormula.MySql%>');
                                ");

                                using (var result = cmd.ExecuteReader())
                                {
                                    if (result.Read())
                                    {
                                        if (!result.IsDBNull(0))
                                        {
                                            contributorsCollectionId = result.GetGuid(0);
                                        }

                                        if (!result.IsDBNull(1))
                                        {
                                            contributorsCollectionSilo = result.GetGuid(1);
                                        }

                                        if (!result.IsDBNull(2))
                                        {
                                            splitsCollectionId = result.GetGuid(2);
                                        }

                                        if (!result.IsDBNull(3))
                                        {
                                            splitsCollectionSilo = result.GetGuid(3);
                                        }

                                        if (!result.IsDBNull(4))
                                        {
                                            var formulaStr = result.GetStringLoose(4);

                                            if (Boolean.TryParse(formulaStr, out bool formula))
                                            {
                                                useDefaultSplitsFormula = formula;
                                            }
                                        }
                                    }
                                }
                            }

                            if (useDefaultSplitsFormula && contributorsCollectionId.HasValue && contributorsCollectionSilo.HasValue && splitsCollectionId.HasValue && splitsCollectionSilo.HasValue)
                            {
                                var fieldUpdateProto = "UPDATE Fields SET `value` = '{0}' WHERE FieldTypeid = UNHEX('{1}') AND DataObjectid = UNHEX('{2}');";
                                var fieldsToUpdate = new List<string>();

                                var contributors = getContributors(conn, transaction, contributorsCollectionId.Value, contributorsCollectionSilo.Value);
                                var splits = getSplits(conn, transaction, splitsCollectionId.Value, splitsCollectionSilo.Value);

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

                                if (fieldsToUpdate.Any())
                                {
                                    using (var cmd = conn.CreateCommand())
                                    {
                                        cmd.CommandText = string.Join("\n", fieldsToUpdate);

                                        cmd.ExecuteNonQuery();
                                    }
                                }
                            }
                        }

                        if (retVal == null)
                        {
                            retVal = DeleteDataObject(conn, transaction, id, false);
                        }

                        if (retVal == null)
                        {
                            transaction.Commit();
                        }
                        else
                        {
                            transaction.Rollback();
                        }

                        return retVal;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return ex.Message + ex.StackTrace;
                    }
                }
            }
        }
    }
}
