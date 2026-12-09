using System.Collections.Generic;

namespace sserr.Common
{
    // Payload for the atomic copy of an asset (a=upsert_asset_copy): the copied collections, the copied
    // intermediary records they hang off (e.g. a segment's roles record), and the new asset itself.
    // `parent` is the new asset; its series fields are what authorizes the whole write.
    public class AssetCopyUpsert
    {
        public List<Collection> collections { get; set; }
        public List<DataObject> dataObjects { get; set; }
        public DataObject parent { get; set; }
    }
}
