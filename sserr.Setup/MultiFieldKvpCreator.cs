using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace sserr.Setup
{
    public class MultiFieldKvpCreator
    {
        /*

               UPDATE `Fields` f
               SET f.`value` = NULL
               WHERE f.`value` = '' AND f.FieldTypeid = UNHEX('885FD55A6B27DA408CFADC61505431BE');

               SELECT
               HEX(f.DataObjectid),
               f.`value` as `orig`
               FROM `Fields` f WHERE f.FieldTypeid = UNHEX('885FD55A6B27DA408CFADC61505431BE')
               AND f.`value` IS NOT NULL;


               SELECT `key`, `value`
               FROM KeyValuePair
               WHERE setId = UNHEX('F5A52ADF2D1ED542A32D1FFA187E4148')
               order by 1;

        */



        public static void CreateKvpSet()
        {
            var filePath = @"C:\Users\user\Desktop\sserr_dev_50";

            //goals
            var fieldTypeId = "885FD55A6B27DA408CFADC61505431BE";
            var setId = "F5A52ADF2D1ED542A32D1FFA187E4148";
            var name = "goals";

            //performanceClasses
            //var fieldTypeId = "B9857D86CA7F11E9BF57129D27A4875A";
            //var setId = "E6EFC2D9CE8C11E9BF57129D27A4875A";
            //var name = "performanceClasses";

            //segmentTypes
            //var fieldTypeId = "C3613503CA7D11E9BF57129D27A4875A";
            //var setId = "3099BCF9EEA5D74C8A301405C4D41773";
            //var name = "segmentTypes";

            var linesGoals = File.ReadAllLines(string.Format(@"{0}\{1}_data.txt", filePath, name)).Select(e => e.Split('\t'));
            var linesKvp = File.ReadAllLines(string.Format(@"{0}\{1}_kvp.txt", filePath, name)).Select(e => e.Split('\t'));

            var maxId = linesKvp.Select(e => Convert.ToInt32(e[0])).Max();

            var insertIds = new Dictionary<string, int>();
            var insertLines = new Dictionary<string, string>();
            var updateLines = new List<string>();

            foreach (var lineGoal in linesGoals)
            {
                var arr = lineGoal[1].TrimStart('[').TrimEnd(']').Split(',');

                var resIds = new List<int>();
                foreach (var g in arr)
                {
                    var goalName = g.Substring(1, g.Length - 2);

                    int? goalId = null;
                    foreach (var k in linesKvp)
                    {
                        if (string.Compare(k[1], goalName, true) == 0)
                        {
                            goalId = Convert.ToInt32(k[0]);
                        }
                    }

                    if (goalId.HasValue)
                    {
                        resIds.Add(goalId.Value);
                    }
                    else
                    {
                        if (!insertLines.ContainsKey(goalName.ToLower()))
                        {
                            maxId++;
                            resIds.Add(maxId);

                            insertIds.Add(goalName.ToLower(), maxId);
                            insertLines.Add(goalName.ToLower(), string.Format("(UNHEX('{0}'), 0, {1}, '{2}', UNHEX('{3}'), 0, '')", setId, maxId.ToString(), goalName, fieldTypeId));
                        }
                        else
                        {
                            resIds.Add(insertIds[goalName.ToLower()]);
                        }
                    }
                }

                updateLines.Add(string.Format(@"UPDATE `Fields` SET `value` = '{0}' WHERE `DataObjectId` = UNHEX('{1}') AND `FieldTypeid` = UNHEX('{2}');", "[ " + string.Join(", ", resIds.Select(e => e.ToString())) + " ]", lineGoal[0], fieldTypeId));
                // lineGoal[0]
            }

            var str = string.Format(@"
UPDATE `Fields` f
SET f.`value` = NULL
WHERE f.`value` = '' AND f.FieldTypeid = UNHEX('{0}');

", fieldTypeId);

            if (insertLines.Values.Any())
            {
                str += @"

INSERT INTO `KeyValuePair`
(`setId`,`order`,`key`,`value`,`FieldTypeid`,`isActive`,`description`)
VALUES
" + string.Join(",\r\n", insertLines.Values) + ";\r\n";
            }

            if (updateLines.Any())
            {
                str += string.Join("\r\n", updateLines);
            }

            File.WriteAllText(string.Format(@"{0}\{1}_out.txt", filePath, name), str);

            return;
        }
    }
}
