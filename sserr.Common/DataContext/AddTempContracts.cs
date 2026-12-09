using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        private const int NonResidualStatusKey = 6;
        public void AddTempContracts(IEnumerable<DataObject> participantDataObjects, string series, int season, bool isAdmin, string username)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        addTempContracts(conn, transaction, participantDataObjects, series, season, isAdmin, username, out string contractGuid);
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        //log exception
                        transaction.Rollback();
                        throw ex;
                    }
                }
            }
        }

        private void addTempContracts(System.Data.Common.DbConnection conn, System.Data.Common.DbTransaction transaction, IEnumerable<DataObject> participantDataObjects, string series, int season, bool isAdmin, string username, out string contractGuid)
        {
            Amazon.Lambda.Core.LambdaLogger.Log($"series={series}, season={season}, username=${username}, isAdmin={isAdmin}");
            contractGuid = string.Empty;

            string talentAka = null;
            string talentAliasFName = null;
            string talentAliasLName = null;
            string talentEmail = null;
            string talentHireDate = null;
            string talentHireType = null;
            string talentPhone = null;
            string talentIpiCae = null;
            string talentMiddleInitial = null;
            string talentFriendlyName = null;
            string talentRepresentatives = null;
            string talentBeneficiaries = null;

            Guid collectionId = Guid.Empty;
            Guid collectionSilo = Guid.Empty;
            var participantGuids = participantDataObjects
                                   .SelectMany(e => e.fields)
                                   .Where(e => e.FieldType.id == TableFields.ParticipantContainer.Participant.Guid || e.FieldType.id == TableFields.AudioContributor.Contributor.Guid)
                                   .Select(e => e.value);

            if (participantGuids != null)
            {
                var updatesToRun = string.Empty;
                var talentTemplateGuid = TableFields.Talent.DataObjectType.MySql;
                var contractTemplateGuid = TableFields.Contract.DataObjectType.MySql;
                var doCreateProto = "INSERT INTO DataObjects ( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` ) VALUES (UNHEX('{0}'), UNHEX('{1}'), 1, {2}, UNHEX('" + TableFields.DefaultSilo.MySql + "'), '{3}', utc_timestamp(), '{3}', utc_timestamp());";
                var fieldCreateProto = "INSERT INTO Fields ( `FieldTypeid`, `DataObjectid`, `id`, `value` ) VALUES ( UNHEX('{0}'), UNHEX('{1}'), UNHEX(REPLACE( UUID(), '-', '' )), {2} );";
                var cidFieldCreateProto = TableFields.Format("INSERT INTO Fields (`FieldTypeid`, `DataObjectid`, `id`, `value`) SELECT UNHEX('{0}'), UNHEX('{1}'), UNHEX(REPLACE(UUID(), '-', '')), (SELECT MAX(CAST(`value` AS UNSIGNED)) + 1 FROM Fields WHERE FieldTypeid = UNHEX('<%Contract.Id.MySql%>'));");
                var collectionCreateProto = "INSERT INTO Collections ( `silo`, `id`, `status` ) VALUES (UNHEX('" + TableFields.DefaultSilo.MySql + "'), UNHEX('{0}'), 1);";
                var talentMatchesForParticipants = new List<Talent>();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = TableFields.Format(string.Format(@"


                        SELECT HEX(t.DataObjectid) AS DataObjectid,
	                           t.profile_id,
                               t.`function`,
                               t.guild,
                               t.series,
	                           t.season,
                               t.fname,
                               t.lname,
                               t.`name`,
                               t.participantId,
                               t.publisher,
                               LEFT(t.contracts, LOCATE('_', t.contracts) - 1) AS contracts_silo,
	                           RIGHT(t.contracts, LOCATE('_', t.contracts) - 1) AS contracts_id,
                               t.`status`,
	                           t.aka,
	                           t.aliasFName,
	                           t.aliasLName,
	                           t.email,
	                           t.hireDate,
	                           t.hireType,
	                           t.phone,
	                           t.ipiCae,
	                           t.middleInitial,
	                           t.representatives,
	                           t.beneficiaries,
                               c.contract,
                               t.friendlyName
                        FROM (
                            SELECT  f.DataObjectid, 
                                    f.`value` AS profile_id, 
                                    ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.Function.MySql%>') AND DataObjectid = f.DataObjectid ) AS `function`,
	                                ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.Guild.MySql%>') AND DataObjectid = f.DataObjectid ) AS guild,
	                                ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.Series.MySql%>') AND DataObjectid = f.DataObjectid ) AS series,
	                                ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.Season.MySql%>') AND DataObjectid = f.DataObjectid ) AS season,
                                    ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.Fname.MySql%>') AND DataObjectid = f.DataObjectid ) AS fname,
                                    ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.Lname.MySql%>') AND DataObjectid = f.DataObjectid ) AS lname,
                                    ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.Name.MySql%>') AND DataObjectid = f.DataObjectid ) AS `name`,
                                    ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.ParticipantId.MySql%>') AND DataObjectid = f.DataObjectid ) AS participantId,
                                    ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.Publisher.MySql%>') AND DataObjectid = f.DataObjectid ) AS publisher,
                                    ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.Status.MySql%>') and DataObjectid = f.DataObjectid ) AS `status`,
                                    ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.Aka.MySql%>') and DataObjectid = f.DataObjectid ) AS aka,
                                    ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.AliasFName.MySql%>') and DataObjectid = f.DataObjectid ) AS aliasFName,
                                    ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.AliasLName.MySql%>') and DataObjectid = f.DataObjectid ) AS aliasLName,
                                    ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.Email.MySql%>') and DataObjectid = f.DataObjectid ) AS email,
                                    ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.HireDate.MySql%>') and DataObjectid = f.DataObjectid ) AS hireDate,
                                    ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.HireType.MySql%>') and DataObjectid = f.DataObjectid ) AS hireType,
                                    ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.Phone.MySql%>') and DataObjectid = f.DataObjectid ) AS phone,
                                    ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.IpiCae.MySql%>') and DataObjectid = f.DataObjectid ) AS ipiCae,
                                    ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.MiddleInitial.MySql%>') and DataObjectid = f.DataObjectid ) AS middleInitial,
                                    ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.Representatives.MySql%>') and DataObjectid = f.DataObjectid ) AS representatives,
                                    ( SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('<%Talent.Beneficiaries.MySql%>') and DataObjectid = f.DataObjectid ) AS beneficiaries,
		                            ( SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Talent.Contracts.MySql%>') and DataObjectid = f.DataObjectid ) as contracts,
		                            ( SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Talent.FriendlyName.MySql%>') and DataObjectid = f.DataObjectid ) as friendlyName
                            FROM Fields f
                            WHERE FieldTypeid = UNHEX('<%Talent.Profile.MySql%>') AND `value` IN ({0})
                        ) t
                        LEFT JOIN (
	                        SELECT fContractSeries.DotNetDataObjectid AS contract,
                                   d.collection,
		                           fContractSeries.`value` AS series,
		                           fContractSeason.`value` AS season,
		                           fContractFunction.`value` AS `function`,
		                           fContractGuild.`value` AS guild,
		                           fContractPublisher.`value` AS publisher
	                        FROM DataObjects d
	                        INNER JOIN Fields fContractSeries ON d.id = fContractSeries.DataObjectid AND fContractSeries.FieldTypeid = UNHEX('<%Contract.Series.MySql%>')
	                        INNER JOIN Fields fContractSeason ON d.id = fContractSeason.DataObjectid AND fContractSeason.FieldTypeid = UNHEX('<%Contract.Season.MySql%>')
	                        INNER JOIN Fields fContractFunction ON d.id = fContractFunction.DataObjectid AND fContractFunction.FieldTypeid = UNHEX('<%Contract.Function.MySql%>')
	                        INNER JOIN Fields fContractGuild ON d.id = fContractGuild.DataObjectid AND fContractGuild.FieldTypeid = UNHEX('<%Contract.Guild.MySql%>')
	                        INNER JOIN Fields fContractPublisher ON d.id = fContractPublisher.DataObjectid AND fContractPublisher.FieldTypeid = UNHEX('<%Contract.Publisher.MySql%>')
	                        WHERE d.templateId = UNHEX('<%Contract.DataObjectType.MySql%>') AND d.`status` = 1
                        ) c ON t.contracts = c.collection AND t.series = c.series AND t.season = c.season AND t.`function` = c.`function` 
                            AND ( ( t.guild IS NULL AND c.guild IS NULL ) OR t.guild = c.guild ) AND ( ( t.publisher IS NULL AND c.publisher IS NULL ) OR t.publisher = c.publisher );


                    ", string.Join(',', participantGuids.Select(e => "'" + e + "'"))));

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            if (!result.IsDBNull(0) && !result.IsDBNull(1) && !result.IsDBNull(6) && !result.IsDBNull(7) && !result.IsDBNull(8) && !result.IsDBNull(9))
                            {
                                talentMatchesForParticipants.Add(new Talent()
                                {
                                    TalentGuid = result.GetStringLoose(0),
                                    ParticipantGuid = result.GetStringLoose(1),

                                    Function = result.IsDBNull(2) ? null : result.GetStringLoose(2),
                                    Guild = result.IsDBNull(3) ? null : result.GetStringLoose(3),
                                    SeriesGuid = result.IsDBNull(4) ? null : result.GetStringLoose(4),
                                    Season = GetSafeInt(result, 5),
                                    FirstName = result.GetStringLoose(6),
                                    LastName = result.GetStringLoose(7),
                                    FullName = result.GetStringLoose(8),
                                    ParticipantId = result.GetStringLoose(9),
                                    Publisher = result.IsDBNull(10) ? null : result.GetStringLoose(10),
                                    CollectionSilo = new Guid(result.GetStringLoose(11)),
                                    CollectionId = new Guid(result.GetStringLoose(12)),
                                    Status = result.IsDBNull(13) ? null : result.GetStringLoose(13),
                                    FriendlyName = result.GetStringLoose(26),

                                    ContractGuid = result.IsDBNull(25) ? null : result.GetStringLoose(25)
                                });
                            }

                            talentAka = talentAka == null && !result.IsDBNull(14) ? result.GetStringLoose(14) : talentAka;
                            talentAliasFName = talentAliasFName == null && !result.IsDBNull(15) ? result.GetStringLoose(15) : talentAliasFName;
                            talentAliasLName = talentAliasLName == null && !result.IsDBNull(16) ? result.GetStringLoose(16) : talentAliasLName;
                            talentEmail = talentEmail == null && !result.IsDBNull(17) ? result.GetStringLoose(17) : talentEmail;
                            talentHireDate = talentHireDate == null && !result.IsDBNull(18) ? result.GetStringLoose(18) : talentHireDate;
                            talentHireType = talentHireType == null && !result.IsDBNull(19) ? result.GetStringLoose(19) : talentHireType;
                            talentPhone = talentPhone == null && !result.IsDBNull(20) ? result.GetStringLoose(20) : talentPhone;
                            talentIpiCae = talentIpiCae == null && !result.IsDBNull(21) ? result.GetStringLoose(21) : talentIpiCae;
                            talentMiddleInitial = talentMiddleInitial == null && !result.IsDBNull(22) ? result.GetStringLoose(22) : talentMiddleInitial;
                            talentRepresentatives = talentRepresentatives == null && !result.IsDBNull(23) ? result.GetStringLoose(23) : talentRepresentatives;
                            talentBeneficiaries = talentBeneficiaries == null && !result.IsDBNull(24) ? result.GetStringLoose(24) : talentBeneficiaries;
                        }
                    }
                }

                var talentPlaceHolderDeletes = new List<string>();

                foreach (var dataObject in participantDataObjects)
                {
                    var guid = Guid.NewGuid();
                    contractGuid = guid.ToString();

                    var participantGuid = dataObject.fields.FirstOrDefault(e => (e.FieldType.id == TableFields.ParticipantContainer.Participant.Guid || e.FieldType.id == TableFields.AudioContributor.Contributor.Guid)).value;
                    var function = dataObject.fields.FirstOrDefault(e => e.FieldType.key == "function").value;
                    var guild = dataObject.fields.FirstOrDefault(e => e.FieldType.key == "guild").value;
                    var contractType = dataObject.templateId == TableFields.ParticipantContainer.DataObjectType.Guid ? ContractType.VideoParticipant : ContractType.AudioContributor;

                    var isWgaWriter = "false";
                    if (contractType == ContractType.AudioContributor)
                    {
                        try
                        {
                            isWgaWriter = dataObject.fields.FirstOrDefault(e => e.FieldType.key == "isWgaWriter").value.ToLower();
                        }
                        catch { }
                    }


                    //var isWgaWriter = dataObject.fields.FirstOrDefault(e => e.FieldType.key == "isWgaWriter").value.ToLower();

                    string publisher = null;
                    var publisherField = dataObject.fields.FirstOrDefault(e => e.FieldType.key == "publisher");

                    if (publisherField != null)
                    {
                        publisher = publisherField.value;
                    }

                    var talent = talentMatchesForParticipants.FirstOrDefault(e => e.ParticipantGuid == participantGuid && e.SeriesGuid == series && e.Function == function && (e.Guild ?? "") == (guild ?? "") && (e.Publisher ?? "") == (publisher ?? ""));

                    if (talent != null)
                    {
                        collectionId = talent.CollectionId;
                        collectionSilo = talent.CollectionSilo;

                        if (talent.Season < season)
                        {
                            updatesToRun += TableFields.Format(string.Format("UPDATE Fields SET `value` = '{0}' WHERE FieldTypeid = UNHEX('<%Talent.Season.MySql%>') AND DataObjectid = UNHEX('{1}');", season, talent.TalentGuid));
                        }
                    }
                    else
                    {
                        var talentGuid = getGuidForMySql(Guid.NewGuid());
                        var talentPartialMatch = talentMatchesForParticipants.FirstOrDefault(e => e.ParticipantGuid == participantGuid);

                        if (talentPartialMatch != null)
                        {
                            collectionId = talentPartialMatch.CollectionId;
                            collectionSilo = talentPartialMatch.CollectionSilo;
                            var contractsFullIdStr = talentPartialMatch.CollectionSilo.ToString("D") + "_" + talentPartialMatch.CollectionId.ToString("D");

                            updatesToRun += string.Format(doCreateProto, talentGuid, talentTemplateGuid, "NULL", username.Replace("'", "''"));
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Activity.MySql, talentGuid, "NULL"); //talent activity
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Contracts.MySql, talentGuid, "'" + contractsFullIdStr + "'"); //talent contracts
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Fname.MySql, talentGuid, "'" + talentPartialMatch.FirstName + "'"); //talent fname
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Guild.MySql, talentGuid, "'" + guild + "'"); //talent guild
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Lname.MySql, talentGuid, "'" + talentPartialMatch.LastName + "'"); //talent lname
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Name.MySql, talentGuid, "'" + talentPartialMatch.FullName + "'"); //talent fullname
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.ParticipantId.MySql, talentGuid, "'" + talentPartialMatch.ParticipantId + "'"); //talent participant id
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Profile.MySql, talentGuid, "'" + talentPartialMatch.ParticipantGuid + "'"); //talent profile
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Season.MySql, talentGuid, "'" + season + "'"); //talent season
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Series.MySql, talentGuid, "'" + series + "'"); //talent series
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Function.MySql, talentGuid, "'" + function + "'"); //talent function
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Publisher.MySql, talentGuid, publisher == null ? "NULL" : "'" + publisher + "'"); //talent publisher
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Status.MySql, talentGuid, "'" + talentPartialMatch.Status + "'");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.FriendlyName.MySql, talentGuid, "'" + talentPartialMatch.FriendlyName + "'");

                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Aka.MySql, talentGuid, talentAka != null ? "'" + talentAka + "'" : "NULL");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.AliasFName.MySql, talentGuid, talentAliasFName != null ? "'" + talentAliasFName + "'" : "NULL");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.AliasLName.MySql, talentGuid, talentAliasLName != null ? "'" + talentAliasLName + "'" : "NULL");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Email.MySql, talentGuid, talentEmail != null ? "'" + talentEmail + "'" : "NULL");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.HireDate.MySql, talentGuid, talentHireDate != null ? "'" + talentHireDate + "'" : "NULL");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.HireType.MySql, talentGuid, talentHireType != null ? "'" + talentHireType + "'" : "NULL");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Phone.MySql, talentGuid, talentPhone != null ? "'" + talentPhone + "'" : "NULL");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.IpiCae.MySql, talentGuid, talentIpiCae != null ? "'" + talentIpiCae + "'" : "NULL");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.MiddleInitial.MySql, talentGuid, talentMiddleInitial != null ? "'" + talentMiddleInitial + "'" : "NULL");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Representatives.MySql, talentGuid, talentRepresentatives != null ? "'" + talentRepresentatives + "'" : "NULL");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Beneficiaries.MySql, talentGuid, talentBeneficiaries != null ? "'" + talentBeneficiaries + "'" : "NULL");

                            if (talentPartialMatch.SeriesGuid == null && talentPartialMatch.Season == 0 && talentPartialMatch.Function == null && talentPartialMatch.Guild == null)
                            {
                                talentPlaceHolderDeletes.Add(talentPartialMatch.TalentGuid);
                            }
                        }
                        else
                        {
                            // if we get here we have no talent data, create new talent record
                            // grab all participant fields that are shared at talent level and assign to new talent record
                            // generate contract, beneficiary & rep collections/ids and assign to talent

                            collectionId = Guid.NewGuid();
                            collectionSilo = Collection.PublicSilo;

                            string fname = null;
                            string lname = null;
                            string name = null;
                            string profile = null;
                            string status = null;
                            string participantId = null;

                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.CommandText = TableFields.Format(string.Format(@"
                                            SELECT
                                            LOWER(CONCAT(
	                                            MID(HEX(id), 7,2),
	                                            MID(HEX(id), 5,2),
	                                            MID(HEX(id), 3,2),
	                                            LEFT(HEX(id), 2),'-',
	                                            MID(HEX(id), 11,2),
	                                            MID(HEX(id), 9,2),'-',
	                                            MID(HEX(id), 15,2),
	                                            MID(HEX(id), 13,2),'-',
	                                            MID(HEX(id), 17,4), '-', 
	                                            RIGHT(HEX(id), 12))) as `dataObjectId`,
                                            (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Participant.FullName.MySql%>') and DataObjectid = dataObjs.id ) as `fullName`,
                                            (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Participant.LastName.MySql%>') and DataObjectid = dataObjs.id ) as `lastName`,
                                            (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Participant.FirstName.MySql%>') and DataObjectid = dataObjs.id ) as `firstName`,
                                            (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Participant.Status.MySql%>') and DataObjectid = dataObjs.id ) as `status`,
                                            (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Participant.Id.MySql%>') and DataObjectid = dataObjs.id ) as `participantId`,

                                            (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Participant.Aka.MySql%>') and DataObjectid = dataObjs.id ) as `aka`,
                                            (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Participant.AliasFName.MySql%>') and DataObjectid = dataObjs.id ) as `aliasFName`,
                                            (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Participant.AliasLName.MySql%>') and DataObjectid = dataObjs.id ) as `aliasLName`,
                                            (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Participant.Email.MySql%>') and DataObjectid = dataObjs.id ) as `email`,
                                            (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Participant.HireDate.MySql%>') and DataObjectid = dataObjs.id ) as `hireDate`,
                                            (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Participant.HireType.MySql%>') and DataObjectid = dataObjs.id ) as `hireType`,
                                            (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Participant.Phone.MySql%>') and DataObjectid = dataObjs.id ) as `phone`,
                                            (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Participant.IpiCae.MySql%>') and DataObjectid = dataObjs.id ) as `ipiCae`,
                                            (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Participant.MiddleInitial.MySql%>') and DataObjectid = dataObjs.id ) as `middleInitial`,

                                            (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Participant.FriendlyName.MySql%>') and DataObjectid = dataObjs.id ) as `friendlyName`

                                            FROM DataObjects dataObjs WHERE id = UNHEX('{0}') LIMIT 1;", getGuidForMySql(new Guid(participantGuid))));

                                using (var result = cmd.ExecuteReader())
                                {
                                    if (result.Read())
                                    {
                                        profile = "'" + result.GetStringLoose(0) + "'";
                                        name = "'" + result.GetStringLoose(1).Replace("'", "''") + "'";
                                        lname = "'" + result.GetStringLoose(2).Replace("'", "''") + "'";
                                        fname = "'" + result.GetStringLoose(3).Replace("'", "''") + "'";
                                        status = "'" + result.GetStringLoose(4).Replace("'", "''") + "'";
                                        participantId = "'" + result.GetStringLoose(5).Replace("'", "''") + "'";

                                        talentAka = result.IsDBNull(6) ? null : result.GetStringLoose(6).Replace("'", "''");
                                        talentAliasFName = result.IsDBNull(7) ? null : result.GetStringLoose(7).Replace("'", "''");
                                        talentAliasLName = result.IsDBNull(8) ? null : result.GetStringLoose(8).Replace("'", "''");
                                        talentEmail = result.IsDBNull(9) ? null : result.GetStringLoose(9).Replace("'", "''");
                                        talentHireDate = result.IsDBNull(10) ? null : result.GetStringLoose(10).Replace("'", "''");
                                        talentHireType = result.IsDBNull(11) ? null : result.GetStringLoose(11).Replace("'", "''");
                                        talentPhone = result.IsDBNull(12) ? null : result.GetStringLoose(12).Replace("'", "''");
                                        talentIpiCae = result.IsDBNull(13) ? null : result.GetStringLoose(13).Replace("'", "''");
                                        talentMiddleInitial = result.IsDBNull(14) ? null : result.GetStringLoose(14).Replace("'", "''");
                                        talentFriendlyName = result.IsDBNull(15) ? null : result.GetStringLoose(15).Replace("'", "''");
                                    }
                                }
                            }

                            if (profile == null || name == null || lname == null || fname == null)
                            {
                                throw new Exception("Unable to find participant: " + participantGuid);
                            }


                            updatesToRun += string.Format(collectionCreateProto, getGuidForMySql(collectionId));
                            updatesToRun += string.Format(doCreateProto, talentGuid, talentTemplateGuid, "NULL", username.Replace("'", "''"));
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Activity.MySql, talentGuid, "NULL"); //talent activity
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Contracts.MySql, talentGuid, "'" + TableFields.DefaultSilo.Guid.ToString("D") + "_" + collectionId.ToString() + "'"); //talent contracts
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Fname.MySql, talentGuid, fname); //talent fname
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Guild.MySql, talentGuid, "'" + guild + "'"); //talent guild
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Lname.MySql, talentGuid, lname); //talent lname
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Name.MySql, talentGuid, name); //talent fullname
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.ParticipantId.MySql, talentGuid, participantId); //talent participant id
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Profile.MySql, talentGuid, "'" + participantGuid + "'"); //talent profile
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Season.MySql, talentGuid, "'" + season + "'"); //talent season
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Series.MySql, talentGuid, "'" + series + "'"); //talent series
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Function.MySql, talentGuid, "'" + function + "'"); //talent function
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Publisher.MySql, talentGuid, publisher == null ? "NULL" : "'" + publisher + "'"); //talent publisher
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Status.MySql, talentGuid, status);

                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Aka.MySql, talentGuid, talentAka != null ? "'" + talentAka + "'" : "NULL");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.AliasFName.MySql, talentGuid, talentAliasFName != null ? "'" + talentAliasFName + "'" : "NULL");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.AliasLName.MySql, talentGuid, talentAliasLName != null ? "'" + talentAliasLName + "'" : "NULL");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Email.MySql, talentGuid, talentEmail != null ? "'" + talentEmail + "'" : "NULL");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.HireDate.MySql, talentGuid, talentHireDate != null ? "'" + talentHireDate + "'" : "NULL");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.HireType.MySql, talentGuid, talentHireType != null ? "'" + talentHireType + "'" : "NULL");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Phone.MySql, talentGuid, talentPhone != null ? "'" + talentPhone + "'" : "NULL");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.IpiCae.MySql, talentGuid, talentIpiCae != null ? "'" + talentIpiCae + "'" : "NULL");
                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.MiddleInitial.MySql, talentGuid, talentMiddleInitial != null ? "'" + talentMiddleInitial + "'" : "NULL");

                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.FriendlyName.MySql, talentGuid, talentFriendlyName != null ? "'" + talentFriendlyName + "'" : "''");

                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Representatives.MySql, talentGuid, talentRepresentatives != null ? "'" + talentRepresentatives + "'" : "'" + TableFields.DefaultSilo.Guid.ToString("D") + "_" + Guid.NewGuid().ToString() + "'");

                            updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Beneficiaries.MySql, talentGuid, talentBeneficiaries != null ? "'" + talentBeneficiaries + "'" : "'" + TableFields.DefaultSilo.Guid.ToString("D") + "_" + Guid.NewGuid().ToString() + "'");
                        }
                    }

                    var hasContractTableFieldsFieldTypeId = contractType == ContractType.VideoParticipant ? "<%ParticipantContainer.HasContract.MySql%>" : "<%AudioContributor.Contracted.MySql%>";
                    var contractTableFieldsFieldTypeId = contractType == ContractType.VideoParticipant ? "<%ParticipantContainer.Contract.MySql%>" : "<%AudioContributor.Contract.MySql%>";
                    var exactTalentMatch = talentMatchesForParticipants.FirstOrDefault(e => e.ParticipantGuid == participantGuid && e.SeriesGuid == series && e.Function == function && (e.Guild ?? "") == (guild ?? "") && (e.Publisher ?? "") == (publisher ?? "") && e.Season >= season);

                    if (exactTalentMatch == null)
                    {
                        var mySqlGuid = getGuidForMySql(guid);
                        updatesToRun += string.Format(doCreateProto, mySqlGuid, contractTemplateGuid, "UNHEX( '" + getGuidForMySql(collectionId) + "')", username.Replace("'", "''"));
                        updatesToRun += string.Format(fieldCreateProto, TableFields.Contract.Function.MySql, mySqlGuid, "'" + function + "'"); //contract function
                        updatesToRun += string.Format(fieldCreateProto, TableFields.Contract.Guild.MySql, mySqlGuid, "'" + guild + "'"); //contract guild
                        updatesToRun += string.Format(cidFieldCreateProto, TableFields.Contract.Id.MySql, mySqlGuid); //cid/contract id
                        updatesToRun += string.Format(fieldCreateProto, TableFields.Contract.LastModified.MySql, mySqlGuid, "NULL"); //contract lastModified
                        updatesToRun += string.Format(fieldCreateProto, TableFields.Contract.NoOfSegments.MySql, mySqlGuid, "NULL"); //contract noOfSegments
                        updatesToRun += string.Format(fieldCreateProto, TableFields.Contract.Rate.MySql, mySqlGuid, "NULL"); //contract rate
                        updatesToRun += string.Format(fieldCreateProto, TableFields.Contract.Season.MySql, mySqlGuid, "'" + season + "'"); //contract season
                        updatesToRun += string.Format(fieldCreateProto, TableFields.Contract.Series.MySql, mySqlGuid, "'" + series + "'"); //contract series
                        updatesToRun += string.Format(fieldCreateProto, TableFields.Contract.Temp.MySql, mySqlGuid, "'" + (!isAdmin).ToString().ToLowerInvariant() + "'"); //contract temp
                        updatesToRun += string.Format(fieldCreateProto, TableFields.Contract.Publisher.MySql, mySqlGuid, publisher == null ? "NULL" : "'" + publisher + "'"); //contract publisher
                        updatesToRun += string.Format(fieldCreateProto, TableFields.Contract.Type.MySql, mySqlGuid, "'" + ((int)contractType).ToString() + "'"); //contract type
                        updatesToRun += string.Format(fieldCreateProto, TableFields.Contract.IsWgaWriter.MySql, mySqlGuid, "'" + isWgaWriter + "'"); //contract isWgaWriter
                        updatesToRun += string.Format(fieldCreateProto, TableFields.Contract.NonResidual.MySql, mySqlGuid, "'" + (talentHireType == NonResidualStatusKey.ToString() ? "true" : "false") + "'"); //contract nonResidual
                        updatesToRun += string.Format(fieldCreateProto, TableFields.Contract.PayCode.MySql, mySqlGuid, "NULL"); //contract paycode

                        updatesToRun += TableFields.Format(string.Format("UPDATE Fields SET `value` = 'true' WHERE DataObjectid = UNHEX('{0}') AND FieldTypeid = UNHEX('{1}');", getGuidForMySql(dataObject.id), hasContractTableFieldsFieldTypeId)); //participant hasContract
                        updatesToRun += TableFields.Format(string.Format("UPDATE Fields SET `value` = '{1}' WHERE DataObjectid = UNHEX('{0}') AND FieldTypeid = UNHEX('{2}');", getGuidForMySql(dataObject.id), guid.ToString(), contractTableFieldsFieldTypeId)); //participant contract

                        foreach (var talentMatch in talentMatchesForParticipants)
                        {
                            updatesToRun += string.Format("UPDATE DataObjects SET Modified = utc_timestamp(), ModifiedBy = '{0}' WHERE id = UNHEX('{1}');", username, talentMatch.TalentGuid);
                        }
                    }
                    else if (!string.IsNullOrEmpty(exactTalentMatch.ContractGuid))
                    {
                        updatesToRun += TableFields.Format(string.Format("UPDATE Fields SET `value` = 'true' WHERE DataObjectid = UNHEX('{0}') AND FieldTypeid = UNHEX('{1}');", getGuidForMySql(dataObject.id), hasContractTableFieldsFieldTypeId)); //participant hasContract
                        updatesToRun += TableFields.Format(string.Format("UPDATE Fields SET `value` = '{1}' WHERE DataObjectid = UNHEX('{0}') AND FieldTypeid = UNHEX('{2}');", getGuidForMySql(dataObject.id), guid.ToString(), contractTableFieldsFieldTypeId)); //participant contract
                    }
                }

                foreach (var delete in talentPlaceHolderDeletes)
                {
                    updatesToRun += string.Format("DELETE FROM Fields WHERE DataObjectid = UNHEX('{0}'); DELETE FROM DataObjects WHERE id = UNHEX('{0}');", delete);
                }

                if (updatesToRun != string.Empty)
                {
                    Amazon.Lambda.Core.LambdaLogger.Log($"udpatesToRun={updatesToRun}");
                    //System.IO.File.WriteAllText(@"C:\Users\DRall\Desktop\INC-14439\" + DateTime.Now.ToString("yyyy-MM-dd-hh-mm-ss") + ".txt", updatesToRun);

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.Transaction = transaction;
                        cmd.CommandText = updatesToRun;
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }
    }
}
