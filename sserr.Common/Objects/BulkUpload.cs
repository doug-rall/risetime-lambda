using System;
using System.Collections.Generic;
using System.Linq;

namespace sserr.Common
{
    public enum BulkUploadKind
    {
        Segment = 1,
        Collection = 2
    }

    // How a spreadsheet cell is turned into a Field value.
    public enum BulkUploadValueKind
    {
        Text = 0,
        Integer,
        YesNo,              // YES/NO -> "true"/"false"
        ElapsedTime,        // Excel time serial or hh:mm:ss -> "HH:mm:ss"
        Date,               // Excel date serial or M/d/yyyy -> "yyyy-MM-dd"
        ControlledVocab,    // label -> KeyValuePair.key
        ControlledVocabList,// comma separated labels -> "[1,2]"
        SeriesRef,          // series name -> Series DataObject guid
        DistributorRef,     // distributor name -> Distributor DataObject guid
        Participants,       // newline separated "NAME / Character-or-Role"
        Generated,          // system assigned (item numbers); never read from the sheet
        Spacer              // deliberately blank column, carried so column letters line up
    }

    // Which record a column contributes to. A single spreadsheet row can build several
    // linked records (an Episode plus its first Distribution and Version, for example).
    public enum BulkUploadTarget
    {
        Segment = 0,
        Goal,
        RoleKeyCharacters,
        RoleAdditional,
        Episode,
        Distribution,
        Version,
        None
    }

    // What the text after "/" in a talent cell means. Characters and roles both live in the
    // Roles table and are stored in the participant container's "character" field - the column
    // the Segment screen labels "Role" - and are told apart by Roles.isNonCharacter. Functions
    // come from the Function controlled vocabulary instead.
    public enum BulkUploadQualifier
    {
        None = 0,
        Character,
        Role,
        Function
    }

    // Section of the intro sheet an instruction cell links back to.
    public enum BulkUploadIntroSection
    {
        None = 0,
        Guidance,
        Types
    }

    public class BulkUploadColumn
    {
        // Header shown on row 2 of the METADATA sheet. Also the key the parser matches on,
        // so that inserting or reordering columns in a filled-in workbook stays safe.
        public string Header { get; set; }

        // Guidance shown on row 3, mirroring the original Sesame Workshop workbooks.
        public string Instruction { get; set; }

        public BulkUploadTarget Target { get; set; }

        // FieldTypes.key on the target object type. Null for Spacer/Generated columns.
        public string FieldKey { get; set; }

        public BulkUploadValueKind ValueKind { get; set; }

        public bool Required { get; set; }

        // For Participants columns: what the text after "/" is looked up as.
        public BulkUploadQualifier Qualifier { get; set; }

        // The participant container field the qualifier is stored in.
        public string ParticipantQualifierFieldKey
        {
            get { return Qualifier == BulkUploadQualifier.Function ? "function" : "character"; }
        }

        // Filled by Risetime or by an SW producer rather than by whoever completes the sheet.
        // Shaded on the METADATA tab so the column reads as "not yours to type into".
        public bool Reserved { get; set; }

        // Key of the column this one copies. The template writes a formula so the value appears
        // as the source column is filled in, rather than asking for the same answer twice.
        public string MirrorsColumnKey { get; set; }

        // Where the instruction cell should take the reader on the intro sheet. Guidance links
        // land on IntroGuidanceLabel's row when it is set, and on the guidance banner otherwise.
        public BulkUploadIntroSection IntroSection { get; set; }

        public string IntroGuidanceLabel { get; set; }

        // Which occurrence of this header the column is, counting from 0. The collection sheet
        // carries "Language" twice - once for the collection, once for its distribution - so a
        // header on its own is not a unique identifier.
        public int Occurrence { get; set; }

        // Unique identity for the column, used everywhere a lookup would otherwise collide.
        public string Key
        {
            get { return Occurrence == 0 ? Header : Header + "#" + Occurrence; }
        }

        // How the column is named back to the user in an error report. Defaults to the header,
        // and is qualified when the same header appears more than once.
        public string DisplayName { get; set; }

        public BulkUploadColumn(string header, BulkUploadTarget target, string fieldKey, BulkUploadValueKind valueKind, string instruction = null, bool required = false, BulkUploadQualifier qualifier = BulkUploadQualifier.None)
        {
            Header = header;
            Target = target;
            FieldKey = fieldKey;
            ValueKind = valueKind;
            Instruction = instruction;
            Required = required;
            Qualifier = qualifier;
        }
    }

