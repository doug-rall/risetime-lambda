using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        private void LoadTypeAheadData2(IEnumerable<IDataObject> dataObjects)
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
                using (var conn = CreateConnection())
                {
                    conn.Open();

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = string.Format(@"

                            SELECT
                            LOWER(CONCAT(
			                    MID(HEX(`setId`), 7,2),
			                    MID(HEX(`setId`), 5,2),
			                    MID(HEX(`setId`), 3,2),
			                    LEFT(HEX(`setId`), 2), '-',
			                    MID(HEX(`setId`), 11,2),
			                    MID(HEX(`setId`), 9,2), '-',
			                    MID(HEX(`setId`), 15,2),
			                    MID(HEX(`setId`), 13,2), '-',
			                    MID(HEX(`setId`), 17,4), '-', 
			                    RIGHT(HEX(`setId`), 12))) as `setId`,
                            `key`, `value`
                            FROM `KeyValuePair`
                            WHERE `setId` IN ( {0} );

                        ", string.Join(", ", optionSetsToGetMySqlGuid.Select(e => string.Format("UNHEX( '{0}' )", getGuidForMySql(e)))));

                        var results = new List<Tuple<Guid, int, string>>();
                        using (var result = cmd.ExecuteReader())
                        {
                            while (result.Read())
                            {
                                if (!result.IsDBNull(0) && Guid.TryParse(result.GetStringLoose(0), out Guid g) &&
                                    !result.IsDBNull(1) && int.TryParse(result.GetStringLoose(1), out int i) &&
                                    !result.IsDBNull(2))
                                {
                                    results.Add(new Tuple<Guid, int, string>(g, i, result.GetStringLoose(2)));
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
                                        var valStr = results.Where(e => e.Item1 == setId && e.Item2 == key).Select(e => e.Item3).FirstOrDefault();
                                        field.value = key.ToString() + "|" + valStr;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            IEnumerable<Field> typeAheadFields = dataObjects.SelectMany(e => e.fields).Where(e => e.FieldType.controlType == FieldControlType.typeahead || e.FieldType.controlType == FieldControlType.referencedropdown);

            var typeAheadFieldIds = new List<Guid>();
            foreach (var field in typeAheadFields)
            {
                Guid g;
                if (Guid.TryParse(field.value, out g))
                {
                    typeAheadFieldIds.Add(g);
                }
                //else
                //{
                //    //attach the template with a new item guid
                //    Guid templateGuid;

                //    if ( Guid.TryParse( field.FieldType.templateGuid, out templateGuid ) )
                //    {
                //        var obj = CreateDataObject( templateGuid );

                //        if ( obj is DataObject )
                //        {
                //            field.valueObject = obj as DataObject;
                //        }
                //    }
                //}
            }

            if (typeAheadFieldIds.Count > 0)
            {
                var arr = typeAheadFieldIds.Distinct().Select(e => ConvertGuidForMySql(e)).ToArray();
                var attachableDos = DataObjects.FromSqlRaw("select * from DataObjects WHERE id in ( " + string.Join(",", arr) + " )").Include(e => e.fields).ThenInclude(e => e.FieldType).ToList();

                foreach (var field in typeAheadFields)
                {
                    Guid g;
                    if (Guid.TryParse(field.value, out g))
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
    }
}
