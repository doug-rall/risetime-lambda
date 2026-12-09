using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;

namespace sserr.Common.Objects
{
    public static class QueryUtils
    {
        public static string GenerateQuery(Guid objectType, QueryElement query)
        {
            throw new NotImplementedException();
        }
    }

    public enum QueryOperator
    {
        Equals = 1,
        NotEquals = 2,
        Contains = 3,
        NotContains = 4,
        GreaterThan = 5,
        LessThan = 6,
        GreaterThanEqualTo = 7,
        LessThanEqualTo = 8,
        IsNull = 9,
        IsNotNull = 10,
        Includes = 11
    }

    public enum QueryCondition
    {
        And = 1,
        Or = 2
    }

    public class QueryElement
    {
        private Lazy<QueryCondition?> _queryCondition;
        public QueryCondition? Condition => _queryCondition.Value;

        public string condition { get; set; }
        public IEnumerable<QueryElement> rules { get; set; }

        private Lazy<Guid?> _fieldId;
        public Guid? FieldId => _fieldId.Value;

        private Lazy<QueryOperator?> _queryOperator;
        public QueryOperator? Operator => _queryOperator.Value;

        public string Value => _value;

        [JsonProperty("field")]
        public string _field { get; set; }

        [JsonProperty("operator")]
        public string _operator { get; set; }

        [JsonProperty("value")]
        public string _value { get; set; }

        public QueryElement()
        {
            _queryCondition = new Lazy<QueryCondition?>(() =>
            {
                if (condition != null)
                {
                    switch (condition.ToLower())
                    {
                        case "and":
                            return QueryCondition.And;
                        case "or":
                            return QueryCondition.Or;
                    }
                }

                return null;
            });

            _fieldId = new Lazy<Guid?>(() =>
            {
                if (Guid.TryParse(_field, out Guid g))
                {
                    return g;
                }

                return null;
            });

            _queryOperator = new Lazy<QueryOperator?>(() =>
            {
                if (_operator != null)
                {
                    switch (_operator.ToLower())
                    {
                        case "contains":
                            return QueryOperator.Contains;
                        case "does not contain":
                            return QueryOperator.NotContains;
                        case "=":
                            return QueryOperator.Equals;
                        case "!=":
                            return QueryOperator.NotEquals;
                        case ">":
                            return QueryOperator.GreaterThan;
                        case "<":
                            return QueryOperator.LessThan;
                        case "<=":
                            return QueryOperator.LessThanEqualTo;
                        case ">=":
                            return QueryOperator.GreaterThanEqualTo;
                        case "is null":
                            return QueryOperator.IsNull;
                        case "is not null":
                            return QueryOperator.IsNotNull;
                        case "includes":
                            return QueryOperator.Includes;
                    }
                }

                return null;
            });
        }

        public IEnumerable<Guid> GetAllFieldIds()
        {
            var retList = new List<Guid>();

            if (FieldId.HasValue)
            {
                retList.Add(FieldId.Value);
            }

            if (rules != null)
            {
                foreach (var rule in rules)
                {
                    retList.AddRange(rule.GetAllFieldIds());
                }
            }

            return retList;
        }

