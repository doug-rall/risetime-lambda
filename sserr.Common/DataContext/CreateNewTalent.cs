using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        private const int ActiveStatusKey = 1;
        private const int NewHireStatusKey = 3;
        private const int ArrangerFunctionKey = 3;
        private const int BandLeaderFunctionKey = 15;
        private const int ComposerFunctionKey = 16;
        private const int CopyistFunctionKey = 7;
        private const int LyricistFunctionKey = 17;
        private const int MusicianFunctionKey = 9;
        private const int Musician1FunctionKey = 52;
        private const int Musician2FunctionKey = 53;
        private const int Musician3FunctionKey = 54;
        private const int Musician4FunctionKey = 55;
        private const int Musician5FunctionKey = 56;

        private List<int> getAudioFunctions()
        {
            return new List<int>()
            {
                ArrangerFunctionKey,
                BandLeaderFunctionKey,
                ComposerFunctionKey,
                CopyistFunctionKey,
                LyricistFunctionKey,
                MusicianFunctionKey,
                Musician1FunctionKey,
                Musician2FunctionKey,
                Musician3FunctionKey,
                Musician4FunctionKey,
                Musician5FunctionKey
            };
        }

        private ContractType getContractTypeFromFunction(int function)
        {
            if (getAudioFunctions().Contains(function))
            {
                return ContractType.AudioContributor;
            }

            return ContractType.VideoParticipant;
        }

        private string createCollection(Guid silo, Guid id)
        {
            return string.Format("( UNHEX( '{0}' ), UNHEX( '{1}' ), 1 )",
                getGuidForMySql(silo),
                getGuidForMySql(id));
        }

        private string createDataObject(Guid id, Guid templateId, Guid? collectionId, Guid? collectionSilo, string username)
        {
            return string.Format("( UNHEX( '{0}' ), UNHEX( '{1}' ), 1, {2}, {3}, '{4}', utc_timestamp(), '{4}', utc_timestamp() )",
                getGuidForMySql(id),
                getGuidForMySql(templateId),
                collectionId.HasValue ? " UNHEX('" + getGuidForMySql(collectionId.Value) + "') " : "NULL",
                collectionSilo.HasValue ? " UNHEX('" + getGuidForMySql(collectionSilo.Value) + "') " : "NULL",
                username.Replace("'", "''"));
        }

        private string createField(Guid fieldTypeid, Guid dataObjectid, Guid id, string value)
        {
            return string.Format("( UNHEX( '{0}' ), UNHEX( '{1}' ), UNHEX( '{2}' ), {3} )",
                getGuidForMySql(fieldTypeid),
                getGuidForMySql(dataObjectid),
                getGuidForMySql(id),
                value != null ? "'" + value.Replace("'", "''") + "'" : "NULL");
        }

        public Tuple<string, string, string> CreateNewTalent(DataObject talent, string username, bool isAdmin)
        {
            string participantId = null;
            Guid contractsCollectionId = Guid.Empty;
            Guid beneficiariesCollectionId = Guid.Empty;
            Guid representativesCollectionId = Guid.Empty;

            var contractInsertProto = "INSERT IGNORE INTO `Collections` ( `silo`, `id`, `status` ) \nVALUES\n {0};";
            var dataObjectInsertProto = "INSERT INTO `DataObjects` ( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` ) \nVALUES\n {0};";
            var fieldInsertProto = "INSERT INTO `Fields` ( `FieldTypeid`, `DataObjectid`, `id`, `value` ) \nVALUES\n {0};";

            var dataObjectsToCreate = new List<string>();
            var fieldsToCreate = new List<string>();
            var collectionsToCreate = new List<string>();

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    var success = false;

                    var profileDataObjectId = Guid.NewGuid();
                    var profileObj = getFieldObject("profile", talent);

                    var profileIdent = -1;

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.Transaction = transaction;

                        var param = new MySqlParameter("@id", MySqlDbType.VarString);
                        param.Value = TableFields.Participant.Id.MySql;
                        cmd.Parameters.Add(param);
                        cmd.CommandText = "SELECT MAX(CAST(`value` AS UNSIGNED)) + 1 FROM Fields WHERE FieldTypeid = UNHEX('01DC34FC2289A34EB6BEC7E68FEE1207');";

                        using (var result = cmd.ExecuteReader())
                        {
                            if (result.Read())
                            {
                                profileIdent = GetSafeInt(result, 0);
                            }
                        }
                    }

                    Console.WriteLine("profileIdent=" + profileIdent);

                    if (profileIdent != -1)
                    {
                        var aliasLName = getFieldValue("aliasLName", profileObj, true);
                        var aka = getFieldValue("aka", profileObj, true);
                        var phone = getFieldValue("phone", profileObj);
                        var status = Convert.ToString(isAdmin ? ActiveStatusKey : NewHireStatusKey);
                        var lname = getFieldValue("lastName", profileObj, true);
                        var fname = getFieldValue("firstName", profileObj, true);
                        var lastModified = getFieldValue("lastModified", profileObj);
                        var hireDate = getFieldValue("hireDate", profileObj);
                        var hireType = getFieldValue("hireType", profileObj);
                        var middleInitial = getFieldValue("middleInitial", profileObj, true);
                        var ipiCae = getFieldValue("ipiCae", profileObj);
                        var email = getFieldValue("email", profileObj, true);
                        var aliasFName = getFieldValue("aliasFName", profileObj, true);
                        var fullName = getFullname(fname, middleInitial, lname);
                        var friendlyName = getFullname(fname, null, lname);
                        var isStaff = getFieldValue("isStaff", profileObj);
                        var loanoutAddress = getFieldValue("loanoutAddress", profileObj, true);
                        var loanoutCompany = getFieldValue("loanoutCompany", profileObj, true);
                        var loanoutContact = getFieldValue("loanoutContact", profileObj, true);
                        var loanoutEIN = getFieldValue("loanoutEIN", profileObj);
                        var loanoutEmail = getFieldValue("loanoutEmail", profileObj, true);
                        var loanoutPhone = getFieldValue("loanoutPhone", profileObj);
                        var street1 = getFieldValue("street1", profileObj, true);
                        var street2 = getFieldValue("street2", profileObj, true);
                        var street3 = getFieldValue("street3", profileObj, true);
                        var city = getFieldValue("city", profileObj, true);
                        var state = getFieldValue("state", profileObj, true);
                        var zip = getFieldValue("zip", profileObj, true);
                        var country = getFieldValue("country", profileObj, true);
                        var isMinor = getFieldValue("isMinor", profileObj);
                        var pension = getFieldValue("pension", profileObj);
                        var hasLoanoutAddress = getFieldValue("hasLoanoutAddress", profileObj);

                        dataObjectsToCreate.Add(createDataObject(profileDataObjectId, TableFields.Participant.DataObjectType.Guid, null, null, username));

                        fieldsToCreate.Add(createField(TableFields.Participant.Aka.Guid, profileDataObjectId, Guid.NewGuid(), aka));
                        fieldsToCreate.Add(createField(TableFields.Participant.AliasFName.Guid, profileDataObjectId, Guid.NewGuid(), aliasFName));
                        fieldsToCreate.Add(createField(TableFields.Participant.AliasLName.Guid, profileDataObjectId, Guid.NewGuid(), aliasLName));
                        fieldsToCreate.Add(createField(TableFields.Participant.Email.Guid, profileDataObjectId, Guid.NewGuid(), email));
                        fieldsToCreate.Add(createField(TableFields.Participant.HireDate.Guid, profileDataObjectId, Guid.NewGuid(), hireDate));
                        fieldsToCreate.Add(createField(TableFields.Participant.HireType.Guid, profileDataObjectId, Guid.NewGuid(), hireType));
                        fieldsToCreate.Add(createField(TableFields.Participant.Phone.Guid, profileDataObjectId, Guid.NewGuid(), phone));
                        fieldsToCreate.Add(createField(TableFields.Participant.Id.Guid, profileDataObjectId, Guid.NewGuid(), profileIdent.ToString()));
                        fieldsToCreate.Add(createField(TableFields.Participant.MiddleInitial.Guid, profileDataObjectId, Guid.NewGuid(), middleInitial));
                        fieldsToCreate.Add(createField(TableFields.Participant.FullName.Guid, profileDataObjectId, Guid.NewGuid(), fullName));
                        fieldsToCreate.Add(createField(TableFields.Participant.FirstName.Guid, profileDataObjectId, Guid.NewGuid(), fname));
                        fieldsToCreate.Add(createField(TableFields.Participant.LastName.Guid, profileDataObjectId, Guid.NewGuid(), lname));
                        fieldsToCreate.Add(createField(TableFields.Participant.Status.Guid, profileDataObjectId, Guid.NewGuid(), status));
                        fieldsToCreate.Add(createField(TableFields.Participant.IpiCae.Guid, profileDataObjectId, Guid.NewGuid(), ipiCae));
                        fieldsToCreate.Add(createField(TableFields.Participant.IsStaff.Guid, profileDataObjectId, Guid.NewGuid(), isStaff));
                        fieldsToCreate.Add(createField(TableFields.Participant.LoanoutCompany.Guid, profileDataObjectId, Guid.NewGuid(), loanoutCompany));
                        fieldsToCreate.Add(createField(TableFields.Participant.LoanoutContact.Guid, profileDataObjectId, Guid.NewGuid(), loanoutContact));
                        fieldsToCreate.Add(createField(TableFields.Participant.LoanoutEIN.Guid, profileDataObjectId, Guid.NewGuid(), loanoutEIN));
                        fieldsToCreate.Add(createField(TableFields.Participant.LoanoutEmail.Guid, profileDataObjectId, Guid.NewGuid(), loanoutEmail));
                        fieldsToCreate.Add(createField(TableFields.Participant.LoanoutPhone.Guid, profileDataObjectId, Guid.NewGuid(), loanoutPhone));
                        fieldsToCreate.Add(createField(TableFields.Participant.Street1.Guid, profileDataObjectId, Guid.NewGuid(), street1));
                        fieldsToCreate.Add(createField(TableFields.Participant.Street2.Guid, profileDataObjectId, Guid.NewGuid(), street2));
                        fieldsToCreate.Add(createField(TableFields.Participant.Street3.Guid, profileDataObjectId, Guid.NewGuid(), street3));
                        fieldsToCreate.Add(createField(TableFields.Participant.City.Guid, profileDataObjectId, Guid.NewGuid(), city));
                        fieldsToCreate.Add(createField(TableFields.Participant.State.Guid, profileDataObjectId, Guid.NewGuid(), state));
                        fieldsToCreate.Add(createField(TableFields.Participant.Zip.Guid, profileDataObjectId, Guid.NewGuid(), zip));
                        fieldsToCreate.Add(createField(TableFields.Participant.Country.Guid, profileDataObjectId, Guid.NewGuid(), country));
                        fieldsToCreate.Add(createField(TableFields.Participant.LoanoutAddress.Guid, profileDataObjectId, Guid.NewGuid(), null));
                        fieldsToCreate.Add(createField(TableFields.Participant.IsMinor.Guid, profileDataObjectId, Guid.NewGuid(), isMinor));
                        fieldsToCreate.Add(createField(TableFields.Participant.LegalRepAttached.Guid, profileDataObjectId, Guid.NewGuid(), null));
                        fieldsToCreate.Add(createField(TableFields.Participant.BusinessRepAttached.Guid, profileDataObjectId, Guid.NewGuid(), null));
                        fieldsToCreate.Add(createField(TableFields.Participant.AgentAttached.Guid, profileDataObjectId, Guid.NewGuid(), null));
                        fieldsToCreate.Add(createField(TableFields.Participant.PayeeName.Guid, profileDataObjectId, Guid.NewGuid(), null));
                        fieldsToCreate.Add(createField(TableFields.Participant.PaymentMode.Guid, profileDataObjectId, Guid.NewGuid(), null));
                        fieldsToCreate.Add(createField(TableFields.Participant.Notes.Guid, profileDataObjectId, Guid.NewGuid(), null));
                        fieldsToCreate.Add(createField(TableFields.Participant.Locked.Guid, profileDataObjectId, Guid.NewGuid(), "false"));
                        fieldsToCreate.Add(createField(TableFields.Participant.Pension.Guid, profileDataObjectId, Guid.NewGuid(), pension));
                        fieldsToCreate.Add(createField(TableFields.Participant.HasLoanoutAddress.Guid, profileDataObjectId, Guid.NewGuid(), hasLoanoutAddress));
                        fieldsToCreate.Add(createField(TableFields.Participant.LegalNotes.Guid, profileDataObjectId, Guid.NewGuid(), null));
                        fieldsToCreate.Add(createField(TableFields.Participant.FriendlyName.Guid, profileDataObjectId, Guid.NewGuid(), friendlyName));

                        Guid? _representativesCollectionId = null;
                        var repColl = getFieldCollection("representatives", talent);

                        if (repColl != null && repColl.dataObjects != null && repColl.dataObjects.Any())
                        {
                            _representativesCollectionId = Guid.NewGuid();

                            collectionsToCreate.Add(createCollection(TableFields.DefaultSilo.Guid, _representativesCollectionId.Value));

                            foreach (var repDo in repColl.dataObjects)
                            {
                                var repDataObjectId = Guid.NewGuid();

                                dataObjectsToCreate.Add(createDataObject(repDataObjectId, TableFields.Representative.DataObjectType.Guid, _representativesCollectionId.Value, TableFields.DefaultSilo.Guid, username));

                                fieldsToCreate.Add(createField(TableFields.Representative.Address.Guid, repDataObjectId, Guid.NewGuid(), null));
                                fieldsToCreate.Add(createField(TableFields.Representative.Communications.Guid, repDataObjectId, Guid.NewGuid(), getFieldValue("communications", repDo)));
                                fieldsToCreate.Add(createField(TableFields.Representative.CompanyName.Guid, repDataObjectId, Guid.NewGuid(), getFieldValue("companyName", repDo, true)));
                                fieldsToCreate.Add(createField(TableFields.Representative.Contact.Guid, repDataObjectId, Guid.NewGuid(), getFieldValue("contact", repDo, true)));
                                fieldsToCreate.Add(createField(TableFields.Representative.Email.Guid, repDataObjectId, Guid.NewGuid(), getFieldValue("email", repDo, true)));
                                fieldsToCreate.Add(createField(TableFields.Representative.Id.Guid, repDataObjectId, Guid.NewGuid(), getFieldValue("id", repDo)));
                                fieldsToCreate.Add(createField(TableFields.Representative.Phone.Guid, repDataObjectId, Guid.NewGuid(), getFieldValue("phone", repDo)));
                                fieldsToCreate.Add(createField(TableFields.Representative.Type.Guid, repDataObjectId, Guid.NewGuid(), getFieldValue("type", repDo)));
                                fieldsToCreate.Add(createField(TableFields.Representative.Street1.Guid, repDataObjectId, Guid.NewGuid(), getFieldValue("street1", repDo, true)));
                                fieldsToCreate.Add(createField(TableFields.Representative.Street2.Guid, repDataObjectId, Guid.NewGuid(), getFieldValue("street2", repDo, true)));
                                fieldsToCreate.Add(createField(TableFields.Representative.City.Guid, repDataObjectId, Guid.NewGuid(), getFieldValue("city", repDo, true)));
                                fieldsToCreate.Add(createField(TableFields.Representative.State.Guid, repDataObjectId, Guid.NewGuid(), getFieldValue("state", repDo, true)));
                                fieldsToCreate.Add(createField(TableFields.Representative.Zip.Guid, repDataObjectId, Guid.NewGuid(), getFieldValue("zip", repDo, true)));
                                fieldsToCreate.Add(createField(TableFields.Representative.Country.Guid, repDataObjectId, Guid.NewGuid(), getFieldValue("country", repDo, true)));
                            }
                        }



                        Guid? _beneficiariesCollectionId = null;
                        var beneColl = getFieldCollection("beneficiaries", talent);

                        if (beneColl != null && beneColl.dataObjects != null && beneColl.dataObjects.Any())
                        {
                            _beneficiariesCollectionId = Guid.NewGuid();

                            collectionsToCreate.Add(createCollection(TableFields.DefaultSilo.Guid, _beneficiariesCollectionId.Value));

                            foreach (var beneDo in beneColl.dataObjects)
                            {
                                var beneDataObjectId = Guid.NewGuid();

                                dataObjectsToCreate.Add(createDataObject(beneDataObjectId, TableFields.Beneficiary.DataObjectType.Guid, _beneficiariesCollectionId.Value, TableFields.DefaultSilo.Guid, username));

                                fieldsToCreate.Add(createField(TableFields.Beneficiary.Address.Guid, beneDataObjectId, Guid.NewGuid(), null));
                                fieldsToCreate.Add(createField(TableFields.Beneficiary.Email.Guid, beneDataObjectId, Guid.NewGuid(), getFieldValue("email", beneDo, true)));
                                fieldsToCreate.Add(createField(TableFields.Beneficiary.EstateName.Guid, beneDataObjectId, Guid.NewGuid(), getFieldValue("estateName", beneDo, true)));
                                fieldsToCreate.Add(createField(TableFields.Beneficiary.Executor.Guid, beneDataObjectId, Guid.NewGuid(), getFieldValue("executor", beneDo, true)));
                                fieldsToCreate.Add(createField(TableFields.Beneficiary.Id.Guid, beneDataObjectId, Guid.NewGuid(), getFieldValue("id", beneDo)));
                                fieldsToCreate.Add(createField(TableFields.Beneficiary.Phone.Guid, beneDataObjectId, Guid.NewGuid(), getFieldValue("phone", beneDo)));
                                fieldsToCreate.Add(createField(TableFields.Beneficiary.Split.Guid, beneDataObjectId, Guid.NewGuid(), getFieldValue("split", beneDo)));
                                fieldsToCreate.Add(createField(TableFields.Beneficiary.TaxId.Guid, beneDataObjectId, Guid.NewGuid(), getFieldValue("taxId", beneDo)));
                                fieldsToCreate.Add(createField(TableFields.Beneficiary.Type.Guid, beneDataObjectId, Guid.NewGuid(), getFieldValue("type", beneDo)));
                                fieldsToCreate.Add(createField(TableFields.Beneficiary.Street1.Guid, beneDataObjectId, Guid.NewGuid(), getFieldValue("street1", beneDo, true)));
                                fieldsToCreate.Add(createField(TableFields.Beneficiary.Street2.Guid, beneDataObjectId, Guid.NewGuid(), getFieldValue("street2", beneDo, true)));
                                fieldsToCreate.Add(createField(TableFields.Beneficiary.City.Guid, beneDataObjectId, Guid.NewGuid(), getFieldValue("city", beneDo, true)));
                                fieldsToCreate.Add(createField(TableFields.Beneficiary.State.Guid, beneDataObjectId, Guid.NewGuid(), getFieldValue("state", beneDo, true)));
                                fieldsToCreate.Add(createField(TableFields.Beneficiary.Zip.Guid, beneDataObjectId, Guid.NewGuid(), getFieldValue("zip", beneDo, true)));
                                fieldsToCreate.Add(createField(TableFields.Beneficiary.Country.Guid, beneDataObjectId, Guid.NewGuid(), getFieldValue("country", beneDo, true)));
                            }
                        }

                        participantId = profileIdent.ToString();
                        var profileGuid = profileDataObjectId.ToString("D");

                        var contractsCollection = getFieldCollection("contracts", talent);

                        if (contractsCollection != null && contractsCollection.dataObjects != null && contractsCollection.dataObjects.Any())
                        {
                            var _contractsCollectionId = Guid.NewGuid();

                            collectionsToCreate.Add(createCollection(TableFields.DefaultSilo.Guid, _contractsCollectionId));

                            var contractDataList = new List<Tuple<Guid, int, int, int?, int>>();

                            foreach (var contract in contractsCollection.dataObjects)
                            {
                                var series = getFieldValue("series", contract);
                                var guild = getFieldValue("guild", contract);
                                var function = getFieldValue("function", contract);
                                var publisher = getFieldValue("publisher", contract);
                                var season = getFieldValue("season", contract);


                                //Console.WriteLine("series=" + series);
                                //Console.WriteLine("guild=" + guild);
                                //Console.WriteLine("function=" + function);
                                //Console.WriteLine("publisher=" + publisher);
                                //Console.WriteLine("season=" + season);


                                if (Guid.TryParse(series, out Guid gSeries)
                                    && int.TryParse(guild, out int guildId)
                                    && int.TryParse(function, out int functionId)
                                    && int.TryParse(season, out int seasonNum))
                                {
                                    int? publisherId = null;

                                    if (int.TryParse(publisher, out int pid))
                                    {
                                        publisherId = pid;
                                    }

                                    var existingContract = contractDataList.FirstOrDefault(e => e.Item1 == gSeries
                                                             && e.Item2 == guildId
                                                             && e.Item3 == functionId
                                                             && e.Item4 == publisherId);

                                    if (existingContract == null)
                                    {
                                        contractDataList.Add(new Tuple<Guid, int, int, int?, int>(gSeries, guildId, functionId, publisherId, seasonNum));

                                        Console.WriteLine("added");
                                    }
                                    else if (existingContract.Item5 < seasonNum)
                                    {
                                        contractDataList.Remove(existingContract);

                                        contractDataList.Add(new Tuple<Guid, int, int, int?, int>(gSeries, guildId, functionId, publisherId, seasonNum));

                                        Console.WriteLine("replaced " + existingContract.Item5 + " with " + seasonNum);
                                    }

                                    // Console.WriteLine("added");
                                }
                            }



                            foreach (var contractRollup in contractDataList)
                            {
                                string activity = null;
                                var _contracts = TableFields.DefaultSilo.Guid.ToString("D") + "_" + _contractsCollectionId.ToString("D");
                                var Representatives = _representativesCollectionId.HasValue ? TableFields.DefaultSilo.Guid.ToString("D") + "_" + _representativesCollectionId.Value.ToString("D") : string.Empty;
                                var _beneficiaries = _beneficiariesCollectionId.HasValue ? TableFields.DefaultSilo.Guid.ToString("D") + "_" + _beneficiariesCollectionId.Value.ToString("D") : string.Empty;

                                var talentDataObjectId = Guid.NewGuid();
                                //create talent
                                dataObjectsToCreate.Add(createDataObject(talentDataObjectId, TableFields.Talent.DataObjectType.Guid, null, null, username));

                                fieldsToCreate.Add(createField(TableFields.Talent.Aka.Guid, talentDataObjectId, Guid.NewGuid(), aka));
                                fieldsToCreate.Add(createField(TableFields.Talent.AliasFName.Guid, talentDataObjectId, Guid.NewGuid(), aliasFName));
                                fieldsToCreate.Add(createField(TableFields.Talent.AliasLName.Guid, talentDataObjectId, Guid.NewGuid(), aliasLName));
                                fieldsToCreate.Add(createField(TableFields.Talent.Email.Guid, talentDataObjectId, Guid.NewGuid(), email));
                                fieldsToCreate.Add(createField(TableFields.Talent.HireDate.Guid, talentDataObjectId, Guid.NewGuid(), hireDate));
                                fieldsToCreate.Add(createField(TableFields.Talent.HireType.Guid, talentDataObjectId, Guid.NewGuid(), hireType));
                                fieldsToCreate.Add(createField(TableFields.Talent.Phone.Guid, talentDataObjectId, Guid.NewGuid(), phone));
                                fieldsToCreate.Add(createField(TableFields.Talent.IpiCae.Guid, talentDataObjectId, Guid.NewGuid(), ipiCae));
                                fieldsToCreate.Add(createField(TableFields.Talent.MiddleInitial.Guid, talentDataObjectId, Guid.NewGuid(), middleInitial));
                                fieldsToCreate.Add(createField(TableFields.Talent.Activity.Guid, talentDataObjectId, Guid.NewGuid(), activity));
                                fieldsToCreate.Add(createField(TableFields.Talent.Contracts.Guid, talentDataObjectId, Guid.NewGuid(), _contracts));
                                fieldsToCreate.Add(createField(TableFields.Talent.Fname.Guid, talentDataObjectId, Guid.NewGuid(), fname));
                                fieldsToCreate.Add(createField(TableFields.Talent.Guild.Guid, talentDataObjectId, Guid.NewGuid(), contractRollup.Item2.ToString()));
                                fieldsToCreate.Add(createField(TableFields.Talent.Function.Guid, talentDataObjectId, Guid.NewGuid(), contractRollup.Item3.ToString()));
                                fieldsToCreate.Add(createField(TableFields.Talent.Lname.Guid, talentDataObjectId, Guid.NewGuid(), lname));
                                fieldsToCreate.Add(createField(TableFields.Talent.Name.Guid, talentDataObjectId, Guid.NewGuid(), fullName));
                                fieldsToCreate.Add(createField(TableFields.Talent.ParticipantId.Guid, talentDataObjectId, Guid.NewGuid(), participantId));
                                fieldsToCreate.Add(createField(TableFields.Talent.Profile.Guid, talentDataObjectId, Guid.NewGuid(), profileGuid));
                                fieldsToCreate.Add(createField(TableFields.Talent.Publisher.Guid, talentDataObjectId, Guid.NewGuid(), contractRollup.Item4.HasValue ? contractRollup.Item4.ToString() : string.Empty));
                                fieldsToCreate.Add(createField(TableFields.Talent.Season.Guid, talentDataObjectId, Guid.NewGuid(), contractRollup.Item5.ToString()));
                                fieldsToCreate.Add(createField(TableFields.Talent.Series.Guid, talentDataObjectId, Guid.NewGuid(), contractRollup.Item1.ToString("D")));
                                fieldsToCreate.Add(createField(TableFields.Talent.Status.Guid, talentDataObjectId, Guid.NewGuid(), status));
                                fieldsToCreate.Add(createField(TableFields.Talent.FriendlyName.Guid, talentDataObjectId, Guid.NewGuid(), friendlyName));

                                fieldsToCreate.Add(createField(TableFields.Talent.Beneficiaries.Guid, talentDataObjectId, Guid.NewGuid(), _beneficiaries));
                                fieldsToCreate.Add(createField(TableFields.Talent.Representatives.Guid, talentDataObjectId, Guid.NewGuid(), Representatives));
                            }

                            foreach (var contract in contractsCollection.dataObjects)
                            {
                                string activity = null;
                                var _contracts = TableFields.DefaultSilo.Guid.ToString("D") + "_" + _contractsCollectionId.ToString("D");
                                var Representatives = _representativesCollectionId.HasValue ? TableFields.DefaultSilo.Guid.ToString("D") + "_" + _representativesCollectionId.Value.ToString("D") : string.Empty;
                                var _beneficiaries = _beneficiariesCollectionId.HasValue ? TableFields.DefaultSilo.Guid.ToString("D") + "_" + _beneficiariesCollectionId.Value.ToString("D") : string.Empty;

                                var guild = getFieldValue("guild", contract);
                                var function = getFieldValue("function", contract);
                                var publisher = getFieldValue("publisher", contract);
                                var season = getFieldValue("season", contract);
                                var series = getFieldValue("series", contract);
                                var isWgaWriter = getFieldValue("isWgaWriter", contract);

                                var type = ContractType.VideoParticipant;
                                if (Int32.TryParse(function, out int f))
                                {
                                    if (f == ComposerFunctionKey || f == LyricistFunctionKey)
                                    {
                                        type = ContractType.AudioContributor;
                                    }
                                }


                                var contractIdent = -1;

                                using (var cmd = conn.CreateCommand())
                                {
                                    cmd.Transaction = transaction;

                                    var param = new MySqlParameter("@id", MySqlDbType.VarString);
                                    param.Value = TableFields.Contract.Id.MySql;
                                    cmd.Parameters.Add(param);
                                    cmd.CommandText = "UPDATE FieldTypes SET identity = identity + 1 WHERE id = UNHEX( @id )";

                                    cmd.ExecuteNonQuery();
                                }

                                using (var cmd = conn.CreateCommand())
                                {
                                    cmd.Transaction = transaction;

                                    var param = new MySqlParameter("@id", MySqlDbType.VarString);
                                    param.Value = TableFields.Contract.Id.MySql;
                                    cmd.Parameters.Add(param);
                                    cmd.CommandText = "SELECT identity FROM FieldTypes WHERE id = UNHEX( @id )";

                                    using (var result = cmd.ExecuteReader())
                                    {
                                        if (result.Read())
                                        {
                                            contractIdent = GetSafeInt(result, 0);
                                        }
                                    }
                                }

                                Console.WriteLine("contractIdent=" + contractIdent);

                                if (contractIdent != -1)
                                {
                                    var contractId = contractIdent.ToString();
                                    var noOfSegments = getFieldValue("noOfSegments", contract);
                                    //var platform = "";
                                    var rate = getFieldValue("rate", contract);

                                    var contractDataObjectId = Guid.NewGuid();
                                    //create contract
                                    dataObjectsToCreate.Add(createDataObject(contractDataObjectId, TableFields.Contract.DataObjectType.Guid, _contractsCollectionId, TableFields.DefaultSilo.Guid, username));

                                    fieldsToCreate.Add(createField(TableFields.Contract.Function.Guid, contractDataObjectId, Guid.NewGuid(), function));
                                    fieldsToCreate.Add(createField(TableFields.Contract.Guild.Guid, contractDataObjectId, Guid.NewGuid(), guild));
                                    fieldsToCreate.Add(createField(TableFields.Contract.Id.Guid, contractDataObjectId, Guid.NewGuid(), contractId));
                                    fieldsToCreate.Add(createField(TableFields.Contract.NoOfSegments.Guid, contractDataObjectId, Guid.NewGuid(), noOfSegments));
                                    //fieldsToCreate.Add(createField(TableFields.Contract.Platform.Guid, contractDataObjectId, Guid.NewGuid(), platform));
                                    fieldsToCreate.Add(createField(TableFields.Contract.Rate.Guid, contractDataObjectId, Guid.NewGuid(), rate));
                                    fieldsToCreate.Add(createField(TableFields.Contract.Publisher.Guid, contractDataObjectId, Guid.NewGuid(), publisher));
                                    fieldsToCreate.Add(createField(TableFields.Contract.Season.Guid, contractDataObjectId, Guid.NewGuid(), season));
                                    fieldsToCreate.Add(createField(TableFields.Contract.Series.Guid, contractDataObjectId, Guid.NewGuid(), series));
                                    fieldsToCreate.Add(createField(TableFields.Contract.Temp.Guid, contractDataObjectId, Guid.NewGuid(), "false"));
                                    fieldsToCreate.Add(createField(TableFields.Contract.Type.Guid, contractDataObjectId, Guid.NewGuid(), type.ToString()));
                                    fieldsToCreate.Add(createField(TableFields.Contract.IsWgaWriter.Guid, contractDataObjectId, Guid.NewGuid(), isWgaWriter));
                                    fieldsToCreate.Add(createField(TableFields.Contract.PayCode.Guid, contractDataObjectId, Guid.NewGuid(), null));
                                }
                                else
                                {
                                    throw new Exception("Unable to create contractIdentity");
                                }
                            }
                        }


                        contractsCollectionId = Guid.NewGuid();
                        var contracts = TableFields.DefaultSilo.Guid.ToString("D") + "_" + contractsCollectionId.ToString("D");

                        collectionsToCreate.Add(createCollection(TableFields.DefaultSilo.Guid, contractsCollectionId));

                        representativesCollectionId = Guid.NewGuid();
                        var representatives = TableFields.DefaultSilo.Guid.ToString("D") + "_" + representativesCollectionId.ToString("D");

                        collectionsToCreate.Add(createCollection(TableFields.DefaultSilo.Guid, representativesCollectionId));

                        beneficiariesCollectionId = Guid.NewGuid();
                        var beneficiaries = TableFields.DefaultSilo.Guid.ToString("D") + "_" + beneficiariesCollectionId.ToString("D");

                        collectionsToCreate.Add(createCollection(TableFields.DefaultSilo.Guid, beneficiariesCollectionId));

                        var blankTalentDataObjectId = Guid.NewGuid();
                        //create talent
                        dataObjectsToCreate.Add(createDataObject(blankTalentDataObjectId, TableFields.Talent.DataObjectType.Guid, null, null, username));

                        fieldsToCreate.Add(createField(TableFields.Talent.Aka.Guid, blankTalentDataObjectId, Guid.NewGuid(), aka));
                        fieldsToCreate.Add(createField(TableFields.Talent.AliasFName.Guid, blankTalentDataObjectId, Guid.NewGuid(), aliasFName));
                        fieldsToCreate.Add(createField(TableFields.Talent.AliasLName.Guid, blankTalentDataObjectId, Guid.NewGuid(), aliasLName));
                        fieldsToCreate.Add(createField(TableFields.Talent.Email.Guid, blankTalentDataObjectId, Guid.NewGuid(), email));
                        fieldsToCreate.Add(createField(TableFields.Talent.HireDate.Guid, blankTalentDataObjectId, Guid.NewGuid(), hireDate));
                        fieldsToCreate.Add(createField(TableFields.Talent.HireType.Guid, blankTalentDataObjectId, Guid.NewGuid(), hireType));
                        fieldsToCreate.Add(createField(TableFields.Talent.Phone.Guid, blankTalentDataObjectId, Guid.NewGuid(), phone));
                        fieldsToCreate.Add(createField(TableFields.Talent.IpiCae.Guid, blankTalentDataObjectId, Guid.NewGuid(), ipiCae));
                        fieldsToCreate.Add(createField(TableFields.Talent.MiddleInitial.Guid, blankTalentDataObjectId, Guid.NewGuid(), middleInitial));
                        fieldsToCreate.Add(createField(TableFields.Talent.Activity.Guid, blankTalentDataObjectId, Guid.NewGuid(), null));
                        fieldsToCreate.Add(createField(TableFields.Talent.Contracts.Guid, blankTalentDataObjectId, Guid.NewGuid(), contracts));
                        fieldsToCreate.Add(createField(TableFields.Talent.Fname.Guid, blankTalentDataObjectId, Guid.NewGuid(), fname));
                        fieldsToCreate.Add(createField(TableFields.Talent.Guild.Guid, blankTalentDataObjectId, Guid.NewGuid(), null));
                        fieldsToCreate.Add(createField(TableFields.Talent.Function.Guid, blankTalentDataObjectId, Guid.NewGuid(), null));
                        fieldsToCreate.Add(createField(TableFields.Talent.Lname.Guid, blankTalentDataObjectId, Guid.NewGuid(), lname));
                        fieldsToCreate.Add(createField(TableFields.Talent.Name.Guid, blankTalentDataObjectId, Guid.NewGuid(), fullName));
                        fieldsToCreate.Add(createField(TableFields.Talent.FriendlyName.Guid, blankTalentDataObjectId, Guid.NewGuid(), friendlyName));

                        fieldsToCreate.Add(createField(TableFields.Talent.ParticipantId.Guid, blankTalentDataObjectId, Guid.NewGuid(), participantId));
                        fieldsToCreate.Add(createField(TableFields.Talent.Profile.Guid, blankTalentDataObjectId, Guid.NewGuid(), profileGuid));

                        fieldsToCreate.Add(createField(TableFields.Talent.Publisher.Guid, blankTalentDataObjectId, Guid.NewGuid(), null));
                        fieldsToCreate.Add(createField(TableFields.Talent.Season.Guid, blankTalentDataObjectId, Guid.NewGuid(), null));
                        fieldsToCreate.Add(createField(TableFields.Talent.Series.Guid, blankTalentDataObjectId, Guid.NewGuid(), null));
                        fieldsToCreate.Add(createField(TableFields.Talent.Status.Guid, blankTalentDataObjectId, Guid.NewGuid(), status));

                        fieldsToCreate.Add(createField(TableFields.Talent.Beneficiaries.Guid, blankTalentDataObjectId, Guid.NewGuid(), beneficiaries));
                        fieldsToCreate.Add(createField(TableFields.Talent.Representatives.Guid, blankTalentDataObjectId, Guid.NewGuid(), representatives));




                        var commandText = (collectionsToCreate.Any() ? string.Format(contractInsertProto, string.Join(",\n", collectionsToCreate)) + "\n\n" : string.Empty)
                            + (dataObjectsToCreate.Any() ? string.Format(dataObjectInsertProto, string.Join(",\n", dataObjectsToCreate)) + "\n\n" : string.Empty)
                            + (fieldInsertProto.Any() ? string.Format(fieldInsertProto, string.Join(",\n", fieldsToCreate)) + "\n\n" : string.Empty);

                        if (false)
                        {
                            File.WriteAllText("/home/ubuntu/Documents/commandText.txt", commandText);
                        }
                        else
                        {
                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.Transaction = transaction;
                                cmd.CommandText = commandText;

                                cmd.ExecuteNonQuery();

                                success = true;
                            }
                        }
                    }

                    if (success)
                    {
                        Console.WriteLine("Commit");
                        transaction.Commit();
                    }
                    else
                    {
                        transaction.Rollback();
                    }
                }
            }

            return new Tuple<string, string, string>(participantId, contractsCollectionId.ToString("D"), representativesCollectionId.ToString("D"));

            // participant status on talent profile ref (5838CEF4BAC711E9BF57129D27A4875A) & talent status field (38260468BECF11E9BF57129D27A4875A)
            //var participantStatus = isAdmin ? ActiveStatusKey : NewHireStatusKey;

            // make sure talent "profile" fields match profile ref fields, like UpdateTalentProfileDataObject.cs

            // make sure talent collections get upserted along with talent data object
            //talent collections
            //beneficiaries   5CE9AF7EA83E11EBA705126CC98F7A19
            //contracts   4FD455F5BAC711E9BF57129D27A4875A
            //representatives	250C30FFA83F11EBA705126CC98F7A19

            // create additional talent data objects based on contract collection data objects
            // (unique combo of series, guild, function like UpdateTalentRecordsFromContract.cs)
            // i.e., contracts:
            //      1. GUILD: AFTRA, FUNCTION: ACTOR, SERIES: SESAME STREET, SEASON: 51
            //      2. GUILD: AFTRA, FUNCTION: ACTOR, SERIES: SESAME STREET, SEASON: 52
            //      3. GUILD: WGA, FUNCTION: WRITER, SERIES: SESAME STREET, SEASON: 52
            //      4. GUILD: WGA, FUNCTION: WRITER, SERIES: SESAME STREET YOUTUBE, SEASON: 2020
            //      --> 3 talent records will need to be created with
            //          1. GUILD: AFTRA, FUNCTION: ACTOR, SERIES: SESAME STREET, LAST_SEASON: 52
            //          2. GUILD: WGA, FUNCTION: WRITER, SERIES: SESAME STREET, LAST_SEASON: 52
            //          3. GUILD: WGA, FUNCTION: WRITER, SERIES: SESAME STREET YOUTUBE, LAST_SEASON: 2020       
        }

        private string getFullname(string first, string middle, string last)
        {
            var fullname = string.Empty;

            if (!string.IsNullOrWhiteSpace(first))
            {
                fullname += first.Trim().Replace("  ", " ");
            }

            if (!string.IsNullOrWhiteSpace(middle))
            {
                fullname += " " + middle.Trim().Replace("  ", " ");
            }

            if (!string.IsNullOrWhiteSpace(last))
            {
                fullname += " " + last.Trim().Replace("  ", " ");
            }

            return fullname;
        }

        private string getFieldValue(string key, DataObject dataObj, bool toUpper = false)
        {
            var f = dataObj.fields.Where(e => e.FieldType.key == key).FirstOrDefault();

            // if (f == null)
            //{
            //     Console.WriteLine("missing key=" + key);
            //      return string.Empty;
            //  }

            if (toUpper)
            {
                return f.value?.ToUpper();
            }

            return f.value;
        }

        private void setFieldValue(string key, DataObject dataObj, string value)
        {
            var f = dataObj.fields.Where(e => e.FieldType.key == key).FirstOrDefault();

            f.value = value;
        }

        private DataObject getFieldObject(string key, DataObject dataObj)
        {
            var f = dataObj.fields.Where(e => e.FieldType.key == key).FirstOrDefault();

            return f.valueObject;
        }

        private Collection getFieldCollection(string key, DataObject dataObj)
        {
            var f = dataObj.fields.Where(e => e.FieldType.key == key).FirstOrDefault();

            return f.valueCollection;
        }

        private void dumpDataObject(string indent, DataObject dataObj)
        {
            foreach (var f in dataObj.fields)
            {
                if (f.valueCollection != null)
                {
                    Console.WriteLine(indent + f.FieldType.key + "= [");

                    foreach (var vcdo in f.valueCollection.dataObjects)
                    {
                        dumpDataObject(indent + "\t", vcdo);
                        Console.WriteLine("\n\n");
                    }

                    Console.WriteLine(indent + "]");
                }
                else if (f.valueObject != null)
                {
                    Console.WriteLine(indent + f.FieldType.key + " ->");
                    dumpDataObject(indent + "\t", f.valueObject);
                }
                else
                {
                    Console.WriteLine(indent + f.FieldType.key + "=" + f.value);
                }
            }


        }

        private DataObject shallowCloneDataObj(DataObject dataObj)
        {
            var newDataObj = new DataObject();
            newDataObj.id = Guid.NewGuid();
            newDataObj.templateId = dataObj.templateId;

            var newFields = new List<Field>();

            foreach (var f in dataObj.fields)
            {
                Field newField = null;

                if (f.valueCollection != null)
                {
                    newField = new Field(null, f.FieldType, newDataObj, null, f.valueCollection);
                }
                else if (f.valueObject != null)
                {
                    newField = new Field(null, f.FieldType, newDataObj, f.valueObject, null);
                }
                else
                {
                    newField = new Field(f.value, f.FieldType, newDataObj);
                }

                if (newField != null)
                {
                    newFields.Add(newField);
                }
            }

            newDataObj.fields = newFields;

            return newDataObj;
        }
    }
}