    public class BulkUploadGuidanceRow
    {
        public string Label { get; set; }
        public string Guidance { get; set; }
        public string Example { get; set; }

        public BulkUploadGuidanceRow(string label, string guidance, string example = null)
        {
            Label = label;
            Guidance = guidance;
            Example = example;
        }
    }

    // One entry of a curated vocabulary: the KeyValuePair.key the value must resolve to, plus
    // the label the template offers for it.
    public class BulkUploadVocabularyEntry
    {
        public string Key { get; set; }
        public string Label { get; set; }

        public BulkUploadVocabularyEntry(string key, string label)
        {
            Key = key;
            Label = label;
        }
    }

    public class BulkUploadSpec
    {
        public BulkUploadKind Kind { get; set; }
        public string FileName { get; set; }
        public string IntroSheetName { get; set; }
        public string MetadataSheetName { get; set; }
        public string Title { get; set; }
        public string Purpose { get; set; }
        public string TitleBackgroundColor { get; set; }
        public string BackgroundColor { get; set; }
        public List<BulkUploadGuidanceRow> Guidance { get; set; }
        public string TypesHeading { get; set; }
        public List<BulkUploadGuidanceRow> Types { get; set; }

        // Shown once alongside the whole types list, for a list whose entries carry no
        // description of their own.
        public string TypesNote { get; set; }
        public List<BulkUploadColumn> Columns { get; set; }

        // Column key -> the only vocabulary entries the template offers for it. Some vocabularies
        // have grown well past what a producer should be asked to choose from, so the template
        // narrows them to a curated set. Entries the live vocabulary does not carry are skipped,
        // which keeps an environment that is missing values usable.
        public Dictionary<string, List<BulkUploadVocabularyEntry>> CuratedVocabularies { get; set; }
            = new Dictionary<string, List<BulkUploadVocabularyEntry>>(StringComparer.OrdinalIgnoreCase);

        // Row 1 group banners, keyed by the column index (0 based) they start at.
        public Dictionary<int, string> GroupHeaders { get; set; }

        // Data begins on row 4: row 1 group banners, row 2 headers, row 3 instructions.
        public const int HeaderRow = 2;
        public const int InstructionRow = 3;
        public const int FirstDataRow = 4;

        public static BulkUploadSpec For(BulkUploadKind kind)
        {
            var spec = kind == BulkUploadKind.Segment ? Segment() : Collection();

            spec.resolveDuplicateHeaders();

            return spec;
        }

        // Numbers repeated headers so each column keeps a unique key, and qualifies the name the
        // user sees with the section the column sits in.
        private void resolveDuplicateHeaders()
        {
            var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            for (var i = 0; i < Columns.Count; i++)
            {
                var column = Columns[i];

                if (column.ValueKind == BulkUploadValueKind.Spacer || string.IsNullOrEmpty(column.Header))
                {
                    continue;
                }

                int count;
                seen.TryGetValue(column.Header, out count);

                column.Occurrence = count;
                seen[column.Header] = count + 1;

                column.DisplayName = column.Header;
            }

            foreach (var group in Columns.Where(e => !string.IsNullOrEmpty(e.Header)).GroupBy(e => e.Header, StringComparer.OrdinalIgnoreCase))
            {
                if (group.Count() < 2)
                {
                    continue;
                }

                foreach (var column in group)
                {
                    column.DisplayName = column.Header + " (" + groupHeaderFor(Columns.IndexOf(column)) + ")";
                }
            }
        }

        // The row 1 banner covering a column, e.g. "DISTRIBUTION METADATA".
        private string groupHeaderFor(int columnIndex)
        {
            var banner = GroupHeaders
                .Where(e => e.Key <= columnIndex)
                .OrderByDescending(e => e.Key)
                .Select(e => e.Value)
                .FirstOrDefault();

            if (string.IsNullOrEmpty(banner))
            {
                return "column " + (columnIndex + 1);
            }

            // "COLLECTION METADATA" -> "Collection"
            var words = banner.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var word = words.Length > 0 ? words[0] : banner;

            return word.Substring(0, 1).ToUpperInvariant() + word.Substring(1).ToLowerInvariant();
        }

