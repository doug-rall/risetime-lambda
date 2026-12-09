using System.Collections.Generic;

namespace sserr.Admin
{
    public class ReportGeneratorRequest
    {
        public AdminAction Action { get; }
        public Dictionary<string, string> Arguments { get; }

        public ReportGeneratorRequest(AdminAction action, Dictionary<string, string> args)
        {
            Action = action;
            Arguments = args;
        }
    }
}
