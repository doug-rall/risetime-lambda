using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace sserr.Common
{
    public partial class DataContext
    {
        public List<User> GetLastLogins(IEnumerable<string> emails)
        {
            var lastLogins = this.LastLogins.Where(ll => emails.Contains(ll.email));

            if (lastLogins != null && lastLogins.Count() > 0)
            {
                return lastLogins.Select(ll => new User()
                {
                    lastLogin = ll.date,
                    email = ll.email
                }).ToList();
            }

            return new List<User>();
        }
    }
}
