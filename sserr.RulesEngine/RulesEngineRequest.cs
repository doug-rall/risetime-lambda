using System.Collections.Generic;

namespace sserr.RulesEngine
{
    public class RulesEngineRequest
    {
        public RulesEngineAction Action { get; }
        public Dictionary<string, string> Arguments { get; }

        public RulesEngineRequest(RulesEngineAction action, Dictionary<string, string> args)
        {
            Action = action;
            Arguments = args;
        }
    }
}
