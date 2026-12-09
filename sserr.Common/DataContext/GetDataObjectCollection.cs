using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public Collection GetDataObjectCollection(Guid silo, Guid collection_id, int depth = 0, bool getTypeAheadFields = false, bool getQueryFields = false)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        var collection = _getCollection(conn, transaction, collection_id, silo);

                        if (collection != null && collection.dataObjects != null && collection.dataObjects.Count > 0)
                        {
                            var dataObjects = collection.dataObjects.ToList();
                            var objectsWithReferences = collection.dataObjects
                                                                  .Where(d => d.fields.Any(f => f.FieldType.controlType == FieldControlType.reference || f.FieldType.controlType == FieldControlType.collectionreference || f.FieldType.controlType == FieldControlType.typeahead || f.FieldType.controlType == FieldControlType.referencedropdown))
                                                                  .ToList();

                            if (objectsWithReferences.Count() > 0)
                            {
                                _loadReferenceData(conn, transaction, objectsWithReferences, depth, getTypeAheadFields);
                            }
                            else if (getTypeAheadFields)
                            {
                                _loadTypeAheadData(conn, transaction, dataObjects);
                            }
                            else
                            {
                                _loadOptionData(conn, transaction, dataObjects, false);
                            }

                            if (getQueryFields)
                            {
                                _loadQueryFieldData(conn, transaction, dataObjects);
                            }
                        }

                        transaction.Commit();

                        return collection;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw ex;
                    }
                }
            }
        }

        private Collection _getCollection(DbConnection conn, DbTransaction transaction, Guid id, Guid silo)
        {
            Collection collection = null;

            using (var cmd = conn.CreateCommand())
            {
                var idParam = new MySqlParameter("@id", MySqlDbType.String);
                idParam.Value = getGuidForMySql(id);

                var siloParam = new MySqlParameter("@silo", MySqlDbType.String);
                siloParam.Value = getGuidForMySql(silo);

                cmd.Transaction = transaction;
                cmd.Parameters.Add(idParam);
                cmd.Parameters.Add(siloParam);
                cmd.CommandText = @"

                    SELECT c.id,
						   c.silo,
                           c.`status`,  
                           d.id,
	                       d.templateId,
                           d.`status`,
                           d.CreatedBy,
                           d.Created,
                           d.ModifiedBy,
                           d.Modified,
                           f.id,
                           f.`value`,
                           f.FieldTypeid,
                           ft.`key`,
                           ft.templateGuid,
                           ft.label,
                           ft.disabled,
                           ft.hidden,
                           ft.required,
                           ft.fullTextSearchable,
                           ft.`order`,
                           ft.controlType,
                           ft.`type`,
                           ft.optionSet,
                           ft.pattern,
                           ft.inlineStyle,
                           ft.identity,
                           ft.queryText,
                           ft.valueProtected
                    FROM Collections c
                    LEFT JOIN DataObjects d ON c.id = d.Collectionid AND d.`status` = 1
                    LEFT JOIN Fields f ON d.id = f.DataObjectid
                    LEFT JOIN FieldTypes ft ON f.FieldTypeid = ft.id
                    WHERE c.id =  UNHEX(@id) AND c.silo = UNHEX(@silo);

                ";

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        if (!result.IsDBNull(0))
                        {
                            if (collection == null)
                            {
                                collection = new Collection();
                                collection.dataObjects = new List<DataObject>();
                                collection.fields = new List<Field>();
                                collection.id = result.GetGuid(0);

                                if (!result.IsDBNull(1))
                                {
                                    collection.silo = result.GetGuid(1);
                                }

                                if (!result.IsDBNull(2))
                                {
                                    if (Enum.TryParse(result.GetStringLoose(2), out DataObjectStatus status))
                                    {
                                        collection.status = status;
                                    }
                                }
                            }

                            if (!result.IsDBNull(3))
                            {
                                var dataObjectId = result.GetGuid(3);
                                var dataObject = collection.dataObjects.SingleOrDefault(d => d.id == dataObjectId);

                                if (dataObject == null)
                                {
                                    dataObject = new DataObject();
                                    dataObject.fields = new List<Field>();
                                    dataObject.id = dataObjectId;

                                    if (!result.IsDBNull(4))
                                    {
                                        dataObject.templateId = result.GetGuid(4);
                                    }

                                    if (!result.IsDBNull(5))
                                    {
                                        if (Enum.TryParse(result.GetStringLoose(5), out DataObjectStatus status))
                                        {
                                            dataObject.status = status;
                                        }
                                    }

                                    if (!result.IsDBNull(6))
                                    {
                                        dataObject.CreatedBy = result.GetStringLoose(6);
                                    }

                                    if (!result.IsDBNull(7))
                                    {
                                        if (DateTime.TryParse(result.GetStringLoose(7), out DateTime dt))
                                        {
                                            dataObject.Created = dt;
                                        }
                                    }

                                    if (!result.IsDBNull(8))
                                    {
                                        dataObject.ModifiedBy = result.GetStringLoose(8);
                                    }

                                    if (!result.IsDBNull(9))
                                    {
                                        if (DateTime.TryParse(result.GetStringLoose(9), out DateTime dt))
                                        {
                                            dataObject.Modified = dt;
                                        }
                                    }

                                    collection.dataObjects.Add(dataObject);
                                }

                                if (!result.IsDBNull(10))
                                {
                                    var field = new Field();
                                    field.DataObject = dataObject;
                                    field.id = result.GetGuid(10);

                                    if (!result.IsDBNull(11))
                                    {
                                        field.value = result.GetStringLoose(11);
                                    }

                                    if (!result.IsDBNull(12))
                                    {
                                        field.FieldType = new FieldType();
                                        field.FieldType.id = result.GetGuid(12);

                                        if (!result.IsDBNull(13))
                                        {
                                            field.FieldType.key = result.GetStringLoose(13);
                                        }

                                        if (!result.IsDBNull(14))
                                        {
                                            field.FieldType.templateGuid = result.GetStringLoose(14);
                                        }

                                        if (!result.IsDBNull(15))
                                        {
                                            field.FieldType.label = result.GetStringLoose(15);
                                        }

                                        if (!result.IsDBNull(16))
                                        {
                                            if (Enum.TryParse(result.GetStringLoose(16), out DisabledStatus status))
                                            {
                                                field.FieldType.disabled = status;
                                            }
                                        }

                                        if (!result.IsDBNull(17))
                                        {
                                            if (Enum.TryParse(result.GetStringLoose(17), out HiddenStatus status))
                                            {
                                                field.FieldType.hidden = status;
                                            }
                                        }

                                        if (!result.IsDBNull(18))
                                        {
                                            if (Enum.TryParse(result.GetStringLoose(18), out RequiredStatus status))
                                            {
                                                field.FieldType.required = status;
                                            }
                                        }

                                        if (!result.IsDBNull(19))
                                        {
                                            if (Enum.TryParse(result.GetStringLoose(19), out FullTextStatus status))
                                            {
                                                field.FieldType.fullTextSearchable = status;
                                            }
                                        }

                                        if (!result.IsDBNull(20) && int.TryParse(result.GetStringLoose(20), out int order))
                                        {
                                            field.FieldType.order = order;
                                        }

                                        if (!result.IsDBNull(21))
                                        {
                                            if (Enum.TryParse(result.GetStringLoose(21), out FieldControlType type))
                                            {
                                                field.FieldType.controlType = type;
                                            }
                                        }

                                        if (!result.IsDBNull(22))
                                        {
                                            if (Enum.TryParse(result.GetStringLoose(22), out FieldTextBoxType type))
                                            {
                                                field.FieldType.type = type;
                                            }
                                        }

                                        if (!result.IsDBNull(23))
                                        {
                                            field.FieldType.optionSet = result.GetGuid(23);
                                        }

                                        if (!result.IsDBNull(24))
                                        {
                                            field.FieldType.pattern = result.GetStringLoose(24);
                                        }

                                        if (!result.IsDBNull(25))
                                        {
                                            field.FieldType.inlineStyle = result.GetStringLoose(25);
                                        }

                                        if (!result.IsDBNull(26) && int.TryParse(result.GetStringLoose(26), out int identity))
                                        {
                                            field.FieldType.identity = identity;
                                        }

                                        if (!result.IsDBNull(27))
                                        {
                                            field.FieldType.queryText = result.GetStringLoose(27);
                                        }

                                        if (!result.IsDBNull(28))
                                        {
                                            field.FieldType.valueProtected = result.GetInt32(28);
                                        }
                                    }

                                    dataObject.fields.Add(field);
                                }
                            }
                        }
                    }
                }
            }

            return collection;
        }

        private List<Collection> _getCollections(DbConnection conn, DbTransaction transaction, string predicate)
        {
            var collections = new List<Collection>();

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = string.Format(@"

                    SELECT c.id,
						   c.silo,
                           c.`status`,  
                           d.id,
	                       d.templateId,
                           d.`status`,
                           d.CreatedBy,
                           d.Created,
                           d.ModifiedBy,
                           d.Modified,
                           f.id,
                           f.`value`,
                           f.FieldTypeid,
                           ft.`key`,
                           ft.templateGuid,
                           ft.label,
                           ft.disabled,
                           ft.hidden,
                           ft.required,
                           ft.fullTextSearchable,
                           ft.`order`,
                           ft.controlType,
                           ft.`type`,
                           ft.optionSet,
                           ft.pattern,
                           ft.inlineStyle,
                           ft.identity,
                           ft.queryText,
                           ft.valueProtected
                    FROM Collections c
                    LEFT JOIN DataObjects d ON c.id = d.Collectionid AND d.`status` = 1
                    LEFT JOIN Fields f ON d.id = f.DataObjectid
                    LEFT JOIN FieldTypes ft ON f.FieldTypeid = ft.id
                    WHERE {0};

                ", predicate);

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        if (!result.IsDBNull(0))
                        {
                            var collectionId = result.GetGuid(0);
                            var collection = collections.SingleOrDefault(d => d.id == collectionId);

                            if (collection == null)
                            {
                                collection = new Collection();
                                collection.dataObjects = new List<DataObject>();
                                collection.fields = new List<Field>();
                                collection.id = result.GetGuid(0);

                                if (!result.IsDBNull(1))
                                {
                                    collection.silo = result.GetGuid(1);
                                }

                                if (!result.IsDBNull(2))
                                {
                                    if (Enum.TryParse(result.GetStringLoose(2), out DataObjectStatus status))
                                    {
                                        collection.status = status;
                                    }
                                }

                                collections.Add(collection);
                            }

                            if (!result.IsDBNull(3))
                            {
                                var dataObjectId = result.GetGuid(3);
                                var dataObject = collection.dataObjects.SingleOrDefault(d => d.id == dataObjectId);

                                if (dataObject == null)
                                {
                                    dataObject = new DataObject();
                                    dataObject.fields = new List<Field>();
                                    dataObject.id = dataObjectId;

                                    if (!result.IsDBNull(4))
                                    {
                                        dataObject.templateId = result.GetGuid(4);
                                    }

                                    if (!result.IsDBNull(5))
                                    {
                                        if (Enum.TryParse(result.GetStringLoose(5), out DataObjectStatus status))
                                        {
                                            dataObject.status = status;
                                        }
                                    }

                                    if (!result.IsDBNull(6))
                                    {
                                        dataObject.CreatedBy = result.GetStringLoose(6);
                                    }

                                    if (!result.IsDBNull(7))
                                    {
                                        if (DateTime.TryParse(result.GetStringLoose(7), out DateTime dt))
                                        {
                                            dataObject.Created = dt;
                                        }
                                    }

                                    if (!result.IsDBNull(8))
                                    {
                                        dataObject.ModifiedBy = result.GetStringLoose(8);
                                    }

                                    if (!result.IsDBNull(9))
                                    {
                                        if (DateTime.TryParse(result.GetStringLoose(9), out DateTime dt))
                                        {
                                            dataObject.Modified = dt;
                                        }
                                    }

                                    collection.dataObjects.Add(dataObject);
                                }

                                if (!result.IsDBNull(10))
                                {
                                    var field = new Field();
                                    field.DataObject = dataObject;
                                    field.id = result.GetGuid(10);

                                    if (!result.IsDBNull(11))
                                    {
                                        field.value = result.GetStringLoose(11);
                                    }

                                    if (!result.IsDBNull(12))
                                    {
                                        field.FieldType = new FieldType();
                                        field.FieldType.id = result.GetGuid(12);

                                        if (!result.IsDBNull(13))
                                        {
                                            field.FieldType.key = result.GetStringLoose(13);
                                        }

                                        if (!result.IsDBNull(14))
                                        {
                                            field.FieldType.templateGuid = result.GetStringLoose(14);
                                        }

                                        if (!result.IsDBNull(15))
                                        {
                                            field.FieldType.label = result.GetStringLoose(15);
                                        }

                                        if (!result.IsDBNull(16))
                                        {
                                            if (Enum.TryParse(result.GetStringLoose(16), out DisabledStatus status))
                                            {
                                                field.FieldType.disabled = status;
                                            }
                                        }

                                        if (!result.IsDBNull(17))
                                        {
                                            if (Enum.TryParse(result.GetStringLoose(17), out HiddenStatus status))
                                            {
                                                field.FieldType.hidden = status;
                                            }
                                        }

                                        if (!result.IsDBNull(18))
                                        {
                                            if (Enum.TryParse(result.GetStringLoose(18), out RequiredStatus status))
                                            {
                                                field.FieldType.required = status;
                                            }
                                        }

                                        if (!result.IsDBNull(19))
                                        {
                                            if (Enum.TryParse(result.GetStringLoose(19), out FullTextStatus status))
                                            {
                                                field.FieldType.fullTextSearchable = status;
                                            }
                                        }

                                        if (!result.IsDBNull(20) && int.TryParse(result.GetStringLoose(20), out int order))
                                        {
                                            field.FieldType.order = order;
                                        }

                                        if (!result.IsDBNull(21))
                                        {
                                            if (Enum.TryParse(result.GetStringLoose(21), out FieldControlType type))
                                            {
                                                field.FieldType.controlType = type;
                                            }
                                        }

                                        if (!result.IsDBNull(22))
                                        {
                                            if (Enum.TryParse(result.GetStringLoose(22), out FieldTextBoxType type))
                                            {
                                                field.FieldType.type = type;
                                            }
                                        }

                                        if (!result.IsDBNull(23))
                                        {
                                            field.FieldType.optionSet = result.GetGuid(23);
                                        }

                                        if (!result.IsDBNull(24))
                                        {
                                            field.FieldType.pattern = result.GetStringLoose(24);
                                        }

                                        if (!result.IsDBNull(25))
                                        {
                                            field.FieldType.inlineStyle = result.GetStringLoose(25);
                                        }

                                        if (!result.IsDBNull(26) && int.TryParse(result.GetStringLoose(26), out int identity))
                                        {
                                            field.FieldType.identity = identity;
                                        }

                                        if (!result.IsDBNull(27))
                                        {
                                            field.FieldType.queryText = result.GetStringLoose(27);
                                        }

                                        if (!result.IsDBNull(28) && int.TryParse(result.GetStringLoose(28), out int valueProtected))
                                        {
                                            field.FieldType.valueProtected = valueProtected;
                                        }
                                    }

                                    dataObject.fields.Add(field);
                                }
                            }
                        }
                    }
                }
            }

            return collections;
        }
    }
}
