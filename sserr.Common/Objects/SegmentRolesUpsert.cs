using System.Collections.Generic;

namespace sserr.Common
{
    // Composite payload for the atomic segment-roles save (a=upsert_segment_roles).
    // `segment` is optional: it is only sent when the segment's roles reference itself
    // changed (i.e. the segment did not previously have a roles record).
    // A single add/edit sends `collection`; Import Participants sends `collections`
    // (key characters and additional roles together). Either form may be used.
    public class SegmentRolesUpsert
    {
        public Collection collection { get; set; }
        public List<Collection> collections { get; set; }
        public DataObject roles { get; set; }
        public DataObject segment { get; set; }
    }
}
