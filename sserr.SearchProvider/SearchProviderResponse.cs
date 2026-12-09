using sserr.Common;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace sserr.SearchProvider
{
    public class SearchProviderResponse
    {
        public bool isBase64Encoded { get; private set; } = false;
        public int statusCode { get; set; } = 200;
        public Dictionary<string, string> headers { get; } = new Dictionary<string, string>();
        public string body { get; }

        // For the request log only; never sent to the caller.
        [Newtonsoft.Json.JsonIgnore]
        public int? ResultCount { get; private set; }

        [Newtonsoft.Json.JsonIgnore]
        public int? ResultTotal { get; private set; }

        private SearchProviderResponse(bool p_isBase64Encoded, int p_statusCode, Dictionary<string, string> p_headers, string p_body)
        {
            isBase64Encoded = p_isBase64Encoded;
            statusCode = p_statusCode;
            headers = p_headers;
            body = p_body;
        }

        public SearchProviderResponse(SearchProviderAction action, string response)
        {
            body = Enum.GetName(typeof(SearchProviderAction), action) + ": " + response;
        }

        public SearchProviderResponse(SearchProviderResponseBody searchProviderResponseBody)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(searchProviderResponseBody, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }

            ResultCount = searchProviderResponseBody.dataObjects == null ? (int?)null : searchProviderResponseBody.dataObjects.Count();
            ResultTotal = searchProviderResponseBody.total;

            headers.Add("Cache-Control", "max-age=0, no-cache, must-revalidate");
        }

        public SearchProviderResponse(IEnumerable<ControlledVocabularyItem> items)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(items, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }

            headers.Add("Cache-Control", "max-age=0, no-cache, must-revalidate");
        }

        public SearchProviderResponse(IEnumerable<string> strs)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(strs, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }

            headers.Add("Cache-Control", "max-age=0, no-cache, must-revalidate");
        }

        public SearchProviderResponse(IEnumerable<Tuple<Guid, string, int>> strs)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(strs, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }

            headers.Add("Cache-Control", "max-age=0, no-cache, must-revalidate");
        }

        public SearchProviderResponse(Exception exception)
        {
            this.statusCode = 500;

            //while (exception != null)
            //{
            //    this.body += exception.Message;

            //    exception = exception.InnerException;
            //}

            this.body = exception.Message;

            headers.Add("Cache-Control", "max-age=0, no-cache, must-revalidate");
        }

        public static SearchProviderResponse GzipResponse(SearchProviderResponse response)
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

                    return new SearchProviderResponse(true, response.statusCode, outHeaders, outBody);
                }
            }
        }
    }

    public class SearchProviderResponseBody
    {
        public string Type => "SearchProviderResponseBody";

        public Guid silo { get; set; }
        public IEnumerable<DataObject> dataObjects { get; set; }
        public Guid id { get; set; }
        public int total { get; set; }
        public List<ControlledVocabularyItem> controlledVocabulary { get; set; }
        public List<PlatformWithDistributors> platforms { get; set; }

        public DataObjectStatus status { get; set; } = DataObjectStatus.Visible;

        public SearchProviderResponseBody(List<PlatformWithDistributors> results)
        {
            platforms = results;
        }

        public SearchProviderResponseBody(List<ControlledVocabularyItem> results)
        {
            controlledVocabulary = results;
        }

        public SearchProviderResponseBody(IEnumerable<DataObject> results)
        {
            silo = Guid.Empty;
            id = Guid.Empty;
            dataObjects = results;
        }

        public SearchProviderResponseBody(IEnumerable<DataObject> results, int count)
        {
            silo = Guid.Empty;
            id = Guid.Empty;
            dataObjects = results;
            total = count;
        }
    }
}
