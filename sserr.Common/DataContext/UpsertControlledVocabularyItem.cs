using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;

namespace sserr.Common
{
    public partial class DataContext
    {
        public int UpsertControlledVocabularyItem(TaxonomyVocabularyItem item)
        {
            int id = -1;

            var setIdparam = new MySqlParameter("@setId", MySqlDbType.String);
            setIdparam.Value = getGuidForMySql(item.setId);

            var orderParam = new MySqlParameter("@order", MySqlDbType.Int32);
            orderParam.Value = item.order;

            var valueParam = new MySqlParameter("@value", MySqlDbType.String);
            valueParam.Value = item.value;

            var fieldTypeIdParam = new MySqlParameter("@FieldTypeid", MySqlDbType.String);
            fieldTypeIdParam.Value = getGuidForMySql(item.fieldTypeId);

            var isActiveParam = new MySqlParameter("@isActive", MySqlDbType.Int32);
            isActiveParam.Value = item.isActive;

            var descriptionParam = new MySqlParameter("@description", MySqlDbType.String);
            descriptionParam.Value = item.description;

            // Only set on hierarchical sets such as goals; flat vocabularies always pass null here.
            var parentKeyParam = new MySqlParameter("@parentKey", MySqlDbType.Int32);
            parentKeyParam.Value = (object)item.parentKey ?? DBNull.Value;

            if (item.key == -1)
            {
                using (var conn = CreateConnection())
                {
                    conn.Open();

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = @"INSERT INTO `KeyValuePair` ( `setId`, `order`, `key`, `value`, `FieldTypeid`, `isActive`, `description`, `parentKey` )
                                            SELECT UNHEX(@setId), @order, MAX( CAST( `key` AS UNSIGNED ) ) + 1, @value, UNHEX(@FieldTypeid), @isActive, @description, @parentKey FROM `KeyValuePair` WHERE setId = UNHEX(@setId);
                                            SELECT MAX( CAST( `key` AS UNSIGNED ) ) FROM `KeyValuePair` WHERE setId = UNHEX(@setId)";

                        cmd.Parameters.Add(setIdparam);
                        cmd.Parameters.Add(orderParam);
                        cmd.Parameters.Add(valueParam);
                        cmd.Parameters.Add(fieldTypeIdParam);
                        cmd.Parameters.Add(isActiveParam);
                        cmd.Parameters.Add(descriptionParam);
                        cmd.Parameters.Add(parentKeyParam);

                        using (var result = cmd.ExecuteReader())
                        {
                            if (result.Read())
                            {
                                id = result.GetInt32(0);
                            }
                        }
                    }
                }
            }
            else
            {
                id = item.key;

                var keyParam = new MySqlParameter("@key", MySqlDbType.String);
                keyParam.Value = id;

                // parentKey is intentionally not updatable here: a node's hierarchy position is
                // tied to its code (see goal taxonomy import), so an existing item can't be re-parented.
                Database.ExecuteSqlRaw(
                    "UPDATE `KeyValuePair` SET `description` = @description, `isActive` = @isActive, `value` = @value WHERE `key` = @key AND `setId` = UNHEX(@setId)",
                    descriptionParam, isActiveParam, valueParam, keyParam, setIdparam
                );
            }

            return id;
        }
    }
}
