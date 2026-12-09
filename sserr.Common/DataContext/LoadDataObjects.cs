using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        private IEnumerable<DataObject> LoadDataObjects2(IQueryable<DataObject> objects, bool getOptions, bool getQueryFields, int depth = 0, bool getTypeAheads = false, bool ignoreStatus = false)
        {
            var dataObjects = objects.Where(e => (ignoreStatus ? true : e.status == DataObjectStatus.Visible)).Take(_maxSearchResults).Include(e => e.fields).ThenInclude(e => e.FieldType);

            if (dataObjects != null)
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

                if (getOptions)
                {
                    foreach (var field in dataObjects.Include(e => e.fields).SelectMany(e => e.fields).Include(e => e.FieldType).ToList()
                    .Where(e => e.FieldType.options == null && e.FieldType.optionSet.HasValue))
                    {
                        field.FieldType.options = Options.Where(e => e.setId == field.FieldType.optionSet.Value).ToList();
                    }
                }

                if (depth > 0)
                {
                    LoadReferenceData2(
                        dataObjects,
                    depth, getTypeAheads);
                }

                if (getQueryFields)
                {
                    LoadQueryFieldData2(dataObjects);
                }

                //LoadTypeAheadData( dataObjects.SelectMany( e => e.fields ).Where( e => e.FieldType.controlType == FieldControlType.typeahead ).Include( e => e.DataObject ).Select( e => e.DataObject ).Include( e => e.fields ).ThenInclude( e => e.FieldType ) );

                LoadTypeAheadData2(dataObjects);
            }

            foreach (var dataObject in dataObjects)
            {
                dataObject.fields = dataObject.fields.Where(f => f.FieldType.valueProtected == 0).ToList();
            }

            return dataObjects.ToList();
        }
    }
}
