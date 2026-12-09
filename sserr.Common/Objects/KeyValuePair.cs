using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace sserr.Common
{
    public class KeyValuePair
    {
        [JsonIgnore]
        public Guid setId { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? order { get; set; }

        public int key { get; set; }
        public string value { get; set; }
        public string description { get; set; }

        public int isActive { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? optionKey { get; set; }

        // Hierarchy, populated only for taxonomy sets such as goals. Flat sets leave these null.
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

        public KeyValuePair()
        {
        }

        public KeyValuePair(int key, string value, int? order = null)
        {
            this.key = key;
            this.value = value;
            this.order = order;
        }

        public KeyValuePair(Guid setId, int key, string value, int? order = null)
        {
            this.setId = setId;
            this.key = key;
            this.value = value;
            this.order = order;
        }
    }

    public class OptionSet
    {
        public Guid id { get; set; }
        public IList<KeyValuePair> options { get; set; }

        public OptionSet()
        {
        }

        public OptionSet(params KeyValuePair[] keyValuePairs)
        {
            id = Guid.NewGuid();
            options = keyValuePairs;

            foreach (var option in options)
            {
                option.setId = this.id;
            }
        }

        public OptionSet(Guid id, params KeyValuePair[] keyValuePairs)
        {
            this.id = id;
            this.options = keyValuePairs;

            foreach (var option in options)
            {
                option.setId = this.id;
            }
        }
    }


    public class Role
    {
        public int id { get; set; }
        public string name { get; set; }
        public int isKeyCharacter { get; set; }
        public int isActive { get; set; }
        public int adHoc { get; set; }
    }
}
