using System;
using System.Collections.Generic;

using System.IO;
using System.Reflection;
using System.Text;

namespace sserr.Common
{
    public class ContextSetupSet
    {
        public Version Version { get; set; }
        public IList<ObjectType> ObjectTypes { get; set; }
        public IList<RuleSet> RuleSets { get; set; }

        public ContextSetupSet(Version version, IList<ObjectType> objectTypes, IList<RuleSet> ruleSets)
        {
            Version = version;
            ObjectTypes = objectTypes;
            RuleSets = ruleSets;
        }

        public ContextSetupSet(DataContext context, string jsonString)
        {
            using (var ms = new System.IO.MemoryStream(Encoding.UTF8.GetBytes(jsonString)))
            {
                ms.Position = 0;

                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                var res = serializer.Deserialize<JsonContextSet>(ms);

                this.Version = new Version(res.Version.Major, res.Version.Minor);
                this.ObjectTypes = new List<ObjectType>();
                this.RuleSets = new List<RuleSet>();

                foreach (var ot in res.ObjectTypes)
                {
                    var fieldTypes = new List<FieldType>();

                    foreach (var ft in ot.FieldTypes)
                    {
                        switch (ft.Type)
                        {
                            case JsonContextFieldControlType.CheckBox:
                                {
                                    fieldTypes.Add(FieldType.Checkbox(context, ft.Key, ft.Label, ft.Required, ft.Order.HasValue ? ft.Order.Value : -1, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false, ft.InlineStyle));
                                    break;
                                }
                            case JsonContextFieldControlType.DropDown:
                                {
                                    fieldTypes.Add(FieldType.Dropdown(context, ft.Key, ft.Label, ft.Required, ft.FullTextSearchable.HasValue ? ft.FullTextSearchable.Value : false, ft.OptionSetId, convertOptions(ft.Options), ft.Order.HasValue ? ft.Order.Value : -1, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false, ft.InlineStyle));
                                    break;
                                }
                            case JsonContextFieldControlType.MultiCheckBox:
                                {
                                    fieldTypes.Add(FieldType.MultiCheckbox(context, ft.Key, ft.Label, ft.Required, ft.OptionSetId, convertOptions(ft.Options), ft.Order.HasValue ? ft.Order.Value : -1, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false, ft.InlineStyle));
                                    break;
                                }
                            case JsonContextFieldControlType.MultiRadio:
                                {
                                    fieldTypes.Add(FieldType.MultiRadio(context, ft.Key, ft.Label, ft.Required, ft.OptionSetId, convertOptions(ft.Options), ft.Order.HasValue ? ft.Order.Value : -1, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false, ft.InlineStyle));
                                    break;
                                }
                            case JsonContextFieldControlType.MultiSelect:
                                {
                                    fieldTypes.Add(FieldType.MultiSelect(context, ft.Key, ft.Label, ft.Required, ft.FullTextSearchable.HasValue ? ft.FullTextSearchable.Value : false, ft.OptionSetId, convertOptions(ft.Options), ft.Order.HasValue ? ft.Order.Value : -1, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false, ft.InlineStyle));
                                    break;
                                }
                            case JsonContextFieldControlType.Radio:
                                {
                                    fieldTypes.Add(FieldType.Radio(context, ft.Key, ft.Label, ft.Required, ft.Order.HasValue ? ft.Order.Value : -1, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false, ft.InlineStyle));
                                    break;
                                }
                            case JsonContextFieldControlType.TextArea:
                                {
                                    fieldTypes.Add(FieldType.TextArea(context, ft.Key, ft.Label, ft.Required, ft.FullTextSearchable.HasValue ? ft.FullTextSearchable.Value : false, ft.Order.HasValue ? ft.Order.Value : -1, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false, ft.InlineStyle));
                                    break;
                                }
                            case JsonContextFieldControlType.TextBox:
                                {
                                    fieldTypes.Add(FieldType.TextBox(context, ft.Key, ft.Label, ft.Required, ft.FullTextSearchable.HasValue ? ft.FullTextSearchable.Value : false, ft.Order.HasValue ? ft.Order.Value : -1, ft.TextBoxType.HasValue ? (FieldTextBoxType)ft.TextBoxType.Value : FieldTextBoxType.text, ft.Pattern, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false, ft.InlineStyle));
                                    break;
                                }
                            case JsonContextFieldControlType.Reference:
                                {
                                    fieldTypes.Add(FieldType.Reference(context, ft.Key, ft.Label, ft.Required, ft.TextBoxType.HasValue ? (int)ft.TextBoxType.Value : 0, ft.TemplateGuid, ft.Order.HasValue ? ft.Order.Value : -1, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false));
                                    break;
                                }
                            case JsonContextFieldControlType.Lookup:
                                {
                                    fieldTypes.Add(FieldType.Lookup(context, ft.Key, ft.Label, ft.Required, 0, ft.TemplateGuid, ft.Order.HasValue ? ft.Order.Value : -1, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false));
                                    break;
                                }
                            case JsonContextFieldControlType.CollectionReference:
                                {
                                    fieldTypes.Add(FieldType.CollectionReference(context, ft.Key, ft.Label, ft.Required, ft.TextBoxType.HasValue ? (int)ft.TextBoxType.Value : 0, ft.TemplateGuid, ft.Order.HasValue ? ft.Order.Value : -1, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false));
                                    break;
                                }
                            case JsonContextFieldControlType.Identity:
                                {
                                    fieldTypes.Add(FieldType.Identity(context, ft.Key, ft.Label, 0, ft.Order.HasValue ? ft.Order.Value : -1, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false, ft.InlineStyle));
                                    break;
                                }
                            case JsonContextFieldControlType.CompositeIdentity:
                                {
                                    fieldTypes.Add(FieldType.CompositeIdentity(context, ft.Key, ft.Label, ft.Pattern, ft.Order.HasValue ? ft.Order.Value : -1, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false, ft.InlineStyle));
                                    break;
                                }
                            case JsonContextFieldControlType.EpisodeIdentity:
                                {
                                    fieldTypes.Add(FieldType.EpisodeIdentity(context, ft.Key, ft.Label, 0, ft.Order.HasValue ? ft.Order.Value : -1, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false, ft.InlineStyle));
                                    break;
                                }
                            case JsonContextFieldControlType.SegmentIdentity:
                                {
                                    fieldTypes.Add(FieldType.SegmentIdentity(context, ft.Key, ft.Label, 0, ft.Order.HasValue ? ft.Order.Value : -1, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false, ft.InlineStyle));
                                    break;
                                }
                            case JsonContextFieldControlType.InlineMultiSelect:
                                {
                                    fieldTypes.Add(FieldType.InlineMultiSelect(context, ft.Key, ft.Label, ft.Required, ft.FullTextSearchable.HasValue ? ft.FullTextSearchable.Value : false, ft.OptionSetId, convertOptions(ft.Options), ft.Order.HasValue ? ft.Order.Value : -1, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false, ft.InlineStyle));
                                    break;
                                }
                            case JsonContextFieldControlType.SeriesIdentity:
                                {
                                    fieldTypes.Add(FieldType.SeriesIdentity(context, ft.Key, ft.Label, 0, ft.Order.HasValue ? ft.Order.Value : -1, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false, ft.InlineStyle));
                                    break;
                                }
                            case JsonContextFieldControlType.Typeahead:
                                {
                                    fieldTypes.Add(FieldType.Typeahead(context, ft.Key, ft.Label, ft.Required, ft.FullTextSearchable.HasValue ? ft.FullTextSearchable.Value : false, ft.Order.HasValue ? ft.Order.Value : -1, ft.TextBoxType.HasValue ? (FieldTextBoxType)ft.TextBoxType.Value : FieldTextBoxType.text, ft.Pattern, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false, ft.InlineStyle));
                                    break;
                                }
                            case JsonContextFieldControlType.MultiDate:
                                {
                                    fieldTypes.Add(FieldType.MultiDate(context, ft.Key, ft.Label, ft.Required, ft.FullTextSearchable.HasValue ? ft.FullTextSearchable.Value : false, ft.Order.HasValue ? ft.Order.Value : -1, ft.Pattern, ft.Hidden.HasValue ? ft.Hidden.Value : false, ft.Disabled.HasValue ? ft.Disabled.Value : false, ft.InlineStyle));
                                    break;
                                }
                        }
                    }

                    var newObjectType = new ObjectType(new Guid(ot.Id), fieldTypes);

                    this.ObjectTypes.Add(newObjectType);

                    if (ot.Collection != null && ot.Collection.Id != null)
                    {
                        var collectionType = new ObjectType(new Guid(ot.Collection.Id), newObjectType.id);

                        this.ObjectTypes.Add(collectionType);
                    }
                }
            }
        }

