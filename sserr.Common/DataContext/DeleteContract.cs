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
        public string DeleteContract(Guid id)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string contractDataObjectId = null;
                        string collectionid = null;
                        string collectionsilo = null;
                        string function = null;
                        string guild = null;
                        string season = null;
                        string series = null;

                        var contractSeasons = new List<int>();

                        var talentRecords = new List<Tuple<string, string, string, string>>();

                        using (var cmd = conn.CreateCommand())
                        {
                            var idParam = new MySqlParameter("@id", MySqlDbType.String);
                            contractDataObjectId = getGuidForMySql(id);
                            idParam.Value = contractDataObjectId;
                            cmd.Parameters.Add(idParam);

                            cmd.Transaction = transaction;

                            //gets contract data
                            cmd.CommandText = @"SELECT
                                                HEX(dataObjs.Collectionid) as `CollectionId`,
                                                HEX(dataObjs.Collectionsilo) as `Collectionsilo`,
                                                fFunction.`value` as `function`,
                                                fGuild.`value` as `guild`,
                                                fSeason.`value` as `season`,
                                                HEX(UNHEX(CONCAT(      
                                                              SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 7, 2),
                                                              SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 5, 2),
                                                              SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 3, 2),
                                                              SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 1, 2),
                                                              SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 11, 2),
                                                              SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 9, 2),
                                                              SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 15, 2),
                                                              SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 13, 2),
                                                              SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 17, 17)
                                                       )))  as `series`
                                                FROM DataObjects dataObjs
                                                LEFT OUTER JOIN `Fields` fFunction ON fFunction.FieldTypeid = UNHEX('9B5624EBBAE411E9BF57129D27A4875A') and fFunction.DataObjectid = dataObjs.id
                                                LEFT OUTER JOIN `Fields` fGuild ON fGuild.FieldTypeid = UNHEX('88AE528EBAE411E9BF57129D27A4875A') and fGuild.DataObjectid = dataObjs.id
                                                LEFT OUTER JOIN `Fields` fSeason ON fSeason.FieldTypeid = UNHEX('941DCF6DBAE411E9BF57129D27A4875A') and fSeason.DataObjectid = dataObjs.id
                                                LEFT OUTER JOIN `Fields` fSeries ON fSeries.FieldTypeid = UNHEX('8D1D77A2BAE411E9BF57129D27A4875A') and fSeries.DataObjectid = dataObjs.id
                                                WHERE dataObjs.id = UNHEX( @id );";

                            using (var result = cmd.ExecuteReader())
                            {
                                while (result.Read())
                                {
                                    collectionid = result.GetStringLoose(0);
                                    collectionsilo = result.GetStringLoose(1);
                                    function = result.GetStringLoose(2);
                                    guild = result.GetStringLoose(3);
                                    season = result.GetStringLoose(4);
                                    series = result.GetStringLoose(5);
                                }
                            }
                        }

                        if (contractDataObjectId != null && collectionid != null && collectionsilo != null && function != null && guild != null && season != null && series != null)
                        {
                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.Transaction = transaction;

                                //gets max season from natching contracts
                                cmd.CommandText = string.Format(@"

                                            SELECT
                                            fSeason.`value` as `season`
                                            FROM DataObjects dataObjs
                                            LEFT OUTER JOIN `Fields` fFunction ON fFunction.FieldTypeid = UNHEX('9B5624EBBAE411E9BF57129D27A4875A') and fFunction.DataObjectid = dataObjs.id
                                            LEFT OUTER JOIN `Fields` fGuild ON fGuild.FieldTypeid = UNHEX('88AE528EBAE411E9BF57129D27A4875A') and fGuild.DataObjectid = dataObjs.id
                                            LEFT OUTER JOIN `Fields` fSeason ON fSeason.FieldTypeid = UNHEX('941DCF6DBAE411E9BF57129D27A4875A') and fSeason.DataObjectid = dataObjs.id
                                            LEFT OUTER JOIN `Fields` fSeries ON fSeries.FieldTypeid = UNHEX('8D1D77A2BAE411E9BF57129D27A4875A') and fSeries.DataObjectid = dataObjs.id
                                            WHERE 
                                            dataObjs.Collectionid = UNHEX('{0}')
                                            AND dataObjs.Collectionsilo = UNHEX('{1}')
                                            -- AND dataObjs.id = UNHEX('{2}')
                                            AND fFunction.`value` = '{3}' 
                                            AND fGuild.`value` = '{4}' 
                                            AND UNHEX(CONCAT(      
                                                          SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 7, 2),
                                                          SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 5, 2),
                                                          SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 3, 2),
                                                          SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 1, 2),
                                                          SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 11, 2),
                                                          SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 9, 2),
                                                          SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 15, 2),
                                                          SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 13, 2),
                                                          SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 17, 17)
                                                   )) = UNHEX('{5}');

                                ", collectionid, collectionsilo, contractDataObjectId, function, guild, series);

                                using (var result = cmd.ExecuteReader())
                                {
                                    while (result.Read())
                                    {
                                        contractSeasons.Add(GetSafeInt(result, 0));
                                    }
                                }
                            }



                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.Transaction = transaction;

                                //gets all talent records
                                cmd.CommandText = string.Format(@"

                                            SELECT
                                            HEX(dataObjs.id) as `DataObjectId`,
                                            fGuild.`value` as `guild`,
                                            fSeason.`value` as `season`,
                                            fFunction.`value` as `function`
                                            FROM DataObjects dataObjs
                                            LEFT OUTER JOIN `Fields` fContracts ON fContracts.FieldTypeid = UNHEX('4FD455F5BAC711E9BF57129D27A4875A') and fContracts.DataObjectid = dataObjs.id
                                            LEFT OUTER JOIN `Fields` fGuild ON fGuild.FieldTypeid = UNHEX('81AB5200BAC511E9BF57129D27A4875A') and fGuild.DataObjectid = dataObjs.id
                                            LEFT OUTER JOIN `Fields` fSeason ON fSeason.FieldTypeid = UNHEX('9A580C71BAC511E9BF57129D27A4875A') and fSeason.DataObjectid = dataObjs.id
                                            LEFT OUTER JOIN `Fields` fSeries ON fSeries.FieldTypeid = UNHEX('9464E55EBAC511E9BF57129D27A4875A') and fSeries.DataObjectid = dataObjs.id
                                            LEFT OUTER JOIN `Fields` fFunction ON fFunction.FieldTypeid = UNHEX('AC5B288EBED711E9BF57129D27A4875A') and fFunction.DataObjectid = dataObjs.id
                                            WHERE 
                                            UNHEX(CONCAT(      
                                                          SUBSTRING(REPLACE(LEFT(fContracts.`value`, 36), '-', ''), 7, 2),
                                                          SUBSTRING(REPLACE(LEFT(fContracts.`value`, 36), '-', ''), 5, 2),
                                                          SUBSTRING(REPLACE(LEFT(fContracts.`value`, 36), '-', ''), 3, 2),
                                                          SUBSTRING(REPLACE(LEFT(fContracts.`value`, 36), '-', ''), 1, 2),
                                                          SUBSTRING(REPLACE(LEFT(fContracts.`value`, 36), '-', ''), 11, 2),
                                                          SUBSTRING(REPLACE(LEFT(fContracts.`value`, 36), '-', ''), 9, 2),
                                                          SUBSTRING(REPLACE(LEFT(fContracts.`value`, 36), '-', ''), 15, 2),
                                                          SUBSTRING(REPLACE(LEFT(fContracts.`value`, 36), '-', ''), 13, 2),
                                                          SUBSTRING(REPLACE(LEFT(fContracts.`value`, 36), '-', ''), 17, 17)
                                                   )) = UNHEX('{0}')
                                            AND
                                            UNHEX(CONCAT(      
                                                          SUBSTRING(REPLACE(RIGHT(fContracts.`value`, 36), '-', ''), 7, 2),
                                                          SUBSTRING(REPLACE(RIGHT(fContracts.`value`, 36), '-', ''), 5, 2),
                                                          SUBSTRING(REPLACE(RIGHT(fContracts.`value`, 36), '-', ''), 3, 2),
                                                          SUBSTRING(REPLACE(RIGHT(fContracts.`value`, 36), '-', ''), 1, 2),
                                                          SUBSTRING(REPLACE(RIGHT(fContracts.`value`, 36), '-', ''), 11, 2),
                                                          SUBSTRING(REPLACE(RIGHT(fContracts.`value`, 36), '-', ''), 9, 2),
                                                          SUBSTRING(REPLACE(RIGHT(fContracts.`value`, 36), '-', ''), 15, 2),
                                                          SUBSTRING(REPLACE(RIGHT(fContracts.`value`, 36), '-', ''), 13, 2),
                                                          SUBSTRING(REPLACE(RIGHT(fContracts.`value`, 36), '-', ''), 17, 17)
                                                   )) = UNHEX('{1}')
                                            AND
                                            UNHEX(CONCAT(      
                                                          SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 7, 2),
                                                          SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 5, 2),
                                                          SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 3, 2),
                                                          SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 1, 2),
                                                          SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 11, 2),
                                                          SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 9, 2),
                                                          SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 15, 2),
                                                          SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 13, 2),
                                                          SUBSTRING(REPLACE(fSeries.`value`, '-', ''), 17, 17)
                                                   )) = UNHEX('{2}')
                                            AND fFunction.`value` = '{3}' 
                                            AND fGuild.`value` = '{4}';

                                ", collectionsilo, collectionid, series, function, guild);

                                using (var result = cmd.ExecuteReader())
                                {
                                    while (result.Read())
                                    {
                                        talentRecords.Add(new Tuple<string, string, string, string>(
                                            result.GetStringLoose(0),
                                            result.GetStringLoose(1),
                                            result.GetStringLoose(2),
                                            result.GetStringLoose(3)));
                                    }
                                }
                            }

                            int? newSeason = null;
                            string talentRecordToUpdate = null;

                            if (talentRecords.Count == 1)
                            {
                                var rec = talentRecords.First();
                                var s = Convert.ToInt32(season);

                                if (Convert.ToInt32(rec.Item3) == s)
                                {
                                    newSeason = contractSeasons.OrderByDescending(x => x).FirstOrDefault(x => x < s);
                                    talentRecordToUpdate = rec.Item1;
                                }
                            }

                            //update talent record
                            if (!newSeason.HasValue && talentRecordToUpdate != null)
                            {
                                using (var cmd = conn.CreateCommand())
                                {
                                    cmd.Transaction = transaction;
                                    cmd.CommandText = string.Format(@"

                                        UPDATE Fields
                                        SET `Value` = '{0}'
                                        WHERE FieldTypeid = UNHEX('9A580C71BAC511E9BF57129D27A4875A')
                                        AND DataObjectid = UNHEX('{1}');

                                    ", newSeason.Value, talentRecordToUpdate);

                                    var cnt = cmd.ExecuteNonQuery();
                                }
                            }
                        }

                        string ret = null;
                        ret = DeleteDataObject(conn, transaction, id, false);

                        if (ret == null)
                        {
                            transaction.Commit();
                        }
                        else
                        {
                            transaction.Rollback();
                        }

                        return ret;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return ex.Message + ex.StackTrace;
                    }
                }
            }
        }
    }
}