        private static BulkUploadSpec Segment()
        {
            return new BulkUploadSpec
            {
                Kind = BulkUploadKind.Segment,
                FileName = "SAM_Segment Asset Spreadsheet.xlsx",
                IntroSheetName = "SEGMENT INTRO",
                MetadataSheetName = "METADATA",
                Title = "SEGMENT ASSET SPREADSHEET",
                Purpose = "This Asset Spreadsheet is a required deliverable for Sesame Workshop productions. It is for NEW ASSETS ONLY. Please do not list any reused or library segments on this sheet.",
                TitleBackgroundColor = "#FFC000",
                BackgroundColor = "#FFFFCC",
                GroupHeaders = new Dictionary<int, string>
                {
                    { 0, "SEGMENT METADATA" },
                    { 20, "GOALS" },
                    { 21, "TALENT" }
                },
                Guidance = new List<BulkUploadGuidanceRow>
                {
                    new BulkUploadGuidanceRow("SEGMENT TITLES", "FUNDER and/or INITIATIVE and/or SERIES:  ASSET NAME - LANGUAGE", "RWANDA HOMES & COMMUNITIES: CAREGIVER VIDEO 5: SHARED RESPONSIBILITY - KINYARWANDA"),
                    new BulkUploadGuidanceRow(null, "Always include the language in the title to act as a failsafe in case the language field is blank or mislabeled. This is not just for dubbed videos, because the original language of a Sesame segment is not always English.", "ABBOTT SPECIAL - FINALE ONLY - PORTUGUESE"),
                    new BulkUploadGuidanceRow(null, "Always use full words, no abbreviations. (The exception is a funder such as LEGO or PNC where that would be the search term).", "PLAY TO LEARN instead of PTL"),
                    new BulkUploadGuidanceRow(null, "If you have a funder, it is preferred to include this in the title, the funder dropdown, AND the keywords field.", "METLIFE: ELMO EXPLAINS KINDNESS"),
                    new BulkUploadGuidanceRow("ALTERNATE TITLES", "For Segments that might have a different user-facing title on a distribution platform, such as YouTube, please include that title in either the summary field or the alternate title field. Alternate Title is also used for translations.", null),
                    new BulkUploadGuidanceRow("VERSIONS", "If there are different versions of the same Segment with accessibilty features (such as descriptive audio or subtitles), please include this information in the segment title, after language. This is in addition to the notes field.", "TEACHING SMARTER: LEARNING IN CRISIS - ENGLISH - CAPTIONED")
                },
                TypesHeading = "SEGMENT TYPES",
                Types = new List<BulkUploadGuidanceRow>(),
                TypesNote = "These are the most common and preferred segment types.\nIf you feel your asset type is not listed here, please contact SW Producer for additional options.",
                CuratedVocabularies = new Dictionary<string, List<BulkUploadVocabularyEntry>>(StringComparer.OrdinalIgnoreCase)
                {
                    {
                        "Segment Type", new List<BulkUploadVocabularyEntry>
                        {
                            new BulkUploadVocabularyEntry("3", "ANIMATION"),
                            new BulkUploadVocabularyEntry("114", "AUDIO"),
                            new BulkUploadVocabularyEntry("122", "BEHIND THE SCENES"),
                            new BulkUploadVocabularyEntry("66", "CREDITS"),
                            new BulkUploadVocabularyEntry("12", "LIVE ACTION FILM"),
                            new BulkUploadVocabularyEntry("26", "MUPPETS"),
                            new BulkUploadVocabularyEntry("98", "OUTREACH"),
                            new BulkUploadVocabularyEntry("112", "PODCAST"),
                            new BulkUploadVocabularyEntry("85", "PROMO"),
                            new BulkUploadVocabularyEntry("110", "PSA"),
                            new BulkUploadVocabularyEntry("28", "REMOTE"),
                            new BulkUploadVocabularyEntry("76", "SHOW CLOSE"),
                            new BulkUploadVocabularyEntry("75", "SHOW OPEN"),
                            new BulkUploadVocabularyEntry("88", "SONG"),
                            new BulkUploadVocabularyEntry("34", "SPECIAL"),
                            new BulkUploadVocabularyEntry("54", "STUDIO"),
                            new BulkUploadVocabularyEntry("138", "TRANSITION"),
                            new BulkUploadVocabularyEntry("79", "WRAP AROUND")
                        }
                    }
                },
                Columns = new List<BulkUploadColumn>
                {
                    new BulkUploadColumn("Segment Type", BulkUploadTarget.Segment, "segmentType", BulkUploadValueKind.ControlledVocab, "Select from dropdown; types listed on Segment Intro Tab", true) { IntroSection = BulkUploadIntroSection.Types },
                    new BulkUploadColumn("Series", BulkUploadTarget.Segment, "series", BulkUploadValueKind.SeriesRef, "Existing or added by Risetime Admin", true),
                    new BulkUploadColumn("Season", BulkUploadTarget.Segment, "season", BulkUploadValueKind.Integer, "Number preferred for episodic series; otherwise use year", true),
                    new BulkUploadColumn("Item Number", BulkUploadTarget.Segment, "itemNo", BulkUploadValueKind.Generated, "Automatically generated") { Reserved = true },
                    new BulkUploadColumn("Segment Title", BulkUploadTarget.Segment, "title", BulkUploadValueKind.Text, "Guidance on Segment Intro Tab", true) { IntroSection = BulkUploadIntroSection.Guidance, IntroGuidanceLabel = "SEGMENT TITLES" },
                    new BulkUploadColumn("Script Number", BulkUploadTarget.Segment, "scriptNo", BulkUploadValueKind.Text, "If applicable"),
                    new BulkUploadColumn("Language", BulkUploadTarget.Segment, "language", BulkUploadValueKind.ControlledVocab, "Existing or added by Risetime Admin"),
                    new BulkUploadColumn("Alternate Title", BulkUploadTarget.Segment, "alternateTitle", BulkUploadValueKind.Text, "Such as translation, if applicable"),
                    new BulkUploadColumn("Elapsed Time", BulkUploadTarget.Segment, "elapsedTime", BulkUploadValueKind.ElapsedTime, "00:00:00 format"),
                    new BulkUploadColumn("Music", BulkUploadTarget.Segment, "hasMusic", BulkUploadValueKind.YesNo, "Does asset contain music? Y/N"),
                    new BulkUploadColumn("Song", BulkUploadTarget.Segment, "hasSong", BulkUploadValueKind.YesNo, "Does asset contain song with lyrics? Y/N"),
                    new BulkUploadColumn("Production Date", BulkUploadTarget.Segment, "prodDate", BulkUploadValueKind.Date, "M/DD/YYYY format"),
                    new BulkUploadColumn("Keywords", BulkUploadTarget.Segment, "keywords", BulkUploadValueKind.Text, "Separate by commas"),
                    new BulkUploadColumn("Synopsis", BulkUploadTarget.Segment, "synopsis", BulkUploadValueKind.Text, "Narrative description of segment"),
                    new BulkUploadColumn("Summary", BulkUploadTarget.Segment, "summary", BulkUploadValueKind.Text, "Description of the purpose or usage of segment"),
                    new BulkUploadColumn("Notes", BulkUploadTarget.Segment, "notes", BulkUploadValueKind.Text, "Accessibility, audio, graphic, format, or tech notes"),
                    new BulkUploadColumn("Country", BulkUploadTarget.Segment, "country", BulkUploadValueKind.ControlledVocab, "Country where asset was produced"),
                    new BulkUploadColumn("Company", BulkUploadTarget.Segment, "company", BulkUploadValueKind.Text, "Production Company that produced asset"),
                    new BulkUploadColumn("Funders", BulkUploadTarget.Segment, "funder", BulkUploadValueKind.ControlledVocabList, "SW Producer to fill") { Reserved = true },
                    new BulkUploadColumn("Legal Notes", BulkUploadTarget.Segment, "legalNotes", BulkUploadValueKind.Text, "SW Producer to fill") { Reserved = true },
                    new BulkUploadColumn("Goals", BulkUploadTarget.Goal, "taxonomyGoals", BulkUploadValueKind.ControlledVocabList, "From script, as approved by Education Lead. Separate by commas. Where a goal name appears more than once in the taxonomy, give the full path (Mathematics > Numbers > Number Skills > Counting) or the goal code"),
                    new BulkUploadColumn("Muppet Characters", BulkUploadTarget.RoleKeyCharacters, null, BulkUploadValueKind.Participants, "List all Muppet talent including key characters, right hands, assists, VO (NAME/Character)", false, BulkUploadQualifier.Character),
                    new BulkUploadColumn("Human Talent", BulkUploadTarget.RoleAdditional, null, BulkUploadValueKind.Participants, "List all Human talent including children and VO (NAME/Character)", false, BulkUploadQualifier.Character),
                    new BulkUploadColumn("Directors/Stage Managers", BulkUploadTarget.RoleAdditional, null, BulkUploadValueKind.Participants, "List all Directors, ADs, Stage Managers (NAME/Role)", false, BulkUploadQualifier.Role),
                    new BulkUploadColumn("Writers", BulkUploadTarget.RoleAdditional, null, BulkUploadValueKind.Participants, "List all Writers (NAME/Role)", false, BulkUploadQualifier.Role)
                }
            };
        }

