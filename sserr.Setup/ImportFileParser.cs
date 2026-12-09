using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace sserr.Setup
{
    public class ImportFileParser
    {
        public static void JoinFiles(string outputFilename, string outputDirectory)
        {
            var output = new List<string>();

            foreach (var file in Directory.GetFiles(outputDirectory, "*.sql"))
            {
                if (Path.GetFileName(file) != outputFilename)
                {
                    output.Add(File.ReadAllText(file));
                }
            }

            File.WriteAllText(Path.Combine(outputDirectory, outputFilename), string.Join("\n", output));
        }


        public static void CreateSourceDirectory( string sourceDirectory)
        {
            var dict = new Dictionary<string, IEnumerable<string>>();

            var dirs = Directory.GetDirectories(sourceDirectory);

            foreach (var dir in dirs)
            {
                var files = Directory.GetFiles(dir);

                foreach (var file in files)
                {
                    var f = Path.GetFileName(file).ToLower();
                    if (dict.TryGetValue(f, out IEnumerable<string> fs))
                    {
                        var l = fs.ToHashSet();
                        l.Add(file);
                        dict[f] = l;
                    }
                    else
                    {
                        dict.Add(f, new string[] { file });
                    }
                }
            }

            foreach (var kvp in dict)
            {
                JoinSourceFiles(sourceDirectory, kvp.Key, kvp.Value);
            }
        }

        private static void JoinSourceFiles(string sourceDirectory, string outputName, IEnumerable<string> sourceFiles)
        {
            var lines = new List<string>();

            string firstLine = null;
            foreach (var f in sourceFiles)
            {
                var ls = File.ReadAllLines(f);

                if (ls.Length > 0)
                {
                    if (firstLine == null)
                    {
                        firstLine = ls[0];
                        lines.Add(ls[0]);
                    }

                    if (ls[0] != firstLine)
                    {
                        System.Console.WriteLine("first line not the same for " + outputName);
                    }

                    for (var i = 1; i < ls.Length; ++i)
                    {
                        lines.Add(ls[i]);
                    }
                }
            }

            File.WriteAllLines(Path.Combine(sourceDirectory, outputName), lines);
        }
        
        public static void ImportCsvFiles(string[] args)
        {

            string sourceDir = null;
            string outputDirectory = null;
            string tablemapping = null;

            if (args.Length > 2)
            {
                Console.WriteLine(args[0]);
                Console.WriteLine(args[1]);
                Console.WriteLine(args[2]);

                sourceDir = args[0];
                outputDirectory = args[1];
                tablemapping = args[2];
            }

            var totalErrors = 0;

            var dict = new Dictionary<string, Tuple<string, string, string[]>>(StringComparer.InvariantCultureIgnoreCase);

            if (!Directory.Exists(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }

            foreach (var line in File.ReadAllLines(tablemapping))
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    var splits = line.Split('|');

                    var intCols = new List<string>();

                    for (var i = 3; i < splits.Length; ++i)
                    {
                        intCols.Add(splits[i]);
                    }

                    dict.Add(splits[0], new Tuple<string, string, string[]>(splits[1], splits[2], intCols.ToArray()));
                }
            }

            foreach (var file in Directory.GetFiles(sourceDir, "*.csv"))
            {
                if (dict.ContainsKey(Path.GetFileName(file)))
                {
                    var lines = getLines(File.ReadAllText(file).Replace(", ,", ",'',"));

                    var headerRow = getHeaderRow(lines[0], dict[Path.GetFileName(file)]);

                    Console.WriteLine("File: " + file + " Total Line Count:" + lines.Length + " Field Count: " + headerRow.Length);
                    Console.WriteLine("Table: " + dict[Path.GetFileName(file)]);
                    Console.WriteLine("Columns: " + lines[0]);

                    var dataRows = new List<string[]>();
                    for (int i = 1; i < lines.Length; ++i)
                    {
                        var line = lines[i];
                        var fields = splitLine(line);

                        if (line.EndsWith(','))
                        {
                            var f = fields.ToList();
                            f.Add(null);
                            fields = f.ToArray();
                        }

                        if (fields.Length != headerRow.Length)
                        {
                            totalErrors++;
                            Console.WriteLine();
                            Console.WriteLine(file + "========");
                            Console.WriteLine(fields.Length + " Columns");
                            Console.WriteLine(line);
                            Console.WriteLine();

                            throw new Exception();
                        }
                        else
                        {
                            dataRows.Add(fields);
                        }
                    }

                    Console.WriteLine("Writing " + Path.Combine(outputDirectory, dict[Path.GetFileName(file)].Item2));

                    var contents = createSqlFile(dict[Path.GetFileName(file)].Item1, headerRow, dataRows.ToArray());

                    File.WriteAllText(Path.Combine(outputDirectory, dict[Path.GetFileName(file)].Item2), contents);

                    Console.WriteLine();
                    Console.WriteLine();
                }
                else
                {
                    Console.WriteLine("Skipping: " + file);
                }

                Console.WriteLine("Total Errors: " + totalErrors);
                Console.WriteLine();
            }

        }



        private static Tuple<string, string>[] getHeaderRow(string headerLine, Tuple<string, string, string[]> cols)
        {
            var headerList = new List<Tuple<string, string>>();

            foreach (var header in headerLine.Split(','))
            {
                var type = "TEXT";
                //var type = "VARCHAR(1024)";

                if (cols.Item3.Contains(header))
                {
                    type = "BIGINT";
                }

                headerList.Add(new Tuple<string, string>(header.Trim(), type));
            }

            return headerList.ToArray();
        }

        private static string[] getLines(string file)
        {
            file = file.Replace("\r", "");
            var retList = new List<string>();

            var curLine = "";
            bool insideQuotes = false;
            for (int i = 0; i < file.Length; ++i)
            {
                if (file[i] == '\n' && !insideQuotes)
                {
                    retList.Add(curLine);
                    curLine = "";
                }
                else if (file[i] == '"')
                {
                    if (file[i + 1] == '"')
                    {
                        curLine += "\"\"";
                        ++i;
                    }
                    else
                    {
                        insideQuotes = !insideQuotes;
                        curLine += file[i];
                    }
                }
                else
                {
                    curLine += file[i];
                }
            }

            return retList.ToHashSet().ToArray();
        }

        private static string[] splitLine(string line)
        {
            var retList = new List<string>();

            var curField = "";
            bool insideQuotes = false;
            for (int i = 0; i < line.Length; ++i)
            {
                if (line[i] == ',')
                {
                    if (!insideQuotes)
                    {
                        retList.Add(curField);
                        curField = "";
                    }
                    else
                    {
                        curField += line[i];
                    }
                }
                else if (line[i] == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        i++;
                        curField += "\"";
                    }
                    else
                    {
                        insideQuotes = !insideQuotes;
                    }
                }
                else
                {
                    curField += line[i];
                }
            }

            if (curField.Length > 0)
            {
                retList.Add(curField);
            }

            for (int i = 0; i < retList.Count; ++i)
            {
                retList[i] = retList[i].Trim();

                if (retList[i] == "''")
                {
                    retList[i] = string.Empty;
                }
                else if (retList[i].StartsWith('"') && retList[i].EndsWith('"'))
                {
                    retList[i] = retList[i].TrimStart('"').TrimEnd('"');
                }
                else if (retList[i].EndsWith('\\'))
                {
                    retList[i] = retList[i].TrimEnd('\\');
                }

                retList[i] = retList[i].Replace("'", "''");
            }

            return retList.ToArray();
        }

        private static string createSqlFile(string tablename, Tuple<string, string>[] columns, string[][] data)
        {
            var lines = new List<string>();

            lines.Add(createTable(tablename, columns));
            lines.Add("\r\n");

            if (columns != null && columns.Any() && data != null && data.Any())
            {
                lines.Add(outputInsertStatement(tablename, columns));

                var dataLines = new List<string>();
                for (int i = 0; i < data.Length; ++i)
                {
                    dataLines.Add(outputDataLine(data[i], columns));
                }

                lines.Add(string.Join(",\r\n", dataLines) + ";");
            }

            return string.Join("\r\n", lines);
        }

        private static string createTable(string tablename, Tuple<string, string>[] columns)
        {
            var columnsList = string.Join(',', columns.Select(e => string.Format("`{0}` {1}", e.Item1, e.Item2)));

            return string.Format("CREATE TABLE `{0}` ( {1} ) CHARACTER SET utf8 COLLATE utf8_general_ci;", tablename, columnsList);
        }

        private static string outputInsertStatement(string tablename, Tuple<string, string>[] columns)
        {
            var columnsList = string.Join(',', columns.Select(e => string.Format("`{0}`", e.Item1)));

            return string.Format("INSERT INTO `{0}` ( {1} ) VALUES ", tablename, columnsList);
        }

        private static string outputDataLine(string[] line, Tuple<string, string>[] columns)
        {
            var colList = new List<string>();

            for (int i = 0; i < line.Length; ++i)
            {
                var col = line[i];

                if (string.IsNullOrWhiteSpace(col))
                {
                    colList.Add("NULL");
                }
                else
                {
                    if (columns[i].Item2 == "BIGINT")
                    {
                        colList.Add(string.Format("{0}", col));
                    }
                    else
                    {
                        colList.Add(string.Format("'{0}'", col));
                    }
                }
            }

            return string.Format("( {0} )", string.Join(',', colList));
        }
    }
}
