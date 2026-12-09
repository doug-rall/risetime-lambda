using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace sserr.Common
{
    public class ParticipantControls
    {
        public Guid seriesId { get; set; }
        public List<FunctionParticipantControl> functions { get; set; }
    }

    public class FunctionParticipantControl
    {
        public int function { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public bool isWgaWriter { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string name { get; set; }
        public List<GuildParticipantControl> guilds { get; set; }
    }

    public class GuildParticipantControl
    {
        public int guild { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string name { get; set; }
        public List<RateParticipantControl> rates { get; set; }
    }


    public class RateParticipantControl
    {
        public int rate { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string name { get; set; }
        public int paycode { get; set; }
        public List<PerfParticipantControl> perfs { get; set; }
    }

    public class PerfParticipantControl
    {
        public int perf { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string name { get; set; }
    }
}
