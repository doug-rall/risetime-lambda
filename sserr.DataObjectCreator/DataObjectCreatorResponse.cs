using Amazon.CodePipeline;
using Amazon.CodePipeline.Model;
using Newtonsoft.Json;
using sserr.Common;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace sserr.DataObjectCreator
{
    public class DataObjectCreatorResponse
    {
        public bool isBase64Encoded { get; private set; } = false;
        public int statusCode { get; set; } = 200;
        public Dictionary<string, string> headers { get; } = new Dictionary<string, string>();
        public string body { get; }

        private DataObjectCreatorResponse(bool p_isBase64Encoded, int p_statusCode, Dictionary<string, string> p_headers, string p_body)
        {
            isBase64Encoded = p_isBase64Encoded;
            statusCode = p_statusCode;
            headers = p_headers;
            body = p_body;
        }

        public DataObjectCreatorResponse()
        {
            this.body = string.Empty;

            headers.Add("Cache-Control", "max-age=0, no-cache, must-revalidate");
        }

        public DataObjectCreatorResponse(System.Net.HttpStatusCode httpStatusCode)
        {
            statusCode = (int)httpStatusCode;
            body = string.Empty;
        }

        public DataObjectCreatorResponse(string response)
        {
            body = response == null ? string.Empty : response;
        }

        public DataObjectCreatorResponse(IEnumerable<Common.DeletionResult> drs)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(drs, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public DataObjectCreatorResponse(IEnumerable<Common.FunctionParticipantControl> pcs)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(pcs, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public DataObjectCreatorResponse(Common.ControlledVocabularyItem item)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(item, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public DataObjectCreatorResponse(IEnumerable<Common.ControlledVocabularyItem> items)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(items, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public DataObjectCreatorResponse(IEnumerable<Common.PublisherVocabularyItem> items)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(items, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        // A bulk upload reports back either what it created or, when the workbook was rejected,
        // the full list of row-level problems. Both are a successful HTTP response.
        public DataObjectCreatorResponse(Common.BulkUploadResult result)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(result, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }

            headers.Add("Cache-Control", "max-age=0, no-cache, must-revalidate");
        }

        public DataObjectCreatorResponse(DataObjectCreatorAction action, string response)
        {
            body = Enum.GetName(typeof(DataObjectCreatorAction), action) + ": " + response;
        }

        public DataObjectCreatorResponse(DataObjectCreatorResponseBody body, bool noCache = true)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(body, ms);
                this.body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }

            if (noCache)
            {
                headers.Add("Cache-Control", "max-age=0, no-cache, must-revalidate");
            }
        }

        public DataObjectCreatorResponse(Exception exception)
        {
            this.statusCode = 500;

            //while (exception != null)
            //{
            //    this.body += exception.Message + "\r\n" + exception.StackTrace;

            //    exception = exception.InnerException;
            //}

            this.body = exception.Message;

            headers.Add("Cache-Control", "max-age=0, no-cache, must-revalidate");
        }

        // 403 with a machine-readable code so the UI can tell "you may not edit this series" apart from
        // an expired session (which it also sees as 401/403 and answers by re-authenticating).
        public static DataObjectCreatorResponse Forbidden(string message)
        {
            var headers = new Dictionary<string, string>() { { "Cache-Control", "max-age=0, no-cache, must-revalidate" } };
            var body = JsonConvert.SerializeObject(new { code = "series_permission_denied", message = message });

            return new DataObjectCreatorResponse(false, (int)System.Net.HttpStatusCode.Forbidden, headers, body);
        }

        public static void PutJobSuccessResult(string selfTextResult)
        {
            var cp = new AmazonCodePipelineClient();
            cp.PutJobSuccessResultAsync(new PutJobSuccessResultRequest() { ExecutionDetails = new ExecutionDetails() { Summary = selfTextResult } });
        }

        public static DataObjectCreatorResponse GzipResponse(DataObjectCreatorResponse response)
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

                    return new DataObjectCreatorResponse(true, response.statusCode, outHeaders, outBody);
                }
            }
        }
    }

    public class DataObjectCreatorResponseBody
    {
        public string Type => "DataObjectCreatorResponseBody";

        public Guid SiloId { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public bool Valid { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string CollectionID { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public IEnumerable<DataObject> DataObject { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public IEnumerable<Collection> Collections { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string AssetId { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string Guild { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Summary Summary { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public IEnumerable<Role> Roles { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public IEnumerable<string> FunctionDescriptions { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public IEnumerable<PaycodeRelation> PaycodeRelations { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string Identity { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string CompositeIdentity { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public IEnumerable<ParticipantActivity> ParticipantActivities { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public IEnumerable<string> DataHeader { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public IEnumerable<IEnumerable<string>> DataRows { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<AdvancedSearchTerm> AdvancedSearchTerms { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<ControlledVocabularyItem> KeyValuePairs { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string Base64Bytes { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string ContentType { get; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<string> Ids { get; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string ProfileId { get; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string ContractsId { get; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string RepresentativesId { get; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<Guid> UpdatedGuids { get; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<DataContext.Split> Splits { get; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Guid ContributorCollectionId { get; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Guid SplitCollectionId { get; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string UseDefaultSplitsFormula { get; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int SortId { get; }

        public DataObjectCreatorResponseBody(Guid siloId, IEnumerable<DataObject> DataObjects)
        {
            this.DataObject = DataObjects;
            this.Collections = null;
            SiloId = siloId;
        }

        public DataObjectCreatorResponseBody(Guid siloId, IEnumerable<Collection> Collections)
        {
            this.DataObject = null;
            this.Collections = Collections;
            SiloId = siloId;
        }

        public DataObjectCreatorResponseBody(string guild)
        {
            Guild = guild;
        }

        public DataObjectCreatorResponseBody(List<DataContext.Split> splits)
        {
            Splits = splits;
        }

        public DataObjectCreatorResponseBody(Guid contributorCollectionId, Guid splitCollectionId, int sortId, bool useDefaultSplitsFormula = false)
        {
            ContributorCollectionId = contributorCollectionId;
            SplitCollectionId = splitCollectionId;
            SortId = sortId;
            UseDefaultSplitsFormula = useDefaultSplitsFormula.ToString();
        }

        public DataObjectCreatorResponseBody(List<Guid> updatedGuids)
        {
            UpdatedGuids = updatedGuids;
        }

        public DataObjectCreatorResponseBody(Guid siloId, string assetId)
        {
            SiloId = siloId;
            AssetId = assetId;
        }

        public DataObjectCreatorResponseBody(Guid siloId, Summary summary)
        {
            SiloId = siloId;
            Summary = summary;
        }

        public DataObjectCreatorResponseBody(Guid siloId, IEnumerable<Role> roles)
        {
            SiloId = siloId;
            Roles = roles;
        }

        public DataObjectCreatorResponseBody(Guid siloId, IEnumerable<string> functionDescriptions)
        {
            SiloId = siloId;
            FunctionDescriptions = functionDescriptions;
        }

        public DataObjectCreatorResponseBody(Guid siloId, List<ControlledVocabularyItem> kvps)
        {
            SiloId = siloId;
            KeyValuePairs = kvps;
        }

        public DataObjectCreatorResponseBody(Guid siloId, IEnumerable<PaycodeRelation> paycodeRelations)
        {
            SiloId = siloId;
            PaycodeRelations = paycodeRelations;
        }

        public DataObjectCreatorResponseBody(Guid siloId, string identity, string compositeIdentity)
        {
            SiloId = siloId;
            Identity = identity;
            CompositeIdentity = compositeIdentity;
        }

        public DataObjectCreatorResponseBody(Guid siloId, IEnumerable<ParticipantActivity> participantActivities)
        {
            SiloId = siloId;
            ParticipantActivities = participantActivities;
        }

        public DataObjectCreatorResponseBody(Guid siloId, IEnumerable<string> dataHeader, IEnumerable<IEnumerable<string>> dataRows)
        {
            SiloId = siloId;
            DataHeader = dataHeader;
            DataRows = dataRows;
        }

        public DataObjectCreatorResponseBody(List<AdvancedSearchTerm> terms)
        {
            AdvancedSearchTerms = terms;
        }

        public DataObjectCreatorResponseBody(List<string> ids)
        {
            Ids = ids;
        }

        public DataObjectCreatorResponseBody(bool valid, string collectionId)
        {
            Valid = valid;
            CollectionID = collectionId;
        }

        public DataObjectCreatorResponseBody(byte[] bytes, string contentType)
        {
            Base64Bytes = Convert.ToBase64String(bytes);
            ContentType = contentType;
        }

        public DataObjectCreatorResponseBody(string profileId, string contractsId, string representativesId)
        {
            ProfileId = profileId;
            ContractsId = contractsId;
            RepresentativesId = representativesId;
        }
    }
}
