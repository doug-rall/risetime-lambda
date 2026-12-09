using System;
using System.Collections.Generic;

namespace sserr.Common.Objects
{
    public class Group
    {
        public Guid id { get; set; }

        public string name { get; set; }
        IEnumerable<GroupMember> Members { get; set; }

        public Group(string name)
        {
            this.name = name;

        }
    }

    public class GroupMember
    {
        public Guid id { get; set; }

        public GroupMember(string username)
        {
            this.id = Guid.NewGuid();
        }
    }
}
