using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<Role> GetRoles(string term, bool includeKeyCharacters, bool includeNonKeyCharacters)
        {
            if (includeKeyCharacters && includeNonKeyCharacters)
            {
                return this.Roles.Where(e => e.name.Contains(term) && e.isActive == 1 && e.adHoc == 0);
            }
            else if (includeKeyCharacters)
            {
                return this.Roles.Where(e => e.name.Contains(term) && e.isKeyCharacter != 0 && e.isActive == 1 && e.adHoc == 0);
            }
            else if (includeNonKeyCharacters)
            {
                return this.Roles.Where(e => e.name.Contains(term) && e.isKeyCharacter == 0 && e.isActive == 1 && e.adHoc == 0);
            }
            else
            {
                return new Role[] { };
            }
        }
    }
}