        public string ToString(Dictionary<Guid, Tuple<int, string>> fields)
        {
            if (rules != null && rules.Any())
            {
                //emit only ( ) and the condition
                var condition = "AND";
                if (Condition.HasValue)
                {
                    condition = Enum.GetName(typeof(QueryCondition), Condition.Value).ToUpper();
                }

                return string.Format("( {0} )", string.Join(" " + condition + " ", rules.Select(e => e.ToString(fields))));
            }
            else if (FieldId.HasValue && Operator.HasValue)
            {
                if (fields.TryGetValue(FieldId.Value, out Tuple<int, string> fieldVals))
                {
                    var ft = DataContext.ConvertGuidForMySql(FieldId.Value);

                    switch (fieldVals.Item1)
                    {
                        case 5:  //elapsed time
                            {
                                var valSplits = Value.Split(':');




                                var timeInSeconds = Convert.ToInt32(valSplits[0]) * 3600 + Convert.ToInt32(valSplits[1]) * 60 + Convert.ToInt32(valSplits[2]);
                                var op = "";
                                switch (Operator.Value)
                                {
                                    case QueryOperator.Equals:
                                        {
                                            op = " = ";
                                            break;
                                        }
                                    case QueryOperator.NotEquals:
                                        {
                                            op = " != ";
                                            break;
                                        }
                                    case QueryOperator.GreaterThan:
                                        {
                                            op = " > ";
                                            break;
                                        }
                                    case QueryOperator.LessThan:
                                        {
                                            op = " < ";
                                            break;
                                        }
                                    case QueryOperator.GreaterThanEqualTo:
                                        {
                                            op = " >= ";
                                            break;
                                        }
                                    case QueryOperator.LessThanEqualTo:
                                        {
                                            op = " <= ";
                                            break;
                                        }
                                }
                                return string.Format(" `DataObjectid` IN ( SELECT `DataObjectid` FROM `Fields` WHERE `FieldTypeid` = {0} AND ( SUBSTRING_INDEX(`Value`, ':', 1) * 60 * 60 ) + ( SUBSTRING_INDEX( SUBSTRING_INDEX(`Value`, ':', -2), ':', 1) * 60 ) + ( SUBSTRING_INDEX(`Value`, ':', -1) * 1 ) {1} {2} ) ", ft, op, timeInSeconds);
                            }
                        case 6:
                            {
                                if (fieldVals.Item2 != null)
                                {
                                    if (Operator.Value == QueryOperator.Includes || Operator.Value == QueryOperator.Equals)
                                    {
                                        return string.Format("`DataObjectid` IN ( " + fieldVals.Item2 + " )", Value.Replace("'", "''"));
                                    }
                                    else
                                    {
                                        return string.Format("`DataObjectid` NOT IN ( " + fieldVals.Item2 + " )", Value.Replace("'", "''"));
                                    }
                                }
                                break;
                            }
                        case 7:
                            {
                                if (fieldVals.Item2 != null)
                                {
                                    if (Operator.Value == QueryOperator.Equals)
                                    {
                                        return string.Format("`DataObjectid` IN ( " + fieldVals.Item2 + " )", Value);
                                    }
                                    else if (Operator.Value == QueryOperator.NotEquals)
                                    {
                                        return string.Format("`DataObjectid` NOT IN ( " + fieldVals.Item2 + " )", Value);
                                    }
                                }
                                break;
                            }
                        case 8:
                            {
                                if (fieldVals.Item2 != null)
                                {
                                    if (Operator.Value == QueryOperator.Contains)
                                    {
                                        return string.Format("`DataObjectid` IN ( " + fieldVals.Item2 + " )", Value.Replace("'", "''"));
                                    }
                                    else if (Operator.Value == QueryOperator.Equals)
                                    {
                                        // return string.Format("`DataObjectid` IN ( " + fieldVals.Item2 + " )", "\"" + Value.Replace("'", "''") + "\"");
                                        return string.Format("`DataObjectid` IN ( " + fieldVals.Item2 + " )", Value.Replace("'", "''"));
                                    }
                                }
                                break;
                            }
                        case 9:  //date
                            {
                                var timeInSeconds = 0;
                                var op = "";
                                switch (Operator.Value)
                                {
                                    case QueryOperator.Equals:
                                        {
                                            op = " = ";
                                            break;
                                        }
                                    case QueryOperator.NotEquals:
                                        {
                                            op = " != ";
                                            break;
                                        }
                                    case QueryOperator.GreaterThan:
                                        {
                                            op = " > ";
                                            break;
                                        }
                                    case QueryOperator.LessThan:
                                        {
                                            op = " < ";
                                            break;
                                        }
                                    case QueryOperator.GreaterThanEqualTo:
                                        {
                                            op = " >= ";
                                            break;
                                        }
                                    case QueryOperator.LessThanEqualTo:
                                        {
                                            op = " <= ";
                                            break;
                                        }
                                }
                                return string.Format(" `DataObjectid` IN ( SELECT `DataObjectid` FROM `Fields` WHERE `FieldTypeid` = {0} AND ( SUBSTRING_INDEX(`Value`, ':', 1) * 60 * 60 ) + ( SUBSTRING_INDEX( SUBSTRING_INDEX(`Value`, ':', -2), ':', 1) * 60 ) + ( SUBSTRING_INDEX(`Value`, ':', -1) * 1 ) {1} {2} ) ", ft, op, timeInSeconds);
                            }
                        case 10:
                            {
                                if (fieldVals.Item2 != null)
                                {
                                    if (Operator.Value == QueryOperator.Contains)
                                    {
                                        return string.Format("`DataObjectid` IN ( " + fieldVals.Item2 + " )", "%" + Value.Replace("'", "''") + "%");
                                    }
                                    else if (Operator.Value == QueryOperator.Equals)
                                    {
                                        return string.Format("`DataObjectid` IN ( " + fieldVals.Item2 + " )", Value.Replace("'", "''"));
                                    }
                                }
                                break;
                            }
                        default:
                            {
                                var sqlFormat = " `DataObjectid` IN ( SELECT `DataObjectid` FROM `Fields` WHERE `FieldTypeid` = {0} AND `value` {1} ) ";

                                if (Operator.Value == QueryOperator.IsNull)
                                {
                                    return string.Format(sqlFormat, ft, " IS NULL ");
                                }
                                else if (Operator.Value == QueryOperator.IsNull)
                                {
                                    return string.Format(sqlFormat, ft, " IS NOT NULL ");
                                }
                                else
                                {
                                    var sqlStrValue = Value.Replace("'", "''");
                                    //emit only the FieldName and operator and value
                                    switch (Operator.Value)
                                    {
                                        case QueryOperator.Contains:
                                            return string.Format(sqlFormat, ft, " LIKE '%" + sqlStrValue + "%' ");
                                        case QueryOperator.NotContains:
                                            return string.Format(sqlFormat, ft, " NOT LIKE '%" + sqlStrValue + "%' ");
                                        case QueryOperator.Equals:
                                            return string.Format(sqlFormat, ft, " = '" + sqlStrValue + "' ");
                                        case QueryOperator.NotEquals:
                                            return string.Format(sqlFormat, ft, " != '" + sqlStrValue + "' ");
                                        case QueryOperator.GreaterThan:
                                            return string.Format(sqlFormat, ft, " > '" + sqlStrValue + "' ");
                                        case QueryOperator.LessThan:
                                            return string.Format(sqlFormat, ft, " < '" + sqlStrValue + "' ");
                                        case QueryOperator.GreaterThanEqualTo:
                                            return string.Format(sqlFormat, ft, " >= '" + sqlStrValue + "' ");
                                        case QueryOperator.LessThanEqualTo:
                                            return string.Format(sqlFormat, ft, " <= '" + sqlStrValue + "' ");
                                    }
                                }
                                break;
                            }
                    }
                }
            }
            return string.Empty;
        }
    }
}
