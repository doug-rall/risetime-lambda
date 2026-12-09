using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace sserr.Common
{
    public class ObjectType
    {
        public Guid id { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public IEnumerable<FieldType> fieldTypes { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Guid collectionChildType { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string inlineStyle { get; set; }

        /*[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
		public Guid onGetRuleSet { get; set; }

		[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
		public Guid onCreateRuleSet { get; set; }

		[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
		public Guid onCloneRuleSet { get; set; }

		[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
		public Guid onInsertRuleSet { get; set; }

		[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
		public Guid onUpdateRuleSet { get; set; }*/




        public ObjectType()
        {
        }

        public ObjectType(Guid id, IEnumerable<FieldType> fieldTypes)
        {
            this.id = id;
            this.fieldTypes = fieldTypes;
        }

        public ObjectType(params FieldType[] fieldTypes)
        {
            this.id = Guid.NewGuid();
            this.fieldTypes = fieldTypes;
        }

        public ObjectType(Guid id, Guid childTypeId, IEnumerable<FieldType> fieldTypes = null)
        {
            //var obj = new ObjectType();
            this.id = id;
            this.fieldTypes = fieldTypes;
            this.collectionChildType = childTypeId;
        }
    }
}
