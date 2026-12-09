using System;
using System.Collections.Generic;

namespace sserr.Common
{
    public class RuleSet
    {
        public Guid id { get; set; }
        public IEnumerable<Rule> rules { get; set; }

        public RuleSet()
        {
        }

        public RuleSet(params Rule[] rules)
        {
            this.id = Guid.NewGuid();
            this.rules = rules;
        }
    }
}
