using System;
using System.Collections.Generic;

namespace sserr.DataImporter
{
    public enum DataMappingAction
    {
        Replace = 1,
        Merge = 2
    }

    public class DataMapping
    {
        public string InputFilename { get; set; }

        public string OutputFilename { get; set; }
        public string OutputDatabase { get; set; }

        public IEnumerable<SourceKVPMapping> SourceKVPMappings { get; set; }
        public IEnumerable<SourceObjectMapping> SourceObjectMappings { get; set; }

        public DataMapping()
        {
        }
    }

    public class SourceKVPMapping
    {
        public Guid OptionSetId { get; set; }
        public string SourceFilename { get; set; }
        public DataMappingAction DataMappingAction { get; set; }

        public int KeyColumn { get; set; }
        public int ValueColumn { get; set; }
    }

    public class SourceObjectMapping
    {
        public Guid OptionSetId { get; set; }
        public Guid ObjectTypeId { get; set; }
        public string SourceFilename { get; set; }
        public DataMappingAction DataMappingAction { get; set; }

        public IEnumerable<ObjectColumnMapping> ObjectColumnMappings { get; set; }
    }

    public class ObjectColumnMapping
    {
        public int ColumnNumber { get; set; }
        public Guid ColumnMapping { get; set; }
    }
}
