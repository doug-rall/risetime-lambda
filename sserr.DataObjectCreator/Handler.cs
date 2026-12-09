using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Microsoft.VisualBasic;
using sserr.Common;
using System.Diagnostics;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace sserr.DataObjectCreator
{
    public enum DataObjectCreatorAction
    {
        ping = 9999,
        selftest = 9998,
        get = 1,
        create = 2,
        clone = 3,
        upsert = 4,
        hide = 5,
        store_asset = 6,
        get_asset = 7,
        find = 8,
        log = 9,
        segment_summary = 10,
        roles = 11,
        paycode_relations = 12,
        get_function_participant_controls = 13,
        role_participants = 14,
        get_participant_video_activities = 15,
        get_talent = 16,
        update_talent_profile_data_object = 17,
        update_talent_records_and_contracts_collection = 18,
        get_talent_by_profile_id = 19,
        get_segments_for_audio = 20,
        get_episodes_for_segment = 21,
        get_season_summary_grid = 22,
        create_new_talent = 23,
        get_participant_by_season_and_series = 24,
        add_temp_contracts_from_participants = 25,
        find_for_typeahead = 26,
        publishers = 27,
        performing_rights = 28,
        guild_from_contract = 29,
        functions_from_guild = 30,
        get_advanced_search_terms = 31,
        get_participant_audio_activities = 32,
        validate_episode_number = 33,
        create_season = 34,
        create_season_distribution = 35,
        create_episode_distribution_and_version = 36,
        create_collection_and_version_for_new_episode_distribution = 37,
        create_rundown_csv = 38,
        create_asset_distribution = 39,
        add_assets_to_distribution = 40,
        calculate_splits = 41,
        bulk_upload_template = 42,
        bulk_upload = 43,

        find_versions = 100,
        find_season_versions = 101,

        delete_audio = 661,
        delete_talent = 662,
        delete_segment = 663,
        delete_contract = 664,
        delete_episode = 665,
        delete_contributor = 666,
        delete_distributions = 667,
        get_deletes = 668,

        add_audio_to_segment = 698,
        add_videos_to_episode = 699,
        add_videos_to_version = 700,
        upsert_fields_for_data_objects = 701,
        insert_contributor = 702,
        upsert_splits = 703,
        import_contributors = 704,
        set_default_splits_for_audios = 705,
        upsert_segment_roles = 706,
        upsert_asset_copy = 707,

        create_report_uri = 9001,
        series_paycodes = 9002
    }

    public class Handler
    {
        // Request-level logging (see AppLog). The real work is in ExecuteCore.
        public DataObjectCreatorResponse Execute(APIGatewayProxyRequest request, ILambdaContext context)
        {
            var timer = Stopwatch.StartNew();
            AppLog.BeginRequest(context, request);

            string action = null;

            if (request != null && request.QueryStringParameters != null)
            {
                request.QueryStringParameters.TryGetValue("a", out action);
            }

            try
            {
                var response = ExecuteCore(request, context);

                if (!AppLog.IsWarmer(action) && AppLog.IsEnabled("data", AppLogLevel.Info))
                {
                    AppLog.Info("data", "request", new { action, query = AppLog.SafeQuery(request?.QueryStringParameters, 300), status = response?.statusCode, ms = timer.ElapsedMilliseconds });
                }

                return response;
            }
            catch (Exception ex)
            {
                if (!AppLog.IsWarmer(action))
                {
                    AppLog.Error("data", "failed", new { action, query = AppLog.SafeQuery(request?.QueryStringParameters, 300), error = ex.Message, detail = ex.ToString(), ms = timer.ElapsedMilliseconds });
                }

                throw;
            }
        }

        private DataObjectCreatorResponse ExecuteCore(APIGatewayProxyRequest request, ILambdaContext context)
        {
            LambdaLogger.Log("Enter Execute");

            DataObjectCreatorResponse response = null;

            try
            {
                using (var dataContext = new DataContext())
                {
                    LambdaLogger.Log("Data Context Created");

                    dataContext.EnsureDbSetup();

                    LambdaLogger.Log("DbSetup Ensured");

                    var action = (DataObjectCreatorAction)Enum.Parse(typeof(DataObjectCreatorAction), request.QueryStringParameters["a"]);

                    LambdaLogger.Log("Action=" + action);

                   switch (action)
                    {
                        case DataObjectCreatorAction.ping:
                            {
                                LambdaLogger.Log("PONG!");
                                response = new DataObjectCreatorResponse(action, "PONG!");

                                break;
                            }
                        case DataObjectCreatorAction.selftest:
                            {
                                LambdaLogger.Log("Start Self Test.");



                                LambdaLogger.Log("End Self Test.");
                                DataObjectCreatorResponse.PutJobSuccessResult("self test successful");
                                response = new DataObjectCreatorResponse(action, "OK!");
                                break;
                            }
                        case DataObjectCreatorAction.get:
                            {
                                int depth = 0;

                                if (request.QueryStringParameters.ContainsKey("depth"))
                                {
                                    int.TryParse(request.QueryStringParameters["depth"], out depth);
                                }

                                bool getQueryFields = false;

                                if (request.QueryStringParameters.ContainsKey("qf"))
                                {
                                    bool.TryParse(request.QueryStringParameters["qf"], out getQueryFields);
                                }

                                bool getTypeAheadFields = false;

                                if (request.QueryStringParameters.ContainsKey("ta"))
                                {
                                    bool.TryParse(request.QueryStringParameters["ta"], out getTypeAheadFields);
                                }


                                bool ignoreStatus = false;

                                if (request.QueryStringParameters.ContainsKey("is"))
                                {
                                    bool.TryParse(request.QueryStringParameters["is"], out ignoreStatus);
                                }

                                if (request.QueryStringParameters.ContainsKey("id") && Guid.TryParse(request.QueryStringParameters["id"], out Guid id))
                                {
                                    var dataObject = dataContext.GetDataObject(id, getQueryFields, depth, getTypeAheadFields, ignoreStatus);
                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, new DataObject[] { dataObject }));
                                }
                                else if (request.QueryStringParameters.ContainsKey("c") && Guid.TryParse(request.QueryStringParameters["c"], out id))
                                {
                                    Guid siloId;

                                    if (!(request.QueryStringParameters.ContainsKey("s") && Guid.TryParse(request.QueryStringParameters["s"], out siloId)))
                                    {
                                        siloId = sserr.Common.Collection.PublicSilo; //public guid
                                    }

                                    var collection = dataContext.GetDataObjectCollection(siloId, id, depth, getTypeAheadFields, getQueryFields);
                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(siloId, new sserr.Common.Collection[] { collection }));
                                }
                                break;
                            }
                        case DataObjectCreatorAction.create:
                            {
                                //https://localhost:5001/v1/dataobjectcreator?a=create&t={datatype_guid}

                                int depth = 0;

                                if (request.QueryStringParameters.ContainsKey("depth"))
                                {
                                    int.TryParse(request.QueryStringParameters["depth"], out depth);
                                }

                                Guid t;
                                if (request.QueryStringParameters.ContainsKey("t") && Guid.TryParse(request.QueryStringParameters["t"], out t))
                                {
                                    //https://localhost:5001/v1/dataobjectcreator?a=get&id={object_id_guid}
                                    var dataObject = dataContext.CreateDataObject(t, depth);

                                    if (dataObject is sserr.Common.Collection)
                                    {
                                        response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, new sserr.Common.Collection[] { dataObject as sserr.Common.Collection }), false);
                                    }
                                    else
                                    {
                                        response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, new DataObject[] { dataObject as DataObject }), false);
                                    }

                                }
                                break;
                            }
                        case DataObjectCreatorAction.clone:
                            {
                                break;
                            }
                        case DataObjectCreatorAction.upsert:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    var id = string.Empty;
                                    var username = Admin.GetUserName(request.RequestContext);
                                    var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();

                                    sserr.Common.Collection collection = null;

                                    try
                                    {
                                        collection = reqSerializer.Deserialize<sserr.Common.Collection>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));
                                        id = collection.id.ToString();
                                    }
                                    catch
                                    {
                                    }

                                    if (collection != null && collection.dataObjects != null)
                                    {
                                        LambdaLogger.Log($"INFO=Start Upsert(id=${collection.id}, username=${username})");

                                        try
                                        {
                                            dataContext.UpsertCollection(collection, request.RequestContext, username);

                                            LambdaLogger.Log($"INFO=End Upsert(id=${collection.id}, username=${username})");
                                        }
                                        catch (UnauthorizedException uex)
                                        {
                                            response = DataObjectCreatorResponse.Forbidden(uex.Message);
                                            break;
                                        }
                                    }
                                    else
                                    {
                                        sserr.Common.DataObject dataObject = null;

                                        try
                                        {
                                            dataObject = reqSerializer.Deserialize<sserr.Common.DataObject>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));
                                            id = collection.id.ToString();
                                        }
                                        catch (Exception ex)
                                        {
                                            response = new DataObjectCreatorResponse(ex);
                                            break;
                                        }

                                        if (dataObject != null)
                                        {
                                            try
                                            {
                                                LambdaLogger.Log($"INFO=Start UpsertDataObject(dataObject.id=${dataObject.id}, username=${username})");

                                                var dataObjectResp = dataContext.UpsertDataObject(dataObject, request.RequestContext, username);

                                                LambdaLogger.Log($"INFO=End UpsertDataObject(dataObject.id=${dataObject.id}, username=${username})");

                                                var identity = dataObjectResp.fields.FirstOrDefault(f =>
                                                    new FieldControlType[] {
                                                        FieldControlType.identity,
                                                        FieldControlType.segmentidentity,
                                                        FieldControlType.episodeidentity,
                                                        FieldControlType.seriesidentity
                                                    }.Contains(f.FieldType.controlType));

                                                if (identity != null)
                                                {
                                                    var composite = dataObjectResp.fields.FirstOrDefault(f => f.FieldType.controlType == FieldControlType.compositeidentity);

                                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, identity.value, composite != null ? composite.value : null));
                                                    break;
                                                }
                                            }
                                            catch (UnauthorizedException uex)
                                            {
                                                response = DataObjectCreatorResponse.Forbidden(uex.Message);
                                                break;
                                            }
                                        }
                                    }

                                    //https://localhost:5001/v1/dataobjectcreator?a=upsert&s={silo_id}

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, new DataObject[] { }));
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.hide:
                            {
                                break;
                            }
                        case DataObjectCreatorAction.store_asset:
                            {
                                //filename
                                //contenttype
                                //binary
                                //silo
                                Guid silo;
                                if (request.QueryStringParameters.ContainsKey("f") && request.QueryStringParameters.ContainsKey("c") && request.QueryStringParameters.ContainsKey("s") && Guid.TryParse(request.QueryStringParameters["s"], out silo))
                                {
                                    var filename = request.QueryStringParameters["f"];
                                    var contentType = request.QueryStringParameters["c"];

                                    var s3client = new S3Client(Config.Assets.S3AccessKey, Config.Assets.S3SecretKey, Config.Assets.S3BucketName);

                                    var assetId = string.Format(Config.Assets.FileNameFormat, silo.ToString("N"), filename);
                                    var pubTask = s3client.PublishObject(assetId, new MemoryStream(Convert.FromBase64String(request.Body)), contentType);
                                    pubTask.Wait();
                                    //request.Body;

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(silo, assetId));
                                }

                                break;
                            }
                        case DataObjectCreatorAction.get_asset:
                            {
                                Guid silo;
                                if (request.QueryStringParameters.ContainsKey("id") && request.QueryStringParameters.ContainsKey("s") && Guid.TryParse(request.QueryStringParameters["s"], out silo))
                                {
                                    var assetId = request.QueryStringParameters["id"];

                                    var s3client = new S3Client(Config.Assets.S3AccessKey, Config.Assets.S3SecretKey, Config.Assets.S3BucketName);

                                    var pubTask = s3client.GetObject(assetId);
                                    //new MemoryStream(Convert.FromBase64String(request.Body)), contentType);
                                    pubTask.Wait();
                                    //request.Body;

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(silo, assetId));
                                }
                                break;
                            }
                        case DataObjectCreatorAction.find:
                            {
                                int depth = 0;

                                if (request.QueryStringParameters.ContainsKey("depth"))
                                {
                                    int.TryParse(request.QueryStringParameters["depth"], out depth);
                                }

                                bool getQueryFields = false;

                                if (request.QueryStringParameters.ContainsKey("qf"))
                                {
                                    bool.TryParse(request.QueryStringParameters["qf"], out getQueryFields);
                                }

                                Guid t;
                                if (request.QueryStringParameters.ContainsKey("s") && request.QueryStringParameters.ContainsKey("t") && Guid.TryParse(request.QueryStringParameters["t"], out t))
                                {
                                    var dataObjects = dataContext.GetDataObjectsWithFieldLike(t, request.QueryStringParameters["s"], getQueryFields, depth);

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(Guid.Empty, dataObjects));
                                }
                                break;
                            }
                        case DataObjectCreatorAction.find_for_typeahead:
                            {
                                if (request.QueryStringParameters.ContainsKey("s") && request.QueryStringParameters.ContainsKey("t") && Guid.TryParse(request.QueryStringParameters["t"], out Guid t))
                                {
                                    string[] series = null;
                                    if (request.QueryStringParameters.ContainsKey("series"))
                                    {
                                        series = request.QueryStringParameters["series"].Split('|');
                                    }

                                    string[] season = null;
                                    if (request.QueryStringParameters.ContainsKey("season"))
                                    {
                                        season = request.QueryStringParameters["season"].Split('|');
                                    }

                                    bool findForEpisodes = false;
                                    if (request.QueryStringParameters.ContainsKey("episodes"))
                                    {
                                        bool.TryParse(request.QueryStringParameters["episodes"], out findForEpisodes);
                                    }

                                    var dataRows = dataContext.GetObjectsForTypeAhead(t, request.QueryStringParameters["s"], series, season, findForEpisodes);
                                    var dataHeader = findForEpisodes ? new List<string>() { "guid", "Id", "Title", "Ep #", "Series", "SeriesId" } : new List<string>() { "guid", "Id", "Title", "ElapsedTime", "Series", "SeriesId" };

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, dataHeader, dataRows));

                                }
                                break;
                            }
                        case DataObjectCreatorAction.log:
                            {
                                try
                                {
                                    var username = Admin.GetUserName(request.RequestContext);
                                    var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();

                                    if (request.QueryStringParameters.ContainsKey("info"))
                                    {
                                        LambdaLogger.Log("INFO=" + request.Body + "|username=" + username);
                                    }
                                    else
                                    {
                                        var logEntry = reqSerializer.Deserialize<sserr.Common.LogEntry>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));

                                        dataContext.AddLogEntry(logEntry.source, logEntry.userAgent, logEntry.exceptionmessage, logEntry.stacktrace, username);
                                    }

                                    response = new DataObjectCreatorResponse();
                                }
                                catch { }

                                break;
                            }
                        case DataObjectCreatorAction.segment_summary:
                            {
                                if (request.QueryStringParameters.ContainsKey("s") && Guid.TryParse(request.QueryStringParameters["s"], out Guid s))
                                {
                                    var summary = dataContext.GetSummary(s);

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(Guid.Empty, summary));
                                }
                                break;
                            }
                        case DataObjectCreatorAction.roles:
                            {
                                if (request.QueryStringParameters.ContainsKey("t")
                                && bool.TryParse(request.QueryStringParameters["kc"], out bool includeKeyCharacters)
                                && bool.TryParse(request.QueryStringParameters["nkc"], out bool includeNonKeyCharacters))
                                {
                                    var roles = dataContext.GetRoles(request.QueryStringParameters["t"], includeKeyCharacters, includeNonKeyCharacters);

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(Guid.Empty, roles));
                                }
                                break;
                            }
                        case DataObjectCreatorAction.role_participants:
                            {
                                if (request.QueryStringParameters.ContainsKey("r"))
                                {
                                    var participants = dataContext.GetParticipantDataObjectsFromRole(request.QueryStringParameters["r"]);

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(Guid.Empty, participants));
                                }

                                break;
                            }
                        case DataObjectCreatorAction.get_function_participant_controls:
                            {
                                if (request.QueryStringParameters.ContainsKey("pi") && Int32.TryParse(request.QueryStringParameters["pi"], out int pi)
                                    && request.QueryStringParameters.ContainsKey("season") && Int32.TryParse(request.QueryStringParameters["season"], out int season)
                                    && request.QueryStringParameters.ContainsKey("series") && request.QueryStringParameters.ContainsKey("only_contracted")
                                    && bool.TryParse(request.QueryStringParameters["only_contracted"], out bool onlyContracted)
                                    && request.QueryStringParameters.ContainsKey("type") && Enum.TryParse(request.QueryStringParameters["type"], out ContractType type))
                                {
                                    var pcs = dataContext.GetFunctionParticipantControls(pi, request.QueryStringParameters["series"], season, onlyContracted, type);

                                    response = new DataObjectCreatorResponse(pcs);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.publishers:
                            {
                                if (request.QueryStringParameters.ContainsKey("pi") && Int32.TryParse(request.QueryStringParameters["pi"], out int pi)
                                    && request.QueryStringParameters.ContainsKey("season") && Int32.TryParse(request.QueryStringParameters["season"], out int season)
                                    && request.QueryStringParameters.ContainsKey("series") && request.QueryStringParameters.ContainsKey("only_contracted")
                                    && bool.TryParse(request.QueryStringParameters["only_contracted"], out bool onlyContracted))
                                {
                                    var kvps = dataContext.GetPublishers(pi, request.QueryStringParameters["series"], season, onlyContracted);

                                    response = new DataObjectCreatorResponse(kvps);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.performing_rights:
                            {
                                if (request.QueryStringParameters.ContainsKey("publisher") && Int32.TryParse(request.QueryStringParameters["publisher"], out int publisher))
                                {
                                    var rights = dataContext.GetPeformingRights(publisher);

                                    response = new DataObjectCreatorResponse(rights);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.guild_from_contract:
                            {
                                if (request.QueryStringParameters.ContainsKey("pi") && Int32.TryParse(request.QueryStringParameters["pi"], out int pi)
                                     && request.QueryStringParameters.ContainsKey("season") && Int32.TryParse(request.QueryStringParameters["season"], out int season)
                                     && request.QueryStringParameters.ContainsKey("only_contracted") && bool.TryParse(request.QueryStringParameters["only_contracted"], out bool onlyContracted)
                                     && request.QueryStringParameters.ContainsKey("series") && request.QueryStringParameters.ContainsKey("function") && Int32.TryParse(request.QueryStringParameters["function"], out int function)
                                     && request.QueryStringParameters.ContainsKey("type") && Enum.TryParse(request.QueryStringParameters["type"], out ContractType type))
                                {
                                    var guild = dataContext.GetGuildFromContract(pi, request.QueryStringParameters["series"], season, function, onlyContracted, type);

                                    response = new DataObjectCreatorResponse(guild);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.functions_from_guild:
                            {
                                if (request.QueryStringParameters.ContainsKey("guild") && Int32.TryParse(request.QueryStringParameters["guild"], out int guild))
                                {
                                    var functions = dataContext.GetFunctionsFromGuild(guild);

                                    response = new DataObjectCreatorResponse(functions);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.paycode_relations:
                            {
                                if (request.QueryStringParameters.ContainsKey("fd"))
                                {
                                    var paycodeRelations = dataContext.GetPaycodeRelations(request.QueryStringParameters["fd"]);

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(Guid.Empty, paycodeRelations));
                                }
                                break;
                            }
                        case DataObjectCreatorAction.get_participant_video_activities:
                            {
                                int pi;

                                if (request.QueryStringParameters.ContainsKey("pi") && Int32.TryParse(request.QueryStringParameters["pi"], out pi))
                                {
                                    var dataRows = dataContext.GetVideoActivitiesByParticipant(pi);
                                    //guid|SAMID|DATE|SERIES|SEASON|ITEM|TYPE|TITLE|RATE|PAYCODE|ROLE|ELAP TIME|NOTES|LEGAL NOTES
                                    var dataHeader = new List<string>() { "guid", "Sam Id", "Date", "Series", "Season", "Item", "Segment Type", "Title", "Rate", "Paycode", "Role", "Elap Time", "Notes", "Legal Notes" };

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, dataHeader, dataRows));
                                }
                                break;
                            }
                        case DataObjectCreatorAction.get_participant_audio_activities:
                            {
                                int pi;
                                if (request.QueryStringParameters.ContainsKey("pi") && Int32.TryParse(request.QueryStringParameters["pi"], out pi))
                                {
                                    var dataRows = dataContext.GetAudioActivitiesByParticipant(pi);
                                    var dataHeader = new List<string>() { "guid", "Recorded Date", "Series", "Season", "ID", "Source", "Title", "Recorded Time", "Function" };

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, dataHeader, dataRows));
                                }
                                break;
                            }
                        case DataObjectCreatorAction.get_talent:
                            {
                                Guid id;
                                if (request.QueryStringParameters.ContainsKey("id") && Guid.TryParse(request.QueryStringParameters["id"], out id))
                                {
                                    //https://localhost:5001/v1/dataobjectcreator?a=get&id={object_id_guid}
                                    var dataObject = dataContext.GetDataObject(id, false, 1);

                                    var profileField = dataObject.fields.FirstOrDefault(e => e.FieldType.key == "profile");

                                    if (profileField != null)
                                    {
                                        var profileFirstField = profileField.valueObject.fields.FirstOrDefault(e => e.FieldType.key == "firstName");
                                        var talentfNameField = dataObject.fields.FirstOrDefault(e => e.FieldType.key == "fname");

                                        if (profileFirstField != null && talentfNameField != null)
                                        {
                                            talentfNameField.value = profileFirstField.value;
                                        }

                                        var profileLastField = profileField.valueObject.fields.FirstOrDefault(e => e.FieldType.key == "lastName");
                                        var talentlNameField = dataObject.fields.FirstOrDefault(e => e.FieldType.key == "lname");

                                        if (profileLastField != null && talentlNameField != null)
                                        {
                                            talentlNameField.value = profileLastField.value;
                                        }

                                        var profileFullField = profileField.valueObject.fields.FirstOrDefault(e => e.FieldType.key == "fullName");
                                        var talentNameField = dataObject.fields.FirstOrDefault(e => e.FieldType.key == "name");

                                        if (profileFullField != null && talentNameField != null)
                                        {
                                            talentNameField.value = profileFullField.value;
                                        }
                                    }

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, new DataObject[] { dataObject }));
                                }

                                break;
                            }
                        case DataObjectCreatorAction.update_talent_profile_data_object:
                            {
                                var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();

                                sserr.Common.DataObject profile = null;

                                try
                                {
                                    profile = reqSerializer.Deserialize<sserr.Common.DataObject>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));
                                }
                                catch (Exception ex)
                                {
                                    response = new DataObjectCreatorResponse(ex);
                                    break;
                                }

                                if (profile != null)
                                {
                                    var userName = Admin.GetUserName(request.RequestContext);
                                    dataContext.UpdateTalentProfileDataObject(profile, userName);
                                    response = new DataObjectCreatorResponse();
                                }

                                break;
                            }
                        case DataObjectCreatorAction.update_talent_records_and_contracts_collection:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("pi") && Int32.TryParse(request.QueryStringParameters["pi"], out int participantId))
                                    {
                                        var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();

                                        sserr.Common.DataObject dataObject = null;

                                        try
                                        {
                                            dataObject = reqSerializer.Deserialize<sserr.Common.DataObject>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));
                                        }
                                        catch
                                        {
                                        }

                                        if (dataObject != null)
                                        {
                                            var userName = Admin.GetUserName(request.RequestContext);
                                            var contractDetails = dataContext.UpdateTalentRecordsFromContract(participantId, dataObject, userName);
                                            response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(contractDetails.Item1, contractDetails.Item2, contractDetails.Item3));
                                        }
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.get_talent_by_profile_id:
                            {
                                Guid id;
                                if (request.QueryStringParameters.ContainsKey("id") && Guid.TryParse(request.QueryStringParameters["id"], out id))
                                {
                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, new DataObject[] { dataContext.GetTalentByProfileId(id) }));
                                }
                                break;
                            }
                        case DataObjectCreatorAction.get_episodes_for_segment:
                            {
                                if (request.QueryStringParameters.ContainsKey("id"))
                                {
                                    var dataRows = dataContext.GetEpisodesForSegment(request.QueryStringParameters["id"]);
                                    var dataHeader = new List<string>() { "guid", "Series", "Season", "Episode Number", "Collection Type", "Collection Type Id", "Title", "Video Id" };

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, dataHeader, dataRows));
                                }
                                break;
                            }
                        case DataObjectCreatorAction.get_segments_for_audio:
                            {
                                if (request.QueryStringParameters.ContainsKey("id"))
                                {
                                    var dataRows = dataContext.GetSegmentsForAudio(request.QueryStringParameters["id"]);
                                    var dataHeader = new List<string>() { "guid", "Id", "Series", "Season", "Segment Type", "Title", "Prod Date" };

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, dataHeader, dataRows));
                                }
                                break;
                            }
                        case DataObjectCreatorAction.get_season_summary_grid:
                            {
                                Guid id;
                                if (request.QueryStringParameters.ContainsKey("name") && request.QueryStringParameters.ContainsKey("id") && Guid.TryParse(request.QueryStringParameters["id"], out id))
                                {
                                    var dataRows = dataContext.GetSeasonSummaryGrid(id, request.QueryStringParameters["name"]);
                                    var dataHeader = new List<string>() { "Season", "Video", "Audio", "Participants", "Collections" };

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, dataHeader, dataRows));
                                }
                                break;
                            }
                        case DataObjectCreatorAction.create_new_talent:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                                    sserr.Common.DataObject dataObject = null;

                                    try
                                    {
                                        //dataObject = Newtonsoft.Json.JsonConvert.DeserializeObject<sserr.Common.DataObject>("{\"id\":\"21336b0e-46ed-4a6e-b118-12a393717f9d\",\"templateId\":\"d5cd63da-c3ba-e911-bf57-129d27a4875a\",\"fields\":[{\"FieldType\":{\"id\":\"17da0601-37a8-eb11-a705-126cc98f7a19\",\"key\":\"aliasLName\",\"label\":\"Alias Last Name\",\"disabled\":1,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":6,\"controlType\":4,\"type\":5},\"id\":\"a75d0b46-88a1-4c9b-b90f-c256b3603b2a\",\"value\":\"\"},{\"FieldType\":{\"id\":\"63b68905-37a8-eb11-a705-126cc98f7a19\",\"key\":\"aka\",\"label\":\"AKA or Other\",\"disabled\":1,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":7,\"controlType\":4,\"type\":5},\"id\":\"1ea4b872-22ee-42fe-b387-5488f274167b\",\"value\":\"\"},{\"FieldType\":{\"id\":\"1ab4b40f-44a8-eb11-a705-126cc98f7a19\",\"key\":\"phone\",\"label\":\"Primary Phone\",\"disabled\":1,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":8,\"controlType\":4,\"type\":5,\"pattern\":\"(1-)?d{3}-d{3}-d{4}\"},\"id\":\"d49eb879-11e9-4059-9c4d-8f2a80b55e93\",\"value\":\"\"},{\"FieldType\":{\"id\":\"ff300c25-3fa8-eb11-a705-126cc98f7a19\",\"key\":\"representatives\",\"templateGuid\":\"9f0a3c3f-3fa8-eb11-a705-126cc98f7a19\",\"label\":\"Representatives\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":-1,\"controlType\":10,\"type\":0},\"id\":\"fe41215a-54d5-4457-8246-d71d9c757021\",\"value\":\"\",\"valuesserr.Common.Collection\":{\"silo\":\"00000000-0000-0000-0000-000000000000\",\"dataObjects\":[],\"id\":\"1bc4fb6d-2773-404e-bad1-6dd4e91858ce\",\"status\":1}},{\"FieldType\":{\"id\":\"72311337-4f4f-ea11-bf57-129d27a4875a\",\"key\":\"publisher\",\"label\":\"Publisher\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":14,\"controlType\":2,\"type\":0,\"optionSet\":\"069fb096-6647-ea11-bf57-129d27a4875a\"},\"id\":\"b52917d8-ebe5-4cd3-8eb6-ea84d0c12007\"},{\"FieldType\":{\"id\":\"68042638-cfbe-e911-bf57-129d27a4875a\",\"key\":\"status\",\"label\":\"Status\",\"disabled\":1,\"hidden\":0,\"required\":1,\"fullTextSearchable\":0,\"order\":11,\"controlType\":2,\"type\":0,\"optionSet\":\"70694a5b-cfbe-e911-bf57-129d27a4875a\"},\"id\":\"0e87ef30-8f33-4d5e-8c05-5863556c847c\"},{\"FieldType\":{\"id\":\"f555d44f-c7ba-e911-bf57-129d27a4875a\",\"key\":\"contracts\",\"templateGuid\":\"85a3fd4f-b6b1-eb11-a705-126cc98f7a19\",\"label\":\"Contracts\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":9,\"controlType\":10,\"type\":0},\"id\":\"b012912b-d231-4ef0-81b0-6b2bee95bc28\",\"value\":\"\",\"valuesserr.Common.Collection\":{\"silo\":\"00000000-0000-0000-0000-000000000000\",\"dataObjects\":[{\"id\":\"a656f3cb-400c-4d30-af1e-48715af55c36\",\"templateId\":\"342e9557-e4ba-e911-bf57-129d27a4875a\",\"fields\":[{\"FieldType\":{\"id\":\"9dd73c7f-e4ba-e911-bf57-129d27a4875a\",\"key\":\"id\",\"label\":\"CID\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":1,\"controlType\":11,\"type\":0},\"id\":\"3e9bac03-32f6-4a25-b727-720134b65bb7\",\"value\":\"\"},{\"FieldType\":{\"id\":\"8e52ae88-e4ba-e911-bf57-129d27a4875a\",\"key\":\"guild\",\"label\":\"Guild\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":2,\"controlType\":2,\"type\":0,\"optionSet\":\"619ee7a0-c5ba-e911-bf57-129d27a4875a\"},\"id\":\"61909e88-3ae8-4e2e-9792-42118b698c0b\",\"value\":\"2\"},{\"FieldType\":{\"id\":\"a2771d8d-e4ba-e911-bf57-129d27a4875a\",\"key\":\"series\",\"templateGuid\":\"700b2c3e-7aca-e911-bf57-129d27a4875a\",\"label\":\"Series\",\"disabled\":0,\"hidden\":0,\"required\":1,\"fullTextSearchable\":0,\"order\":4,\"controlType\":18,\"type\":0,\"optionSet\":\"a53f614a-5b64-47b6-8b2b-d7e08238fdd2\"},\"id\":\"2d140c36-a636-47cb-aae5-8e6744ac373a\",\"value\":\"f4f1b67c-acee-e911-bf57-129d27a4875a\"},{\"FieldType\":{\"id\":\"6dcf1d94-e4ba-e911-bf57-129d27a4875a\",\"key\":\"season\",\"label\":\"Season\",\"disabled\":0,\"hidden\":0,\"required\":1,\"fullTextSearchable\":0,\"order\":5,\"controlType\":4,\"type\":5},\"id\":\"41a9bb8b-663d-4f3a-9f77-d1102b6279df\",\"value\":\"51\"},{\"FieldType\":{\"id\":\"eb24569b-e4ba-e911-bf57-129d27a4875a\",\"key\":\"function\",\"label\":\"Function\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":7,\"controlType\":2,\"type\":0,\"optionSet\":\"167cd72a-d7be-e911-bf57-129d27a4875a\"},\"id\":\"4d9d0cc5-60d1-470a-977a-0da69dbda052\",\"value\":\"1\"},{\"FieldType\":{\"id\":\"de391ba2-e4ba-e911-bf57-129d27a4875a\",\"key\":\"rate\",\"label\":\"Rate Cat\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":8,\"controlType\":2,\"type\":0,\"optionSet\":\"4a1b1c14-d8be-e911-bf57-129d27a4875a\"},\"id\":\"1159d6aa-25dd-4ae1-a244-9ada5876dea8\",\"value\":\"11\"},{\"FieldType\":{\"id\":\"86a2b5a6-e4ba-e911-bf57-129d27a4875a\",\"key\":\"noOfSegments\",\"label\":\"Segs\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":9,\"controlType\":4,\"type\":3},\"id\":\"a9c299dc-9b71-4460-b9f5-d75ee03ce651\"},{\"FieldType\":{\"id\":\"831fc9d5-6247-ea11-bf57-129d27a4875a\",\"key\":\"type\",\"label\":\"Type\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":-1,\"controlType\":4,\"type\":3},\"id\":\"08651ee0-1129-485f-8655-3608ad0d1210\"},{\"FieldType\":{\"id\":\"1cbe42d6-cebe-e911-bf57-129d27a4875a\",\"key\":\"lastModified\",\"label\":\"Last Modified\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":8,\"controlType\":4,\"type\":1},\"id\":\"22c43887-0e53-4e1b-a394-d4596bd07e75\"},{\"FieldType\":{\"id\":\"f53e11f4-5bdd-e911-bf57-129d27a4875a\",\"key\":\"temp\",\"label\":\"Quick Hire\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":9,\"controlType\":1,\"type\":0},\"id\":\"62cc3b4c-bb5d-4de0-8528-648f9990f845\",\"value\":\"false\"},{\"FieldType\":{\"id\":\"c9a8fbfb-6047-ea11-bf57-129d27a4875a\",\"key\":\"publisher\",\"label\":\"Publisher\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":-1,\"controlType\":2,\"type\":0,\"optionSet\":\"069fb096-6647-ea11-bf57-129d27a4875a\"},\"id\":\"291216ad-e4e9-4aa2-ab4d-ef87019c88a6\"}],\"status\":1,\"CreatedBy\":null,\"Created\":null,\"ModifiedBy\":null,\"Modified\":null},{\"id\":\"e241701a-4730-488f-b8e9-7f07189f622b\",\"templateId\":\"342e9557-e4ba-e911-bf57-129d27a4875a\",\"fields\":[{\"FieldType\":{\"id\":\"9dd73c7f-e4ba-e911-bf57-129d27a4875a\",\"key\":\"id\",\"label\":\"CID\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":1,\"controlType\":11,\"type\":0},\"id\":\"426314ec-f5d5-4f88-95dd-7e53fb868de1\",\"value\":\"\"},{\"FieldType\":{\"id\":\"8e52ae88-e4ba-e911-bf57-129d27a4875a\",\"key\":\"guild\",\"label\":\"Guild\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":2,\"controlType\":2,\"type\":0,\"optionSet\":\"619ee7a0-c5ba-e911-bf57-129d27a4875a\"},\"id\":\"c326dd79-764f-469f-ab6a-3f6e75b3bbc9\",\"value\":\"2\"},{\"FieldType\":{\"id\":\"a2771d8d-e4ba-e911-bf57-129d27a4875a\",\"key\":\"series\",\"templateGuid\":\"700b2c3e-7aca-e911-bf57-129d27a4875a\",\"label\":\"Series\",\"disabled\":0,\"hidden\":0,\"required\":1,\"fullTextSearchable\":0,\"order\":4,\"controlType\":18,\"type\":0,\"optionSet\":\"a53f614a-5b64-47b6-8b2b-d7e08238fdd2\"},\"id\":\"f9fdbfab-3e33-4cee-8904-160cd4027f85\",\"value\":\"f4f1b67c-acee-e911-bf57-129d27a4875a\"},{\"FieldType\":{\"id\":\"6dcf1d94-e4ba-e911-bf57-129d27a4875a\",\"key\":\"season\",\"label\":\"Season\",\"disabled\":0,\"hidden\":0,\"required\":1,\"fullTextSearchable\":0,\"order\":5,\"controlType\":4,\"type\":5},\"id\":\"fe0d7ff4-5df3-4b13-840d-59d1b69d362a\",\"value\":\"52\"},{\"FieldType\":{\"id\":\"eb24569b-e4ba-e911-bf57-129d27a4875a\",\"key\":\"function\",\"label\":\"Function\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":7,\"controlType\":2,\"type\":0,\"optionSet\":\"167cd72a-d7be-e911-bf57-129d27a4875a\"},\"id\":\"ba61b3a8-d57b-452e-ac24-38a9124bc28b\",\"value\":\"1\"},{\"FieldType\":{\"id\":\"de391ba2-e4ba-e911-bf57-129d27a4875a\",\"key\":\"rate\",\"label\":\"Rate Cat\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":8,\"controlType\":2,\"type\":0,\"optionSet\":\"4a1b1c14-d8be-e911-bf57-129d27a4875a\"},\"id\":\"97f89ac0-0daa-4249-a7f2-10169ba00701\",\"value\":\"11\"},{\"FieldType\":{\"id\":\"86a2b5a6-e4ba-e911-bf57-129d27a4875a\",\"key\":\"noOfSegments\",\"label\":\"Segs\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":9,\"controlType\":4,\"type\":3},\"id\":\"a2417431-302f-485e-8416-6268a8a8cb91\"},{\"FieldType\":{\"id\":\"831fc9d5-6247-ea11-bf57-129d27a4875a\",\"key\":\"type\",\"label\":\"Type\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":-1,\"controlType\":4,\"type\":3},\"id\":\"1cd87844-2624-49c1-99cd-75b3a7bd41f3\"},{\"FieldType\":{\"id\":\"1cbe42d6-cebe-e911-bf57-129d27a4875a\",\"key\":\"lastModified\",\"label\":\"Last Modified\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":8,\"controlType\":4,\"type\":1},\"id\":\"91d10d23-9836-4d28-a17f-44ec33449425\"},{\"FieldType\":{\"id\":\"f53e11f4-5bdd-e911-bf57-129d27a4875a\",\"key\":\"temp\",\"label\":\"Quick Hire\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":9,\"controlType\":1,\"type\":0},\"id\":\"ad4ec619-38e6-495e-b67a-9c00d4056246\",\"value\":\"false\"},{\"FieldType\":{\"id\":\"c9a8fbfb-6047-ea11-bf57-129d27a4875a\",\"key\":\"publisher\",\"label\":\"Publisher\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":-1,\"controlType\":2,\"type\":0,\"optionSet\":\"069fb096-6647-ea11-bf57-129d27a4875a\"},\"id\":\"518d8ed7-51dd-4488-bf89-e38884d3d50e\"}],\"status\":1,\"CreatedBy\":null,\"Created\":null,\"ModifiedBy\":null,\"Modified\":null},{\"id\":\"28b0f2c7-bb3b-4232-b8b4-84151fd42210\",\"templateId\":\"342e9557-e4ba-e911-bf57-129d27a4875a\",\"fields\":[{\"FieldType\":{\"id\":\"9dd73c7f-e4ba-e911-bf57-129d27a4875a\",\"key\":\"id\",\"label\":\"CID\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":1,\"controlType\":11,\"type\":0},\"id\":\"69bfd28a-2b24-468b-8567-89d964a42540\",\"value\":\"\"},{\"FieldType\":{\"id\":\"8e52ae88-e4ba-e911-bf57-129d27a4875a\",\"key\":\"guild\",\"label\":\"Guild\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":2,\"controlType\":2,\"type\":0,\"optionSet\":\"619ee7a0-c5ba-e911-bf57-129d27a4875a\"},\"id\":\"311b5ccc-2cad-4ecb-a63b-03d9c1f3658e\",\"value\":\"8\"},{\"FieldType\":{\"id\":\"a2771d8d-e4ba-e911-bf57-129d27a4875a\",\"key\":\"series\",\"templateGuid\":\"700b2c3e-7aca-e911-bf57-129d27a4875a\",\"label\":\"Series\",\"disabled\":0,\"hidden\":0,\"required\":1,\"fullTextSearchable\":0,\"order\":4,\"controlType\":18,\"type\":0,\"optionSet\":\"a53f614a-5b64-47b6-8b2b-d7e08238fdd2\"},\"id\":\"72eb5bd0-9339-49c6-bdf7-03a836cf600e\",\"value\":\"f4f1b67c-acee-e911-bf57-129d27a4875a\"},{\"FieldType\":{\"id\":\"6dcf1d94-e4ba-e911-bf57-129d27a4875a\",\"key\":\"season\",\"label\":\"Season\",\"disabled\":0,\"hidden\":0,\"required\":1,\"fullTextSearchable\":0,\"order\":5,\"controlType\":4,\"type\":5},\"id\":\"ba55c899-2e6e-4626-9e1c-7562ecaf2135\",\"value\":\"52\"},{\"FieldType\":{\"id\":\"eb24569b-e4ba-e911-bf57-129d27a4875a\",\"key\":\"function\",\"label\":\"Function\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":7,\"controlType\":2,\"type\":0,\"optionSet\":\"167cd72a-d7be-e911-bf57-129d27a4875a\"},\"id\":\"804fd79f-13e2-4b6d-906c-15cd2682d3a2\",\"value\":\"11\"},{\"FieldType\":{\"id\":\"de391ba2-e4ba-e911-bf57-129d27a4875a\",\"key\":\"rate\",\"label\":\"Rate Cat\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":8,\"controlType\":2,\"type\":0,\"optionSet\":\"4a1b1c14-d8be-e911-bf57-129d27a4875a\"},\"id\":\"d5e413f9-3711-4ee4-9c40-45e6915ef9e4\",\"value\":\"13\"},{\"FieldType\":{\"id\":\"86a2b5a6-e4ba-e911-bf57-129d27a4875a\",\"key\":\"noOfSegments\",\"label\":\"Segs\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":9,\"controlType\":4,\"type\":3},\"id\":\"fc4b618a-7a47-44c7-8573-0f6056e924ec\"},{\"FieldType\":{\"id\":\"831fc9d5-6247-ea11-bf57-129d27a4875a\",\"key\":\"type\",\"label\":\"Type\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":-1,\"controlType\":4,\"type\":3},\"id\":\"501b3454-922c-404e-8617-ff6c4b901548\"},{\"FieldType\":{\"id\":\"1cbe42d6-cebe-e911-bf57-129d27a4875a\",\"key\":\"lastModified\",\"label\":\"Last Modified\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":8,\"controlType\":4,\"type\":1},\"id\":\"072615e9-729b-4601-bedd-905f73d02950\"},{\"FieldType\":{\"id\":\"f53e11f4-5bdd-e911-bf57-129d27a4875a\",\"key\":\"temp\",\"label\":\"Quick Hire\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":9,\"controlType\":1,\"type\":0},\"id\":\"e7745c37-dbbd-46a2-96bd-cc25741e0cee\",\"value\":\"false\"},{\"FieldType\":{\"id\":\"c9a8fbfb-6047-ea11-bf57-129d27a4875a\",\"key\":\"publisher\",\"label\":\"Publisher\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":-1,\"controlType\":2,\"type\":0,\"optionSet\":\"069fb096-6647-ea11-bf57-129d27a4875a\"},\"id\":\"9de951c3-e371-4178-8b6b-c528ee0cd669\"}],\"status\":1,\"CreatedBy\":null,\"Created\":null,\"ModifiedBy\":null,\"Modified\":null},{\"id\":\"258a2cc5-b786-4e41-99fd-9778b68e4376\",\"templateId\":\"342e9557-e4ba-e911-bf57-129d27a4875a\",\"fields\":[{\"FieldType\":{\"id\":\"9dd73c7f-e4ba-e911-bf57-129d27a4875a\",\"key\":\"id\",\"label\":\"CID\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":1,\"controlType\":11,\"type\":0},\"id\":\"6c338793-7a62-42fa-8b18-b2ed8ebce7e0\",\"value\":\"\"},{\"FieldType\":{\"id\":\"8e52ae88-e4ba-e911-bf57-129d27a4875a\",\"key\":\"guild\",\"label\":\"Guild\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":2,\"controlType\":2,\"type\":0,\"optionSet\":\"619ee7a0-c5ba-e911-bf57-129d27a4875a\"},\"id\":\"e810c7a3-bd81-4268-9216-58c7985df642\",\"value\":\"8\"},{\"FieldType\":{\"id\":\"a2771d8d-e4ba-e911-bf57-129d27a4875a\",\"key\":\"series\",\"templateGuid\":\"700b2c3e-7aca-e911-bf57-129d27a4875a\",\"label\":\"Series\",\"disabled\":0,\"hidden\":0,\"required\":1,\"fullTextSearchable\":0,\"order\":4,\"controlType\":18,\"type\":0,\"optionSet\":\"a53f614a-5b64-47b6-8b2b-d7e08238fdd2\"},\"id\":\"02b35dc9-4745-48c8-98fe-e9bd712bef99\",\"value\":\"2f3dc23f-9d41-437f-9256-57ad075e2051\"},{\"FieldType\":{\"id\":\"6dcf1d94-e4ba-e911-bf57-129d27a4875a\",\"key\":\"season\",\"label\":\"Season\",\"disabled\":0,\"hidden\":0,\"required\":1,\"fullTextSearchable\":0,\"order\":5,\"controlType\":4,\"type\":5},\"id\":\"088ef780-23dd-44c6-8c31-8f3ab54e5ba7\",\"value\":\"2020\"},{\"FieldType\":{\"id\":\"eb24569b-e4ba-e911-bf57-129d27a4875a\",\"key\":\"function\",\"label\":\"Function\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":7,\"controlType\":2,\"type\":0,\"optionSet\":\"167cd72a-d7be-e911-bf57-129d27a4875a\"},\"id\":\"67e14f85-8c8a-45d5-b11f-b3d31690e648\",\"value\":\"11\"},{\"FieldType\":{\"id\":\"de391ba2-e4ba-e911-bf57-129d27a4875a\",\"key\":\"rate\",\"label\":\"Rate Cat\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":8,\"controlType\":2,\"type\":0,\"optionSet\":\"4a1b1c14-d8be-e911-bf57-129d27a4875a\"},\"id\":\"d767435b-8b4c-49c5-9031-885e8acddf08\",\"value\":\"13\"},{\"FieldType\":{\"id\":\"86a2b5a6-e4ba-e911-bf57-129d27a4875a\",\"key\":\"noOfSegments\",\"label\":\"Segs\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":9,\"controlType\":4,\"type\":3},\"id\":\"4d85ec37-e2c5-4ed4-87a7-41744338551d\"},{\"FieldType\":{\"id\":\"831fc9d5-6247-ea11-bf57-129d27a4875a\",\"key\":\"type\",\"label\":\"Type\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":-1,\"controlType\":4,\"type\":3},\"id\":\"1541fef5-6b9c-4bd0-a75e-b1f3076fe73e\"},{\"FieldType\":{\"id\":\"1cbe42d6-cebe-e911-bf57-129d27a4875a\",\"key\":\"lastModified\",\"label\":\"Last Modified\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":8,\"controlType\":4,\"type\":1},\"id\":\"bea8e7fc-1bd9-41a1-9ef1-8d20a1977b54\"},{\"FieldType\":{\"id\":\"f53e11f4-5bdd-e911-bf57-129d27a4875a\",\"key\":\"temp\",\"label\":\"Quick Hire\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":9,\"controlType\":1,\"type\":0},\"id\":\"257e6335-2d59-4a8c-9556-87775242e2a4\",\"value\":\"false\"},{\"FieldType\":{\"id\":\"c9a8fbfb-6047-ea11-bf57-129d27a4875a\",\"key\":\"publisher\",\"label\":\"Publisher\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":-1,\"controlType\":2,\"type\":0,\"optionSet\":\"069fb096-6647-ea11-bf57-129d27a4875a\"},\"id\":\"a0c43e8d-513e-44d3-9fac-c05493689e2d\"}],\"status\":1,\"CreatedBy\":null,\"Created\":null,\"ModifiedBy\":null,\"Modified\":null}],\"id\":\"6c45ef11-4263-4efc-87c4-a34bad2f0714\",\"status\":1}},{\"FieldType\":{\"id\":\"e5563c54-c7ba-e911-bf57-129d27a4875a\",\"key\":\"activity\",\"label\":\"Activity\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":10,\"controlType\":15,\"type\":0},\"id\":\"10e11dd0-cad4-47f8-905f-98e95573f3ea\",\"value\":\"\"},{\"FieldType\":{\"id\":\"f4ce3858-c7ba-e911-bf57-129d27a4875a\",\"key\":\"profile\",\"templateGuid\":\"6d569cba-0cea-4d6d-8462-be84a41a12ef\",\"label\":\"Profile\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":11,\"controlType\":9,\"type\":0},\"id\":\"6e11a241-3cb1-4463-8620-63b3949fadbc\",\"value\":\"216b0140-95cf-4357-b93c-ab0a0ad620c7\",\"valueObject\":{\"id\":\"216b0140-95cf-4357-b93c-ab0a0ad620c7\",\"templateId\":\"6d569cba-0cea-4d6d-8462-be84a41a12ef\",\"fields\":[{\"FieldType\":{\"id\":\"fc34dc01-8922-4ea3-b6be-c7e68fee1207\",\"key\":\"id\",\"label\":\"TalentID\",\"disabled\":1,\"hidden\":0,\"required\":1,\"fullTextSearchable\":0,\"order\":10,\"controlType\":11,\"type\":0},\"id\":\"ea348628-d657-4bcf-98f4-8b3c40e01d3a\",\"value\":\"\"},{\"FieldType\":{\"id\":\"3be0d80c-2983-ea11-a41e-121e89d0a793\",\"key\":\"ipiCae\",\"label\":\"IPI\\/CAE#\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":13,\"controlType\":4,\"type\":5},\"id\":\"65cd46c5-5bbf-4e89-888e-195758c7f62c\",\"value\":\"\"},{\"FieldType\":{\"id\":\"36fa2384-0cad-eb11-a705-126cc98f7a19\",\"key\":\"aliasFName\",\"label\":\"Alias First Name\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":5,\"controlType\":4,\"type\":5},\"id\":\"22b30f3a-9d3f-42b7-9192-e4ff7172f698\",\"value\":\"\"},{\"FieldType\":{\"id\":\"d2396f88-0cad-eb11-a705-126cc98f7a19\",\"key\":\"aliasLName\",\"label\":\"Alias Last Name\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":6,\"controlType\":4,\"type\":5},\"id\":\"1d53b719-dcb6-47d4-8e11-5fd0de1b2387\",\"value\":\"\"},{\"FieldType\":{\"id\":\"0ace6292-0cad-eb11-a705-126cc98f7a19\",\"key\":\"aka\",\"label\":\"AKA or Other\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":7,\"controlType\":4,\"type\":5},\"id\":\"c2ed9416-0088-4a6e-a4d2-ae9d66dea701\",\"value\":\"\"},{\"FieldType\":{\"id\":\"e77ffb97-0cad-eb11-a705-126cc98f7a19\",\"key\":\"phone\",\"label\":\"Primary Phone\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":8,\"controlType\":4,\"type\":5,\"pattern\":\"(1-)?d{3}-d{3}-d{4}\"},\"id\":\"e682338f-ac39-45f6-a6a0-14417ece59d3\",\"value\":\"\"},{\"FieldType\":{\"id\":\"cc3eda9b-ee97-45c9-891a-447ccd842ca5\",\"key\":\"middleInitial\",\"label\":\"Talent Legal MI\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":3,\"controlType\":4,\"type\":5},\"id\":\"d8dbd27f-838b-4e40-9e6e-33747555f036\",\"value\":\"RAYRAY\"},{\"FieldType\":{\"id\":\"00faed9b-0cad-eb11-a705-126cc98f7a19\",\"key\":\"email\",\"label\":\"Primary Email\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":9,\"controlType\":4,\"type\":2},\"id\":\"c1289376-9d5f-427e-92e4-2c9377f96ca7\",\"value\":\"dougierayray@rall.com\"},{\"FieldType\":{\"id\":\"0bd4f1a0-0cad-eb11-a705-126cc98f7a19\",\"key\":\"hireDate\",\"label\":\"Hire Date\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":12,\"controlType\":4,\"type\":1},\"id\":\"3018aa13-5fa2-4452-8cdf-acd233dd83b4\"},{\"FieldType\":{\"id\":\"1591fea4-0283-4d89-9ca8-9f44e9a915cd\",\"key\":\"fullName\",\"label\":\"Participant\",\"disabled\":1,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":5,\"controlType\":4,\"type\":5},\"id\":\"ca5ec4b0-ae48-4684-a997-335d072b9b03\",\"value\":\"\"},{\"FieldType\":{\"id\":\"3fd5babe-9eb8-4979-b7b1-013fa0d51836\",\"key\":\"lastModified\",\"label\":\"Last Modified\",\"disabled\":1,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":-1,\"controlType\":4,\"type\":1},\"id\":\"c87cdbb8-65aa-4bc7-85b4-bafa133569ae\"},{\"FieldType\":{\"id\":\"1b1ab5cb-d7be-e911-bf57-129d27a4875a\",\"key\":\"status\",\"label\":\"Status\",\"disabled\":0,\"hidden\":0,\"required\":1,\"fullTextSearchable\":0,\"order\":11,\"controlType\":2,\"type\":0,\"optionSet\":\"70694a5b-cfbe-e911-bf57-129d27a4875a\"},\"id\":\"51c4b2e7-4272-4894-a56b-e4525b1e059c\"},{\"FieldType\":{\"id\":\"a5951cd3-b138-419e-89c2-54f8230faa49\",\"key\":\"lastName\",\"label\":\"Talent Legal Last\",\"disabled\":0,\"hidden\":0,\"required\":1,\"fullTextSearchable\":0,\"order\":4,\"controlType\":4,\"type\":5},\"id\":\"5e36354e-0d42-4e34-a894-59031d1c9c32\",\"value\":\"RALL\"},{\"FieldType\":{\"id\":\"e66c6dd6-a821-477a-b163-eb10404565b9\",\"key\":\"firstName\",\"label\":\"Talent Legal First\",\"disabled\":0,\"hidden\":0,\"required\":1,\"fullTextSearchable\":0,\"order\":2,\"controlType\":4,\"type\":5},\"id\":\"1a68bf21-49e4-4ee7-b1a6-31c21123e2d0\",\"value\":\"DOUGIE\"},{\"FieldType\":{\"id\":\"cec87feb-0dad-eb11-a705-126cc98f7a19\",\"key\":\"hireType\",\"label\":\"Hire Type\",\"disabled\":0,\"hidden\":0,\"required\":1,\"fullTextSearchable\":0,\"order\":1,\"controlType\":2,\"type\":0,\"optionSet\":\"d1183f4a-37a8-eb11-a705-126cc98f7a19\"},\"id\":\"cda731dd-b4b2-4fdf-8b50-f8450eff3a24\",\"value\":\"1\"}],\"status\":1,\"CreatedBy\":null,\"Created\":null,\"ModifiedBy\":null,\"Modified\":null}},{\"FieldType\":{\"id\":\"7eafe95c-3ea8-eb11-a705-126cc98f7a19\",\"key\":\"beneficiaries\",\"templateGuid\":\"face6dfd-3ea8-eb11-a705-126cc98f7a19\",\"label\":\"Beneficiaries\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":-1,\"controlType\":10,\"type\":0},\"id\":\"5910f970-3907-4825-be59-bbd53af70790\",\"value\":\"\",\"valuesserr.Common.Collection\":{\"silo\":\"00000000-0000-0000-0000-000000000000\",\"dataObjects\":[{\"id\":\"32ca5dc1-ea1b-484b-9a3f-9a0ba8d3387e\",\"templateId\":\"342e9557-e4ba-e911-bf57-129d27a4875a\",\"fields\":[{\"FieldType\":{\"id\":\"9dd73c7f-e4ba-e911-bf57-129d27a4875a\",\"key\":\"id\",\"label\":\"CID\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":1,\"controlType\":11,\"type\":0},\"id\":\"e1a0f856-db75-4ad2-9182-69f4b619bdde\",\"value\":\"\"},{\"FieldType\":{\"id\":\"8e52ae88-e4ba-e911-bf57-129d27a4875a\",\"key\":\"guild\",\"label\":\"Guild\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":2,\"controlType\":2,\"type\":0,\"optionSet\":\"619ee7a0-c5ba-e911-bf57-129d27a4875a\"},\"id\":\"beb88e34-a2f5-404c-a520-2700191bdcaf\"},{\"FieldType\":{\"id\":\"a2771d8d-e4ba-e911-bf57-129d27a4875a\",\"key\":\"series\",\"templateGuid\":\"700b2c3e-7aca-e911-bf57-129d27a4875a\",\"label\":\"Series\",\"disabled\":0,\"hidden\":0,\"required\":1,\"fullTextSearchable\":0,\"order\":4,\"controlType\":18,\"type\":0,\"optionSet\":\"a53f614a-5b64-47b6-8b2b-d7e08238fdd2\"},\"id\":\"746733ec-ba83-4648-b1cc-f425d274899e\",\"value\":\"\"},{\"FieldType\":{\"id\":\"6dcf1d94-e4ba-e911-bf57-129d27a4875a\",\"key\":\"season\",\"label\":\"Season\",\"disabled\":0,\"hidden\":0,\"required\":1,\"fullTextSearchable\":0,\"order\":5,\"controlType\":4,\"type\":5},\"id\":\"ad961f7f-3443-4530-842b-eba2bfd51a61\",\"value\":\"\"},{\"FieldType\":{\"id\":\"eb24569b-e4ba-e911-bf57-129d27a4875a\",\"key\":\"function\",\"label\":\"Function\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":7,\"controlType\":2,\"type\":0,\"optionSet\":\"167cd72a-d7be-e911-bf57-129d27a4875a\"},\"id\":\"aa1a3896-be67-48cd-a97d-cf933fdd74f4\"},{\"FieldType\":{\"id\":\"de391ba2-e4ba-e911-bf57-129d27a4875a\",\"key\":\"rate\",\"label\":\"Rate Cat\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":8,\"controlType\":2,\"type\":0,\"optionSet\":\"4a1b1c14-d8be-e911-bf57-129d27a4875a\"},\"id\":\"278f8486-b960-4291-99bd-2144a81e25ad\"},{\"FieldType\":{\"id\":\"86a2b5a6-e4ba-e911-bf57-129d27a4875a\",\"key\":\"noOfSegments\",\"label\":\"Segs\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":9,\"controlType\":4,\"type\":3},\"id\":\"9618e653-5d19-44e1-a7e1-c8eab4e5b7ac\"},{\"FieldType\":{\"id\":\"831fc9d5-6247-ea11-bf57-129d27a4875a\",\"key\":\"type\",\"label\":\"Type\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":-1,\"controlType\":4,\"type\":3},\"id\":\"bd4ddeb1-4220-443b-bcb4-09588d7ab6d7\"},{\"FieldType\":{\"id\":\"1cbe42d6-cebe-e911-bf57-129d27a4875a\",\"key\":\"lastModified\",\"label\":\"Last Modified\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":8,\"controlType\":4,\"type\":1},\"id\":\"823ba1ef-fec4-42f9-abcf-06c7b7aaf9e9\"},{\"FieldType\":{\"id\":\"f53e11f4-5bdd-e911-bf57-129d27a4875a\",\"key\":\"temp\",\"label\":\"Quick Hire\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":9,\"controlType\":1,\"type\":0},\"id\":\"4aa3897e-fe05-47ae-bdd2-3ac9a0985417\",\"value\":\"false\"},{\"FieldType\":{\"id\":\"c9a8fbfb-6047-ea11-bf57-129d27a4875a\",\"key\":\"publisher\",\"label\":\"Publisher\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":-1,\"controlType\":2,\"type\":0,\"optionSet\":\"069fb096-6647-ea11-bf57-129d27a4875a\"},\"id\":\"01ad4f0a-d36c-43c0-9d1c-387efdbf4fcd\"}],\"status\":1,\"CreatedBy\":null,\"Created\":null,\"ModifiedBy\":null,\"Modified\":null}],\"id\":\"eb10dcd9-25b0-4bef-a935-966b9f389c8d\",\"status\":1}},{\"FieldType\":{\"id\":\"a238f377-c6ba-e911-bf57-129d27a4875a\",\"key\":\"lname\",\"label\":\"Talent Legal Last\",\"disabled\":1,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":3,\"controlType\":4,\"type\":5},\"id\":\"6840316a-4e1e-4662-bf34-3055eea4fd14\",\"value\":\"\"},{\"FieldType\":{\"id\":\"0052ab81-c5ba-e911-bf57-129d27a4875a\",\"key\":\"guild\",\"label\":\"Guild\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":3,\"controlType\":2,\"type\":0,\"optionSet\":\"619ee7a0-c5ba-e911-bf57-129d27a4875a\"},\"id\":\"cdadece5-5f07-44da-81c8-1f01073f4f3e\"},{\"FieldType\":{\"id\":\"db41348e-c5ba-e911-bf57-129d27a4875a\",\"key\":\"id\",\"label\":\"TalentID\",\"disabled\":1,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":10,\"controlType\":4,\"type\":5},\"id\":\"65dcf631-a31d-465e-a151-666808e4a0e5\",\"value\":\"\"},{\"FieldType\":{\"id\":\"40e8488f-c6ba-e911-bf57-129d27a4875a\",\"key\":\"fname\",\"label\":\"Talent Legal First\",\"disabled\":1,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":2,\"controlType\":4,\"type\":5},\"id\":\"aeeecd8b-3ce8-4884-9e9d-f2aaccbdc483\",\"value\":\"\"},{\"FieldType\":{\"id\":\"5ee56494-c5ba-e911-bf57-129d27a4875a\",\"key\":\"series\",\"templateGuid\":\"700b2c3e-7aca-e911-bf57-129d27a4875a\",\"label\":\"Series\",\"disabled\":0,\"hidden\":0,\"required\":1,\"fullTextSearchable\":0,\"order\":4,\"controlType\":18,\"type\":0,\"optionSet\":\"a53f614a-5b64-47b6-8b2b-d7e08238fdd2\"},\"id\":\"5a472f82-7e30-4b32-abc9-e5e70ccd3305\",\"value\":\"\"},{\"FieldType\":{\"id\":\"cdae4499-c6ba-e911-bf57-129d27a4875a\",\"key\":\"name\",\"label\":\"Fullname\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":8,\"controlType\":4,\"type\":5},\"id\":\"9081d253-1c49-4310-8ab0-0332a633b3b7\",\"value\":\"\"},{\"FieldType\":{\"id\":\"710c589a-c5ba-e911-bf57-129d27a4875a\",\"key\":\"season\",\"label\":\"Last Season\",\"disabled\":0,\"hidden\":0,\"required\":1,\"fullTextSearchable\":0,\"order\":5,\"controlType\":4,\"type\":5},\"id\":\"5e5b9630-fceb-4c14-8978-1830824d0907\",\"value\":\"\"},{\"FieldType\":{\"id\":\"8e285bac-d7be-e911-bf57-129d27a4875a\",\"key\":\"function\",\"label\":\"Function\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":3,\"controlType\":2,\"type\":0,\"optionSet\":\"167cd72a-d7be-e911-bf57-129d27a4875a\"},\"id\":\"3ee4ad0e-b68b-496b-979f-6ce06ea336c1\"},{\"FieldType\":{\"id\":\"4e0ca1c7-cebe-e911-bf57-129d27a4875a\",\"key\":\"lastModified\",\"label\":\"Last Modified\",\"disabled\":0,\"hidden\":1,\"required\":0,\"fullTextSearchable\":0,\"order\":13,\"controlType\":4,\"type\":1},\"id\":\"7568e021-4102-43f1-86f9-7319c8d67c03\"},{\"FieldType\":{\"id\":\"407c47de-3ba8-eb11-a705-126cc98f7a19\",\"key\":\"hireDate\",\"label\":\"Hire Date\",\"disabled\":1,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":12,\"controlType\":4,\"type\":1},\"id\":\"c410f52f-61e0-4aa5-b58e-cf72f211f000\"},{\"FieldType\":{\"id\":\"3eabdbe3-36a8-eb11-a705-126cc98f7a19\",\"key\":\"hireType\",\"label\":\"Hire Type\",\"disabled\":1,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":1,\"controlType\":2,\"type\":0,\"optionSet\":\"d1183f4a-37a8-eb11-a705-126cc98f7a19\"},\"id\":\"8e341a39-6d5d-4582-8f74-094132466c8d\"},{\"FieldType\":{\"id\":\"4ef012e8-36a8-eb11-a705-126cc98f7a19\",\"key\":\"middleInitial\",\"label\":\"Talent Legal MI\",\"disabled\":1,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":4,\"controlType\":4,\"type\":5},\"id\":\"048072b0-b47e-498a-96f7-1428b6d10d14\",\"value\":\"\"},{\"FieldType\":{\"id\":\"cddf25ec-2883-ea11-a41e-121e89d0a793\",\"key\":\"ipiCae\",\"label\":\"IPI\\/CAE#\",\"disabled\":0,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":-10,\"controlType\":4,\"type\":5},\"id\":\"d9fea95b-82bf-4d32-9ff3-de2344536589\",\"value\":\"\"},{\"FieldType\":{\"id\":\"7d4d17f1-43a8-eb11-a705-126cc98f7a19\",\"key\":\"email\",\"label\":\"Primary Email\",\"disabled\":1,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":9,\"controlType\":4,\"type\":2},\"id\":\"06f7fbbb-846c-4cd5-894f-3f1948f3d627\",\"value\":\"\"},{\"FieldType\":{\"id\":\"c44e69fc-36a8-eb11-a705-126cc98f7a19\",\"key\":\"aliasFName\",\"label\":\"Alias First Name\",\"disabled\":1,\"hidden\":0,\"required\":0,\"fullTextSearchable\":0,\"order\":5,\"controlType\":4,\"type\":5},\"id\":\"e0757347-94c4-4c84-b12a-51fe81da1139\",\"value\":\"\"}],\"status\":1,\"CreatedBy\":null,\"Created\":null,\"ModifiedBy\":null,\"Modified\":null}");
                                        dataObject = reqSerializer.Deserialize<sserr.Common.DataObject>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));
                                    }
                                    catch (Exception ex)
                                    {
                                        response = new DataObjectCreatorResponse(ex);
                                        break;
                                    }

                                    if (dataObject != null)
                                    {
                                        var tuple = dataContext.CreateNewTalent(dataObject, Admin.GetUserName(request.RequestContext), sserr.Common.Admin.IsAdmin(request.RequestContext));

                                        response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(tuple.Item1, tuple.Item2, tuple.Item3));
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.get_participant_by_season_and_series:
                            {
                                if (request.QueryStringParameters.ContainsKey("season") && Int32.TryParse(request.QueryStringParameters["season"], out int season)
                                    && request.QueryStringParameters.ContainsKey("name") && request.QueryStringParameters.ContainsKey("series")
                                    && request.QueryStringParameters.ContainsKey("only_contracted") && bool.TryParse(request.QueryStringParameters["only_contracted"], out bool onlyContracted)
                                    && request.QueryStringParameters.ContainsKey("type") && Enum.TryParse(request.QueryStringParameters["type"], out ContractType type))
                                {
                                    var dataRows = dataContext.GetParticipantsBySeasonAndSeries(request.QueryStringParameters["name"], request.QueryStringParameters["series"], season, onlyContracted, type);
                                    var dataHeader = new List<string>() { "guid", "Name", "Id", "Lname", "Fname", "HireType", "Contract" };

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, dataHeader, dataRows));
                                }
                                break;
                            }
                        case DataObjectCreatorAction.add_temp_contracts_from_participants:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    LambdaLogger.Log("entered add_temp_contracts_from_participants");

                                    if (request.QueryStringParameters.ContainsKey("season") && Int32.TryParse(request.QueryStringParameters["season"], out int season) && request.QueryStringParameters.ContainsKey("series"))
                                    {
                                        var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();

                                        List<sserr.Common.DataObject> dataObjects = null;

                                        try
                                        {
                                            dataObjects = reqSerializer.Deserialize<List<sserr.Common.DataObject>>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));
                                        }
                                        catch
                                        {
                                        }

                                        if (dataObjects != null)
                                        {
                                            LambdaLogger.Log("calling AddTempContracts()");
                                            dataContext.AddTempContracts(dataObjects, request.QueryStringParameters["series"], season, sserr.Common.Admin.IsAdmin(request.RequestContext), Admin.GetUserName(request.RequestContext));
                                            LambdaLogger.Log("AddTempContracts() called");

                                            response = new DataObjectCreatorResponse();
                                        }
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.validate_episode_number:
                            {
                                int season;

                                if (request.QueryStringParameters.ContainsKey("season") && Int32.TryParse(request.QueryStringParameters["season"], out season) &&
                                     request.QueryStringParameters.ContainsKey("series") && request.QueryStringParameters.ContainsKey("episode_no"))
                                {
                                    var valid = dataContext.ValidateEpisodeNumberAndGetCollectionId(request.QueryStringParameters["series"], season, request.QueryStringParameters["episode_no"], out string collectionId);
                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(valid, collectionId));
                                }

                                break;
                            }
                        case DataObjectCreatorAction.create_season:
                            {
                                if (sserr.Common.Admin.IsAdmin(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("series_id") && Guid.TryParse(request.QueryStringParameters["series_id"], out Guid seriesId)
                                        && request.QueryStringParameters.ContainsKey("season_id") && Guid.TryParse(request.QueryStringParameters["season_id"], out Guid seasonId))
                                    {
                                        var techNotes = string.Empty;

                                        if (request.QueryStringParameters.ContainsKey("tech_notes") && !string.IsNullOrWhiteSpace(request.QueryStringParameters["tech_notes"]))
                                        {
                                            techNotes = request.QueryStringParameters["tech_notes"];
                                        }

                                        if (!dataContext.TryCreateNewSeason(seriesId, seasonId, techNotes, Admin.GetUserName(request.RequestContext), out Exception exception))
                                        {
                                            response = new DataObjectCreatorResponse(exception);
                                        }
                                        else
                                        {
                                            response = new DataObjectCreatorResponse();
                                        }
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.create_rundown_csv:
                            {
                                if (request.QueryStringParameters.ContainsKey("rundown"))
                                {
                                    var splits = request.QueryStringParameters["rundown"].Split("_");

                                    if (Guid.TryParse(splits[0], out Guid rundownCollectionSilo) && Guid.TryParse(splits[1], out Guid rundownCollectionId))
                                    {
                                        if (!dataContext.TryCreateRundownCsv(rundownCollectionSilo, rundownCollectionId, out byte[] bytes, out string contentType, out Exception exception))
                                        {
                                            response = new DataObjectCreatorResponse(exception);
                                        }
                                        else
                                        {
                                            response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(bytes, contentType));
                                        }
                                    }
                                }
                                break;
                            }
                        case DataObjectCreatorAction.delete_audio:
                            {
                                if (sserr.Common.Admin.IsSuperUser(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("id") && Guid.TryParse(request.QueryStringParameters["id"], out Guid id))
                                    {
                                        response = new DataObjectCreatorResponse(dataContext.DeleteAudio(id));
                                    }
                                    else if (!string.IsNullOrEmpty(request.Body))
                                    {
                                        var ids = JsonSerializer.Deserialize<List<Guid>>(request.Body);
                                        response = new DataObjectCreatorResponse(dataContext.DeleteAudios(ids));
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.delete_talent:
                            {
                                if (sserr.Common.Admin.IsSuperUser(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("id") && Guid.TryParse(request.QueryStringParameters["id"], out Guid id))
                                    {
                                        response = new DataObjectCreatorResponse(dataContext.DeleteTalent(id));
                                    }
                                    else if (!string.IsNullOrEmpty(request.Body))
                                    {
                                        var ids = JsonSerializer.Deserialize<List<Guid>>(request.Body);
                                        response = new DataObjectCreatorResponse(dataContext.DeleteTalents(ids));
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.delete_segment:
                            {
                                if (sserr.Common.Admin.IsSuperUser(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("id") && Guid.TryParse(request.QueryStringParameters["id"], out Guid id))
                                    {
                                        response = new DataObjectCreatorResponse(dataContext.DeleteSegment(id, Admin.GetUserName(request.RequestContext)));
                                    }
                                    else if (!string.IsNullOrEmpty(request.Body))
                                    {
                                        var ids = JsonSerializer.Deserialize<List<Guid>>(request.Body);
                                        response = new DataObjectCreatorResponse(dataContext.DeleteSegments(ids, Admin.GetUserName(request.RequestContext)));
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.delete_contract:
                            {
                                if (sserr.Common.Admin.IsSuperUser(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("id") && Guid.TryParse(request.QueryStringParameters["id"], out Guid id))
                                    {
                                        response = new DataObjectCreatorResponse(dataContext.DeleteContract(id));
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.delete_contributor:
                            {
                                if (request.QueryStringParameters.ContainsKey("id") && Guid.TryParse(request.QueryStringParameters["id"], out Guid id))
                                {
                                    response = new DataObjectCreatorResponse(dataContext.DeleteContributor(id));
                                }
                                break;
                            }
                        case DataObjectCreatorAction.delete_episode:
                            {
                                if (sserr.Common.Admin.IsSuperUser(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("id") && Guid.TryParse(request.QueryStringParameters["id"], out Guid id))
                                    {
                                        response = new DataObjectCreatorResponse(dataContext.DeleteEpisode(id, Admin.GetUserName(request.RequestContext)));
                                    }
                                    else if (!string.IsNullOrEmpty(request.Body))
                                    {
                                        var ids = JsonSerializer.Deserialize<List<Guid>>(request.Body);
                                        response = new DataObjectCreatorResponse(dataContext.DeleteEpisodes(ids, Admin.GetUserName(request.RequestContext)));
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.delete_distributions:
                            {
                                var guids = new List<Guid>();
                                if (request.QueryStringParameters.ContainsKey("ids") && !string.IsNullOrWhiteSpace(request.QueryStringParameters["ids"]))
                                {
                                    guids = getGuids(request.QueryStringParameters["ids"]);
                                    response = new DataObjectCreatorResponse(dataContext.DeleteDistributions(guids, Admin.GetUserName(request.RequestContext)));
                                }
                                else if (!string.IsNullOrEmpty(request.Body))
                                {
                                    var ids = JsonSerializer.Deserialize<List<Guid>>(request.Body);
                                    response = new DataObjectCreatorResponse(dataContext.DeleteDistributionsWithChecks(ids, Admin.GetUserName(request.RequestContext)));
                                }

                                break;
                            }
                        case DataObjectCreatorAction.get_deletes:
                            {
                                Guid t;
                                if (request.QueryStringParameters.ContainsKey("t") && Guid.TryParse(request.QueryStringParameters["t"], out t))
                                {
                                    var dataRows = dataContext.GetDeletes(t, out List<string> headers);
                                    var dataHeader = new List<string>() { "guid", "Id", "Series", "Season", "Segment Type", "Title", "Prod Date" };

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, headers, dataRows));

                                }
                                break;
                            }
                        case DataObjectCreatorAction.get_advanced_search_terms:
                            {
                                int searchId;
                                if (request.QueryStringParameters.ContainsKey("search_id") && int.TryParse(request.QueryStringParameters["search_id"], out searchId))
                                {
                                    var terms = dataContext.GetAdvancedSearchTerms(searchId);

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(terms));
                                }
                                break;
                            }
                        case DataObjectCreatorAction.create_season_distribution:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("copy_version") && bool.TryParse(request.QueryStringParameters["copy_version"], out bool copyVersion))
                                    {
                                        if (request.QueryStringParameters.ContainsKey("platform_id") && int.TryParse(request.QueryStringParameters["platform_id"], out int platformId)
                                            && request.QueryStringParameters.ContainsKey("distributor_guid") && Guid.TryParse(request.QueryStringParameters["distributor_guid"], out Guid distributorGuid)
                                            && request.QueryStringParameters.ContainsKey("series_guid") && Guid.TryParse(request.QueryStringParameters["series_guid"], out Guid seriesGuid)
                                            && request.QueryStringParameters.ContainsKey("season_num") && int.TryParse(request.QueryStringParameters["season_num"], out int seasonNum)
                                            && request.QueryStringParameters.ContainsKey("order_id"))
                                        {
                                            var languageIds = new List<int>();

                                            if (request.QueryStringParameters.ContainsKey("language_ids") && !string.IsNullOrWhiteSpace(request.QueryStringParameters["language_ids"]))
                                            {
                                                languageIds = getLanguageIds(request.QueryStringParameters["language_ids"]);
                                            }

                                            var techNotes = string.Empty;

                                            if (request.QueryStringParameters.ContainsKey("tech_notes") && !string.IsNullOrWhiteSpace(request.QueryStringParameters["tech_notes"]))
                                            {
                                                techNotes = request.QueryStringParameters["tech_notes"];
                                            }

                                            var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                                            var version = reqSerializer.Deserialize<string[]>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));

                                            if (!dataContext.TryCreateSeasonDistribution(copyVersion, version, platformId, distributorGuid, seriesGuid, seasonNum, request.QueryStringParameters["order_id"], languageIds, techNotes, Admin.GetUserName(request.RequestContext), out List<string> idRange, out Exception exception))
                                            {
                                                response = new DataObjectCreatorResponse(exception);
                                            }
                                            else
                                            {
                                                response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(idRange));
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.create_episode_distribution_and_version:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                                    sserr.Common.DataObject distribution = null;

                                    try
                                    {
                                        distribution = reqSerializer.Deserialize<sserr.Common.DataObject>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));
                                    }
                                    catch (Exception ex)
                                    {
                                        response = new DataObjectCreatorResponse(ex);
                                        break;
                                    }

                                    if (distribution != null)
                                    {
                                        if (request.QueryStringParameters.ContainsKey("copy_version") && bool.TryParse(request.QueryStringParameters["copy_version"], out bool copyVersion))
                                        {
                                            List<int> languageIds = null;

                                            if (copyVersion && request.QueryStringParameters.ContainsKey("language_ids") && !string.IsNullOrWhiteSpace(request.QueryStringParameters["language_ids"]))
                                            {
                                                languageIds = getLanguageIds(request.QueryStringParameters["language_ids"]);
                                            }

                                            var versionId = new Nullable<Guid>();

                                            if (request.QueryStringParameters.ContainsKey("version_id") && Guid.TryParse(request.QueryStringParameters["version_id"], out Guid versionGuid))
                                            {
                                                versionId = versionGuid;
                                            }

                                            if (request.QueryStringParameters.ContainsKey("id") && Guid.TryParse(request.QueryStringParameters["id"], out Guid episodeId))
                                            {
                                                if (!dataContext.TryCreateEpisodeDistributionAndVersion(episodeId, versionId, copyVersion, languageIds, distribution, Admin.GetUserName(request.RequestContext), out string identity, out string samId, out Guid distroId, out Exception exception))
                                                {
                                                    response = new DataObjectCreatorResponse(exception);
                                                }
                                                else
                                                {
                                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(distroId, identity, samId));
                                                }
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.create_collection_and_version_for_new_episode_distribution:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("distribution_type") && int.TryParse(request.QueryStringParameters["distribution_type"], out int distributionType)
                                        && request.QueryStringParameters.ContainsKey("platform_id") && int.TryParse(request.QueryStringParameters["platform_id"], out int platformId)
                                        && request.QueryStringParameters.ContainsKey("distributor_guid") && Guid.TryParse(request.QueryStringParameters["distributor_guid"], out Guid distributorGuid)
                                        && request.QueryStringParameters.ContainsKey("series_guid") && Guid.TryParse(request.QueryStringParameters["series_guid"], out Guid seriesGuid)
                                        && request.QueryStringParameters.ContainsKey("season_num") && int.TryParse(request.QueryStringParameters["season_num"], out int seasonNum)
                                        && request.QueryStringParameters.ContainsKey("order_id"))
                                    {
                                        var languageIds = new List<int>();

                                        if (request.QueryStringParameters.ContainsKey("language_ids") && !string.IsNullOrWhiteSpace(request.QueryStringParameters["language_ids"]))
                                        {
                                            languageIds = getLanguageIds(request.QueryStringParameters["language_ids"]);
                                        }

                                        Guid? versionId = null;

                                        if (request.QueryStringParameters.ContainsKey("version_id") && Guid.TryParse(request.QueryStringParameters["version_id"], out Guid g))
                                        {
                                            versionId = g;
                                        }

                                        if (!dataContext.TryCreateCollectionAndVersionForNewEpisodeDistribution(distributionType, platformId, distributorGuid, seriesGuid, seasonNum, versionId, request.QueryStringParameters["order_id"], languageIds, Admin.GetUserName(request.RequestContext), out string distroIdentity, out Guid distroGuid, out Exception exception))
                                        {
                                            response = new DataObjectCreatorResponse(exception);
                                        }
                                        else
                                        {
                                            response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, distroIdentity, distroGuid.ToString()));
                                        }
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.create_asset_distribution:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("distribution_type") && int.TryParse(request.QueryStringParameters["distribution_type"], out int distributionType)
                                       && request.QueryStringParameters.ContainsKey("platform_id") && int.TryParse(request.QueryStringParameters["platform_id"], out int platformId)
                                       && request.QueryStringParameters.ContainsKey("distributor_guid") && Guid.TryParse(request.QueryStringParameters["distributor_guid"], out Guid distributorGuid)
                                       && request.QueryStringParameters.ContainsKey("order_id") && request.QueryStringParameters.ContainsKey("package_title"))
                                    {
                                        var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();

                                        sserr.Common.AssetPackageAssets assetPackageAssets = null;

                                        assetPackageAssets = reqSerializer.Deserialize<sserr.Common.AssetPackageAssets>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));


                                        if (!dataContext.TryCreateAssetDistribution(distributionType, platformId, distributorGuid, request.QueryStringParameters["order_id"], request.QueryStringParameters["package_title"], Admin.GetUserName(request.RequestContext), assetPackageAssets, out string distroIdentity, out Guid distroGuid, out Exception exception))
                                        {
                                            response = new DataObjectCreatorResponse(exception);
                                        }
                                        else
                                        {
                                            response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, distroIdentity, distroGuid.ToString()));
                                        }
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.add_assets_to_distribution:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("distribution_guid") && Guid.TryParse(request.QueryStringParameters["distribution_guid"], out Guid distributionGuid))
                                    {
                                        var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                                        var assetPackageAssets = reqSerializer.Deserialize<sserr.Common.AssetPackageAssets>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));

                                        if (!dataContext.TryAddAssetsToDistribution(distributionGuid, Admin.GetUserName(request.RequestContext), assetPackageAssets, out Exception exception))
                                        {
                                            response = new DataObjectCreatorResponse(exception);
                                        }
                                        else
                                        {
                                            response = new DataObjectCreatorResponse();
                                        }
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.calculate_splits:
                            {
                                if (request.QueryStringParameters.ContainsKey("audio_guid") && Guid.TryParse(request.QueryStringParameters["audio_guid"], out Guid audioGuid))
                                {
                                    var splits = dataContext.CalculateSplits(audioGuid);
                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(splits));
                                }
                                break;
                            }
                        case DataObjectCreatorAction.bulk_upload_template:
                            {
                                // Downloads the blank asset spreadsheet, with dropdowns built from
                                // the vocabularies as they stand right now.
                                if (request.QueryStringParameters.ContainsKey("kind")
                                    && Enum.TryParse(request.QueryStringParameters["kind"], true, out sserr.Common.BulkUploadKind templateKind)
                                    && Enum.IsDefined(typeof(sserr.Common.BulkUploadKind), templateKind))
                                {
                                    if (!dataContext.TryGenerateBulkUploadTemplate(templateKind, out byte[] templateBytes, out string templateContentType, out string templateFileName, out Exception templateException))
                                    {
                                        response = new DataObjectCreatorResponse(templateException);
                                    }
                                    else
                                    {
                                        response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(templateBytes, templateContentType));
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(new ArgumentException("A valid 'kind' (Segment or Collection) is required."));
                                }

                                break;
                            }
                        case DataObjectCreatorAction.bulk_upload:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("kind")
                                        && Enum.TryParse(request.QueryStringParameters["kind"], true, out sserr.Common.BulkUploadKind uploadKind)
                                        && Enum.IsDefined(typeof(sserr.Common.BulkUploadKind), uploadKind))
                                    {
                                        byte[] workbookBytes;

                                        try
                                        {
                                            // The workbook arrives base64 encoded, the same way store_asset takes binary.
                                            workbookBytes = Convert.FromBase64String(request.Body ?? string.Empty);
                                        }
                                        catch (Exception ex)
                                        {
                                            response = new DataObjectCreatorResponse(ex);
                                            break;
                                        }

                                        if (workbookBytes.Length == 0)
                                        {
                                            response = new DataObjectCreatorResponse(new ArgumentException("No spreadsheet was uploaded."));
                                            break;
                                        }

                                        if (!dataContext.TryBulkUpload(uploadKind, workbookBytes, Admin.GetUserName(request.RequestContext), out sserr.Common.BulkUploadResult uploadResult, out Exception uploadException))
                                        {
                                            response = new DataObjectCreatorResponse(uploadException);
                                        }
                                        else
                                        {
                                            // A rejected file is a normal outcome, not a server error:
                                            // the row-by-row report comes back with a 200 so the client
                                            // can show the user exactly what to fix.
                                            response = new DataObjectCreatorResponse(uploadResult);
                                        }
                                    }
                                    else
                                    {
                                        response = new DataObjectCreatorResponse(new ArgumentException("A valid 'kind' (Segment or Collection) is required."));
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.find_versions:
                            {
                                string version_sam_id = null;
                                string episodeTitle = null;
                                string episodeNumber = null;

                                if (request.QueryStringParameters.ContainsKey("version_sam_id"))
                                {
                                    version_sam_id = request.QueryStringParameters["version_sam_id"];
                                }

                                if (request.QueryStringParameters.ContainsKey("episode_title"))
                                {
                                    episodeTitle = request.QueryStringParameters["episode_title"];
                                }

                                if (request.QueryStringParameters.ContainsKey("episode_number"))
                                {
                                    episodeNumber = request.QueryStringParameters["episode_number"];
                                }

                                string series = null;
                                if (request.QueryStringParameters.ContainsKey("series"))
                                {
                                    series = request.QueryStringParameters["series"];
                                }

                                Nullable<int> season = null;
                                if (request.QueryStringParameters.ContainsKey("season") && Int32.TryParse(request.QueryStringParameters["season"], out int s))
                                {
                                    season = s;
                                }

                                if (!string.IsNullOrWhiteSpace(version_sam_id) ||
                                   !string.IsNullOrWhiteSpace(episodeTitle) ||
                                   !string.IsNullOrWhiteSpace(episodeNumber))
                                {

                                    var dataRows = dataContext.FindVersions(version_sam_id, episodeTitle, episodeNumber, series, season);
                                    var dataHeader = new List<string>() { "Version SAM Id", "guid", "Collection Title", ".Collection Number", "Series", "Locked", "Platform" };

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, dataHeader, dataRows));

                                }
                                break;
                            }
                        case DataObjectCreatorAction.find_season_versions:
                            {
                                if (request.QueryStringParameters.ContainsKey("series") && request.QueryStringParameters.ContainsKey("season")
                                    && int.TryParse(request.QueryStringParameters["season"], out int season))
                                {
                                    var dataRows = dataContext.FindSeasonVersions(request.QueryStringParameters["series"], season);
                                    var dataHeader = new List<string>() { "Platform Id", "Platform", "Distributor Guid", "Distributor" };

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, dataHeader, dataRows));

                                }
                                break;
                            }
                        case DataObjectCreatorAction.add_audio_to_segment:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("segment") && Guid.TryParse(request.QueryStringParameters["segment"], out Guid segment))
                                    {
                                        var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                                        var audio = reqSerializer.Deserialize<List<Guid>>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));

                                        if (!dataContext.TryAddAudioToSegment(segment, audio, Admin.GetUserName(request.RequestContext), sserr.Common.Admin.IsAdmin(request.RequestContext), out Exception exception))
                                        {
                                            response = new DataObjectCreatorResponse(exception);
                                        }
                                        else
                                        {
                                            response = new DataObjectCreatorResponse();
                                        }
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.upsert_segment_roles:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    try
                                    {
                                        var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                                        var payload = reqSerializer.Deserialize<sserr.Common.SegmentRolesUpsert>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));

                                        var payloadCollections = payload?.collections != null && payload.collections.Count > 0
                                            ? payload.collections
                                            : payload?.collection != null ? new List<sserr.Common.Collection> { payload.collection } : null;

                                        if (payload != null && payloadCollections != null && payload.roles != null)
                                        {
                                            if (!dataContext.TryUpsertSegmentRoles(request.RequestContext, payloadCollections, payload.roles, payload.segment, Admin.GetUserName(request.RequestContext), out Exception exception))
                                            {
                                                response = new DataObjectCreatorResponse(exception);
                                            }
                                            else
                                            {
                                                response = new DataObjectCreatorResponse();
                                            }
                                        }
                                    }
                                    catch (UnauthorizedException uex)
                                    {
                                        response = DataObjectCreatorResponse.Forbidden(uex.Message);
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.upsert_asset_copy:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    try
                                    {
                                        var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                                        var payload = reqSerializer.Deserialize<sserr.Common.AssetCopyUpsert>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));

                                        if (payload != null && payload.parent != null)
                                        {
                                            var copiedCollections = payload.collections ?? new List<sserr.Common.Collection>();
                                            var copiedDataObjects = payload.dataObjects ?? new List<sserr.Common.DataObject>();

                                            if (!dataContext.TryUpsertAssetCopy(request.RequestContext, copiedCollections, copiedDataObjects, payload.parent, Admin.GetUserName(request.RequestContext), out sserr.Common.DataObject copiedParent, out Exception copyException))
                                            {
                                                response = new DataObjectCreatorResponse(copyException);
                                            }
                                            else
                                            {
                                                var copiedIdentity = copiedParent.fields.FirstOrDefault(f =>
                                                    new FieldControlType[] {
                                                        FieldControlType.identity,
                                                        FieldControlType.segmentidentity,
                                                        FieldControlType.episodeidentity,
                                                        FieldControlType.seriesidentity
                                                    }.Contains(f.FieldType.controlType));

                                                if (copiedIdentity != null)
                                                {
                                                    var copiedComposite = copiedParent.fields.FirstOrDefault(f => f.FieldType.controlType == FieldControlType.compositeidentity);

                                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, copiedIdentity.value, copiedComposite != null ? copiedComposite.value : null));
                                                }
                                                else
                                                {
                                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, new DataObject[] { }));
                                                }
                                            }
                                        }
                                        else
                                        {
                                            response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.BadRequest);
                                        }
                                    }
                                    catch (UnauthorizedException uex)
                                    {
                                        response = DataObjectCreatorResponse.Forbidden(uex.Message);
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.add_videos_to_episode:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("episode") && Guid.TryParse(request.QueryStringParameters["episode"], out Guid version))
                                    {
                                        var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                                        var videos = reqSerializer.Deserialize<List<Guid>>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));

                                        if (!dataContext.TryAddVideosToEpisode(version, Admin.GetUserName(request.RequestContext), videos, sserr.Common.Admin.IsAdmin(request.RequestContext), out Exception exception))
                                        {
                                            response = new DataObjectCreatorResponse(exception);
                                        }
                                        else
                                        {
                                            response = new DataObjectCreatorResponse();
                                        }
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.add_videos_to_version:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("version") && Guid.TryParse(request.QueryStringParameters["version"], out Guid version))
                                    {
                                        var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                                        var videos = reqSerializer.Deserialize<List<Guid>>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));

                                        if (!dataContext.TryAddVideosToVersion(version, Admin.GetUserName(request.RequestContext), videos, out Exception exception))
                                        {
                                            response = new DataObjectCreatorResponse(exception);
                                        }
                                        else
                                        {
                                            response = new DataObjectCreatorResponse();
                                        }
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.upsert_fields_for_data_objects:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("fu"))
                                    {
                                        var fieldUpdates = new List<Tuple<Guid, string, Guid?>>();
                                        var decode = System.Net.WebUtility.UrlDecode(request.QueryStringParameters["fu"]);
                                        var splits = decode.Split("\0", StringSplitOptions.RemoveEmptyEntries);

                                        foreach (var str in splits)
                                        {
                                            var strs = str.Split('|');

                                            if (strs.Length == 2)
                                            {
                                                fieldUpdates.Add(new Tuple<Guid, string, Guid?>(new Guid(strs[0]), strs[1], null));
                                            }

                                            if (strs.Length == 3)
                                            {
                                                fieldUpdates.Add(new Tuple<Guid, string, Guid?>(new Guid(strs[0]), strs[1], new Guid(strs[2])));
                                            }
                                        }

                                        var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                                        var dataObjectIds = reqSerializer.Deserialize<List<Guid>>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));

                                        var updatedGuids = dataContext.TryUpsertFieldsForDataObjects(fieldUpdates, dataObjectIds, Admin.GetUserName(request.RequestContext), out Exception exception);

                                        if (exception != null)
                                        {
                                            response = new DataObjectCreatorResponse(exception);
                                        }
                                        else
                                        {
                                            response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(updatedGuids));
                                        }
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.set_default_splits_for_audios:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                                    var audio = reqSerializer.Deserialize<List<Guid>>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));

                                    if (dataContext.TrySetDefaultSplitsForAudios(audio, sserr.Common.Admin.IsAdmin(request.RequestContext), Admin.GetUserName(request.RequestContext), out Exception exception))
                                    {
                                        response = new DataObjectCreatorResponse();
                                    }
                                    else
                                    {
                                        response = new DataObjectCreatorResponse(exception);
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.insert_contributor:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("audio_guid") && Guid.TryParse(request.QueryStringParameters["audio_guid"], out Guid id))
                                    {
                                        var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                                        sserr.Common.DataObject contributor = null;

                                        try
                                        {
                                            contributor = reqSerializer.Deserialize<sserr.Common.DataObject>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));
                                        }
                                        catch (Exception ex)
                                        {
                                            response = new DataObjectCreatorResponse(ex);
                                            break;
                                        }

                                        if (contributor != null)
                                        {
                                            var audioDetails = dataContext.TryInsertContributor(id, contributor, sserr.Common.Admin.IsAdmin(request.RequestContext), Admin.GetUserName(request.RequestContext), out int sortId, out Exception ex);

                                            if (ex != null)
                                            {
                                                response = new DataObjectCreatorResponse(ex);
                                            }
                                            else
                                            {
                                                response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(audioDetails.ContributorsCollectionId.Value, audioDetails.SplitsCollectionId.Value, sortId));
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.upsert_splits:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("audio_guid") && Guid.TryParse(request.QueryStringParameters["audio_guid"], out Guid audioGuid))
                                    {
                                        if (request.QueryStringParameters.ContainsKey("use_formula") && bool.TryParse(request.QueryStringParameters["use_formula"], out bool useFormula))
                                        {
                                            var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                                            sserr.Common.Collection collection = null;

                                            try
                                            {
                                                collection = reqSerializer.Deserialize<sserr.Common.Collection>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));
                                            }
                                            catch (Exception ex)
                                            {
                                                response = new DataObjectCreatorResponse(ex);
                                                break;
                                            }

                                            if (collection != null)
                                            {
                                                if (dataContext.TryUpsertSplits(audioGuid, useFormula, collection, Admin.GetUserName(request.RequestContext), out Exception ex))
                                                {
                                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, new DataObject[] { }));
                                                }
                                                else
                                                {
                                                    response = new DataObjectCreatorResponse(ex);
                                                }
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.import_contributors:
                            {
                                if (sserr.Common.Admin.HasCrudAccess(request.RequestContext))
                                {
                                    if (request.QueryStringParameters.ContainsKey("import_from_audio_guid") && Guid.TryParse(request.QueryStringParameters["import_from_audio_guid"], out Guid importFromAudioGuid))
                                    {
                                        if (request.QueryStringParameters.ContainsKey("import_to_audio_guid") && Guid.TryParse(request.QueryStringParameters["import_to_audio_guid"], out Guid importToAudioGuid))
                                        {
                                            var audioDetails = dataContext.TryImportContributors(importFromAudioGuid, importToAudioGuid, Admin.GetUserName(request.RequestContext), out Exception ex);

                                            if (ex != null)
                                            {
                                                response = new DataObjectCreatorResponse(ex);
                                            }
                                            else
                                            {
                                                response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(audioDetails.ContributorsCollectionId.Value, audioDetails.SplitsCollectionId.Value, -1, audioDetails.UseDefaultSplitsFormula));
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    response = new DataObjectCreatorResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.create_report_uri:
                            {
                                var baseUrl = string.Format(Config.Reports.Url, Config.Reports.User, Config.Reports.Pass, Config.Reports.WID);

                                bool excel = false;
                                if (request.QueryStringParameters.ContainsKey("report_type") && Int32.TryParse(request.QueryStringParameters["report_type"], out int reportType))
                                {
                                    if (request.QueryStringParameters.ContainsKey("excel") && Boolean.TryParse(request.QueryStringParameters["excel"], out bool e))
                                    {
                                        excel = e;
                                    }

                                    response = createReportUri(request, reportType, baseUrl, excel);
                                }

                                break;
                            }
                        case DataObjectCreatorAction.series_paycodes:
                            {
                                Guid s;
                                if (request.QueryStringParameters.ContainsKey("s") && Guid.TryParse(request.QueryStringParameters["s"], out s))
                                {
                                    var dataRows = dataContext.GetSeriesPaycodes(s);
                                    var dataHeader = new List<string>() { "Rate Category", "Function", "Paycode" };

                                    response = new DataObjectCreatorResponse(new DataObjectCreatorResponseBody(sserr.Common.Collection.PublicSilo, dataHeader, dataRows));
                                }
                                break;
                            }
                    }

                    if (response != null)
                    {
                        if (Config.IsInDevMode())
                        {
                            return response;
                        }

                        return DataObjectCreatorResponse.GzipResponse(response);
                    }

                    throw new NotImplementedException();
                }
            }
            catch (Exception ex)
            {
                LambdaLogger.Log("Exception Message: " + ex.Message);
                LambdaLogger.Log("Exception StackTrace: " + ex.StackTrace);
                return new DataObjectCreatorResponse(ex);
            }
            finally
            {
                LambdaLogger.Log("Exit Execute");
            }
        }

        public static Guid CreateMD5(byte[] inputBytes)
        {
            using (System.Security.Cryptography.MD5 md5 = System.Security.Cryptography.MD5.Create())
            {
                byte[] hashBytes = md5.ComputeHash(inputBytes);

                return new Guid(hashBytes);
            }
        }

        private Field copyFieldWithNewValue(Field field, string value)
        {
            return new Field()
            {
                id = Guid.NewGuid(),
                value = value,
                FieldType = new FieldType()
                {
                    controlType = field.FieldType.controlType,
                    disabled = field.FieldType.disabled,
                    hidden = field.FieldType.hidden,
                    id = field.FieldType.id,
                    key = field.FieldType.key,
                    label = field.FieldType.label,
                    type = field.FieldType.type,
                    required = field.FieldType.required
                }
            };
        }

        private Field getField(Guid fieldTypeId, string key, string label, FieldControlType controlType, FieldTextBoxType fieldTextBoxType, string value = null, HiddenStatus hidden = HiddenStatus.NotHidden)
        {
            return new Field()
            {
                id = Guid.NewGuid(),
                value = value,
                FieldType = new FieldType()
                {
                    controlType = controlType,
                    disabled = DisabledStatus.NotDisabled,
                    hidden = HiddenStatus.NotHidden,
                    id = fieldTypeId,
                    key = key,
                    label = label,
                    type = fieldTextBoxType,
                    required = RequiredStatus.NotRequired
                }
            };
        }

        private List<Guid> getGuids(string ids)
        {
            var guids = new List<Guid>();
            var splits = ids.Split(',');

            foreach (var split in splits)
            {
                if (Guid.TryParse(split, out Guid id))
                {
                    guids.Add(id);
                }
                else
                {
                    throw new Exception("Invalid guid");
                }
            }

            return guids;
        }

        private List<int> getLanguageIds(string ids)
        {
            var languageIds = new List<int>();
            var splits = ids.Split(',');

            foreach (var split in splits)
            {
                if (int.TryParse(split, out int languageId))
                {
                    languageIds.Add(languageId);
                }
                else
                {
                    throw new Exception("Invalid language id");
                }
            }

            return languageIds;
        }

        private DataObjectCreatorResponse createReportUri(APIGatewayProxyRequest request, int reportType, string url, bool excel = false)
        {
            var uriBuilder = new UriBuilder(url);
            var query = System.Web.HttpUtility.ParseQueryString(uriBuilder.Query);

            if (excel)
            {
                query["EXPORT_FMT"] = "U2FXLS:4";
            }

            var response = new DataObjectCreatorResponse(new Exception("Report Uri not found"));

            switch (reportType)
            {
                case 1: // GUIDANCE
                    {
                        if (request.QueryStringParameters.ContainsKey("ids"))
                        {
                            var samIds = request.QueryStringParameters["ids"].Split('|');

                            query["id"] = Config.Reports.GuidanceReportId;
                            query["promptex-SegmentId"] = string.Join(' ', samIds);

                            uriBuilder.Query = query.ToString().Replace("(", "%28").Replace(")", "%29");
                            response = new DataObjectCreatorResponse(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(uriBuilder.ToString())));
                        }

                        break;
                    }
                case 2:  // MUSIC CUE BY SEGMENT
                    {
                        if (request.QueryStringParameters.ContainsKey("ids"))
                        {
                            var samIds = request.QueryStringParameters["ids"].Split('|');

                            query["id"] = Config.Reports.MusicCueSheetBySegmentId;
                            query["promptex-SAMID"] = string.Join(' ', samIds);

                            uriBuilder.Query = query.ToString().Replace("(", "%28").Replace(")", "%29");
                            response = new DataObjectCreatorResponse(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(uriBuilder.ToString())));
                        }

                        break;
                    }
                case 3: // RUNDOWN
                    {
                        if (request.QueryStringParameters.ContainsKey("series") && request.QueryStringParameters.ContainsKey("season") && request.QueryStringParameters.ContainsKey("production_type") && request.QueryStringParameters.ContainsKey("ids"))
                        {
                            var series = request.QueryStringParameters["series"];
                            var season = request.QueryStringParameters["season"]; ;
                            var productionType = request.QueryStringParameters["production_type"]; ;
                            var episodeIds = request.QueryStringParameters["ids"].Split('|');

                            query["id"] = Config.Reports.RundownReportId;
                            query["promptex-series"] = series;
                            query["promptex-season"] = season;
                            query["promptex-ProductionType"] = productionType;
                            query["promptex-ShowNumber"] = string.Join(' ', episodeIds);


                            //wid=34476b7bfa567aa1
                            //id=3600739
                            //promptex-series=%22AHLAN+SIMSIM%22
                            //promptex-ProductionType=%22CO-PRODUCTIONS%22
                            //promptex-ShowNumber=0004
                            //prompt-season=1

                            //wid=34476b7bfa567aa1
                            //id=3600739
                            //promptex-series=%22AHLAN+SIMSIM%22
                            //promptex-ProductionType=%22CO-PRODUCTIONS%22
                            //promptex-ShowNumber=0004

                            uriBuilder.Query = query.ToString().Replace("(", "%28").Replace(")", "%29");
                            response = new DataObjectCreatorResponse(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(uriBuilder.ToString())));
                        }

                        break;
                    }
                case 4: // MUSIC CUE NO MUSICIANS BY SEGMENT
                    {
                        if (request.QueryStringParameters.ContainsKey("ids"))
                        {
                            var samIds = request.QueryStringParameters["ids"].Split('|');

                            query["id"] = Config.Reports.MusicCueSheetBySegmentNoMusicianId;
                            query["promptex-SAMID"] = string.Join(' ', samIds);

                            uriBuilder.Query = query.ToString().Replace("(", "%28").Replace(")", "%29");
                            response = new DataObjectCreatorResponse(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(uriBuilder.ToString())));
                        }

                        break;
                    }
                case 5: // MUSIC CUE EPISODE
                    {
                        if (request.QueryStringParameters.ContainsKey("series") && request.QueryStringParameters.ContainsKey("season") && request.QueryStringParameters.ContainsKey("production_type") && request.QueryStringParameters.ContainsKey("ids"))
                        {
                            var series = request.QueryStringParameters["series"];
                            var season = request.QueryStringParameters["season"]; ;
                            var productionType = request.QueryStringParameters["production_type"]; ;
                            var episodeIds = request.QueryStringParameters["ids"].Split('|');

                            query["id"] = Config.Reports.MusicCueSheetByEpisodeNoMusicianId;
                            query["promptex-SeriesName"] = series;
                            query["promptex-season"] = season;
                            query["promptex-ProductionType"] = productionType;
                            query["promptex-shownumber"] = string.Join(' ', episodeIds);

                            uriBuilder.Query = query.ToString().Replace("(", "%28").Replace(")", "%29");
                            response = new DataObjectCreatorResponse(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(uriBuilder.ToString())));
                        }

                        break;
                    }
                case 6: // MUSIC CUE EPISODE WITH MUSICIANS
                    {
                        if (request.QueryStringParameters.ContainsKey("series") && request.QueryStringParameters.ContainsKey("season") && request.QueryStringParameters.ContainsKey("production_type") && request.QueryStringParameters.ContainsKey("ids"))
                        {
                            var series = request.QueryStringParameters["series"];
                            var season = request.QueryStringParameters["season"]; ;
                            var productionType = request.QueryStringParameters["production_type"]; ;
                            var episodeIds = request.QueryStringParameters["ids"].Split('|');

                            query["id"] = Config.Reports.MusicCueSheetByEpisodeId;
                            query["promptex-SeriesName"] = series;
                            query["promptex-season"] = season;
                            query["promptex-ProductionType"] = productionType;
                            query["promptex-shownumber"] = string.Join(' ', episodeIds);

                            uriBuilder.Query = query.ToString().Replace("(", "%28").Replace(")", "%29");
                            response = new DataObjectCreatorResponse(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(uriBuilder.ToString())));
                        }

                        break;
                    }
            }

            return response;
        }
    }
}
