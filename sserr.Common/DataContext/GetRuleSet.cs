using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public RuleSet GetRuleSet(Guid id)
        {
            return this.RuleSets.Include(e => e.rules).FirstOrDefault(c => c.id == id);
        }
    }
}
