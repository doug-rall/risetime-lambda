using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public AudioDetails TryImportContributors(Guid importFromAudioGuid, Guid importToAudioGuid, string username, out Exception exception)
        {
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
                        var importFromAudioDetails = getAudioDetails(conn, transaction, importFromAudioGuid);
                        var importToAudioDetails = getAudioDetails(conn, transaction, importToAudioGuid);

                        if (importFromAudioDetails.Series == importToAudioDetails.Series && importFromAudioDetails.Season == importToAudioDetails.Season)
                        {
                            if (importFromAudioDetails.ContributorsCollectionId.HasValue)
                            {
                                var importedContributors = getContributors(conn, transaction, importFromAudioDetails.ContributorsCollectionId.Value, importFromAudioDetails.ContributorsCollectionSilo.Value);

                                if (importedContributors.Any())
                                {
                                    List<Contributor> contributors;
                                    if (!importToAudioDetails.ContributorsCollectionId.HasValue)
                                    {
                                        contributors = new List<Contributor>();
                                        importToAudioDetails.ContributorsCollectionId = Guid.NewGuid();

                                        collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(importToAudioDetails.ContributorsCollectionId.Value)));
                                        fieldsToUpdate.Add(string.Format(fieldUpdateProto, "7817cbdf-1de3-47b5-a952-c189b4a3a071_" + importToAudioDetails.ContributorsCollectionId.Value.ToString(), TableFields.Audio.Contributors.MySql, getGuidForMySql(importToAudioGuid)));
                                    }
                                    else
                                    {
                                        contributors = getContributors(conn, transaction, importToAudioDetails.ContributorsCollectionId.Value, importToAudioDetails.ContributorsCollectionSilo.Value);
                                    }

                                    // add and dedupe contributors
                                    contributors.AddRange(importedContributors.Select(c => { c.ImportedId = Guid.NewGuid(); c.Imported = true; return c; }).ToList()); // set new guids for imported contributors

                                    // generate contributor INSERT statements
                                    var contributorInserts = contributors.Where(c => c.Imported).ToList();

                                    foreach (var contributor in contributorInserts)
                                    {
                                        doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(contributor.ImportedId), TableFields.AudioContributor.DataObjectType.MySql, getGuidForMySql(importToAudioDetails.ContributorsCollectionId.Value), username.Replace("'", "''")));
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.Contributor.MySql, getGuidForMySql(contributor.ImportedId), getGuidForMySql(Guid.NewGuid()), contributor.Participant == Guid.Empty ? "NULL" : "'" + contributor.Participant.ToString("D") + "'"));
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.Function.MySql, getGuidForMySql(contributor.ImportedId), getGuidForMySql(Guid.NewGuid()), !string.IsNullOrEmpty(contributor.Function) ? "'" + contributor.FunctionId + "'" : "NULL"));
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.Guild.MySql, getGuidForMySql(contributor.ImportedId), getGuidForMySql(Guid.NewGuid()), !string.IsNullOrEmpty(contributor.Guild) ? "'" + contributor.GuildId + "'" : "NULL"));
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.PerformanceClass.MySql, getGuidForMySql(contributor.ImportedId), getGuidForMySql(Guid.NewGuid()), "NULL"));
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.CopyrightOwner.MySql, getGuidForMySql(contributor.ImportedId), getGuidForMySql(Guid.NewGuid()), "NULL"));
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.PerfRts.MySql, getGuidForMySql(contributor.ImportedId), getGuidForMySql(Guid.NewGuid()), !string.IsNullOrEmpty(contributor.PerfRts) ? "'" + contributor.PerfRtsId + "'" : "NULL"));
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.Publishers.MySql, getGuidForMySql(contributor.ImportedId), getGuidForMySql(Guid.NewGuid()), !string.IsNullOrEmpty(contributor.Publisher) ? "'" + contributor.PublisherId + "'" : "NULL"));
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.Contracted.MySql, getGuidForMySql(contributor.ImportedId), getGuidForMySql(Guid.NewGuid()), "'" + contributor.Contracted.ToString().ToLower() + "'"));
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.IsWgaWriter.MySql, getGuidForMySql(contributor.ImportedId), getGuidForMySql(Guid.NewGuid()), "'" + contributor.IsWgaWriter.ToString().ToLower() + "'"));
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.Contract.MySql, getGuidForMySql(contributor.ImportedId), getGuidForMySql(Guid.NewGuid()), "NULL"));
                                        fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioContributor.SortId.MySql, getGuidForMySql(contributor.ImportedId), getGuidForMySql(Guid.NewGuid()), "NULL"));
                                    }

                                    // generate contributor sort order UPDATE statements
                                    sortContributors(contributors);

                                    foreach (var c in contributors)
                                    {
                                        var guid = c.Imported ? c.ImportedId : c.Id;

                                        fieldsToUpdate.Add(string.Format(fieldUpdateProto, c.SortId.ToString(), TableFields.AudioContributor.SortId.MySql, getGuidForMySql(guid)));
                                    }

                                    if (importFromAudioDetails.SplitsCollectionId.HasValue && importFromAudioDetails.SplitsCollectionSilo.HasValue)
                                    {
                                        var importedSplits = getSplits(conn, transaction, importFromAudioDetails.SplitsCollectionId.Value, importFromAudioDetails.SplitsCollectionSilo.Value);

                                        if (importedSplits.Any())
                                        {
                                            List<Split> splits;
                                            if (!importToAudioDetails.SplitsCollectionId.HasValue)
                                            {
                                                splits = new List<Split>();
                                                importToAudioDetails.SplitsCollectionId = Guid.NewGuid();

                                                collectionsToCreate.Add(string.Format(collectionCreateProto, getGuidForMySql(importToAudioDetails.SplitsCollectionId.Value)));
                                                fieldsToUpdate.Add(string.Format(fieldUpdateProto, "7817cbdf-1de3-47b5-a952-c189b4a3a071_" + importToAudioDetails.SplitsCollectionId.Value.ToString(), TableFields.Audio.Splits.MySql, getGuidForMySql(importToAudioGuid)));
                                            }
                                            else
                                            {
                                                splits = getSplits(conn, transaction, importToAudioDetails.SplitsCollectionId.Value, importToAudioDetails.SplitsCollectionSilo.Value);
                                            }

                                            // add and dedupe splits
                                            splits.AddRange(importedSplits.Select(s => { s.Id = Guid.NewGuid(); s.Imported = true; return s; }).ToList()); // set new guids for imported splits

                                            // generate contributor INSERT statements
                                            var splitInserts = splits.Where(c => c.Imported).ToList();

                                            foreach (var split in splitInserts)
                                            {
                                                var contributorMatch = contributors.FirstOrDefault(c => c.Id == split.Contributor);

                                                if (contributorMatch != null)
                                                {
                                                    var contributor = contributorMatch.Imported ? contributorMatch.ImportedId : contributorMatch.Id;

                                                    doObjectsToCreate.Add(string.Format(doCreateProto, getGuidForMySql(split.Id), TableFields.AudioSplit.DataObjectType.MySql, getGuidForMySql(importToAudioDetails.SplitsCollectionId.Value), username.Replace("'", "''")));
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Contributor.MySql, getGuidForMySql(split.Id), getGuidForMySql(Guid.NewGuid()), contributor == Guid.Empty ? "NULL" : "'" + contributor.ToString("D") + "'"));
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.ParticipantId.MySql, getGuidForMySql(split.Id), getGuidForMySql(Guid.NewGuid()), split.Participant == Guid.Empty ? "NULL" : "'" + split.Participant.ToString("D") + "'"));
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Publisher.MySql, getGuidForMySql(split.Id), getGuidForMySql(Guid.NewGuid()), split.PublisherId == 0 ? "NULL" : "'" + split.PublisherId + "'"));
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.PerformanceClass.MySql, getGuidForMySql(split.Id), getGuidForMySql(Guid.NewGuid()), split.PerformanceClass == 0 ? "NULL" : "'" + split.PerformanceClass + "'"));
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Wrt_share.MySql, getGuidForMySql(split.Id), getGuidForMySql(Guid.NewGuid()), "'" + split.WriterShare.ToString() + "'"));
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.PercentOwn.MySql, getGuidForMySql(split.Id), getGuidForMySql(Guid.NewGuid()), "'" + split.PercentOwn.ToString() + "'"));
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Percent_us_perf.MySql, getGuidForMySql(split.Id), getGuidForMySql(Guid.NewGuid()), "'" + split.PercentUsPerf.ToString() + "'"));
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Percent_intl_perf.MySql, getGuidForMySql(split.Id), getGuidForMySql(Guid.NewGuid()), "'" + split.PercentIntlPerf.ToString() + "'"));
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Percent_pay_mech.MySql, getGuidForMySql(split.Id), getGuidForMySql(Guid.NewGuid()), "'" + split.PercentPayMech.ToString() + "'"));
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Percent_coll_mech.MySql, getGuidForMySql(split.Id), getGuidForMySql(Guid.NewGuid()), "'" + split.PercentCollMech.ToString() + "'"));
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Perf_rts.MySql, getGuidForMySql(split.Id), getGuidForMySql(Guid.NewGuid()), split.PerfRtsId == 0 ? "NULL" : "'" + split.PublisherId + "'"));
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.Percent_int_pty.MySql, getGuidForMySql(split.Id), getGuidForMySql(Guid.NewGuid()), "'" + split.PercentIntPty + "'"));
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.IsWgaWriter.MySql, getGuidForMySql(split.Id), getGuidForMySql(Guid.NewGuid()), "'" + split.IsWgaWriter.ToString().ToLower() + "'"));
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.SortId.MySql, getGuidForMySql(split.Id), getGuidForMySql(Guid.NewGuid()), "NULL"));
                                                    fieldsToCreate.Add(string.Format(fieldCreateProto, TableFields.AudioSplit.IpiCae.MySql, getGuidForMySql(split.Id), getGuidForMySql(Guid.NewGuid()), !string.IsNullOrEmpty(split.IpiCae) ? "'" + split.IpiCae + "'" : "NULL"));
                                                    splitIdFieldsToCreate.Add(string.Format(splitIdFieldCreateProto, TableFields.AudioSplit.Id.MySql, getGuidForMySql(split.Id)));

                                                }
                                            }

                                            // generate split sort order UPDATE statements
                                            sortSplits(splits, contributors);

                                            foreach (var split in splits)
                                            {
                                                fieldsToUpdate.Add(string.Format(fieldUpdateProto, split.SortId.ToString(), TableFields.AudioSplit.SortId.MySql, getGuidForMySql(split.Id)));
                                            }

                                            // recalculate splits and generate UPDATE statements
                                            if (importFromAudioDetails.UseDefaultSplitsFormula)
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

                                                if (!importToAudioDetails.UseDefaultSplitsFormula)
                                                {
                                                    importToAudioDetails.UseDefaultSplitsFormula = true;
                                                    fieldsToUpdate.Add(string.Format(fieldUpdateProto, "true", TableFields.Audio.UseDefaultSplitsFormula.MySql, getGuidForMySql(importToAudioGuid)));
                                                }
                                            }
                                            else
                                            {
                                                if (importToAudioDetails.UseDefaultSplitsFormula)
                                                {
                                                    importToAudioDetails.UseDefaultSplitsFormula = false;
                                                    fieldsToUpdate.Add(string.Format(fieldUpdateProto, "false", TableFields.Audio.UseDefaultSplitsFormula.MySql, getGuidForMySql(importToAudioGuid)));
                                                }
                                            }
                                        }
                                    }

                                    using (var cmd = conn.CreateCommand())
                                    {
                                        cmd.CommandText = (collectionsToCreate.Any() ? string.Format(collectionCreateHeader, string.Join(",\n", collectionsToCreate)) : string.Empty) +
                                                          string.Format(doCreateHeader, string.Join(",\n", doObjectsToCreate)) +
                                                          string.Format(fieldCreateHeader, string.Join(",\n", fieldsToCreate)) +
                                                          (splitIdFieldsToCreate.Any() ? string.Join(" ", splitIdFieldsToCreate) : string.Empty) +
                                                          string.Join("\n", fieldsToUpdate) +
                                                          string.Format(doUpdateProto, username.Replace("'", "''"), getGuidForMySql(importToAudioGuid));

                                        cmd.ExecuteNonQuery();
                                    }

                                    exception = null;

                                    transaction.Commit();

                                    return importToAudioDetails;
                                }
                            }

                            exception = new Exception("No contributors to import");

                            return null;
                        }

                        exception = new Exception("Series and/or season do not match, cannot import contributors");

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
    }
}
