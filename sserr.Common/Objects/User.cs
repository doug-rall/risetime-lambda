using Google.Protobuf.WellKnownTypes;
using sserr.Common.Objects;
using System;
using System.Collections.Generic;

namespace sserr.Common
{
    public class User
    {
        public string id { get; set; }
        public string name { get; set; }
        public string email { get; set; }

        public string username { get; set; }
        public List<Group> groups { get; set; }
        public DateTime? lastLogin { get; set; }
        public bool enabled { get; set; }
    }

    public class Group
    {
        public string name { get; set; }
        public bool disabled { get; set; }
        public List<Series> series { get; set; }

        public Group()
        {
        }

        public Group(string name)
        {
            this.name = name;
            this.disabled = false;
        }

        public Group(string name, bool disabled)
        {
            this.name = name;
            this.disabled = disabled;
        }

        public Group(string name, bool disabled, List<sserr.Common.Objects.Series> series)
        {
            this.name = name;
            this.disabled = disabled;
            this.series = series;
        }
    }



    public class IdentityAttribute
    {
        public string userId { get; set; }
        public string providerName { get; set; }
        public string providerType { get; set; }
        public string issuer { get; set; }
        public string primary { get; set; }
        public string dateCreated { get; set; }
    }
}
