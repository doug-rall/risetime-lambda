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
        private const int PublisherFunctionKey = 72;

        private List<int> getAllowableFunctionsForSplits()
        {
            return new List<int>()
            {
                ArrangerFunctionKey,
                ComposerFunctionKey,
                LyricistFunctionKey
            };
        }

        public class AudioDetails
        {
            public string Series { get; set; }
            public int Season { get; set; }
            public int Status { get; set; }
            public Guid? ContributorsCollectionId { get; set; }
            public Guid? ContributorsCollectionSilo { get; set; }
            public Guid? SplitsCollectionId { get; set; }
            public Guid? SplitsCollectionSilo { get; set; }
            public bool UseDefaultSplitsFormula { get; set; }
        }

        public class ParticipantDetails
        {
            public string FirstName { get; set; }
            public string LastName { get; set; }
            public string MiddleInitial { get; set; }
        }

        public class Contributor
        {
            public Guid Id { get; set; }
            public int SortId { get; set; }
            public Guid Participant { get; set; }
            public string LastName { get; set; }
            public string FirstName { get; set; }
            public string MiddleInitial { get; set; }
            public string Function { get; set; }
            public int FunctionId { get; set; }
            public string Guild { get; set; }
            public int GuildId { get; set; }
            public string Publisher { get; set; }
            public int PublisherId { get; set; }
            public string PerfRts { get; set; }
            public int PerfRtsId { get; set; }
            public bool Contracted { get; set; }
            public bool IsWgaWriter { get; set; }
            public bool Imported { get; set; }
            public Guid ImportedId { get; set; }
            public string ContractGuid { get; set; }
        }

        public class Split
        {
            public Guid Id { get; set; }
            public int SortId { get; set; }
            public Guid Contributor { get; set; }
            public Guid Participant { get; set; }
            public int PerformanceClass { get; set; }
            public string WriterShare { get; set; }
            public string PercentOwn { get; set; }
            public string PercentUsPerf { get; set; }
            public string PercentIntlPerf { get; set; }
            public string PercentCollMech { get; set; }
            public string PercentPayMech { get; set; }
            public string PercentIntPty { get; set; }
            public int PublisherId { get; set; }
            public int PerfRtsId { get; set; }
            public string IpiCae { get; set; }
            public bool IsWgaWriter { get; set; }
            public bool Imported { get; set; }
        }

        public AudioDetails TryInsertContributor(Guid audioGuid, sserr.Common.DataObject contributor, bool isAdmin, string username, out int sortId, out Exception exception)
        {
            sortId = -1;

            var collectionCreateHeader = "INSERT INTO Collections (`silo`, `id`, `status`) VALUES {0};";
            var collectionCreateProto = "(UNHEX('DFCB1778E31DB547A952C189B4A3A071'), UNHEX('{0}'), 1)";
            var doCreateHeader = "INSERT INTO DataObjects ( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` ) VALUES {0};";
            var doCreateProto = "(UNHEX('{0}'), UNHEX('{1}'), 1, UNHEX('{2}'), UNHEX('DFCB1778E31DB547A952C189B4A3A071'), '{3}', utc_timestamp(), '{3}', utc_timestamp())";
            var fieldUpdateProto = "UPDATE Fields SET `value` = '{0}' WHERE FieldTypeid = UNHEX('{1}') AND DataObjectid = UNHEX('{2}');";
            var fieldCreateHeader = "INSERT INTO Fields ( `FieldTypeid`, `DataObjectid`, `id`, `value` ) VALUES {0};";
            var fieldCreateProto = "( UNHEX('{0}'), UNHEX('{1}'), UNHEX('{2}'), {3} )";
            var doUpdateProto = "UPDATE DataObjects SET `Modified` = utc_timestamp(), `ModifiedBy` = '{0}' WHERE id = UNHEX('{1}');";
            var splitIdFieldCreateProto = "INSERT INTO Fields (`FieldTypeid`, `DataObjectid`, `id`, `value`) SELECT UNHEX('{0}'), UNHEX('{1}'), UNHEX(REPLACE(UUID(), '-', '')), (SELECT MAX(CAST(`value` AS UNSIGNED)) + 1 FROM Fields WHERE FieldTypeid = UNHEX('{0}'));";

            var collectionsToCreate = new List<string>();
            var doObjectsToCreate = new List<string>();
            var fieldsToUpdate = new List<string>();
            var fieldsToCreate = new List<string>();
            var doObjectsToUpdate = new List<string>();
            var splitIdFieldsToCreate = new List<string>();

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        var participantGuid = new Guid(getFieldValue("contributor", contributor));


                        var audioDetails = getAudioDetails(conn, transaction, audioGuid);
                        var participantDetails = getParticipantDetails(conn, transaction, participantGuid);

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

                        addContributor(conn, transaction, contributors, contributor, participantDetails);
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

                        addSplits(conn, transaction, splits, contributor);
                        sortSplits(splits, contributors);

                        // generate contributor INSERT statements
                        var contributorMatch = contributors.FirstOrDefault(c => c.Id == contributor.id);

                        if (contributorMatch != null)
                        {
                            sortId = contributorMatch.SortId;

                            var perfRts = !string.IsNullOrEmpty(getFieldValue("society", contributor)) ? "'" + getFieldValue("society", contributor) + "'" : "NULL";
                            var publisher = !string.IsNullOrEmpty(getFieldValue("publisher", contributor)) ? "'" + getFieldValue("publisher", contributor) + "'" : "NULL";

                            doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(contributorMatch.Id), TableFields.AudioContributor.DataObjectType.MySql, getGuidForMySql(audioDetails.ContributorsCollectionId.Value), username.Replace("'", "''")));
                            fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.Contributor.MySql, getGuidForMySql(contributorMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + participantGuid.ToString("D") + "'"));
                            fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.Function.MySql, getGuidForMySql(contributorMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + getFieldValue("function", contributor) + "'"));
                            fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.Guild.MySql, getGuidForMySql(contributorMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + getFieldValue("guild", contributor) + "'"));
                            fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.PerformanceClass.MySql, getGuidForMySql(contributorMatch.Id), getGuidForMySql(Guid.NewGuid()), "NULL"));
                            fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.CopyrightOwner.MySql, getGuidForMySql(contributorMatch.Id), getGuidForMySql(Guid.NewGuid()), "NULL"));
                            fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.PerfRts.MySql, getGuidForMySql(contributorMatch.Id), getGuidForMySql(Guid.NewGuid()), perfRts));
                            fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.Publishers.MySql, getGuidForMySql(contributorMatch.Id), getGuidForMySql(Guid.NewGuid()), publisher));
                            fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.Contracted.MySql, getGuidForMySql(contributorMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + getFieldValue("hasContract", contributor).ToLower() + "'"));
                            fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.IsWgaWriter.MySql, getGuidForMySql(contributorMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + contributorMatch.IsWgaWriter.ToString().ToLower() + "'"));
                            fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.Contract.MySql, getGuidForMySql(contributorMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + getFieldValue("contract", contributor) + "'"));
                            fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.SortId.MySql, getGuidForMySql(contributorMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + contributorMatch.SortId.ToString() + "'"));

                            // generate contributor sort order UPDATE statements
                            foreach (var c in contributors)
                            {
                                fieldsToUpdate.Add(string.Format(fieldUpdateProto, c.SortId.ToString(), TableFields.AudioContributor.SortId.MySql, getGuidForMySql(c.Id)));
                            }

                            // generate split(s) INSERT statements
                            var splitMatch = splits.FirstOrDefault(s => s.Contributor == contributor.id && s.PerformanceClass != PublisherFunctionKey);

                            if (splitMatch != null)
                            {
                                doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(splitMatch.Id), TableFields.AudioSplit.DataObjectType.MySql, getGuidForMySql(audioDetails.SplitsCollectionId.Value), username.Replace("'", "''")));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Contributor.MySql, getGuidForMySql(splitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + contributor.id.ToString("D") + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.ParticipantId.MySql, getGuidForMySql(splitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + participantGuid.ToString("D") + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Publisher.MySql, getGuidForMySql(splitMatch.Id), getGuidForMySql(Guid.NewGuid()), "NULL"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.PerformanceClass.MySql, getGuidForMySql(splitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + getFieldValue("function", contributor) + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Wrt_share.MySql, getGuidForMySql(splitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + splitMatch.WriterShare.ToString() + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.PercentOwn.MySql, getGuidForMySql(splitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + splitMatch.PercentOwn.ToString() + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Percent_us_perf.MySql, getGuidForMySql(splitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + splitMatch.PercentUsPerf.ToString() + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Percent_intl_perf.MySql, getGuidForMySql(splitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + splitMatch.PercentIntlPerf.ToString() + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Percent_pay_mech.MySql, getGuidForMySql(splitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + splitMatch.PercentPayMech.ToString() + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Percent_coll_mech.MySql, getGuidForMySql(splitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + splitMatch.PercentCollMech.ToString() + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Perf_rts.MySql, getGuidForMySql(splitMatch.Id), getGuidForMySql(Guid.NewGuid()), perfRts));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Percent_int_pty.MySql, getGuidForMySql(splitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + splitMatch.PercentIntPty + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.IsWgaWriter.MySql, getGuidForMySql(splitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + splitMatch.IsWgaWriter.ToString().ToLower() + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.SortId.MySql, getGuidForMySql(splitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + splitMatch.SortId.ToString() + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.IpiCae.MySql, getGuidForMySql(splitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'0'"));
                                splitIdFieldsToCreate.Add(string.Format(splitIdFieldCreateProto, TableFields.AudioSplit.Id.MySql, getGuidForMySql(splitMatch.Id)));
                            }

                            var publisherSplitMatch = splits.FirstOrDefault(s => s.Contributor == contributor.id && s.PerformanceClass == PublisherFunctionKey);

                            if (publisherSplitMatch != null)
                            {
                                doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(publisherSplitMatch.Id), TableFields.AudioSplit.DataObjectType.MySql, getGuidForMySql(audioDetails.SplitsCollectionId.Value), username.Replace("'", "''")));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Contributor.MySql, getGuidForMySql(publisherSplitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + contributor.id.ToString("D") + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.ParticipantId.MySql, getGuidForMySql(publisherSplitMatch.Id), getGuidForMySql(Guid.NewGuid()), "NULL"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Publisher.MySql, getGuidForMySql(publisherSplitMatch.Id), getGuidForMySql(Guid.NewGuid()), publisher));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.PerformanceClass.MySql, getGuidForMySql(publisherSplitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + PublisherFunctionKey.ToString() + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Wrt_share.MySql, getGuidForMySql(publisherSplitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + publisherSplitMatch.WriterShare.ToString() + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.PercentOwn.MySql, getGuidForMySql(publisherSplitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + publisherSplitMatch.PercentOwn.ToString() + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Percent_us_perf.MySql, getGuidForMySql(publisherSplitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + publisherSplitMatch.PercentUsPerf.ToString() + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Percent_intl_perf.MySql, getGuidForMySql(publisherSplitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + publisherSplitMatch.PercentIntlPerf.ToString() + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Percent_pay_mech.MySql, getGuidForMySql(publisherSplitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + publisherSplitMatch.PercentPayMech.ToString() + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Percent_coll_mech.MySql, getGuidForMySql(publisherSplitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + publisherSplitMatch.PercentCollMech.ToString() + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Perf_rts.MySql, getGuidForMySql(publisherSplitMatch.Id), getGuidForMySql(Guid.NewGuid()), perfRts));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Percent_int_pty.MySql, getGuidForMySql(publisherSplitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + publisherSplitMatch.PercentIntPty + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.IsWgaWriter.MySql, getGuidForMySql(publisherSplitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + publisherSplitMatch.IsWgaWriter.ToString().ToLower() + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.SortId.MySql, getGuidForMySql(publisherSplitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'" + publisherSplitMatch.SortId.ToString() + "'"));
                                fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.IpiCae.MySql, getGuidForMySql(publisherSplitMatch.Id), getGuidForMySql(Guid.NewGuid()), "'0'"));
                                splitIdFieldsToCreate.Add(string.Format(splitIdFieldCreateProto, TableFields.AudioSplit.Id.MySql, getGuidForMySql(publisherSplitMatch.Id)));
                            }

                            // generate split sort order UPDATE statements
                            foreach (var split in splits)
                            {
                                fieldsToUpdate.Add(string.Format(fieldUpdateProto, split.SortId.ToString(), TableFields.AudioSplit.SortId.MySql, getGuidForMySql(split.Id)));
                            }

                            // recalculate splits and generate UPDATE statements
                            if (audioDetails.UseDefaultSplitsFormula)
                            {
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
                            }
                        }

                        // if contributor is non contracted, add contract
                        // AddTempContracts: send in contributor, isAdmin, series, season, username
                        // update AddTempContracts to deal with isWgaWriter and with transaction

                        bool.TryParse(getFieldValue("hasContract", contributor), out bool hasContract);
                        if (!hasContract)
                        {
                            addTempContracts(conn, transaction, new List<DataObject>() { contributor }, audioDetails.Series, audioDetails.Season, isAdmin, username, out string contractGuid);
                            fieldsToUpdate.Add(string.Format(fieldUpdateProto, "true", TableFields.AudioContributor.Contracted.MySql, getGuidForMySql(contributorMatch.Id)));
                            fieldsToUpdate.Add(string.Format(fieldUpdateProto, contractGuid, TableFields.AudioContributor.Contract.MySql, getGuidForMySql(contributorMatch.Id)));
                        }

                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.CommandText = (collectionsToCreate.Any() ? string.Format(collectionCreateHeader, string.Join(",\n", collectionsToCreate)) : string.Empty) +
                                              string.Format(doCreateHeader, string.Join(",\n", doObjectsToCreate)) +
                                              string.Format(fieldCreateHeader, string.Join(",\n", fieldsToCreate)) +
                                              (splitIdFieldsToCreate.Any() ? string.Join(" ", splitIdFieldsToCreate) : string.Empty) +
                                              string.Join("\n", fieldsToUpdate) +
                                              string.Format(doUpdateProto, username.Replace("'", "''"), getGuidForMySql(audioGuid));

                            cmd.ExecuteNonQuery();
                        }

                        exception = null;

                        transaction.Commit();

                        return audioDetails;
                    }
                    catch (Exception ex)
                    {
                        exception = ex;

                        return null;
                    }
                }
            }
        }

        private void sortSplits(List<Split> splits, List<Contributor> contributors)
        {
            var ids = contributors.OrderBy(c => c.SortId).Select(c => c.Id);

            int i = 0;
            foreach (var id in ids)
            {
                // case where splits have no contributor match?
                var matches = splits.Where(s => s.Contributor == id).ToList();
                var sortedMatches = matches.OrderBy(m => m.PerformanceClass).ToList();

                for (var j = 0; j < sortedMatches.Count(); j++)
                {
                    sortedMatches[j].SortId = i;
                    i++;
                }
            }
        }

        private void sortContributors(List<Contributor> contributors)
        {
            contributors = contributors.OrderBy(c => c.LastName).ThenBy(c => c.FirstName).ThenBy(c => c.MiddleInitial).ThenBy(c => c.Function).ThenBy(c => c.Publisher).ThenBy(c => c.PerfRts).ToList();

            for (var i = 0; i < contributors.Count; i++)
            {
                contributors[i].SortId = i;
            }
        }

        private void addSplits(System.Data.Common.DbConnection conn, System.Data.Common.DbTransaction transaction, List<Split> splits, DataObject contributor)
        {
            var function = Convert.ToInt32(getFieldValue("function", contributor));

            if (getAllowableFunctionsForSplits().Contains(function))
            {
                bool.TryParse(getFieldValue("isWgaWriter", contributor), out bool isWgaWriter);

                splits.Add(new Split()
                {
                    Id = Guid.NewGuid(),
                    Contributor = contributor.id,
                    PerformanceClass = function,
                    WriterShare = "0",
                    PercentOwn = "0",
                    PercentUsPerf = "0",
                    PercentIntlPerf = "0",
                    PercentCollMech = "0",
                    PercentPayMech = "0",
                    PercentIntPty = "0",
                    IsWgaWriter = isWgaWriter
                });

                if (function != ArrangerFunctionKey)
                {
                    splits.Add(new Split()
                    {
                        Id = Guid.NewGuid(),
                        Contributor = contributor.id,
                        PerformanceClass = PublisherFunctionKey,
                        WriterShare = "0",
                        PercentOwn = "0",
                        PercentUsPerf = "0",
                        PercentIntlPerf = "0",
                        PercentCollMech = "0",
                        PercentPayMech = "0",
                        PercentIntPty = "0",
                        IsWgaWriter = isWgaWriter
                    });
                }
            }
        }

        private List<Split> getSplits(System.Data.Common.DbConnection conn, System.Data.Common.DbTransaction transaction, Guid id, Guid silo)
        {
            var splits = new List<Split>();

            using (var cmd = conn.CreateCommand())
            {
                var idParam = new MySqlParameter("@id", MySqlDbType.String);
                idParam.Value = getGuidForMySql(id);

                var siloParam = new MySqlParameter("@silo", MySqlDbType.String);
                siloParam.Value = getGuidForMySql(silo);

                cmd.Transaction = transaction;
                cmd.Parameters.Add(idParam);
                cmd.Parameters.Add(siloParam);
                cmd.CommandText = TableFields.Format(@"

	                                SELECT  d.id,
											UNHEX(CONCAT(
												SUBSTRING(UPPER(REPLACE(`fSplitContributor`.`value`, '-', '')), 7, 2),
												SUBSTRING(UPPER(REPLACE(`fSplitContributor`.`value`, '-', '')), 5, 2),
												SUBSTRING(UPPER(REPLACE(`fSplitContributor`.`value`, '-', '')), 3, 2),
												SUBSTRING(UPPER(REPLACE(`fSplitContributor`.`value`, '-', '')), 1, 2),
												SUBSTRING(UPPER(REPLACE(`fSplitContributor`.`value`, '-', '')), 11, 2),
												SUBSTRING(UPPER(REPLACE(`fSplitContributor`.`value`, '-', '')), 9, 2),
												SUBSTRING(UPPER(REPLACE(`fSplitContributor`.`value`, '-', '')), 15, 2),
												SUBSTRING(UPPER(REPLACE(`fSplitContributor`.`value`, '-', '')), 13, 2),
												SUBSTRING(UPPER(REPLACE(`fSplitContributor`.`value`, '-', '')), 17, 17)
		                                    )) AS `contributor`,
                                            `fSplitWrtShr`.`value` AS `wrtShr`,
		                                    `fSplitPercentOwn`.`value` AS `percentOwn`,
		                                    `fSplitPercentUsPerf`.`value` AS `percentUsPerf`,
		                                    `fSplitPercentIntlPerf`.`value` AS `percentIntlPerf`,
		                                    `fSplitPercentCollMech`.`value` AS `percentCollMech`,
                                            `fSplitPercentPayMech`.`value` AS `percentPayMech`,
                                            `fSplitPercentIntPty`.`value` AS `percentIntPty`,
                                            `fSplitIsWgaWriter`.`value` AS `isWgaWriter`,
                                            `fSplitFunction`.`value` AS `functionId`,
                                            UNHEX(CONCAT(
												SUBSTRING(UPPER(REPLACE(`fSplitParticipant`.`value`, '-', '')), 7, 2),
												SUBSTRING(UPPER(REPLACE(`fSplitParticipant`.`value`, '-', '')), 5, 2),
												SUBSTRING(UPPER(REPLACE(`fSplitParticipant`.`value`, '-', '')), 3, 2),
												SUBSTRING(UPPER(REPLACE(`fSplitParticipant`.`value`, '-', '')), 1, 2),
												SUBSTRING(UPPER(REPLACE(`fSplitParticipant`.`value`, '-', '')), 11, 2),
												SUBSTRING(UPPER(REPLACE(`fSplitParticipant`.`value`, '-', '')), 9, 2),
												SUBSTRING(UPPER(REPLACE(`fSplitParticipant`.`value`, '-', '')), 15, 2),
												SUBSTRING(UPPER(REPLACE(`fSplitParticipant`.`value`, '-', '')), 13, 2),
												SUBSTRING(UPPER(REPLACE(`fSplitParticipant`.`value`, '-', '')), 17, 17)
		                                    )) AS `participant`,
                                            `fSplitPublisher`.`value` AS `publisher`,
                                            `fSplitPerfRts`.`value` AS `perfRts`,
                                            `fSplitIpiCae`.`value` AS `ipiCae`
	                                FROM DataObjects d
	                                INNER JOIN Fields `fSplitContributor` ON d.id = `fSplitContributor`.DataObjectid AND `fSplitContributor`.FieldTypeid = UNHEX('<%AudioSplit.Contributor.MySql%>')
	                                INNER JOIN Fields `fSplitWrtShr` ON d.id = `fSplitWrtShr`.DataObjectid AND `fSplitWrtShr`.FieldTypeid = UNHEX('<%AudioSplit.Wrt_share.MySql%>')
	                                INNER JOIN Fields `fSplitPercentOwn` ON d.id = `fSplitPercentOwn`.DataObjectid AND `fSplitPercentOwn`.FieldTypeid = UNHEX('<%AudioSplit.PercentOwn.MySql%>')
	                                INNER JOIN Fields `fSplitPercentUsPerf` ON d.id = `fSplitPercentUsPerf`.DataObjectid AND `fSplitPercentUsPerf`.FieldTypeid = UNHEX('<%AudioSplit.Percent_us_perf.MySql%>')
	                                INNER JOIN Fields `fSplitPercentIntlPerf` ON d.id = `fSplitPercentIntlPerf`.DataObjectid AND `fSplitPercentIntlPerf`.FieldTypeid = UNHEX('<%AudioSplit.Percent_intl_perf.MySql%>')
	                                INNER JOIN Fields `fSplitPercentCollMech` ON d.id = `fSplitPercentCollMech`.DataObjectid AND `fSplitPercentCollMech`.FieldTypeid = UNHEX('<%AudioSplit.Percent_coll_mech.MySql%>')
                                    INNER JOIN Fields `fSplitPercentPayMech` ON d.id = `fSplitPercentPayMech`.DataObjectid AND `fSplitPercentPayMech`.FieldTypeid = UNHEX('<%AudioSplit.Percent_pay_mech.MySql%>')
                                    INNER JOIN Fields `fSplitPercentIntPty` ON d.id = `fSplitPercentIntPty`.DataObjectid AND `fSplitPercentIntPty`.FieldTypeid = UNHEX('<%AudioSplit.Percent_int_pty.MySql%>')
                                    INNER JOIN Fields `fSplitIsWgaWriter` ON d.id = `fSplitIsWgaWriter`.DataObjectid AND `fSplitIsWgaWriter`.FieldTypeid = UNHEX('<%AudioSplit.IsWgaWriter.MySql%>')
                                    INNER JOIN Fields `fSplitFunction` ON d.id = `fSplitFunction`.DataObjectid AND `fSplitFunction`.FieldTypeid = UNHEX('<%AudioSplit.PerformanceClass.MySql%>')
                                    INNER JOIN Fields `fSplitParticipant` ON d.id = `fSplitParticipant`.DataObjectid AND `fSplitParticipant`.FieldTypeid = UNHEX('<%AudioSplit.ParticipantId.MySql%>')
                                    INNER JOIN Fields `fSplitPublisher` ON d.id = `fSplitPublisher`.DataObjectid AND `fSplitPublisher`.FieldTypeid = UNHEX('<%AudioSplit.Publisher.MySql%>')
                                    INNER JOIN Fields `fSplitPerfRts` ON d.id = `fSplitPerfRts`.DataObjectid AND `fSplitPerfRts`.FieldTypeid = UNHEX('<%AudioSplit.Perf_rts.MySql%>')
                                    INNER JOIN Fields `fSplitIpiCae` ON d.id = `fSplitIpiCae`.DataObjectid AND `fSplitIpiCae`.FieldTypeid = UNHEX('<%AudioSplit.IpiCae.MySql%>')
	                                WHERE d.`status` = 1 AND d.Collectionid = UNHEX(@id) AND d.Collectionsilo = UNHEX(@silo);

                                ");

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        if (!result.IsDBNull(0))
                        {
                            var split = new Split();
                            split.Id = result.GetGuid(0);

                            if (!result.IsDBNull(1))
                            {
                                split.Contributor = result.GetGuid(1); // some 500+ records have no contributor guid
                            }

                            if (!result.IsDBNull(2))
                            {
                                split.WriterShare = result.GetStringLoose(2);
                            }

                            if (!result.IsDBNull(3))
                            {
                                split.PercentOwn = result.GetStringLoose(3);
                            }

                            if (!result.IsDBNull(4))
                            {
                                split.PercentUsPerf = result.GetStringLoose(4);
                            }

                            if (!result.IsDBNull(5))
                            {
                                split.PercentIntlPerf = result.GetStringLoose(5);
                            }

                            if (!result.IsDBNull(6))
                            {
                                split.PercentCollMech = result.GetStringLoose(6);
                            }

                            if (!result.IsDBNull(7))
                            {
                                split.PercentPayMech = result.GetStringLoose(7);
                            }

                            if (!result.IsDBNull(8))
                            {
                                split.PercentIntPty = result.GetStringLoose(8);
                            }

                            if (!result.IsDBNull(9))
                            {
                                if (bool.TryParse(result.GetStringLoose(9), out bool wgaWriter))
                                {
                                    split.IsWgaWriter = wgaWriter;
                                }
                            }

                            if (!result.IsDBNull(10))
                            {
                                var str = result.GetStringLoose(10);

                                if (!string.IsNullOrWhiteSpace(str) && Int32.TryParse(str, out int pc))
                                {
                                    split.PerformanceClass = pc;
                                }
                            }

                            if (!result.IsDBNull(11))
                            {
                                split.Participant = result.GetGuid(11);
                            }

                            if (!result.IsDBNull(12))
                            {
                                var str = result.GetStringLoose(12);

                                if (!string.IsNullOrWhiteSpace(str) && Int32.TryParse(str, out int pi))
                                {
                                    split.PublisherId = pi;
                                }
                            }

                            if (!result.IsDBNull(13))
                            {
                                var str = result.GetStringLoose(13);

                                if (!string.IsNullOrWhiteSpace(str) && Int32.TryParse(str, out int pri))
                                {
                                    split.PerfRtsId = pri;
                                }
                            }

                            if (!result.IsDBNull(14))
                            {
                                split.IpiCae = result.GetStringLoose(14);
                            }

                            splits.Add(split);
                        }
                    }
                }
            }

            return splits;
        }

        private void addContributor(System.Data.Common.DbConnection conn, System.Data.Common.DbTransaction transaction, List<Contributor> contributors, DataObject contributor, ParticipantDetails participantDetails)
        {
            var function = Convert.ToInt32(getFieldValue("function", contributor));
            var guild = Convert.ToInt32(getFieldValue("guild", contributor));
            var publisher = Convert.ToInt32(getFieldValue("publisher", contributor));
            var perfRts = Convert.ToInt32(getFieldValue("society", contributor));

            bool.TryParse(getFieldValue("isWgaWriter", contributor), out bool isWgaWriter);

            using (var cmd = conn.CreateCommand())
            {
                var functionParam = new MySqlParameter("@function", MySqlDbType.Int32);
                functionParam.Value = function;

                var guildParam = new MySqlParameter("@guild", MySqlDbType.Int32);
                guildParam.Value = guild;

                var publisherParam = new MySqlParameter("@publisher", MySqlDbType.Int32);
                publisherParam.Value = publisher;

                var perfRtsParam = new MySqlParameter("@perfRts", MySqlDbType.Int32);
                perfRtsParam.Value = perfRts;

                cmd.Transaction = transaction;
                cmd.Parameters.Add(functionParam);
                cmd.Parameters.Add(guildParam);
                cmd.Parameters.Add(publisherParam);
                cmd.Parameters.Add(perfRtsParam);
                cmd.CommandText = TableFields.Format(@"

                                SELECT `function`.`value`, `guild`.`value`, `publisher`.`value`, `perfRts`.`value`
                                FROM KeyValuePair `function`
                                CROSS JOIN KeyValuePair `guild`
                                CROSS JOIN KeyValuePair `publisher`
                                CROSS JOIN KeyValuePair `perfRts`
                                WHERE `function`.setId = UNHEX('2AD77C16BED711E9BF57129D27A4875A') 
	                                AND `guild`.setId = UNHEX('A0E79E61BAC511E9BF57129D27A4875A')
	                                AND `publisher`.setId = UNHEX('96B09F06476611EABF57129D27A4875A')
	                                AND `perfRts`.setId = UNHEX('CCD0148D420F11EABF57129D27A4875A')
	                                AND `function`.`key` = @function
                                    AND `guild`.`key` = @guild
                                    AND `publisher`.`key` = @publisher
                                    AND `perfRts`.`key` = @perfRts;
                            ");

                using (var result = cmd.ExecuteReader())
                {
                    var c = new Contributor();
                    c.Id = contributor.id;
                    c.LastName = participantDetails.LastName;
                    c.FirstName = participantDetails.FirstName;
                    c.MiddleInitial = participantDetails.MiddleInitial;
                    c.IsWgaWriter = isWgaWriter;

                    if (result.Read())
                    {
                        if (!result.IsDBNull(0))
                        {
                            c.Function = result.GetStringLoose(0);
                        }

                        if (!result.IsDBNull(1))
                        {
                            c.Guild = result.GetStringLoose(1);
                        }

                        if (!result.IsDBNull(2))
                        {
                            c.Publisher = result.GetStringLoose(2);
                        }

                        if (!result.IsDBNull(3))
                        {
                            c.PerfRts = result.GetStringLoose(3);
                        }
                    }

                    contributors.Add(c);
                }
            }
        }

        private List<Contributor> getContributors(System.Data.Common.DbConnection conn, System.Data.Common.DbTransaction transaction, Guid id, Guid silo)
        {
            var contributors = new List<Contributor>();

            using (var cmd = conn.CreateCommand())
            {
                var idParam = new MySqlParameter("@id", MySqlDbType.String);
                idParam.Value = getGuidForMySql(id);

                var siloParam = new MySqlParameter("@silo", MySqlDbType.String);
                siloParam.Value = getGuidForMySql(silo);

                cmd.Transaction = transaction;
                cmd.Parameters.Add(idParam);
                cmd.Parameters.Add(siloParam);
                cmd.CommandText = TableFields.Format(@"

                                    SELECT c.id,
                                           `fParticipantLastName`.`value`,
	                                       `fParticipantFirstName`.`value`,
	                                       `fParticipantMiddleInitial`.`value`,
                                           `functionKvp`.`value`,
                                           `guildKvp`.`value`,
                                           `publisherKvp`.`value`,
                                           `perfRtsKvp`.`value`,
                                           c.`isWgaWriter`,
                                           c.`funcId`,
                                           c.`guildId`,
                                           c.`publisherId`,
                                           c.`perfRtsId`,
                                           c.`participant`,
		                                   c.`contracted`,
                                           c.`contract`
                                    FROM (
	                                    SELECT d.id,
                                               `fContributorFunction`.`value` AS `funcId`,
		                                       `fContributorGuild`.`value` AS `guildId`,
		                                       `fContributorPublisher`.`value` AS `publisherId`,
		                                       `fContributorPerfRts`.`value` AS `perfRtsId`,
		                                       `fContributorIsWgaWriter`.`value` AS `isWgaWriter`,
		                                       `fContributorContracted`.`value` AS `contracted`,
		                                       `fContributorContract`.`value` AS `contract`,
		                                       UNHEX(CONCAT(
			                                    SUBSTRING(UPPER(REPLACE(`fContributorParticipant`.`value`, '-', '')), 7, 2),
			                                    SUBSTRING(UPPER(REPLACE(`fContributorParticipant`.`value`, '-', '')), 5, 2),
			                                    SUBSTRING(UPPER(REPLACE(`fContributorParticipant`.`value`, '-', '')), 3, 2),
			                                    SUBSTRING(UPPER(REPLACE(`fContributorParticipant`.`value`, '-', '')), 1, 2),
			                                    SUBSTRING(UPPER(REPLACE(`fContributorParticipant`.`value`, '-', '')), 11, 2),
			                                    SUBSTRING(UPPER(REPLACE(`fContributorParticipant`.`value`, '-', '')), 9, 2),
			                                    SUBSTRING(UPPER(REPLACE(`fContributorParticipant`.`value`, '-', '')), 15, 2),
			                                    SUBSTRING(UPPER(REPLACE(`fContributorParticipant`.`value`, '-', '')), 13, 2),
			                                    SUBSTRING(UPPER(REPLACE(`fContributorParticipant`.`value`, '-', '')), 17, 17)
		                                      )) AS `participant`
	                                    FROM DataObjects d
	                                    INNER JOIN Fields `fContributorParticipant` ON d.id = `fContributorParticipant`.DataObjectid AND `fContributorParticipant`.FieldTypeid = UNHEX('<%AudioContributor.Contributor.MySql%>')
	                                    INNER JOIN Fields `fContributorFunction` ON d.id = `fContributorFunction`.DataObjectid AND `fContributorFunction`.FieldTypeid = UNHEX('<%AudioContributor.Function.MySql%>')
	                                    INNER JOIN Fields `fContributorGuild` ON d.id = `fContributorGuild`.DataObjectid AND `fContributorGuild`.FieldTypeid = UNHEX('<%AudioContributor.Guild.MySql%>')
	                                    INNER JOIN Fields `fContributorPublisher` ON d.id = `fContributorPublisher`.DataObjectid AND `fContributorPublisher`.FieldTypeid = UNHEX('<%AudioContributor.Publishers.MySql%>')
	                                    INNER JOIN Fields `fContributorPerfRts` ON d.id = `fContributorPerfRts`.DataObjectid AND `fContributorPerfRts`.FieldTypeid = UNHEX('<%AudioContributor.PerfRts.MySql%>')
	                                    INNER JOIN Fields `fContributorIsWgaWriter` ON d.id = `fContributorIsWgaWriter`.DataObjectid AND `fContributorIsWgaWriter`.FieldTypeid = UNHEX('<%AudioContributor.IsWgaWriter.MySql%>')
                                        INNER JOIN Fields `fContributorContracted` ON d.id = `fContributorContracted`.DataObjectid AND `fContributorContracted`.FieldTypeid = UNHEX('<%AudioContributor.Contracted.MySql%>')
                                        INNER JOIN Fields `fContributorContract` ON d.id = `fContributorContract`.DataObjectid AND `fContributorContract`.FieldTypeid = UNHEX('<%AudioContributor.Contract.MySql%>')
	                                    WHERE d.`status` = 1 AND d.Collectionid = UNHEX(@id) AND d.Collectionsilo = UNHEX(@silo)
                                    ) c
                                    LEFT JOIN Fields `fParticipantLastName` ON `fParticipantLastName`.DataObjectid = c.`participant` AND `fParticipantLastName`.FieldTypeid = UNHEX('<%Participant.LastName.MySql%>')
                                    LEFT JOIN Fields `fParticipantFirstName` ON `fParticipantFirstName`.DataObjectid = c.`participant` AND `fParticipantFirstName`.FieldTypeid = UNHEX('<%Participant.FirstName.MySql%>')
                                    LEFT JOIN Fields `fParticipantMiddleInitial` ON `fParticipantMiddleInitial`.DataObjectid = c.`participant` AND `fParticipantMiddleInitial`.FieldTypeid = UNHEX('<%Participant.MiddleInitial.MySql%>')
                                    LEFT JOIN KeyValuePair `functionKvp` ON `functionKvp`.setId = UNHEX('2AD77C16BED711E9BF57129D27A4875A') AND c.`funcId` = `functionKvp`.`key`
                                    LEFT JOIN KeyValuePair `guildKvp` ON `guildKvp`.setId = UNHEX('A0E79E61BAC511E9BF57129D27A4875A') AND c.`guildId` = `guildKvp`.`key`
                                    LEFT JOIN KeyValuePair `publisherKvp` ON `publisherKvp`.setId = UNHEX('96B09F06476611EABF57129D27A4875A') AND c.`publisherId` = `publisherKvp`.`key`
                                    LEFT JOIN KeyValuePair `perfRtsKvp` ON `perfRtsKvp`.setId = UNHEX('CCD0148D420F11EABF57129D27A4875A') AND c.`perfRtsId` = `perfRtsKvp`.`key`;

                                ");

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        if (!result.IsDBNull(0))
                        {
                            var con = new Contributor();
                            con.Id = result.GetGuid(0);

                            if (!result.IsDBNull(1))
                            {
                                con.LastName = result.GetStringLoose(1);
                            }

                            if (!result.IsDBNull(2))
                            {
                                con.FirstName = result.GetStringLoose(2);
                            }

                            if (!result.IsDBNull(3))
                            {
                                con.MiddleInitial = result.GetStringLoose(3);
                            }

                            if (!result.IsDBNull(4))
                            {
                                con.Function = result.GetStringLoose(4);
                            }

                            if (!result.IsDBNull(5))
                            {
                                con.Guild = result.GetStringLoose(5);
                            }

                            if (!result.IsDBNull(6))
                            {
                                con.Publisher = result.GetStringLoose(6);
                            }

                            if (!result.IsDBNull(7))
                            {
                                con.PerfRts = result.GetStringLoose(7);
                            }

                            if (!result.IsDBNull(8))
                            {
                                if (bool.TryParse(result.GetStringLoose(8), out bool wgaWriter))
                                {
                                    con.IsWgaWriter = wgaWriter;
                                }
                            }

                            if (!result.IsDBNull(9))
                            {
                                var str = result.GetStringLoose(9);

                                if (!string.IsNullOrWhiteSpace(str) && Int32.TryParse(str, out int fi))
                                {
                                    con.FunctionId = fi;
                                }
                            }

                            if (!result.IsDBNull(10))
                            {
                                var str = result.GetStringLoose(10);

                                if (!string.IsNullOrWhiteSpace(str) && Int32.TryParse(str, out int gi))
                                {
                                    con.GuildId = gi;
                                }
                            }

                            if (!result.IsDBNull(11))
                            {
                                var str = result.GetStringLoose(11);

                                if (!string.IsNullOrWhiteSpace(str) && Int32.TryParse(str, out int pi))
                                {
                                    con.PublisherId = pi;
                                }
                            }

                            if (!result.IsDBNull(12))
                            {
                                var str = result.GetStringLoose(12);

                                if (!string.IsNullOrWhiteSpace(str) && Int32.TryParse(str, out int pri))
                                {
                                    con.PerfRtsId = pri;
                                }
                            }

                            if (!result.IsDBNull(13))
                            {
                                con.Participant = result.GetGuid(13);
                            }

                            if (!result.IsDBNull(14))
                            {
                                if (bool.TryParse(result.GetStringLoose(14), out bool contracted))
                                {
                                    con.Contracted = contracted;
                                }
                            }

                            if (!result.IsDBNull(15))
                            {
                                try
                                {
                                    con.ContractGuid = result.GetGuid(15).ToString();
                                }
                                catch { }
                            }

                            contributors.Add(con);
                        }
                    }
                }
            }

            return contributors;
        }

        private ParticipantDetails getParticipantDetails(System.Data.Common.DbConnection conn, System.Data.Common.DbTransaction transaction, Guid id)
        {
            var details = new ParticipantDetails();

            using (var cmd = conn.CreateCommand())
            {
                var participantGuidParam = new MySqlParameter("@id", MySqlDbType.String);
                participantGuidParam.Value = getGuidForMySql(id);

                cmd.Transaction = transaction;
                cmd.Parameters.Add(participantGuidParam);
                cmd.CommandText = TableFields.Format(@"

                    SELECT `fParticipantLastName`.`value`,
                            `fParticipantFirstName`.`value`,
                            `fParticipantMiddleInitial`.`value`
                    FROM Fields `fParticipantLastName`
                    INNER JOIN Fields `fParticipantFirstName` ON `fParticipantFirstName`.DataObjectid = `fParticipantLastName`.DataObjectid AND `fParticipantFirstName`.FieldTypeid = UNHEX('<%Participant.FirstName.MySql%>')
                    INNER JOIN Fields `fParticipantMiddleInitial` ON `fParticipantMiddleInitial`.DataObjectid = `fParticipantLastName`.DataObjectid AND `fParticipantMiddleInitial`.FieldTypeid = UNHEX('<%Participant.MiddleInitial.MySql%>')
                    WHERE `fParticipantLastName`.FieldTypeid = UNHEX('<%Participant.LastName.MySql%>')
                        AND `fParticipantLastName`.DataObjectid = UNHEX(@id);
                ");

                using (var result = cmd.ExecuteReader())
                {
                    if (result.Read())
                    {
                        if (!result.IsDBNull(0))
                        {
                            details.LastName = result.GetStringLoose(0);
                        }

                        if (!result.IsDBNull(1))
                        {
                            details.FirstName = result.GetStringLoose(1);
                        }

                        if (!result.IsDBNull(2))
                        {
                            details.MiddleInitial = result.GetStringLoose(2);
                        }
                    }
                }
            }

            return details;
        }

        private AudioDetails getAudioDetails(System.Data.Common.DbConnection conn, System.Data.Common.DbTransaction transaction, Guid id)
        {
            var details = new AudioDetails();

            using (var cmd = conn.CreateCommand())
            {
                var audioGuidParam = new MySqlParameter("@id", MySqlDbType.String);
                audioGuidParam.Value = getGuidForMySql(id);

                cmd.Transaction = transaction;
                cmd.Parameters.Add(audioGuidParam);
                cmd.CommandText = TableFields.Format(@"

                    SELECT 
						CASE
							WHEN `fAudioContributors`.`value` IS NULL THEN NULL
                            WHEN `fAudioContributors`.`value` = '' THEN NULL
                            ELSE
								UNHEX(CONCAT(      
									SUBSTRING(REPLACE(RIGHT(`fAudioContributors`.`value`, 36), '-', ''), 7, 2),
									SUBSTRING(REPLACE(RIGHT(`fAudioContributors`.`value`, 36), '-', ''), 5, 2),
									SUBSTRING(REPLACE(RIGHT(`fAudioContributors`.`value`, 36), '-', ''), 3, 2),
									SUBSTRING(REPLACE(RIGHT(`fAudioContributors`.`value`, 36), '-', ''), 1, 2),
									SUBSTRING(REPLACE(RIGHT(`fAudioContributors`.`value`, 36), '-', ''), 11, 2),
									SUBSTRING(REPLACE(RIGHT(`fAudioContributors`.`value`, 36), '-', ''), 9, 2),
									SUBSTRING(REPLACE(RIGHT(`fAudioContributors`.`value`, 36), '-', ''), 15, 2),
									SUBSTRING(REPLACE(RIGHT(`fAudioContributors`.`value`, 36), '-', ''), 13, 2),
									SUBSTRING(REPLACE(RIGHT(`fAudioContributors`.`value`, 36), '-', ''), 17, 17)
								)) 
                        END AS `contributorsId`,
						CASE
							WHEN `fAudioContributors`.`value` IS NULL THEN NULL
                            WHEN `fAudioContributors`.`value` = '' THEN NULL
                            ELSE
								UNHEX(CONCAT(      
									SUBSTRING(REPLACE(LEFT(`fAudioContributors`.`value`, 36), '-', ''), 7, 2),
									SUBSTRING(REPLACE(LEFT(`fAudioContributors`.`value`, 36), '-', ''), 5, 2),
									SUBSTRING(REPLACE(LEFT(`fAudioContributors`.`value`, 36), '-', ''), 3, 2),
									SUBSTRING(REPLACE(LEFT(`fAudioContributors`.`value`, 36), '-', ''), 1, 2),
									SUBSTRING(REPLACE(LEFT(`fAudioContributors`.`value`, 36), '-', ''), 11, 2),
									SUBSTRING(REPLACE(LEFT(`fAudioContributors`.`value`, 36), '-', ''), 9, 2),
									SUBSTRING(REPLACE(LEFT(`fAudioContributors`.`value`, 36), '-', ''), 15, 2),
									SUBSTRING(REPLACE(LEFT(`fAudioContributors`.`value`, 36), '-', ''), 13, 2),
									SUBSTRING(REPLACE(LEFT(`fAudioContributors`.`value`, 36), '-', ''), 17, 17)
								)) 
                        END AS `contributorsSilo`,
						CASE
							WHEN `fAudioSplits`.`value` IS NULL THEN NULL
                            WHEN `fAudioSplits`.`value` = '' THEN NULL
                            ELSE
								UNHEX(CONCAT(      
									SUBSTRING(REPLACE(RIGHT(`fAudioSplits`.`value`, 36), '-', ''), 7, 2),
									SUBSTRING(REPLACE(RIGHT(`fAudioSplits`.`value`, 36), '-', ''), 5, 2),
									SUBSTRING(REPLACE(RIGHT(`fAudioSplits`.`value`, 36), '-', ''), 3, 2),
									SUBSTRING(REPLACE(RIGHT(`fAudioSplits`.`value`, 36), '-', ''), 1, 2),
									SUBSTRING(REPLACE(RIGHT(`fAudioSplits`.`value`, 36), '-', ''), 11, 2),
									SUBSTRING(REPLACE(RIGHT(`fAudioSplits`.`value`, 36), '-', ''), 9, 2),
									SUBSTRING(REPLACE(RIGHT(`fAudioSplits`.`value`, 36), '-', ''), 15, 2),
									SUBSTRING(REPLACE(RIGHT(`fAudioSplits`.`value`, 36), '-', ''), 13, 2),
									SUBSTRING(REPLACE(RIGHT(`fAudioSplits`.`value`, 36), '-', ''), 17, 17)
								)) 
                        END AS `splitsId`,
						CASE
							WHEN `fAudioSplits`.`value` IS NULL THEN NULL
                            WHEN `fAudioSplits`.`value` = '' THEN NULL
                            ELSE
								UNHEX(CONCAT(      
									SUBSTRING(REPLACE(LEFT(`fAudioSplits`.`value`, 36), '-', ''), 7, 2),
									SUBSTRING(REPLACE(LEFT(`fAudioSplits`.`value`, 36), '-', ''), 5, 2),
									SUBSTRING(REPLACE(LEFT(`fAudioSplits`.`value`, 36), '-', ''), 3, 2),
									SUBSTRING(REPLACE(LEFT(`fAudioSplits`.`value`, 36), '-', ''), 1, 2),
									SUBSTRING(REPLACE(LEFT(`fAudioSplits`.`value`, 36), '-', ''), 11, 2),
									SUBSTRING(REPLACE(LEFT(`fAudioSplits`.`value`, 36), '-', ''), 9, 2),
									SUBSTRING(REPLACE(LEFT(`fAudioSplits`.`value`, 36), '-', ''), 15, 2),
									SUBSTRING(REPLACE(LEFT(`fAudioSplits`.`value`, 36), '-', ''), 13, 2),
									SUBSTRING(REPLACE(LEFT(`fAudioSplits`.`value`, 36), '-', ''), 17, 17)
								)) 
                        END AS `splitsSilo`,
                        `fAudioFormula`.`value` AS `formula`,
                        `fAudioSeries`.`value` AS `series`,
                        `fAudioSeason`.`value` AS `season`,
                        `fAudioStatus`.`value` AS `status`
                    FROM Fields `fAudioContributors`
                    INNER JOIN Fields `fAudioSplits` ON `fAudioContributors`.DataObjectid = `fAudioSplits`.DataObjectid AND `fAudioSplits`.FieldTypeid = UNHEX('<%Audio.Splits.MySql%>')
                    INNER JOIN Fields `fAudioFormula` ON `fAudioContributors`.DataObjectid = `fAudioFormula`.DataObjectid AND `fAudioFormula`.FieldTypeid = UNHEX('<%Audio.UseDefaultSplitsFormula.MySql%>')
                    INNER JOIN Fields `fAudioSeries` ON `fAudioContributors`.DataObjectid = `fAudioSeries`.DataObjectid AND `fAudioSeries`.FieldTypeid = UNHEX('<%Audio.OriginalSeries.MySql%>')
                    INNER JOIN Fields `fAudioSeason` ON `fAudioContributors`.DataObjectid = `fAudioSeason`.DataObjectid AND `fAudioSeason`.FieldTypeid = UNHEX('<%Audio.Season.MySql%>')
                    INNER JOIN Fields `fAudioStatus` ON `fAudioContributors`.DataObjectid = `fAudioStatus`.DataObjectid AND `fAudioStatus`.FieldTypeid = UNHEX('<%Audio.Status.MySql%>')
                    WHERE `fAudioContributors`.FieldTypeid = UNHEX('<%Audio.Contributors.MySql%>') 
                        AND `fAudioContributors`.DataObjectid = UNHEX(@id);
                ");

                using (var result = cmd.ExecuteReader())
                {
                    if (result.Read())
                    {
                        if (!result.IsDBNull(0))
                        {
                            details.ContributorsCollectionId = result.GetGuid(0);
                        }

                        if (!result.IsDBNull(1))
                        {
                            details.ContributorsCollectionSilo = result.GetGuid(1);
                        }

                        if (!result.IsDBNull(2))
                        {
                            details.SplitsCollectionId = result.GetGuid(2);
                        }

                        if (!result.IsDBNull(3))
                        {
                            details.SplitsCollectionSilo = result.GetGuid(3);
                        }

                        if (!result.IsDBNull(4))
                        {
                            var formulaStr = result.GetStringLoose(4);

                            if (Boolean.TryParse(formulaStr, out bool formula))
                            {
                                details.UseDefaultSplitsFormula = formula;
                            }
                        }

                        if (!result.IsDBNull(5))
                        {
                            details.Series = result.GetStringLoose(5);
                        }

                        if (!result.IsDBNull(6))
                        {
                            var str = result.GetStringLoose(6);

                            if (!string.IsNullOrWhiteSpace(str) && Int32.TryParse(str, out int season))
                            {
                                details.Season = season;
                            }
                        }

                        if (!result.IsDBNull(7))
                        {
                            var str = result.GetStringLoose(7);

                            if (!string.IsNullOrWhiteSpace(str) && Int32.TryParse(str, out int status))
                            {
                                details.Status = status;
                            }
                        }
                    }
                }
            }

            return details;
        }

        private void recalculateSplits(List<Split> splits)
        {
            var composers = splits.Where(s => s.PerformanceClass == ComposerFunctionKey).OrderBy(s => s.SortId).ToList();
            var lyricists = splits.Where(s => s.PerformanceClass == LyricistFunctionKey).OrderBy(s => s.SortId).ToList();
            var wipeout = splits.Where(s => s.PerformanceClass != ComposerFunctionKey && s.PerformanceClass != LyricistFunctionKey).OrderBy(s => s.SortId).ToList();

            foreach (var split in splits)
            {
                split.WriterShare = "0";
                split.PercentUsPerf = "0";
                split.PercentIntlPerf = "0";
                split.PercentIntPty = "0";
                split.PercentCollMech = "0";
                split.PercentPayMech = "0";
                split.PercentOwn = "0";
            }

            if (lyricists.Any())
            {
                var wgaLyricists = lyricists.Where(l => l.IsWgaWriter).OrderBy(s => s.SortId).ToList();
                var lyricistsPublishers = splits.Where(s => s.PerformanceClass == PublisherFunctionKey && lyricists.Select(c => c.Contributor).Contains(s.Contributor)).OrderBy(s => s.SortId).ToList();
                var composerPublishers = splits.Where(s => s.PerformanceClass == PublisherFunctionKey && composers.Select(c => c.Contributor).Contains(s.Contributor)).OrderBy(s => s.SortId).ToList();

                distributeWriterShareSplits(composers, lyricists);
                distributPercentOwnAndCollMechSplits(composerPublishers, lyricistsPublishers);
                distributePayMechSplits(composerPublishers, wgaLyricists, lyricistsPublishers);
                distributePerfSplits(composers, composerPublishers, lyricists, lyricistsPublishers);
            }
            else
            {
                var composerWriterShares = distributeSplits(100, composers.Count);

                for (var i = 0; i < composers.Count; i++)
                {
                    composers[i].WriterShare = Convert.ToString(composerWriterShares[i]);
                }

                var publishers = splits.Where(s => s.PerformanceClass == PublisherFunctionKey && composers.Select(c => c.Contributor).Contains(s.Contributor)).OrderBy(s => s.SortId).ToList();
                var publisherPercentShares = distributeSplits(100, publishers.Count);

                for (var i = 0; i < publishers.Count; i++)
                {
                    publishers[i].PercentOwn = Convert.ToString(publisherPercentShares[i]);
                    publishers[i].PercentCollMech = Convert.ToString(publisherPercentShares[i]);
                    publishers[i].PercentPayMech = Convert.ToString(publisherPercentShares[i]);
                }

                var everyone = composers.Concat(publishers).OrderBy(e => e.SortId).ToList();
                var perfShares = distributeSplits(200, everyone.Count);

                for (var i = 0; i < everyone.Count; i++)
                {
                    everyone[i].PercentUsPerf = Convert.ToString(perfShares[i]);
                    everyone[i].PercentIntlPerf = Convert.ToString(perfShares[i]);
                }
            }

            // https://risetime.zendesk.com/agent/tickets/10179

            // wrt_share total: 100
            // percent_own total: 100
            // percent_us_perf total: 200
            // percent_intl_perf total: 200
            // percent_coll_mech total: 100
            // percent_pay_mech total: 100

            // if all composers, then each composer "splits" wrt_share, publishers get no wrt_share
            //                        each publisher "splits" percent_own, composers get no percent_own
            //                        each split "splits" percent_us_perf
            //                        each split "splits" percent_intl_perf
            //                        each publisher "splits" percent_coll_mech, composers get no percent_coll_mech
            //                        each publisher "splits" percent_pay_mech, composers get no percent_coll_mech

            // if composers & wga lyricists, then each composer "splits" wrt_share, publishers get no wrt_share
            //                                    each publisher "splits" percent_own, composers get no percent_own
            //                                    each split "splits" percent_us_perf
            //                                    each split "splits" percent_intl_perf
            //                                    each publisher "splits" percent_coll_mech, composers get no percent_coll_mech
            //                                    each publisher "splits" percent_pay_mech, composers get no percent_coll_mech

            // when there is only a composer there is only one formula and it is very simple:

            //            wrtshare    %own    %usperf %intlperf   %collmech   %paymech    intpty  ipicae
            //composer    100         0       100     100         0           0           0       0
            //publisher   0           100     100     100         100         100         0       0

            // when there are multipe composers there is only one formula and it is very simple:

            //             wrtshare    %own    %usperf %intlperf   %collmech   %paymech    intpty  ipicae
            //composer1    50         0        50      50          0           0           0       0
            //publisher1   0          50       50      50          50          50          0       0
            //composer2    50         0        50      50          0           0           0       0
            //publisher2   0          50       50      50          50          50          0       0

            // When there is composer(s) and lyricist(s) there is two formulas in play... 
            // one if the lyricist is also a WGA writer, and one if they are not.  
            // If they are a WGA writer they share in the "% PAY MECH" split.
            // If they are not that goes all to the publishing company:

            // one composer, one non wga lyricist

            //             wrtshare    %own    %usperf %intlperf   %collmech   %paymech    intpty  ipicae
            //composer     100         0        100    100         0           0           0       0
            //publisher1   0           50       50     50          50          50          0       0
            //lyricist     0           0        0      0           0           0           0       0
            //publisher2   0           50       50     50          50          50          0       0

            // one composer, one wga lyricist

            //             wrtshare    %own    %usperf %intlperf   %collmech   %paymech    intpty  ipicae
            //composer     50          0       50      50          0           0           0       0
            //publisher1   0           50      50      50          50          50          0       0
            //lyricist     50          0       50      50          0           25          0       0
            //publisher2   0           50      50      50          50          25          0       0

            // one composer, two wga lyricist

            //             wrtshare    %own    %usperf %intlperf   %collmech   %paymech    intpty  ipicae
            //composer     50          0       50      50          0           0           0       0
            //publisher1   0           50      50      50          50          50          0       0
            //lyricist1    25          0       25      25          0           12.5        0       0
            //publisher2   0           25      25      25          25          12.5        0       0
            //lyricist2    25          0       25      25          0           12.5        0       0
            //publisher3   0           25      25      25          25          12.5        0       0
        }

        private void distributePerfSplits(List<Split> composers, List<Split> composerPublishers, List<Split> lyricists, List<Split> lyricistPublishers)
        {
            if (composers.Count > 0)
            {
                var perfShares = distributeSplits(100 / ((lyricists.Count > 0 ? 1 : 0) + 1), composers.Count);

                for (var i = 0; i < composers.Count; i++)
                {
                    composers[i].PercentUsPerf = Convert.ToString(perfShares[i]);
                    composers[i].PercentIntlPerf = Convert.ToString(perfShares[i]);
                }
            }

            if (lyricists.Count > 0)
            {
                var perfShares = distributeSplits(100 / ((composers.Count > 0 ? 1 : 0) + 1), lyricists.Count);

                for (var i = 0; i < lyricists.Count; i++)
                {
                    lyricists[i].PercentUsPerf = Convert.ToString(perfShares[i]);
                    lyricists[i].PercentIntlPerf = Convert.ToString(perfShares[i]);
                }
            }

            if (composerPublishers.Count > 0)
            {
                var publisherPerfShares = distributeSplits(100 / ((lyricistPublishers.Count > 0 ? 1 : 0) + 1), composerPublishers.Count);

                for (var i = 0; i < composerPublishers.Count; i++)
                {
                    composerPublishers[i].PercentUsPerf = Convert.ToString(publisherPerfShares[i]);
                    composerPublishers[i].PercentIntlPerf = Convert.ToString(publisherPerfShares[i]);
                }
            }

            if (lyricistPublishers.Count > 0)
            {
                var perfShares = distributeSplits(100 / ((composerPublishers.Count > 0 ? 1 : 0) + 1), lyricistPublishers.Count);

                for (var i = 0; i < lyricistPublishers.Count; i++)
                {
                    lyricistPublishers[i].PercentUsPerf = Convert.ToString(perfShares[i]);
                    lyricistPublishers[i].PercentIntlPerf = Convert.ToString(perfShares[i]);
                }
            }
        }

        private void distributPercentOwnAndCollMechSplits(List<Split> composerPublishers, List<Split> lyricistPublishers)
        {
            if (composerPublishers.Count > 0)
            {
                var shares = distributeSplits(100 / ((lyricistPublishers.Count > 0 ? 1 : 0) + 1), composerPublishers.Count);

                for (var i = 0; i < composerPublishers.Count; i++)
                {
                    composerPublishers[i].PercentOwn = Convert.ToString(shares[i]);
                    composerPublishers[i].PercentCollMech = Convert.ToString(shares[i]);
                }
            }

            if (lyricistPublishers.Count > 0)
            {
                var shares = distributeSplits(100 / ((composerPublishers.Count > 0 ? 1 : 0) + 1), lyricistPublishers.Count);

                for (var i = 0; i < lyricistPublishers.Count(); i++)
                {
                    lyricistPublishers[i].PercentOwn = Convert.ToString(shares[i]);
                    lyricistPublishers[i].PercentCollMech = Convert.ToString(shares[i]);
                }
            }
        }

        private void distributePayMechSplits(List<Split> composerPublishers, List<Split> wgaLyricists, List<Split> lyricistPublishers)
        {
            if (composerPublishers.Count > 0)
            {
                var payMechShares = distributeSplits(100 / ((wgaLyricists.Count > 0 || lyricistPublishers.Count > 0 ? 1 : 0) + 1), composerPublishers.Count);

                for (var i = 0; i < composerPublishers.Count; i++)
                {
                    composerPublishers[i].PercentPayMech = Convert.ToString(payMechShares[i]);
                }
            }


            if (lyricistPublishers.Count > 0)
            {
                // if wga lyricist exists with publisher they split their split of share, make sense?
                // do lyricist publishers for now then tack on wga lyricists
                var payMechShares = distributeSplits(100 / ((composerPublishers.Count > 0 ? 1 : 0) + 1), lyricistPublishers.Count);

                for (var i = 0; i < lyricistPublishers.Count; i++)
                {
                    var match = wgaLyricists.FirstOrDefault(l => l.Contributor == lyricistPublishers[i].Contributor);

                    if (match != null)
                    {
                        var shares = distributeSplits(payMechShares[i], 2);
                        match.PercentPayMech = Convert.ToString(shares[0]);
                        lyricistPublishers[i].PercentPayMech = Convert.ToString(shares[1]);
                    }
                    else
                    {
                        lyricistPublishers[i].PercentPayMech = Convert.ToString(payMechShares[i]);
                    }
                }
            }
        }

        private void distributeWriterShareSplits(List<Split> composers, List<Split> lyricists)
        {
            if (composers.Count > 0)
            {
                var writerShares = distributeSplits(100 / ((lyricists.Count > 0 ? 1 : 0) + 1), composers.Count);

                for (var i = 0; i < composers.Count; i++)
                {
                    composers[i].WriterShare = Convert.ToString(writerShares[i]);
                }
            }

            if (lyricists.Count > 0)
            {
                var writerShares = distributeSplits(100 / ((composers.Count > 0 ? 1 : 0) + 1), lyricists.Count);

                for (var i = 0; i < lyricists.Count; i++)
                {
                    lyricists[i].WriterShare = Convert.ToString(writerShares[i]);
                }
            }
        }

        private List<decimal> distributeSplits(decimal total, int divisor)
        {
            var distribution = new List<decimal>();

            while (divisor > 0)
            {
                var amount = Math.Round(total / divisor, 2);
                total -= amount;

                distribution.Add(amount);
                divisor--;
            }

            distribution.OrderByDescending(d => d);

            return distribution;
        }

        //private List<string> distributeSplitsLegacy(decimal total, int divisor, int divisor2 = 1)
        //{
        //    var distribution = new List<decimal>();

        //    while (divisor > 0)
        //    {
        //        var amount = Math.Round(total / divisor / divisor2, 2);
        //        total -= amount;

        //        distribution.Add(amount);
        //        divisor--;
        //    }

        //    distribution.OrderByDescending(d => d);

        //    return distribution.Select(d => d.ToString()).ToList();
        //}

        //private void recalculateSplitsLegacy(List<Split> splits)
        //{
        //    var composers = splits.Where(s => s.PerformanceClass == ComposerFunctionKey).ToList();
        //    var lyricists = splits.Where(s => s.PerformanceClass == LyricistFunctionKey).ToList();
        //    var wipeout = splits.Where(s => s.PerformanceClass != ComposerFunctionKey && s.PerformanceClass != LyricistFunctionKey).ToList();

        //    foreach (var split in splits)
        //    {
        //        split.WriterShare = "0";
        //        split.PercentUsPerf = "0";
        //        split.PercentIntlPerf = "0";
        //        split.PercentIntPty = "0";
        //        split.PercentCollMech = "0";
        //        split.PercentPayMech = "0";
        //        //split.IpiCae = 0;
        //    }

        //    if (lyricists.Any())
        //    {
        //        var wgaLyricists = lyricists.Where(l => l.IsWgaWriter).ToList();
        //        var wgaLyricistCount = wgaLyricists.Count;

        //        var nonWgaLyricists = lyricists.Where(l => !l.IsWgaWriter).ToList();
        //        var nonWgaLyricistCount = nonWgaLyricists.Count;

        //        var composerCount = composers.Count + (wgaLyricistCount > 0 ? 1 : 0);

        //        for (var i = 0; i < composers.Count; i++)
        //        {
        //            //composers[i].WriterShare = calculateSplitAndHandleRemainder(100, composerCount, i);
        //            composers[i].WriterShare = Convert.ToString(100 / composerCount);
        //            composers[i].PercentIntPty = "0";
        //            //composer.IpiCae = 0;
        //        }

        //        foreach (var lyricist in wgaLyricists)
        //        {
        //            lyricist.WriterShare = (100 / composerCount / wgaLyricistCount).ToString();
        //            lyricist.PercentIntPty = "0";
        //            //lyricist.IpiCae = 0;
        //        }

        //        foreach (var lyricist in nonWgaLyricists)
        //        {
        //            lyricist.WriterShare = "0";
        //            lyricist.PercentUsPerf = "0";
        //            lyricist.PercentIntlPerf = "0";
        //            lyricist.PercentIntPty = "0";
        //            //lyricist.IpiCae = 0;
        //        }

        //        var wgaLyricistsPublishers = splits.Where(s => s.PerformanceClass == PublisherFunctionKey && wgaLyricists.Select(c => c.Contributor).Contains(s.Contributor)).ToList();
        //        var wgaLyricistsPublisherCount = wgaLyricistsPublishers.Count;

        //        var nonWgaLyricistsPublishers = splits.Where(s => s.PerformanceClass == PublisherFunctionKey && nonWgaLyricists.Select(c => c.Contributor).Contains(s.Contributor)).ToList();
        //        var nonWgaLyricistsPublisherCount = nonWgaLyricistsPublishers.Count;

        //        var composerPublishers = splits.Where(s => s.PerformanceClass == PublisherFunctionKey && composers.Select(c => c.Contributor).Contains(s.Contributor)).ToList();
        //        var composerPublisherCount = composerPublishers.Count + (wgaLyricistsPublisherCount > 0 || nonWgaLyricistsPublisherCount > 0 ? 1 : 0);

        //        foreach (var publisher in composerPublishers)
        //        {
        //            publisher.PercentOwn = (100 / composerPublisherCount).ToString();
        //            publisher.PercentCollMech = (100 / composerPublisherCount).ToString();
        //            publisher.PercentPayMech = (100 / composerPublisherCount).ToString();
        //            publisher.PercentIntPty = "0";
        //            //publisher.IpiCae = 0;
        //        }

        //        var lyricistPublisherCount = wgaLyricistsPublisherCount + nonWgaLyricistsPublisherCount;

        //        foreach (var publisher in wgaLyricistsPublishers.Concat(nonWgaLyricistsPublishers))
        //        {
        //            publisher.PercentOwn = (100 / composerPublisherCount / lyricistPublisherCount).ToString();
        //            publisher.PercentCollMech = (100 / composerPublisherCount / lyricistPublisherCount).ToString();
        //            publisher.PercentIntPty = "0";
        //            //publisher.IpiCae = 0;
        //        }

        //        // wga lyricists get a cut of pay mech along with all lyricist publishers after doling out to composers
        //        var leftoverPayMechCount = wgaLyricistCount + lyricistPublisherCount;

        //        foreach (var split in wgaLyricists.Concat(wgaLyricistsPublishers).Concat(nonWgaLyricistsPublishers))
        //        {
        //            split.PercentPayMech = (100 / composerPublisherCount / leftoverPayMechCount).ToString();
        //        }

        //        // perfs:
        //        // wga & composers
        //        // count all composers and composer publishers
        //        // if wga lyricist exists then add 1 to that count, if wga or non wga lyricist publishers exists add another 1 to that count
        //        // 200 / count is us perf & intl perf for composer & composer publisher

        //        // count all wga lyricists and wga lyricist publishers & non wga publishers
        //        // 200 / count above / new count is us perf & intl perf for wga lyricist & wga lyricist publisher
        //        // treat publishers separately from composer & wga lyricists

        //        var composerPerfCount = composers.Count + (wgaLyricistCount > 0 ? 1 : 0);

        //        foreach (var composer in composers)
        //        {
        //            composer.PercentUsPerf = (100 / composerPerfCount).ToString();
        //            composer.PercentIntlPerf = (100 / composerPerfCount).ToString();
        //        }

        //        var lyricistPerfCount = wgaLyricistCount;

        //        foreach (var lyricist in wgaLyricists)
        //        {
        //            lyricist.PercentUsPerf = (100 / composerPerfCount / lyricistPerfCount).ToString();
        //            lyricist.PercentIntlPerf = (100 / composerPerfCount / lyricistPerfCount).ToString();
        //        }

        //        var composerPublisherPerfCount = composerPublishers.Count + (wgaLyricistsPublisherCount > 0 || nonWgaLyricistsPublisherCount > 0 ? 1 : 0);

        //        foreach (var publisher in composerPublishers)
        //        {
        //            publisher.PercentUsPerf = (100 / composerPublisherPerfCount).ToString();
        //            publisher.PercentIntlPerf = (100 / composerPublisherPerfCount).ToString();
        //        }

        //        var lyricistPublisherPerfCount = wgaLyricistsPublisherCount + nonWgaLyricistsPublisherCount;

        //        foreach (var publisher in wgaLyricistsPublishers.Concat(nonWgaLyricistsPublishers))
        //        {
        //            publisher.PercentUsPerf = (100 / composerPublisherPerfCount / lyricistPublisherPerfCount).ToString();
        //            publisher.PercentIntlPerf = (100 / composerPublisherPerfCount / lyricistPublisherPerfCount).ToString();
        //        }
        //    }
        //    else
        //    {
        //        var composerCount = composers.Count;

        //        foreach (var composer in composers)
        //        {
        //            composer.WriterShare = (100 / composerCount).ToString();
        //            composer.PercentIntPty = "0";
        //            //composer.IpiCae = 0;
        //        }

        //        var publishers = splits.Where(s => s.PerformanceClass == PublisherFunctionKey && composers.Select(c => c.Contributor).Contains(s.Contributor)).ToList();
        //        var publisherCount = publishers.Count;

        //        foreach (var publisher in publishers)
        //        {
        //            publisher.PercentOwn = (100 / publisherCount).ToString();
        //            publisher.PercentCollMech = (100 / publisherCount).ToString();
        //            publisher.PercentPayMech = (100 / publisherCount).ToString();
        //            publisher.PercentIntPty = "0";
        //            //publisher.IpiCae = 0;
        //        }

        //        var count = publisherCount + composerCount;

        //        foreach (var split in composers.Concat(publishers))
        //        {
        //            split.PercentUsPerf = (200 / count).ToString();
        //            split.PercentIntlPerf = (200 / count).ToString();
        //        }
        //    }
        //}
    }
}
