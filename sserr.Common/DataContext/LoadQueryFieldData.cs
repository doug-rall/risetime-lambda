using Amazon.Lambda.Core;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        private void LoadQueryFieldData2(IEnumerable<IDataObject> dataObjects)
        {
            var queryFields = dataObjects.SelectMany(e => e.fields).Where(e => e.FieldType.controlType == FieldControlType.query).ToList();

            if (queryFields != null && queryFields.Count > 0)
            {
                var fields = queryFields.Select(e => e.FieldType.id).Distinct();

                foreach (var fieldId in fields)
                {
                    var localQueryFields = dataObjects.SelectMany(e => e.fields).Where(e => e.FieldType.controlType == FieldControlType.query && e.FieldType.id == fieldId).ToList();

                    //get the field query

                    var dataObjectIds = string.Join(",", localQueryFields.Select(e => e.DataObject).Distinct().Select(e => " UNHEX( '" + getGuidForMySql(e.id) + "' )"));

                    using (var conn = CreateConnection())
                    {
                        conn.Open();

                        string queryText = null;
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.CommandText = "SELECT queryText FROM FieldTypes WHERE id = UNHEX( '" + getGuidForMySql(fieldId) + "')";

                            using (var result = cmd.ExecuteReader())
                            {
                                if (result.Read())
                                {
                                    queryText = result.IsDBNull(0) ? null : result.GetStringLoose(0);
                                }
                            }
                        }

                        if (queryText != null)
                        {
                            using (var cmd = conn.CreateCommand())
                            {
                                //select id, value where dataObjectId in ( {0} )
                                cmd.CommandText = string.Format(queryText, dataObjectIds);

                                LambdaLogger.Log("LoadQueryFieldData CommandText: " + cmd.CommandText);

                                var results = new List<Tuple<Guid, string>>();
                                try
                                {
                                    using (var result = cmd.ExecuteReader())
                                    {
                                        while (result.Read())
                                        {
                                            var id = new Guid(result.GetStringLoose(0));
                                            var value = result.IsDBNull(1) ? string.Empty : result.GetStringLoose(1);

                                            results.Add(new Tuple<Guid, string>(id, value));
                                        }
                                    }
                                }
                                catch (Exception ex)
                                {
                                    LambdaLogger.Log("LoadQueryFieldData Exception: " + ex.Message + " " + ex.StackTrace);
                                    throw ex;
                                }

                                foreach (var tuple in results)
                                {
                                    var fieldsToUpdate = localQueryFields.Where(e => e.FieldType.id == fieldId && e.DataObject.id == tuple.Item1);

                                    foreach (var field in fieldsToUpdate)
                                    {
                                        field.value = tuple.Item2;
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
