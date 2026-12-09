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
        public IEnumerable<IEnumerable<string>> GetSeasonSummaryGrid(Guid seriesDataObject, string seriesName)
        {
            var seriesDataObjectParam = new MySqlParameter("@seriesObjectId", MySqlDbType.String);
            seriesDataObjectParam.Value = getGuidForMySql(seriesDataObject);

            var listOfSeasons = new List<int>();

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.Parameters.Add(seriesDataObjectParam);
                    cmd.CommandText = @"SELECT 
                                        (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('B30D6948CA7E11E9BF57129D27A4875A') and DataObjectid = dos.id ) as `season`
                                        FROM DataObjects dos
                                        where Collectionsilo = UNHEX('DFCB1778E31DB547A952C189B4A3A071') AND
                                        collectionid IN (
	                                        SELECT
	                                          UNHEX( CONCAT(
			                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 7, 2),
			                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 5, 2),
			                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 3, 2),
			                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 1, 2),
			                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 11, 2),
			                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 9, 2),
			                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 15, 2),
			                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 13, 2),
			                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 17, 17)
	                                          ))
	                                        FROM Fields
	                                        WHERE FieldTypeid = UNHEX('AD444BAACA7E11E9BF57129D27A4875A')
	                                        AND DataObjectid = UNHEX(@seriesObjectId)
                                        )
                                        ORDER By Season;";

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            listOfSeasons.Add(result.GetInt32(0));
                        }
                    }
                }

                using (var cmd = conn.CreateCommand())
                {
                    var seriesIdParam = new MySqlParameter("@seriesId", MySqlDbType.String);
                    seriesIdParam.Value = seriesDataObject.ToString();

                    cmd.Parameters.Add(seriesIdParam);
                    cmd.CommandText = @"SELECT 'video' as `type`, `value`, `cnt`
                                        FROM (
	                                        SELECT `value`, count(*) as `cnt`
	                                        FROM Fields
	                                        WHERE FieldTypeid = UNHEX('7BE4EF8F1D71F54F93523B30C304053A')
	                                        AND DataObjectid IN (
		                                        SELECT DataObjectid
		                                        FROM Fields
		                                        WHERE FieldTypeid = UNHEX('423A6858B190234687E552AFCC8A1B20') AND `value` = @seriesId
	                                        )
	                                        GROUP BY `value`
                                        ) as `segment`
                                        UNION
                                        SELECT 'participants' as `type`, `value`, `cnt`
                                        FROM (
	                                        SELECT `value`, count(*) as `cnt`
	                                        FROM Fields
	                                        WHERE FieldTypeid = UNHEX('9A580C71BAC511E9BF57129D27A4875A')
	                                        AND DataObjectid IN (
		                                        SELECT DataObjectid
		                                        FROM Fields
		                                        WHERE FieldTypeid = UNHEX('9464E55EBAC511E9BF57129D27A4875A') AND `value` = @seriesId
	                                        )
	                                        GROUP BY `value`
                                        ) as `talent`
                                        UNION
                                        SELECT 'collections' as `type`, `value`, `cnt`
                                        FROM (
	                                        SELECT `value`, count(*) as `cnt`
	                                        FROM Fields
	                                        WHERE FieldTypeid = UNHEX('742ADEB365019148B0011A5FBB708632')
	                                        AND DataObjectid IN (
		                                        SELECT DataObjectid
		                                        FROM Fields
		                                        WHERE FieldTypeid = UNHEX('055FAF03F762FD4BA0887CE22AA114FA') AND `value` = @seriesId
	                                        )
	                                        GROUP BY `value`
                                        ) as `episodes`
                                        UNION
                                        SELECT 'audio' as `type`, `season` as `value`, SUM(`count`) as `cnt`
                                        FROM (
	                                        SELECT `segmentdata`.`season`,
	                                        ( SELECT COUNT(*) FROM DataObjects WHERE CollectionId = `segmentdata`.`audio_id` AND Collectionsilo = `segmentdata`.`audio_silo` ) as `count`
	                                        FROM (
		                                        SELECT 
		                                        `value` as `season`,
		                                        (SELECT 
			                                        UNHEX( CONCAT(
				                                        SUBSTRING(UPPER(REPLACE(LEFT(`value`,36), '-', '')), 7, 2),
				                                        SUBSTRING(UPPER(REPLACE(LEFT(`value`,36), '-', '')), 5, 2),
				                                        SUBSTRING(UPPER(REPLACE(LEFT(`value`,36), '-', '')), 3, 2),
				                                        SUBSTRING(UPPER(REPLACE(LEFT(`value`,36), '-', '')), 1, 2),
				                                        SUBSTRING(UPPER(REPLACE(LEFT(`value`,36), '-', '')), 11, 2),
				                                        SUBSTRING(UPPER(REPLACE(LEFT(`value`,36), '-', '')), 9, 2),
				                                        SUBSTRING(UPPER(REPLACE(LEFT(`value`,36), '-', '')), 15, 2),
				                                        SUBSTRING(UPPER(REPLACE(LEFT(`value`,36), '-', '')), 13, 2),
				                                        SUBSTRING(UPPER(REPLACE(LEFT(`value`,36), '-', '')), 17, 17)
		                                          )) from Fields WHERE FieldTypeid = UNHEX('6EA109DA64D2184ABD8BBEA72D308EE6') and DataObjectid = f.DataObjectid ) as `audio_silo`,
		                                        (SELECT UNHEX( CONCAT(
				                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 7, 2),
				                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 5, 2),
				                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 3, 2),
				                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 1, 2),
				                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 11, 2),
				                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 9, 2),
				                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 15, 2),
				                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 13, 2),
				                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 17, 17)
		                                          )) from Fields WHERE FieldTypeid = UNHEX('6EA109DA64D2184ABD8BBEA72D308EE6') and DataObjectid = f.DataObjectid ) as `audio_id`
		                                        FROM Fields f
		                                        WHERE FieldTypeid = UNHEX('7BE4EF8F1D71F54F93523B30C304053A')
		                                        AND DataObjectid IN (
			                                        SELECT DataObjectid
			                                        FROM Fields
			                                        WHERE FieldTypeid = UNHEX('423A6858B190234687E552AFCC8A1B20') AND `value` = @seriesId
		                                          )
		                                        ) as `segmentdata`
                                            ) as `audiocount`
                                        GROUP BY `season`;";

                    var listOfResults = new List<Tuple<string, int, int>>();

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            var type = result.GetStringLoose(0);
                            var season = result.GetInt32(1);
                            var count = result.GetInt32(2);

                            listOfResults.Add(new Tuple<string, int, int>(type, season, count));
                        }
                    }

                    var retList = new List<IEnumerable<string>>();
                    foreach (var season in listOfSeasons)
                    {
                        var videoCount = listOfResults.Where(e => e.Item2 == season && e.Item1 == "video").Select(e => e.Item3).FirstOrDefault().ToString();
                        var audioCount = listOfResults.Where(e => e.Item2 == season && e.Item1 == "audio").Select(e => e.Item3).FirstOrDefault().ToString();
                        var participantsCount = listOfResults.Where(e => e.Item2 == season && e.Item1 == "participants").Select(e => e.Item3).FirstOrDefault().ToString();
                        var collectionsCount = listOfResults.Where(e => e.Item2 == season && e.Item1 == "collections").Select(e => e.Item3).FirstOrDefault().ToString();

                        retList.Add(new List<string>() { season.ToString(), videoCount, audioCount, participantsCount, collectionsCount });
                    }

                    return retList;
                }
            }
        }
    }
}
