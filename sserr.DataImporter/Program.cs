using sserr.Common;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace sserr.DataImporter
{
    class Program
    {
        static void Main(string[] args)
        {
            Config.LoadDevelopmentDefaults();
            // sserr.SearchProvider.Handler handler = new SearchProvider.Handler();

            //var res = handler.DirectSearch(new Guid("c6dc1939-98ed-49d6-a392-ae80d35958cc"), new string[] { "Monster" });

            //handler.EnsureSetup();
            //handler.IndexAll();
            //handler.Index(new Guid("be63ebae-e7d8-4f99-a774-9bacae9db4f8"));

            var sql = Admin.GetSqlScripts();
            sql.Wait();

            var sql2 = sql.Result;

            using (var dataContext = new DataContext())
            {
                //var folderId = DataContext.ConvertGuidForMySql(new Guid("37f2ab1b-3b64-4c90-9359-79b0cb153dee"));
                //var parentFolderId = DataContext.ConvertGuidForMySql(new Guid("9add8353-da65-4a25-803b-f26792d47ad9"));

                //Console.WriteLine(folderId + " " + parentFolderId);
                //var functionDescs = dataContext.GetFunctionDescriptions("2761");
                //var paycodes = dataContext.GetPaycodeRelations("ACTOR");

                //var i = 2;
                //var summary = dataContext.GetSummary(new Guid("2f29a19c-fb3a-e911-87c2-16d08b958a12"));//"5c789f9c-fb3a-e911-87c2-16d08b958a12"));
                //var summary = dataContext.GetSummary(new Guid("22e59e9c-fb3a-e911-87c2-16d08b958a12"));

                /*var directory = "/Users/dan/Desktop/sserr/DataMapping3/input_data_setup_db_scripts/seasons46to48";

                foreach (var file in Directory.GetFiles(directory, "*.sql"))
                {
                    Console.Write("Executing " + Path.GetFileName(file) + " ...");
                    var rows = 0;
                    var lines = File.ReadAllLines(file);
                    var sb = new StringBuilder();
                    var rowsToExecute = 1000;

                    for (int i = 0; i < lines.Length; ++i)
                    {
                        sb.AppendLine(lines[i]);

                        if (lines[i].TrimEnd().EndsWith(";"))
                        {
                            rowsToExecute--;
                        }

                        if (rowsToExecute == 0 || i == lines.Length - 1)
                        {
                            rows += dataContext.Database.ExecuteSqlCommand(sb.ToString());
                            sb = new StringBuilder();
                            rowsToExecute = 1000;
                        }
                    }

                    Console.WriteLine("Done! " + rows.ToString() + " rows affected.");
                }*/
            }

            return;


            //commands:

            //sserr.DataImporter replace -m mappingFile -f [filename] (or -d [database connection string] (not implemented))

            /*var mappingFilename = "/Users/dan/Desktop/sserr/sserr.DataImporter/mapping.json";

            using (var fs = new FileStream(mappingFilename, FileMode.Open, FileAccess.Read))
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                var dataMapping = serializer.Deserialize<DataMapping>(fs);

                var inputData = File.ReadAllText(dataMapping.InputFilename);

                foreach (var kvpMapping in dataMapping.SourceKVPMappings)
                {
                    inputData = executeKvpMapping(kvpMapping, inputData);
                }

                foreach (var objectMapping in dataMapping.SourceObjectMappings)
                {
                    inputData = executeObjectMapping(objectMapping, inputData);
                }
            }


            string apiKey = Environment.GetEnvironmentVariable("DeployConfig_S3AccessKey");
            string secretKey = Environment.GetEnvironmentVariable("DeployConfig_S3SecretKey");
            string bucketName = "sserr-static-assets";

            string filename = "ContextSetup.json";
            //string fileContentType = "application/json";

            var contextSet = ContextSetupSet.GetContextSetupSet(null, apiKey, secretKey, bucketName, filename);*/
        }


        public static string executeKvpMapping(SourceKVPMapping sourceKVPMapping, string inputData)
        {
            if (sourceKVPMapping.DataMappingAction == DataMappingAction.Replace)
            {
                var list = File.ReadAllLines(sourceKVPMapping.SourceFilename);
                var csvData = ReadCSVFile(list, "\n", '"');

                var kvps = new List<System.Collections.Generic.KeyValuePair<string, string>>();

                for (int i = 0; i < csvData.Count; ++i)
                {
                    var csvRow = csvData[i];

                    if (sourceKVPMapping.KeyColumn < csvRow.Count && sourceKVPMapping.ValueColumn < csvRow.Count)
                    {
                        kvps.Add(new KeyValuePair<string, string>(csvRow[sourceKVPMapping.KeyColumn], csvRow[sourceKVPMapping.ValueColumn]));
                    }
                    else
                    {
                        throw new Exception("invalid mapping" + sourceKVPMapping.SourceFilename);
                    }
                }

                return ReplaceOptionSet(inputData, sourceKVPMapping.OptionSetId, kvps);
            }

            throw new NotImplementedException();
        }


        public static string executeObjectMapping(SourceObjectMapping sourceObjectMapping, string inputData)
        {
            if (sourceObjectMapping.DataMappingAction == DataMappingAction.Replace)
            {


            }

            throw new NotImplementedException();
        }

        public static string ReplaceOptionSet(string contextSetData, Guid optionSetId, List<System.Collections.Generic.KeyValuePair<string, string>> optionSet)
        {
            var findSet = string.Format("\"OptionSetId\": \"{0}\",", optionSetId.ToString("D").ToLower());

            var idx = contextSetData.IndexOf(findSet);

            if (idx == -1)
            {
                throw new Exception("Option set id " + optionSetId.ToString("D").ToLower() + " not found");
            }

            idx = idx + findSet.Length;

            findSet = "\"Options\": [";
            idx = contextSetData.IndexOf(findSet, idx);

            if (idx == -1)
            {
                throw new Exception("Option set id " + optionSetId.ToString("D").ToLower() + " not followed by Options");
            }

            var replaceStart = idx + findSet.Length;

            var endIdx = contextSetData.IndexOf("],", replaceStart);

            var str = contextSetData.Substring(replaceStart, endIdx - replaceStart);

            var replacementSet = getReplacementSet(optionSet);

            return contextSetData.Substring(0, replaceStart).TrimEnd() + "\n          " + replacementSet + "\n          " + contextSetData.Substring(endIdx);
            //          ],
            //this can be followed previously by " = ignore (it's not the ], we're looking for, or [ = empty set or } = last one
        }

        public static string getReplacementSet(List<System.Collections.Generic.KeyValuePair<string, string>> optionSet)
        {
            var offsetTabs = "            ";
            var lines = new List<string>();

            foreach (var kvp in optionSet)
            {
                var sb = new StringBuilder();
                //sb.AppendLine();
                sb.AppendLine(offsetTabs + "{");
                sb.AppendLine(offsetTabs + "  \"Key\": \"" + kvp.Key + "\",");
                sb.AppendLine(offsetTabs + "  \"Value\": \"" + kvp.Value + "\"");
                sb.Append(offsetTabs + "}");

                lines.Add(sb.ToString());
            }

            return string.Join(",\n", lines);
        }

        public static void MergeOptionSet(string contextSetData, Guid optionSetId, List<System.Collections.Generic.KeyValuePair<string, string>> optionSet)
        {



        }

        public static void UpsertDataObjectsToDatabase(List<DataObject> dataObjects)
        {
            using (var dataContext = new DataContext())
            {
                foreach (var dataObject in dataObjects)
                {
                    dataContext.UpsertDataObject(dataObject, null, "", false);
                }

                dataContext.SaveChanges();
            }
        }

        public static void UpsertCollectionsToDatabase(List<Collection> collections)
        {
            using (var dataContext = new DataContext())
            {
                foreach (var collection in collections)
                {
                    dataContext.UpsertCollection(collection, null, "", false);
                }

                dataContext.SaveChanges();
            }
        }

        public static List<List<string>> ReadCSVFile(string[] lines, string fieldDelimiter, char quoteChar)
        {
            var retList = new List<List<string>>();
            int? fieldCount = null;

            var lineNum = 0;
            foreach (var line in lines)
            {
                var splits = line.Split(fieldDelimiter, StringSplitOptions.RemoveEmptyEntries);

                var thisRow = new List<string>();
                foreach (var split in splits)
                {
                    var data = split.TrimStart(quoteChar).TrimEnd(quoteChar); //escape quotechar too

                    thisRow.Add(data);
                }

                if (!fieldCount.HasValue)
                {
                    fieldCount = thisRow.Count;
                }

                if (fieldCount != thisRow.Count)
                {
                    throw new Exception(" Bad row count at line: " + lineNum);
                }
                else
                {
                    retList.Add(thisRow);
                }

                ++lineNum;
            }

            return retList;
        }
    }
}
