using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace sserr.Common
{
    public enum FieldControlType
    {
        checkbox = 1,
        dropdown = 2,
        textarea = 3,
        textbox = 4,
        radio = 5,
        multiselect = 6,
        multicheckbox = 7,
        multiradio = 8,
        reference = 9,
        collectionreference = 10,
        identity = 11,
        compositeidentity = 12,
        segmentidentity = 13,
        episodeidentity = 14,
        lookup = 15,
        inlinemultiselect = 16,
        seriesidentity = 17,
        typeahead = 18,
        multidate = 19,
        referencedropdown = 20,
        query = 666,
        searchquery = 667,
        role = 668
    }

    public enum FieldTextBoxType
    {
        none = 0,
        date = 1,
        email = 2,
        number = 3,
        password = 4,
        text = 5,
        url = 6,
        phone = 7,
        ssn = 8,
        ein = 9,
        multi = 670
    }

    public enum DisabledStatus
    {
        Disabled = 1,
        NotDisabled = 0
    }

    public enum HiddenStatus
    {
        Hidden = 1,
        NotHidden = 0
    }

    public enum RequiredStatus
    {
        Required = 1,
        NotRequired = 0
    }

    public enum FullTextStatus
    {
        FullTextSearchable = 1,
        NotFullTextSearchable = 0
    }

    public enum ContractType
    {
        VideoParticipant = 0,
        AudioContributor = 1
    }

    public class FieldType
    {
        public Guid id { get; set; }
        public string key { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string templateGuid { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string label { get; set; }

        public DisabledStatus disabled { get; set; }
        public HiddenStatus hidden { get; set; }
        public RequiredStatus required { get; set; }
        public FullTextStatus fullTextSearchable { get; set; }
        public int order { get; set; }
        public FieldControlType controlType { get; set; }
        public FieldTextBoxType type { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public IEnumerable<KeyValuePair> options { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Guid? optionSet { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string pattern { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string inlineStyle { get; set; }

        [JsonIgnore]
        public int identity { get; set; }

        /*[JsonIgnore]
		public Guid? onInsertRuleSet { get; set; }

		[JsonIgnore]
		public Guid? onUpdateRuleSet { get; set; }*/

        [JsonIgnore]
        public string queryText { get; set; }

        [JsonIgnore]
        public int valueProtected { get; set; }

        public FieldType()
        {
        }

        public FieldType(DataContext dataContext, Guid id, string key, string label, bool required, bool fullTextSearchable, int order, FieldControlType controlType, FieldTextBoxType type, Guid? optionSetId, IList<KeyValuePair> options, string pattern, bool hidden = false, bool disabled = false, string templateGuid = null, string inlineStyle = null)
        {
            this.id = id;
            this.key = key;
            this.label = label;
            this.required = required ? RequiredStatus.Required : RequiredStatus.NotRequired;
            this.order = order;
            this.controlType = controlType;
            this.type = type;
            this.hidden = hidden ? HiddenStatus.Hidden : HiddenStatus.NotHidden;
            this.fullTextSearchable = fullTextSearchable ? FullTextStatus.FullTextSearchable : FullTextStatus.NotFullTextSearchable;
            this.optionSet = optionSetId;
            this.identity = 1;
            this.disabled = disabled ? DisabledStatus.Disabled : DisabledStatus.NotDisabled;
            this.templateGuid = templateGuid;
            this.inlineStyle = inlineStyle;

            if (options != null && options.Count > 0)
            {
                this.options = options;

                if (!this.optionSet.HasValue)
                {
                    this.optionSet = Guid.NewGuid();
                }

                foreach (var kvp in options)
                {
                    //dataContext.Options.Add(new KeyValuePair(this.optionSet.Value, kvp.key, kvp.value));
                    kvp.setId = this.optionSet.Value;
                }
            }

            this.pattern = pattern;
        }

        public static FieldType TextBox(DataContext dataContext, string key, string label, bool required, bool fullTextSearchable, int order = -1, FieldTextBoxType type = FieldTextBoxType.text, string regexPattern = null, bool hidden = false, bool disabled = false, string inlineStyle = null)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, required, fullTextSearchable, order, FieldControlType.textbox, type, null, new KeyValuePair[] { }, regexPattern, hidden, disabled, null, inlineStyle);
        }

        public static FieldType TextArea(DataContext dataContext, string key, string label, bool required, bool fullTextSearchable, int order = -1, bool hidden = false, bool disabled = false, string inlineStyle = null)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, required, fullTextSearchable, order, FieldControlType.textarea, FieldTextBoxType.none, null, new KeyValuePair[] { }, null, hidden, disabled, null, inlineStyle);
        }

        public static FieldType Radio(DataContext dataContext, string key, string label, bool required, int order = -1, bool hidden = false, bool disabled = false, string inlineStyle = null)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, required, false, order, FieldControlType.radio, FieldTextBoxType.none, null, new KeyValuePair[] { }, null, hidden, disabled, null, inlineStyle);
        }

        public static FieldType Checkbox(DataContext dataContext, string key, string label, bool required, int order = -1, bool hidden = false, bool disabled = false, string inlineStyle = null)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, required, false, order, FieldControlType.checkbox, FieldTextBoxType.none, null, new KeyValuePair[] { }, null, hidden, disabled, null, inlineStyle);
        }

        public static FieldType MultiSelect(DataContext dataContext, string key, string label, bool required, bool fullTextSearchable, Guid? optionSetId, IList<KeyValuePair> options, int order = -1, bool hidden = false, bool disabled = false, string inlineStyle = null)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, required, fullTextSearchable, order, FieldControlType.multiselect, FieldTextBoxType.none, optionSetId, options, null, hidden, disabled, null, inlineStyle);
        }

        public static FieldType MultiRadio(DataContext dataContext, string key, string label, bool required, Guid? optionSetId, IList<KeyValuePair> options, int order = -1, bool hidden = false, bool disabled = false, string inlineStyle = null)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, required, false, order, FieldControlType.multiradio, FieldTextBoxType.none, optionSetId, options, null, hidden, disabled, null, inlineStyle);
        }

        public static FieldType MultiCheckbox(DataContext dataContext, string key, string label, bool required, Guid? optionSetId, IList<KeyValuePair> options, int order = -1, bool hidden = false, bool disabled = false, string inlineStyle = null)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, required, false, order, FieldControlType.multicheckbox, FieldTextBoxType.none, optionSetId, options, null, hidden, disabled, null, inlineStyle);
        }

        public static FieldType Dropdown(DataContext dataContext, string key, string label, bool required, bool fullTextSearchable, Guid? optionSetId, IList<KeyValuePair> options, int order = -1, bool hidden = false, bool disabled = false, string inlineStyle = null)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, required, fullTextSearchable, order, FieldControlType.dropdown, FieldTextBoxType.none, optionSetId, options, null, hidden, disabled, null, inlineStyle);
        }

        public static FieldType Reference(DataContext dataContext, string key, string label, bool required, int depth, string templateGuid, int order = -1, bool hidden = false, bool disabled = false)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, required, false, order, FieldControlType.reference, (FieldTextBoxType)depth, null, new KeyValuePair[] { }, null, hidden, disabled, templateGuid);
        }

        public static FieldType Lookup(DataContext dataContext, string key, string label, bool required, int depth, string templateGuid, int order = -1, bool hidden = false, bool disabled = false)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, required, false, order, FieldControlType.lookup, FieldTextBoxType.none, null, new KeyValuePair[] { }, null, hidden, disabled, templateGuid);
        }

        public static FieldType CollectionReference(DataContext dataContext, string key, string label, bool required, int depth, string templateGuid, int order = -1, bool hidden = false, bool disabled = false)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, required, false, order, FieldControlType.collectionreference, (FieldTextBoxType)depth, null, new KeyValuePair[] { }, null, hidden, disabled, templateGuid);
        }

        public static FieldType Identity(DataContext dataContext, string key, string label, int depth, int order = -1, bool hidden = false, bool disabled = false, string inlineStyle = null)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, true, false, order, FieldControlType.identity, (FieldTextBoxType)depth, null, new KeyValuePair[] { }, null, hidden, disabled, null, inlineStyle);
        }

        public static FieldType CompositeIdentity(DataContext dataContext, string key, string label, string pattern, int order = -1, bool hidden = false, bool disabled = false, string inlineStyle = null)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, true, false, order, FieldControlType.compositeidentity, FieldTextBoxType.none, null, new KeyValuePair[] { }, null, hidden, disabled, null, inlineStyle);
        }

        public static FieldType SegmentIdentity(DataContext dataContext, string key, string label, int depth, int order = -1, bool hidden = false, bool disabled = false, string inlineStyle = null)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, true, false, order, FieldControlType.segmentidentity, FieldTextBoxType.none, null, new KeyValuePair[] { }, null, hidden, disabled, null, inlineStyle);
        }

        public static FieldType EpisodeIdentity(DataContext dataContext, string key, string label, int depth, int order = -1, bool hidden = false, bool disabled = false, string inlineStyle = null)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, true, false, order, FieldControlType.episodeidentity, FieldTextBoxType.none, null, new KeyValuePair[] { }, null, hidden, disabled, null, inlineStyle);
        }

        public static FieldType InlineMultiSelect(DataContext dataContext, string key, string label, bool required, bool fullTextSearchable, Guid? optionSetId, IList<KeyValuePair> options, int order = -1, bool hidden = false, bool disabled = false, string inlineStyle = null)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, required, fullTextSearchable, order, FieldControlType.inlinemultiselect, FieldTextBoxType.none, optionSetId, options, null, hidden, disabled, null, inlineStyle);
        }

        public static FieldType SeriesIdentity(DataContext dataContext, string key, string label, int depth, int order = -1, bool hidden = false, bool disabled = false, string inlineStyle = null)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, true, false, order, FieldControlType.seriesidentity, FieldTextBoxType.none, null, new KeyValuePair[] { }, null, hidden, disabled, null, inlineStyle);
        }

        public static FieldType Typeahead(DataContext dataContext, string key, string label, bool required, bool fullTextSearchable, int order = -1, FieldTextBoxType type = FieldTextBoxType.text, string regexPattern = null, bool hidden = false, bool disabled = false, string inlineStyle = null)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, required, fullTextSearchable, order, FieldControlType.typeahead, type, null, new KeyValuePair[] { }, regexPattern, hidden, disabled, null, inlineStyle);
        }

        public static FieldType MultiDate(DataContext dataContext, string key, string label, bool required, bool fullTextSearchable, int order = -1, string regexPattern = null, bool hidden = false, bool disabled = false, string inlineStyle = null)
        {
            return new FieldType(dataContext, Guid.NewGuid(), key, label, required, fullTextSearchable, order, FieldControlType.multidate, FieldTextBoxType.none, null, new KeyValuePair[] { }, regexPattern, hidden, disabled, null, inlineStyle);
        }
    }


    public class SearchFieldType
    {
        public Guid DataObjectTypeId { get; set; }
        public Guid id { get; set; }
        public string label { get; set; }
        public FieldControlType controlType { get; set; }
    }
}
