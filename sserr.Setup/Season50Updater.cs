using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;


namespace sserr.Setup
{
    public static class Season50Updater
    {
        public const string doCreateHeader = "INSERT INTO DataObjects\n( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` )\nVALUES\n{0};";
        public const string doCreateProto = "(UNHEX('{0}'), UNHEX('{1}'), 1, {2}, UNHEX('DFCB1778E31DB547A952C189B4A3A071'), '{3}', '1970-01-01 00:00:01', '{3}', '1970-01-01 00:00:01')";
        public const string fieldCreateHeader = "INSERT INTO Fields\n( `FieldTypeid`, `DataObjectid`, `id`, `value` )\nVALUES\n{0};";
        public const string fieldCreateProto = "( UNHEX('{0}'), UNHEX('{1}'), UNHEX('{2}'), {3} )";
        public const string collectionCreateHeader = "INSERT IGNORE INTO Collections\n(`silo`, `id`, `status`)\nVALUES\n{0};";
        public const string collectionCreateProto = "( UNHEX('DFCB1778E31DB547A952C189B4A3A071'), UNHEX('{0}'), 1)";
        public const string fieldUpdateProto = "UPDATE Fields SET `value` = '{0}' WHERE FieldTypeid = UNHEX('{1}') AND DataObjectid = UNHEX('{2}');";

        public static string extractAndQuote(string str)
        {
            if (str.StartsWith("\"", StringComparison.InvariantCultureIgnoreCase) && str.EndsWith("\"", StringComparison.InvariantCultureIgnoreCase))
            {
                return "'" + str.Substring(1, str.Length - 2).Replace("'", "''") + "'";
            }
            else
            {
                return "'" + str.Replace("'", "''") + "'";
            }
        }

