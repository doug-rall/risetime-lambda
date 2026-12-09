using sserr.Common;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace sserr.Admin
{
    public class AdminResponse
    {
        public bool isBase64Encoded { get; private set; } = false;
        public int statusCode { get; set; } = 200;
        public Dictionary<string, string> headers { get; } = new Dictionary<string, string>();
        public string body { get; }

        private AdminResponse(bool p_isBase64Encoded, int p_statusCode, Dictionary<string, string> p_headers, string p_body)
        {
            isBase64Encoded = p_isBase64Encoded;
            statusCode = p_statusCode;
            headers = p_headers;
            body = p_body;
        }

        public AdminResponse()
        {
            body = string.Empty;
        }

        public AdminResponse(AdminAction action, string response)
        {
            body = Enum.GetName(typeof(AdminAction), action) + ": " + response;
        }

        public AdminResponse(Common.User user)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(user, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public AdminResponse(List<Common.User> users)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(users, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public AdminResponse(List<Common.Group> groups)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(groups, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public AdminResponse(IEnumerable<Common.ControlledVocabulary> list)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(list, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public AdminResponse(IEnumerable<Common.TaxonomyVocabularyItem> items)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(items, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public AdminResponse(List<Common.PublisherVocabularyItem> publishers)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(publishers, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public AdminResponse(List<Common.FunctionVocabularyItem> functions)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(functions, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public AdminResponse(IEnumerable<Common.AdminCharacterItem> items)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(items, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public AdminResponse(System.Net.HttpStatusCode httpStatusCode)
        {
            statusCode = (int)httpStatusCode;
            body = string.Empty;
        }

        public AdminResponse(string[] groups)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(groups, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public AdminResponse(List<string> groups)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(groups, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public AdminResponse(string email, string userName, string groupName, bool authorized)
        {
            body = string.Format("{{ \"email\": \"{0}\", \"username\": \"{1}\", \"groupname\": \"{2}\", \"authorized\": \"{3}\" }}", email, userName, groupName, authorized);
        }

        public AdminResponse(Exception exception)
        {
            this.statusCode = 500;

            while (exception != null)
            {
                this.body += exception.Message + "\r\n" + exception.StackTrace;

                exception = exception.InnerException;
            }

            headers.Add("Cache-Control", "max-age=0, no-cache, must-revalidate");
        }

        public AdminResponse(string username, List<Group> groups, string clientId, string userPoolId, string identityPoolId)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(new
                {
                    username,
                    groups,
                    clientId,
                    userPoolId,
                    identityPoolId
                }, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public AdminResponse(int id)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(new
                {
                    id
                }, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public AdminResponse(bool success)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(new
                {
                    success
                }, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public AdminResponse(Common.ParticipantControls pc)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(pc, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public static AdminResponse GzipResponse(AdminResponse response)
        {
            using (var inputStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(response.body)))
            {
                using (var gzipMemoryStream = new MemoryStream())
                {
                    using (var gzipStream = new GZipStream(gzipMemoryStream, CompressionLevel.Optimal))
                    {
                        inputStream.CopyTo(gzipStream);
                    }

                    var outBody = Convert.ToBase64String(gzipMemoryStream.ToArray());

                    var outHeaders = response.headers.ToDictionary(e => e.Key, e => e.Value);
                    outHeaders.Add("Content-Encoding", "gzip");

                    return new AdminResponse(true, response.statusCode, outHeaders, outBody);
                }
            }
        }
    }
}
