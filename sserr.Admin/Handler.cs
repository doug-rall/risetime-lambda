using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using sserr.Common;
using System.Diagnostics;
using System;
using System.Linq;

namespace sserr.Admin
{

    public enum AdminAction
    {
        ping = 9999,
        selftest = 9998,
        ismember = 0,
        get_groups = 1,
        add_to_group = 2,
        remove_from_group = 3,
        get_user = 4,
        initialize = 5,
        get_users = 6,
        update_user = 7,
        create_user = 8,
        delete_user = 9,
        get_kvps_list = 20,
        get_kvps = 21,
        upsert_kvp = 22,
        get_all_characters = 23,
        upsert_character = 24,
        get_archived_kvp = 25,
        get_publishers = 26,
        upsert_publisher = 27,
        get_functions = 28,
        upsert_function = 29,
        delete_kvp = 30,
        get_rates = 31,
        upsert_rate = 32,
        get_performance_classes = 33,
        upsert_performance_class = 34,


        get_participant_controls = 666,
        upsert_participant_controls = 667
    }

    public class Handler
    {
        // Request-level logging (see AppLog). The real work is in ExecuteCore.
        public AdminResponse Execute(APIGatewayProxyRequest request, ILambdaContext context)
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

                if (!AppLog.IsWarmer(action) && AppLog.IsEnabled("admin", AppLogLevel.Info))
                {
                    AppLog.Info("admin", "request", new { action, query = AppLog.SafeQuery(request?.QueryStringParameters, 300), status = response?.statusCode, ms = timer.ElapsedMilliseconds });
                }

