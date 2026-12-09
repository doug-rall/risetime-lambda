using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace sserr.Common
{
    public class LogEntry
    {
        [JsonIgnore]
        public Guid id { get; set; }
        public string source { get; set; }
        public string userAgent { get; set; }
        public string exceptionmessage { get; set; }
        public string stacktrace { get; set; }
        [JsonIgnore]
        public DateTime created { get; set; }
        [JsonIgnore]
        public string email { get; set; }

        public LogEntry()
        {
        }

        // Browser stack frames carry the page URL, and the page URL carries the user's sign-in token.
        private static readonly Regex TokenInUrl = new Regex(@"(id_token=)[^&\s)""'\\]+", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static string RemoveToken(string text)
        {
            return string.IsNullOrEmpty(text) ? text : TokenInUrl.Replace(text, "$1[redacted]");
        }

        public LogEntry(string source, string userAgent, string exceptionmessage, string stacktrace, string email)
        {
            id = Guid.NewGuid();
            this.source = source;
            this.userAgent = userAgent;
            this.exceptionmessage = RemoveToken(exceptionmessage);
            this.stacktrace = RemoveToken(stacktrace);
            created = DateTime.UtcNow;
            this.email = email;
        }
    }

    public class Talent
    {
        public string TalentGuid { get; set; }
        public string ParticipantGuid { get; set; }
        public Guid CollectionId { get; set; }
        public Guid CollectionSilo { get; set; }
        public string Function { get; set; }
        public string Publisher { get; set; }
        public string Guild { get; set; }
        public int Season { get; set; }
        public string SeriesGuid { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string FullName { get; set; }
        public string ParticipantId { get; set; }
        public string Status { get; set; }
        public string ContractGuid { get; set; }
        public string FriendlyName { get; set; }
    }

    public class PaycodeRelation
    {
        [JsonIgnore]
        public Guid id { get; set; }
        public string PerformanceClass { get; set; }
        public string PayCode { get; set; }
    }

    public class FunctionDescription
    {
        [JsonIgnore]
        public Guid id { get; set; }
        public string FunctionsDesc { get; set; }
    }

    public class AdvancedSearchTerm
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public int SearchId { get; set; }
        public int DataType { get; set; }
        public string ControlType { get; set; }
        public string SetId { get; set; }
        public List<string> Options { get; set; }
    }

    public class ControlledVocabulary
    {
        [JsonIgnore]
        public Guid id { get; set; }

        public Guid setId { get; set; }
        public string title { get; set; }
        public Guid fieldTypeId { get; set; }
    }

    public class PublisherVocabularyItem
    {
        public Guid setId { get; set; }
        public int order { get; set; }
        public int key { get; set; }
        public string value { get; set; }
        public string title { get; set; }
        public Guid fieldTypeId { get; set; }
        public string description { get; set; }
        public int isActive { get; set; }
        public List<ControlledVocabularyItem> societies { get; set; }
    }

    public class FunctionVocabularyItem
    {
        public Guid setId { get; set; }
        public int order { get; set; }
        public int key { get; set; }
        public string value { get; set; }
        public string title { get; set; }
        public Guid fieldTypeId { get; set; }
        public string description { get; set; }
        public int isActive { get; set; }
        public List<int> associations { get; set; }
    }

    // Not mapped as an entity: ControlledVocabularyItem and TaxonomyVocabularyItem each map these
    // columns separately (no table-per-hierarchy), so FromSql queries only need the columns of the
    // type they read into.
    public abstract class VocabularyItemBase
    {
        [JsonIgnore]
        public Guid id { get; set; }

        public Guid setId { get; set; }
        public int order { get; set; }
        public int key { get; set; }
        public string value { get; set; }
        public string title { get; set; }
        public Guid fieldTypeId { get; set; }
        public string description { get; set; }
        public int isActive { get; set; }
    }

    // Flat vocabulary item for the ad hoc queries (publishers, guilds, functions, ...).
    public class ControlledVocabularyItem : VocabularyItemBase
    {
    }

    // Vocabulary item for the admin screens, which also edit hierarchical taxonomy sets such as goals.
    // Flat sets leave the hierarchy members null.
    public class TaxonomyVocabularyItem : VocabularyItemBase
    {
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? parentKey { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string code { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string pathLabel { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string formerLabel { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? isHistoric { get; set; }
    }

    public class AdminCharacterItem
    {
        [JsonIgnore]
        public Guid id { get; set; }

        public int characterid { get; set; }
        public string name { get; set; }
        public int isKeyCharacter { get; set; }
        public int isActive { get; set; }
    }

    public class EpisodeIdentity
    {
        public int series { get; set; }
        public int season { get; set; }
        public int production_type_id { get; set; }
        public int identity { get; set; }
    }

    public class SegmentIdentity
    {
        public int series { get; set; }
        public int season { get; set; }
        public int identity { get; set; }
    }

    public class ParticipantActivity
    {
        public string segmentGuid { get; set; }

        public string date { get; set; }
        public string series { get; set; }
        public int season { get; set; }
        public int item { get; set; }
        public string segmentType { get; set; }
        public string title { get; set; }
        public string role { get; set; }
        public string elapsedTime { get; set; }
    }

    public class SegmentByAudio
    {
        public string lastModified { get; set; }
        public string status { get; set; }
        public string goals { get; set; }
        public string notes { get; set; }
        public string series { get; set; }
        public string seasonCount { get; set; }
        public string audio { get; set; }
        public string segmentType { get; set; }
        public string synopsis { get; set; }
        public string usageCount { get; set; }
        public string season { get; set; }
        public string writer { get; set; }
        public string hasMusic { get; set; }
        public string keywords { get; set; }
        public string language { get; set; }
        public string roles { get; set; }
        public string prodDate { get; set; }
        public string hasSong { get; set; }
        public string elapsedTime { get; set; }
        public string hasHomeVideo { get; set; }
        public string id { get; set; }
        public string summary { get; set; }
        public string title { get; set; }
        public string itemNo { get; set; }
    }

    public class EpisodeBySegment
    {
        public string collectionType { get; set; }
        public string distribution { get; set; }
        public string id { get; set; }
        public string keywords { get; set; }
        public string language { get; set; }
        public string lastModified { get; set; }
        public string notes { get; set; }
        public string numberOfSegments { get; set; }
        public string prodStatus { get; set; }
        public string productionType { get; set; }
        public string rundown { get; set; }
        public string season { get; set; }
        public string series { get; set; }
        public string showNumber { get; set; }
        public string summary { get; set; }
        public string synopsis { get; set; }
        public string theme { get; set; }
        public string title { get; set; }
        public string totalElapsedTime { get; set; }
    }

    public class AssetPackageAssets
    {
        public List<Guid> videos { get; set; }
        public List<Guid> episodes { get; set; }
    }
}
