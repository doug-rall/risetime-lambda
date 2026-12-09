using System;
using System.Collections.Generic;

namespace sserr.RulesEngine
{
    public class RulesEngineResponse
    {
        public bool isBase64Encoded => false;
        public int statusCode => 200;
        public Dictionary<string, string> headers => new Dictionary<string, string>();
        public string body { get; }

        public RulesEngineResponse()
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(new RulesEngineResponseBody(), ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public RulesEngineResponse(RulesEngineAction action, string response)
        {
            body = Enum.GetName(typeof(RulesEngineAction), action) + ": " + response;
        }
    }

    public class RulesEngineResponseBody
    {
        public string Type => "RulesEngineResponseBody";
    }
}
