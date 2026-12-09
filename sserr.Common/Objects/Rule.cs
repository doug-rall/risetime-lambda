using System;
namespace sserr.Common
{
    public class Rule
    {
        public Guid id { get; set; }
        public string memberName { get; set; }
        public string operation { get; set; }
        public string targetValue { get; set; }

        public Rule(string memberName, string operation, string targetValue)
        {
            this.id = Guid.NewGuid();
            this.memberName = memberName;
            this.operation = operation;
            this.targetValue = targetValue;
        }
    }
}
