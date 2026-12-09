using System;
using System.Collections.Generic;

namespace sserr.Common
{
    public class SqlResults
    {
        public Guid id;
        public SqlRow header { get; }
        public IEnumerable<SqlRow> rows { get; }

        public SqlResults(Guid id, SqlRow header, IEnumerable<SqlRow> rows)
        {
            this.id = id;
            this.header = header;
            this.rows = rows;
        }
    }

    public class SqlRow
    {
        public Guid id;
        public IEnumerable<string> columns { get; }
    }

    public class ParticipantGuild
    {
        public Guid id { get; set; }

        public string PARTICIPANT_ID { get; set; }

        public string GUILD { get; set; }

        public string FUNCTIONS { get; set; }

        public string MULTIPLE_GUILDS { get; set; }
    }
}
