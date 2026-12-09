using System;
using System.Collections.Generic;
using System.Linq;

namespace sserr.Common
{
    public enum DataObjectStatus
    {
        Visible = 1,
        Hidden = 2
    }

    public interface IDataObject
    {
        Guid id { get; }
        IList<Field> fields { get; }
        DataObjectStatus status { get; }

    }

    public class DataObject : IDataObject
    {
        public Guid id { get; set; }
        public Guid templateId { get; set; }
        public IList<Field> fields { get; set; }
        public DataObjectStatus status { get; set; } = DataObjectStatus.Visible;

        public string CreatedBy { get; set; }
        public DateTime? Created { get; set; }

        public string ModifiedBy { get; set; }
        public DateTime? Modified { get; set; }

        public DataObject()
        {
        }

        public DataObject(Guid id, Guid templateId, IList<Field> fields)
        {
            this.id = id;
            this.templateId = templateId;
            this.fields = fields;
        }

        public DataObject(DataContext dataContext, ObjectType objectType)
        {
            this.id = Guid.NewGuid();
            this.templateId = objectType.id;

            var fieldList = new List<Field>();

            foreach (var fType in objectType.fieldTypes)
            {
                fieldList.Add(new Field(dataContext, string.Empty, fType, this));
            }

            fields = fieldList;
        }

        public static IDataObject Clone(DataContext context, IDataObject dataObject, Guid templateId)
        {
            var newId = Guid.NewGuid();
            if (dataObject is DataObject)
            {
                var newDo = new DataObject(newId, ((DataObject)dataObject).templateId, new List<Field>());
                newDo.fields = ((DataObject)dataObject).fields.Select(e => new Field(e.value, e.FieldType, newDo, e.valueObject, e.valueCollection)).ToList();

                return newDo;
            }
            else if (dataObject is Collection)
            {
                var coll = dataObject as Collection;
                return new Collection(coll.silo, newId, coll.fields, coll.dataObjects);
            }
            else
            {
                throw new NotImplementedException();
            }
        }
    }
}
