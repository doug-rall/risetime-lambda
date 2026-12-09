using System.Collections.Generic;

namespace sserr.Common
{
    public class Summary
    {
        public Summary()
        {
        }

        public string Show { get; set; }
        public string Title { get; set; }
        public string Season { get; set; }
        public string Episode { get; set; }
        public string SegmentType { get; set; }
        public IList<string> Characters { get; set; }
        public IEnumerable<string> Goals { get; set; }
        public IEnumerable<string> Songs { get; set; }
        public IEnumerable<string> Keywords { get; set; }
        public string Director { get; set; }
        public IEnumerable<string> AssociateDirector { get; set; }
        public string Writer { get; set; }
        public IEnumerable<string> StageManager { get; set; }
        public int TotalParticipants { get; set; }
        public int UsageCount { get; set; }
        public int SeasonCount { get; set; }
        public string ProductionDate { get; set; }
        public string SAMId { get; set; }
        public string ProdNo { get; set; }
    }
}
