using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System.Collections.Generic;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<IEnumerable<string>> GetSegmentsForAudio(string audioId)
        {
            var retList = new List<IEnumerable<string>>();

            var audioIdParam = new MySqlParameter("@audioId", MySqlDbType.String);
            audioIdParam.Value = audioId;

            using (var conn = CreateConnection())
            {
                conn.Open();

                //guid|SEGMENT NO|SERIES|SEASON|TYPE|TITLE|PROD DATE
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"SELECT 
                                        LOWER(CONCAT(
		                                    MID(HEX(f.DataObjectid), 7,2),
		                                    MID(HEX(f.DataObjectid), 5,2),
		                                    MID(HEX(f.DataObjectid), 3,2),
		                                    LEFT(HEX(f.DataObjectid), 2),'-',
		                                    MID(HEX(f.DataObjectid), 11,2),
		                                    MID(HEX(f.DataObjectid), 9,2),'-',
		                                    MID(HEX(f.DataObjectid), 15,2),
		                                    MID(HEX(f.DataObjectid), 13,2),'-',
		                                    MID(HEX(f.DataObjectid), 17,4), '-', 
		                                    RIGHT(HEX(f.DataObjectid), 12))),
                                        (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('D8EA6547657FF449AFAAE9890A425D84') and DataObjectid = f.DataObjectid ) as `id`,
										(SELECT `value` from Fields WHERE FieldTypeid = UNHEX('3E2C0B70CA7A11E9BF57129D27A4875A') AND DataObjectid = (
	                                                        SELECT UNHEX( CONCAT(
		                                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 7, 2),
		                                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 5, 2),
		                                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 3, 2),
		                                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 1, 2),
		                                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 11, 2),
		                                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 9, 2),
		                                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 15, 2),
		                                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 13, 2),
		                                                        SUBSTRING(UPPER(REPLACE(RIGHT(`value`,36), '-', '')), 17, 17)
                                                        )) from Fields WHERE FieldTypeid = UNHEX('423A6858B190234687E552AFCC8A1B20') and DataObjectid = f.DataObjectid 
										)) as `series`,
                                        (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('7BE4EF8F1D71F54F93523B30C304053A') and DataObjectid = f.DataObjectid ) as `season`,
                                        (SELECT kvp.`value` from Fields stf INNER JOIN `KeyValuePair` kvp ON kvp.setId = UNHEX('3099BCF9EEA5D74C8A301405C4D41773') AND kvp.`key` = stf.`value` WHERE stf.FieldTypeid = UNHEX('77199E1B48A9E44BB9A9C0E2472B3BCA') and stf.DataObjectid = f.DataObjectid ) as `segmentType`,
                                        (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('EA2D93B09398A64491D853449451D9C4') and DataObjectid = f.DataObjectid ) as `title`,
                                        (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('A7A36D2D0787E04E9521EC2934DC6782') and DataObjectid = f.DataObjectid ) as `prodDate`
                                        FROM Fields f
                                        WHERE f.FieldTypeid = UNHEX('6EA109DA64D2184ABD8BBEA72D308EE6') 
                                        AND f.`value` IN (
                                            SELECT 
                                                CONVERT( LOWER(CONCAT( '7817cbdf-1de3-47b5-a952-c189b4a3a071_',
	                                            MID(HEX(d.`Collectionid`), 7,2),
	                                            MID(HEX(d.`Collectionid`), 5,2),
	                                            MID(HEX(d.`Collectionid`), 3,2),
	                                            LEFT(HEX(d.`Collectionid`), 2),'-',
	                                            MID(HEX(d.`Collectionid`), 11,2),
	                                            MID(HEX(d.`Collectionid`), 9,2),'-',
	                                            MID(HEX(d.`Collectionid`), 15,2),
	                                            MID(HEX(d.`Collectionid`), 13,2),'-',
	                                            MID(HEX(d.`Collectionid`), 17,4), '-', 
	                                            RIGHT(HEX(d.`Collectionid`), 12))) USING latin1) as `audiocontainer_collectionid`
                                            FROM Fields f
	                                        INNER JOIN DataObjects d ON f.DataObjectid = d.id
	                                        WHERE FieldTypeid = UNHEX('DB8AA96D2EB6B74FBB01793A8CF1A8BB')
	                                        AND `value` = @audioId
                                            AND d.`status` = 1
                                        );";

                    cmd.Parameters.Add(audioIdParam);

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            var list = new List<string>();
                            for (int i = 0; i < result.FieldCount; ++i)
                            {
                                list.Add(result.IsDBNull(i) ? null : result.GetStringLoose(i));
                            }

                            retList.Add(list);
                        }
                    }
                }
            }

            return retList;
        }
    }
}
