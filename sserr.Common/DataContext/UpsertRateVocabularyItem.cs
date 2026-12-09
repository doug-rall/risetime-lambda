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
        public int UpsertRateVocabularyItem(FunctionVocabularyItem item)
        {
            int id = -1;

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        var query = string.Empty;

                        var setId = new Guid("4a1b1c14-d8be-e911-bf57-129d27a4875a");
                        var fieldTypeId = new Guid("8e285bac-d7be-e911-bf57-129d27a4875a");

                        var setIdparam = new MySqlParameter("@setId", MySqlDbType.String);
                        setIdparam.Value = getGuidForMySql(new Guid("4a1b1c14-d8be-e911-bf57-129d27a4875a"));

                        var orderParam = new MySqlParameter("@order", MySqlDbType.Int32);
                        orderParam.Value = item.order;

                        var valueParam = new MySqlParameter("@value", MySqlDbType.String);
                        valueParam.Value = item.value;

                        var fieldTypeIdParam = new MySqlParameter("@FieldTypeid", MySqlDbType.String);
                        fieldTypeIdParam.Value = getGuidForMySql(new Guid("8e285bac-d7be-e911-bf57-129d27a4875a"));

                        var isActiveParam = new MySqlParameter("@isActive", MySqlDbType.Int32);
                        isActiveParam.Value = item.isActive;

                        var descriptionParam = new MySqlParameter("@description", MySqlDbType.String);
                        descriptionParam.Value = item.description;

                        if (item.key == -1)
                        {
                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.Transaction = transaction;
                                cmd.CommandText = @"INSERT INTO `KeyValuePair` ( `setId`, `order`, `key`, `value`, `FieldTypeid`, `isActive`, `description` )
                                                    SELECT UNHEX(@setId), @order, MAX( CAST( `key` AS UNSIGNED ) ) + 1, @value, UNHEX(@FieldTypeid), @isActive, @description FROM `KeyValuePair` WHERE setId = UNHEX(@setId);
                                                    SELECT MAX( CAST( `key` AS UNSIGNED ) ) FROM `KeyValuePair` WHERE setId = UNHEX(@setId);";

                                cmd.Parameters.Add(setIdparam);
                                cmd.Parameters.Add(orderParam);
                                cmd.Parameters.Add(valueParam);
                                cmd.Parameters.Add(fieldTypeIdParam);
                                cmd.Parameters.Add(isActiveParam);
                                cmd.Parameters.Add(descriptionParam);

                                using (var result = cmd.ExecuteReader())
                                {
                                    if (result.Read())
                                    {
                                        id = result.GetInt32(0);
                                    }
                                }
                            }

                            if (id != -1 && item.associations != null && item.associations.Count > 0)
                            {
                                item.associations.ForEach(a =>
                                {
                                    query += string.Format("INSERT INTO `RateGuild` (`RateId`, `GuildId`) VALUES ({0}, {1});", id, a);
                                });
                            }
                        }
                        else
                        {
                            id = item.key;

                            var associations = new List<int>();
                            var keyParam = new MySqlParameter("@key", MySqlDbType.String);
                            keyParam.Value = id;

                            var keyIntParam = new MySqlParameter("@keyInt", MySqlDbType.Int32);
                            keyIntParam.Value = id;

                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.CommandText = @"UPDATE `KeyValuePair` SET `value` = @value, `description` = @description, `isActive` = @isActive WHERE `key` = @key AND `setId` = UNHEX(@setId);
                                                    SELECT `GuildId` FROM `RateGuild` WHERE `RateId` = @keyInt;";

                                cmd.Parameters.Add(keyParam);
                                cmd.Parameters.Add(keyIntParam);
                                cmd.Parameters.Add(valueParam);
                                cmd.Parameters.Add(setIdparam);
                                cmd.Parameters.Add(isActiveParam);
                                cmd.Parameters.Add(descriptionParam);

                                using (var result = cmd.ExecuteReader())
                                {
                                    while (result.Read())
                                    {
                                        if (!result.IsDBNull(0))
                                        {
                                            associations.Add(result.GetInt32(0));
                                        }
                                    }
                                }
                            }

                            var inserts = item.associations.Where(a => !associations.Contains(a)).ToList();
                            var deletes = associations.Where(a => !item.associations.Contains(a)).ToList();

                            inserts.ForEach(i =>
                            {
                                query += string.Format("INSERT INTO `RateGuild` (`RateId`, `GuildId`) VALUES ({0}, {1});", id, i);
                            });

                            deletes.ForEach(d =>
                            {
                                query += string.Format("DELETE FROM `RateGuild` WHERE `RateId` = {0} AND `GuildId` = {1};", id, d);
                            });
                        }

                        if (query != string.Empty)
                        {
                            using (var cmd = conn.CreateCommand())
                            {
                                cmd.Transaction = transaction;
                                cmd.CommandText = query;
                                cmd.ExecuteNonQuery();
                            }
                        }

                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw ex;
                    }
                }
            }

            return id;
        }
    }
}