                return response;
            }
            catch (Exception ex)
            {
                if (!AppLog.IsWarmer(action))
                {
                    AppLog.Error("admin", "failed", new { action, query = AppLog.SafeQuery(request?.QueryStringParameters, 300), error = ex.Message, detail = ex.ToString(), ms = timer.ElapsedMilliseconds });
                }

                throw;
            }
        }

        private AdminResponse ExecuteCore(APIGatewayProxyRequest request, ILambdaContext context)
        {
            LambdaLogger.Log("Enter Execute");

            AdminResponse response = null;

            try
            {
                using (var dataContext = new DataContext())
                {
                    LambdaLogger.Log("Data Context Created");

                    dataContext.EnsureDbSetup();

                    LambdaLogger.Log("DbSetup Ensured");

                    var action = (AdminAction)Enum.Parse(typeof(AdminAction), request.QueryStringParameters["a"]);

                    LambdaLogger.Log("Action=" + action);

                    switch (action)
                    {
                        case AdminAction.ping:
                            {
                                LambdaLogger.Log("PONG!");
                                response = new AdminResponse(action, "PONG!");

                                break;
                            }
                        case AdminAction.selftest:
                            {
                                LambdaLogger.Log("Start Self Test.");



                                LambdaLogger.Log("End Self Test.");
                                response = new AdminResponse(action, "OK!");

                                break;
                            }
                        case AdminAction.ismember:
                            {
                                var grpName = request.QueryStringParameters["grp"];

                                var authorized = sserr.Common.Admin.IsGroupMember(grpName, request.RequestContext);

                                var email = request.RequestContext.Authorizer.Claims[sserr.Common.Admin.CognitoEmailClaim];
                                var username = request.RequestContext.Authorizer.Claims[sserr.Common.Admin.CognitoUsernameClaim];

                                response = new AdminResponse(email, username, grpName, authorized);

                                break;
                            }
                        case AdminAction.get_groups:
                            {
                                var authorized = sserr.Common.Admin.IsAdmin(request.RequestContext);

                                if (authorized)
                                {
                                    var groups = sserr.Common.Admin.GetGroups();

                                    response = new AdminResponse(groups);

                                    break;
                                }

                                response = new AdminResponse(System.Net.HttpStatusCode.Unauthorized);

                                break;
                            }
                        case AdminAction.add_to_group:
                            {
                                var authorized = sserr.Common.Admin.IsAdmin(request.RequestContext);

                                if (authorized)
                                {
                                    var id = request.QueryStringParameters["id"];
                                    var groupName = request.QueryStringParameters["group"];
                                    var series = !string.IsNullOrWhiteSpace(request.QueryStringParameters["series"]) ? request.QueryStringParameters["series"].Split(",", StringSplitOptions.RemoveEmptyEntries).Select(s => Convert.ToInt32(s)).ToArray() : null;
                                    var user = sserr.Common.Admin.AddUserToGroup(id, groupName, dataContext, series);

                                    response = new AdminResponse(user);

                                    break;
                                }

                                response = new AdminResponse(System.Net.HttpStatusCode.Unauthorized);

                                break;
                            }
                        case AdminAction.remove_from_group:
                            {
                                var authorized = sserr.Common.Admin.IsAdmin(request.RequestContext);

                                if (authorized)
                                {
                                    var id = request.QueryStringParameters["id"];
                                    var groupName = request.QueryStringParameters["group"];
                                    var series = !string.IsNullOrWhiteSpace(request.QueryStringParameters["series"]) ? request.QueryStringParameters["series"].Split(",", StringSplitOptions.RemoveEmptyEntries).Select(s => Convert.ToInt32(s)).ToArray() : null;
                                    var user = sserr.Common.Admin.RemoveUserFromGroup(id, groupName, dataContext, series);

                                    response = new AdminResponse(user);

                                    break;
                                }

                                response = new AdminResponse(System.Net.HttpStatusCode.Unauthorized);

                                break;
                            }
                        case AdminAction.get_user:
                            {
                                var authorized = sserr.Common.Admin.IsAdmin(request.RequestContext);

                                if (authorized)
                                {
                                    var id = request.QueryStringParameters["id"];
                                    var user = sserr.Common.Admin.GetUser(id, dataContext);

                                    response = new AdminResponse(user);

                                    break;
                                }

                                response = new AdminResponse(System.Net.HttpStatusCode.Unauthorized);

                                break;
                            }
                        case AdminAction.initialize:
                            {
                                var user = sserr.Common.Admin.GetUser(sserr.Common.Admin.GetUserId(request.RequestContext), dataContext);
                                
                                dataContext.TrackLastLogin(user.email);

                                response = new AdminResponse(
                                        user.email,
                                        user.groups,
                                        Config.AdminConfig.CognitoClientId,
                                        Config.AdminConfig.CognitoUserPoold,
                                        Config.AdminConfig.CognitoIdentityPoold
                                    );

                                break;
                            }
                        case AdminAction.get_users:
                            {
                                LambdaLogger.Log("get_users");
                                LambdaLogger.Log($"Config.AdminConfig.CognitoUserPoold {Config.AdminConfig.CognitoUserPoold}");

                                var authorized = sserr.Common.Admin.IsAdmin(request.RequestContext);

                                if (authorized)
                                {
                                    var users = sserr.Common.Admin.GetUsers(dataContext);

                                    response = new AdminResponse(users);

                                    break;
                                }

                                response = new AdminResponse(System.Net.HttpStatusCode.Unauthorized);

                                break;
                            }
                        case AdminAction.update_user:
                            {
                                if (Boolean.TryParse(request.QueryStringParameters["enabled"], out bool enabled))
                                {
                                    var authorized = sserr.Common.Admin.IsAdmin(request.RequestContext);

                                    if (authorized)
                                    {
                                        var id = request.QueryStringParameters["id"];
                                        var remove = request.QueryStringParameters["remove"];
                                        var add = request.QueryStringParameters["add"];
                                        var name = request.QueryStringParameters["name"];
                                        var series = !string.IsNullOrWhiteSpace(request.QueryStringParameters["series"]) ? request.QueryStringParameters["series"].Split(",", StringSplitOptions.RemoveEmptyEntries).Select(s => Convert.ToInt32(s)).ToArray() : new int[] { };

                                        var groupsToRemove = !string.IsNullOrWhiteSpace(remove) ? remove.Split(",", StringSplitOptions.RemoveEmptyEntries) : new string[] { };
                                        var groupsToAdd = !string.IsNullOrWhiteSpace(add) ? add.Split(",", StringSplitOptions.RemoveEmptyEntries) : new string[] { };

                                        var updatedUser = sserr.Common.Admin.UpdateUser(id, name, groupsToRemove, groupsToAdd, series, enabled, dataContext);

                                        response = new AdminResponse(updatedUser);

                                        break;
                                    }

                                    response = new AdminResponse(System.Net.HttpStatusCode.Unauthorized);
                                }

                                break;
                            }
                        case AdminAction.create_user:
                            {
                                var authorized = sserr.Common.Admin.IsAdmin(request.RequestContext);

                                if (authorized)
                                {
                                    var email = request.QueryStringParameters["email"];
                                    var name = request.QueryStringParameters["name"];
                                    var groups = request.QueryStringParameters["groups"];
                                    var series = !string.IsNullOrWhiteSpace(request.QueryStringParameters["series"]) ? request.QueryStringParameters["series"].Split(",", StringSplitOptions.RemoveEmptyEntries).Select(s => Convert.ToInt32(s)).ToArray() : new int[] { };

                                    var groupsToAdd = !string.IsNullOrWhiteSpace(groups) ? groups.Split(",", StringSplitOptions.RemoveEmptyEntries) : new string[] { };

                                    var user = sserr.Common.Admin.CreateUser(email, name, groupsToAdd, series, dataContext);

                                    response = new AdminResponse(user);

                                    break;
                                }

                                response = new AdminResponse(System.Net.HttpStatusCode.Unauthorized);

                                break;
                            }
                        case AdminAction.delete_user:
                            {
                                var authorized = sserr.Common.Admin.IsAdmin(request.RequestContext);

                                if (authorized)
                                {
                                    var id = request.QueryStringParameters["id"];
                                    var deleted = sserr.Common.Admin.DeleteUser(id, dataContext);

                                    response = new AdminResponse(deleted);

                                    break;
                                }

                                response = new AdminResponse(System.Net.HttpStatusCode.Unauthorized);

                                break;
                            }
                        case AdminAction.get_kvps_list:
                            {
                                var authorized = sserr.Common.Admin.IsAdmin(request.RequestContext);

                                if (authorized)
                                {
                                    var list = sserr.Common.Admin.GetListOfControlledVocabularies(dataContext);

                                    response = new AdminResponse(list);

                                    break;
                                }

                                response = new AdminResponse(System.Net.HttpStatusCode.Unauthorized);

                                break;

                            }
                        case AdminAction.get_kvps:
                            {
                                var setId = new Guid(request.QueryStringParameters["setid"]); //guid
                                var kvps = sserr.Common.Admin.GetControlledVocabularyItems(dataContext, setId);

                                response = new AdminResponse(kvps);

                                break;
                            }
                        case AdminAction.get_publishers:
                            {
                                var publishers = sserr.Common.Admin.GetPublisherVocabularyItems(dataContext);

                                response = new AdminResponse(publishers);

                                break;
                            }
                        case AdminAction.get_functions:
                            {
                                var functions = sserr.Common.Admin.GetFunctionVocabularyItems(dataContext);

                                response = new AdminResponse(functions);

                                break;
                            }
                        case AdminAction.get_rates:
                            {
                                var rates = sserr.Common.Admin.GetRateVocabularyItems(dataContext);

                                response = new AdminResponse(rates);

                                break;
                            }
                        case AdminAction.get_performance_classes:
                            {
                                var performanceClasses = sserr.Common.Admin.GetPerformanceClassVocabularyItems(dataContext);

                                response = new AdminResponse(performanceClasses);

                                break;
                            }
                        case AdminAction.upsert_kvp:
                            {
                                var authorized = sserr.Common.Admin.IsAdmin(request.RequestContext);

                                if (authorized)
                                {
                                    var key = Convert.ToInt32(request.QueryStringParameters["key"]);
                                    var value = request.QueryStringParameters["value"];
                                    var fieldTypeId = new Guid(request.QueryStringParameters["fieldtypeid"]); //guid
                                    var description = request.QueryStringParameters["description"]; //nullable update
                                    var activeFlag = Convert.ToBoolean(request.QueryStringParameters["activeflag"]);   //nullable update
                                    var setId = new Guid(request.QueryStringParameters["setid"]); //guid

                                    // Only present when editing a hierarchical set such as goals; flat
                                    // vocabularies never send it, and an empty value clears the parent.
                                    int? parentKey = null;

                                    if (request.QueryStringParameters.ContainsKey("parentkey")
                                        && !string.IsNullOrEmpty(request.QueryStringParameters["parentkey"]))
                                    {
                                        parentKey = Convert.ToInt32(request.QueryStringParameters["parentkey"]);
                                    }

                                    var id = sserr.Common.Admin.UpsertControlledVocab(dataContext, new TaxonomyVocabularyItem()
                                    {
                                        key = key,
                                        value = value,
                                        fieldTypeId = fieldTypeId,
                                        description = description,
                                        isActive = activeFlag ? 1 : 0,
                                        setId = setId,
                                        parentKey = parentKey
                                    });

                                    response = new AdminResponse(id);

                                    break;
                                }

                                response = new AdminResponse(System.Net.HttpStatusCode.Unauthorized);

                                break;
                            }
                        case AdminAction.upsert_publisher:
                            {
                                int key;
                                bool activeFlag;
                                var authorized = sserr.Common.Admin.IsAdmin(request.RequestContext);

                                if (authorized && request.QueryStringParameters.ContainsKey("key") && Int32.TryParse(request.QueryStringParameters["key"], out key)
                                     && request.QueryStringParameters.ContainsKey("value") && request.QueryStringParameters.ContainsKey("description")
                                     && request.QueryStringParameters.ContainsKey("activeflag") && bool.TryParse(request.QueryStringParameters["activeflag"], out activeFlag)
                                     && request.QueryStringParameters.ContainsKey("associations"))
                                {
                                    var value = request.QueryStringParameters["value"];
                                    var description = request.QueryStringParameters["description"];
                                    var societies = request.QueryStringParameters["associations"].Split(",", StringSplitOptions.RemoveEmptyEntries).Select(str => Int32.Parse(str));

                                    var id = sserr.Common.Admin.UpsertPublisherControlledVocab(dataContext, new PublisherVocabularyItem()
                                    {
                                        key = key,
                                        value = value,
                                        description = description,
                                        isActive = activeFlag ? 1 : 0,
                                        societies = societies.Select(s => new ControlledVocabularyItem()
                                        {
                                            key = s,
                                            isActive = 1,
                                            description = null,
                                            fieldTypeId = Guid.Empty,
                                            id = Guid.Empty,
                                            order = -1,
                                            setId = Guid.Empty,
                                            title = null,
                                            value = null
                                        }).ToList()
                                    });

                                    response = new AdminResponse(id);

                                    break;
                                }

                                response = new AdminResponse(System.Net.HttpStatusCode.Unauthorized);

                                break;
                            }
                        case AdminAction.upsert_function:
                            {
                                int key;
                                bool activeFlag;
                                var authorized = sserr.Common.Admin.IsAdmin(request.RequestContext);

                                if (authorized && request.QueryStringParameters.ContainsKey("key") && Int32.TryParse(request.QueryStringParameters["key"], out key)
                                     && request.QueryStringParameters.ContainsKey("value") && request.QueryStringParameters.ContainsKey("description")
                                     && request.QueryStringParameters.ContainsKey("activeflag") && bool.TryParse(request.QueryStringParameters["activeflag"], out activeFlag)
                                     && request.QueryStringParameters.ContainsKey("associations"))
                                {
                                    var value = request.QueryStringParameters["value"];
                                    var description = request.QueryStringParameters["description"];
                                    var associations = request.QueryStringParameters["associations"].Split(",", StringSplitOptions.RemoveEmptyEntries).Select(str => Int32.Parse(str)).ToList();


                                    var id = sserr.Common.Admin.UpsertFunctionControlledVocab(dataContext, new FunctionVocabularyItem()
                                    {
                                        key = key,
                                        value = value,
                                        description = description,
                                        isActive = activeFlag ? 1 : 0,
                                        associations = associations
                                    });

                                    response = new AdminResponse(id);

                                    break;
                                }

                                response = new AdminResponse(System.Net.HttpStatusCode.Unauthorized);

                                break;
                            }
                        case AdminAction.upsert_rate:
                            {
                                int key;
                                bool activeFlag;
                                var authorized = sserr.Common.Admin.IsAdmin(request.RequestContext);

                                if (authorized && request.QueryStringParameters.ContainsKey("key") && Int32.TryParse(request.QueryStringParameters["key"], out key)
                                     && request.QueryStringParameters.ContainsKey("value") && request.QueryStringParameters.ContainsKey("description")
                                     && request.QueryStringParameters.ContainsKey("activeflag") && bool.TryParse(request.QueryStringParameters["activeflag"], out activeFlag)
                                     && request.QueryStringParameters.ContainsKey("associations"))
                                {
                                    var value = request.QueryStringParameters["value"];
                                    var description = request.QueryStringParameters["description"];
                                    var associations = request.QueryStringParameters["associations"].Split(",", StringSplitOptions.RemoveEmptyEntries).Select(str => Int32.Parse(str)).ToList();


                                    var id = sserr.Common.Admin.UpsertRateControlledVocab(dataContext, new FunctionVocabularyItem()
                                    {
                                        key = key,
                                        value = value,
                                        description = description,
                                        isActive = activeFlag ? 1 : 0,
                                        associations = associations
                                    });

                                    response = new AdminResponse(id);

                                    break;
                                }

                                response = new AdminResponse(System.Net.HttpStatusCode.Unauthorized);

                                break;
                            }
                        case AdminAction.upsert_performance_class:
                            {
                                int key;
                                bool activeFlag;
                                var authorized = sserr.Common.Admin.IsAdmin(request.RequestContext);

                                if (authorized && request.QueryStringParameters.ContainsKey("key") && Int32.TryParse(request.QueryStringParameters["key"], out key)
                                     && request.QueryStringParameters.ContainsKey("value") && request.QueryStringParameters.ContainsKey("description")
                                     && request.QueryStringParameters.ContainsKey("activeflag") && bool.TryParse(request.QueryStringParameters["activeflag"], out activeFlag)
                                     && request.QueryStringParameters.ContainsKey("associations"))
                                {
                                    var value = request.QueryStringParameters["value"];
                                    var description = request.QueryStringParameters["description"];
                                    var associations = request.QueryStringParameters["associations"].Split(",", StringSplitOptions.RemoveEmptyEntries).Select(str => Int32.Parse(str)).ToList();


                                    var id = sserr.Common.Admin.UpsertPerformanceClassControlledVocab(dataContext, new FunctionVocabularyItem()
                                    {
                                        key = key,
                                        value = value,
                                        description = description,
                                        isActive = activeFlag ? 1 : 0,
                                        associations = associations
                                    });

                                    response = new AdminResponse(id);

                                    break;
                                }

                                response = new AdminResponse(System.Net.HttpStatusCode.Unauthorized);

                                break;
                            }
                        case AdminAction.get_all_characters:
                            {
                                var authorized = sserr.Common.Admin.IsAdmin(request.RequestContext);

                                if (authorized)
                                {
                                    var characters = sserr.Common.Admin.GetAllCharacters(dataContext);

                                    response = new AdminResponse(characters);

                                    break;
                                }

                                response = new AdminResponse(System.Net.HttpStatusCode.Unauthorized);

                                break;
                            }
                        case AdminAction.upsert_character:
                            {
                                var authorized = sserr.Common.Admin.IsAdmin(request.RequestContext);

                                if (authorized)
                                {
                                    var characterid = Convert.ToInt32(request.QueryStringParameters["id"]); //int
                                    var name = request.QueryStringParameters["name"];
                                    var isKeyCharacter = Convert.ToBoolean(request.QueryStringParameters["iskeycharacter"]); //boolean
                                    var isActive = Convert.ToBoolean(request.QueryStringParameters["isactive"]); //boolean

                                    var id = sserr.Common.Admin.UpsertCharacter(dataContext, new AdminCharacterItem()
                                    {
                                        characterid = characterid,
                                        name = name,
                                        isKeyCharacter = isKeyCharacter ? 1 : 0,
                                        isActive = isActive ? 1 : 0
                                    });

                                    response = new AdminResponse(id);

                                    break;
                                }

                                response = new AdminResponse(System.Net.HttpStatusCode.Unauthorized);

                                break;
                            }
                        case AdminAction.get_archived_kvp:
                            {
                                var setId = new Guid(request.QueryStringParameters["setid"]);
                                var kvps = sserr.Common.Admin.GetControlledVocabularyItems(dataContext, setId);

                                response = new AdminResponse(kvps);

                                break;
                            }
                        case AdminAction.delete_kvp:
                            {
                                if (request.QueryStringParameters.ContainsKey("set_id") && Guid.TryParse(request.QueryStringParameters["set_id"], out Guid setId) && request.QueryStringParameters.ContainsKey("key"))
                                {
                                    var authorized = sserr.Common.Admin.IsAdmin(request.RequestContext);

                                    if (authorized)
                                    {
                                        response = new AdminResponse(action, sserr.Common.Admin.DeleteKVP(dataContext, setId, request.QueryStringParameters["key"]));
                                    }
                                }
                                break;
                            }
                        case AdminAction.get_participant_controls:
                            {
                                if (request.QueryStringParameters.ContainsKey("series_id") && Guid.TryParse(request.QueryStringParameters["series_id"], out Guid seriesId))
                                {
                                    response = new AdminResponse(sserr.Common.Admin.GetParticipantControls(dataContext, seriesId));
                                }
                                break;
                            }
                        case AdminAction.upsert_participant_controls:
                            {
                                var authorized = sserr.Common.Admin.IsAdmin(request.RequestContext);

                                if (authorized)
                                {
                                    var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();

                                    ParticipantControls pc = null;

                                    try
                                    {
                                        pc = reqSerializer.Deserialize<ParticipantControls>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));
                                    }
                                    catch (Exception ex)
                                    {
                                        response = new AdminResponse(ex);

                                        break;
                                    }

                                    var username = sserr.Common.Admin.GetUserName(request.RequestContext);

                                    sserr.Common.Admin.UpsertParticipantControls(dataContext, pc, username);

                                    response = new AdminResponse(pc);

                                    break;
                                }

                                response = new AdminResponse(System.Net.HttpStatusCode.Unauthorized);

                                break;
                            }
                    }
                }

                if (response != null)
                {
                    if (Config.IsInDevMode())
                    {
                        return response;
                    }

                    return AdminResponse.GzipResponse(response);
                }

                throw new NotImplementedException();
            }
            catch (Exception ex)
            {
                var exception = ex;

                while (exception != null)
                {
                    LambdaLogger.Log("Exception Message: " + ex.Message);
                    LambdaLogger.Log("Exception StackTrace: " + ex.StackTrace);

                    exception = exception.InnerException;
                }

                return new AdminResponse(ex);
            }
        }
    }
}