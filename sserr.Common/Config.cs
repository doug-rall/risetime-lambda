using Amazon.Lambda.Core;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace sserr.Common
{
    public static class Config
    {
        public static void LoadDevelopmentDefaults()
        {
            Environment.SetEnvironmentVariable("DeployConfig_S3BucketName", "sserr-static-assets");
            Environment.SetEnvironmentVariable("DeployConfig_S3AccessKey", Environment.GetEnvironmentVariable("LOCAL_DeployConfig_S3AccessKey"));
            Environment.SetEnvironmentVariable("DeployConfig_S3SecretKey", Environment.GetEnvironmentVariable("LOCAL_DeployConfig_S3SecretKey"));
            Environment.SetEnvironmentVariable("DeployConfig_ContextSetupFilename", "ContextSetup.json");
            Environment.SetEnvironmentVariable("Cognito_UserPoolId", "us-east-1_1RgXsZf4q");

            var set = sserr.Common.ContextSetupSet.GetContextSetupSetFromResource("sserr.Common.ContextSetup.json");

            Environment.SetEnvironmentVariable("ReportConfig_WebServiceUriFormat", "https://crystal.sesame.org/WebService/Default.aspx?s={0}&t={1}");

            Environment.SetEnvironmentVariable("DeployConfig_MySqlConnectionString", Environment.GetEnvironmentVariable("LOCAL_DeployConfig_MySqlConnectionString"));

            Environment.SetEnvironmentVariable("Assets_S3BucketName", "sserr-static-assets");
            Environment.SetEnvironmentVariable("Assets_S3AccessKey", Environment.GetEnvironmentVariable("LOCAL_Assets_S3AccessKey"));
            Environment.SetEnvironmentVariable("Assets_S3SecretKey", Environment.GetEnvironmentVariable("LOCAL_Assets_S3SecretKey"));

            Environment.SetEnvironmentVariable("DeployConfig_CanCreateDatabase", "True");

            Environment.SetEnvironmentVariable("Reports_Url", Environment.GetEnvironmentVariable("LOCAL_Reports_Url"));
            Environment.SetEnvironmentVariable("Reports_User", "Administrator");
            Environment.SetEnvironmentVariable("Reports_Pass", Environment.GetEnvironmentVariable("LOCAL_Reports_Pass"));
            Environment.SetEnvironmentVariable("Reports_WID", "34476b7bfa567aa1");
            Environment.SetEnvironmentVariable("Reports_GuidanceId", "2697377");
            Environment.SetEnvironmentVariable("Reports_RundownId", "3600739");
            Environment.SetEnvironmentVariable("Reports_MusicCueBySegmentId", "2886250");
            Environment.SetEnvironmentVariable("Reports_MusicCueBySegmentNoMusiciansId", "2914788");
            Environment.SetEnvironmentVariable("Reports_MusicCueByEpisodeNoMusiciansId", "96230");
            Environment.SetEnvironmentVariable("Reports_MusicCueByEpisodeId", "3637510");
            Environment.SetEnvironmentVariable("Reports_SQSCreateJobUrl", "https://sqs.us-west-2.amazonaws.com/123456789012/MyQueue");
        }

        public static class AdminConfig
        {
            public static string CognitoAccessKey = Environment.GetEnvironmentVariable("Assets_S3AccessKey");
            public static string CognitoSecretKey = Environment.GetEnvironmentVariable("Assets_S3SecretKey");
            public static string CognitoClientId = Environment.GetEnvironmentVariable("Cognito_ClientId");
            public static string CognitoUserPoold = Environment.GetEnvironmentVariable("Cognito_UserPoolId");
            public static string CognitoIdentityPoold = Environment.GetEnvironmentVariable("Cognito_IdentityPoolId");
        }

        public static class DeployConfig
        {
            static DeployConfig()
            {
                _lazyMySqlConnectionString = new Lazy<string>(() =>
               {
                   var secretName = Environment.GetEnvironmentVariable("Database_Secretname");

                   if (!string.IsNullOrEmpty(secretName))
                   {
                       return GetAsConnectionString(secretName);
                   }
                   else
                   {
                       return Environment.GetEnvironmentVariable("DeployConfig_MySqlConnectionString");
                   }
               });

                _canCreateDatabase = new Lazy<bool>(() =>
                {
                    var canCreateDatabase = Environment.GetEnvironmentVariable("DeployConfig_CanCreateDatabase");

                    bool retVal;

                    if (bool.TryParse(canCreateDatabase, out retVal))
                    {
                        return retVal;
                    }

                    return false;
                });
            }

            public static string S3BucketName = Environment.GetEnvironmentVariable("DeployConfig_S3BucketName");
            public static string S3AccessKey = Environment.GetEnvironmentVariable("DeployConfig_S3AccessKey");
            public static string S3SecretKey = Environment.GetEnvironmentVariable("DeployConfig_S3SecretKey");
            public static string ContextSetupFilename = Environment.GetEnvironmentVariable("DeployConfig_ContextSetupFilename");

            private static Lazy<bool> _canCreateDatabase;
            public static bool CanCreateDatabase => _canCreateDatabase.Value;

            private static Lazy<string> _lazyMySqlConnectionString;
            public static string MySqlConnectionString => _lazyMySqlConnectionString.Value;
        }

        public static class Reports
        {
            public static string Url = Environment.GetEnvironmentVariable("Reports_Url");
            public static string User = Environment.GetEnvironmentVariable("Reports_User");
            public static string Pass = Environment.GetEnvironmentVariable("Reports_Pass");
            public static string WID = Environment.GetEnvironmentVariable("Reports_WID");
            public static string GuidanceReportId = Environment.GetEnvironmentVariable("Reports_GuidanceId");
            public static string RundownReportId = Environment.GetEnvironmentVariable("Reports_RundownId");
            public static string MusicCueSheetBySegmentId = Environment.GetEnvironmentVariable("Reports_MusicCueBySegmentId");
            public static string MusicCueSheetBySegmentNoMusicianId = Environment.GetEnvironmentVariable("Reports_MusicCueBySegmentNoMusiciansId");
            public static string MusicCueSheetByEpisodeId = Environment.GetEnvironmentVariable("Reports_MusicCueByEpisodeId");
            public static string MusicCueSheetByEpisodeNoMusicianId = Environment.GetEnvironmentVariable("Reports_MusicCueByEpisodeNoMusiciansId");
            public static string SQSCreateJobUrl = Environment.GetEnvironmentVariable("Reports_SQSCreateJobUrl");
        }

        public static class Assets
        {
            public static string S3BucketName = Environment.GetEnvironmentVariable("Assets_S3BucketName");
            public static string S3AccessKey = Environment.GetEnvironmentVariable("Assets_S3AccessKey");
            public static string S3SecretKey = Environment.GetEnvironmentVariable("Assets_S3SecretKey");
            public static string FileNameFormat = "{0}_{1}";
        }

        public static string GetSecret(string secretName)
        {
            LambdaLogger.Log("Entering GetSecret with: " + secretName);

            string region = "us-east-1";
            var client = new AmazonSecretsManagerClient(Assets.S3AccessKey, Assets.S3SecretKey, Amazon.RegionEndpoint.GetBySystemName(region));

            var request = new GetSecretValueRequest
            {
                SecretId = secretName
            };

            GetSecretValueResponse response = null;
            try
            {
                LambdaLogger.Log("Calling GetSecretValueAsync: " + secretName);
                response = Task.Run(async () => await client.GetSecretValueAsync(request)).Result;
            }
            catch (ResourceNotFoundException)
            {
                LambdaLogger.Log("The requested secret " + secretName + " was not found");
            }
            catch (InvalidRequestException e)
            {
                LambdaLogger.Log("The request was invalid due to: " + e.Message);
            }
            catch (InvalidParameterException e)
            {
                LambdaLogger.Log("The request had invalid params: " + e.Message);
            }

            return response?.SecretString;
        }

        private const string CONNECTIONSTRING_FORMAT = "server={0};database={1};user={2};password=\"{3}\";Allow User Variables=True;Old Guids=true;";
        public static string GetAsConnectionString(string secretName)
        {
            LambdaLogger.Log("Entering GetAsConnectionString");
            var str = GetSecret(secretName);

            var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
            var css = serializer.Deserialize<ConnectionStringSecret>(new System.IO.MemoryStream(Encoding.UTF8.GetBytes(str)));

            return string.Format(CONNECTIONSTRING_FORMAT, css.host, css.dbname, css.username, css.password);
        }

        public static bool IsInDevMode()
        {
            var env = Environment.GetEnvironmentVariable("Environment");

            return string.IsNullOrWhiteSpace(env) || env.ToLower() == "dev";
        }
    }

    public class ConnectionStringSecret
    {
        public string password { get; set; }
        public string dbname { get; set; }
        public string engine { get; set; }
        public string port { get; set; }
        public string host { get; set; }
        public string username { get; set; }
    }

    public static class Utils
    {
        public static Guid HashString(string input)
        {
            // Use input string to calculate MD5 hash
            using (var md5 = MD5.Create())
            {
                return new Guid(md5.ComputeHash(Encoding.UTF8.GetBytes(input)));
            }
        }
    }
}

