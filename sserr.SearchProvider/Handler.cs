using Amazon.CloudSearch.Model;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using sserr.Common;
using System.Diagnostics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;

namespace sserr.SearchProvider
{
    public enum SearchProviderAction
    {
        ping = 9999,
        selftest = 9998,
        search = 1,
        direct_search = 2,
        index = 3,
        indexing_status = 4,
        filter = 5,
        optionlike = 6,
        direct_talent_search = 7,
        filter_talent = 8,
        get_default_data_objects_by_template_id = 9,
        advanced_search = 10,
        advanced_search_get_search_fields = 11,
        participant_search = 12,
        data_object_search_by_guids = 13,
        get_data_objects_in = 14,
        get_platforms_by_series_and_season = 15
    }

    public class Handler
    {
        public bool IsSetup { get; private set; } = false;

        public SearchProviderResponse Execute(APIGatewayProxyRequest request, ILambdaContext context)
        {
            var timer = Stopwatch.StartNew();
            AppLog.BeginRequest(context, request);

            string actionName = null;
            SearchProviderResponse response = null;

            try
            {
                using (var dataContext = new DataContext())
                {
                    EnsureSetup(dataContext);

                    var action = (SearchProviderAction)Enum.Parse(typeof(SearchProviderAction), request.QueryStringParameters["a"]);

                    actionName = action.ToString();

                    switch (action)
                    {
                        case SearchProviderAction.ping:
                            {
                                LambdaLogger.Log("PONG!");
                                response = new SearchProviderResponse(action, "PONG!");
                                break;
                            }
                        case SearchProviderAction.selftest:
                            {
                                LambdaLogger.Log("Start Self Test.");



                                LambdaLogger.Log("End Self Test.");
                                response = new SearchProviderResponse(action, "OK!");
                                break;
                            }
                        case SearchProviderAction.search:
                        case SearchProviderAction.direct_search:
                            {
                                Guid objectType;
                                if (request.QueryStringParameters.ContainsKey("terms") && request.QueryStringParameters.ContainsKey("ot") && Guid.TryParse(request.QueryStringParameters["ot"], out objectType))
                                {
                                    var terms = new List<string>();
                                    var decode = WebUtility.UrlDecode(request.QueryStringParameters["terms"]);
                                    var splits = decode.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                                    foreach (var str in splits)
                                    {
                                        terms.Add(str);
                                    }

                                    bool getQueryFields = false;

                                    if (request.QueryStringParameters.ContainsKey("qf"))
                                    {
                                        bool.TryParse(request.QueryStringParameters["qf"], out getQueryFields);
                                    }

                                    var results = DirectSearch(dataContext, objectType, terms.ToArray(), getQueryFields);

                                    response = new SearchProviderResponse(new SearchProviderResponseBody(results));
                                }
                                break;
                            }
                        case SearchProviderAction.filter:
                            {
                                bool getQueryFields = false;

                                if (request.QueryStringParameters.ContainsKey("qf"))
                                {
                                    bool.TryParse(request.QueryStringParameters["qf"], out getQueryFields);
                                }

                                Guid objectType;
                                if (request.QueryStringParameters.ContainsKey("terms") && request.QueryStringParameters.ContainsKey("ot") && Guid.TryParse(request.QueryStringParameters["ot"], out objectType))
                                {
                                    var terms = new List<Tuple<Guid, string, int, int>>();
                                    var decode = WebUtility.UrlDecode(request.QueryStringParameters["terms"]);
                                    var splits = decode.Split("\0", StringSplitOptions.RemoveEmptyEntries);

                                    foreach (var str in splits)
                                    {
                                        var strs = str.Split('|');
                                        terms.Add(new Tuple<Guid, string, int, int>(new Guid(strs[0]), strs[1], Convert.ToInt32(strs[2]), Convert.ToInt32(strs[3])));
                                    }

                                    if (terms.Count > 0 && request.QueryStringParameters.ContainsKey("limit")
                                        && int.TryParse(request.QueryStringParameters["limit"], out int pageLimit) && pageLimit > 0)
                                    {
                                        int pageOffset = 0;

                                        if (request.QueryStringParameters.ContainsKey("offset"))
                                        {
                                            int.TryParse(request.QueryStringParameters["offset"], out pageOffset);
                                        }

                                        var page = dataContext.GetDataObjectsWithLike(objectType, terms, getQueryFields, 0, Math.Max(pageOffset, 0), pageLimit, out int pageTotal);

                                        response = new SearchProviderResponse(new SearchProviderResponseBody(page, pageTotal));
                                    }
                                    else
                                    {
                                        var results = FilterSearch(dataContext, objectType, terms, getQueryFields, 0);

                                        response = new SearchProviderResponse(new SearchProviderResponseBody(results));
                                    }
                                }
                                break;
                            }
                        case SearchProviderAction.optionlike:
                            {
                                Guid optionSetId;
                                if (request.QueryStringParameters.ContainsKey("term") && request.QueryStringParameters.ContainsKey("o") && Guid.TryParse(request.QueryStringParameters["o"], out optionSetId))
                                {
                                    var results = dataContext.GetOptionSetWithLike(optionSetId, WebUtility.UrlDecode(request.QueryStringParameters["term"]));

                                    response = new SearchProviderResponse(results);
                                }
                                break;
                            }
                        case SearchProviderAction.get_default_data_objects_by_template_id:
                            {
                                bool getQueryFields = false;

                                if (request.QueryStringParameters.ContainsKey("qf"))
                                {
                                    bool.TryParse(request.QueryStringParameters["qf"], out getQueryFields);
                                }

                                Guid objectType;
                                if (request.QueryStringParameters.ContainsKey("ot") && Guid.TryParse(request.QueryStringParameters["ot"], out objectType))
                                {
                                    var results = dataContext.GetDefaultDataObjectsByTemplateId(objectType, 25, getQueryFields, 0);
                                    response = new SearchProviderResponse(new SearchProviderResponseBody(results));
                                }
                                break;
                            }
                        case SearchProviderAction.advanced_search:
                            {
                                Guid objectType;
                                if (request.QueryStringParameters.ContainsKey("ot") && Guid.TryParse(request.QueryStringParameters["ot"], out objectType))
                                {
                                    var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();

                                    sserr.Common.Objects.QueryElement query = null;

                                    try
                                    {
                                        query = reqSerializer.Deserialize<sserr.Common.Objects.QueryElement>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));
                                    }
                                    catch
                                    {
                                    }

                                    if (query != null)
                                    {
                                        bool getQueryFields = false;

                                        if (request.QueryStringParameters.ContainsKey("qf"))
                                        {
                                            bool.TryParse(request.QueryStringParameters["qf"], out getQueryFields);
                                        }

                                        var results = dataContext.ExecuteAdvancedSearch(objectType, query, out int count, getQueryFields: getQueryFields);
                                        response = new SearchProviderResponse(new SearchProviderResponseBody(results, count));
                                    }
                                }
                                break;
                            }
                        case SearchProviderAction.advanced_search_get_search_fields:
                            {
                                Guid objectType;
                                if (request.QueryStringParameters.ContainsKey("ot") && Guid.TryParse(request.QueryStringParameters["ot"], out objectType))
                                {
                                    var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();

                                    var results = dataContext.GetAdvancedSearchFields(objectType);
                                    response = new SearchProviderResponse(results);
                                }

                                break;
                            }
                        case SearchProviderAction.participant_search:
                            {
                                if (request.QueryStringParameters.ContainsKey("first") && request.QueryStringParameters.ContainsKey("last") && request.QueryStringParameters.ContainsKey("mi"))
                                {
                                    var participants = dataContext.ParticipantSearch(request.QueryStringParameters["first"], request.QueryStringParameters["last"], request.QueryStringParameters["mi"]);
                                    response = new SearchProviderResponse(participants);
                                }

                                break;
                            }
                        case SearchProviderAction.data_object_search_by_guids:
                            {
                                bool getQueryFields = false;

                                if (request.QueryStringParameters.ContainsKey("qf"))
                                {
                                    bool.TryParse(request.QueryStringParameters["qf"], out getQueryFields);
                                }

                                if (request.QueryStringParameters.ContainsKey("guids"))
                                {
                                    var guids = request.QueryStringParameters["guids"].Split('|').Select(str => new Guid(str));

                                    var results = dataContext.GetDataObjectsByGuids(guids, getQueryFields);
                                    response = new SearchProviderResponse(new SearchProviderResponseBody(results));
                                }

                                break;
                            }
                        case SearchProviderAction.get_data_objects_in:
                            {
                                Guid t;
                                if (request.QueryStringParameters.ContainsKey("s") && request.QueryStringParameters.ContainsKey("t") && Guid.TryParse(request.QueryStringParameters["t"], out t))
                                {
                                    var dataObjects = dataContext.GetDataObjectsIn(request.QueryStringParameters["s"].Split('|').ToList(), t);

                                    response = new SearchProviderResponse(new SearchProviderResponseBody(dataObjects));
                                }

                                break;
                            }

                        case SearchProviderAction.get_platforms_by_series_and_season:
                            {
                                if (request.QueryStringParameters.ContainsKey("series") && request.QueryStringParameters.ContainsKey("seasons"))
                                {
                                    var series = request.QueryStringParameters["series"];
                                    var seasons = request.QueryStringParameters["seasons"];
                                    List<PlatformWithDistributors> platforms = dataContext.GetPlatformsBySeriesAndSeasons(series, seasons);

                                    response = new SearchProviderResponse(new SearchProviderResponseBody(platforms));
                                }

                                break;
                            }
                    }
                }