        private IList<KeyValuePair> convertOptions(IList<JsonContextKeyValuePair> options)
        {
            var retList = new List<KeyValuePair>();

            foreach (var kvp in options)
            {
                retList.Add(new KeyValuePair() { key = kvp.Key, value = kvp.Value });
            }

            return retList;
        }

        public static ContextSetupSet GetContextSetupSetFromResource(string resourceName)
        {
            if (_contextSetupSet == null)
            {
                var assembly = Assembly.GetExecutingAssembly();

                using (Stream stream = assembly.GetManifestResourceStream(resourceName))
                {
                    using (var ms = new MemoryStream())
                    {
                        stream.CopyTo(ms);
                        _contextSetupSet = new ContextSetupSet(null, Encoding.UTF8.GetString(ms.ToArray()));
                    }
                }
            }

            return _contextSetupSet;
        }

        private static ContextSetupSet _contextSetupSet;
        public static ContextSetupSet GetContextSetupSet(DataContext dataContext, string apiKey, string secretKey, string bucketName, string filename)
        {
            if (_contextSetupSet == null)
            {
                if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(secretKey) || string.IsNullOrWhiteSpace(bucketName) || string.IsNullOrWhiteSpace(filename))
                {
                    return GetContextSetupSetFromResource("sserr.Common.ContextSetup.json");
                }
                else
                {
                    var s3Client = new S3Client(apiKey, secretKey, bucketName);

                    var obj = s3Client.GetObject(filename);

                    obj.Wait();

                    using (var ms = new MemoryStream())
                    {
                        obj.Result.Item1.CopyTo(ms);
                        _contextSetupSet = new ContextSetupSet(dataContext, Encoding.UTF8.GetString(ms.ToArray()));
                    }
                }
            }

