using System.Collections.Generic;

namespace sserr.ReportGenerator
{
    public class ReportGeneratorRequest
    {
        public ReportGeneratorAction Action { get; }
        public Dictionary<string, string> Arguments { get; }

        public ReportGeneratorRequest(ReportGeneratorAction action, Dictionary<string, string> args)
        {
            Action = action;
            Arguments = args;
        }
    }
}