                if (response != null)
                {
                    LogRequest(request, actionName, response, timer);

                    if (Config.IsInDevMode())
                    {
                        return response;
                    }

                    return SearchProviderResponse.GzipResponse(response);
                }

                throw new NotImplementedException();
            }
            catch (Exception ex)
            {
                if (!AppLog.IsWarmer(actionName))
                {
                    AppLog.Error("search", "failed", new { action = actionName, query = AppLog.SafeQuery(request?.QueryStringParameters, 500), error = ex.Message, detail = ex.ToString(), ms = timer.ElapsedMilliseconds });
                }

                return new SearchProviderResponse(ex);
            }
        }

        // One line per search: what was asked (terms, object type, paging), how many came back, how big the response was
        // (the Lambda limit is 6 MB) and how long it took. Level Debug keeps long values whole.
        private static void LogRequest(APIGatewayProxyRequest request, string action, SearchProviderResponse response, Stopwatch timer)
        {
            if (action == null || action == "ping" || action == "selftest" || AppLog.IsWarmer(action) || !AppLog.IsEnabled("search", AppLogLevel.Info))
            {
                return;
            }

            var detailed = AppLog.IsEnabled("search", AppLogLevel.Debug);

            AppLog.Info("search", "request", new
            {
                action,
                query = AppLog.SafeQuery(request.QueryStringParameters, detailed ? 4000 : 500),
                status = response.statusCode,
                results = response.ResultCount,
                total = response.ResultTotal,
                bytes = response.body == null ? 0 : response.body.Length,
                ms = timer.ElapsedMilliseconds
            });
        }

        public string GetDocumentFromDataObject(DataObject dataObject)
        {
            var fieldList = new List<string>();

            bool ignore = true;

            if (dataObject != null && dataObject.fields != null)
            {
                foreach (var field in dataObject.fields)
                {
                    if (field.FieldType.fullTextSearchable != FullTextStatus.FullTextSearchable && !string.IsNullOrEmpty(field.value))
                    {
                        fieldList.Add(string.Format(" \"g{0}\": \"{1}\" ", field.FieldType.id.ToString("N"), Uri.EscapeDataString(field.value)));
                        ignore = false;
                    }
                }
            }

            if (!ignore)
            {
                return "{ \"type\": \"add\", \"id\": \"" + dataObject.id.ToString("N") + "\", \"fields\": { " + string.Join(',', fieldList) + " } }";
            }
            else
            {
                return null;
            }
        }

        public void EnsureSetup()
        {
            using (var dataContext = new DataContext())
            {
                EnsureSetup(dataContext);
            }
        }


        public void EnsureSetup(DataContext dataContext)
        {
            if (!IsSetup)
            {
                dataContext.EnsureDbSetup();

                IsSetup = true;
            }
        }

        public IndexField GetIndexField(FieldType fieldType)
        {
            var indexField = new IndexField();
            indexField.IndexFieldName = "g" + fieldType.id.ToString("N");
            indexField.IndexFieldType = "text";
            indexField.TextOptions = new TextOptions();
            indexField.TextOptions.AnalysisScheme = "_en_default_";
            indexField.TextOptions.ReturnEnabled = true;
            indexField.TextOptions.SortEnabled = true;
            return indexField;
        }

        public IEnumerable<DataObject> FilterSearch(DataContext dataContext, Guid objectTypeId, IList<Tuple<Guid, string, int, int>> fieldTypeValues, bool getQueryFields, int depth = 0)
        {
            if (fieldTypeValues.Count > 0)
            {
                return dataContext.GetDataObjectsWithLike(objectTypeId, fieldTypeValues, getQueryFields, depth);
            }
            else
            {
                return dataContext.GetDataObjectsByTemplateId(objectTypeId, getQueryFields, depth);
            }
        }

        public IEnumerable<DataObject> DirectSearch(DataContext dataContext, Guid objectType, string[] terms, bool getQueryFields = false)
        {
            return dataContext.GetDataObjectsWithLike(objectType, terms, getQueryFields).OrderByDescending(e => e.Modified);
        }
    }
}