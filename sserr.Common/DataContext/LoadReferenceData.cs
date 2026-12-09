using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        private void LoadReferenceData2(IEnumerable<IDataObject> dataObjects, int depth, bool getTypeAheadFields = false)
        {
            LoadOptionData2(dataObjects);

            if (depth > 0)
            {
                var loadRefTailList = new List<IDataObject>();

                var referenceFields = dataObjects.SelectMany(e => e.fields).Where(e => e.FieldType.controlType == FieldControlType.reference || e.FieldType.controlType == FieldControlType.typeahead).ToList();

                var referenceFieldIds = new List<Guid>();
                foreach (var field in referenceFields)
                {
                    Guid g;
                    if (Guid.TryParse(field.value, out g))
                    {
                        referenceFieldIds.Add(g);
                    }
                    else
                    {
                        //attach the template with a new item guid
                        Guid templateGuid;

                        if (Guid.TryParse(field.FieldType.templateGuid, out templateGuid))
                        {
                            try
                            {
                                var obj = CreateDataObject(templateGuid); // GetSummary on segment containing audio with no series bombs here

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
                            Guid silo_id;
                            Guid collection_id;

                            if (Guid.TryParse(splits[0], out silo_id) && Guid.TryParse(splits[1], out collection_id))
                            {
                                collectionFieldIds.Add(new Tuple<Guid, Guid>(silo_id, collection_id));
                                //field.valueCollection = GetDataObjectCollection(silo_id, collection_id, depth);
                            }
                        }
                    }
                    else
                    {
                        Guid templateGuid;

                        if (Guid.TryParse(field.FieldType.templateGuid, out templateGuid))
                        {
                            var obj = CreateDataObject(templateGuid);

                            if (obj is Collection)
                            {
                                field.valueCollection = obj as Collection;
                            }
                        }
                    }
                }

                if (referenceFieldIds.Count > 0)
                {
                    var arr = referenceFieldIds.Select(e => ConvertGuidForMySql(e)).ToArray();
                    var query = string.Format(@"SELECT *
                                                 FROM DataObjects
                                                 WHERE id IN ( {0} )
                                                 UNION
                                                 SELECT *
                                                 FROM DataObjects
                                                 WHERE {1} AND id IN (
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
                                                      FROM Fields WHERE FieldTypeid IN ( UNHEX( '423A6858B190234687E552AFCC8A1B20' ), UNHEX( '8D1D77A2BAE411E9BF57129D27A4875A' ) ) AND DataObjectid IN ( {0} )
                                                  )", string.Join(",", arr), getTypeAheadFields); // WHERE FieldTypeid = UNHEX( '423A6858B190234687E552AFCC8A1B20' ) - could be more field type ids soon

                    var attachableDos = DataObjects.FromSqlRaw(query).Include(e => e.fields).ThenInclude(e => e.FieldType).ToList();

                    //.Where(e => arr.Contains(e.id.ToString())).ToList();.Include(e => e.fields).ThenInclude(e => e.FieldType)

                    foreach (var field in referenceFields)
                    {
                        Guid g;
                        if (Guid.TryParse(field.value, out g))
                        {
                            var obj = attachableDos.Where(e => e.id == g).FirstOrDefault();

                            if (obj != null)
                            {
                                if (getTypeAheadFields)
                                {
                                    var typeAheadField = obj.fields.FirstOrDefault(e => e.FieldType.controlType == FieldControlType.typeahead); // only one per data type... for now

                                    if (typeAheadField != null)
                                    {
                                        Guid tafg;
                                        if (Guid.TryParse(typeAheadField.value, out tafg))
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
                        var arr = collectionFieldIds.Where(e => e.Item1 == s).Distinct().Select(e => e.Item2).ToArray();
                        var collectionDos = Collections.Include(c => c.dataObjects).ThenInclude(d => d.fields).ThenInclude(f => f.FieldType).Where(c => c.silo == s && arr.Any(i => i == c.id)); //.ToList()

                        foreach (var field in collectionFields)
                        {
                            if (!string.IsNullOrWhiteSpace(field.value))
                            {
                                var splits = field.value.Split('_', StringSplitOptions.RemoveEmptyEntries);

                                if (splits.Length == 2)
                                {
                                    Guid silo_id;
                                    Guid collection_id;

                                    if (Guid.TryParse(splits[0], out silo_id) && Guid.TryParse(splits[1], out collection_id))
                                    {
                                        //collectionFieldIds.Add(new Tuple<Guid, Guid>(silo_id, collection_id));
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
                    LoadReferenceData2(loadRefTailList.Distinct(), depth - 1);
                }

                /*foreach (var ido in dataObjects)
                 {
                     LoadReferenceData(ido, depth);
                 }*/
            }
        }

        private void LoadReferenceData2(IDataObject dataObject, int depth, bool getQueryFields = false)
        {
            if (depth > 0 && dataObject != null && dataObject.fields != null)
            {
                foreach (var field in dataObject.fields)
                {
                    if (field != null && field.FieldType != null)
                    {
                        if (field.FieldType.controlType == FieldControlType.reference)
                        {
                            Guid id;

                            if (Guid.TryParse(field.value, out id))
                            {
                                field.valueObject = GetDataObject(id, getQueryFields, depth);
                            }
                            else
                            {
                                Guid templateGuid;

                                if (Guid.TryParse(field.FieldType.templateGuid, out templateGuid))
                                {
                                    var obj = CreateDataObject(templateGuid);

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
                                    Guid silo_id;
                                    Guid collection_id;

                                    if (Guid.TryParse(splits[0], out silo_id) && Guid.TryParse(splits[1], out collection_id))
                                    {
                                        field.valueCollection = GetDataObjectCollection(silo_id, collection_id, depth);
                                    }
                                }
                            }
                            else
                            {
                                Guid templateGuid;

                                if (Guid.TryParse(field.FieldType.templateGuid, out templateGuid))
                                {
                                    var obj = CreateDataObject(templateGuid);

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
    }
}
