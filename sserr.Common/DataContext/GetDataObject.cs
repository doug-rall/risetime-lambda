using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Text;

namespace sserr.Common
{
    public partial class DataContext
    {
        public DataObject GetDataObject(Guid id, bool getQueryFields = false, int depth = 0, bool getTypeAheads = false, bool ignoreStatus = false)
        {
            var predicate = string.Format("d.id = {0}", ConvertGuidForMySql(id));

            if (ignoreStatus)
            {
                predicate += " AND d.`status` = 1";
            }

            return _loadDataObjects(predicate, true, getQueryFields, out int count, depth, getTypeAheads, null, null, ignoreStatus).SingleOrDefault();
        }

        private List<DataObject> _loadDataObjects(string predicate, bool getOptions, bool getQueryFields, out int count, int depth = 0, bool getTypeAheads = false, int? limit = null, string inners = null, bool ignoreStatus = false, int? offset = null)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        var dataObjects = _getDataObjects(conn, transaction, predicate, out count, limit, inners, ignoreStatus, offset);

                        if (depth > 0)
                        {
                            _loadReferenceData(conn, transaction, dataObjects, depth, getTypeAheads, getOptions);
                        }
                        else
                        {
                            _loadOptionData(conn, transaction, dataObjects, getOptions);
                        }

                        if (getQueryFields)
                        {
                            _loadQueryFieldData(conn, transaction, dataObjects);
                        }

                        _loadTypeAheadData(conn, transaction, dataObjects);
                        transaction.Commit();