        private static BulkUploadSpec Collection()
        {
            return new BulkUploadSpec
            {
                Kind = BulkUploadKind.Collection,
                FileName = "SAM_Collection Asset Spreadsheet.xlsx",
                IntroSheetName = "COLLECTION INTRO",
                MetadataSheetName = "METADATA",
                Title = "COLLECTION ASSET SPREADSHEET",
                Purpose = "This Asset Spreadsheet is a required deliverable for Sesame Workshop productions. Each collection must have a first distribution, so Distribution Metadata is also collected on the Metadata tab.",
                TitleBackgroundColor = "#92D050",
                BackgroundColor = "#CCFFCC",
                GroupHeaders = new Dictionary<int, string>
                {
                    { 0, "COLLECTION METADATA" },
                    { 13, "DISTRIBUTION METADATA" }
                },
                Guidance = new List<BulkUploadGuidanceRow>
                {
                    new BulkUploadGuidanceRow("TITLE STRUCTURE", "FUNDER and/or INITIATIVE and/or SERIES: ASSET NAME - LANGUAGE", "AHLAN SIMSIM OUTREACH: HEALTHY HABITS - ARABIC"),
                    new BulkUploadGuidanceRow(null, "If an episode does not have a name, please use the series, season, and episode number in the title.", "BAGHCH-E-SIMSIM: SEASON 5: EPISODE 2 - DARI"),
                    new BulkUploadGuidanceRow(null, "Always include the language in the title to act as a failsafe in case the language field is blank or mislabeled. Dubbed versions should be managed by creating Distributions.", "ELMO'S WORLD NEWS - GLOBAL VERSION - PASHTO"),
                    new BulkUploadGuidanceRow(null, "Always use full words, no abbreviations. (The exception is a funder such as LEGO or PNC where that would be the search term).", "PLAY TO LEARN instead of PTL"),
                    new BulkUploadGuidanceRow(null, "If you have a funder, it is preferred to include this in the title, the funder dropdown, AND the keywords field.", null),
                    new BulkUploadGuidanceRow("ALTERNATE TITLES", "For Collections that might have a different user-facing title on a distribution platform, such as a compilation on YouTube, please include that title in the summary field.", null),
                    new BulkUploadGuidanceRow("VERSIONS", "If there are different versions of the same Collection with accessibilty features (such as descriptive audio or subtitles), please create a new Distribution and note these features in the tech notes.", null)
                },
                TypesHeading = "COLLECTION TYPES",
                Types = new List<BulkUploadGuidanceRow>
                {
                    new BulkUploadGuidanceRow("ASSET PACKAGE", "A type of collection where individual segments are sent as a group for broadcast, streaming, digital, or direct services"),
                    new BulkUploadGuidanceRow("AUDIO PODCAST", "Podcast episodes only"),
                    new BulkUploadGuidanceRow("COMPILATION", "A type of collection where segments are compiled into one file without narrative structure, most often for streaming or digital (such as a 1-hour YouTube compilation)"),
                    new BulkUploadGuidanceRow("EPISODE", "A type of collection where segments are edited together into one file with narrative structure, most often for broadcast or streaming. This also includes \"Specials\" and \"one-offs.\""),
                    new BulkUploadGuidanceRow("HOME VIDEO", "Video release (traditionally DVD or VHS); rarely used going forward")
                },
                Columns = new List<BulkUploadColumn>
                {
                    new BulkUploadColumn("Collection Type", BulkUploadTarget.Episode, "collectionType", BulkUploadValueKind.ControlledVocab, "Select from dropdown; Descriptions on Collection Intro Tab", true) { IntroSection = BulkUploadIntroSection.Types },
                    new BulkUploadColumn("Series", BulkUploadTarget.Episode, "series", BulkUploadValueKind.SeriesRef, "Existing or added by Risetime Admin", true),
                    new BulkUploadColumn("Season", BulkUploadTarget.Episode, "season", BulkUploadValueKind.Integer, "Number preferred for episodic series; otherwise use year", true),
                    new BulkUploadColumn("Episode Number", BulkUploadTarget.Episode, "showNumber", BulkUploadValueKind.Text, "Broadcast order preferred if possible/applicable", true),
                    new BulkUploadColumn("Title", BulkUploadTarget.Episode, "title", BulkUploadValueKind.Text, "Guidance on Collection Intro Tab", true) { IntroSection = BulkUploadIntroSection.Guidance, IntroGuidanceLabel = "TITLE STRUCTURE" },
                    new BulkUploadColumn("Language", BulkUploadTarget.Episode, "language", BulkUploadValueKind.ControlledVocab, "Existing or added by Risetime Admin"),
                    new BulkUploadColumn("Keywords", BulkUploadTarget.Episode, "keywords", BulkUploadValueKind.Text, "Separate by commas"),
                    new BulkUploadColumn("Synopsis", BulkUploadTarget.Episode, "synopsis", BulkUploadValueKind.Text, "Narrative description of collection"),
                    new BulkUploadColumn("Summary", BulkUploadTarget.Episode, "summary", BulkUploadValueKind.Text, "Description of the purpose or usage of collection"),
                    new BulkUploadColumn("Notes", BulkUploadTarget.Episode, "notes", BulkUploadValueKind.Text, "Accessibility, audio, graphic, format, tech notes"),
                    new BulkUploadColumn("Legal Notes", BulkUploadTarget.Episode, "legalNotes", BulkUploadValueKind.Text, "SW Producer to fill") { Reserved = true },
                    new BulkUploadColumn("Funders", BulkUploadTarget.Episode, "funder", BulkUploadValueKind.ControlledVocabList, "SW Producer to fill") { Reserved = true },
                    new BulkUploadColumn(string.Empty, BulkUploadTarget.None, null, BulkUploadValueKind.Spacer),
                    new BulkUploadColumn("Distribution Type", BulkUploadTarget.Distribution, "distributionType", BulkUploadValueKind.ControlledVocab, "Same as Collection Type (0 until filled)", true) { MirrorsColumnKey = "Collection Type" },
                    new BulkUploadColumn("Platform", BulkUploadTarget.Distribution, "platform", BulkUploadValueKind.ControlledVocab, "Select from dropdown", true),
                    new BulkUploadColumn("Distributor", BulkUploadTarget.Distribution, "distributor", BulkUploadValueKind.DistributorRef, "SW Producer to fill") { Reserved = true },
                    new BulkUploadColumn("Language", BulkUploadTarget.Version, "languages", BulkUploadValueKind.ControlledVocabList, "For first Distribution, same as Collection"),
                    new BulkUploadColumn("Tech Notes", BulkUploadTarget.Version, "techNotes", BulkUploadValueKind.Text),
                    new BulkUploadColumn("Package Title", BulkUploadTarget.Distribution, "packageTitle", BulkUploadValueKind.Text, "If Distribution Type is Asset Package")
                }
            };
        }
    }

    public class BulkUploadError
    {
        // 1 based worksheet row, so the message points at what the user sees in Excel.
        public int Row { get; set; }
        public string Column { get; set; }
        public string Value { get; set; }
        public string Message { get; set; }

        public BulkUploadError(int row, string column, string value, string message)
        {
            Row = row;
            Column = column;
            Value = value;
            Message = message;
        }

        public override string ToString()
        {
            return string.IsNullOrEmpty(Column)
                ? string.Format("Row {0}: {1}", Row, Message)
                : string.Format("Row {0}, {1}: {2}", Row, Column, Message);
        }
    }

    public class BulkUploadResult
    {
        public bool Committed { get; set; }
        public int RowsRead { get; set; }
        public int SegmentsCreated { get; set; }
        public int SeasonsCreated { get; set; }
        public int EpisodesCreated { get; set; }
        public int DistributionsCreated { get; set; }
        public int VersionsCreated { get; set; }

        // Identities assigned to the created records, in sheet order, so the user can find them.
        public List<string> CreatedIdentities { get; set; } = new List<string>();
        public List<BulkUploadError> Errors { get; set; } = new List<BulkUploadError>();

        public bool HasErrors { get { return Errors != null && Errors.Any(); } }
    }
}
