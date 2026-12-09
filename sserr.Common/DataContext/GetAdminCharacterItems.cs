using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public IEnumerable<AdminCharacterItem> GetAdminCharacterItems()
        {
            var query = string.Format(@"SELECT UNHEX(REPLACE( UUID(), '-', '' )) AS `id`, id as `characterid`, name as `name`, isKeyCharacter as `isKeyCharacter`, isActive as `isActive` FROM `Roles` WHERE `isNonCharacter` = 0 AND `adHoc` = 0 ORDER BY name");

            return AdminCharacterItems.FromSqlRaw(query).ToList();
        }
    }
}
