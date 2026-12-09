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
        public IEnumerable<IEnumerable<string>> GetAudioActivitiesByParticipant(int participantId)
        {
            var retList = new List<IEnumerable<string>>();

            var participantIdParam = new MySqlParameter("@participantId", MySqlDbType.Int32);
            participantIdParam.Value = participantId;

            var roleMappings = new List<Tuple<string, string>>();

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"SELECT CONVERT(LOWER(CONCAT('7817cbdf-1de3-47b5-a952-c189b4a3a071_',
		                                        MID(HEX(d.`Collectionid`), 7, 2),
		                                        MID(HEX(d.`Collectionid`), 5, 2),
		                                        MID(HEX(d.`Collectionid`), 3, 2),
		                                        LEFT(HEX(d.`Collectionid`), 2), '-',
		                                        MID(HEX(d.`Collectionid`), 11, 2),
		                                        MID(HEX(d.`Collectionid`), 9, 2), '-',
		                                        MID(HEX(d.`Collectionid`), 15, 2),
		                                        MID(HEX(d.`Collectionid`), 13, 2), '-',
		                                        MID(HEX(d.`Collectionid`), 17, 4), '-',
		                                        RIGHT(HEX(d.`Collectionid`), 12))) USING latin1) as `contributorcollectionid`,
		                                        (SELECT kvp.`value` FROM Fields fp INNER JOIN `KeyValuePair` kvp ON kvp.setId = UNHEX('2AD77C16BED711E9BF57129D27A4875A') AND kvp.`key` = fp.`value` WHERE fp.DataObjectid = d.id AND fp.FieldTypeid = UNHEX('6AA7982A420E11EABF57129D27A4875A')) as `function`
                                        FROM Fields f
                                        INNER JOIN DataObjects d ON f.DataObjectid = d.id
                                        WHERE d.`status` = 1 AND FieldTypeid = UNHEX('1D9E51B4420E11EABF57129D27A4875A')
                                         AND `value` = (
	                                        SELECT
		                                        CONVERT(LOWER(CONCAT(
		                                        MID(HEX(`DataObjectid`), 7, 2),
		                                        MID(HEX(`DataObjectid`), 5, 2),
		                                        MID(HEX(`DataObjectid`), 3, 2),
		                                        LEFT(HEX(`DataObjectid`), 2), '-',
		                                        MID(HEX(`DataObjectid`), 11, 2),
		                                        MID(HEX(`DataObjectid`), 9, 2), '-',
		                                        MID(HEX(`DataObjectid`), 15, 2),
		                                        MID(HEX(`DataObjectid`), 13, 2), '-',
		                                        MID(HEX(`DataObjectid`), 17, 4), '-',
		                                        RIGHT(HEX(`DataObjectid`), 12))) USING latin1) AS `ParticipantId`
	                                        FROM Fields WHERE FieldTypeid = UNHEX('01DC34FC2289A34EB6BEC7E68FEE1207') and `value` = @participantId
                                        );";

                    cmd.Parameters.Add(participantIdParam);

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            var roleId = result.GetStringLoose(0);
                            var role = result.GetStringLoose(1);

                            roleMappings.Add(new Tuple<string, string>(roleId, role));
                        }
                    }
                }

                using (var cmd = conn.CreateCommand())
                {
                    var roleIds = string.Join(',', roleMappings.Select(e => "'" + e.Item1 + "'"));

                    if (string.IsNullOrWhiteSpace(roleIds))
                    {
                        return retList;
                    }

                    cmd.CommandText = string.Format(@" SELECT
	                                                    LOWER(CONCAT(
			                                                    MID(HEX(dataObjs.id), 7, 2),
			                                                    MID(HEX(dataObjs.id), 5, 2),
			                                                    MID(HEX(dataObjs.id), 3, 2),
			                                                    LEFT(HEX(dataObjs.id), 2), '-',
			                                                    MID(HEX(dataObjs.id), 11, 2),
			                                                    MID(HEX(dataObjs.id), 9, 2), '-',
			                                                    MID(HEX(dataObjs.id), 15, 2),
			                                                    MID(HEX(dataObjs.id), 13, 2), '-',
			                                                    MID(HEX(dataObjs.id), 17, 4), '-',
			                                                    RIGHT(HEX(dataObjs.id), 12)
	                                                    )) as `audioGuid`,
	                                                    (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('3CD395D9ADCEBC4D914D8B63C25A0099') and DataObjectid = dataObjs.id ) as `recordedDate`,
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
		                                                    )) from Fields WHERE FieldTypeid = UNHEX('8F3EB9E2C94EB64C9BB22A87E6396D64') and DataObjectid = dataObjs.id 
	                                                    )) as `series`,
                                                        (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('C6891DF83DD2FF4EAA6B52781290036D') and DataObjectid = dataObjs.id ) as `season`,
	                                                    (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('C1F6632B919F124FA2DAEFED72F4F311') and DataObjectid = dataObjs.id ) as `id`,
	                                                    (SELECT kvp.`value` from Fields sf INNER JOIN `KeyValuePair` kvp ON kvp.setId = UNHEX('60BED551D52DF24DA91BEA7AAA337C23') AND kvp.`key` = sf.`value` WHERE sf.FieldTypeid = UNHEX('49ACBD268B2F8446B58E545DF94D17D9') and sf.DataObjectid = dataObjs.id ) as `source`,
	                                                    (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('BD930DA2D5F1944F8345B5CAE2FB48F2') and DataObjectid = dataObjs.id ) as `title`,
	                                                    (SELECT `value` from Fields WHERE FieldTypeid = UNHEX('83DA3E3ABF5B9E498C89DB9C471C3EB0') and DataObjectid = dataObjs.id ) as `recordedTime`,
	                                                    `value`
                                                    FROM (
	                                                    SELECT DataObjectId as `id`, `value`
	                                                    FROM Fields 
	                                                    WHERE 
	                                                    `value` IN ({0}) 
	                                                     AND FieldTypeid = UNHEX('7E98FFC2A391114F887092F977B3FCC1')
                                                     ) as dataObjs;", roleIds);

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            var list = new List<string>();
                            for (int i = 0; i < 8; ++i)
                            {
                                list.Add(result.IsDBNull(i) ? null : result.GetStringLoose(i));
                            }

                            var val = result.IsDBNull(8) ? null : result.GetStringLoose(8);

                            list.Add(roleMappings.Where(e => e.Item1 == val).Select(e => e.Item2).FirstOrDefault());

                            retList.Add(list);
                        }
                    }
                }
            }

            return retList;
        }
    }
}
