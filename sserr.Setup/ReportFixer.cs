using System;
using System.Collections.Generic;
using System.Text;
using System.IO;

namespace sserr.Setup
{
    public class ReportFixer
    {
        public static void FixReport(string filename, string outputPath = null)
        {
            var columnCount = -1;
            var outlines = new List<string>();
            var lines = File.ReadAllLines(filename);

            for (var i = 0; i < lines.Length; ++i)
            {
                var line = lines[i];

                if (i == 0)
                {
                    columnCount = line.Split(",").Length;

                    outlines.Add(line);
                }
                else
                {
                    var totalCount = 0;
                    var newSpls = new List<string>();
                    var spls = line.Split(",");
                    string splitSpl = null;

                    for (var j = 0; j < spls.Length; ++j)
                    {
                        var spl = spls[j];

                        if (j == spls.Length - 1)
                        {
                            newSpls.Add(totalCount.ToString());
                        }
                        else if (spl.StartsWith("\"") && spl.EndsWith("\""))
                        {
                            totalCount += spl.Length - 2;
                            newSpls.Add(spl);
                        }
                        else if (spl.StartsWith("\""))
                        {
                            splitSpl = spl;
                        }
                        else if (spl.EndsWith("\""))
                        {
                            splitSpl += spl;
                            totalCount += splitSpl.Length;
                            newSpls.Add(splitSpl);
                            splitSpl = null;
                        }
                        else if (splitSpl != null)
                        {
                            splitSpl += spl;
                        }
                        else
                        {
                            totalCount += spl.Length;
                            newSpls.Add(spl);
                        }
                    }

                    if (newSpls.Count != columnCount)
                    {
                        throw new Exception("Bad column count");
                    }

                    outlines.Add(string.Join(",", newSpls));
                }
            }

            if (outputPath != null)
            {
                File.WriteAllLines(outputPath, outlines);
            }
            else
            {
                File.WriteAllLines(filename, outlines);
            }
        }
    }
}