        public static void ContractFixer(string inputTalentData, string updateTalentData, string inputContractData, string outputFile)
        {
            var insertUsername = "admin0001";
            var dosToCreate = new List<string>();
            var fieldsToCreate = new List<string>();
            var collectionToCreate = new List<string>();
            var fieldUpdates = new List<string>();




            var lines = File.ReadAllLines(inputTalentData);

            var width = lines[0].Split(",").Length;

            for (var i = 1; i < lines.Count(); ++i)
            {
                var talentDataObjectId = Guid.NewGuid();

                var cols = lines[i].Split(",");

                if (cols.Length != width)
                {
                    Console.WriteLine("BAD ROW INPUT Talent>" + lines[i]);
                }
                else
                {
                    dosToCreate.Add(string.Format(doCreateProto, sserr.Common.DataContext.getGuidForMySql(talentDataObjectId), "DA63CDD5BAC311E9BF57129D27A4875A", "NULL", insertUsername)); //talent

                    collectionToCreate.Add(string.Format(collectionCreateProto, sserr.Common.DataContext.getGuidForMySql(new Guid(cols[1]))));

                    fieldsToCreate.Add(string.Format(fieldCreateProto, "543C56E5BAC711E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(talentDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "NULL")); //fActivity
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "4FD455F5BAC711E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(talentDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "'7817cbdf-1de3-47b5-a952-c189b4a3a071_" + cols[1] + "'")); //fContracts
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "8F48E840BAC611E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(talentDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), extractAndQuote(cols[2]))); //fFname
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "81AB5200BAC511E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(talentDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), extractAndQuote(cols[3]))); //fGuild
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "AC5B288EBED711E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(talentDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), extractAndQuote(cols[4]))); //fFunction
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "77F338A2BAC611E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(talentDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), extractAndQuote(cols[5]))); //fLname
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "9944AECDBAC611E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(talentDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), extractAndQuote(cols[6]))); //fName
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "8E3441DBBAC511E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(talentDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), extractAndQuote(cols[7]))); //fParticipantId
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "EC25DFCD832811EAA41E121E89D0A793", sserr.Common.DataContext.getGuidForMySql(talentDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "NULL")); //ipiCae
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "C7A10C4EBECE11E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(talentDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "NULL")); //lastModified
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "5838CEF4BAC711E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(talentDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), extractAndQuote(cols[8]))); //fProfile
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "371331724F4F11EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(talentDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "NULL")); //fPublisher
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "9A580C71BAC511E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(talentDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), extractAndQuote(cols[10]))); //fSeason
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "9464E55EBAC511E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(talentDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), extractAndQuote(cols[11]))); //fSeries
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "38260468BECF11E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(talentDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "'1'")); //fStatus                                      
                }
            }



            lines = File.ReadAllLines(updateTalentData);

            width = lines[0].Split(",").Length;

            for (var i = 1; i < lines.Count(); ++i)
            {
                var cols = lines[i].Split(",");

                if (cols.Length != width)
                {
                    Console.WriteLine("BAD ROW UPDATE Talent>" + lines[i]);
                }
                else
                {
                    fieldUpdates.Add(string.Format(fieldUpdateProto, "50", "9A580C71BAC511E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(new Guid(cols[0]))));
                }
            }




            lines = File.ReadAllLines(inputContractData);

            width = lines[0].Split(",").Length;

            for (var i = 1; i < lines.Count(); ++i)
            {
                var contractDataObjectId = Guid.NewGuid();

                var cols = lines[i].Split(",");

                if (cols.Length != width)
                {
                    Console.WriteLine("BAD ROW Contract>" + lines[i]);
                }
                else
                {
                    dosToCreate.Add(string.Format(doCreateProto, sserr.Common.DataContext.getGuidForMySql(contractDataObjectId), "57952E34BAE411E9BF57129D27A4875A", "UNHEX('" + sserr.Common.DataContext.getGuidForMySql(new Guid(cols[1])) + "')", insertUsername)); //contracts

                    fieldsToCreate.Add(string.Format(fieldCreateProto, "9B5624EBBAE411E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(contractDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), extractAndQuote(cols[4]))); //function
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "88AE528EBAE411E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(contractDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), extractAndQuote(cols[3]))); //guild
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "7F3CD79DBAE411E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(contractDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "NULL")); //id
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "D642BE1CBECE11E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(contractDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "NULL")); //lastModified
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "A6B5A286BAE411E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(contractDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "NULL")); //noOfSegments
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "A21B39DEBAE411E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(contractDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "'56'")); //rate
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "FBFBA8C9476011EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(contractDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "NULL")); //publisher
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "941DCF6DBAE411E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(contractDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), extractAndQuote(cols[10]))); //season
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "8D1D77A2BAE411E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(contractDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), extractAndQuote(cols[11]))); //series
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "F4113EF5DD5B11E9BF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(contractDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "false")); //temp
                    fieldsToCreate.Add(string.Format(fieldCreateProto, "D5C91F83476211EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(contractDataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "0")); //type
                }
            }

            var sb = new StringBuilder();

            if (collectionToCreate.Any())
            {
                sb.AppendLine(string.Format(collectionCreateHeader, string.Join(",\n", collectionToCreate)));
                sb.AppendLine();
                sb.AppendLine();
            }

            if (dosToCreate.Any())
            {
                sb.AppendLine(string.Format(doCreateHeader, string.Join(",\n", dosToCreate)));
                sb.AppendLine();
                sb.AppendLine();
            }

            if (fieldsToCreate.Any())
            {
                sb.AppendLine(string.Format(fieldCreateHeader, string.Join(",\n", fieldsToCreate)));
                sb.AppendLine();
                sb.AppendLine();
            }

            if (fieldUpdates.Any())
            {
                sb.AppendLine(string.Join("\n", fieldUpdates));
                sb.AppendLine();
                sb.AppendLine();
            }

            File.WriteAllText(outputFile, sb.ToString());
        }




















        public class rundownItem
        {
            public int PRODUCTION_ID { get; set; }
            public int PRODUCTION_SEASON { get; set; }
            public int PRODUCTION_ITEM { get; set; }
            public int ORDER_IN_PRODUCTION { get; set; }
            public string ELAPSED_TIME { get; set; }
            public string EpisodeCollectionId { get; set; }
        }

        public class segmentContainerData
        {
            public string DataObjectId { get; set; }
            public string CollectionId { get; set; }
            public string Collectionsilo { get; set; }
            public int sequence { get; set; }
            public string elapsedTime { get; set; }
            public string id { get; set; }
            public string video { get; set; }
            public string CreatedBy { get; set; }
            public string ModifiedBy { get; set; }
        }

        public class audio_contributor
        {
            public Guid DataObjectId { get; set; }
            public Guid CollectionId { get; set; }
            public Guid Collectionsilo { get; set; }

            public int? publishers_id { get; set; }
            public Guid contributor { get; set; }
            public int? guild_id { get; set; }
            public int? function_id { get; set; }
            public bool contracted { get; set; }
            public bool? copyrightOwner { get; set; }
            public int? perfRts_id { get; set; }
            public int? performanceClass_id { get; set; }

            public string CreatedBy { get; set; }
            public string ModifiedBy { get; set; }
        }

        public class audio_split
        {
            public Guid DataObjectId { get; set; }
            public Guid CollectionId { get; set; }
            public Guid Collectionsilo { get; set; }

            public int music_id { get; set; }
            public int participantId { get; set; }
            public int performanceClass_id { get; set; }
            public int publisher_id { get; set; }
            public int perf_rts_id { get; set; }
            public float? wrt_share { get; set; }
            public float? percentOwn { get; set; }
            public float? percent_us_perf { get; set; }
            public float? percent_intl_perf { get; set; }
            public float? percent_coll_mech { get; set; }
            public float? percent_pay_mech { get; set; }
            public float? percent_int_pty { get; set; }

            public string CreatedBy { get; set; }
            public string ModifiedBy { get; set; }
        }


        public class music_part_class_publisher
        {
            public int music_id { get; set; }
            public int performance_class_id { get; set; }
            public int participant_id { get; set; }
            public int publisher_id { get; set; }

            public int? guild_id { get; set; }
            public int? function_id { get; set; }

            public int? society_id { get; set; }
            public bool? copyright_owner { get; set; }
        }

        public class music_participant_class
        {
            public int music_id { get; set; }
            public int performance_class_id { get; set; }
            public int participant_id { get; set; }
        }




        public static string CreateSeason50Sql(string inputDataDb, string sserrTempDb, string sserrProdDb, string username)
        {
            sserr.Common.Config.LoadDevelopmentDefaults();

            var retSql = "START TRANSACTION;\n";

            using (var dataContext = new sserr.Common.DataContext())
            {
                var allEpisodesByDataObjectId = new Dictionary<Guid, Episode>();

                using (var conn = dataContext.Database.GetDbConnection())
                {
                    conn.Open();



                    var participantDictProdDb = new Dictionary<int, Guid>();

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = string.Format(@"

                            SELECT CAST(id AS UNSIGNED) as id, 
                                LOWER(CONCAT(
                                    MID(HEX(DataObjectId), 7,2),
                                    MID(HEX(DataObjectId), 5,2),
                                    MID(HEX(DataObjectId), 3,2),
                                    LEFT(HEX(DataObjectId), 2),'-',
                                    MID(HEX(DataObjectId), 11,2),
                                    MID(HEX(DataObjectId), 9,2),'-',
                                    MID(HEX(DataObjectId), 15,2),
                                    MID(HEX(DataObjectId), 13,2),'-',
                                    MID(HEX(DataObjectId), 17,4), '-', 
                                    RIGHT(HEX(DataObjectId), 12))) as `DataObjectId`
		                    FROM {0}.vwfx_participants 

                        ", sserrProdDb);

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                participantDictProdDb.Add(result.GetInt32(0), new Guid(result.GetString(1)));
                            }
                        }
                    }

                    var defaultSiloId = new Guid("7817cbdf-1de3-47b5-a952-c189b4a3a071");
                    var audio_contributor_collection_ids = new Dictionary<int, Tuple<Guid, Tuple<Guid, Guid>>>();
                    var audio_split_collection_ids = new Dictionary<int, Tuple<Guid, Tuple<Guid, Guid>>>();

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = string.Format(@"

                            SELECT CAST(id AS UNSIGNED) as id, 
                                LOWER(CONCAT(
                                    MID(HEX(DataObjectId), 7,2),
                                    MID(HEX(DataObjectId), 5,2),
                                    MID(HEX(DataObjectId), 3,2),
                                    LEFT(HEX(DataObjectId), 2),'-',
                                    MID(HEX(DataObjectId), 11,2),
                                    MID(HEX(DataObjectId), 9,2),'-',
                                    MID(HEX(DataObjectId), 15,2),
                                    MID(HEX(DataObjectId), 13,2),'-',
                                    MID(HEX(DataObjectId), 17,4), '-', 
                                    RIGHT(HEX(DataObjectId), 12))) as `DataObjectId`
		                    FROM {0}.vwfx_audio
                            WHERE id NOT IN (
	                            SELECT DISTINCT(id)
	                            FROM {1}.vfwx_audio_table
                            );

                        ", sserrTempDb, sserrProdDb);

                        cmd.CommandTimeout = int.MaxValue;
                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                if (!result.IsDBNull(1) && Guid.TryParse(result.GetString(1), out Guid dataObjectId))
                                {
                                    audio_contributor_collection_ids.Add(result.GetInt32(0), new Tuple<Guid, Tuple<Guid, Guid>>(dataObjectId, new Tuple<Guid, Guid>(defaultSiloId, Guid.NewGuid())));
                                    audio_split_collection_ids.Add(result.GetInt32(0), new Tuple<Guid, Tuple<Guid, Guid>>(dataObjectId, new Tuple<Guid, Guid>(defaultSiloId, Guid.NewGuid())));
                                }
                            }
                        }
                    }


                    var collectionCreateHeader = "INSERT INTO Collections (`silo`, `id`, `status`) VALUES {0};";
                    var collectionCreateProto = "(UNHEX('DFCB1778E31DB547A952C189B4A3A071'), UNHEX('{0}'), 1)";


                    var fieldCreateHeader = "INSERT INTO Fields ( `FieldTypeid`, `DataObjectid`, `id`, `value` ) VALUES\n {0};";
                    var fieldCreateProto = "( UNHEX('{0}'), UNHEX('{1}'), UNHEX('{2}'), {3} )";


                    var colls = new List<string>();
                    //var updates = new List<string>();
                    var fieldsToCreate = new List<string>();
                    foreach (var kvp in audio_contributor_collection_ids)
                    {
                        colls.Add(string.Format(collectionCreateProto, sserr.Common.DataContext.getGuidForMySql(kvp.Value.Item2.Item2)));

                        fieldsToCreate.Add(string.Format(fieldCreateProto, "7E98FFC2A391114F887092F977B3FCC1", sserr.Common.DataContext.getGuidForMySql(kvp.Value.Item1), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "'" + kvp.Value.Item2.Item1.ToString("D") + "_" + kvp.Value.Item2.Item2.ToString("D") + "'")); //fVideo
                        //updates.Add(string.Format(fieldUpdateProto, kvp.Value.Item2.Item1.ToString("D") + "_" + kvp.Value.Item2.Item2.ToString("D"), "7E98FFC2A391114F887092F977B3FCC1", sserr.Common.DataContext.getGuidForMySql(kvp.Value.Item1)));
                    }

                    foreach (var kvp in audio_split_collection_ids)
                    {
                        colls.Add(string.Format(collectionCreateProto, sserr.Common.DataContext.getGuidForMySql(kvp.Value.Item2.Item2)));

                        fieldsToCreate.Add(string.Format(fieldCreateProto, "A89B687F4F6111EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(kvp.Value.Item1), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "'" + kvp.Value.Item2.Item1.ToString("D") + "_" + kvp.Value.Item2.Item2.ToString("D") + "'")); //fVideo
                        //updates.Add(string.Format(fieldUpdateProto, kvp.Value.Item2.Item1.ToString("D") + "_" + kvp.Value.Item2.Item2.ToString("D"), "A89B687F4F6111EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(kvp.Value.Item1)));
                    }

                    retSql += "\n" + string.Format(collectionCreateHeader, "\n" + string.Join(",\n", colls));
                    //retSql += "\n\n" + string.Join("\n", updates);
                    retSql += "\n\n" + string.Format(fieldCreateHeader, string.Join(",\n", fieldsToCreate));





                    var splitData = getAudioSplitData(conn, inputDataDb, sserrTempDb, sserrProdDb, participantDictProdDb, username, audio_split_collection_ids);
                    retSql += "\n\n" + createAudioSplitsSql(splitData);

                    var contributorData = createAudioContributorData(conn, inputDataDb, sserrTempDb, sserrProdDb, participantDictProdDb, username, audio_contributor_collection_ids);
                    retSql += "\n\n" + createAudioContributorSql(contributorData);











                    /* var existingAudioGuidsById = new Dictionary<int, Guid>();

                     using (var cmd = conn.CreateCommand())
                     {
                         cmd.CommandText = string.Format(@"

                             SELECT CAST(id AS UNSIGNED) as id, 
                                 LOWER(CONCAT(
                                     MID(HEX(DataObjectId), 7,2),
                                     MID(HEX(DataObjectId), 5,2),
                                     MID(HEX(DataObjectId), 3,2),
                                     LEFT(HEX(DataObjectId), 2),'-',
                                     MID(HEX(DataObjectId), 11,2),
                                     MID(HEX(DataObjectId), 9,2),'-',
                                     MID(HEX(DataObjectId), 15,2),
                                     MID(HEX(DataObjectId), 13,2),'-',
                                     MID(HEX(DataObjectId), 17,4), '-', 
                                     RIGHT(HEX(DataObjectId), 12))) as `DataObjectId`
                             FROM {1}.vfwx_audio_table;

                         ", sserrTempDb, sserrProdDb);

                         cmd.CommandTimeout = int.MaxValue;
                         using (var result = cmd.ExecuteReader())
                         {
                             while (result.Read())
                             {
                                 if (!result.IsDBNull(1) && Guid.TryParse(result.GetString(1), out Guid dataObjectId))
                                 {
                                     existingAudioGuidsById.Add(result.GetInt32(0), dataObjectId);
                                 }
                             }
                         }
                     } */

                    var existingToNewAudioMapping = new Dictionary<Guid, Guid>();
                    var newToExistingAudioMapping = new Dictionary<Guid, Guid>();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = string.Format(@"

                            SELECT
                                LOWER(CONCAT(
                                    MID(HEX(a.DataObjectId), 7,2),
                                    MID(HEX(a.DataObjectId), 5,2),
                                    MID(HEX(a.DataObjectId), 3,2),
                                    LEFT(HEX(a.DataObjectId), 2),'-',
                                    MID(HEX(a.DataObjectId), 11,2),
                                    MID(HEX(a.DataObjectId), 9,2),'-',
                                    MID(HEX(a.DataObjectId), 15,2),
                                    MID(HEX(a.DataObjectId), 13,2),'-',
                                    MID(HEX(a.DataObjectId), 17,4), '-', 
                                    RIGHT(HEX(a.DataObjectId), 12))) as `ExistingDataObjectId`,
                                LOWER(CONCAT(
                                    MID(HEX(b.DataObjectId), 7,2),
                                    MID(HEX(b.DataObjectId), 5,2),
                                    MID(HEX(b.DataObjectId), 3,2),
                                    LEFT(HEX(b.DataObjectId), 2),'-',
                                    MID(HEX(b.DataObjectId), 11,2),
                                    MID(HEX(b.DataObjectId), 9,2),'-',
                                    MID(HEX(b.DataObjectId), 15,2),
                                    MID(HEX(b.DataObjectId), 13,2),'-',
                                    MID(HEX(b.DataObjectId), 17,4), '-', 
                                    RIGHT(HEX(b.DataObjectId), 12))) as `NewDataObjectId`
		                    FROM {1}.vfwx_audio_table a
                            INNER JOIN {0}.vwfx_audio b ON a.id = b.id;

                        ", sserrTempDb, sserrProdDb);

                        cmd.CommandTimeout = int.MaxValue;
                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                if (!result.IsDBNull(0) && Guid.TryParse(result.GetString(0), out Guid existingDataObjectId) &&
                                    !result.IsDBNull(1) && Guid.TryParse(result.GetString(1), out Guid newDataObjectId))
                                {
                                    existingToNewAudioMapping.Add(existingDataObjectId, newDataObjectId);
                                    newToExistingAudioMapping.Add(newDataObjectId, existingDataObjectId);
                                }
                            }
                        }
                    }


                    var fieldUpdateProto = "UPDATE Fields SET `value` = '{0}' WHERE FieldTypeid = UNHEX('{1}') AND DataObjectid = UNHEX('{2}');";
                    var updates = new List<string>();

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = string.Format(@"

                            SELECT
                                LOWER(CONCAT(
                                    MID(HEX(DataObjectId), 7,2),
                                    MID(HEX(DataObjectId), 5,2),
                                    MID(HEX(DataObjectId), 3,2),
                                    LEFT(HEX(DataObjectId), 2),'-',
                                    MID(HEX(DataObjectId), 11,2),
                                    MID(HEX(DataObjectId), 9,2),'-',
                                    MID(HEX(DataObjectId), 15,2),
                                    MID(HEX(DataObjectId), 13,2),'-',
                                    MID(HEX(DataObjectId), 17,4), '-', 
                                    RIGHT(HEX(DataObjectId), 12))) as `DataObjectId`,
                                LOWER(CONCAT(
                                    MID(HEX(audio), 7,2),
                                    MID(HEX(audio), 5,2),
                                    MID(HEX(audio), 3,2),
                                    LEFT(HEX(audio), 2),'-',
                                    MID(HEX(audio), 11,2),
                                    MID(HEX(audio), 9,2),'-',
                                    MID(HEX(audio), 15,2),
                                    MID(HEX(audio), 13,2),'-',
                                    MID(HEX(audio), 17,4), '-', 
                                    RIGHT(HEX(audio), 12))) as `AudioObjectId`
		                    FROM {0}.vwfx_audio_container;

                        ", sserrTempDb);

                        cmd.CommandTimeout = int.MaxValue;
                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                if (!result.IsDBNull(0) && Guid.TryParse(result.GetString(0), out Guid dataObjectId)
                                    && !result.IsDBNull(1) && Guid.TryParse(result.GetString(1), out Guid audioObjectId)
                                    && newToExistingAudioMapping.TryGetValue(audioObjectId, out Guid existingGuid))
                                {
                                    updates.Add(string.Format(fieldUpdateProto, existingGuid.ToString("D"), "DB8AA96D2EB6B74FBB01793A8CF1A8BB", sserr.Common.DataContext.getGuidForMySql(dataObjectId)));
                                }
                            }
                        }
                    }


                    retSql += "\n\n" + string.Join("\n", updates);










                    var rundownItemList = new List<rundownItem>();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = string.Format(@"

                                SELECT rd.PRODUCTION_ID, rd.PRODUCTION_SEASON, rd.PRODUCTION_ITEM, rd.ORDER_IN_PRODUCTION, rd.ELAPSED_TIME, HEX(tesdoi.CollectionId)
                                FROM {0}.rundown rd
                                INNER JOIN (
                                    SELECT PRODUCTION_ID, CollectionId 
                                    FROM {0}.temp_episode_segment_dataObject_ids 
                                    GROUP BY PRODUCTION_ID, CollectionId
                                ) as tesdoi ON rd.PRODUCTION_ID = tesdoi.PRODUCTION_ID
                                WHERE rd.production_season != 50
                                ORDER BY CAST( rd.rundown_id AS UNSIGNED ), CAST( rd.order_in_production AS UNSIGNED );

                        ", inputDataDb);

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                rundownItemList.Add(new rundownItem()
                                {
                                    PRODUCTION_ID = result.GetInt32(0),
                                    PRODUCTION_SEASON = result.GetInt32(1),
                                    PRODUCTION_ITEM = result.GetInt32(2),
                                    ORDER_IN_PRODUCTION = result.GetInt32(3),
                                    ELAPSED_TIME = result.GetString(4),
                                    EpisodeCollectionId = result.GetString(5)
                                });
                            }
                        }
                    }

                    var missingProductionItemsResults = new List<Tuple<string, string>>();

                    using (var cmd = conn.CreateCommand())
                    {
                        var missingProductionItems = new List<string>();

                        foreach (var rundownItem in rundownItemList)
                        {
                            missingProductionItems.Add(string.Format("'{0:00}-{1:0000}'", rundownItem.PRODUCTION_SEASON, rundownItem.PRODUCTION_ITEM));
                        }

                        var distinctMissingProductionItems = missingProductionItems.Distinct();

                        cmd.CommandText = string.Format(@"

                                SELECT
                                LOWER(CONCAT(
                                    MID(HEX(DataObjectId), 7,2),
                                    MID(HEX(DataObjectId), 5,2),
                                    MID(HEX(DataObjectId), 3,2),
                                    LEFT(HEX(DataObjectId), 2),'-',
                                    MID(HEX(DataObjectId), 11,2),
                                    MID(HEX(DataObjectId), 9,2),'-',
                                    MID(HEX(DataObjectId), 15,2),
                                    MID(HEX(DataObjectId), 13,2),'-',
                                    MID(HEX(DataObjectId), 17,4), '-', 
                                    RIGHT(HEX(DataObjectId), 12))) as `DataObjectId`,
                                id
                                FROM {0}.vfwx_segments_table
                                WHERE id IN ( {1} )

                        ", sserrProdDb, string.Join(",", distinctMissingProductionItems));

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                missingProductionItemsResults.Add(new Tuple<string, string>(result.GetString(0), result.GetString(1)));
                            }
                        }

                        /*var missIds = new List<string>();
                        foreach (var id in distinctMissingProductionItems)
                        {
                            var fod = missingProductionItemsResults.Where(e => e.Item2 == id.Replace("'", "")).FirstOrDefault();

                            if (fod == null)
                            {
                                missIds.Add(id);
                            }
                        }*/
                    }

                    var newSegmentContainers = new List<segmentContainerData>();

                    foreach (var ri in rundownItemList)
                    {
                        var prodId = string.Format("{0:00}-{1:0000}", ri.PRODUCTION_SEASON, ri.PRODUCTION_ITEM);

                        var videoIdTuple = missingProductionItemsResults.Where(e => e.Item2 == prodId).FirstOrDefault();

                        if (videoIdTuple != null)
                        {
                            newSegmentContainers.Add(new segmentContainerData()
                            {
                                DataObjectId = sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()),
                                CollectionId = ri.EpisodeCollectionId,
                                Collectionsilo = "DFCB1778E31DB547A952C189B4A3A071",
                                sequence = ri.ORDER_IN_PRODUCTION,
                                elapsedTime = ri.ELAPSED_TIME,
                                id = "",
                                video = videoIdTuple.Item1,
                                CreatedBy = username,
                                ModifiedBy = username
                            });
                        }
                    }