                        return dataObjects;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw ex;
                    }
                }
            }
        }

        private void _loadTypeAheadData(DbConnection conn, DbTransaction transaction, List<DataObject> dataObjects)
        {
            var typeAheadFields = dataObjects.SelectMany(e => e.fields).Where(e => e.FieldType.controlType == FieldControlType.typeahead || e.FieldType.controlType == FieldControlType.referencedropdown);
            var typeAheadFieldIds = new List<Guid>();

            foreach (var field in typeAheadFields)
            {
                if (Guid.TryParse(field.value, out Guid g))
                {
                    typeAheadFieldIds.Add(g);
                }
            }

            if (typeAheadFieldIds.Count > 0)
            {
                var predicate = string.Format("d.id IN ({0})", string.Join(",", typeAheadFieldIds.Distinct().Select(e => ConvertGuidForMySql(e)).ToArray()));
                var attachableDos = _getDataObjects(conn, transaction, predicate, out int count);

                foreach (var field in typeAheadFields)
                {
                    if (Guid.TryParse(field.value, out Guid g))
                    {
                        var obj = attachableDos.Where(e => e.id == g).FirstOrDefault();

                        if (obj != null)
                        {
                            field.valueObject = obj;
                        }
                        else
                        {
                            field.valueObject = null;
                        }
                    }
                }
            }
        }

        private void _loadQueryFieldData(DbConnection conn, DbTransaction transaction, List<DataObject> dataObjects)
        {
            var queryFields = dataObjects.SelectMany(e => e.fields).Where(e => e.FieldType.controlType == FieldControlType.query).ToList();

            if (queryFields != null && queryFields.Count > 0)
            {
                var fields = queryFields.Select(e => e.FieldType.id).Distinct();
                var localQueryFields = dataObjects.SelectMany(e => e.fields).Where(e => e.FieldType.controlType == FieldControlType.query && fields.Contains(e.FieldType.id)).ToList();
                var dataObjectIds = string.Join(",", localQueryFields.Select(e => e.DataObject).Distinct().Select(e => " UNHEX( '" + getGuidForMySql(e.id) + "' )"));

                var queryTextDict = new Dictionary<Guid, string>();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = "SELECT id, queryText FROM FieldTypes WHERE id IN (" + string.Join(",", fields.Select(e => "UNHEX('" + getGuidForMySql(e) + "')").ToArray()) + ")";

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            if (!result.IsDBNull(0) && !result.IsDBNull(1))
                            {
                                var fieldId = result.GetGuid(0);
                                var queryText = result.GetStringLoose(1);

                                queryTextDict.Add(fieldId, queryText);
                            }
                        }
                    }
                }

                if (queryTextDict.Count > 0)
                {
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.Transaction = transaction;
                        cmd.CommandText = string.Join(" UNION ", queryTextDict.Select(q => "SELECT *, UNHEX('" + getGuidForMySql(q.Key) + "') FROM ( " + string.Format(q.Value, dataObjectIds) + ") t"));

                        var results = new List<Tuple<Guid, string, Guid>>();

                        try
                        {
                            using (var result = cmd.ExecuteReader())
                            {
                                while (result.Read())
                                {
                                    if (!result.IsDBNull(0) && !result.IsDBNull(2))
                                    {
                                        var dataObjectId = _readQueryResultObjectId(result, 0);
                                        var value = result.IsDBNull(1) ? string.Empty : result.GetStringLoose(1);
                                        var fieldId = result.GetGuid(2);

                                        results.Add(new Tuple<Guid, string, Guid>(dataObjectId, value, fieldId));
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            throw ex;
                        }

                        foreach (var tuple in results)
                        {
                            var fieldsToUpdate = localQueryFields.Where(e => e.FieldType.id == tuple.Item3 && e.DataObject.id == tuple.Item1);

                            foreach (var field in fieldsToUpdate)
                            {
                                field.value = tuple.Item2;
                            }
                        }
                    }
                }

            }
        }

        // FieldTypes.queryText is free-form SQL authored per field: newer ones (post-INC-17330) return the
        // object id as raw UNHEX'd BINARY(16), but older ones still return it as a formatted
        // "xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx" string via LOWER(CONCAT(HEX(...))). UNIONing both kinds
        // together (see above) widens the id column to binary for the whole result set, so string-sourced
        // rows come back as their raw text bytes instead of a 16-byte guid, which GetGuid() rejects.
        private static Guid _readQueryResultObjectId(DbDataReader result, int ordinal)
        {
            if (result.GetValue(ordinal) is byte[] bytes && bytes.Length != 16)
            {
                return Guid.Parse(Encoding.UTF8.GetString(bytes));
            }

            return result.GetGuid(ordinal);
        }

        private void _loadReferenceData(DbConnection conn, DbTransaction transaction, List<DataObject> dataObjects, int depth, bool getTypeAheadFields = false, bool getOptions = false)
        {
            _loadOptionData(conn, transaction, dataObjects, getOptions);

            if (depth > 0)
            {
                var loadRefTailList = new List<DataObject>();
                var referenceFields = dataObjects.SelectMany(e => e.fields).Where(e => e.FieldType.controlType == FieldControlType.reference || e.FieldType.controlType == FieldControlType.typeahead || e.FieldType.controlType == FieldControlType.referencedropdown).ToList();
                var referenceFieldIds = new List<Guid>();

                foreach (var field in referenceFields)
                {
                    if (Guid.TryParse(field.value, out Guid g))
                    {
                        referenceFieldIds.Add(g);
                    }
                    else
                    {
                        //attach the template with a new item guid
                        if (Guid.TryParse(field.FieldType.templateGuid, out Guid templateGuid))
                        {
                            try
                            {
                                var obj = _createDataObject(conn, transaction, templateGuid); // GetSummary on segment containing audio with no series bombs here

                                if (obj is DataObject)
                                {
                                    field.valueObject = obj as DataObject;
                                }
                            }
                            catch { }
                        }
                    }
                }

                var collectionFields = dataObjects.SelectMany(e => e.fields).Where(e => e.FieldType.controlType == FieldControlType.collectionreference).ToList();
                var collectionFieldIds = new List<Tuple<Guid, Guid>>();

                foreach (var field in collectionFields)
                {
                    if (!string.IsNullOrWhiteSpace(field.value))
                    {
                        var splits = field.value.Split('_', StringSplitOptions.RemoveEmptyEntries);

                        if (splits.Length == 2)
                        {
                            if (Guid.TryParse(splits[0], out Guid silo_id) && Guid.TryParse(splits[1], out Guid collection_id))
                            {
                                collectionFieldIds.Add(new Tuple<Guid, Guid>(silo_id, collection_id));
                            }
                        }
                    }
                    else
                    {
                        if (Guid.TryParse(field.FieldType.templateGuid, out Guid templateGuid))
                        {
                            var obj = _createDataObject(conn, transaction, templateGuid);

                            if (obj is Collection)
                            {
                                field.valueCollection = obj as Collection;
                            }
                        }
                    }
                }

                if (referenceFieldIds.Count > 0)
                {
                    var predicate = TableFields.Format(string.Format(@"
                        d.id IN ( {0} ) 
                        UNION
						SELECT *
                        FROM DataObjects d
                        WHERE {1} AND d.id IN (
                            SELECT UNHEX(
                                    UPPER(
                                        CONCAT(
                                            SUBSTRING(`value`, 7, 2 ),
                                            SUBSTRING(`value`, 5, 2 ),
                                            SUBSTRING(`value`, 3, 2 ),
                                            SUBSTRING(`value`, 1, 2 ),
                                            SUBSTRING(`value`, 12, 2 ),
                                            SUBSTRING(`value`, 10, 2 ),
                                            SUBSTRING(`value`, 17, 2 ),
                                            SUBSTRING(`value`, 15, 2 ),
                                            SUBSTRING(`value`, 20, 4 ),
                                            SUBSTRING(`value`, 25, 12 )
                                        )
                                    )
                                    )
                            FROM Fields WHERE FieldTypeid IN ( UNHEX('<%Segment.Series.MySql%>'), UNHEX('<%Contract.Series.MySql%>') ) AND DataObjectid IN ( {0} )
                        )
                    ", string.Join(",", referenceFieldIds.Select(e => ConvertGuidForMySql(e)).ToArray()), getTypeAheadFields));

                    var attachableDos = _getDataObjects(conn, transaction, predicate, out int count);

                    foreach (var field in referenceFields)
                    {
                        if (Guid.TryParse(field.value, out Guid g))
                        {
                            var obj = attachableDos.Where(e => e.id == g).FirstOrDefault();

                            if (obj != null)
                            {
                                if (getTypeAheadFields)
                                {
                                    var typeAheadField = obj.fields.FirstOrDefault(e => e.FieldType.controlType == FieldControlType.typeahead); // only one per data type... for now

                                    if (typeAheadField != null)
                                    {
                                        if (Guid.TryParse(typeAheadField.value, out Guid tafg))
                                        {
                                            var tafo = attachableDos.FirstOrDefault(e => e.id == tafg);

                                            if (tafo != null)
                                            {
                                                typeAheadField.valueObject = tafo;
                                            }
                                        }
                                    }
                                }

                                field.valueObject = obj;
                            }
                        }
                    }

                    loadRefTailList.AddRange(attachableDos);
                }

                if (collectionFieldIds.Count > 0)
                {
                    var bySilo = collectionFieldIds.Select(e => e.Item1).Distinct();

                    foreach (var s in bySilo)
                    {
                        var predicate = TableFields.Format(string.Format(@"c.silo = {0} AND c.id IN ( {1} ) ", ConvertGuidForMySql(s), string.Join(",", collectionFieldIds.Where(e => e.Item1 == s).Distinct().Select(e => ConvertGuidForMySql(e.Item2)).ToArray())));
                        var collectionDos = _getCollections(conn, transaction, predicate);

                        foreach (var field in collectionFields)
                        {
                            if (!string.IsNullOrWhiteSpace(field.value))
                            {
                                var splits = field.value.Split('_', StringSplitOptions.RemoveEmptyEntries);

                                if (splits.Length == 2)
                                {
                                    if (Guid.TryParse(splits[0], out Guid silo_id) && Guid.TryParse(splits[1], out Guid collection_id))
                                    {
                                        var coll = collectionDos.Where(e => e.silo == silo_id && e.id == collection_id).FirstOrDefault();

                                        if (coll != null)
                                        {
                                            field.valueCollection = coll;
                                            loadRefTailList.AddRange(coll.dataObjects);
                                        }
                                    }
                                }
                            }
                        }


                    }
                }

                if (loadRefTailList.Count > 0)
                {
                    _loadReferenceData(conn, transaction, loadRefTailList.Distinct().ToList(), depth - 1, getTypeAheadFields, getOptions);
                }
            }
        }

        // TODO: unlike the List<DataObject> overload above, this never calls _loadOptionData for
        // dataObject's own fields - getOptions is accepted but unused. Any object synthesized via
        // _createDataObject (e.g. a "goal" child created the first time a segment's reference field
        // is touched) gets zero .options for its multiselect fields, taxonomy or otherwise. Not fixed
        // here because _createDataObject is shared by every "add new X" flow; changing its default
        // payload size needs verifying against a live DB first. Goals works around it client-side by
        // fetching its option set directly (see TaxonomySelectComponent) instead of trusting this.
        private void _loadReferenceData(DbConnection conn, DbTransaction transaction, IDataObject dataObject, int depth, bool getQueryFields = false, bool getOptions = false)
        {
            if (depth > 0 && dataObject != null && dataObject.fields != null)
            {
                foreach (var field in dataObject.fields)
                {
                    if (field != null && field.FieldType != null)
                    {
                        if (field.FieldType.controlType == FieldControlType.reference)
                        {
                            if (Guid.TryParse(field.value, out Guid id))
                            {
                                field.valueObject = GetDataObject(id, getQueryFields, depth);
                            }
                            else
                            {
                                Guid templateGuid;

                                if (Guid.TryParse(field.FieldType.templateGuid, out templateGuid))
                                {
                                    var obj = _createDataObject(conn, transaction, templateGuid);

                                    if (obj is DataObject)
                                    {
                                        field.valueObject = obj as DataObject;
                                    }
                                }
                            }
                        }
                        else if (field.FieldType.controlType == FieldControlType.collectionreference)
                        {
                            if (!string.IsNullOrWhiteSpace(field.value))
                            {
                                var splits = field.value.Split('_', StringSplitOptions.RemoveEmptyEntries);

                                if (splits.Length == 2)
                                {
                                    if (Guid.TryParse(splits[0], out Guid silo_id) && Guid.TryParse(splits[1], out Guid collection_id))
                                    {
                                        field.valueCollection = GetDataObjectCollection(silo_id, collection_id, depth);
                                    }
                                }
                            }
                            else
                            {
                                if (Guid.TryParse(field.FieldType.templateGuid, out Guid templateGuid))
                                {
                                    var obj = _createDataObject(conn, transaction, templateGuid);

                                    if (obj is Collection)
                                    {
                                        field.valueCollection = obj as Collection;
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        private void _loadOptionData(DbConnection conn, DbTransaction transaction, List<DataObject> dataObjects, bool getOptions)
        {
            var optionSetsToGetMySqlGuid = new List<Guid>();

            foreach (var dataObj in dataObjects)
            {
                var guids = dataObj.fields.Where(e => e.FieldType.optionSet.HasValue).Select(e => e.FieldType.optionSet.Value).ToList();

                if (guids.Any())
                {
                    optionSetsToGetMySqlGuid.AddRange(guids);
                }
            }

            optionSetsToGetMySqlGuid = optionSetsToGetMySqlGuid.Distinct().ToList();

            if (optionSetsToGetMySqlGuid.Any())
            {
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = string.Format(@"

                                SELECT
                                    k.`setId`,
                                    k.`key`,
                                    k.`value`,
                                    k.`isActive`,
                                    k.`description`,
                                    k.`optionKey`,
                                    k.`parentKey`,
                                    k.`code`,
                                    p.`pathLabel`,
                                    k.`formerLabel`,
                                    k.`isHistoric`
                                FROM `KeyValuePair` k
                                LEFT JOIN `vw_KeyValuePairPath` p ON p.`setId` = k.`setId` AND p.`key` = k.`key`
                                WHERE k.`setId` IN ( {0} );

                        ", string.Join(", ", optionSetsToGetMySqlGuid.Select(e => string.Format("UNHEX('{0}')", getGuidForMySql(e)))));

                    var results = new List<KeyValuePair>();

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            if (!result.IsDBNull(0) && !result.IsDBNull(1) && int.TryParse(result.GetStringLoose(1), out int key) && !result.IsDBNull(2) && !result.IsDBNull(3) && int.TryParse(result.GetStringLoose(3), out int isActive))
                            {
                                results.Add(new KeyValuePair()
                                {
                                    setId = result.GetGuid(0),
                                    key = key,
                                    value = result.GetStringLoose(2),
                                    isActive = isActive,
                                    description = result.IsDBNull(4) ? null : result.GetStringLoose(4),
                                    optionKey = readNullableInt(result, 5),
                                    // Hierarchy columns are null for every flat option set.
                                    parentKey = readNullableInt(result, 6),
                                    code = result.IsDBNull(7) ? null : result.GetStringLoose(7),
                                    pathLabel = result.IsDBNull(8) ? null : result.GetStringLoose(8),
                                    formerLabel = result.IsDBNull(9) ? null : result.GetStringLoose(9),
                                    isHistoric = readNullableInt(result, 10)
                                });
                            }
                        }
                    }

                    foreach (var dataObj in dataObjects)
                    {
                        foreach (var field in dataObj.fields)
                        {
                            if (field.FieldType != null && field.FieldType.optionSet.HasValue)
                            {
                                var setId = field.FieldType.optionSet.Value;

                                if (Int32.TryParse(field.value, out int key))
                                {
                                    var valStr = results.Where(e => e.setId == setId && e.key == key).Select(e => e.value).FirstOrDefault();
                                    field.value = key.ToString() + "|" + valStr;
                                }

                                if (getOptions || field.FieldType.controlType == FieldControlType.inlinemultiselect)
                                {
                                    // Copied per field: two fields can share an option set, and
                                    // callers are free to adjust the options they were handed.
                                    field.FieldType.options = results
                                                 .Where(r => r.setId == setId)
                                                 .Select(r => new KeyValuePair()
                                                 {
                                                     setId = r.setId,
                                                     key = r.key,
                                                     value = r.value,
                                                     isActive = r.isActive,
                                                     description = r.description,
                                                     optionKey = r.optionKey,
                                                     parentKey = r.parentKey,
                                                     code = r.code,
                                                     pathLabel = r.pathLabel,
                                                     formerLabel = r.formerLabel,
                                                     isHistoric = r.isHistoric
                                                 }).ToList();
                                }
                            }
                        }
                    }
                }
            }

            var roleFields = dataObjects.SelectMany(d => d.fields.Where(f => f.FieldType.controlType == FieldControlType.role)).ToList();

            if (roleFields.Any())
            {
                var roleIds = roleFields.Select(rf => rf.value).Where(value => !string.IsNullOrWhiteSpace(value) && value.ToLower() != "null").Distinct().ToList();

                if (roleIds.Any())
                {
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.Transaction = transaction;
                        cmd.CommandText = string.Format(@"

                                SELECT `id`,
                                       `name`
                                FROM Roles
                                WHERE `id` IN ( {0} );

                        ", string.Join(", ", roleIds));

                        var results = new List<Tuple<int, string>>();

                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                if (!result.IsDBNull(0) && !result.IsDBNull(1) && int.TryParse(result.GetStringLoose(0), out int id))
                                {
                                    results.Add(new Tuple<int, string>(id, result.GetStringLoose(1)));
                                }
                            }
                        }

                        foreach (var result in results)
                        {
                            roleFields.Where(rf => rf.value == result.Item1.ToString()).ToList().ForEach(rf => rf.value = result.Item1.ToString() + "|" + result.Item2);
                        }
                    }
                }
            }
        }

        private List<DataObject> _getDataObjects(DbConnection conn, DbTransaction transaction, string predicate, out int count, int? limit = null, string inners = null, bool ignoreStatus = false, int? offset = null)
        {
            count = 0;
            var dataObjects = new List<DataObject>();
            var byId = new Dictionary<Guid, DataObject>();
            var where = $"WHERE (({!ignoreStatus} AND d.`status` = 1) OR {ignoreStatus}) " + (string.IsNullOrWhiteSpace(predicate) ? "" : " AND " + predicate);

            if (limit.HasValue)
            {
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = string.Format(@"
                        SELECT COUNT(d.id)
                        FROM DataObjects d
                        {0}
                        {1}
                        {2}
                ", string.IsNullOrWhiteSpace(inners) ? "" : inners, where, "");

                    using (var result = cmd.ExecuteReader())
                    {
                        if (result.Read())
                        {
                            if (!result.IsDBNull(0))
                            {
                                count = result.GetInt32(0);
                            }
                        }
                    }
                }
            }

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = string.Format(@"

                    SELECT d.id,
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
                    FROM (
                        SELECT d.*
                        FROM DataObjects d
                        {0}
                        {1}
                        {2}
                    ) d
                    INNER JOIN Fields f ON d.id = f.DataObjectid
                    INNER JOIN FieldTypes ft ON f.FieldTypeid = ft.id;

                ", string.IsNullOrWhiteSpace(inners) ? "" : inners, where, limit.HasValue && limit.Value > 0 ? (offset.HasValue ? "ORDER BY d.id " : "") + "LIMIT " + limit.ToString() + (offset.HasValue ? " OFFSET " + offset.Value : "") : "");

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        if (!result.IsDBNull(0))
                        {
                            var dataObjectId = result.GetGuid(0);
                            if (!byId.TryGetValue(dataObjectId, out var dataObject))
                            {
                                dataObject = new DataObject();
                                dataObject.fields = new List<Field>();
                                dataObject.id = result.GetGuid(0);

                                if (!result.IsDBNull(1))
                                {
                                    dataObject.templateId = result.GetGuid(1);
                                }

                                if (!result.IsDBNull(2))
                                {
                                    if (Enum.TryParse(result.GetStringLoose(2), out DataObjectStatus status))
                                    {
                                        dataObject.status = status;
                                    }
                                }

                                if (!result.IsDBNull(3))
                                {
                                    dataObject.CreatedBy = result.GetStringLoose(3);
                                }

                                if (!result.IsDBNull(4))
                                {
                                    if (DateTime.TryParse(result.GetStringLoose(4), out DateTime dt))
                                    {
                                        dataObject.Created = dt;
                                    }
                                }

                                if (!result.IsDBNull(5))
                                {
                                    dataObject.ModifiedBy = result.GetStringLoose(5);
                                }

                                if (!result.IsDBNull(6))
                                {
                                    if (DateTime.TryParse(result.GetStringLoose(6), out DateTime dt))
                                    {
                                        dataObject.Modified = dt;
                                    }
                                }

                                dataObjects.Add(dataObject);
                                byId[dataObjectId] = dataObject;
                            }

                            if (!result.IsDBNull(7))
                            {
                                var field = new Field();
                                field.DataObject = dataObject;
                                field.id = result.GetGuid(7);

                                if (!result.IsDBNull(8))
                                {
                                    field.value = result.GetStringLoose(8);
                                }

                                if (!result.IsDBNull(9))
                                {
                                    field.FieldType = new FieldType();
                                    field.FieldType.id = result.GetGuid(9);

                                    if (!result.IsDBNull(10))
                                    {
                                        field.FieldType.key = result.GetStringLoose(10);
                                    }

                                    if (!result.IsDBNull(11))
                                    {
                                        field.FieldType.templateGuid = result.GetStringLoose(11);
                                    }

                                    if (!result.IsDBNull(12))
                                    {
                                        field.FieldType.label = result.GetStringLoose(12);
                                    }

                                    if (!result.IsDBNull(13))
                                    {
                                        if (Enum.TryParse(result.GetStringLoose(13), out DisabledStatus status))
                                        {
                                            field.FieldType.disabled = status;
                                        }
                                    }

                                    if (!result.IsDBNull(14))
                                    {
                                        if (Enum.TryParse(result.GetStringLoose(14), out HiddenStatus status))
                                        {
                                            field.FieldType.hidden = status;
                                        }
                                    }

                                    if (!result.IsDBNull(15))
                                    {
                                        if (Enum.TryParse(result.GetStringLoose(15), out RequiredStatus status))
                                        {
                                            field.FieldType.required = status;
                                        }
                                    }

                                    if (!result.IsDBNull(16))
                                    {
                                        if (Enum.TryParse(result.GetStringLoose(16), out FullTextStatus status))
                                        {
                                            field.FieldType.fullTextSearchable = status;
                                        }
                                    }

                                    if (!result.IsDBNull(17) && int.TryParse(result.GetStringLoose(17), out int order))
                                    {
                                        field.FieldType.order = order;
                                    }

                                    if (!result.IsDBNull(18) && Enum.TryParse(result.GetStringLoose(18), out FieldControlType controlType))
                                    {
                                        field.FieldType.controlType = controlType;
                                    }

                                    if (!result.IsDBNull(19) && Enum.TryParse(result.GetStringLoose(19), out FieldTextBoxType type))
                                    {
                                        field.FieldType.type = type;
                                    }

                                    if (!result.IsDBNull(20))
                                    {
                                        field.FieldType.optionSet = result.GetGuid(20);
                                    }

                                    if (!result.IsDBNull(21))
                                    {
                                        field.FieldType.pattern = result.GetStringLoose(21);
                                    }

                                    if (!result.IsDBNull(22))
                                    {
                                        field.FieldType.inlineStyle = result.GetStringLoose(22);
                                    }


                                    if (!result.IsDBNull(23) && int.TryParse(result.GetStringLoose(23), out int identity))
                                    {
                                        field.FieldType.identity = identity;
                                    }

                                    if (!result.IsDBNull(24))
                                    {
                                        field.FieldType.queryText = result.GetStringLoose(24);
                                    }

                                    if (!result.IsDBNull(25) && int.TryParse(result.GetStringLoose(25), out int valueProtected))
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

            return dataObjects;
        }

        private DataObject _getDataObject(DbConnection conn, DbTransaction transaction, Guid id)
        {
            DataObject dataObject = null;

            using (var cmd = conn.CreateCommand())
            {
                var idParam = new MySqlParameter("@id", MySqlDbType.String);
                idParam.Value = getGuidForMySql(id);

                cmd.Transaction = transaction;
                cmd.Parameters.Add(idParam);
                cmd.CommandText = @"

                    SELECT d.id,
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
                    FROM DataObjects d
                    INNER JOIN Fields f ON d.id = f.DataObjectid
                    INNER JOIN FieldTypes ft ON f.FieldTypeid = ft.id
                    WHERE d.id = UNHEX(@id);

                ";

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        if (!result.IsDBNull(0))
                        {
                            if (dataObject == null)
                            {
                                dataObject = new DataObject();
                                dataObject.fields = new List<Field>();
                                dataObject.id = result.GetGuid(0);

                                if (!result.IsDBNull(1))
                                {
                                    dataObject.templateId = result.GetGuid(1);
                                }

                                if (!result.IsDBNull(2))
                                {
                                    if (Enum.TryParse(result.GetStringLoose(2), out DataObjectStatus status))
                                    {
                                        dataObject.status = status;
                                    }
                                }

                                if (!result.IsDBNull(3))
                                {
                                    dataObject.CreatedBy = result.GetStringLoose(3);
                                }

                                if (!result.IsDBNull(4))
                                {
                                    if (DateTime.TryParse(result.GetStringLoose(4), out DateTime dt))
                                    {
                                        dataObject.Created = dt;
                                    }
                                }

                                if (!result.IsDBNull(5))
                                {
                                    dataObject.ModifiedBy = result.GetStringLoose(5);
                                }

                                if (!result.IsDBNull(6))
                                {
                                    if (DateTime.TryParse(result.GetStringLoose(6), out DateTime dt))
                                    {
                                        dataObject.Modified = dt;
                                    }
                                }
                            }

                            if (!result.IsDBNull(7))
                            {
                                var field = new Field();
                                field.DataObject = dataObject;
                                field.id = result.GetGuid(7);

                                if (!result.IsDBNull(8))
                                {
                                    field.value = result.GetStringLoose(8);
                                }

                                if (!result.IsDBNull(9))
                                {
                                    field.FieldType = new FieldType();
                                    field.FieldType.id = result.GetGuid(9);

                                    if (!result.IsDBNull(10))
                                    {
                                        field.FieldType.key = result.GetStringLoose(10);
                                    }

                                    if (!result.IsDBNull(11))
                                    {
                                        field.FieldType.templateGuid = result.GetStringLoose(11);
                                    }

                                    if (!result.IsDBNull(12))
                                    {
                                        field.FieldType.label = result.GetStringLoose(12);
                                    }

                                    if (!result.IsDBNull(13))
                                    {
                                        if (Enum.TryParse(result.GetStringLoose(13), out DisabledStatus status))
                                        {
                                            field.FieldType.disabled = status;
                                        }
                                    }

                                    if (!result.IsDBNull(14))
                                    {
                                        if (Enum.TryParse(result.GetStringLoose(14), out HiddenStatus status))
                                        {
                                            field.FieldType.hidden = status;
                                        }
                                    }

                                    if (!result.IsDBNull(15))
                                    {
                                        if (Enum.TryParse(result.GetStringLoose(15), out RequiredStatus status))
                                        {
                                            field.FieldType.required = status;
                                        }
                                    }

                                    if (!result.IsDBNull(16))
                                    {
                                        if (Enum.TryParse(result.GetStringLoose(16), out FullTextStatus status))
                                        {
                                            field.FieldType.fullTextSearchable = status;
                                        }
                                    }

                                    if (!result.IsDBNull(17) && int.TryParse(result.GetStringLoose(17), out int order))
                                    {
                                        field.FieldType.order = order;
                                    }

                                    if (!result.IsDBNull(18))
                                    {
                                        if (Enum.TryParse(result.GetStringLoose(18), out FieldControlType type))
                                        {
                                            field.FieldType.controlType = type;
                                        }
                                    }

                                    if (!result.IsDBNull(19))
                                    {
                                        if (Enum.TryParse(result.GetStringLoose(19), out FieldTextBoxType type))
                                        {
                                            field.FieldType.type = type;
                                        }
                                    }

                                    if (!result.IsDBNull(20))
                                    {
                                        field.FieldType.optionSet = result.GetGuid(20);
                                    }

                                    if (!result.IsDBNull(21))
                                    {
                                        field.FieldType.pattern = result.GetStringLoose(21);
                                    }

                                    if (!result.IsDBNull(22))
                                    {
                                        field.FieldType.inlineStyle = result.GetStringLoose(22);
                                    }


                                    if (!result.IsDBNull(23) && int.TryParse(result.GetStringLoose(23), out int identity))
                                    {
                                        field.FieldType.identity = identity;
                                    }

                                    if (!result.IsDBNull(24))
                                    {
                                        field.FieldType.queryText = result.GetStringLoose(24);
                                    }

                                    if (!result.IsDBNull(25) && int.TryParse(result.GetStringLoose(25), out int valueProtected))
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

            return dataObject;
        }
    }
}
