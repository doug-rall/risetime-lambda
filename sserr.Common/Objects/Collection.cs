using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;

namespace sserr.Common
{
    public class Collection : IDataObject
    {
        public static Guid PublicSilo = new Guid("7817cbdf-1de3-47b5-a952-c189b4a3a071");

        public Guid silo { get; set; }
        public IList<DataObject> dataObjects { get; set; }
        public Guid id { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public IList<Field> fields { get; set; }

        public DataObjectStatus status { get; set; } = DataObjectStatus.Visible;

        public Collection()
        {
        }

        public Collection(Guid silo, Guid id, IEnumerable<Field> fields, IList<DataObject> dataObjects)
        {
            this.silo = silo;
            this.dataObjects = dataObjects;
            this.id = id;
            this.fields = fields.ToList();
        }

        public Collection(DataContext dataContext, ObjectType objectType)
        {
            this.id = Guid.NewGuid();
            var thisDataObject = new DataObject(this.id, objectType.id, new List<Field>());

            var fieldList = new List<Field>();

            foreach (var fType in objectType.fieldTypes)
            {
                fieldList.Add(new Field(dataContext, string.Empty, fType, thisDataObject));
            }

            fields = fieldList;
            thisDataObject.fields = fields;
        }

        public Collection(DataContext dataContext, ObjectType objectType, IEnumerable<FieldType> fieldTypes)
        {
            this.id = Guid.NewGuid();
            var thisDataObject = new DataObject(this.id, objectType.id, new List<Field>());

            var fieldList = new List<Field>();

            foreach (var fType in fieldTypes)
            {
                fieldList.Add(new Field(dataContext, string.Empty, fType, thisDataObject));
            }

            fields = fieldList;
            thisDataObject.fields = fields;
        }
    }
}