                    retSql += "\n" + createSegmentContainerSql(newSegmentContainers);



                    var participantDictTempDb = new Dictionary<int, Guid>();

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = string.Format(@"

                            SELECT CAST(id AS UNSIGNED) as id, 
                                LOWER(CONCAT(
                                    MID(HEX(DataObjectId), 7,2),
                                    MID(HEX(DataObjectId), 5,2),
                                    MID(HEX(DataObjectId), 3,2),
                                    LEFT(HEX(DataObjectId), 2),'-',
                                    MID(HEX(DataObjectId), 11,2),
                                    MID(HEX(DataObjectId), 9,2),'-',
                                    MID(HEX(DataObjectId), 15,2),
                                    MID(HEX(DataObjectId), 13,2),'-',
                                    MID(HEX(DataObjectId), 17,4), '-', 
                                    RIGHT(HEX(DataObjectId), 12))) as `DataObjectId`
		                    FROM {0}.vwfx_participants 

                        ", sserrTempDb);

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                participantDictTempDb.Add(result.GetInt32(0), new Guid(result.GetString(1)));
                            }
                        }
                    }











                    var participantMappings = new Dictionary<Guid, Guid>();

                    foreach (var kvp in participantDictTempDb)
                    {
                        if (participantDictProdDb.TryGetValue(kvp.Key, out Guid prodValue))
                        {
                            participantMappings.Add(kvp.Value, prodValue);
                        }
                        else
                        {
                            participantMappings.Add(kvp.Value, kvp.Value);
                            //participants to add to db
                        }
                    }

                    //1D9E51B4420E11EABF57129D27A4875A  audio_contributor       contributor
                    var audio_contributor_dict = GetParticipantFieldDict(conn, sserrTempDb, "1D9E51B4420E11EABF57129D27A4875A");
                    retSql += "\n" + UpdateParticipants("1D9E51B4420E11EABF57129D27A4875A", participantMappings, audio_contributor_dict);

                    //62A6B1364EA311EABF57129D27A4875A  audio_splits            participantId
                    var audio_splits_dict = GetParticipantFieldDict(conn, sserrTempDb, "62A6B1364EA311EABF57129D27A4875A");
                    retSql += "\n" + UpdateParticipants("62A6B1364EA311EABF57129D27A4875A", participantMappings, audio_splits_dict);

                    //EED27E7A8758524FB031846290EC4981  participant_container   participant
                    var participant_container_dict = GetParticipantFieldDict(conn, sserrTempDb, "EED27E7A8758524FB031846290EC4981");
                    retSql += "\n" + UpdateParticipants("EED27E7A8758524FB031846290EC4981", participantMappings, participant_container_dict);

                    //5838CEF4BAC711E9BF57129D27A4875A  talent                  profile
                    var talent_dict = GetParticipantFieldDict(conn, sserrTempDb, "5838CEF4BAC711E9BF57129D27A4875A");
                    retSql += "\n" + UpdateParticipants("5838CEF4BAC711E9BF57129D27A4875A", participantMappings, talent_dict);
                }
            }

            return retSql + "\nCOMMIT;";
        }



        private static string createSegmentContainerSql(List<segmentContainerData> data)
        {
            var doCreateHeader = "INSERT INTO DataObjects ( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` ) VALUES\n {0};";
            var doCreateProto = "(UNHEX('{0}'), UNHEX('{1}'), 1, UNHEX('{2}'), UNHEX('{3}'), '{4}', utc_timestamp(), '{5}', utc_timestamp())";
            var fieldCreateHeader = "INSERT INTO Fields ( `FieldTypeid`, `DataObjectid`, `id`, `value` ) VALUES\n {0};";
            var fieldCreateProto = "( UNHEX('{0}'), UNHEX('{1}'), UNHEX('{2}'), {3} )";

            var doObjectsToCreate = new List<string>();
            var fieldsToCreate = new List<string>();

            foreach (var scd in data)
            {
                doObjectsToCreate.Add(string.Format(doCreateProto, scd.DataObjectId, "D84E44D8DCBC484FA664BD513030E323", scd.CollectionId, scd.Collectionsilo, scd.CreatedBy, scd.ModifiedBy));
                fieldsToCreate.Add(string.Format(fieldCreateProto, "BCDF57700CCC5941969D7F7F023E3277", scd.DataObjectId, sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "'" + scd.sequence + "'")); //fSequence
                fieldsToCreate.Add(string.Format(fieldCreateProto, "BED83305EE31CB4C937CA2EC668FD4C5", scd.DataObjectId, sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "'" + scd.elapsedTime + "'")); //fElapsedTime
                fieldsToCreate.Add(string.Format(fieldCreateProto, "CE82DAFE3D83154490B7A3E558C39663", scd.DataObjectId, sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "NULL")); //fId
                fieldsToCreate.Add(string.Format(fieldCreateProto, "FCF38A5D8F24DE45999F4B696ED146A6", scd.DataObjectId, sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "'" + scd.video + "'")); //fVideo
            }

            return "\n" + string.Format(doCreateHeader, string.Join(",\n", doObjectsToCreate)) +
                                                  string.Format(fieldCreateHeader, string.Join(",\n", fieldsToCreate));
        }




        private static string UpdateParticipants(string fieldTypeId, Dictionary<Guid, Guid> participantMappings, Dictionary<Guid, Guid> fieldMappings)
        {
            var retSql = string.Empty;

            foreach (var kvp in fieldMappings)
            {
                retSql += "\n" + UpdateParticipant(participantMappings[kvp.Value].ToString("D"), fieldTypeId, sserr.Common.DataContext.getGuidForMySql(kvp.Key));
            }

            return retSql;
        }

        private static string UpdateParticipant(string val, string fieldTypeId, string dataObjectId)
        {
            var updateProto = "\nUPDATE `Fields` SET `value` = '{0}' WHERE `FieldTypeid` = UNHEX('{1}') AND `DataObjectid` = UNHEX('{2}');";

            return "\n" + string.Format(updateProto, val, fieldTypeId, dataObjectId);
        }




        private static Dictionary<Guid, Guid> GetParticipantFieldDict(System.Data.Common.DbConnection conn, string databaseName, string fieldType)
        {
            var fieldsDict = new Dictionary<Guid, Guid>();

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = string.Format(@"

                            SELECT 
	                            LOWER(CONCAT(
		                            MID(HEX(DataObjectId), 7,2),
		                            MID(HEX(DataObjectId), 5,2),
		                            MID(HEX(DataObjectId), 3,2),
		                            LEFT(HEX(DataObjectId), 2),'-',
		                            MID(HEX(DataObjectId), 11,2),
		                            MID(HEX(DataObjectId), 9,2),'-',
		                            MID(HEX(DataObjectId), 15,2),
		                            MID(HEX(DataObjectId), 13,2),'-',
		                            MID(HEX(DataObjectId), 17,4), '-', 
		                            RIGHT(HEX(DataObjectId), 12))) as `DataObjectId`,
                            `value`
                            FROM {0}.`Fields`
                            WHERE `FieldTypeId` = UNHEX('{1}'); 

                        ", databaseName, fieldType);

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        if (!result.IsDBNull(0) && Guid.TryParse(result.GetString(0), out Guid dataObjectGuid) &&
                            !result.IsDBNull(1) && Guid.TryParse(result.GetString(1), out Guid participantGuid))
                        {
                            fieldsDict.Add(dataObjectGuid, participantGuid);
                        }
                    }
                }
            }

            return fieldsDict;
        }




        private static List<audio_contributor> createAudioContributorData(System.Data.Common.DbConnection conn, string inputDataDb, string sserrTempDb, string sserrProdDb, Dictionary<int, Guid> participantsById, string username, Dictionary<int, Tuple<Guid, Tuple<Guid, Guid>>> audioContributorCollectionIds)
        {
            var retList = new List<audio_contributor>();





            var existingAudioIds = new Dictionary<int, Guid>();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = string.Format(@"

                            SELECT LOWER(CONCAT(
		                            MID(HEX(DataObjectId), 7,2),
		                            MID(HEX(DataObjectId), 5,2),
		                            MID(HEX(DataObjectId), 3,2),
		                            LEFT(HEX(DataObjectId), 2),'-',
		                            MID(HEX(DataObjectId), 11,2),
		                            MID(HEX(DataObjectId), 9,2),'-',
		                            MID(HEX(DataObjectId), 15,2),
		                            MID(HEX(DataObjectId), 13,2),'-',
		                            MID(HEX(DataObjectId), 17,4), '-', 
		                            RIGHT(HEX(DataObjectId), 12))) as `DataObjectId`, id
                            FROM {0}.vfwx_audio_table
                            WHERE id IN (
                            	SELECT DISTINCT(id)
                            	FROM {1}.vfwx_audio_table
                            );

                        ", sserrProdDb, sserrTempDb);

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        if (!result.IsDBNull(0) && Guid.TryParse(result.GetString(0), out Guid dataObjectGuid) &&
                            !result.IsDBNull(1) && int.TryParse(result.GetString(1), out int audioId))
                        {
                            existingAudioIds.Add(audioId, dataObjectGuid);
                        }
                    }
                }
            }




            var new_music_participant_class = new List<music_participant_class>();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = string.Format(@"

                            SELECT 
	                            MUSIC_ID,
	                            PERFORMANCE_CLASS_ID,
	                            PARTICIPANT_ID
                            FROM {0}.music_participant_class
                            WHERE MUSIC_ID NOT IN (
                                SELECT DISTINCT(id)
                            	FROM {1}.vfwx_audio_table
                            );

                        ", inputDataDb, sserrProdDb);

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        new_music_participant_class.Add(new music_participant_class()
                        {
                            music_id = result.GetInt32(0),
                            performance_class_id = result.GetInt32(1),
                            participant_id = result.GetInt32(2)
                        });
                    }
                }
            }


            var new_music_part_class_publisher = new List<music_part_class_publisher>();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = string.Format(@"

                            SELECT 
	                            mpcp.MUSIC_ID,
	                            mpcp.PERFORMANCE_CLASS_ID,
                                mpcp.PARTICIPANT_ID,
                                mpcp.PUBLISHER_ID,
                                ( SELECT kvp.`key` FROM {1}.KeyValuePair kvp WHERE kvp.setId = UNHEX('CCD0148D420F11EABF57129D27A4875A') AND kvp.`value` = mpcp.SOCIETY ),
                                mpcp.COPYRIGHT_OWNER,
                                NULL,
                                ( SELECT kvp.`key` FROM {1}.KeyValuePair kvp WHERE kvp.setId = UNHEX('2AD77C16BED711E9BF57129D27A4875A') AND kvp.`value` = ( SELECT kvp.`value` FROM {1}.KeyValuePair kvp WHERE kvp.setId = UNHEX('E6EFC2D9CE8C11E9BF57129D27A4875A') AND kvp.`key` = mpcp.PERFORMANCE_CLASS_ID ))
                            FROM {0}.music_part_class_publisher mpcp
                            WHERE mpcp.MUSIC_ID NOT IN (
                                SELECT DISTINCT(id)
                            	FROM {1}.vfwx_audio_table
                            );

                        ", inputDataDb, sserrProdDb);

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        bool? copyright_owner = null;

                        if (!result.IsDBNull(5))
                        {
                            var s = result.GetString(5).Trim().ToUpper();

                            if (s == "Y")
                            {
                                copyright_owner = true;
                            }
                            else if (s == "N")
                            {
                                copyright_owner = false;
                            }
                        }

                        int? society_id = null;
                        if (!result.IsDBNull(4) && int.TryParse(result.GetString(4), out int si))
                        {
                            society_id = si;
                        }

                        int? guild_id = null;
                        if (!result.IsDBNull(6) && int.TryParse(result.GetString(6), out int gi))
                        {
                            guild_id = gi;
                        }

                        int? function_id = null;
                        if (!result.IsDBNull(7) && int.TryParse(result.GetString(7), out int fi))
                        {
                            function_id = fi;
                        }

                        new_music_part_class_publisher.Add(new music_part_class_publisher()
                        {
                            music_id = result.GetInt32(0),
                            performance_class_id = result.GetInt32(1),
                            participant_id = result.GetInt32(2),
                            publisher_id = result.GetInt32(3),
                            society_id = society_id,
                            copyright_owner = copyright_owner,
                            guild_id = guild_id,
                            function_id = function_id
                        });
                    }
                }
            }

            foreach (var mpc in new_music_participant_class)
            {
                if (audioContributorCollectionIds.ContainsKey(mpc.music_id))
                {
                    retList.Add(new audio_contributor()
                    {
                        DataObjectId = Guid.NewGuid(),

                        Collectionsilo = audioContributorCollectionIds[mpc.music_id].Item2.Item1,
                        CollectionId = audioContributorCollectionIds[mpc.music_id].Item2.Item2,

                        publishers_id = null,
                        contributor = participantsById[mpc.participant_id],
                        guild_id = null,
                        function_id = null,
                        contracted = true,
                        copyrightOwner = null,
                        perfRts_id = null,
                        performanceClass_id = mpc.performance_class_id,

                        CreatedBy = username,
                        ModifiedBy = username
                    });
                }
                else
                {
                    Console.WriteLine(mpc.music_id + " not found in audioContributorCollectionIds");
                }
            }

            foreach (var mpcp in new_music_part_class_publisher)
            {
                if (audioContributorCollectionIds.ContainsKey(mpcp.music_id))
                {
                    retList.Add(new audio_contributor()
                    {
                        DataObjectId = Guid.NewGuid(),

                        Collectionsilo = audioContributorCollectionIds[mpcp.music_id].Item2.Item1,
                        CollectionId = audioContributorCollectionIds[mpcp.music_id].Item2.Item2,

                        publishers_id = mpcp.publisher_id,
                        contributor = participantsById[mpcp.participant_id],
                        guild_id = mpcp.guild_id,
                        function_id = mpcp.function_id,
                        contracted = true,
                        copyrightOwner = mpcp.copyright_owner,
                        perfRts_id = mpcp.society_id,
                        performanceClass_id = mpcp.performance_class_id,

                        CreatedBy = username,
                        ModifiedBy = username
                    });
                }
                else
                {
                    Console.WriteLine(mpcp.music_id + " not found in audioContributorCollectionIds");
                }
            }

























            return retList;
        }

        private static string createAudioContributorSql(List<audio_contributor> data)
        {
            var doCreateHeader = "INSERT INTO DataObjects ( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` ) VALUES\n {0};";
            var doCreateProto = "(UNHEX('{0}'), UNHEX('{1}'), 1, UNHEX('{2}'), UNHEX('{3}'), '{4}', utc_timestamp(), '{5}', utc_timestamp())";
            var fieldCreateHeader = "INSERT INTO Fields ( `FieldTypeid`, `DataObjectid`, `id`, `value` ) VALUES\n {0};";
            var fieldCreateProto = "( UNHEX('{0}'), UNHEX('{1}'), UNHEX('{2}'), {3} )";

            var doObjectsToCreate = new List<string>();
            var fieldsToCreate = new List<string>();

            foreach (var ac in data)
            {
                doObjectsToCreate.Add(string.Format(doCreateProto, sserr.Common.DataContext.getGuidForMySql(ac.DataObjectId), "185EB80A420F11EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(ac.CollectionId), sserr.Common.DataContext.getGuidForMySql(ac.Collectionsilo), ac.CreatedBy, ac.ModifiedBy));
                fieldsToCreate.Add(string.Format(fieldCreateProto, "073DA165421111EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(ac.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), ac.publishers_id.HasValue ? "'" + ac.publishers_id.Value.ToString() + "'" : "NULL")); //fPublishers
                fieldsToCreate.Add(string.Format(fieldCreateProto, "1D9E51B4420E11EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(ac.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "'" + ac.contributor.ToString("D") + "'")); //fContributor
                fieldsToCreate.Add(string.Format(fieldCreateProto, "45C5D5CF51D311EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(ac.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), ac.guild_id.HasValue ? "'" + ac.guild_id.Value.ToString() + "'" : "NULL")); //fGuild
                fieldsToCreate.Add(string.Format(fieldCreateProto, "6AA7982A420E11EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(ac.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), ac.function_id.HasValue ? "'" + ac.function_id.Value.ToString() + "'" : "NULL")); //fFunction
                fieldsToCreate.Add(string.Format(fieldCreateProto, "71AEC5524E9011EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(ac.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "'" + (ac.contracted ? "true" : "false") + "'")); //fContracted
                fieldsToCreate.Add(string.Format(fieldCreateProto, "78930647444B11EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(ac.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), ac.copyrightOwner.HasValue ? "'" + (ac.copyrightOwner.Value ? "Y" : "N") + "'" : "NULL")); //fCopyrightOwner
                fieldsToCreate.Add(string.Format(fieldCreateProto, "832D0F74420E11EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(ac.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), ac.perfRts_id.HasValue ? "'" + ac.perfRts_id.Value.ToString() + "'" : "NULL")); //fPerfRts
                fieldsToCreate.Add(string.Format(fieldCreateProto, "926846FC6ACD11EAA41E121E89D0A793", sserr.Common.DataContext.getGuidForMySql(ac.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), ac.performanceClass_id.HasValue ? "'" + ac.performanceClass_id + "'" : "NULL")); //fPerformanceClass


                /*  LEFT OUTER JOIN `Fields` fPublishers ON fPublishers.FieldTypeid = UNHEX('073DA165421111EABF57129D27A4875A') and fPublishers.DataObjectid = dataObjs.id
                    LEFT OUTER JOIN `Fields` fContributor ON fContributor.FieldTypeid = UNHEX('1D9E51B4420E11EABF57129D27A4875A') and fContributor.DataObjectid = dataObjs.id
                    LEFT OUTER JOIN `Fields` fGuild ON fGuild.FieldTypeid = UNHEX('45C5D5CF51D311EABF57129D27A4875A') and fGuild.DataObjectid = dataObjs.id
                    LEFT OUTER JOIN `Fields` fFunction ON fFunction.FieldTypeid = UNHEX('6AA7982A420E11EABF57129D27A4875A') and fFunction.DataObjectid = dataObjs.id
                    LEFT OUTER JOIN `Fields` fContracted ON fContracted.FieldTypeid = UNHEX('71AEC5524E9011EABF57129D27A4875A') and fContracted.DataObjectid = dataObjs.id
                    LEFT OUTER JOIN `Fields` fCopyrightOwner ON fCopyrightOwner.FieldTypeid = UNHEX('78930647444B11EABF57129D27A4875A') and fCopyrightOwner.DataObjectid = dataObjs.id
                    LEFT OUTER JOIN `Fields` fPerfRts ON fPerfRts.FieldTypeid = UNHEX('832D0F74420E11EABF57129D27A4875A') and fPerfRts.DataObjectid = dataObjs.id
                    LEFT OUTER JOIN `Fields` fPerformanceClass ON fPerformanceClass.FieldTypeid = UNHEX('926846FC6ACD11EAA41E121E89D0A793') and fPerformanceClass.DataObjectid = dataObjs.id
                */
            }

            return string.Format(doCreateHeader, string.Join(",\n", doObjectsToCreate)) + "\n\n" +
                                                  string.Format(fieldCreateHeader, string.Join(",\n", fieldsToCreate));
        }



        private static List<audio_split> getAudioSplitData(System.Data.Common.DbConnection conn, string inputDataDb, string sserrTempDb, string sserrProdDb, Dictionary<int, Guid> participantsById, string username, Dictionary<int, Tuple<Guid, Tuple<Guid, Guid>>> audioSplitCollectionIds)
        {
            var retList = new List<audio_split>();






            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = string.Format(@"

                            SELECT 
                              `MUSIC_ID`,
                              `PARTICIPANT_ID`,
                              `PERFORMANCE_CLASS_ID`,
                              `PUBLISHER_ID`,
                              0 as `perf_rts_id`,
                              `WRITER_SHARE`,
                              `OWNERSHIP_PERCENT`,
                              `US_PERF_COLLECTION_PERCENT`,
                              `INTL_PERF_COLLECTION_PERCENT`,
                              `MECH_COLLECTION_PERCENT`,
                              `MECH_PAYMENT_PERCENT`,
                              `INT_PTY`
                            FROM {0}.music_splits
                            WHERE MUSIC_ID NOT IN (
                            	SELECT DISTINCT(id)
                            	FROM {1}.vfwx_audio_table
                            );

                        ", inputDataDb, sserrProdDb);

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        float? wrt_share = null;
                        float? percentOwn = null;
                        float? percent_us_perf = null;
                        float? percent_intl_perf = null;
                        float? percent_coll_mech = null;
                        float? percent_pay_mech = null;
                        float? percent_int_pty = null;

                        if (!result.IsDBNull(5) && float.TryParse(result.GetString(5), out float wrts))
                        {
                            wrt_share = wrts;
                        }

                        if (!result.IsDBNull(6) && float.TryParse(result.GetString(6), out float po))
                        {
                            percentOwn = po;
                        }

                        if (!result.IsDBNull(7) && float.TryParse(result.GetString(7), out float pup))
                        {
                            percent_us_perf = pup;
                        }

                        if (!result.IsDBNull(8) && float.TryParse(result.GetString(8), out float pip))
                        {
                            percent_intl_perf = pip;
                        }

                        if (!result.IsDBNull(9) && float.TryParse(result.GetString(9), out float pcm))
                        {
                            percent_coll_mech = pcm;
                        }

                        if (!result.IsDBNull(10) && float.TryParse(result.GetString(10), out float ppm))
                        {
                            percent_pay_mech = ppm;
                        }

                        if (!result.IsDBNull(11) && float.TryParse(result.GetString(11), out float piy))
                        {
                            percent_int_pty = piy;
                        }

                        var music_id = result.GetInt32(0);
                        if (audioSplitCollectionIds.ContainsKey(music_id))
                        {
                            retList.Add(new audio_split()
                            {
                                DataObjectId = Guid.NewGuid(),

                                Collectionsilo = audioSplitCollectionIds[music_id].Item2.Item1,
                                CollectionId = audioSplitCollectionIds[music_id].Item2.Item2,

                                music_id = music_id,
                                participantId = result.GetInt32(1),
                                performanceClass_id = result.GetInt32(2),
                                publisher_id = result.GetInt32(3),
                                perf_rts_id = result.GetInt32(4),

                                wrt_share = wrt_share,
                                percentOwn = percentOwn,
                                percent_us_perf = percent_us_perf,
                                percent_intl_perf = percent_intl_perf,
                                percent_coll_mech = percent_coll_mech,
                                percent_pay_mech = percent_pay_mech,
                                percent_int_pty = percent_int_pty,

                                CreatedBy = username,
                                ModifiedBy = username
                            });
                        }
                        else
                        {
                            Console.WriteLine(music_id + " not found in audioSplitCollectionIds");
                        }
                    }
                }
            }










            return retList;
        }





        private static string createAudioSplitsSql(List<audio_split> data)
        {
            var doCreateHeader = "INSERT INTO DataObjects ( `id`, `templateId`, `status`, `Collectionid`, `Collectionsilo`, `CreatedBy`, `Created`, `ModifiedBy`, `Modified` ) VALUES\n {0};";
            var doCreateProto = "(UNHEX('{0}'), UNHEX('{1}'), 1, UNHEX('{2}'), UNHEX('{3}'), '{4}', utc_timestamp(), '{5}', utc_timestamp())";
            var fieldCreateHeader = "INSERT INTO Fields ( `FieldTypeid`, `DataObjectid`, `id`, `value` ) VALUES\n {0};";
            var fieldCreateProto = "( UNHEX('{0}'), UNHEX('{1}'), UNHEX('{2}'), {3} )";

            var doObjectsToCreate = new List<string>();
            var fieldsToCreate = new List<string>();

            foreach (var aspl in data)
            {
                doObjectsToCreate.Add(string.Format(doCreateProto, sserr.Common.DataContext.getGuidForMySql(aspl.DataObjectId), "1DE1996F4E9911EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(aspl.CollectionId), sserr.Common.DataContext.getGuidForMySql(aspl.Collectionsilo), aspl.CreatedBy, aspl.ModifiedBy));
                fieldsToCreate.Add(string.Format(fieldCreateProto, "5B64237E4EA311EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(aspl.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "'" + aspl.music_id.ToString() + "'")); //fId
                fieldsToCreate.Add(string.Format(fieldCreateProto, "62A6B1364EA311EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(aspl.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "'" + aspl.participantId.ToString() + "'")); //fParticipantId
                fieldsToCreate.Add(string.Format(fieldCreateProto, "68B45C524EA311EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(aspl.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "'" + aspl.performanceClass_id.ToString() + "'")); //fPerformanceClass
                fieldsToCreate.Add(string.Format(fieldCreateProto, "BE773185535911EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(aspl.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "'" + aspl.publisher_id.ToString() + "'")); //fPublisher
                fieldsToCreate.Add(string.Format(fieldCreateProto, "6EDE64184EA311EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(aspl.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), "'" + aspl.perf_rts_id.ToString() + "'")); //fPerf_rts
                fieldsToCreate.Add(string.Format(fieldCreateProto, "77ABBB2C4EA311EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(aspl.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), aspl.wrt_share.HasValue ? "'" + aspl.wrt_share.Value.ToString("N2") + "'" : "NULL")); //fWrt_share
                fieldsToCreate.Add(string.Format(fieldCreateProto, "7E5C21FF4EA311EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(aspl.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), aspl.percentOwn.HasValue ? "'" + aspl.percentOwn.Value.ToString("N2") + "'" : "NULL")); //fPercentOwn
                fieldsToCreate.Add(string.Format(fieldCreateProto, "8786EA7A4EA311EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(aspl.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), aspl.percent_us_perf.HasValue ? "'" + aspl.percent_us_perf.Value.ToString("N2") + "'" : "NULL")); //fPercent_us_perf
                fieldsToCreate.Add(string.Format(fieldCreateProto, "8E63D32A4EA311EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(aspl.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), aspl.percent_intl_perf.HasValue ? "'" + aspl.percent_intl_perf.Value.ToString("N2") + "'" : "NULL")); //fPercent_intl_perf
                fieldsToCreate.Add(string.Format(fieldCreateProto, "999604684EA311EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(aspl.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), aspl.percent_coll_mech.HasValue ? "'" + aspl.percent_coll_mech.Value.ToString("N2") + "'" : "NULL")); //fPercent_coll_mech
                fieldsToCreate.Add(string.Format(fieldCreateProto, "A0B5732B4EA311EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(aspl.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), aspl.percent_pay_mech.HasValue ? "'" + aspl.percent_pay_mech.Value.ToString("N2") + "'" : "NULL")); //fPercent_pay_mech
                fieldsToCreate.Add(string.Format(fieldCreateProto, "A81722404EA311EABF57129D27A4875A", sserr.Common.DataContext.getGuidForMySql(aspl.DataObjectId), sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()), aspl.percent_int_pty.HasValue ? "'" + aspl.percent_int_pty.Value.ToString("N2") + "'" : "NULL")); //fPercent_int_pty


                /*  
                    LEFT OUTER JOIN `Fields` fId ON fId.FieldTypeid = UNHEX('5B64237E4EA311EABF57129D27A4875A') and fId.DataObjectid = dataObjs.id 
                    LEFT OUTER JOIN `Fields` fParticipantId ON fParticipantId.FieldTypeid = UNHEX('62A6B1364EA311EABF57129D27A4875A') and fParticipantId.DataObjectid = dataObjs.id
                    LEFT OUTER JOIN `Fields` fPerformanceClass ON fPerformanceClass.FieldTypeid = UNHEX('68B45C524EA311EABF57129D27A4875A') and fPerformanceClass.DataObjectid = dataObjs.id
                    LEFT OUTER JOIN `Fields` fPublisher ON fPublisher.FieldTypeid = UNHEX('BE773185535911EABF57129D27A4875A') and fPublisher.DataObjectid = dataObjs.id
                    LEFT OUTER JOIN `Fields` fPerf_rts ON fPerf_rts.FieldTypeid = UNHEX('6EDE64184EA311EABF57129D27A4875A') and fPerf_rts.DataObjectid = dataObjs.id
                    LEFT OUTER JOIN `Fields` fWrt_share ON fWrt_share.FieldTypeid = UNHEX('77ABBB2C4EA311EABF57129D27A4875A') and fWrt_share.DataObjectid = dataObjs.id
                    LEFT OUTER JOIN `Fields` fPercentOwn ON fPercentOwn.FieldTypeid = UNHEX('7E5C21FF4EA311EABF57129D27A4875A') and fPercentOwn.DataObjectid = dataObjs.id
                    LEFT OUTER JOIN `Fields` fPercent_us_perf ON fPercent_us_perf.FieldTypeid = UNHEX('8786EA7A4EA311EABF57129D27A4875A') and fPercent_us_perf.DataObjectid = dataObjs.id
                    LEFT OUTER JOIN `Fields` fPercent_intl_perf ON fPercent_intl_perf.FieldTypeid = UNHEX('8E63D32A4EA311EABF57129D27A4875A') and fPercent_intl_perf.DataObjectid = dataObjs.id
                    LEFT OUTER JOIN `Fields` fPercent_coll_mech ON fPercent_coll_mech.FieldTypeid = UNHEX('999604684EA311EABF57129D27A4875A') and fPercent_coll_mech.DataObjectid = dataObjs.id
                    LEFT OUTER JOIN `Fields` fPercent_pay_mech ON fPercent_pay_mech.FieldTypeid = UNHEX('A0B5732B4EA311EABF57129D27A4875A') and fPercent_pay_mech.DataObjectid = dataObjs.id
                    LEFT OUTER JOIN `Fields` fPercent_int_pty ON fPercent_int_pty.FieldTypeid = UNHEX('A81722404EA311EABF57129D27A4875A') and fPercent_int_pty.DataObjectid = dataObjs.id
                */
            }

            return "\n" + string.Format(doCreateHeader, string.Join(",\n", doObjectsToCreate)) + "\n\n" +
                                                  string.Format(fieldCreateHeader, string.Join(",\n", fieldsToCreate));
        }
    }
}
