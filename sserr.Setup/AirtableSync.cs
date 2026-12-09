using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace sserr.Setup
{
    /// <summary>
    /// Pulls the goal and language taxonomies from Airtable and turns them into the change scripts the
    /// importers already produce, for the nightly sync.
    ///
    /// Usage: sserr.Setup sync-airtable &lt;output dir&gt; [--from-json &lt;dir of saved API pages&gt;]
    ///
    /// Environment (live mode):
    ///   AIRTABLE_PAT              personal access token (read-only is enough)
    ///   AIRTABLE_BASE_ID          the base
    ///   AIRTABLE_GOALS_TABLE      goals table id
    ///   AIRTABLE_LANGUAGES_TABLE  languages table id
    ///   AIRTABLE_MIN_GOALS / AIRTABLE_MIN_LANGUAGES   refuse to continue below these counts (default 1000 / 100)
    ///
    /// Airtable returns at most 100 records a page and an `offset` token while there are more; every page is
    /// followed until the token is gone. Nothing is written unless BOTH tables came back complete, so a failed
    /// or truncated fetch can never retire half the taxonomy.
    ///
    /// Output: airtable_goals.csv, airtable_languages.csv (the files the importers read), goals_taxonomy.sql,
    /// languages_sync.sql (node steps only), and sync_summary.txt.
    /// </summary>
    public static class AirtableSync
    {
        // "No Goal Identified" (code 0000) is deliberately not part of the taxonomy.
        private static readonly HashSet<string> ExcludedGoalRecords = new HashSet<string>(StringComparer.Ordinal) { "recNRRxGJK4jHnFGq" };
        private const string ExcludedGoalCode = "0000";

        private const int PageSize = 100;
        private const int MaxPages = 500;
        private const int MaxAttempts = 6;
        private const int MaxTableRestarts = 2;

        private static readonly int[] LevelNumbers = { 1, 2, 3, 4, 5, 6, 7, 8 };

        public class Rec
        {
            public string Id { get; set; }
            public Dictionary<string, JsonElement> Fields { get; set; } = new Dictionary<string, JsonElement>();
        }

        public static void Run(string[] args)
        {
            if (args.Length < 2)
            {
                Console.Error.WriteLine("usage: sserr.Setup sync-airtable <output dir> [--from-json <dir>]");
                Environment.Exit(1);
            }

            var outDir = args[1];
            var fromJsonIndex = Array.IndexOf(args, "--from-json");
            var fromJson = fromJsonIndex > 0 && fromJsonIndex + 1 < args.Length ? args[fromJsonIndex + 1] : null;

            Directory.CreateDirectory(outDir);

            List<Rec> goals;
            List<Rec> languages;

            if (fromJson != null)
            {
                goals = ReadSavedPages(fromJson, "goals");
                languages = ReadSavedPages(fromJson, "languages");
            }
            else
            {
                var pat = Require("AIRTABLE_PAT");
                var baseId = Require("AIRTABLE_BASE_ID");

                using (var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) })
                {
                    http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pat);

                    goals = FetchAll(http, baseId, Require("AIRTABLE_GOALS_TABLE"));
                    languages = FetchAll(http, baseId, Require("AIRTABLE_LANGUAGES_TABLE"));
                }
            }

            var goalRows = BuildGoalRows(goals, out var excluded);
            var languageRows = BuildLanguageRows(languages);

            var minGoals = IntEnv("AIRTABLE_MIN_GOALS", 1000);
            var minLanguages = IntEnv("AIRTABLE_MIN_LANGUAGES", 100);

            if (goalRows.Count < minGoals)
            {
                Fail("goals: only {0} usable records, expected at least {1}. Nothing written.", goalRows.Count, minGoals);
            }

            if (languageRows.Count < minLanguages)
            {
                Fail("languages: only {0} usable records, expected at least {1}. Nothing written.", languageRows.Count, minLanguages);
            }

            var goalsCsv = Path.Combine(outDir, "airtable_goals.csv");
            var languagesCsv = Path.Combine(outDir, "airtable_languages.csv");

            WriteGoalsCsv(goalsCsv, goalRows);
            WriteLanguagesCsv(languagesCsv, languageRows);

            GoalTaxonomyImporter.Run(new[] { "import-goals", goalsCsv, Path.Combine(outDir, "goals_sync.sql"), "--sync-only" });
            LanguageTaxonomyImporter.Run(new[] { "import-languages", languagesCsv, Path.Combine(outDir, "languages_sync.sql"), "--sync-only" });

            var summary = new StringBuilder();
            summary.AppendLine("airtable sync " + DateTime.UtcNow.ToString("u"));
            summary.AppendLine("goal records fetched      : " + goals.Count);
            summary.AppendLine("goal rows used            : " + goalRows.Count + " (" + excluded + " excluded: No Goal Identified)");
            summary.AppendLine("language records fetched  : " + languages.Count);
            summary.AppendLine("language rows used        : " + languageRows.Count);
            File.WriteAllText(Path.Combine(outDir, "sync_summary.txt"), summary.ToString(), new UTF8Encoding(false));

            Console.WriteLine();
            Console.Write(summary);
        }

        // ---- fetching -------------------------------------------------------------------------

        public static List<Rec> FetchAll(HttpClient http, string baseId, string tableId)
        {
            for (var restart = 0; restart <= MaxTableRestarts; restart++)
            {
                var records = new List<Rec>();
                var seen = new HashSet<string>(StringComparer.Ordinal);
                string offset = null;
                var pages = 0;
                var restartTable = false;

                do
                {
                    if (++pages > MaxPages)
                    {
                        throw new InvalidOperationException("table " + tableId + ": more than " + MaxPages + " pages, giving up");
                    }

                    var url = "https://api.airtable.com/v0/" + baseId + "/" + tableId + "?pageSize=" + PageSize
                        + (offset == null ? "" : "&offset=" + Uri.EscapeDataString(offset));

                    var page = GetPage(http, url, out var invalidOffset);

                    if (invalidOffset)
                    {
                        // The token expires if a run is slow; the only safe answer is to start the table over.
                        Console.Error.WriteLine("table {0}: offset rejected on page {1}, restarting the table", tableId, pages);
                        restartTable = true;

                        break;
                    }

                    foreach (var record in page.Records)
                    {
                        // A record edited mid-run can show up on two pages; the id is the identity.
                        if (seen.Add(record.Id))
                        {
                            records.Add(record);
                        }
                    }

                    offset = page.Offset;

                    Thread.Sleep(250); // Airtable allows 5 requests a second per base
                }
                while (offset != null);

                if (!restartTable)
                {
                    Console.WriteLine("table {0}: {1} records in {2} pages", tableId, records.Count, pages);

                    return records;
                }
            }

            throw new InvalidOperationException("table " + tableId + ": offset kept expiring, giving up");
        }

        public class Page
        {
            public List<Rec> Records { get; set; } = new List<Rec>();
            public string Offset { get; set; }
        }

        private static Page GetPage(HttpClient http, string url, out bool invalidOffset)
        {
            invalidOffset = false;

            for (var attempt = 1; ; attempt++)
            {
                HttpResponseMessage response = null;
                string body = null;

                try
                {
                    response = http.GetAsync(url).GetAwaiter().GetResult();
                    body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                }
                catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
                {
                    if (attempt >= MaxAttempts)
                    {
                        throw;
                    }

                    Console.Error.WriteLine("request failed ({0}), retry {1}", ex.Message, attempt);
                    Thread.Sleep(TimeSpan.FromSeconds(Math.Pow(2, attempt)));

                    continue;
                }

                if (response.IsSuccessStatusCode)
                {
                    return ParsePage(body);
                }

                if ((int)response.StatusCode == 422 && body.Contains("INVALID_OFFSET"))
                {
                    invalidOffset = true;

                    return null;
                }

                var retryable = (int)response.StatusCode == 429 || (int)response.StatusCode >= 500;

                if (!retryable || attempt >= MaxAttempts)
                {
                    // The body names the problem (bad token, wrong table id); it never contains the token.
                    throw new InvalidOperationException("Airtable returned " + (int)response.StatusCode + " " + response.StatusCode + ": " + body);
                }

                // 429 means the per-base limit was hit; Airtable asks for 30 seconds.
                var wait = (int)response.StatusCode == 429 ? 30 : (int)Math.Pow(2, attempt);

                Console.Error.WriteLine("Airtable returned {0}, waiting {1}s (retry {2})", (int)response.StatusCode, wait, attempt);
                Thread.Sleep(TimeSpan.FromSeconds(wait));
            }
        }

        public static Page ParsePage(string json)
        {
            using (var doc = JsonDocument.Parse(json))
            {
                var page = new Page();
                var root = doc.RootElement;

                if (root.TryGetProperty("offset", out var offset) && offset.ValueKind == JsonValueKind.String)
                {
                    page.Offset = offset.GetString();
                }

                foreach (var element in root.GetProperty("records").EnumerateArray())
                {
                    var record = new Rec { Id = element.GetProperty("id").GetString() };

                    if (element.TryGetProperty("fields", out var fields))
                    {
                        foreach (var field in fields.EnumerateObject())
                        {
                            record.Fields[field.Name] = field.Value.Clone();
                        }
                    }

                    page.Records.Add(record);
                }

                return page;
            }
        }

        // Saved responses (docs/airtable api responses): goals.json, goals2.json ... goals15.json, languages.json, languages2.json.
        public static List<Rec> ReadSavedPages(string dir, string prefix)
        {
            var files = Directory.GetFiles(dir, prefix + "*.json")
                .Where(f => Regex.IsMatch(Path.GetFileNameWithoutExtension(f), "^" + prefix + "[0-9]*$"))
                .OrderBy(f => int.TryParse(Regex.Match(Path.GetFileNameWithoutExtension(f), "[0-9]+$").Value, out var n) ? n : 1)
                .ToList();

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var records = new List<Rec>();

            foreach (var file in files)
            {
                foreach (var record in ParsePage(File.ReadAllText(file, Encoding.UTF8)).Records)
                {
                    if (seen.Add(record.Id))
                    {
                        records.Add(record);
                    }
                }
            }

            return records;
        }

        // ---- field helpers --------------------------------------------------------------------

        private static string Text(Rec record, string field)
        {
            if (!record.Fields.TryGetValue(field, out var value))
            {
                return null;
            }

            switch (value.ValueKind)
            {
                case JsonValueKind.String:
                    return value.GetString();
                case JsonValueKind.Number:
                    return value.GetRawText();
                case JsonValueKind.Array:
                    return string.Join(" | ", value.EnumerateArray().Select(e => e.ValueKind == JsonValueKind.String ? e.GetString() : e.GetRawText()));
                default:
                    return null;
            }
        }

        private static List<string> Links(Rec record, string field)
        {
            if (!record.Fields.TryGetValue(field, out var value) || value.ValueKind != JsonValueKind.Array)
            {
                return new List<string>();
            }

            return value.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()).ToList();
        }

        // ---- goals ----------------------------------------------------------------------------

        public class GoalRow
        {
            public string PreferredLabel { get; set; }
            public string GoalCode { get; set; }
            public string GoalStatus { get; set; }
            public string RecordId { get; set; }
        }

        public static List<GoalRow> BuildGoalRows(IList<Rec> records, out int excluded)
        {
            var rows = new List<GoalRow>();
            excluded = 0;

            foreach (var record in records)
            {
                var code = (Text(record, "Goal Code") ?? string.Empty).Trim();

                if (code.Length == 0)
                {
                    continue;
                }

                if (ExcludedGoalRecords.Contains(record.Id) || GoalTaxonomyImporter.normalizeCode(code) == ExcludedGoalCode)
                {
                    excluded++;

                    continue;
                }

                var label = (Text(record, "Preferred Label") ?? string.Empty).Trim();

                if (label.Length == 0)
                {
                    throw new InvalidOperationException("goal record " + record.Id + " (" + code + ") has no Preferred Label; refusing to sync");
                }

                rows.Add(new GoalRow
                {
                    PreferredLabel = label,
                    GoalCode = code,
                    GoalStatus = (Text(record, "Goal Status") ?? string.Empty).Trim(),
                    RecordId = record.Id
                });
            }

            return rows;
        }

        private static void WriteGoalsCsv(string path, IList<GoalRow> rows)
        {
            var lines = new List<string> { Csv("preferred_label", "goal_code", "goal_status", "record_id") };
            lines.AddRange(rows.Select(r => Csv(r.PreferredLabel, r.GoalCode, r.GoalStatus, r.RecordId)));

            File.WriteAllText(path, string.Join(Environment.NewLine, lines) + Environment.NewLine, new UTF8Encoding(true));
        }

        private static string Csv(params string[] fields)
        {
            var special = new[] { ',', '"', (char)13, (char)10 };
            return string.Join(",", fields.Select(f =>
                f == null ? "" : (f.IndexOfAny(special) >= 0 ? "\"" + f.Replace("\"", "\"\"") + "\"" : f)));
        }

        // ---- languages ------------------------------------------------------------------------

        public class LanguageRow
        {
            public string RecordId { get; set; }
            public string PreferredLabel { get; set; }
            public string ParentLabel { get; set; }
            public string Code { get; set; }
            public string Endonym { get; set; }
            public string LmtUid { get; set; }
            public string AltLabels { get; set; }
        }

        public static List<LanguageRow> BuildLanguageRows(IList<Rec> records)
        {
            var labels = records.ToDictionary(r => r.Id, r => (Text(r, "Preferred Label") ?? string.Empty).Trim(), StringComparer.Ordinal);
            var rows = new List<LanguageRow>();

            foreach (var record in records)
            {
                var label = labels[record.Id];

                if (label.Length == 0)
                {
                    throw new InvalidOperationException("language record " + record.Id + " has no Preferred Label; refusing to sync");
                }

                // "Level 1" .. "Level n" each link to one record; the deepest level is the record itself and the
                // one above it is its parent.
                var path = LevelNumbers.Select(n => Links(record, "Level " + n).FirstOrDefault()).Where(id => id != null).ToList();

                string parentLabel = null;

                if (path.Count > 1)
                {
                    var parentId = path[path.Count - 2];

                    if (!labels.TryGetValue(parentId, out parentLabel))
                    {
                        throw new InvalidOperationException("language record " + record.Id + " (" + label + ") points at parent " + parentId + ", which is not in the table; refusing to sync");
                    }
                }

                rows.Add(new LanguageRow
                {
                    RecordId = record.Id,
                    PreferredLabel = label,
                    ParentLabel = parentLabel,
                    Code = Text(record, "ISO 639-BCP 47 Code"),
                    Endonym = Text(record, "Endonym"),
                    LmtUid = Text(record, "LMT UID"),
                    AltLabels = Text(record, "Alternative Labels")
                });
            }

            return rows
                .OrderBy(r => r.ParentLabel == null ? r.PreferredLabel : r.ParentLabel, StringComparer.OrdinalIgnoreCase)
                .ThenBy(r => r.ParentLabel == null ? 0 : 1)
                .ThenBy(r => r.PreferredLabel, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static void WriteLanguagesCsv(string path, IList<LanguageRow> rows)
        {
            var lines = new List<string> { Csv("row", "record_id", "preferred_label", "parent_label", "bcp47_code", "endonym", "lmt_uid", "alt_labels", "source_terms") };
            var number = 0;

            // Source terms only helped match legacy free text during the one-time backfill, so the column stays empty.
            lines.AddRange(rows.Select(r => Csv((++number).ToString(), r.RecordId, r.PreferredLabel, r.ParentLabel, r.Code, r.Endonym, r.LmtUid, r.AltLabels, "")));

            File.WriteAllText(path, string.Join(Environment.NewLine, lines) + Environment.NewLine, new UTF8Encoding(true));
        }

        // ---- misc -----------------------------------------------------------------------------

        private static string Require(string name)
        {
            var value = Environment.GetEnvironmentVariable(name);

            if (string.IsNullOrWhiteSpace(value))
            {
                Fail("{0} is not set", name);
            }

            return value.Trim();
        }

        private static int IntEnv(string name, int fallback)
        {
            return int.TryParse(Environment.GetEnvironmentVariable(name), out var value) ? value : fallback;
        }

        private static void Fail(string message, params object[] args)
        {
            Console.Error.WriteLine("sync-airtable: " + string.Format(message, args));
            Environment.Exit(2);
        }
    }
}
