using Newtonsoft.Json;
using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace sserr.Common
{
    public class Field
    {
        public virtual FieldType FieldType { get; set; }

        [JsonIgnore]
        public DataObject DataObject { get; set; }
        public Guid id { get; set; }

        /*[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
		public string label { get => FieldType.label; }

		public RequiredStatus required { get => FieldType.required; }
		public int order { get => FieldType.order; }
		public FieldControlType controlType { get => FieldType.controlType; }
		public FieldTextBoxType type { get => FieldType.type; }

		[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
		public IEnumerable<KeyValuePair> options { get => FieldType.options; }

		[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
		public string pattern { get => FieldType.pattern; }*/

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string value { get; set; }

        /*[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? int_value { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? int_value { get; set; }*/

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore /*, PropertyName = "value" */)]
        [NotMapped]
        public DataObject valueObject { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore /*, PropertyName = "value" */)]
        [NotMapped]
        public Collection valueCollection { get; set; }

        public Field()
        {
        }

        public Field(string value, FieldType fieldType, DataObject dataObject)
        {
            this.id = Guid.NewGuid();
            this.value = value;
            FieldType = fieldType;
            DataObject = dataObject;
        }

        public Field(string value, FieldType fieldType, DataObject dataObject, DataObject valueObject, Collection valueCollection)
        {
            this.id = Guid.NewGuid();
            this.value = value;
            FieldType = fieldType;
            DataObject = dataObject;
            this.valueObject = valueObject;
            this.valueCollection = valueCollection;
        }

        public Field(DataContext context, string value, FieldType fieldType, DataObject dataObject)
        {
            this.id = Guid.NewGuid();
            this.value = value;
            FieldType = fieldType;

            if (FieldType.optionSet.HasValue && FieldType.options == null)
            {
                FieldType.options = context.GetOptionSet(fieldType.optionSet.Value);
            }

            DataObject = dataObject;
        }
    }
}
