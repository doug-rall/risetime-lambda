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
        public Tuple<Guid, string, string> UpdateTalentRecordsFromContract(int participantId, sserr.Common.DataObject dataObject, string userName)
        {
            var contractId = -1;
            var contractGuid = Guid.Empty;
            var paycode = string.Empty;

            var updatesToRun = string.Empty;
            Guid contractsCollectionSilo = Guid.Empty;
            Guid contractsCollectionId = Guid.Empty;

            var participantIdParam = new MySqlParameter("@participantId", MySqlDbType.String);
            participantIdParam.Value = participantId.ToString();

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string talentAka = null;
                        string talentAliasFName = null;
                        string talentAliasLName = null;
                        string talentEmail = null;
                        string talentHireDate = null;
                        string talentHireType = null;
                        string talentPhone = null;
                        string talentIpiCae = null;
                        string talentMiddleInitial = null;
                        string talentRepresentatives = null;
                        string talentBeneficiaries = null;

                        var talentList = new List<Tuple<string, string, int, string, string, string>>();

                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;
                            cmd.Parameters.Add(participantIdParam);
                            cmd.CommandText = TableFields.Format(@"SELECT 
                                                HEX(f.DataObjectid),
                                                `value`,
                                                (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Talent.Guild.MySql%>') and DataObjectid = f.DataObjectid ) as `guild`,
                                                (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Talent.Series.MySql%>') and DataObjectid = f.DataObjectid ) as `series`,
                                                (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Talent.Function.MySql%>') and DataObjectid = f.DataObjectid ) as `function`,
                                                (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Talent.Publisher.MySql%>') and DataObjectid = f.DataObjectid ) as `publisher`,
                                                (SELECT LEFT(`value`, LOCATE('_', `value`) - 1) from Fields WHERE FieldTypeid = UNHEX('<%Talent.Contracts.MySql%>') and DataObjectid = f.DataObjectid ) as `contracts_silo`,
                                                (SELECT RIGHT(`value`, LOCATE('_', `value`) - 1) from Fields WHERE FieldTypeid = UNHEX('<%Talent.Contracts.MySql%>') and DataObjectid = f.DataObjectid ) as `contracts_id`,

                                                (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Talent.Aka.MySql%>') and DataObjectid = f.DataObjectid ) as `aka`,
                                                (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Talent.AliasFName.MySql%>') and DataObjectid = f.DataObjectid ) as `aliasFName`,
                                                (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Talent.AliasLName.MySql%>') and DataObjectid = f.DataObjectid ) as `aliasLName`,
                                                (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Talent.Email.MySql%>') and DataObjectid = f.DataObjectid ) as `email`,
                                                (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Talent.HireDate.MySql%>') and DataObjectid = f.DataObjectid ) as `hireDate`,
                                                (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Talent.HireType.MySql%>') and DataObjectid = f.DataObjectid ) as `hireType`,
                                                (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Talent.Phone.MySql%>') and DataObjectid = f.DataObjectid ) as `phone`,
                                                (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Talent.IpiCae.MySql%>') and DataObjectid = f.DataObjectid ) as `ipiCae`,
                                                (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Talent.MiddleInitial.MySql%>') and DataObjectid = f.DataObjectid ) as `middleInitial`,
                                                (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Talent.Representatives.MySql%>') and DataObjectid = f.DataObjectid ) as `representatives`,
                                                (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Talent.Beneficiaries.MySql%>') and DataObjectid = f.DataObjectid ) as `beneficiaries`
                                                FROM Fields f
                                                WHERE FieldTypeid = UNHEX('<%Talent.Season.MySql%>')
                                                AND DataObjectid IN (
                                                    SELECT d.id
                                                    FROM DataObjects d
                                                    INNER JOIN Fields f ON d.id = f.DataObjectid
                                                    WHERE d.`status` = 1 AND f.FieldTypeid = UNHEX('<%Talent.ParticipantId.MySql%>')
                                                    AND f.`value` = @participantId
                                                )");

                            using (var result = cmd.ExecuteReader())
                            {
                                while (result.Read())
                                {
                                    var dataObjectId = result.GetStringLoose(0);

                                    if (!result.IsDBNull(1) && !result.IsDBNull(2) && !result.IsDBNull(3) && !result.IsDBNull(4))
                                    {
                                        var season = result.GetInt32(1);
                                        var guild = result.GetStringLoose(2);
                                        var series = result.GetStringLoose(3);
                                        var function = result.GetStringLoose(4);
                                        var publisher = result.IsDBNull(5) ? null : result.GetStringLoose(5);

                                        talentList.Add(new Tuple<string, string, int, string, string, string>(series, guild, season, dataObjectId, function, publisher));
                                    }
                                    else
                                    {
                                        updatesToRun += string.Format("UPDATE DataObjects SET `status` = 2 WHERE id = UNHEX('{0}');", dataObjectId);
                                    }

                                    contractsCollectionSilo = new Guid(result.GetStringLoose(6));
                                    contractsCollectionId = new Guid(result.GetStringLoose(7));

                                    talentAka = talentAka == null && !result.IsDBNull(8) ? result.GetStringLoose(8) : talentAka;
                                    talentAliasFName = talentAliasFName == null && !result.IsDBNull(9) ? result.GetStringLoose(9) : talentAliasFName;
                                    talentAliasLName = talentAliasLName == null && !result.IsDBNull(10) ? result.GetStringLoose(10) : talentAliasLName;
                                    talentEmail = talentEmail == null && !result.IsDBNull(11) ? result.GetStringLoose(11) : talentEmail;
                                    talentHireDate = talentHireDate == null && !result.IsDBNull(12) ? result.GetStringLoose(12) : talentHireDate;
                                    talentHireType = talentHireType == null && !result.IsDBNull(13) ? result.GetStringLoose(13) : talentHireType;
                                    talentPhone = talentPhone == null && !result.IsDBNull(14) ? result.GetStringLoose(14) : talentPhone;
                                    talentIpiCae = talentIpiCae == null && !result.IsDBNull(15) ? result.GetStringLoose(15) : talentIpiCae;
                                    talentMiddleInitial = talentMiddleInitial == null && !result.IsDBNull(16) ? result.GetStringLoose(16) : talentMiddleInitial;
                                    talentRepresentatives = talentRepresentatives == null && !result.IsDBNull(17) ? result.GetStringLoose(17) : talentRepresentatives;
                                    talentBeneficiaries = talentBeneficiaries == null && !result.IsDBNull(18) ? result.GetStringLoose(18) : talentBeneficiaries;
                                }
                            }
                        }

                        var contractRate = string.IsNullOrWhiteSpace(dataObject.fields.FirstOrDefault(f => f.FieldType.key == "rate").value) ? "NULL" : "'" + dataObject.fields.FirstOrDefault(f => f.FieldType.key == "rate").value + "'";
                        var contractPublisher = string.IsNullOrWhiteSpace(dataObject.fields.FirstOrDefault(f => f.FieldType.key == "publisher").value) ? "NULL" : "'" + dataObject.fields.FirstOrDefault(f => f.FieldType.key == "publisher").value.Replace("'", "''") + "'";

                        var collectionFullIdParam = new MySqlParameter("@collectionFullId", MySqlDbType.String);
                        var contractsFullIdStr = contractsCollectionSilo.ToString("D") + "_" + contractsCollectionId.ToString("D");
                        collectionFullIdParam.Value = contractsFullIdStr;

                        var siloIdParam = new MySqlParameter("@collectionSiloId", MySqlDbType.String);
                        siloIdParam.Value = getGuidForMySql(contractsCollectionSilo);

                        var collectionIdParam = new MySqlParameter("@collectionId", MySqlDbType.String);
                        collectionIdParam.Value = getGuidForMySql(contractsCollectionId);

                        contractGuid = Guid.NewGuid();
                        var contractDataObjectGuid = getGuidForMySql(contractGuid);
                        var addNewContractDoCreateProto = "INSERT INTO DataObjects( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` ) VALUES( UNHEX( '{0}' ), UNHEX( '{1}' ), 1, UNHEX( '{2}' ), UNHEX( '{3}' ), '{4}', utc_timestamp(), '{4}', utc_timestamp() );";
                        var addNewContractFieldCreateProto = "INSERT INTO Fields( `FieldTypeid`, `DataObjectid`, `id`, `value` ) VALUES( UNHEX( '{0}' ), UNHEX( '{1}' ), UNHEX( REPLACE( UUID(), '-', '' ) ), {2} );";
                        var cidFieldCreateProto = "INSERT INTO Fields (`FieldTypeid`, `DataObjectid`, `id`, `value`) SELECT UNHEX('{0}'), UNHEX('{1}'), UNHEX(REPLACE(UUID(), '-', '')), (SELECT MAX(CAST(`value` AS UNSIGNED)) + 1 FROM Fields WHERE FieldTypeid = UNHEX('{0}'));";
                        
                        string addNewContractQuery = string.Empty;
                        string contractSeriesDotNetGuidToAdd = dataObject.fields.FirstOrDefault(f => f.FieldType.key == "series").value;
                        string contractFunctionToAdd = dataObject.fields.FirstOrDefault(f => f.FieldType.key == "function").value;

                        addNewContractQuery += string.Format(addNewContractDoCreateProto, contractDataObjectGuid, TableFields.Contract.DataObjectType.MySql, collectionIdParam.Value, siloIdParam.Value, userName.Replace("'", "''"));
                        addNewContractQuery += string.Format(addNewContractFieldCreateProto, TableFields.Contract.Function.MySql, contractDataObjectGuid, "'" + contractFunctionToAdd + "'"); //function
                        addNewContractQuery += string.Format(addNewContractFieldCreateProto, TableFields.Contract.Guild.MySql, contractDataObjectGuid, "'" + dataObject.fields.FirstOrDefault(f => f.FieldType.key == "guild").value + "'"); //guild
                        addNewContractQuery += string.Format(cidFieldCreateProto, TableFields.Contract.Id.MySql, contractDataObjectGuid); //id/CID
                        addNewContractQuery += string.Format(addNewContractFieldCreateProto, TableFields.Contract.LastModified.MySql, contractDataObjectGuid, "NULL"); //lastModified
                        addNewContractQuery += string.Format(addNewContractFieldCreateProto, TableFields.Contract.NoOfSegments.MySql, contractDataObjectGuid, "NULL"); //noOfSegments
                        //addNewContractQuery += string.Format( addNewContractFieldCreateProto, "97D97293BAE411E9BF57129D27A4875A", contractDataObjectGuid, "NULL" ); //platform
                        addNewContractQuery += string.Format(addNewContractFieldCreateProto, TableFields.Contract.Rate.MySql, contractDataObjectGuid, contractRate); //rate
                        addNewContractQuery += string.Format(addNewContractFieldCreateProto, TableFields.Contract.Season.MySql, contractDataObjectGuid, "'" + dataObject.fields.FirstOrDefault(f => f.FieldType.key == "season").value + "'"); //season
                        addNewContractQuery += string.Format(addNewContractFieldCreateProto, TableFields.Contract.Series.MySql, contractDataObjectGuid, "'" + contractSeriesDotNetGuidToAdd + "'"); //series
                        addNewContractQuery += string.Format(addNewContractFieldCreateProto, TableFields.Contract.Publisher.MySql, contractDataObjectGuid, contractPublisher); //publisher
                        addNewContractQuery += string.Format(addNewContractFieldCreateProto, TableFields.Contract.Temp.MySql, contractDataObjectGuid, "'" + false + "'"); //temp
                        addNewContractQuery += string.Format(addNewContractFieldCreateProto, TableFields.Contract.Type.MySql, contractDataObjectGuid, "'" + dataObject.fields.FirstOrDefault(f => f.FieldType.key == "type").value + "'"); //type
                        addNewContractQuery += string.Format(addNewContractFieldCreateProto, TableFields.Contract.IsWgaWriter.MySql, contractDataObjectGuid, "'" + dataObject.fields.FirstOrDefault(f => f.FieldType.key == "isWgaWriter").value + "'"); //isWgaWriter
                        addNewContractQuery += string.Format(addNewContractFieldCreateProto, TableFields.Contract.PayCode.MySql, contractDataObjectGuid, "NULL"); //paycode
                        addNewContractQuery += string.Format("SELECT `value` FROM Fields WHERE FieldTypeid = UNHEX('{0}') AND DataObjectid = UNHEX('{1}')", TableFields.Contract.Id.MySql, contractDataObjectGuid);

                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;
                            cmd.CommandText = addNewContractQuery;

                            using (var result = cmd.ExecuteReader())
                            {
                                if (result.Read())
                                {
                                    contractId = Convert.ToInt32(result.GetStringLoose(0));
                                }
                            }
                        }

                        var contracts = new List<Tuple<string, string, int, string, string>>();

                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;
                            cmd.Parameters.Add(siloIdParam);
                            cmd.Parameters.Add(collectionIdParam);
                            cmd.CommandText = TableFields.Format(@"SELECT series, guild, MAX(season), `function`, publisher
                                                FROM (
	                                                SELECT 
	                                                (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Contract.Guild.MySql%>') and DataObjectid = dataObjs.id ) as `guild`,
	                                                (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Contract.Season.MySql%>') and DataObjectid = dataObjs.id ) as `season`,
	                                                (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Contract.Series.MySql%>') AND DataObjectid = dataObjs.id ) as `series`,    
                                                    (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Contract.Function.MySql%>') and DataObjectid = dataObjs.id ) as `function`,
                                                    (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Contract.Publisher.MySql%>') and DataObjectid = dataObjs.id ) as `publisher`
	                                                FROM DataObjects dataObjs
	                                                where CollectionId = UNHEX( @collectionId )
                                                    AND Collectionsilo = UNHEX( @collectionSiloId ) 
                                                    AND templateId = UNHEX('<%Contract.DataObjectType.MySql%>')
                                                ) as t
                                                group by series, guild, `function`, publisher");

                            using (var result = cmd.ExecuteReader())
                            {
                                while (result.Read())
                                {

                                    if (!result.IsDBNull(0) && !result.IsDBNull(1) && !result.IsDBNull(2) && !result.IsDBNull(3))
                                    {
                                        var series = result.GetStringLoose(0);
                                        var guild = result.GetStringLoose(1);
                                        var season = result.GetInt32(2);
                                        var function = result.GetStringLoose(3);
                                        var publisher = result.IsDBNull(4) ? null : result.GetStringLoose(4);

                                        contracts.Add(new Tuple<string, string, int, string, string>(series, guild, season, function, publisher));
                                    }
                                }
                            }
                        }

                        foreach (var talent in talentList)
                        {
                            updatesToRun += string.Format("UPDATE DataObjects SET Modified = utc_timestamp(), ModifiedBy = '{0}' WHERE id = UNHEX('{1}');", userName.Replace("'", "''"), talent.Item4);
                        }

                        foreach (var contract in contracts)
                        {
                            var talent = talentList.FirstOrDefault(e => e.Item1 == contract.Item1 && e.Item2 == contract.Item2 && e.Item5 == contract.Item4 && e.Item6 == contract.Item5);

                            if (talent != null)
                            {
                                if (talent.Item3 < contract.Item3)
                                {
                                    updatesToRun += string.Format("UPDATE Fields SET `value` = '{0}' WHERE FieldTypeid = UNHEX('{1}') AND DataObjectid = UNHEX('{2}');", contract.Item3, TableFields.Talent.Season.MySql, talent.Item4);
                                }
                            }
                            else
                            {
                                var dataObjectId = getGuidForMySql(Guid.NewGuid());

                                string fname = null;
                                string lname = null;
                                string name = null;
                                string profile = null;
                                string status = null;
                                string friendlyName = null;

                                using (var cmd = conn.CreateCommand())
                                {
                                    cmd.Transaction = transaction;
                                    cmd.Parameters.Add(participantIdParam);
                                    cmd.CommandText = TableFields.Format(@"SELECT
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
                                            (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('<%Participant.FriendlyName.MySql%>') and DataObjectid = dataObjs.id ) as `friendlyName`
                                            FROM DataObjects dataObjs
                                            WHERE id = ( SELECT DataObjectid from Fields WHERE FieldTypeid = UNHEX('<%Participant.Id.MySql%>') and `value` = @participantId LIMIT 1 );");

                                    using (var result = cmd.ExecuteReader())
                                    {
                                        if (result.Read() && !result.IsDBNull(0))
                                        {
                                            profile = "'" + result.GetStringLoose(0) + "'";
                                            name = "'" + ( result.IsDBNull(1) ? "" : result.GetStringLoose(1).Replace("'", "''") )+ "'";
                                            lname = "'" + ( result.IsDBNull(2) ? "" : result.GetStringLoose(2).Replace("'", "''") ) + "'";
                                            fname = "'" + ( result.IsDBNull(3) ? "" : result.GetStringLoose(3).Replace("'", "''") ) + "'";
                                            status = "'" + ( result.IsDBNull(4) ? "" : result.GetStringLoose(4).Replace("'", "''") ) + "'";
                                            friendlyName = "'" + ( result.IsDBNull(5) ? "" : result.GetStringLoose(5).Replace("'", "''") ) + "'";
                                        }
                                        else
                                        {
                                            throw new Exception("Unable to find participant: " + participantId.ToString());
                                        }
                                    }
                                }

                                var talentPublisher = contract.Item5 == null ? "NULL" : "'" + contract.Item5.Replace("'", "''") + "'";

                                var doCreateProto = "INSERT INTO DataObjects ( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo`, `Created`, `Modified`, `ModifiedBy`, `CreatedBy` ) VALUES (UNHEX('{0}'), UNHEX('{1}'), 1, NULL, UNHEX('{2}'), utc_timestamp(), utc_timestamp(), '{3}', '{3}' );";
                                var fieldCreateProto = "INSERT INTO Fields ( `FieldTypeid`, `DataObjectid`, `id`, `value` ) VALUES ( UNHEX('{0}'), UNHEX('{1}'), UNHEX(REPLACE( UUID(), '-', '' )), {2} );";

                                updatesToRun += string.Format(doCreateProto, dataObjectId, TableFields.Talent.DataObjectType.MySql, TableFields.DefaultSilo.MySql, userName.Replace("'", "''"));
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Activity.MySql, dataObjectId, "NULL");
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Contracts.MySql, dataObjectId, "'" + contractsFullIdStr + "'");
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Fname.MySql, dataObjectId, fname);
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Guild.MySql, dataObjectId, "'" + contract.Item2 + "'");
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Status.MySql, dataObjectId, status);
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Lname.MySql, dataObjectId, lname);
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Name.MySql, dataObjectId, name);
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.ParticipantId.MySql, dataObjectId, "'" + participantId.ToString() + "'");
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Profile.MySql, dataObjectId, profile);
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Season.MySql, dataObjectId, "'" + contract.Item3.ToString() + "'");
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Series.MySql, dataObjectId, "'" + contract.Item1 + "'");
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Function.MySql, dataObjectId, "'" + contract.Item4 + "'");
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Publisher.MySql, dataObjectId, talentPublisher);

                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Aka.MySql, dataObjectId, talentAka != null ? "'" + talentAka + "'" : "NULL");
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.AliasFName.MySql, dataObjectId, talentAliasFName != null ? "'" + talentAliasFName + "'" : "NULL");
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.AliasLName.MySql, dataObjectId, talentAliasLName != null ? "'" + talentAliasLName + "'" : "NULL");
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Email.MySql, dataObjectId, talentEmail != null ? "'" + talentEmail + "'" : "NULL");
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.HireDate.MySql, dataObjectId, talentHireDate != null ? "'" + talentHireDate + "'" : "NULL");
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.HireType.MySql, dataObjectId, talentHireType != null ? "'" + talentHireType + "'" : "NULL");
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Phone.MySql, dataObjectId, talentPhone != null ? "'" + talentPhone + "'" : "NULL");
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.IpiCae.MySql, dataObjectId, talentIpiCae != null ? "'" + talentIpiCae + "'" : "NULL");
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.MiddleInitial.MySql, dataObjectId, talentMiddleInitial != null ? "'" + talentMiddleInitial + "'" : "NULL");
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Representatives.MySql, dataObjectId, talentRepresentatives != null ? "'" + talentRepresentatives + "'" : "NULL");
                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.Beneficiaries.MySql, dataObjectId, talentBeneficiaries != null ? "'" + talentBeneficiaries + "'" : "NULL");

                                updatesToRun += string.Format(fieldCreateProto, TableFields.Talent.FriendlyName.MySql, dataObjectId, friendlyName);
                            }
                        }

                        if (Int32.TryParse(dataObject.fields.FirstOrDefault(f => f.FieldType.key == "rate").value, out int rate))
                        {
                            var a = contractSeriesDotNetGuidToAdd;
                            var b = contractFunctionToAdd;
                            updatesToRun += string.Format(@"
                            
                                SELECT kvp.`value` 
                                FROM SeriesPaycodes sp 
                                INNER JOIN KeyValuePair kvp ON sp.paycode = kvp.`key` AND kvp.setId = UNHEX('9B002D233F5283C690B8C9749EF5D336') 
                                WHERE sp.series = UNHEX('{0}') AND sp.rate = {1} AND sp.`function` = {2};

                            ", getGuidForMySql(new Guid(contractSeriesDotNetGuidToAdd)), rate, Convert.ToInt32(contractFunctionToAdd));
                        }

                        if (updatesToRun != string.Empty)
                        {
                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.Transaction = transaction;
                                cmd.CommandText = updatesToRun;
                                //cmd.ExecuteNonQuery();

                                using (var result = cmd.ExecuteReader())
                                {
                                    if (result.Read() && !result.IsDBNull(0))
                                    {
                                        paycode = result.GetStringLoose(0);
                                    }
                                }
                            }
                        }

                        transaction.Commit();

                        return new Tuple<Guid, string, string>(contractGuid, contractId.ToString(), paycode);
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
    }
}