            return _contextSetupSet;
        }
    }

    public class JsonContextSetVersion
    {
        public int Major { get; set; }
        public int Minor { get; set; }
    }

    public class JsonContextObjectType
    {
        public string Id { get; set; }
        public JsonContextCollectionType Collection { get; set; }
        public IList<JsonContextFieldType> FieldTypes { get; set; }
        public string InlineStyle { get; set; }
    }

    public class JsonContextCollectionType
    {
        public string Id { get; set; }


    }

    public enum JsonContextFieldControlType
    {
        CheckBox = 1,
        DropDown = 2,
        TextArea = 3,
        TextBox = 4,
        Radio = 5,
        MultiSelect = 6,
        MultiCheckBox = 7,
        MultiRadio = 8,
        Reference = 9,
        CollectionReference = 10,
        Identity = 11,
        CompositeIdentity = 12,
        SegmentIdentity = 13,
        EpisodeIdentity = 14,
        Lookup = 15,
        InlineMultiSelect = 16,
        SeriesIdentity = 17,
        Typeahead = 18,
        MultiDate = 19
    }

    public enum JsonContextFieldTextBoxType
    {
        None = 0,
        Date = 1,
        Email = 2,
        Number = 3,
        Password = 4,
        Text = 5,
        Url = 6
    }

    public class JsonContextFieldType
    {
        public JsonContextFieldControlType Type { get; set; }
        public string Key { get; set; }
        public string Label { get; set; }
        public string TemplateGuid { get; set; }
        public bool Required { get; set; }
        public Guid? OptionSetId { get; set; }
        public IList<JsonContextKeyValuePair> Options { get; set; }
        public JsonContextFieldTextBoxType? TextBoxType { get; set; }
        public int? Order { get; set; }
        public bool? Hidden { get; set; }
        public bool? Disabled { get; set; }
        public bool? FullTextSearchable { get; set; }
        public string Pattern { get; set; }
        public string InlineStyle { get; set; }
    }

    public class JsonContextKeyValuePair
    {
        public int Key { get; set; }
        public string Value { get; set; }
    }

    public class JsonRuleSet
    {

    }

    public class JsonDataObject
    {
        public Guid Id { get; set; }
        public IList<Field> Fields { get; set; }
        public DataObjectStatus? Status { get; set; }
    }

    public class JsonCollection
    {
        public Guid Silo { get; set; }

        public Guid Id { get; set; }
        public IList<Field> Fields { get; set; }

        public IList<DataObject> DataObjects { get; set; }

        public DataObjectStatus? Status { get; set; }
    }

    public class JsonContextSet
    {
        public JsonContextSetVersion Version { get; set; }
        public IList<JsonContextObjectType> ObjectTypes { get; set; }
        public IList<JsonRuleSet> RuleSets { get; set; }

        public IList<JsonDataObject> DataObjects { get; set; }
        public IList<JsonCollection> Collections { get; set; }
    }
}
