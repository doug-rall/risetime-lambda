using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Xml.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<IEnumerable<string>> GetObjectsForTypeAhead(Guid fieldTypeId, string likeField, string[] series = null, string[] season = null, bool findForEpisodes = false)
        {
            var list = new List<List<string>>();
            var seriesToGet = new List<Guid>();

            var ft = ConvertGuidForMySql(fieldTypeId);
            var query = "SELECT * FROM DataObjects WHERE Id IN (SELECT DataObjectid FROM Fields WHERE `FieldTypeid` = " + ft + " AND `value` LIKE '%" + likeField.Replace("'", "''") + "%' GROUP BY DataObjectId)";

            if (series != null && series.Length == 2)
            {
                query += " AND Id IN (SELECT DataObjectid FROM Fields WHERE  `FieldTypeid` = " + ConvertGuidForMySql(new Guid(series[0])) + " AND `value` = '" + series[1] + "' GROUP BY DataObjectId)";
            }

            if (season != null && season.Length == 2)
            {
                query += " AND Id IN (SELECT DataObjectid FROM Fields WHERE  `FieldTypeid` = " + ConvertGuidForMySql(new Guid(season[0])) + " AND `value` = '" + season[1] + "' GROUP BY DataObjectId)";
            }

            var dataObjects = DataObjects.FromSqlRaw(query).Where(e => e.status == DataObjectStatus.Visible).Take(_maxSearchResults).Include(e => e.fields).ThenInclude(e => e.FieldType);

            foreach (var dataObject in dataObjects)
            {
                var seriesId = Guid.Empty;
                var doId = dataObject.id;
                var titleField = dataObject.fields.FirstOrDefault(e => e.FieldType.key == "title");
                var seriesField = dataObject.fields.FirstOrDefault(e => e.FieldType.key == "series");

                if (seriesField != null && Guid.TryParse(seriesField.value, out seriesId) && !seriesToGet.Any(s => s == seriesId))
                {
                    seriesToGet.Add(seriesId);
                }

                if (findForEpisodes)
                {
                    var idField = dataObject.fields.FirstOrDefault(e => e.FieldType.key == "collectionID");
                    var episodeNoField = dataObject.fields.FirstOrDefault(e => e.FieldType.key == "showNumber");
                    var platformField = dataObject.fields.FirstOrDefault(e => e.FieldType.key == "productionType");

                    list.Add(new List<string>() {
                        dataObject.id.ToString(),
                        idField != null ? idField.value : string.Empty,
                        titleField != null ? titleField.value : string.Empty,
                        episodeNoField != null ? episodeNoField.value : string.Empty,
                        platformField != null ? platformField.value : string.Empty,
                        seriesId != Guid.Empty ? seriesId.ToString("N") : string.Empty
                    });
                }
                else
                {
                    var idField = dataObject.fields.FirstOrDefault(e => e.FieldType.key == "samId" || e.FieldType.id == TableFields.Audio.Id.Guid);
                    var elapsedTimeField = dataObject.fields.FirstOrDefault(e => e.FieldType.key == "elapsedTime" || e.FieldType.key == "recordedTime");

                    list.Add(new List<string>() {
                        dataObject.id.ToString(),
                        idField != null ? idField.value : string.Empty,
                        titleField != null ? titleField.value : string.Empty,
                        elapsedTimeField != null ? elapsedTimeField.value : string.Empty,
                        seriesId != Guid.Empty ? seriesId.ToString("N") : string.Empty
                    });
                }
            }

            if (seriesToGet.Count() > 0)
            {
                var seriesNames = new List<Tuple<Guid, string, string>>();
                using (var conn = CreateConnection())
                {
                    conn.Open();

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = TableFields.Format(string.Format(@"
                                        SELECT 
                                            LOWER(CONCAT(
                                                MID(HEX(fSeriesName.`DataObjectid`), 7, 2),
                                                MID(HEX(fSeriesName.`DataObjectid`), 5, 2),
                                                MID(HEX(fSeriesName.`DataObjectid`), 3, 2),
                                                LEFT(HEX(fSeriesName.`DataObjectid`), 2), '-',
                                                MID(HEX(fSeriesName.`DataObjectid`), 11, 2),
                                                MID(HEX(fSeriesName.`DataObjectid`), 9, 2), '-',
                                                MID(HEX(fSeriesName.`DataObjectid`), 15, 2),
                                                MID(HEX(fSeriesName.`DataObjectid`), 13, 2), '-',
                                                MID(HEX(fSeriesName.`DataObjectid`), 17, 4), '-',
                                                RIGHT(HEX(fSeriesName.`DataObjectid`), 12))),
                                            fSeriesName.`value`,
                                            fSeriesId.`value`
                                        FROM `Fields` fSeriesName
                                        INNER JOIN `Fields` fSeriesId ON fSeriesName.DataObjectid = fSeriesId.DataObjectid AND fSeriesId.FieldTypeid = UNHEX('<%Series.Id.MySql%>')
                                        WHERE fSeriesName.`FieldTypeid` = UNHEX('<%Series.Name.MySql%>')
                                        AND fSeriesName.`DataObjectid` IN ( {0} );",
                                            string.Join(", ", seriesToGet.Select(e => "UNHEX('" + getGuidForMySql(e) + "')"))));

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                if (!result.IsDBNull(0) && Guid.TryParse(result.GetStringLoose(0), out Guid seriesDataObjectId) && !result.IsDBNull(1) && !result.IsDBNull(2) && Int32.TryParse(result.GetStringLoose(2), out int id))
                                {
                                    seriesNames.Add(new Tuple<Guid, string, string>(seriesDataObjectId, result.GetStringLoose(1), result.GetStringLoose(2)));
                                }
                            }
                        }
                    }
                }

                foreach (var row in list)
                {
                    if (Guid.TryParse(row[row.Count - 1], out Guid g))
                    {
                        var tuple = seriesNames.FirstOrDefault(s => s.Item1 == g);

                        if (tuple != null)
                        {
                            row[row.Count - 1] = tuple.Item2;
                            row.Add(tuple.Item3);
                        }
                    }
                }
            }

            if (findForEpisodes)
            {
                var kvps = new Dictionary<int, string>();
                using (var conn = CreateConnection())
                {
                    conn.Open();

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = @"SELECT `key`, `value`
                                                FROM `KeyValuePair`
                                                WHERE `setId` = UNHEX('46AAA7D49F21F8498BD6A0D09A0A90F4');";

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                kvps.Add(result.GetInt32(0), result.GetStringLoose(1));
                            }
                        }
                    }
                }

                foreach (var row in list)
                {
                    if (!string.IsNullOrWhiteSpace(row[4]) && int.TryParse(row[4], out int k) && kvps.TryGetValue(k, out string val))
                    {
                        row[4] = val;
                    }
                }
            }

            if (findForEpisodes)
            {
                var kvps = new Dictionary<int, string>();
                using (var conn = CreateConnection())
                {
                    conn.Open();

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = @"SELECT `key`, `value`
                                                FROM `KeyValuePair`
                                                WHERE `setId` = UNHEX('46AAA7D49F21F8498BD6A0D09A0A90F4');";

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                kvps.Add(result.GetInt32(0), result.GetStringLoose(1));
                            }
                        }
                    }
                }

                foreach (var row in list)
                {
                    if (!string.IsNullOrWhiteSpace(row[4]) && int.TryParse(row[4], out int k) && kvps.TryGetValue(k, out string val))
                    {
                        row[4] = val;
                    }
                }
            }

            return list;
        }
    }
}
