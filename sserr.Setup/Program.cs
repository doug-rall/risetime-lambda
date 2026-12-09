using System;
using System.IO;
using System.Collections.Generic;

namespace sserr.Setup
{
    class Program
    {
        static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "import-goals")
            {
                GoalTaxonomyImporter.Run(args);

                return;
            }

            if (args.Length > 0 && args[0] == "import-languages")
            {
                LanguageTaxonomyImporter.Run(args);

                return;
            }

            if (args.Length > 0 && args[0] == "sync-airtable")
            {
                AirtableSync.Run(args);

                return;
            }

            /*
            var lines = File.ReadAllLines(@"C:\Users\SinclairDaniel\source\repos\sesame_hooperstore\sserr.Setup\Sql\DataMigrations\INTL_04\itemNumFixes2.csv");
            var newLines = new List<string>();

            foreach (var line in lines)
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    var spls = line.Split(",");

                    newLines.Add(string.Format("( UNHEX({0}),{1},{2},'{3}','{4}','{5}' ),", spls[0], spls[1], spls[2], spls[3], spls[4], spls[5]));
                }
            }

            File.WriteAllLines(@"C:\Users\SinclairDaniel\source\repos\sesame_hooperstore\sserr.Setup\Sql\DataMigrations\INTL_04\itemNumFixes2.1.csv", newLines);

            return;
            */

            /*
            sserr.Common.Config.LoadDevelopmentDefaults();

            using (var dc = new sserr.Common.DataContext())
            {
                var pc = dc.GetParticipantControls(new Guid("b18d8462-acee-e911-bf57-129d27a4875a"));

                System.Console.WriteLine(pc.functions.Count);
                System.Console.WriteLine(pc.functions.SelectMany(e => e.guilds).Count());
                System.Console.WriteLine(pc.functions.SelectMany(e => e.guilds).SelectMany(e => e.rates).Count());
                System.Console.WriteLine(pc.functions.SelectMany(e => e.guilds).SelectMany(e => e.rates).SelectMany(e=> e.perfs).Count());

                return;
            }
            */

            // var folderPath = @"C:\Users\SinclairDaniel\Documents\ReportFixer\";
            // var digitRegex = new System.Text.RegularExpressions.Regex(@"\D");
            //  var valDict = new Dictionary<int, Tuple<string, string>>();

            /*
            foreach (var file in System.IO.Directory.GetFiles(folderPath))
            {
                var filename = System.IO.Path.GetFileNameWithoutExtension(file);
                var digi = int.Parse(digitRegex.Replace(filename, string.Empty));

                if (filename.EndsWith("-ImportReport"))
                {
                    
                }
                else
                {
                    
                }
            }
            */

            //  ReportFixer.FixReport(Path.Combine(folderPath, "NonSesameStreetEpisodes91.csv"), Path.Combine(folderPath, "NonSesameStreetEpisodes91-testoutput.csv"));



            // return;


            /*
            var lines = File.ReadAllLines(@"C:\Users\SinclairDaniel\source\repos\sesame_hooperstore\sserr.Setup\Sql\DataMigrations\INTL_03\Source\PLAZA SESAMO CO PRODUCTION\Segments.csv");

            for (var i = 1; i < lines.Length; ++i)
            {
                if (lines[i].Length > 11)
                {
                    var line = lines[i].Substring(0, 11);
                    var idx = lines[i].IndexOf(",");

                    if (long.TryParse(line, out long lng) && idx == 11)
                    {
                        lines[i] = lines[i].Substring(12);
                    }
                }
            }

            File.WriteAllLines(@"C:\Users\SinclairDaniel\source\repos\sesame_hooperstore\sserr.Setup\Sql\DataMigrations\INTL_03\Source\PLAZA SESAMO CO PRODUCTION\Segments1.csv", lines);

            return;
            */

            //  args = new string[] { "--fixreport", @"C:\Users\SinclairDaniel\Downloads\SesameStreetSegments118.csv" };

            if (args.Length > 1 && args[0] == "--fixreport")
            {
                ReportFixer.FixReport(args[1]);
                return;
            }

            var rootPath = @"C:\Users\DRall\Documents\Client Documents\ss\hooperstore";
            //var folderName = @"SISIMPUR_01";
            //var folderName = @"TALENT_01";
            //var folderName = @"REPORTING_FIELDS_01";
            //var folderName = @"PAYCODES";
            //var folderName = @"INTL_SEGMENTS_01";
            //var folderName = @"DOMESTIC_SEGMENTS_01";
            //var folderName = @"TALENT_02";
            //var folderName = @"SESAMSTRASSE_SESAMSTRAAT_01";
            //var folderName = @"INTL_02";
            //var folderName = @"INTL_03";
            //var folderName = @"INTL_04";
            //var folderName = @"SCHOOLS_USE_01";
            var folderName = @"MASS_MIGRATION_02";

            ImportFileParser.CreateSourceDirectory(string.Format(@"C:\Users\DRall\Documents\Client Documents\ss\hooperstore\sserr.Setup\Sql\DataMigrations\{0}\Source", folderName));
            //return;

            args = new string[]
            {
                string.Format(@"{0}\sserr.Setup\Sql\DataMigrations\{1}\Source\", rootPath, folderName),
                string.Format(@"{0}\sserr.Setup\Sql\DataMigrations\{1}\InputSql\", rootPath, folderName),
                string.Format(@"{0}\sserr.Setup\Sql\DataMigrations\{1}\table_mapping.txt", rootPath, folderName)
            };

            ImportFileParser.ImportCsvFiles(args);

            ImportFileParser.JoinFiles("full.sql", args[1]);
        }
    }
}
