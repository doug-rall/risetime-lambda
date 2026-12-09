using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IDataObject CreateDataObject(Guid objectTypeId, int depth = 0)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        var dataObject = _createDataObject(conn, transaction, objectTypeId, depth);

                        transaction.Commit();

                        return dataObject;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw ex;
                    }
                }
            }
        }

        private IDataObject _createDataObject(DbConnection conn, DbTransaction transaction, Guid objectTypeId, int depth = 0)
        {
            var objectType = _getObjectType(conn, transaction, objectTypeId);

            if (objectType != null)
            {
                if (objectType.collectionChildType != Guid.Empty)
                {
                    var collectionChildObjectType = _getObjectType(conn, transaction, objectType.collectionChildType);
                    var collection = new Collection(this, objectType, collectionChildObjectType.fieldTypes);

                    _loadReferenceData(conn, transaction, collection, depth);

                    return collection;
                }
                else
                {
                    var dataObject = new DataObject(this, objectType);

                    _loadReferenceData(conn, transaction, dataObject, depth);

                    return dataObject;
                }
            }
            else
            {
                throw new ArgumentException("unknown data type: " + objectTypeId.ToString());
            }
        }

        private ObjectType _getObjectType(DbConnection conn, DbTransaction transaction, Guid id)
        {
            ObjectType objectType = null;
            var fieldTypes = new List<FieldType>();

            using (var cmd = conn.CreateCommand())
            {
                var idParam = new MySqlParameter("@id", MySqlDbType.String);
                idParam.Value = getGuidForMySql(id);

                cmd.Transaction = transaction;
                cmd.Parameters.Add(idParam);
                cmd.CommandText = @"

                    SELECT d.id,
	                       d.collectionChildType,
                           f.id,
	                       f.`key`,
	                       f.templateGuid,
	                       f.label,
	                       f.disabled,
	                       f.hidden,
	                       f.required,
	                       f.fullTextSearchable,
	                       f.`order`,
	                       f.controlType,
	                       f.`type`,
	                       f.optionSet,
	                       f.pattern,
	                       f.inlineStyle,
	                       f.identity,
	                       f.queryText,
	                       f.valueProtected
                    FROM DataObjectTypes d
                    LEFT JOIN FieldTypes f ON d.id = f.ObjectTypeid
                    WHERE d.id = UNHEX(@id);

                ";

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        if (!result.IsDBNull(0))
                        {
                            if (objectType == null)
                            {
                                objectType = new ObjectType();
                                objectType.id = result.GetGuid(0);

                                if (!result.IsDBNull(1))
                                {
                                    objectType.collectionChildType = result.GetGuid(1);
                                }
                            }

                            if (!result.IsDBNull(2))
                            {
                                var fieldType = new FieldType();
                                fieldType.id = result.GetGuid(2);

                                if (!result.IsDBNull(3))
                                {
                                    fieldType.key = result.GetStringLoose(3);
                                }

                                if (!result.IsDBNull(4))
                                {
                                    fieldType.templateGuid = result.GetStringLoose(4);
                                }

                                if (!result.IsDBNull(5))
                                {
                                    fieldType.label = result.GetStringLoose(5);
                                }

                                if (!result.IsDBNull(6))
                                {
                                    if (Enum.TryParse(result.GetStringLoose(6), out DisabledStatus status))
                                    {
                                        fieldType.disabled = status;
                                    }
                                }

                                if (!result.IsDBNull(7))
                                {
                                    if (Enum.TryParse(result.GetStringLoose(7), out HiddenStatus status))
                                    {
                                        fieldType.hidden = status;
                                    }
                                }

                                if (!result.IsDBNull(8))
                                {
                                    if (Enum.TryParse(result.GetStringLoose(8), out RequiredStatus status))
                                    {
                                        fieldType.required = status;
                                    }
                                }

                                if (!result.IsDBNull(9))
                                {
                                    if (Enum.TryParse(result.GetStringLoose(9), out FullTextStatus status))
                                    {
                                        fieldType.fullTextSearchable = status;
                                    }
                                }

                                if (!result.IsDBNull(10) && int.TryParse(result.GetStringLoose(10), out int order))
                                {
                                    fieldType.order = order;
                                }

                                if (!result.IsDBNull(11))
                                {
                                    if (Enum.TryParse(result.GetStringLoose(11), out FieldControlType type))
                                    {
                                        fieldType.controlType = type;
                                    }
                                }

                                if (!result.IsDBNull(12))
                                {
                                    if (Enum.TryParse(result.GetStringLoose(12), out FieldTextBoxType type))
                                    {
                                        fieldType.type = type;
                                    }
                                }

                                if (!result.IsDBNull(13))
                                {
                                    fieldType.optionSet = result.GetGuid(13);
                                }

                                if (!result.IsDBNull(14))
                                {
                                    fieldType.pattern = result.GetStringLoose(14);
                                }

                                if (!result.IsDBNull(15))
                                {
                                    fieldType.inlineStyle = result.GetStringLoose(15);
                                }

                                if (!result.IsDBNull(16) && int.TryParse(result.GetStringLoose(16), out int identity))
                                {
                                    fieldType.identity = identity;
                                }

                                if (!result.IsDBNull(17))
                                {
                                    fieldType.queryText = result.GetStringLoose(17);
                                }

                                if (!result.IsDBNull(18) && int.TryParse(result.GetStringLoose(18), out int valueProtected))
                                {
                                    fieldType.valueProtected = valueProtected;
                                }

                                fieldTypes.Add(fieldType);
                            }
                        }
                    }
                }
            }

            if (objectType != null)
            {
                objectType.fieldTypes = fieldTypes;
            }

            return objectType;
        }
    }
}
