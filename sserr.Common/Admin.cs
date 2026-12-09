using Amazon.Lambda.APIGatewayEvents;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace sserr.Common
{
    public static class Admin
    {
        private static string ActiveDirectoryLocator = "MSAD";
        
        private static string CognitoIdClaim = "sub";
        private static string CognitoNameClaim = "name";
        private static string CognitoIdentitiesClaim = "identities";
        private static string CognitoTempPassword = Environment.GetEnvironmentVariable("Cognito_TempPassword");
        private static string EmailMediumDelivery = "EMAIL";
        private static string SqlScriptFolder = "sql/";
        private static string SqlResultsFolder = "sqlresults/";

        public static bool IsInitialized { get; } = false;
        public static string SuperUserGroup = "SuperUsers";
        public static string AdminGroup = "AdministratorUsers";
        public static string TalentAdminGroup = "TalentAdministratorUsers";
        public static string CrudGroup = "CRUDUsers";
        public static string CognitoGroupsClaim = "cognito:groups";
        public static string CognitoEmailClaim = "email";
        public static string CognitoUsernameClaim = "cognito:username";

        static Admin()
        {
        }

        public static List<User> GetUsers(DataContext dataContext)
        {
            var users = new List<User>();
            var provider = new Amazon.CognitoIdentityProvider.AmazonCognitoIdentityProviderClient(Config.AdminConfig.CognitoAccessKey, Config.AdminConfig.CognitoSecretKey, Amazon.RegionEndpoint.USEast1);
            var listGroupsRequest = new Amazon.CognitoIdentityProvider.Model.ListGroupsRequest()
            {
                UserPoolId = Config.AdminConfig.CognitoUserPoold
            };

            var listGroupsTask = provider.ListGroupsAsync(listGroupsRequest);
            listGroupsTask.Wait();

            var listGroupsResp = listGroupsTask.Result;
            var groups = getGroupNames(listGroupsResp.Groups);

            foreach (var group in groups)
            {
                var listUsersInGroupRequest = new Amazon.CognitoIdentityProvider.Model.ListUsersInGroupRequest()
                {
                    UserPoolId = Config.AdminConfig.CognitoUserPoold,
                    GroupName = group.name,
                    Limit = 60 // this is the MAX limit; once this is reached our while loop downstairs might fail
                };

                var listUsersInGroupTask = provider.ListUsersInGroupAsync(listUsersInGroupRequest);
                listUsersInGroupTask.Wait();

                foreach (var user in listUsersInGroupTask.Result.Users)
                {
                    if (!string.IsNullOrWhiteSpace(user.Username))
                    {
                        var enabled = user.Enabled;
                        var status = user.UserStatus;
                        var found = users.SingleOrDefault(u => string.Compare(u.username, user.Username, true) == 0);

                        if (found != null)
                        {
                            found.groups.Add(group);
                        }
                        else
                        {
                            users.Add(returnUser(user, group));
                        }
                    }
                }

                while (!string.IsNullOrWhiteSpace(listUsersInGroupTask.Result.NextToken))
                {
                    listUsersInGroupRequest.NextToken = listUsersInGroupTask.Result.NextToken;
                    listUsersInGroupTask = provider.ListUsersInGroupAsync(listUsersInGroupRequest);
                    listUsersInGroupTask.Wait();

                    foreach (var user in listUsersInGroupTask.Result.Users)
                    {
                        if (!string.IsNullOrWhiteSpace(user.Username))
                        {
                            var found = users.SingleOrDefault(u => string.Compare(u.username, user.Username, true) == 0);

                            if (found != null)
                            {
                                found.groups.Add(group);
                            }
                            else
                            {
                                users.Add(returnUser(user, group));
                            }
                        }
                    }
                }
            }

            var listUsersRequest = new Amazon.CognitoIdentityProvider.Model.ListUsersRequest()
            {
                UserPoolId = Config.AdminConfig.CognitoUserPoold
            };

            var listUsersTask = provider.ListUsersAsync(listUsersRequest);
            listUsersTask.Wait();

            var listUsersResp = listUsersTask.Result;
            var allUsers = listUsersResp.Users.Select(user => returnUser(user, null));
            var usersWithNoGroup = allUsers.Where(u => !users.Any(u2 => string.Compare(u2.username, u.username, true) == 0));

            if (usersWithNoGroup != null)
            {
                foreach (var user in usersWithNoGroup)
                {
                    var listGroupsForUserRequest = new Amazon.CognitoIdentityProvider.Model.AdminListGroupsForUserRequest()
                    {
                        Username = user.username,
                        UserPoolId = Config.AdminConfig.CognitoUserPoold
                    };

                    var listGroupsForUserTask = provider.AdminListGroupsForUserAsync(listGroupsForUserRequest);
                    listGroupsForUserTask.Wait();

                    var listGroupsForUserResp = listGroupsForUserTask.Result;

                    users.Add(new User()
                    {
                        id = user.id,
                        username = user.username,
                        email = user.email,
                        name = user.name,
                        groups = getGroupNames(listGroupsForUserResp.Groups)
                    });
                }
            }

            var lastLogins = dataContext.GetLastLogins(users.Select(u => u.email));

            foreach (var ll in lastLogins)
            {
                var user = users.FirstOrDefault(u => string.Compare(u.email, ll.email, true) == 0);

                if (user != null)
                {
                    user.lastLogin = ll.lastLogin;
                }
            }

            //var getUserRequest = new Amazon.CognitoIdentityProvider.Model.AdminGetUserRequest()
            //{
            //    Username = "1bc4a3db-513d-4645-97b9-d83d0d43d71d",
            //    UserPoolId = Config.AdminConfig.CognitoUserPoold
            //};

            var seriesPermissions = dataContext.GetSeriesBasedPermissions(users.Select(u => u.email));

            foreach (var user in users)
            {
                if(seriesPermissions.TryGetValue(user.email, out List<sserr.Common.Objects.Series> series))
                {
                    var crudGroup = user.groups.FirstOrDefault(g => g.name == CrudGroup);

                    if (crudGroup != null)
                    {
                        crudGroup.series = series;
                    }
                }
            }

            return users;
        }

        public static User GetUser(string id, DataContext dataContext)
        {
            return getUser(id, true, dataContext);
        }

        public static User AddUserToGroup(string id, string groupName, DataContext dataContext, int[] seriesIds = null)
        {
            var user = getUser(id, true, dataContext);

            if (addUserToGroup(user.username, groupName, dataContext))
            {
                var updatedUser = getUser(id, true, dataContext);

                if (seriesIds != null)
                {
                    var crudGroup = updatedUser.groups.FirstOrDefault(g => g.name == CrudGroup);

                    if (crudGroup != null && dataContext.AssignSeriesBasedPermissions(user.email, seriesIds, out List<sserr.Common.Objects.Series> series))
                    {
                        crudGroup.series = series;
                    }
                }

                user = updatedUser;
            }

            return user;
        }

        public static User RemoveUserFromGroup(string id, string groupName, DataContext dataContext, int[] seriesIds = null)
        {
            var user = getUser(id, true, dataContext);

            if (removeUserFromGroup(user.username, groupName, dataContext))
            {
                var updatedUser = getUser(id, true, dataContext);

                if (seriesIds != null)
                {
                    var crudGroup = updatedUser.groups.FirstOrDefault(g => g.name == CrudGroup);

                    if (crudGroup != null && dataContext.AssignSeriesBasedPermissions(user.email, seriesIds, out List<sserr.Common.Objects.Series> series))
                    {
                        crudGroup.series = series;
                    }
                }

                user = updatedUser;
            }

            return user;
        }

        public static List<Group> GetGroups()
        {
            var provider = new Amazon.CognitoIdentityProvider.AmazonCognitoIdentityProviderClient(Config.AdminConfig.CognitoAccessKey, Config.AdminConfig.CognitoSecretKey, Amazon.RegionEndpoint.USEast1);
            var request = new Amazon.CognitoIdentityProvider.Model.ListGroupsRequest()
            {
                UserPoolId = Config.AdminConfig.CognitoUserPoold
            };

            var groupsTask = provider.ListGroupsAsync(request);
            groupsTask.Wait();

            var groupsResp = groupsTask.Result;

            return getGroupNames(groupsResp.Groups);
        }

        public static bool HasCrudAccess(APIGatewayProxyRequest.ProxyRequestContext requestContext)
        {
            if (Config.IsInDevMode())
            {
                return true;
            }

            string groups = string.Empty;
            if (requestContext != null && requestContext.Authorizer != null)
            {
                groups = requestContext.Authorizer.Claims[CognitoGroupsClaim];
            }

            var groupSplits = groups.Split(",", StringSplitOptions.RemoveEmptyEntries);

            return groupSplits.Contains(SuperUserGroup) || groupSplits.Contains(AdminGroup) || groupSplits.Contains(TalentAdminGroup) || groupSplits.Contains(CrudGroup);
        }

        public static bool IsAdmin(APIGatewayProxyRequest.ProxyRequestContext requestContext)
        {
            if (Config.IsInDevMode())
            {
                return true;
            }

            string groups = string.Empty;
            if (requestContext != null && requestContext.Authorizer != null)
            {
                groups = requestContext.Authorizer.Claims[CognitoGroupsClaim];
            }

            var groupSplits = groups.Split(",", StringSplitOptions.RemoveEmptyEntries);

            return groupSplits.Contains(SuperUserGroup) || groupSplits.Contains(AdminGroup);
        }

        public static bool IsTalentAdmin(APIGatewayProxyRequest.ProxyRequestContext requestContext)
        {
            if (Config.IsInDevMode())
            {
                return true;
            }

            if (IsAdmin(requestContext))
            {
                return true;
            }

            string groups = string.Empty;
            if (requestContext != null && requestContext.Authorizer != null)
            {
                groups = requestContext.Authorizer.Claims[CognitoGroupsClaim];
            }

            var groupSplits = groups.Split(",", StringSplitOptions.RemoveEmptyEntries);

            return groupSplits.Contains(TalentAdminGroup);
        }

        public static bool IsSuperUser(APIGatewayProxyRequest.ProxyRequestContext requestContext)
        {
            if (Config.IsInDevMode())
            {
                return true;
            }

            string groups = string.Empty;
            if (requestContext != null && requestContext.Authorizer != null)
            {
                groups = requestContext.Authorizer.Claims[CognitoGroupsClaim];
            }

            var groupSplits = groups.Split(",", StringSplitOptions.RemoveEmptyEntries);

            return groupSplits.Contains(SuperUserGroup);
        }

        public static bool IsGroupMember(string groupId, APIGatewayProxyRequest.ProxyRequestContext requestContext)
        {
            if (Config.IsInDevMode())
            {
                return true;
            }

            string groups = string.Empty;
            if (requestContext != null && requestContext.Authorizer != null)
            {
                groups = requestContext.Authorizer.Claims[CognitoGroupsClaim];
            }

            var groupSplits = groups.Split(",", StringSplitOptions.RemoveEmptyEntries);

            return groupSplits.Contains(groupId);
        }

        public static string GetUserId(APIGatewayProxyRequest.ProxyRequestContext requestContext)
        {
            if (!Config.IsInDevMode())
            {
                if (requestContext != null && requestContext.Authorizer != null)
                {
                    foreach (var claim in requestContext.Authorizer.Claims)
                    {
                        return requestContext.Authorizer.Claims[CognitoIdClaim];
                    }
                }

                return null;
            }

            return "e37ee7ac-2721-44ed-81be-9a8bad2b4d97";
        }

        public static string GetUserName(APIGatewayProxyRequest.ProxyRequestContext requestContext)
        {
            if (!Config.IsInDevMode())
            {
                if (requestContext != null && requestContext.Authorizer != null)
                {
                    foreach (var claim in requestContext.Authorizer.Claims)
                    {
                        var email = requestContext.Authorizer.Claims[CognitoEmailClaim];

                        if (email.Length > 128)
                        {
                            return email.Substring(0, 128);
                        }
                        else
                        {
                            return email;
                        }
                    }
                }

                return null;
            }

            return "doug.rall@risetime.com";
        }

        public static User UpdateUser(string id, string name, string[] groupsToRemove, string[] groupsToAdd, int[] seriesIds, bool enabled, DataContext dataContext)
        {
            var user = getUser(id, false);

            if (string.Compare(user.name, name) != 0)
            {
                var provider = new Amazon.CognitoIdentityProvider.AmazonCognitoIdentityProviderClient(Config.AdminConfig.CognitoAccessKey, Config.AdminConfig.CognitoSecretKey, Amazon.RegionEndpoint.USEast1);
                var request = new Amazon.CognitoIdentityProvider.Model.AdminUpdateUserAttributesRequest()
                {
                    Username = user.username,
                    UserPoolId = Config.AdminConfig.CognitoUserPoold,
                    UserAttributes = new List<Amazon.CognitoIdentityProvider.Model.AttributeType>()
                    {
                        new Amazon.CognitoIdentityProvider.Model.AttributeType()
                        {
                            Name = CognitoNameClaim,
                            Value = name
                        }
                    }
                };

                var updateUserTask = provider.AdminUpdateUserAttributesAsync(request);
                updateUserTask.Wait();

                //if (updateUserTask.Result.HttpStatusCode == System.Net.HttpStatusCode.OK)
                //{
                //    user.name = name;
                //}
            }

            foreach (var group in groupsToRemove)
            {
                removeUserFromGroup(user.username, group);
            }

            foreach (var group in groupsToAdd)
            {
                addUserToGroup(user.username, group);
            }

            if (user.enabled && !enabled)
            {
                var provider = new Amazon.CognitoIdentityProvider.AmazonCognitoIdentityProviderClient(Config.AdminConfig.CognitoAccessKey, Config.AdminConfig.CognitoSecretKey, Amazon.RegionEndpoint.USEast1);
                var disableRequest = new Amazon.CognitoIdentityProvider.Model.AdminDisableUserRequest()
                {
                    Username = user.username,
                    UserPoolId = Config.AdminConfig.CognitoUserPoold
                };

                var disableTask = provider.AdminDisableUserAsync(disableRequest);
                disableTask.Wait();

                var signOutRequest = new Amazon.CognitoIdentityProvider.Model.AdminUserGlobalSignOutRequest()
                {
                    Username = user.username,
                    UserPoolId = Config.AdminConfig.CognitoUserPoold
                };

                var signOutTask = provider.AdminUserGlobalSignOutAsync(signOutRequest);
                signOutTask.Wait();
            }
            else if (!user.enabled && enabled)
            {
                var provider = new Amazon.CognitoIdentityProvider.AmazonCognitoIdentityProviderClient(Config.AdminConfig.CognitoAccessKey, Config.AdminConfig.CognitoSecretKey, Amazon.RegionEndpoint.USEast1);
                var request = new Amazon.CognitoIdentityProvider.Model.AdminEnableUserRequest()
                {
                    Username = user.username,
                    UserPoolId = Config.AdminConfig.CognitoUserPoold
                };

                var enableTask = provider.AdminEnableUserAsync(request);
                enableTask.Wait();
            }

            var updatedUser = getUser(user.id, true, dataContext);
            var crudGroup = updatedUser.groups.FirstOrDefault(g => g.name == CrudGroup); 

            if (dataContext.AssignSeriesBasedPermissions(updatedUser.email, crudGroup != null ? seriesIds : null, out List < sserr.Common.Objects.Series > series))
            {
                if (series != null && series.Count > 0) 
                {
                    crudGroup.series = series;
                }

                return updatedUser;
            }

            throw new Exception("Unable to assign series based permissions.");
        }

        public static bool DeleteUser(string id, DataContext dataContext)
        {
            var user = getUser(id, false);
            var provider = new Amazon.CognitoIdentityProvider.AmazonCognitoIdentityProviderClient(Config.AdminConfig.CognitoAccessKey, Config.AdminConfig.CognitoSecretKey, Amazon.RegionEndpoint.USEast1);
            var signOutRequest = new Amazon.CognitoIdentityProvider.Model.AdminUserGlobalSignOutRequest()
            {
                Username = user.username,
                UserPoolId = Config.AdminConfig.CognitoUserPoold
            };

            var signOutTask = provider.AdminUserGlobalSignOutAsync(signOutRequest);
            signOutTask.Wait();

            var deleteUserRequest = new Amazon.CognitoIdentityProvider.Model.AdminDeleteUserRequest()
            {
                Username = user.username,
                UserPoolId = Config.AdminConfig.CognitoUserPoold
            };

            var deleteUserTask = provider.AdminDeleteUserAsync(deleteUserRequest);
            deleteUserTask.Wait();

            if (deleteUserTask.Result.HttpStatusCode == System.Net.HttpStatusCode.OK)
            {
                return dataContext.AssignSeriesBasedPermissions(user.email, null, out List<sserr.Common.Objects.Series> series);
            }

            return false;
        }

        public static User CreateUser(string email, string name, string[] groupsToAdd, int[] seriesIds, DataContext dataContext)
        {
            var provider = new Amazon.CognitoIdentityProvider.AmazonCognitoIdentityProviderClient(Config.AdminConfig.CognitoAccessKey, Config.AdminConfig.CognitoSecretKey, Amazon.RegionEndpoint.USEast1);
            var request = new Amazon.CognitoIdentityProvider.Model.AdminCreateUserRequest()
            {
                Username = email,
                DesiredDeliveryMediums = new List<string>() { EmailMediumDelivery },
                //TemporaryPassword = CognitoTempPassword,
                UserPoolId = Config.AdminConfig.CognitoUserPoold,
                UserAttributes = new List<Amazon.CognitoIdentityProvider.Model.AttributeType>()
                {
                    new Amazon.CognitoIdentityProvider.Model.AttributeType()
                    {
                        Name = CognitoNameClaim,
                        Value = name
                    }
                }
            };

            var createUserTask = provider.AdminCreateUserAsync(request);
            createUserTask.Wait();

            foreach (var group in groupsToAdd)
            {
                addUserToGroup(createUserTask.Result.User.Username, group);
            }

            var id = createUserTask.Result.User.Attributes.FirstOrDefault(a => a.Name == CognitoIdClaim)?.Value;
            var updatedUser = getUser(id, true, dataContext);
            var updatedUserGroups = updatedUser.groups;
            var crudGroup = updatedUser.groups.FirstOrDefault(g => g.name == CrudGroup);

            if (crudGroup != null)
            {
                if (dataContext.AssignSeriesBasedPermissions(email, seriesIds, out List<sserr.Common.Objects.Series> series))
                {
                    crudGroup.series = series;
                }
            }

            return new User()
            {
                id = createUserTask.Result.User.Attributes.FirstOrDefault(a => a.Name == CognitoIdClaim)?.Value,
                name = createUserTask.Result.User.Attributes.FirstOrDefault(a => a.Name == CognitoNameClaim)?.Value,
                email = createUserTask.Result.User.Attributes.FirstOrDefault(a => a.Name == CognitoEmailClaim)?.Value,
                groups = updatedUserGroups,
                enabled = createUserTask.Result.User.Enabled ?? false,
                username = createUserTask.Result.User.Username,
                lastLogin = null
            };
        }

        public static IEnumerable<ControlledVocabulary> GetListOfControlledVocabularies(DataContext dc)
        {
            return dc.GetListOfControlledVocabularies();
        }

        public static IEnumerable<TaxonomyVocabularyItem> GetControlledVocabularyItems(DataContext dc, Guid setId, bool getArchivedOnly = false)
        {
            var kvp = dc.GetControlledVocabularyItems(setId);

            if (getArchivedOnly)
            {
                return kvp.Where(e => e.isActive == 0);
            }

            return kvp;
        }

        public static List<PublisherVocabularyItem> GetPublisherVocabularyItems(DataContext dc)
        {
            return dc.GetPublishersWithPerfomingRights();
        }

        public static List<FunctionVocabularyItem> GetFunctionVocabularyItems(DataContext dc)
        {
            return dc.GetFunctionsWithGuild();
        }

        public static List<FunctionVocabularyItem> GetRateVocabularyItems(DataContext dc)
        {
            return dc.GetRatesWithGuild();
        }

        public static List<FunctionVocabularyItem> GetPerformanceClassVocabularyItems(DataContext dc)
        {
            return dc.GetPerformanceClassesWithRate();
        }

        public static int UpsertControlledVocab(DataContext dc, TaxonomyVocabularyItem item)
        {
            return dc.UpsertControlledVocabularyItem(item);
        }

        public static int UpsertPublisherControlledVocab(DataContext dc, PublisherVocabularyItem item)
        {
            return dc.UpsertPublisherVocabularyItem(item);
        }

        public static int UpsertFunctionControlledVocab(DataContext dc, FunctionVocabularyItem item)
        {
            return dc.UpsertFunctionVocabularyItem(item);
        }

        public static int UpsertRateControlledVocab(DataContext dc, FunctionVocabularyItem item)
        {
            return dc.UpsertRateVocabularyItem(item);
        }

        public static int UpsertPerformanceClassControlledVocab(DataContext dc, FunctionVocabularyItem item)
        {
            return dc.UpsertPerformanceClassVocabularyItem(item);
        }

        public static IEnumerable<AdminCharacterItem> GetAllCharacters(DataContext dc)
        {
            return dc.GetAdminCharacterItems();
        }

        public static int UpsertCharacter(DataContext dc, AdminCharacterItem item)
        {
            return dc.UpsertAdminCharacterItems(item);
        }

        public static string DeleteKVP(DataContext dc, Guid setId, string key)
        {
            return dc.DeleteKVP(setId, key);
        }

        public static void UpsertParticipantControls(DataContext dc, ParticipantControls pc, string username)
        {
            dc.UpsertParticipantControls(pc, username);
        }

        public static ParticipantControls GetParticipantControls(DataContext dc, Guid seriesId)
        {
            return dc.GetParticipantControls(seriesId);
        }

        public static bool IsActiveDirectoryGroup(string groupName)
        {
            return groupName.StartsWith($"{Config.AdminConfig.CognitoUserPoold}_{ActiveDirectoryLocator}");
        }

        //method to list s3 bucket contents including folder structure
        //method to execute script and see results
        //method to check on status of update

        public static async Task<IEnumerable<string>> GetSqlScripts()
        {
            var retList = new List<string>();
            var client = new S3Client(Config.DeployConfig.S3AccessKey, Config.DeployConfig.S3SecretKey, Config.DeployConfig.S3BucketName);

            foreach (var obj in await client.ListObjects(SqlScriptFolder))
            {
                if (obj != SqlScriptFolder)
                {
                    retList.Add(obj.Replace(SqlScriptFolder, string.Empty));
                }
            }

            return retList;
        }

        private static bool addUserToGroup(string username, string groupName, DataContext dataContext = null)
        {
            var provider = new Amazon.CognitoIdentityProvider.AmazonCognitoIdentityProviderClient(Config.AdminConfig.CognitoAccessKey, Config.AdminConfig.CognitoSecretKey, Amazon.RegionEndpoint.USEast1);
            var request = new Amazon.CognitoIdentityProvider.Model.AdminAddUserToGroupRequest()
            {
                GroupName = groupName,
                Username = username,
                UserPoolId = Config.AdminConfig.CognitoUserPoold
            };

            var addTask = provider.AdminAddUserToGroupAsync(request);
            addTask.Wait();

            var addTaskresp = addTask.Result;

            return addTaskresp.HttpStatusCode == System.Net.HttpStatusCode.OK;
        }

        private static bool removeUserFromGroup(string username, string groupName, DataContext dataContext = null)
        {
            var provider = new Amazon.CognitoIdentityProvider.AmazonCognitoIdentityProviderClient(Config.AdminConfig.CognitoAccessKey, Config.AdminConfig.CognitoSecretKey, Amazon.RegionEndpoint.USEast1);
            var request = new Amazon.CognitoIdentityProvider.Model.AdminRemoveUserFromGroupRequest()
            {
                GroupName = groupName,
                Username = username,
                UserPoolId = Config.AdminConfig.CognitoUserPoold
            };

            var removeTask = provider.AdminRemoveUserFromGroupAsync(request);
            removeTask.Wait();

            var removeTaskresp = removeTask.Result;

            return removeTaskresp.HttpStatusCode == System.Net.HttpStatusCode.OK;
        }

        private static User getUser(string id, bool getUserGroups = false, DataContext dataContext = null)
        {
            var provider = new Amazon.CognitoIdentityProvider.AmazonCognitoIdentityProviderClient(Config.AdminConfig.CognitoAccessKey, Config.AdminConfig.CognitoSecretKey, Amazon.RegionEndpoint.USEast1);
            var request = new Amazon.CognitoIdentityProvider.Model.ListUsersRequest()
            {
                UserPoolId = Config.AdminConfig.CognitoUserPoold,
                Filter = $"sub = \"{id}\"",
                Limit = 1
            };

            var listUsersTask = provider.ListUsersAsync(request);
            listUsersTask.Wait();

            var listUsersResp = listUsersTask.Result;
            var users = listUsersResp.Users;

            if (users.Count == 1)
            {
                var user = returnUser(users[0], null);

                if (getUserGroups)
                {
                    var listGroupsForUserRequest = new Amazon.CognitoIdentityProvider.Model.AdminListGroupsForUserRequest()
                    {
                        Username = user.username,
                        UserPoolId = Config.AdminConfig.CognitoUserPoold
                    };

                    var listGroupsForUserTask = provider.AdminListGroupsForUserAsync(listGroupsForUserRequest);
                    listGroupsForUserTask.Wait();

                    var listGroupsForUserResp = listGroupsForUserTask.Result;

                    if (listGroupsForUserResp != null)
                    {
                        user.groups.AddRange(getGroupNames(listGroupsForUserResp.Groups));
                    }

                    var seriesPermissions = dataContext.GetSeriesBasedPermissions(new string[] { user.email });

                    if (seriesPermissions.TryGetValue(user.email, out List<sserr.Common.Objects.Series> series))
                    {
                        var crudGroup = user.groups.FirstOrDefault(g => g.name == CrudGroup);

                        if (crudGroup != null)
                        {
                            crudGroup.series = series;
                        }
                    }                    
                }

                return user;
            }

            return null;
        }

        private static List<Group> getGroupNames(List<Amazon.CognitoIdentityProvider.Model.GroupType> groupTypes)
        {
            var groups = new List<Group>();

            if (groupTypes.Count > 0)
            {
                groupTypes.ForEach(group =>
                {
                    groups.Add(new Group(group.GroupName, IsActiveDirectoryGroup(group.GroupName)));
                });
            }

            return groups;
        }

        private static User returnUser(Amazon.CognitoIdentityProvider.Model.UserType user, Group group)
        {
            var id = user.Attributes.FirstOrDefault(a => a.Name == CognitoIdClaim)?.Value;
            var email = user.Attributes.FirstOrDefault(a => a.Name == CognitoEmailClaim)?.Value;
            var username = user.Username;

            if (string.IsNullOrWhiteSpace(email))
            {
                var identities = user.Attributes.FirstOrDefault(a => a.Name == CognitoIdentitiesClaim)?.Value;

                if (!string.IsNullOrWhiteSpace(identities))
                {
                    try
                    {
                        var json = Newtonsoft.Json.JsonConvert.DeserializeObject<IdentityAttribute[]>(identities);

                        if (json != null && json.Length > 0)
                        {
                            var msad = json.FirstOrDefault(i => string.Compare(i.providerName, ActiveDirectoryLocator, true) == 0);

                            if (msad != null)
                            {
                                email = msad.userId + " (" + ActiveDirectoryLocator + ")";
                            }
                        }
                    }
                    catch
                    {
                        Amazon.Lambda.Core.LambdaLogger.Log("Error deserializing user attribute identities for user id: " + id);
                    }
                }
            }

            return new User()
            {
                id = id,
                email = email,
                username = username,
                enabled = user.Enabled ?? false,
                name = user.Attributes.FirstOrDefault(a => a.Name == CognitoNameClaim)?.Value,
                groups = group == null || string.IsNullOrWhiteSpace(group.name) ? new List<Group>() : new List<Group>() { group }
            };
        }
    }
}
