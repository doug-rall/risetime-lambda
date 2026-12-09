using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;

namespace sserr.Common
{
    public enum AppLogLevel
    {
        Off = 0,
        Error = 1,
        Warn = 2,
        Info = 3,
        Debug = 4
    }

    /// <summary>
    /// Structured, level-controlled logging for the Lambda handlers. One JSON object per line goes to CloudWatch, so
    /// Logs Insights can filter on it:  fields @timestamp, cat, msg, data.* | filter cat = 'search'
    ///
    /// A line is written when its level is at or below the level configured for its category. Levels, most specific first:
    ///   1. the LogLevels table (category, or '*' for everything): changeable at runtime and can expire, picked up within a minute
    ///   2. environment variable LOG_LEVEL_&lt;CATEGORY&gt; (LOG_LEVEL_SEARCH)
    ///   3. environment variable LOG_LEVEL
    ///   4. the built-in default for the category (search = Info)
    ///   5. Warn
    ///
    /// Categories in use: search (SearchProvider), data (DataObjectCreator), admin, reports, rules.
    ///
    /// Logging never throws: a failure to log, or to read the settings, is swallowed. Request bodies and anything that looks
    /// like a token or password are never written.
    /// </summary>
    public static class AppLog
    {
        private const int MaxLineLength = 8000;
        private const int PreviewLength = 6000;
        private const string AllCategories = "*";

        private static readonly TimeSpan RefreshEvery = TimeSpan.FromSeconds(60);
        private static readonly TimeSpan RetryAfterFailure = TimeSpan.FromMinutes(5);

        private static readonly Dictionary<string, AppLogLevel> BuiltInDefaults =
            new Dictionary<string, AppLogLevel>(StringComparer.OrdinalIgnoreCase) { { "search", AppLogLevel.Info } };

        private static readonly string[] SensitiveKeys = { "token", "password", "secret", "authorization", "key" };

        private static readonly object Gate = new object();
        private static Dictionary<string, AppLogLevel> _overrides = new Dictionary<string, AppLogLevel>(StringComparer.OrdinalIgnoreCase);
        private static DateTime _nextRefreshUtc = DateTime.MinValue;

        private static readonly AsyncLocal<string> RequestId = new AsyncLocal<string>();
        private static readonly AsyncLocal<string> User = new AsyncLocal<string>();

        /// <summary>Call at the start of a request so every line carries the request id and the signed-in user.</summary>
        public static void BeginRequest(ILambdaContext context, APIGatewayProxyRequest request)
        {
            Refresh();

            try
            {
                RequestId.Value = context != null ? context.AwsRequestId : null;
                User.Value = null;

                if (request != null && request.RequestContext != null)
                {
                    User.Value = Admin.GetUserName(request.RequestContext);
                }
            }
            catch
            {
                // no claims (local run, health check): the user is simply left off
            }
        }

        /// <summary>Reloads the database overrides when they are older than a minute. Cheap to call on every request.</summary>
        public static void Refresh()
        {
            if (DateTime.UtcNow < _nextRefreshUtc)
            {
                return;
            }

            lock (Gate)
            {
                if (DateTime.UtcNow < _nextRefreshUtc)
                {
                    return;
                }

                try
                {
                    var loaded = new Dictionary<string, AppLogLevel>(StringComparer.OrdinalIgnoreCase);

                    using (var dataContext = new DataContext())
                    {
                        foreach (var row in dataContext.GetLogLevels())
                        {
                            if (TryParse(row.Item2, out var level))
                            {
                                loaded[row.Item1.Trim()] = level;
                            }
                        }
                    }

                    _overrides = loaded;
                    _nextRefreshUtc = DateTime.UtcNow + RefreshEvery;
                }
                catch
                {
                    // The table may not exist yet, or the database may be busy. Keep what we have and look again later.
                    _nextRefreshUtc = DateTime.UtcNow + RetryAfterFailure;
                }
            }
        }

        /// <summary>The scheduled warm-up invocation (action 9999) is not a user request and is never logged.</summary>
        public static bool IsWarmer(string action)
        {
            return action == "9999";
        }

        public static AppLogLevel GetLevel(string category)
        {
            category = string.IsNullOrWhiteSpace(category) ? AllCategories : category.Trim();

            var overrides = _overrides;

            if (overrides.TryGetValue(category, out var level) || overrides.TryGetValue(AllCategories, out level))
            {
                return level;
            }

            if (TryParse(Environment.GetEnvironmentVariable("LOG_LEVEL_" + category.ToUpperInvariant()), out level)
                || TryParse(Environment.GetEnvironmentVariable("LOG_LEVEL"), out level))
            {
                return level;
            }

            return BuiltInDefaults.TryGetValue(category, out level) ? level : AppLogLevel.Warn;
        }

        public static bool IsEnabled(string category, AppLogLevel level)
        {
            return level != AppLogLevel.Off && level <= GetLevel(category);
        }

        public static void Error(string category, string message, object data = null) { Write(AppLogLevel.Error, category, message, data); }
        public static void Warn(string category, string message, object data = null) { Write(AppLogLevel.Warn, category, message, data); }
        public static void Info(string category, string message, object data = null) { Write(AppLogLevel.Info, category, message, data); }
        public static void Debug(string category, string message, object data = null) { Write(AppLogLevel.Debug, category, message, data); }

        /// <summary>
        /// The query string of a request as it can be logged: decoded, filter terms made readable, tokens and passwords
        /// left out, long values cut.
        /// </summary>
        public static Dictionary<string, string> SafeQuery(IDictionary<string, string> query, int maxValueLength)
        {
            var safe = new Dictionary<string, string>();

            if (query == null)
            {
                return safe;
            }

            foreach (var pair in query)
            {
                if (SensitiveKeys.Any(k => pair.Key.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    continue;
                }

                var value = pair.Value ?? string.Empty;

                try
                {
                    value = WebUtility.UrlDecode(value);
                }
                catch
                {
                    // keep it as it came
                }

                // Filter terms are separated by NUL characters, which do not survive in a log line.
                value = value.Replace('\0', ';');

                safe[pair.Key] = value.Length > maxValueLength ? value.Substring(0, maxValueLength) + "..." : value;
            }

            return safe;
        }

        private static void Write(AppLogLevel level, string category, string message, object data)
        {
            try
            {
                if (!IsEnabled(category, level))
                {
                    return;
                }

                var line = new Dictionary<string, object>
                {
                    ["t"] = DateTime.UtcNow.ToString("o"),
                    ["level"] = level.ToString().ToUpperInvariant(),
                    ["cat"] = category,
                    ["msg"] = message
                };

                if (RequestId.Value != null)
                {
                    line["req"] = RequestId.Value;
                }

                if (User.Value != null)
                {
                    line["user"] = User.Value;
                }

                if (data != null)
                {
                    line["data"] = data;
                }

                var text = JsonConvert.SerializeObject(line);

                if (text.Length > MaxLineLength)
                {
                    // Cutting the JSON would leave a line Logs Insights cannot read, so keep a preview as plain text instead.
                    line["data"] = new { truncated = true, preview = text.Substring(0, PreviewLength) };
                    text = JsonConvert.SerializeObject(line);
                }

                LambdaLogger.Log(text);
            }
            catch
            {
                // logging must never break a request
            }
        }

        private static bool TryParse(string text, out AppLogLevel level)
        {
            level = AppLogLevel.Warn;

            return !string.IsNullOrWhiteSpace(text) && Enum.TryParse(text.Trim(), true, out level) && Enum.IsDefined(typeof(AppLogLevel), level);
        }
    }
}
