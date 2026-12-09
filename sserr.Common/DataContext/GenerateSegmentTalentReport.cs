using Amazon.Lambda.Core;
using ClosedXML.Excel;
using CsvHelper;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace sserr.Common
{
    #region DataModels
    public enum TalentSearchType
    {
        Segment = 100,
        Music = 101
    }

    public enum TalentSearchByType
    {
        SeriesPlatformSeason = 2,
        EpisodeSamIds = 3,
        SegmentSamIds = 4,
        MusicIds = 5,
        EpisodeIds = 6,
        SegmentIds = 7
    }

    public class TalentReportRequest
    {
        public int SearchType { get; set; }
        public string Series { get; set; }
        public int? Platform { get; set; }
        public string Distributor { get; set; }
        public string EpisodeIds { get; set; }
        public string SegmentIds { get; set; }
        public string MusicIds { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Seasons { get; set; }
        public bool IncludeCharacter { get; set; }
        public MusicTalentFilter TalentFilter { get; set; } = MusicTalentFilter.All;
        public bool FilterTalentByName
        {
            get
            {
                return !string.IsNullOrWhiteSpace(FirstName) || !string.IsNullOrWhiteSpace(LastName);
            }
        }
    }

    public class SegmentTalentEpisode
    {
        public string Id { get; set; }
        public string Season { get; set; }
        public string SamId { get; set; }
        public string Network { get; set; } = "HBO MAX"; // Frank to look into if we can use version distributor or some mapping
        public string Platform { get; set; }
        public string SeriesId { get; set; }
        public string SeriesName { get; set; }
        public string ShowNumber { get; set; }
        public string Title { get; set; }
        public string Rundown { get; set; }
        public string AirDate { get; set; }
        public string DistributionDate { get; set; }
        public string YearProduced { get; set; } = string.Empty;
        public string NewReuse { get; set; } = string.Empty;
        public List<SegmentTalentSegment> Segments { get; set; }
    }

    public class SegmentTalentSegment
    {
        public string DotNetDataObjectId { get; set; }
        public string Title { get; set; }
        public string SamId { get; set; }
        public string Id { get; set; }
        public string SeriesId { get; set; }
        public string OriginalId { get; set; }
        public Guid Series { get; set; }
        public string SeriesName { get; set; }
        public string Season { get; set; }
        public string ItemNumber { get; set; }
        public int TypeId { get; set; }
        public string Type { get; set; }
        public string ProdDate { get; set; }
        public string OriginalElapsedTime { get; set; }
        public int OriginalElapsedTimeSeconds { get; set; }
        public string ElapsedTime { get; set; }
        public int ElapsedTimeSeconds { get; set; }
        public int? Sequence { get; set; }
        public string KeyCharactersId { get; set; }
        public string AdditionalRolesId { get; set; }
        public string Keywords { get; set; }
        public string Synopsis { get; set; }
        public string Summary { get; set; }
        public string Notes { get; set; }
        public string LegalNotes { get; set; }
        public int CountryId { get; set; }
        public string Country { get; set; }
        public string Company { get; set; }
        public string FunderIds { get; set; }
        public string Funders { get; set; }
        public string AlternateTitle { get; set; }
        public string OriginalReferenceNo { get; set; }
        public List<SegmentTalent> Talent { get; set; }
    }

    public class SegmentTalent
    {
        public string Id { get; set; }
        public string FirstName { get; set; }
        public string MiddleInitial { get; set; }
        public string LastName { get; set; }
        public string Name { get; set; }
        public string PerformanceClass { get; set; }
        public int PerformanceClassId { get; set; }
        public string PerformanceDate { get; set; }
        public string Function { get; set; }
        public int FunctionId { get; set; }
        public int GuildId { get; set; }
        public string Paycode { get; set; }
        public int PaycodeId { get; set; }
        public string Muppet { get; set; } = "N";
        public string Character { get; set; }
        public string PayeeType { get; set; }
        public int PayeeTypeId { get; set; }
        public string PayeeName { get; set; }
        public string LoanoutCompany { get; set; }
        public bool IsMinor { get; set; }
        public bool IsStaff { get; set; }
        public string Ein { get; set; }
        public string PayMode { get; set; }
        public int PayModeId { get; set; }
        public bool Pension { get; set; }
        public string Deceased { get; set; }
        public string Rate { get; set; }
        public string Notes { get; set; }
        public string ResidOrigFlag { get; set; } = string.Empty;
        // Internal reconciliation key only (never rendered): HEX of the owning roles data object — the
        // object that holds BOTH the KeyCharacters and AdditionalRoles collections. getTalent groups
        // talent by this object across both collections, so the drop check keys on it (not on a single
        // collection) to avoid falsely flagging a participant who appears in both collections of the
        // same roles object. See runSegmentTalentDropCheck.
        public string RolesDataObjectId { get; set; }
    }

    public interface IIdComponents
    {
        string SeriesId { get; set; }
        int Season { get; set; }
        string FullId { get; set; }
    }

    public class EpisodeIdComponents : IIdComponents
    {
        public string SeriesId { get; set; }
        public int Season { get; set; }
        public int EpisodeNumber { get; set; }
        public string PlatformId { get; set; }
        public int? Version { get; set; }
        public string FullId { get; set; }
    }

    public class SegmentIdComponents : IIdComponents
    {
        public string SeriesId { get; set; }
        public int Season { get; set; }
        public int ItemNumber { get; set; }
        public string FullId { get; set; }
    }

    public class PlatformWithDistributors
    {
        public int id { get; set; }
        public string name { get; set; }
        public List<Distributor> distributors { get; set; } = new List<Distributor>();
    }

    public class Distributor
    {
        public Guid id { get; set; }
        public string name { get; set; }
    }

    // Result of the independent preflight "drop check": did every record we expected to
    // appear (computed from an anchor query that does NOT depend on the report's optional
    // attribute joins) actually make it into the report? Surfaced on the Reconciliation sheet.
    public class ReconciliationStatus
    {
        public bool Evaluated { get; set; }      // false = check skipped or errored (fail-safe)
        public bool Passed { get; set; }         // true = expected == included, no silent drops
        public string Summary { get; set; }      // one-line PASS / WARNING headline
        public List<string> Details { get; set; } = new List<string>(); // dropped ids + missing field
    }
    #endregion

    public partial class DataContext
    {
        // Set by the talent-loading chokepoints (getTalent) each time a talent report is built;
        // read by the report methods when assembling the Reconciliation worksheet.
        private ReconciliationStatus _lastDropCheck;

        #region HeaderMappings
        private readonly Dictionary<string, string> segmentEpisodeheaderMapping = new Dictionary<string, string>
        {
            { "Episode[0].Season", "SEASON" },
            { "Episode[0].Id", "PROD SAMID" },
            { "Episode[0].Platform", "PRODUCTION_TYPE" },
            { "Episode[0].SeriesName", "SERIES_NAME" },
            { "Episode[0].SeriesId", "SERIES_ID" },
            { "Episode[0].ShowNumber", "SHOW_NUMBER" },
            //{ "Episode[0].Network", "Network" },
            { "Episode[0].Title", "PRODUCTION_TITLE" },
            { "Episode[0].AirDate", "air_DATE" },
            { "Segments[0].SamId", "SAMID" },
            { "Episode[0].SamId", "DISTRIBUTION_SAMID" },
            { "Segments[0].Sequence", "ShowSegmentSeq" },
            { "Segments[0].Id", "SEGMENT_ID" },
            { "Segments[0].SeriesId", "SEGMENT_SERIES_ID" },
            { "Segments[0].Season", "PRODUCTION_SEASON" },
            { "Segments[0].ItemNumber", "PRODUCTION_ITEM" },
            { "Segments[0].Title", "TITLE" },
            { "Segments[0].Type", "SEGMENT_TYPE" },
            { "Segments[0].ElapsedTime", "ELAPSED_TIME" },
            { "Segments[0].ElapsedTimeSeconds", "ELAPSED_TIME_SECONDS" },
            { "Segments[0].ProdDate", "PRODUCTION_DATE" },
            { "Talent[0].PerformanceDate", "PERFORMANCE_DATE" },
            { "Talent[0].Id", "PARTICIPANT_ID" },
            { "Talent[0].LastName", "LAST_NAME" },
            { "Talent[0].FirstName", "FIRST_NAME" },
            { "Talent[0].MiddleInitial", "Middle Initial" },
            { "Talent[0].Name", "TALENT_NAME" },
            { "Talent[0].PayeeType", "Payee Type" },
            { "Talent[0].PayeeName", "PAYEE_CHECK_INFO" },
            { "Talent[0].IsMinor", "Talent is a Minor" },
            { "Talent[0].Ein", "FEDERAL_ID_NUMBER" },
            { "Talent[0].PayMode", "PAYMENT_MODE" },
            { "Talent[0].Pension", "PENSION_WELFARE_FLAG" },
            { "Talent[0].Deceased", "Deceased Flag" },
            { "Talent[0].PerformanceClass", "PERFORMANCE_CLASS" },
            { "Talent[0].Function", "FUNCTION_NAME" },
            //{ "Talent[0].Rate", "Rate Category" },
            { "Talent[0].Paycode", "PayCode" },
            //{ "Talent[0].Notes", "Talent Payment Notes" },
            { "Talent[0].Character", "Role" },
            { "Segments[0].Keywords", "Keywords" },
            { "Segments[0].Synopsis", "Synopsis" },
            { "Segments[0].Summary", "Summary" },
            { "Segments[0].Notes", "Notes" },
            { "Segments[0].LegalNotes", "Legal Notes" },
            { "Segments[0].Country", "Country" },
            { "Segments[0].Company", "Company" },
            { "Segments[0].Funders", "Funders" },
            { "Segments[0].AlternateTitle", "Alternate Title" },
            { "Segments[0].OriginalReferenceNo", "Original Reference Number" }
        };

        private readonly Dictionary<string, string> segmentHeaderMapping = new Dictionary<string, string>
        {
            { "Segments[0].SamId", "SAMID" },
            { "Segments[0].SeriesName", "SERIES_NAME" },
            { "Segments[0].Id", "SEGMENT_ID" },
            { "Segments[0].SeriesId", "SEGMENT_SERIES_ID" },
            { "Segments[0].Season", "PRODUCTION_SEASON" },
            { "Segments[0].ItemNumber", "PRODUCTION_ITEM" },
            { "Segments[0].Title", "TITLE" },
            { "Segments[0].Type", "SEGMENT_TYPE" },
            { "Segments[0].OriginalElapsedTime", "ELAPSED_TIME" },
            { "Segments[0].OriginalElapsedTimeSeconds", "ELAPSED_TIME_SECONDS" },
            { "Segments[0].ProdDate", "PRODUCTION_DATE" },
            { "Talent[0].PerformanceDate", "PERFORMANCE_DATE" },
            { "Talent[0].Id", "PARTICIPANT_ID" },
            { "Talent[0].LastName", "LAST_NAME" },
            { "Talent[0].FirstName", "FIRST_NAME" },
            { "Talent[0].MiddleInitial", "Middle Initial" },
            { "Talent[0].Name", "TALENT_NAME" },
            { "Talent[0].PayeeType", "Payee Type" },
            { "Talent[0].PayeeName", "PAYEE_CHECK_INFO" },
            { "Talent[0].IsMinor", "Talent is a Minor" },
            { "Talent[0].Ein", "FEDERAL_ID_NUMBER" },
            { "Talent[0].PayMode", "PAYMENT_MODE" },
            { "Talent[0].Pension", "PENSION_WELFARE_FLAG" },
            { "Talent[0].Deceased", "Deceased Flag" },
            { "Talent[0].PerformanceClass", "PERFORMANCE_CLASS" },
            { "Talent[0].Function", "FUNCTION_NAME" },
            //{ "Talent[0].Rate", "Rate Category" },
            { "Talent[0].Paycode", "PayCode" },
            //{ "Talent[0].Notes", "Talent Payment Notes" },
            { "Talent[0].Character", "Role" },
            { "Segments[0].Keywords", "Keywords" },
            { "Segments[0].Synopsis", "Synopsis" },
            { "Segments[0].Summary", "Summary" },
            { "Segments[0].Notes", "Notes" },
            { "Segments[0].LegalNotes", "Legal Notes" },
            { "Segments[0].Country", "Country" },
            { "Segments[0].Company", "Company" },
            { "Segments[0].Funders", "Funders" },
            { "Segments[0].AlternateTitle", "Alternate Title" },
            { "Segments[0].OriginalReferenceNo", "Original Reference Number" }
        };
        #endregion

        private Dictionary<string, string> filterHeaderMapping(Dictionary<string, string> originalMapping, bool includeCharacter)
        {
            // Define the sets of fields to exclude based on includeCharacter
            var excludeIfCharacterTrue = new HashSet<string>();
            var excludeIfCharacterFalse = new HashSet<string>
            {
                "Talent[0].Character"
            };

            return originalMapping
                .Where(mapping => includeCharacter
                    ? !excludeIfCharacterTrue.Contains(mapping.Key) // Exclude specific fields when true
                    : !excludeIfCharacterFalse.Contains(mapping.Key) // Exclude different fields when false
                )
                .ToDictionary(pair => pair.Key, pair => pair.Value);
        }

        public Dictionary<int, string> GetKeyValueMappings(
            DbConnection conn,
            DbTransaction transaction,
            string setId)
        {
            var keyValuePairs = new Dictionary<int, string>();
            string query = string.Format(@"
                SELECT `key`, 
                       `value`
                FROM KeyValuePair
                WHERE setId = UNHEX('{0}')
            ", setId);

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = query;

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        if (!result.IsDBNull(0) && !result.IsDBNull(1))
                        {
                            try
                            {
                                var key = GetSafeInt(result, 0);

                                if (key > 0)
                                {
                                    keyValuePairs.Add(result.GetInt32(0), result.GetStringLoose(1));
                                }
                            }
                            catch (Exception ex)
                            {
                                LambdaLogger.Log("GetKeyValueMappings: skipping unreadable key/value pair: " + ex.Message);
                            }
                        }
                    }
                }
            }

            return keyValuePairs;
        }

        public string TransformIdsToNames(string ids, Dictionary<int, string> keyValueMapping, bool wrapInQuotes = true)
        {
            if (string.IsNullOrWhiteSpace(ids))
                return string.Empty;

            // Remove brackets and split by comma
            var idList = ids.Trim('[', ']').Split(',');

            // Map each ID to its corresponding name
            var names = idList
                .Select(id => keyValueMapping.TryGetValue(int.Parse(id.Trim()), out var name) ? name : "")
                .ToList();

            if (wrapInQuotes)
            {
                // Format the result as '[ "name1", "name2", ... ]'
                return $"{string.Join(", ", names.Select(name => $"\"{name}\""))}";
            }

            return names.FirstOrDefault();
        }

        public List<PlatformWithDistributors> GetPlatformsBySeriesAndSeasons(string series, string seasons)
        {
            if (string.IsNullOrEmpty(series) && string.IsNullOrWhiteSpace(seasons))
            {
                throw new ArgumentException("Series and Season(s) must be specified.");
            }

            var platforms = new List<PlatformWithDistributors>();

            var seasonCondition = getSeasonCondition(seasons);
            string seasonFilter = string.IsNullOrEmpty(seasonCondition)
                ? ""
                : $"AND {seasonCondition}";

            var query = TableFields.Format(string.Format(@"

                SELECT 
                    kProductionTypes.`key`,
                    kProductionTypes.`value`,
                    fVersionDistributor.`value`,
                    fDistributorName.`value`
                FROM Fields fEpisodeSeries
                INNER JOIN Fields fEpisodeSeason ON fEpisodeSeries.DataObjectid = fEpisodeSeason.DataObjectid 
                    AND fEpisodeSeason.FieldTypeid = UNHEX('<%Episode.Season.MySql%>') {0}
                INNER JOIN Fields fEpisodeVersions ON fEpisodeSeries.DataObjectid = fEpisodeVersions.DataObjectid
                    AND fEpisodeVersions.FieldTypeid = UNHEX('<%Episode.Versions.MySql%>')
                INNER JOIN DataObjects dVersions ON fEpisodeVersions.`value` = dVersions.collection
                INNER JOIN Fields fVersionProductionType ON dVersions.id = fVersionProductionType.DataObjectid 
                    AND fVersionProductionType.FieldTypeid = UNHEX('<%Version.Platform.MySql%>')
                INNER JOIN KeyValuePair kProductionTypes ON kProductionTypes.setId = UNHEX('46AAA7D49F21F8498BD6A0D09A0A90F4') 
                    AND fVersionProductionType.`value` = kProductionTypes.`key` AND kProductionTypes.isActive = 1
                INNER JOIN Fields fVersionDistributor ON dVersions.id = fVersionDistributor.DataObjectid 
	                AND fVersionDistributor.FieldTypeid = UNHEX('C8654165B9B511EAA41E121E89D0A793')
                INNER JOIN Fields fDistributorName ON fVersionDistributor.`value` = fDistributorName.DotNetDataObjectid
	                AND fDistributorName.FieldTypeid = UNHEX('25C8067EC5BAD540969E1649BA3EF2D1')
                WHERE fEpisodeSeries.FieldTypeid = UNHEX('<%Episode.Series.MySql%>') AND fEpisodeSeries.`value` = @series
                GROUP BY kProductionTypes.`key`,
                         kProductionTypes.`value`,
                         fVersionDistributor.`value`,
                         fDistributorName.`value`
                ORDER BY kProductionTypes.`value`;

            ", seasonFilter));

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var transaction = conn.BeginTransaction(IsolationLevel.ReadCommitted))
                {
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.Transaction = transaction;
                        cmd.CommandText = query;
                        cmd.Parameters.Add(new MySqlParameter("@series", MySqlDbType.String) { Value = series });

                        using (var result = cmd.ExecuteReader())
                        {
                            var platformMap = new Dictionary<int, PlatformWithDistributors>();

                            while (result.Read())
                            {
                                if (result.IsDBNull(0) || result.IsDBNull(1))
                                    continue;

                                var platformKey = GetSafeInt(result, 0);
                                if (platformKey <= 0)
                                    continue;

                                var platformValue = result.GetStringLoose(1);

                                if (!platformMap.TryGetValue(platformKey, out var platform))
                                {
                                    platform = new PlatformWithDistributors
                                    {
                                        id = platformKey,
                                        name = platformValue
                                    };

                                    platformMap.Add(platformKey, platform);
                                }

                                if (!result.IsDBNull(2) && !result.IsDBNull(3))
                                {
                                    var distributorIdText = result.GetStringLoose(2);
                                    var distributorValue = result.GetStringLoose(3);

                                    if (Guid.TryParse(distributorIdText, out var distributorId))
                                    {
                                        if (!platform.distributors.Any(d => d.id == distributorId))
                                        {
                                            platform.distributors.Add(new Distributor
                                            {
                                                id = distributorId,
                                                name = distributorValue
                                            });
                                        }
                                    }
                                }
                            }

                            platforms = platformMap.Values.ToList();
                        }
                    }
                }
            }

            return platforms;
        }

        public void GenerateTalentReport(string jobId)
        {
            var watch = Stopwatch.StartNew();
            byte[] bytes = null;
            string name = string.Empty;

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var transaction = conn.BeginTransaction(IsolationLevel.ReadCommitted))
                {
                    try
                    {
                        var request = getRequestFromJobId(conn, transaction, jobId, out TalentSearchType type);
                        LambdaLogger.Log("out TalentSearchType type" + type);

                        try
                        {
                            if (!Enum.IsDefined(typeof(TalentSearchByType), request.SearchType))
                            {
                                throw new ArgumentException("Search type is required.");
                            }

                            switch (type)
                            {
                                case TalentSearchType.Segment:
                                    name = "Segment";
                                    bytes = GenerateSegmentTalentReport(conn, transaction, request);

                                    break;
                                case TalentSearchType.Music:
                                    name = "Music";
                                    bytes = GenerateMusicTalentReport(conn, transaction, request);

                                    break;
                                default:
                                    throw new ArgumentException("Search type is required.");
                            }

                            LambdaLogger.Log("bytes generated, storing in s3");

                            var filename = $"{name}TalentReport_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                            var s3client = new S3Client(Config.Assets.S3AccessKey, Config.Assets.S3SecretKey, Config.Assets.S3BucketName);
                            var pubTask = s3client.PublishObject(filename, new MemoryStream(bytes), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
                            pubTask.Wait();

                            LambdaLogger.Log("published s3, marking job as complete");

                            markJobAsComplete(conn, transaction, jobId, s3client.GeneratePresignedURL(filename));
                            transaction.Commit();
                        }
                        catch (Exception exInner)
                        {
                            LambdaLogger.Log("GenerateTalentReport failed: " + exInner);

                            using (var cmd = conn.CreateCommand())
                            {
                                var jobIdParam = new MySqlParameter("@jobId", MySqlDbType.String);
                                jobIdParam.Value = jobId;
                                cmd.Parameters.Add(jobIdParam);

                                cmd.Transaction = transaction;
                                cmd.CommandText = "UPDATE ReportJobs SET `status` = 'FAILED', modified = CURRENT_TIMESTAMP() WHERE jobId = @jobId;";

                                LambdaLogger.Log("UPDATE ReportJobs SET `status` = 'FAILED', modified = CURRENT_TIMESTAMP() WHERE jobId = @jobId; jobId=" + jobIdParam.Value);

                                cmd.ExecuteNonQuery();
                                transaction.Commit();
                            }

                            throw;
                        }
                        finally
                        {
                            watch.Stop();
                            var ts = watch.Elapsed;
                            var elapsedTime = string.Format("{0:00}:{1:00}:{2:00}.{3:00}",
                                ts.Hours, ts.Minutes, ts.Seconds,
                                ts.Milliseconds / 10);

                            LambdaLogger.Log($"GenerateTalentReport elapsedTime: {elapsedTime}");
                        }
                    }
                    catch (Exception exOuter)
                    {
                        // Log the exception
                        LambdaLogger.Log("GenerateTalentReport outer exception: " + exOuter);

                        //// Only rollback if the connection is open and the transaction is still pending
                        //if (conn.State == ConnectionState.Open
                        //  && transaction.Connection != null
                        //  && transaction.Connection.State == ConnectionState.Open)
                        //{
                        //    transaction.Rollback();
                        //}
                        throw;    // Re‐throw so Lambda sees the error
                    }
                }
            }
        }

        // Synchronous, SQS-bypass entry point used when debugging locally in Visual Studio.
        // Opens its own connection/transaction so the report is generated and returned inline,
        // instead of going through the ReportJobs/SQS/S3 async pipeline used in production.
        public byte[] GenerateSegmentTalentReport(TalentReportRequest request)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var transaction = conn.BeginTransaction(IsolationLevel.ReadCommitted))
                {
                    var bytes = GenerateSegmentTalentReport(conn, transaction, request);
                    transaction.Commit();

                    return bytes;
                }
            }
        }

        public byte[] GenerateSegmentTalentReport(
            DbConnection conn,
            DbTransaction transaction,
            TalentReportRequest request)
        {
            switch ((TalentSearchByType)request.SearchType)
            {
                case TalentSearchByType.SeriesPlatformSeason:
                case TalentSearchByType.EpisodeSamIds:
                case TalentSearchByType.EpisodeIds:
                    return generateEpisodeReport(conn, transaction, request);

                case TalentSearchByType.SegmentSamIds:
                case TalentSearchByType.SegmentIds:
                    if (!request.SegmentIds.Any())
                    {
                        throw new ArgumentException("Segment IDs are required for this search type.");
                    }

                    return generateSegmentReport(conn, transaction, request);
                default:
                    throw new ArgumentException($"Unsupported search type: {request.SearchType}");
            }
        }

        private byte[] generateSegmentReport(
            DbConnection conn,
            DbTransaction transaction,
            TalentReportRequest request)
        {
            var segments = getSegments(conn, transaction, null, request.IncludeCharacter, request.FirstName, request.LastName, true, request.SegmentIds);
            bool filterTalent = !string.IsNullOrWhiteSpace(request.FirstName) || !string.IsNullOrWhiteSpace(request.LastName);

            // Dynamically filter the mapping
            var filteredMapping = filterHeaderMapping(segmentHeaderMapping, request.IncludeCharacter);

            segments.Sort((s1, s2) =>
            {
                if (s1.Sequence == null && s2.Sequence == null) return 0; // Both are null, consider them equal
                if (s1.Sequence == null) return -1; // Null values come first
                if (s2.Sequence == null) return 1;  // Null values come first

                return s1.Sequence.Value.CompareTo(s2.Sequence.Value);
            });

            foreach (var segment in segments)
            {
                segment.Talent.Sort((t1, t2) =>
                {
                    int samIdComparison = string.Compare(t1.Name, t2.Name, StringComparison.Ordinal);
                    return samIdComparison != 0 ? samIdComparison : string.Compare(t1.Function, t2.Function, StringComparison.Ordinal);
                });
            }

            var requestedSamIds = parseSegmentIds(request.SegmentIds);
            var foundSamIds = new HashSet<string>(
                segments.Select(s => s.SamId).Where(id => !string.IsNullOrEmpty(id)),
                StringComparer.OrdinalIgnoreCase);
            var unmatchedSamIds = requestedSamIds.Where(id => !foundSamIds.Contains(id)).ToList();
            int talentRowCount = segments.Sum(s => s.Talent?.Count ?? 0);
            int uniqueTalentCount = segments
                .Where(s => s.Talent != null)
                .SelectMany(s => s.Talent)
                .Where(t => !string.IsNullOrWhiteSpace(t.Id))
                .Select(t => t.Id)
                .Distinct()
                .Count();

            var reconciliation = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("Report generated", DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")),
                new KeyValuePair<string, string>("Search type", "Segment SAM IDs"),
                new KeyValuePair<string, string>("SAM IDs requested", requestedSamIds.Count.ToString()),
                new KeyValuePair<string, string>("Segments matched & included", segments.Count.ToString()),
                new KeyValuePair<string, string>("SAM IDs with no matching segment", unmatchedSamIds.Count.ToString()),
                new KeyValuePair<string, string>("Talent rows included", talentRowCount.ToString()),
                new KeyValuePair<string, string>("Unique participants included", uniqueTalentCount.ToString()),            };
            if (unmatchedSamIds.Any())
            {
                reconciliation.Add(new KeyValuePair<string, string>("Unmatched SAM IDs", string.Join(", ", unmatchedSamIds)));
            }

            return generateExcelReport(
                segments,
                filteredMapping,
                segment => buildRows(
                    new[] { segment },
                    filterTalent,
                    seg => buildRowFromObject(seg, "Segments[0].", filteredMapping),
                    seg => seg.Talent?.Select(talent => buildRowFromObject(talent, "Talent[0].", filteredMapping))
                ),
                reconciliation,
                _lastDropCheck
            );
        }

        private byte[] generateEpisodeReport(
            DbConnection conn,
            DbTransaction transaction,
            TalentReportRequest request)
        {
            var (query, parameters) = getSegmentEpisodesQuery(request);
            var episodes = getSegmentEpisodesFromQuery(conn, transaction, query, parameters);

            LambdaLogger.Log("episodes: " + episodes.Count);

            // Gather and add segment and talent data to episodes
            bool filterTalent = !string.IsNullOrWhiteSpace(request.FirstName) || !string.IsNullOrWhiteSpace(request.LastName);
            addSegmentsToEpisodes(conn, transaction, episodes, request.FirstName, request.LastName, request.IncludeCharacter, filterTalent);

            // Dynamically filter the mapping
            var filteredMapping = filterHeaderMapping(segmentEpisodeheaderMapping, request.IncludeCharacter);

            episodes.Sort((e1, e2) => e1.SamId.CompareTo(e2.SamId));

            foreach (var episode in episodes)
            {
                episode.Segments.Sort((s1, s2) =>
                {
                    if (s1.Sequence == null && s2.Sequence == null) return 0; // Both are null, consider them equal
                    if (s1.Sequence == null) return -1; // Null values come first
                    if (s2.Sequence == null) return 1;  // Null values come first

                    return s1.Sequence.Value.CompareTo(s2.Sequence.Value);
                });

                episode.Segments.ForEach(segment =>
                {
                    if (segment.Talent != null && segment.Talent.Any())
                    {
                        segment.Talent.Sort((t1, t2) =>
                        {
                            int samIdComparison = string.Compare(t1.Name, t2.Name, StringComparison.Ordinal);
                            return samIdComparison != 0 ? samIdComparison : string.Compare(t1.Function, t2.Function, StringComparison.Ordinal);
                        });
                    }
                });
            }

            int episodeSegmentCount = episodes.Sum(e => e.Segments?.Count ?? 0);
            // Distinct segments across the whole report — a segment reused across multiple episodes is
            // counted once here (by SAM id, falling back to its data-object id), versus once-per-episode
            // in "Segments included" above.
            int episodeUniqueSegmentCount = episodes
                .Where(e => e.Segments != null)
                .SelectMany(e => e.Segments)
                .Select(s => !string.IsNullOrWhiteSpace(s.SamId) ? s.SamId : s.DotNetDataObjectId)
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .Distinct()
                .Count();
            int episodeTalentCount = episodes.Sum(e => e.Segments?.Sum(s => s.Talent?.Count ?? 0) ?? 0);
            int episodeUniqueTalentCount = episodes
                .Where(e => e.Segments != null)
                .SelectMany(e => e.Segments)
                .Where(s => s.Talent != null)
                .SelectMany(s => s.Talent)
                .Where(t => !string.IsNullOrWhiteSpace(t.Id))
                .Select(t => t.Id)
                .Distinct()
                .Count();

            var reconciliation = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("Report generated (UTC)", DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")),
                new KeyValuePair<string, string>("Search type", ((TalentSearchByType)request.SearchType).ToString()),
                new KeyValuePair<string, string>("Episodes included", episodes.Count.ToString()),
                new KeyValuePair<string, string>("Segments included", episodeSegmentCount.ToString()),
                new KeyValuePair<string, string>("Unique segments included", episodeUniqueSegmentCount.ToString()),
                new KeyValuePair<string, string>("Talent rows included", episodeTalentCount.ToString()),
                new KeyValuePair<string, string>("Unique participants included", episodeUniqueTalentCount.ToString()),            };

            return generateExcelReport(
                episodes,
                filteredMapping,
                episode => buildRows(
                    new[] { episode },
                    filterTalent,
                    ep => buildRowFromObject(ep, "Episode[0].", filteredMapping),
                    ep => ep.Segments?.SelectMany(segment => buildRows(
                        new[] { segment },
                        filterTalent,
                        seg => buildRowFromObject(seg, "Segments[0].", filteredMapping),
                        seg => seg.Talent?.Select(talent => buildRowFromObject(talent, "Talent[0].", filteredMapping))
                    ))
                ),
                reconciliation,
                _lastDropCheck
            );
        }

        public (string query, List<MySqlParameter> parameters) getSegmentEpisodesQuery(TalentReportRequest request)
        {
            var searchType = (TalentSearchByType)request.SearchType;
            var seasonCondition = string.Empty;
            var whereClause = string.Empty;
            bool useWhereClause = false;
            var parameters = new List<MySqlParameter>();

            switch (searchType)
            {
                case TalentSearchByType.SeriesPlatformSeason:
                    {
                        if (string.IsNullOrEmpty(request.Series) || !request.Platform.HasValue || string.IsNullOrWhiteSpace(request.Seasons) || string.IsNullOrWhiteSpace(request.Distributor))
                        {
                            throw new ArgumentException("Series, Platform, Distributor and Season(s) must be specified.");
                        }

                        seasonCondition = getSeasonCondition(request.Seasons);

                        break;
                    }
                case TalentSearchByType.EpisodeSamIds:
                case TalentSearchByType.EpisodeIds:
                    if (string.IsNullOrEmpty(request.EpisodeIds))
                    {
                        throw new ArgumentException("Episode IDs are required for this search type.");
                    }

                    // Validate and parse episode IDs
                    var validEpisodeIds = parseEpisodeIds(request.EpisodeIds);
                    var episodeColumn = searchType == TalentSearchByType.EpisodeSamIds ? "fVersionSamId.`value`" : "fEpisodeId.`value`";

                    whereClause = $"AND {episodeColumn} IN ({buildInClause("epId", validEpisodeIds, parameters)})";

                    useWhereClause = true;

                    break;

                default:
                    throw new ArgumentException($"Unsupported search type: {request.SearchType}");
            }

            // Base query with placeholders for conditions
            var baseQuery = @"

                SELECT 
                    fEpisodeSeason.`value`,
                    fVersionSamId.`value`,
                    productionTypes.`value`,
                    fSeriesId.`value`,
                    fSeriesName.`value`,
                    fEpisodeShowNumber.`value`,
                    fEpisodeTitle.`value`,
                    fDistributionAirDate.`value`,
                    fSegmentContainerVideo.`value`,
                    fSegmentContainerElapsedTime.`value`,
                    fSegmentContainerSequenceNo.`value`,
                    fEpisodeId.`value`,
                    fDistributionDate.`value`,
                    TIME_TO_SEC(fSegmentContainerElapsedTime.`value`)
                FROM Fields fEpisodeSeries
                LEFT JOIN Fields fSeriesId ON fEpisodeSeries.`value` = fSeriesId.DotNetDataObjectid 
                    AND fSeriesId.FieldTypeid = UNHEX('<%Series.Id.MySql%>')
                LEFT JOIN Fields fSeriesName ON fSeriesId.DataObjectid = fSeriesName.DataObjectid 
                    AND fSeriesName.FieldTypeid = UNHEX('<%Series.Name.MySql%>')
                INNER JOIN Fields fEpisodeSeason ON fEpisodeSeries.DataObjectid = fEpisodeSeason.DataObjectid 
                    AND fEpisodeSeason.FieldTypeid = UNHEX('<%Episode.Season.MySql%>') {2}
                LEFT JOIN Fields fEpisodeShowNumber ON fEpisodeSeries.DataObjectid = fEpisodeShowNumber.DataObjectid 
                    AND fEpisodeShowNumber.FieldTypeid = UNHEX('<%Episode.ShowNumber.MySql%>')
                LEFT JOIN Fields fEpisodeTitle ON fEpisodeSeries.DataObjectid = fEpisodeTitle.DataObjectid 
                    AND fEpisodeTitle.FieldTypeid = UNHEX('<%Episode.Title.MySql%>')
                INNER JOIN Fields fEpisodeVersions ON fEpisodeSeries.DataObjectid = fEpisodeVersions.DataObjectid 
                    AND fEpisodeVersions.FieldTypeid = UNHEX('<%Episode.Versions.MySql%>')
                INNER JOIN DataObjects dVersions ON fEpisodeVersions.`value` = dVersions.collection

                INNER JOIN (
					SELECT fVersionProductionType.DataObjectid,
                           kProductionTypes.`value`
				    FROM Fields fVersionProductionType
                    LEFT JOIN KeyValuePair kProductionTypes ON kProductionTypes.setId = UNHEX('46AAA7D49F21F8498BD6A0D09A0A90F4') AND fVersionProductionType.`value` = kProductionTypes.`key`
                    WHERE fVersionProductionType.FieldTypeid = UNHEX('<%Version.Platform.MySql%>') {1}
                ) productionTypes ON dVersions.id = productionTypes.DataObjectid

                INNER JOIN Fields fVersionRundown ON dVersions.id = fVersionRundown.DataObjectid 
                    AND fVersionRundown.FieldTypeid = UNHEX('<%Version.Rundown.MySql%>')
                INNER JOIN Fields fVersionSamId ON dVersions.id = fVersionSamId.DataObjectid 
                    AND fVersionSamId.FieldTypeid = UNHEX('<%Version.SAMID.MySql%>')
                INNER JOIN Fields fDistributionSamId ON fVersionSamId.`value` = fDistributionSamId.`value` 
                    AND fDistributionSamId.FieldTypeid = UNHEX('<%Distribution.SAMID.MySql%>')
                LEFT JOIN Fields fDistributionAirDate ON fDistributionSamId.DataObjectid = fDistributionAirDate.DataObjectid 
                    AND fDistributionAirDate.FieldTypeid = UNHEX('<%Distribution.FirstAirOrPublishDate.MySql%>')
                INNER JOIN DataObjects dSegmentContainers ON fVersionRundown.`value` = dSegmentContainers.collection 
                    AND dSegmentContainers.`status` = 1
                INNER JOIN Fields fSegmentContainerVideo ON dSegmentContainers.id = fSegmentContainerVideo.DataObjectid 
                    AND fSegmentContainerVideo.FieldTypeid = UNHEX('<%SegmentContainer.Video.MySql%>')
                LEFT JOIN Fields fSegmentContainerElapsedTime ON dSegmentContainers.id = fSegmentContainerElapsedTime.DataObjectid 
                    AND fSegmentContainerElapsedTime.FieldTypeid = UNHEX('<%SegmentContainer.ElapsedTime.MySql%>')
                LEFT JOIN Fields fSegmentContainerSequenceNo ON dSegmentContainers.id = fSegmentContainerSequenceNo.DataObjectid 
                    AND fSegmentContainerSequenceNo.FieldTypeid = UNHEX('<%SegmentContainer.Sequence.MySql%>')
                LEFT JOIN Fields fEpisodeId ON fEpisodeSeries.DataObjectid = fEpisodeId.DataObjectid 
                    AND fEpisodeId.FieldTypeid = UNHEX('<%Episode.EpisodeCollectionId.MySql%>')
                LEFT JOIN Fields fDistributionDate ON fDistributionSamId.DataObjectid = fDistributionDate.DataObjectid 
                    AND fDistributionDate.FieldTypeid = UNHEX('<%Distribution.DistributionDate.MySql%>')
                {3} -- if a user 'copies' a version to a new distribution and different platform we need to filter out duplicate matches by Sam Id
                WHERE fEpisodeSeries.FieldTypeid = UNHEX('<%Episode.Series.MySql%>') {0}
                GROUP BY fEpisodeSeries.id,
                         fEpisodeSeason.`value`,
                         fVersionSamId.`value`,
                         productionTypes.`value`,
                         fSeriesId.`value`,
                         fSeriesName.`value`,
                         fEpisodeShowNumber.`value`,
                         fEpisodeTitle.`value`,
                         fDistributionAirDate.`value`,
                         fSegmentContainerVideo.`value`,
                         fSegmentContainerElapsedTime.`value`,
                         fSegmentContainerSequenceNo.`value`,
                         fEpisodeId.`value`,
                         fDistributionDate.`value`;

            ";

            // Determine which condition to use based on the search type
            string seriesCondition;
            string distributionCondition;

            if (useWhereClause)
            {
                seriesCondition = whereClause;
                distributionCondition = "";
            }
            else
            {
                seriesCondition = "AND fEpisodeSeries.`value` = @series";
                distributionCondition = @"
                    INNER JOIN Fields fDistributionPlatform
                        ON fDistributionSamId.DataObjectid = fDistributionPlatform.DataObjectid
                            AND fDistributionPlatform.FieldTypeid = UNHEX('<%Distribution.Platform.MySql%>') AND fDistributionPlatform.`value` = @platform
                    INNER JOIN Fields fDistributionDistributor
                        ON fDistributionSamId.DataObjectid = fDistributionDistributor.DataObjectid
                            AND fDistributionDistributor.FieldTypeid = UNHEX('<%Distribution.Distributor.MySql%>') AND fDistributionDistributor.`value` = @distributor";

                parameters.Add(new MySqlParameter("@series", MySqlDbType.String) { Value = request.Series });
                parameters.Add(new MySqlParameter("@platform", MySqlDbType.String) { Value = request.Platform.Value.ToString() });
                parameters.Add(new MySqlParameter("@distributor", MySqlDbType.String) { Value = request.Distributor });
            }

            string seasonFilter = string.IsNullOrEmpty(seasonCondition)
                ? ""
                : $"AND {seasonCondition}";

            // Format the query. {1} (the platform filter inside the productionTypes subquery) is intentionally
            // left blank, matching prior behaviour where platform filtering is applied via distributionCondition.
            var query = TableFields.Format(
                string.Format(baseQuery, seriesCondition, string.Empty, seasonFilter, distributionCondition)
            );

            return (query, parameters);
        }

        private List<SegmentTalentEpisode> getSegmentEpisodesFromQuery(
            DbConnection conn,
            DbTransaction transaction,
            string query,
            List<MySqlParameter> parameters)
        {
            var episodes = new List<SegmentTalentEpisode>();

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = query;
                cmd.Parameters.AddRange(parameters.ToArray());

                LambdaLogger.Log("getSegmentEpisodes query: " + query);

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        if (!result.IsDBNull(1))
                        {
                            var samId = result.GetStringLoose(1);

                            var episode = episodes.FirstOrDefault(e => e.SamId == samId);

                            if (episode != null && !result.IsDBNull(8))
                            {
                                int? sequence = GetSafeInt(result, 10);

                                if (sequence.HasValue && sequence.Value == -1)
                                {
                                    sequence = null;
                                }

                                episode.Segments.Add(new SegmentTalentSegment()
                                {
                                    DotNetDataObjectId = result.GetStringLoose(8),
                                    ElapsedTime = result.IsDBNull(9) ? null : result.GetStringLoose(9),
                                    Sequence = sequence,
                                    ElapsedTimeSeconds = GetSafeInt(result, 13)
                                });
                            }
                            else if (episode == null && !result.IsDBNull(0) && !result.IsDBNull(1) && !result.IsDBNull(2) && !result.IsDBNull(3) && !result.IsDBNull(4) && !result.IsDBNull(8))
                            {
                                int? sequence = GetSafeInt(result, 10);

                                if (sequence.HasValue && sequence.Value == -1)
                                {
                                    sequence = null;
                                }

                                episodes.Add(new SegmentTalentEpisode()
                                {
                                    Season = result.GetStringLoose(0),
                                    SamId = samId,
                                    Platform = result.GetStringLoose(2),
                                    SeriesId = result.GetStringLoose(3),
                                    SeriesName = result.GetStringLoose(4),
                                    ShowNumber = result.IsDBNull(5) ? null : result.GetStringLoose(5),
                                    Id = result.IsDBNull(11) ? null : result.GetStringLoose(11),
                                    DistributionDate = result.IsDBNull(12) ? null : result.GetStringLoose(12),
                                    Title = result.IsDBNull(6) ? null : result.GetStringLoose(6),
                                    AirDate = result.IsDBNull(7) ? null : result.GetStringLoose(7),
                                    Segments = new List<SegmentTalentSegment>()
                                    {
                                        new SegmentTalentSegment()
                                        {
                                            DotNetDataObjectId = result.GetStringLoose(8),
                                            ElapsedTime = result.IsDBNull(9) ? null : result.GetStringLoose(9),
                                            Sequence = sequence,
                                            ElapsedTimeSeconds = GetSafeInt(result, 13)
                                        }
                                    }
                                });
                            }
                        }
                    }
                }
            }

            return episodes;
        }

        private void addSegmentsToEpisodes(DbConnection conn, DbTransaction transaction, List<SegmentTalentEpisode> episodes, string firstName, string lastName, bool includeCharacter, bool filterTalent)
        {
            // Gather segment DotNetDataObjectIds
            var segmentDotNetDataObjectIds = episodes
                .SelectMany(e => e.Segments.Select(sc => sc.DotNetDataObjectId))
                .Distinct()
                .ToList();

            if (segmentDotNetDataObjectIds.Any())
            {
                // Fetch segments with additional data
                var segments = getSegments(conn, transaction, segmentDotNetDataObjectIds, includeCharacter, firstName, lastName);

                // Map segments back to episodes
                foreach (var episode in episodes)
                {
                    foreach (var segment in episode.Segments)
                    {
                        var matchingSegment = segments.FirstOrDefault(s => s.DotNetDataObjectId == segment.DotNetDataObjectId);
                        if (matchingSegment != null)
                        {
                            segment.Title = matchingSegment.Title;
                            segment.Talent = matchingSegment.Talent;
                            segment.ItemNumber = matchingSegment.ItemNumber;
                            segment.Id = matchingSegment.Id;
                            segment.SeriesId = matchingSegment.SeriesId;
                            segment.Season = matchingSegment.Season;
                            segment.SamId = matchingSegment.SamId;
                            segment.Type = matchingSegment.Type;
                            segment.ProdDate = matchingSegment.ProdDate;
                            segment.AdditionalRolesId = matchingSegment.AdditionalRolesId;
                            segment.KeyCharactersId = matchingSegment.KeyCharactersId;
                            segment.Keywords = matchingSegment.Keywords;
                            segment.Synopsis = matchingSegment.Synopsis;
                            segment.Summary = matchingSegment.Summary;
                            segment.Notes = matchingSegment.Notes;
                            segment.LegalNotes = matchingSegment.LegalNotes;
                            segment.Country = matchingSegment.Country;
                            segment.Company = matchingSegment.Company;
                            segment.Funders = matchingSegment.Funders;
                            segment.AlternateTitle = matchingSegment.AlternateTitle;
                            segment.OriginalReferenceNo = matchingSegment.OriginalReferenceNo;
                        }
                    }
                }
            }
        }

        private List<SegmentTalentSegment> getSegments(
            DbConnection conn,
            DbTransaction transaction,
            List<string> segmentDotNetDataObjectIds,
            bool includeCharacter,
            string firstName,
            string lastName,
            bool isSegmentId = false,
            string segmentIds = null)
        {
            var segments = new List<SegmentTalentSegment>();
            var funders = GetKeyValueMappings(conn, transaction, "2BA4770CA13C79F86676FD0577F12B64");
            var types = GetKeyValueMappings(conn, transaction, "3099BCF9EEA5D74C8A301405C4D41773");
            var countries = GetKeyValueMappings(conn, transaction, "70969E15518AE098571A2BD53E37394A");
            var whereClause = string.Empty;
            var parameters = new List<MySqlParameter>();

            if (isSegmentId)
            {
                if (string.IsNullOrEmpty(segmentIds))
                {
                    throw new ArgumentException("Segment IDs are required for this search type.");
                }

                // Validate and parse segment IDs
                var validSegmentIds = parseSegmentIds(segmentIds);

                whereClause = $"fSegmentSamId.`value` IN ({buildInClause("segId", validSegmentIds, parameters)})";
            }
            else
            {
                whereClause = $"fSegmentSamId.DotNetDataObjectid IN ({buildInClause("segObj", segmentDotNetDataObjectIds, parameters)})";
            }


            var query = TableFields.Format(string.Format(@"

                SELECT s.DotNetDataObjectid,
                       s.Title,
                       s.SamId,
                       s.Id,
                       s.Season,
                       s.ItemNo,
                       s.TypeId,
                       s.ProdDate,
                       fAdditionalRolesId.`value`,
                       fKeyCharactersId.`value`,
                       s.Keywords,
                       s.Synopsis,
                       s.Summary,
                       s.Notes,
                       s.LegalNotes,
                       s.CountryId,
                       s.FunderIds,
                       s.AlternateTitle,
                       s.OriginalReferenceNo,
                       s.Company,
                       s.SeriesName,
                       s.Series,
                       s.ElapsedTime,
                       TIME_TO_SEC(s.ElapsedTime),
                       s.SeriesId
                FROM (
                    SELECT fSegmentSamId.DotNetDataObjectid,
                           fSegmentTitle.`value` AS Title,
                           fSegmentSamId.`value` AS SamId,
                           fSegmentId.`value` AS Id,
                           fSegmentSeason.`value` AS Season,
                           fSegmentItemNo.`value` AS ItemNo,
                           fSegmentTypeId.`value` AS TypeId,
                           fSegmentProdDate.`value` AS ProdDate,
                           fSegmentRole.`value` AS Role,
                           fSeriesName.DataObjectid AS Series,
                           fSeriesName.`value` AS SeriesName,
                           fSegmentElapsedTime.`value` AS ElapsedTime,
                           fSegmentKeywords.`value` AS Keywords,
                           fSegmentSynopsis.`value` AS Synopsis,
                           fSegmentSummary.`value` AS Summary,
                           fSegmentNotes.`value` AS Notes,
                           fSegmentLegalNotes.`value` AS LegalNotes,
                           fSegmentCountryId.`value` AS CountryId,
                           fSegmentFunderIds.`value` AS FunderIds,
                           fSegmentAlternateTitle.`value` AS AlternateTitle,
                           fSegmentOriginalReferenceNo.`value` AS OriginalReferenceNo,
                           fSegmentCompany.`value` AS Company,
                           fSeriesId.`value` AS SeriesId
					FROM Fields fSegmentSamId
					LEFT JOIN Fields fSegmentTitle ON fSegmentSamId.DataObjectid = fSegmentTitle.DataObjectid AND fSegmentTitle.FieldTypeid = UNHEX('<%Segment.Title.MySql%>')
					LEFT JOIN Fields fSegmentId ON fSegmentSamId.DataObjectid = fSegmentId.DataObjectid AND fSegmentId.FieldTypeid = UNHEX('<%Segment.Id.MySql%>')
					LEFT JOIN Fields fSegmentSeason ON fSegmentSamId.DataObjectid = fSegmentSeason.DataObjectid AND fSegmentSeason.FieldTypeid = UNHEX('<%Segment.Season.MySql%>')
					LEFT JOIN Fields fSegmentItemNo ON fSegmentSamId.DataObjectid = fSegmentItemNo.DataObjectid AND fSegmentItemNo.FieldTypeid = UNHEX('<%Segment.ItemNo.MySql%>')
                    LEFT JOIN Fields fSegmentTypeId ON fSegmentSamId.DataObjectid = fSegmentTypeId.DataObjectid AND fSegmentTypeId.FieldTypeid = UNHEX('<%Segment.SegmentType.MySql%>')
					LEFT JOIN Fields fSegmentProdDate ON fSegmentSamId.DataObjectid = fSegmentProdDate.DataObjectid AND fSegmentProdDate.FieldTypeid = UNHEX('<%Segment.ProdDate.MySql%>')
					LEFT JOIN Fields fSegmentRole ON fSegmentSamId.DataObjectid = fSegmentRole.DataObjectid AND fSegmentRole.FieldTypeid = UNHEX('<%Segment.Roles.MySql%>')
					LEFT JOIN Fields fSegmentSeries ON fSegmentSamId.DataObjectid = fSegmentSeries.DataObjectid AND fSegmentSeries.FieldTypeid = UNHEX('<%Segment.Series.MySql%>')
					LEFT JOIN Fields fSegmentElapsedTime ON fSegmentSamId.DataObjectid = fSegmentElapsedTime.DataObjectid AND fSegmentElapsedTime.FieldTypeid = UNHEX('<%Segment.ElapsedTime.MySql%>')
					LEFT JOIN Fields fSegmentKeywords ON fSegmentSamId.DataObjectid = fSegmentKeywords.DataObjectid AND fSegmentKeywords.FieldTypeid = UNHEX('<%Segment.Keywords.MySql%>')
					LEFT JOIN Fields fSegmentSynopsis ON fSegmentSamId.DataObjectid = fSegmentSynopsis.DataObjectid AND fSegmentSynopsis.FieldTypeid = UNHEX('<%Segment.Synopsis.MySql%>')
					LEFT JOIN Fields fSegmentSummary ON fSegmentSamId.DataObjectid = fSegmentSummary.DataObjectid AND fSegmentSummary.FieldTypeid = UNHEX('<%Segment.Summary.MySql%>')
					LEFT JOIN Fields fSegmentNotes ON fSegmentSamId.DataObjectid = fSegmentNotes.DataObjectid AND fSegmentNotes.FieldTypeid = UNHEX('<%Segment.Notes.MySql%>')
					LEFT JOIN Fields fSegmentLegalNotes ON fSegmentSamId.DataObjectid = fSegmentLegalNotes.DataObjectid AND fSegmentLegalNotes.FieldTypeid = UNHEX('<%Segment.LegalNotes.MySql%>')
					LEFT JOIN Fields fSegmentCountryId ON fSegmentSamId.DataObjectid = fSegmentCountryId.DataObjectid AND fSegmentCountryId.FieldTypeid = UNHEX('<%Segment.Country.MySql%>')
					LEFT JOIN Fields fSegmentFunderIds ON fSegmentSamId.DataObjectid = fSegmentFunderIds.DataObjectid AND fSegmentFunderIds.FieldTypeid = UNHEX('<%Segment.Funders.MySql%>')
					LEFT JOIN Fields fSegmentAlternateTitle ON fSegmentSamId.DataObjectid = fSegmentAlternateTitle.DataObjectid AND fSegmentAlternateTitle.FieldTypeid = UNHEX('<%Segment.AlternateTitle.MySql%>')
					LEFT JOIN Fields fSegmentOriginalReferenceNo ON fSegmentSamId.DataObjectid = fSegmentOriginalReferenceNo.DataObjectid AND fSegmentOriginalReferenceNo.FieldTypeid = UNHEX('<%Segment.OriginalReferenceNo.MySql%>')
					LEFT JOIN Fields fSegmentCompany ON fSegmentSamId.DataObjectid = fSegmentCompany.DataObjectid AND fSegmentCompany.FieldTypeid = UNHEX('<%Segment.Company.MySql%>') 
					LEFT JOIN Fields fSeriesName ON fSegmentSeries.`value` = fSeriesName.DotNetDataObjectid AND fSeriesName.FieldTypeid = UNHEX('<%Series.Name.MySql%>')
					LEFT JOIN Fields fSeriesId ON fSegmentSeries.`value` = fSeriesId.DotNetDataObjectid AND fSeriesId.FieldTypeid = UNHEX('<%Series.Id.MySql%>')
                    WHERE fSegmentSamId.FieldTypeid = UNHEX('<%Segment.SamId.MySql%>') AND {0}
                ) s
                LEFT JOIN Fields fAdditionalRolesId ON s.Role = fAdditionalRolesId.DotNetDataObjectid 
                    AND fAdditionalRolesId.FieldTypeid = UNHEX('<%Role.Roles.MySql%>')
                LEFT JOIN Fields fKeyCharactersId ON fAdditionalRolesId.DataObjectid = fKeyCharactersId.DataObjectid 
                    AND fKeyCharactersId.FieldTypeid = UNHEX('<%Role.KeyCharacters.MySql%>')
                GROUP BY s.DotNetDataObjectid, 
                         s.Title, 
                         s.SamId, 
                         s.Id, 
                         s.Season, 
                         s.ItemNo, 
                         s.TypeId, 
                         s.ProdDate, 
                         fAdditionalRolesId.`value`, 
                         fKeyCharactersId.`value`,
                         s.Series,
                         s.SeriesName,
                         s.ElapsedTime,
                         s.Keywords,
                         s.Synopsis,
                         s.Summary,
                         s.Notes,
                         s.LegalNotes,
                         s.CountryId,
                         s.FunderIds,
                         s.AlternateTitle,
                         s.OriginalReferenceNo,
                         s.Company,
                         s.SeriesId;

            ", whereClause));

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = query;
                cmd.Parameters.AddRange(parameters.ToArray());

                LambdaLogger.Log("getSegments query: " + query);

                using (var reader = cmd.ExecuteReader())
                {
                    LambdaLogger.Log("reader.HasRows: " + reader.HasRows.ToString());

                    while (reader.Read())
                    {
                        LambdaLogger.Log("!reader.IsDBNull(0)" + (!reader.IsDBNull(0)));

                        if (!reader.IsDBNull(0))
                        {
                            var segment = new SegmentTalentSegment()
                            {
                                DotNetDataObjectId = reader.GetStringLoose(0),
                                Title = reader.IsDBNull(1) ? null : reader.GetStringLoose(1),
                                SamId = reader.IsDBNull(2) ? null : reader.GetStringLoose(2),
                                Id = reader.IsDBNull(3) ? null : reader.GetStringLoose(3),
                                Season = reader.IsDBNull(4) ? null : reader.GetStringLoose(4),
                                ItemNumber = reader.IsDBNull(5) ? null : reader.GetStringLoose(5),
                                TypeId = reader.IsDBNull(6) ? -1 : reader.GetInt32(6),
                                ProdDate = reader.IsDBNull(7) ? null : reader.GetStringLoose(7).Replace("[", "").Replace("\",\"", ",").Replace("]", ""),
                                AdditionalRolesId = reader.IsDBNull(8) ? null : reader.GetStringLoose(8),
                                KeyCharactersId = reader.IsDBNull(9) ? null : reader.GetStringLoose(9),
                                Keywords = reader.IsDBNull(10) ? null : reader.GetStringLoose(10),
                                Synopsis = reader.IsDBNull(11) ? null : reader.GetStringLoose(11),
                                Summary = reader.IsDBNull(12) ? null : reader.GetStringLoose(12),
                                Notes = reader.IsDBNull(13) ? null : reader.GetStringLoose(13),
                                LegalNotes = reader.IsDBNull(14) ? null : reader.GetStringLoose(14),
                                CountryId = reader.IsDBNull(15) ? -1 : reader.GetInt32(15),
                                FunderIds = reader.IsDBNull(16) ? null : reader.GetStringLoose(16),
                                AlternateTitle = reader.IsDBNull(17) ? null : reader.GetStringLoose(17),
                                OriginalReferenceNo = reader.IsDBNull(18) ? null : reader.GetStringLoose(18),
                                Company = reader.IsDBNull(19) ? null : reader.GetStringLoose(19),
                                SeriesName = reader.IsDBNull(20) ? null : reader.GetStringLoose(20),
                                Series = reader.IsDBNull(21) ? Guid.Empty : reader.GetGuid(21),
                                OriginalElapsedTime = reader.IsDBNull(22) ? null : reader.GetStringLoose(22),
                                OriginalElapsedTimeSeconds = reader.IsDBNull(23) ? 0 : reader.GetInt32(23),
                                SeriesId = reader.IsDBNull(24) ? null : reader.GetStringLoose(24)
                            };

                            segment.Type = TransformIdsToNames(segment.TypeId.ToString(), types, false);
                            segment.Country = TransformIdsToNames(segment.CountryId.ToString(), countries, false);
                            segment.Funders = TransformIdsToNames(segment.FunderIds, funders, false);

                            segments.Add(segment);
                        }
                    }
                }
            }

            LambdaLogger.Log("Segments: " + segments.Count);
            LambdaLogger.Log("Segment KeyCharactersId Ids: " + segments.Select(s => s.KeyCharactersId).Where(id => !string.IsNullOrWhiteSpace(id)).Count());
            LambdaLogger.Log("Segment AdditionalRolesId Ids: " + segments.Select(s => s.AdditionalRolesId).Where(id => !string.IsNullOrWhiteSpace(id)).Count());

            // Fetch talent data and map it to segments
            var collectionIds = segments
                .SelectMany(s => new[] { s.KeyCharactersId, s.AdditionalRolesId })
                .Where(id => !string.IsNullOrEmpty(id))
                .Distinct()
                .ToList();

            LambdaLogger.Log("Segment Talent Collection Ids: " + collectionIds.Count);

            if (collectionIds.Any())
            {
                var talent = getTalent(conn, transaction, collectionIds, includeCharacter, firstName, lastName);

                foreach (var segment in segments)
                {
                    var talentList = new List<SegmentTalent>();

                    if (!string.IsNullOrEmpty(segment.KeyCharactersId) && talent.ContainsKey(segment.KeyCharactersId))
                    {
                        talentList = talent[segment.KeyCharactersId];
                    }

                    if (!string.IsNullOrEmpty(segment.AdditionalRolesId) && talent.ContainsKey(segment.AdditionalRolesId))
                    {
                        if (talentList == null)
                        {
                            talentList = new List<SegmentTalent>();
                        }

                        talentList.AddRange(talent[segment.AdditionalRolesId]);
                    }

                    segment.Talent = talentList.OrderBy(t => t.Name).ToList();
                }
            }

            //var seriesRateDate = getRateData(segments, conn, transaction);
            //matchRatesToSegments(segments, seriesRateDate, conn, transaction);
            //populateProdDateForSesameSegments(segments);

            return segments;
        }

        private Dictionary<Guid, ParticipantControls> getRates(List<SegmentTalentSegment> segments, DbConnection conn, DbTransaction transaction)
        {
            var uniqueSeries = segments
                .Select(s => s.Series)
                .Where(series => series != Guid.Empty)
                .Distinct()
                .ToList();

            var seriesRateData = new Dictionary<Guid, ParticipantControls>();

            var query = TableFields.Format(string.Format(@"

                SELECT series,
                      `function`,
                      guild,
                      rate,
                      perf
                FROM SeriesParticipantControls
                WHERE series IN ({0});

            ", string.Join(", ", uniqueSeries.Select(s => $"UNHEX('{getGuidForMySql(s)}')"))));

            // Dictionary to store contract rates by key: (ParticipantId, Function, Series, Season, Guild)
            var contractRates = new Dictionary<string, string>();

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = query;

                using (var result = cmd.ExecuteReader())
                {
                    while (result.Read())
                    {
                        var series = result.GetGuid(0);
                        var function = result.GetInt32(1);
                        var guild = result.GetInt32(2);
                        var rate = result.GetInt32(3);
                        var perf = result.GetInt32(4);

                        if (!seriesRateData.TryGetValue(series, out var controls))
                        {
                            controls = new ParticipantControls { seriesId = series, functions = new List<FunctionParticipantControl>() };
                            seriesRateData[series] = controls;
                        }

                        var functionControl = controls.functions.FirstOrDefault(f => f.function == function);
                        if (functionControl == null)
                        {
                            functionControl = new FunctionParticipantControl { function = function, guilds = new List<GuildParticipantControl>() };
                            controls.functions.Add(functionControl);
                        }

                        var guildControl = functionControl.guilds.FirstOrDefault(g => g.guild == guild);
                        if (guildControl == null)
                        {
                            guildControl = new GuildParticipantControl { guild = guild, rates = new List<RateParticipantControl>() };
                            functionControl.guilds.Add(guildControl);
                        }

                        var rateControl = guildControl.rates.FirstOrDefault(r => r.rate == rate);
                        if (rateControl == null)
                        {
                            rateControl = new RateParticipantControl { rate = rate, perfs = new List<PerfParticipantControl>() };
                            guildControl.rates.Add(rateControl);
                        }

                        var perfControl = new PerfParticipantControl { perf = perf };
                        rateControl.perfs.Add(perfControl);
                    }
                }
            }

            return seriesRateData;
        }

        private void populateProdDateForSesameSegments(List<SegmentTalentSegment> segments)
        {
            var sesameSegmentsWithNoProdDate = segments.Where(s => s.Series == new Guid("f4f1b67c-acee-e911-bf57-129d27a4875a") && string.IsNullOrEmpty(s.ProdDate)).ToList();

            foreach (var segment in sesameSegmentsWithNoProdDate)
            {
                foreach (var talent in segment.Talent)
                {
                    if (string.IsNullOrEmpty(talent.PerformanceDate))
                    {
                        segment.ProdDate = talent.PerformanceDate;
                    }
                    else
                    {
                        switch (segment.Season)
                        {
                            case "53":
                                segment.ProdDate = "2/01/2022";
                                break;
                            case "52":
                                segment.ProdDate = "11/1/2020";
                                break;
                            case "51":
                                segment.ProdDate = "1/30/2020";
                                break;
                            case "50":
                                segment.ProdDate = "11/1/2018";
                                break;
                            case "49":
                                segment.ProdDate = "11/1/2017";
                                break;
                            case "48":
                                segment.ProdDate = "11/1/2016";
                                break;
                            case "47":
                                segment.ProdDate = "3/1/2016";
                                break;
                            case "46":
                                segment.ProdDate = "5/1/2015";
                                break;
                            case "45":
                                segment.ProdDate = "11/1/2013";
                                break;
                            case "44":
                                segment.ProdDate = "11/1/2012";
                                break;
                            case "43":
                                segment.ProdDate = "4/1/2012";
                                break;
                            case "42":
                                segment.ProdDate = "3/1/2011";
                                break;
                            case "41":
                                segment.ProdDate = "11/1/2009";
                                break;
                            case "40":
                                segment.ProdDate = "2/1/2009";
                                break;
                            case "39":
                                segment.ProdDate = "3/1/2008";
                                break;
                        }
                    }
                }
            }
        }

        private void addRatesToSegments(List<SegmentTalentSegment> segments, Dictionary<Guid, ParticipantControls> seriesRateData, DbConnection conn, DbTransaction transaction)
        {
            var rates = GetKeyValueMappings(conn, transaction, "141C1B4ABED811E9BF57129D27A4875A");

            foreach (var segment in segments)
            {
                if (!seriesRateData.TryGetValue(segment.Series, out var controls))
                {
                    continue; // Skip if no matching series
                }

                foreach (var talent in segment.Talent)
                {
                    talent.Rate = "UNASSIGNED";

                    var functionControl = controls.functions.FirstOrDefault(f => f.function == talent.FunctionId);
                    if (functionControl == null) continue;

                    var guildControl = functionControl.guilds.FirstOrDefault(g => g.guild == talent.GuildId);
                    if (guildControl == null) continue;

                    // Flatten all rates and associated perf classes
                    var matchingRate = guildControl.rates
                        .SelectMany(rate => rate.perfs.Select(perf => new { rate.rate, perf.perf }))
                        .FirstOrDefault(rp => rp.perf == talent.PerformanceClassId);

                    if (matchingRate != null)
                    {
                        talent.Rate = TransformIdsToNames(matchingRate.rate.ToString(), rates, false);
                    }
                }
            }
        }

        private Dictionary<string, List<SegmentTalent>> getTalent(
            DbConnection conn,
            DbTransaction transaction,
            List<string> collectionIds,
            bool includeCharacter,
            string firstName,
            string lastName)
        {
            var talentDict = new Dictionary<string, List<SegmentTalent>>();
            var talentFilters = new List<string>();
            var parameters = new List<MySqlParameter>();

            var functions = GetKeyValueMappings(conn, transaction, "2AD77C16BED711E9BF57129D27A4875A");
            var performanceClasses = GetKeyValueMappings(conn, transaction, "E6EFC2D9CE8C11E9BF57129D27A4875A");
            var paycodes = GetKeyValueMappings(conn, transaction, "9B002D233F5283C690B8C9749EF5D336");
            var hireTypes = GetKeyValueMappings(conn, transaction, "4A3F18D1A83711EBA705126CC98F7A19");
            var payModes = GetKeyValueMappings(conn, transaction, "B594C3ACBFC511EBA705126CC98F7A19");

            if (!string.IsNullOrEmpty(firstName))
            {
                talentFilters.Add("fFirstName.`value` LIKE @firstName");
                parameters.Add(new MySqlParameter("@firstName", MySqlDbType.String) { Value = $"%{firstName}%" });
            }

            if (!string.IsNullOrEmpty(lastName))
            {
                talentFilters.Add("fLastName.`value` LIKE @lastName");
                parameters.Add(new MySqlParameter("@lastName", MySqlDbType.String) { Value = $"%{lastName}%" });
            }

            // Build the dynamic WHERE clause
            var talentWhereClause = talentFilters.Any()
                ? $"AND {string.Join(" AND ", talentFilters)}"
                : string.Empty;

            var extraColumns = includeCharacter
                ? ", characters.`name`"
                : ", NULL";

            // Character is a display attribute, so both joins are LEFT: a ParticipantContainer with no
            // character (common on older segments / legacy series) or a character value that doesn't
            // resolve to a Roles row must still render with a blank Role — never be silently dropped.
            // (INNER here was the character-report counterpart of the EAV drop bug.) The Role column
            // simply shows blank for those rows.
            var extraJoins = includeCharacter
                ? @"LEFT JOIN Fields fCharacter ON roles.id = fCharacter.DataObjectid AND fCharacter.FieldTypeid = UNHEX('<%ParticipantContainer.Character.MySql%>')
                    LEFT JOIN Roles characters ON fCharacter.`value` = characters.id"
                : string.Empty;

            var query = TableFields.Format(string.Format(@"

                SELECT  MIN(roles.collection),
                        fParticipantId.`value` AS participantId,
                        fName.`value` AS `name`,
                        fFirstName.`value` AS `first`,
                        fLastName.`value` AS `last`,
                        fPaycode.`value` AS paycode,
                        fPerformanceClass.`value` AS performanceClass,
                        CONCAT('""', GROUP_CONCAT(DISTINCT fPerformanceDate.`value`), '""') AS performanceDate,
                        fFunction.`value` AS `function`,
                        fMiddleInitial.`value` AS middle,
                        -- fGuild.`value` AS guild,
                        NULL AS guild,
                        fHireType.`value`,
                        fIsMinor.`value`,
                        CASE
                            WHEN fEin.value IS NULL OR fEin.value = '' THEN fEin.value
                            WHEN REPLACE(fEin.value, '-', '') REGEXP '^[0-9]{{9}}$'
                                 AND REPLACE(fEin.value, '-', '') != '000000000'
                                THEN fEin.value
                            ELSE NULL
                        END AS Ein,
                        fPension.`value`,
					    CASE
						    WHEN fParticipantStatus.`value` = 4 THEN 'Yes'
						    ELSE 'No'
					    END AS Deceased,
                        fIsStaff.`value`,
                        fLoanoutCompany.`value`,
                        HEX(fCollections.DataObjectid) AS rolesDataObjectId
                        {0} -- Extra details if applicable
                FROM DataObjects roles
                INNER JOIN Fields fParticipant 
                    ON roles.id = fParticipant.DataObjectid 
                    AND fParticipant.FieldTypeid = UNHEX('<%ParticipantContainer.Participant.MySql%>')
                INNER JOIN Fields fParticipantId 
                    ON fParticipant.`value` = fParticipantId.DotNetDataObjectid 
                    AND fParticipantId.FieldTypeid = UNHEX('<%Participant.Id.MySql%>')
                LEFT JOIN Fields fName 
                    ON fParticipantId.DataObjectid = fName.DataObjectid 
                    AND fName.FieldTypeid = UNHEX('<%Participant.FullName.MySql%>')
                LEFT JOIN Fields fFirstName 
                    ON fParticipantId.DataObjectid = fFirstName.DataObjectid 
                    AND fFirstName.FieldTypeid = UNHEX('<%Participant.FirstName.MySql%>')
                LEFT JOIN Fields fMiddleInitial 
                    ON fParticipantId.DataObjectid = fMiddleInitial.DataObjectid 
                    AND fMiddleInitial.FieldTypeid = UNHEX('<%Participant.MiddleInitial.MySql%>')
                LEFT JOIN Fields fLastName 
                    ON fParticipantId.DataObjectid = fLastName.DataObjectid 
                    AND fLastName.FieldTypeid = UNHEX('<%Participant.LastName.MySql%>')
                LEFT JOIN Fields fPerformanceDate 
                    ON roles.id = fPerformanceDate.DataObjectid 
                    AND fPerformanceDate.FieldTypeid = UNHEX('<%ParticipantContainer.PerformanceDate.MySql%>')
                LEFT JOIN Fields fFunction 
                    ON roles.id = fFunction.DataObjectid 
                    AND fFunction.FieldTypeid = UNHEX('<%ParticipantContainer.Function.MySql%>')
                -- INNER JOIN Fields fGuild 
                --     ON roles.id = fGuild.DataObjectid 
                --     AND fGuild.FieldTypeid = UNHEX('<%ParticipantContainer.Guild.MySql%>')
                LEFT JOIN Fields fPerformanceClass
                    ON roles.id = fPerformanceClass.DataObjectid 
                    AND fPerformanceClass.FieldTypeid = UNHEX('<%ParticipantContainer.PerformanceClass.MySql%>')
                LEFT JOIN Fields fPaycode
                    ON roles.id = fPaycode.DataObjectid 
                    AND fPaycode.FieldTypeid = UNHEX('<%ParticipantContainer.Paycode.MySql%>')
                LEFT JOIN Fields fHireType ON fParticipantId.DataObjectid = fHireType.DataObjectid AND fHireType.FieldTypeid = UNHEX('<%Participant.HireType.MySql%>')
				LEFT JOIN Fields fIsMinor ON fParticipantId.DataObjectid = fIsMinor.DataObjectid AND fIsMinor.FieldTypeid = UNHEX('<%Participant.IsMinor.MySql%>')
                LEFT JOIN Fields fEin ON fParticipantId.DataObjectid = fEin.DataObjectid AND fEin.FieldTypeid = UNHEX('<%Participant.LoanoutEIN.MySql%>')
                LEFT JOIN Fields fPension ON fParticipantId.DataObjectid = fPension.DataObjectid AND fPension.FieldTypeid = UNHEX('<%Participant.Pension.MySql%>')
                LEFT JOIN Fields fParticipantStatus ON fParticipantId.DataObjectid = fParticipantStatus.DataObjectid AND fParticipantStatus.FieldTypeid = UNHEX('<%Participant.Status.MySql%>')
                LEFT JOIN Fields fIsStaff ON fParticipantId.DataObjectid = fIsStaff.DataObjectid AND fIsStaff.FieldTypeid = UNHEX('<%Participant.IsStaff.MySql%>')
                LEFT JOIN Fields fLoanoutCompany ON fParticipantId.DataObjectid = fLoanoutCompany.DataObjectid AND fLoanoutCompany.FieldTypeid = UNHEX('<%Participant.LoanoutCompany.MySql%>')
                INNER JOIN Fields fCollections
                    ON roles.collection = fCollections.`value` 
                    AND ( fCollections.FieldTypeid = UNHEX('656BA779B7112B40B791D6EC09D639DB') OR fCollections.FieldTypeid = UNHEX('644CDD7BB7988E49AB6D2D8C5374C937') )
                {1} -- Extra joins if applicable
                WHERE roles.`status` = 1 
                        AND roles.templateId = UNHEX('A8534EB010A8DD44819C60D7FFD49873')
                        AND roles.collection IN ({2})
                        {3} -- Inject dynamic filters
                GROUP BY fParticipantId.`value`,
                         fName.`value`,
                         fFirstName.`value`,
                         fLastName.`value`,
                         fPaycode.`value`,
                         fPerformanceClass.`value`,
                         fFunction.`value`,
                         fMiddleInitial.`value`,
		                 fParticipant.`value`,
                         -- fGuild.`value`,
                         fHireType.`value`,
                         fIsMinor.`value`,
                         fEin.`value`,
                         fPension.`value`,
					     fParticipantStatus.`value`,
                         fIsStaff.`value`,
                         fLoanoutCompany.`value`,
                         fCollections.DataObjectid
                         {0} -- Extra group by if applicable;

            ", extraColumns, extraJoins, buildInClause("coll", collectionIds, parameters), talentWhereClause));

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = query;
                cmd.Parameters.AddRange(parameters.ToArray());

                LambdaLogger.Log("getTalent query: " + query);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var collectionId = !reader.IsDBNull(0) ? reader.GetStringLoose(0) : null;

                        // Skip this record if CollectionId is null
                        if (string.IsNullOrEmpty(collectionId))
                            continue;

                        var talent = new SegmentTalent
                        {
                            Id = !reader.IsDBNull(1) ? reader.GetStringLoose(1) : null,
                            Name = !reader.IsDBNull(2) ? reader.GetStringLoose(2) : null,
                            FirstName = !reader.IsDBNull(3) ? reader.GetStringLoose(3) : null,
                            LastName = !reader.IsDBNull(4) ? reader.GetStringLoose(4) : null,
                            PaycodeId = !reader.IsDBNull(5) ? reader.GetInt32(5) : -1,
                            PerformanceClassId = !reader.IsDBNull(6) ? reader.GetInt32(6) : -1,
                            PerformanceDate = !reader.IsDBNull(7) ? reader.GetStringLoose(7) : null,
                            FunctionId = !reader.IsDBNull(8) ? reader.GetInt32(8) : -1,
                            MiddleInitial = !reader.IsDBNull(9) ? reader.GetStringLoose(9) : null,
                            GuildId = !reader.IsDBNull(10) ? reader.GetInt32(10) : -1,
                            PayeeTypeId = !reader.IsDBNull(11) ? reader.GetInt32(11) : -1,
                            IsMinor = !reader.IsDBNull(12) && reader.GetStringLoose(12).Trim().Equals("true", StringComparison.OrdinalIgnoreCase),
                            Ein = !reader.IsDBNull(13) ? reader.GetStringLoose(13) : null,
                            Pension = !reader.IsDBNull(14) && reader.GetStringLoose(14).Trim().Equals("true", StringComparison.OrdinalIgnoreCase),
                            Deceased = !reader.IsDBNull(15) ? reader.GetStringLoose(15) : null,
                            IsStaff = !reader.IsDBNull(16) && reader.GetStringLoose(16).Trim().Equals("true", StringComparison.OrdinalIgnoreCase),
                            LoanoutCompany = !reader.IsDBNull(17) ? reader.GetStringLoose(17) : null,
                            RolesDataObjectId = !reader.IsDBNull(18) ? reader.GetStringLoose(18) : null,
                            Character = !reader.IsDBNull(19) ? reader.GetStringLoose(19) : null
                        };

                        if (talent.PayeeTypeId == 3)
                        {
                            talent.PayeeName = talent.LoanoutCompany;
                        }
                        else if ((new[] { 1, 2 }).Contains(talent.PayeeTypeId))
                        {
                            talent.PayeeName = talent.Name;
                        }

                        if (talent.PayeeTypeId == 1)
                        {
                            if (talent.IsStaff)
                            {
                                talent.PayModeId = 1;
                            }
                            else
                            {
                                talent.PayModeId = 2;
                            }
                        }
                        else if ((new[] { 2, 3, 4, 5 }).Contains(talent.PayeeTypeId))
                        {
                            talent.PayModeId = 3;
                        }

                        talent.Paycode = TransformIdsToNames(talent.PaycodeId.ToString(), paycodes, false);
                        talent.Function = TransformIdsToNames(talent.FunctionId.ToString(), functions, false);
                        talent.PerformanceClass = TransformIdsToNames(talent.PerformanceClassId.ToString(), performanceClasses, false);
                        talent.PayeeType = TransformIdsToNames(talent.PayeeTypeId.ToString(), hireTypes, false);
                        talent.PayMode = TransformIdsToNames(talent.PayModeId.ToString(), payModes, false);

                        if (!talentDict.ContainsKey(collectionId))
                        {
                            talentDict[collectionId] = new List<SegmentTalent>();
                        }

                        talentDict[collectionId].Add(talent);
                    }
                }
            }

            // Row-grain identity of everything that actually rendered. getTalent groups talent by the
            // owning roles data object (fCollections.DataObjectid) across BOTH the KeyCharacters and
            // AdditionalRoles collections, so we key on that object id — not on the collection, which
            // would double-count a participant present in both collections of the same roles object.
            // Each talent carries its participant id, FunctionId (-1 when absent) and PerformanceClassId
            // (-1 when absent), mirroring the anchor's
            // (HEX(fCollections.DataObjectid), participant, IFNULL(function,'-1'), IFNULL(perfClass,'-1')).
            var renderedRowKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kvp in talentDict)
            {
                foreach (var t in kvp.Value)
                {
                    if (string.IsNullOrWhiteSpace(t.Id))
                        continue;

                    renderedRowKeys.Add(makeTalentRowKey(t.RolesDataObjectId, t.Id, t.FunctionId.ToString(), t.PerformanceClassId.ToString()));
                }
            }

            _lastDropCheck = runSegmentTalentDropCheck(conn, transaction, collectionIds, firstName, lastName, renderedRowKeys);

            return talentDict;
        }

        // Independent preflight: recompute the set of talent ROWS the report SHOULD contain straight
        // from the anchor (ParticipantContainer existence + participant link), mirroring ONLY the
        // report's row-affecting conditions (scope, spine, name filter) and NONE of its optional
        // attribute joins. The grain is (roles data object, participant, function, performance class) —
        // see makeTalentRowKey — so a participant dropped from one role/segment but surviving in another
        // is caught, unlike the older participant-only check. Any expected row not rendered was silently
        // dropped (e.g. by a re-INNER-joined attribute like the historical EIN bug). include-character is
        // deliberately NOT a factor here: the report LEFT-joins character (a participant with no character
        // still renders with a blank Role), so character never adds or removes a row and must not narrow
        // the anchor either. Fail-safe: any error leaves the check unevaluated.
        private ReconciliationStatus runSegmentTalentDropCheck(
            DbConnection conn,
            DbTransaction transaction,
            List<string> collectionIds,
            string firstName,
            string lastName,
            HashSet<string> renderedRowKeys)
        {
            var status = new ReconciliationStatus();

            try
            {
                if (collectionIds == null || !collectionIds.Any())
                {
                    return status; // nothing in scope; leave unevaluated
                }

                var parameters = new List<MySqlParameter>();

                var nameJoins = string.Empty;
                var nameWhere = string.Empty;
                if (!string.IsNullOrEmpty(firstName))
                {
                    nameJoins += " LEFT JOIN Fields fFirstName ON fParticipantId.DataObjectid = fFirstName.DataObjectid AND fFirstName.FieldTypeid = UNHEX('<%Participant.FirstName.MySql%>')";
                    nameWhere += " AND fFirstName.`value` LIKE @firstName";
                    parameters.Add(new MySqlParameter("@firstName", MySqlDbType.String) { Value = $"%{firstName}%" });
                }
                if (!string.IsNullOrEmpty(lastName))
                {
                    nameJoins += " LEFT JOIN Fields fLastName ON fParticipantId.DataObjectid = fLastName.DataObjectid AND fLastName.FieldTypeid = UNHEX('<%Participant.LastName.MySql%>')";
                    nameWhere += " AND fLastName.`value` LIKE @lastName";
                    parameters.Add(new MySqlParameter("@lastName", MySqlDbType.String) { Value = $"%{lastName}%" });
                }

                var inClause = buildInClause("coll", collectionIds, parameters);

                // Function and PerformanceClass are LEFT-joined (like the report) so their absence can't
                // itself drop a row; IFNULL('-1') matches SegmentTalent.FunctionId / PerformanceClassId's
                // sentinel for a missing value. We key on HEX(fCollections.DataObjectid) — the roles data
                // object owning both collections — so a participant appearing in both the KeyCharacters
                // and AdditionalRoles collections of the same object is ONE expected row, matching how
                // getTalent groups (it collapses both collections into a single rendered row).
                var query = TableFields.Format($@"
                    SELECT DISTINCT HEX(fCollections.DataObjectid), fParticipantId.`value`, IFNULL(fFunction.`value`, '-1'), IFNULL(fPerformanceClass.`value`, '-1')
                    FROM DataObjects roles
                    INNER JOIN Fields fParticipant ON roles.id = fParticipant.DataObjectid AND fParticipant.FieldTypeid = UNHEX('<%ParticipantContainer.Participant.MySql%>')
                    INNER JOIN Fields fParticipantId ON fParticipant.`value` = fParticipantId.DotNetDataObjectid AND fParticipantId.FieldTypeid = UNHEX('<%Participant.Id.MySql%>')
                    LEFT JOIN Fields fFunction ON roles.id = fFunction.DataObjectid AND fFunction.FieldTypeid = UNHEX('<%ParticipantContainer.Function.MySql%>')
                    LEFT JOIN Fields fPerformanceClass ON roles.id = fPerformanceClass.DataObjectid AND fPerformanceClass.FieldTypeid = UNHEX('<%ParticipantContainer.PerformanceClass.MySql%>')
                    INNER JOIN Fields fCollections ON roles.collection = fCollections.`value`
                        AND ( fCollections.FieldTypeid = UNHEX('656BA779B7112B40B791D6EC09D639DB') OR fCollections.FieldTypeid = UNHEX('644CDD7BB7988E49AB6D2D8C5374C937') )
                    {nameJoins}
                    WHERE roles.`status` = 1
                        AND roles.templateId = UNHEX('A8534EB010A8DD44819C60D7FFD49873')
                        AND roles.collection IN ({inClause}) {nameWhere};
                ");

                var expected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = query;
                    cmd.Parameters.AddRange(parameters.ToArray());

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (!reader.IsDBNull(0) && !reader.IsDBNull(1))
                            {
                                var functionToken = reader.IsDBNull(2) ? "-1" : reader.GetStringLoose(2);
                                var perfClassToken = reader.IsDBNull(3) ? "-1" : reader.GetStringLoose(3);
                                expected.Add(makeTalentRowKey(reader.GetStringLoose(0), reader.GetStringLoose(1), functionToken, perfClassToken));
                            }
                        }
                    }
                }

                var dropped = expected.Where(key => !renderedRowKeys.Contains(key)).ToList();

                status.Evaluated = true;
                status.Passed = dropped.Count == 0;

                if (status.Passed)
                {
                    status.Summary = "PASS — all talent rows are accounted for. No talent was dropped from this report.";
                }
                else
                {
                    var droppedParticipantIds = dropped.Select(getParticipantFromRowKey)
                        .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

                    status.Summary = $"WARNING — talent was dropped from this report, affecting {droppedParticipantIds.Count:N0} participant(s). "
                        + "Review the rows below and investigate before relying on this report.";

                    var missingFieldsById = getDroppedParticipantDetail(conn, transaction, droppedParticipantIds);
                    foreach (var key in dropped)
                    {
                        var pid = getParticipantFromRowKey(key);
                        var missing = missingFieldsById.TryGetValue(pid, out var fields) && !string.IsNullOrEmpty(fields)
                            ? fields
                            : "reason undetermined";
                        status.Details.Add($"Participant {pid} (function {getFunctionFromRowKey(key)}) — missing: {missing}");
                    }
                }
            }
            catch (Exception ex)
            {
                LambdaLogger.Log("runSegmentTalentDropCheck failed (report still generated): " + ex);
                status.Evaluated = false;
                status.Summary = "Data-integrity check could not be evaluated for this report.";
            }

            return status;
        }

        // Composite identity for a single talent row, shared by both drop checks. It is the report's
        // effective rendered grain minus participant-dependent attributes. The segment report keys on
        // (roles data object, participant, function, performance class) — the roles object owns both the
        // KeyCharacters and AdditionalRoles collections, and getTalent groups across both, so keying on
        // the object (not a single collection) is what stops a participant present in both collections
        // from being falsely reported as dropped. The music report keys on (audio collection, participant,
        // function). The same key is built on the anchor (SQL) side and the rendered (in-memory) side so a
        // set-membership comparison detects any per-row silent drop — not merely participants who vanish
        // entirely. Set (not multiset) semantics are correct: the report only ever de-dups or fans out
        // rows, never drops a copy within a key, so "expected key present at least once" has no false
        // positives. Widen the key here (e.g. add paycode) to make the check finer; both sides stay in
        // sync because they call this one helper.
        private const char TalentRowKeyDelimiter = '|';

        // performanceClassToken is optional: the segment report keys at the
        // (roles object, participant, function, performance class) grain, while the music report keys at
        // (audio collection, participant, function). Pass null to omit the perf-class component; both
        // sides of a given report must pass it consistently (the expected and rendered sets are only
        // ever compared within one report, never across the two).
        private static string makeTalentRowKey(string collection, string participantId, string functionToken, string performanceClassToken = null)
        {
            var baseKey = string.Concat(
                collection ?? string.Empty, TalentRowKeyDelimiter,
                participantId ?? string.Empty, TalentRowKeyDelimiter,
                normalizeIdToken(functionToken));

            return performanceClassToken == null
                ? baseKey
                : string.Concat(baseKey, TalentRowKeyDelimiter, normalizeIdToken(performanceClassToken));
        }

        // Real function / performance-class ids are positive; each report uses a different non-positive
        // sentinel for "no value" (segment -1, music 0 via Convert.ToInt32(null)). Collapse null/empty and
        // any non-positive value to one canonical token so the anchor and rendered sides agree no matter
        // which sentinel a report happens to use — removing a latent drift trap. (Confirmed: 0 is not a
        // real function id.)
        private static string normalizeIdToken(string idToken)
        {
            if (string.IsNullOrWhiteSpace(idToken))
                return "none";

            var trimmed = idToken.Trim();
            return int.TryParse(trimmed, out var id) && id <= 0 ? "none" : trimmed;
        }

        private static string getParticipantFromRowKey(string rowKey)
        {
            var parts = rowKey.Split(TalentRowKeyDelimiter);
            return parts.Length > 1 ? parts[1] : rowKey;
        }

        private static string getFunctionFromRowKey(string rowKey)
        {
            var parts = rowKey.Split(TalentRowKeyDelimiter);
            return parts.Length > 2 ? parts[2] : string.Empty;
        }

        // For the (rare, cold-path) dropped participants, report which participant-level attribute
        // fields they lack — the field the report requires but the participant is missing.
        private Dictionary<string, string> getDroppedParticipantDetail(
            DbConnection conn,
            DbTransaction transaction,
            List<string> participantIds)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            if (participantIds == null || !participantIds.Any())
            {
                return result;
            }

            var parameters = new List<MySqlParameter>();
            var inClause = buildInClause("pid", participantIds, parameters);

            var query = TableFields.Format($@"
                SELECT fPid.`value`,
                    CONCAT_WS(',',
                        IF(fName.DataObjectid  IS NULL,'FullName',NULL),
                        IF(fFn.DataObjectid    IS NULL,'FirstName',NULL),
                        IF(fLn.DataObjectid    IS NULL,'LastName',NULL),
                        IF(fMi.DataObjectid    IS NULL,'MiddleInitial',NULL),
                        IF(fHire.DataObjectid  IS NULL,'HireType',NULL),
                        IF(fMinor.DataObjectid IS NULL,'IsMinor',NULL),
                        IF(fEin.DataObjectid   IS NULL,'LoanoutEIN',NULL),
                        IF(fPen.DataObjectid   IS NULL,'Pension',NULL),
                        IF(fStat.DataObjectid  IS NULL,'Status',NULL),
                        IF(fStaff.DataObjectid IS NULL,'IsStaff',NULL),
                        IF(fLoco.DataObjectid  IS NULL,'LoanoutCompany',NULL)
                    ) AS missing_fields
                FROM Fields fPid
                LEFT JOIN Fields fName  ON fName.DataObjectid  = fPid.DataObjectid AND fName.FieldTypeid  = UNHEX('<%Participant.FullName.MySql%>')
                LEFT JOIN Fields fFn    ON fFn.DataObjectid    = fPid.DataObjectid AND fFn.FieldTypeid    = UNHEX('<%Participant.FirstName.MySql%>')
                LEFT JOIN Fields fLn    ON fLn.DataObjectid    = fPid.DataObjectid AND fLn.FieldTypeid    = UNHEX('<%Participant.LastName.MySql%>')
                LEFT JOIN Fields fMi    ON fMi.DataObjectid    = fPid.DataObjectid AND fMi.FieldTypeid    = UNHEX('<%Participant.MiddleInitial.MySql%>')
                LEFT JOIN Fields fHire  ON fHire.DataObjectid  = fPid.DataObjectid AND fHire.FieldTypeid  = UNHEX('<%Participant.HireType.MySql%>')
                LEFT JOIN Fields fMinor ON fMinor.DataObjectid = fPid.DataObjectid AND fMinor.FieldTypeid = UNHEX('<%Participant.IsMinor.MySql%>')
                LEFT JOIN Fields fEin   ON fEin.DataObjectid   = fPid.DataObjectid AND fEin.FieldTypeid   = UNHEX('<%Participant.LoanoutEIN.MySql%>')
                LEFT JOIN Fields fPen   ON fPen.DataObjectid   = fPid.DataObjectid AND fPen.FieldTypeid   = UNHEX('<%Participant.Pension.MySql%>')
                LEFT JOIN Fields fStat  ON fStat.DataObjectid  = fPid.DataObjectid AND fStat.FieldTypeid  = UNHEX('<%Participant.Status.MySql%>')
                LEFT JOIN Fields fStaff ON fStaff.DataObjectid = fPid.DataObjectid AND fStaff.FieldTypeid = UNHEX('<%Participant.IsStaff.MySql%>')
                LEFT JOIN Fields fLoco  ON fLoco.DataObjectid  = fPid.DataObjectid AND fLoco.FieldTypeid  = UNHEX('<%Participant.LoanoutCompany.MySql%>')
                WHERE fPid.FieldTypeid = UNHEX('<%Participant.Id.MySql%>') AND fPid.`value` IN ({inClause})
                GROUP BY fPid.`value`;
            ");

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = query;
                cmd.Parameters.AddRange(parameters.ToArray());

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        if (!reader.IsDBNull(0))
                        {
                            result[reader.GetStringLoose(0)] = reader.IsDBNull(1) ? null : reader.GetStringLoose(1);
                        }
                    }
                }
            }

            return result;
        }

        private byte[] generateExcelReport<T>(
            List<T> items,
            Dictionary<string, string> headerMapping,
            Func<T, IEnumerable<Dictionary<string, string>>> buildRowsFunc,
            List<KeyValuePair<string, string>> reconciliation = null,
            ReconciliationStatus status = null)
        {
            var rows = items.SelectMany(buildRowsFunc).ToList();

            var percentageColumns = new HashSet<string>
            {
                "WRITER_SHARE_PERC",
                "PERC_OWN",
                "PERC_US_PERF",
                "PERC_INTL_PERF",
                "PERC_COLLECT_MECH",
                "PERC_PAY_MECH",
                "INT_PTY"
            };

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Sheet1");

                // Add headers
                int colIndex = 1;
                foreach (var header in headerMapping.Values)
                {
                    worksheet.Cell(1, colIndex).Value = header;
                    worksheet.Cell(1, colIndex).Style.Font.Bold = true;
                    colIndex++;
                }

                // Add rows
                int rowIndex = 2;
                foreach (var row in rows)
                {
                    colIndex = 1;

                    foreach (var headerKey in headerMapping.Values)
                    {
                        var value = row.ContainsKey(headerKey) ? row[headerKey] : "";

                        if (percentageColumns.Contains(headerKey) && decimal.TryParse(value, out var decimalValue))
                        {
                            worksheet.Cell(rowIndex, colIndex).Value = decimalValue / 100; // Excel expects 0.5 for 50%
                            worksheet.Cell(rowIndex, colIndex).Style.NumberFormat.Format = "0.00%";
                        }
                        else
                        {
                            worksheet.Cell(rowIndex, colIndex).Value = value;
                        }

                        colIndex++;
                    }

                    worksheet.Row(rowIndex).ClearHeight();
                    rowIndex++;
                }

                // Auto-fit columns
                worksheet.Columns().AdjustToContents();

                // Reconciliation summary sheet (data-integrity confidence signal)
                if (reconciliation != null)
                {
                    var recon = workbook.Worksheets.Add("Reconciliation");
                    int reconRow = 1;

                    // Data-integrity status block: green PASS / red WARNING, then any dropped-record detail.
                    if (status != null && status.Evaluated)
                    {
                        var statusCell = recon.Cell(reconRow, 1);
                        statusCell.Value = status.Summary;
                        statusCell.Style.Font.Bold = true;
                        statusCell.Style.Fill.BackgroundColor = status.Passed ? XLColor.LightGreen : XLColor.LightSalmon;
                        reconRow++;

                        foreach (var detail in status.Details)
                        {
                            var detailCell = recon.Cell(reconRow, 1);
                            detailCell.Value = detail;
                            detailCell.Style.Fill.BackgroundColor = XLColor.LightSalmon;
                            reconRow++;
                        }

                        reconRow++; // blank spacer row before the metrics table
                    }

                    recon.Cell(reconRow, 1).Value = "Metric";
                    recon.Cell(reconRow, 2).Value = "Value";
                    recon.Cell(reconRow, 1).Style.Font.Bold = true;
                    recon.Cell(reconRow, 2).Style.Font.Bold = true;
                    reconRow++;

                    foreach (var entry in reconciliation)
                    {
                        recon.Cell(reconRow, 1).Value = entry.Key;
                        recon.Cell(reconRow, 1).Style.Font.Bold = true;
                        recon.Cell(reconRow, 2).Value = entry.Value;
                        reconRow++;
                    }

                    recon.Columns().AdjustToContents();
                }

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);

                    // Save for debugging
                    //File.WriteAllBytes("debug_output.xlsx", stream.ToArray());

                    return stream.ToArray(); // Return byte array
                }
            }
        }

        private byte[] generateReport<T>(
            List<T> items,
            Dictionary<string, string> headerMapping,
            Func<T, IEnumerable<Dictionary<string, string>>> buildRowsFunc)
        {
            var rows = items.SelectMany(buildRowsFunc).ToList();

            using (var writer = new StringWriter())
            using (var csv = CsvWriter.Create(writer))
            {
                // Write header
                csv.WriteField(headerMapping.Values.ToArray());
                csv.EndRecord();

                // Write rows
                foreach (var row in rows)
                {
                    foreach (var headerKey in headerMapping.Values)
                    {
                        csv.WriteField(row.ContainsKey(headerKey) ? row[headerKey] : "");
                    }
                    csv.EndRecord();
                }

                return Encoding.UTF8.GetBytes(writer.ToString());
            }
        }

        public List<Dictionary<string, string>> buildRows<T>(
            IEnumerable<T> items,
            bool filterTalent,
            Func<T, Dictionary<string, string>> buildBaseRowFunc,
            Func<T, IEnumerable<Dictionary<string, string>>> buildChildRowsFunc = null)
        {
            var rows = new List<Dictionary<string, string>>();

            foreach (var item in items)
            {
                // Base row for the item (Episode or Segment)
                var baseRow = buildBaseRowFunc(item);

                if (buildChildRowsFunc == null) // No children, add the base row directly
                {
                    rows.Add(baseRow);
                    continue;
                }

                // Build child rows (Segments or Talent)
                var childRows = buildChildRowsFunc(item);

                if (childRows == null || !childRows.Any())
                {
                    if (!filterTalent) // Only add the base row if filtering is disabled
                    {
                        rows.Add(baseRow);
                    }
                    continue;
                }

                // Combine base row with child rows
                foreach (var childRow in childRows)
                {
                    rows.Add(combineRows(baseRow, childRow));
                }
            }

            return rows;
        }

        private Dictionary<string, string> buildRowFromObject(object obj, string prefix, Dictionary<string, string> headerMapping)
        {
            if (obj == null) return new Dictionary<string, string>();

            var row = new Dictionary<string, string>();

            // Filter HeaderMapping by prefix
            var relevantMappings = headerMapping.Where(m => m.Key.StartsWith(prefix));

            foreach (var mapping in relevantMappings)
            {
                if (!mapping.Key.StartsWith(prefix)) continue;

                var propertyPath = mapping.Key.Substring(prefix.Length); // Remove the prefix
                var value = getNestedPropertyValue(obj, propertyPath)?.ToString() ?? string.Empty;
                row[mapping.Value] = value;
            }

            return row;
        }

        private string getNestedPropertyValue(object obj, string propertyPath)
        {
            if (obj == null) return null;

            foreach (var propName in propertyPath.Split('.'))
            {
                try
                {
                    if (obj == null) return null;

                    var prop = obj.GetType().GetProperty(propName);
                    obj = prop?.GetValue(obj);
                }
                catch (Exception ex)
                {
                    LambdaLogger.Log($"getNestedPropertyValue: failed reading '{propName}' from path '{propertyPath}': {ex.Message}");
                    return null;
                }
            }

            return obj?.ToString();
        }

        private Dictionary<string, string> combineRows(params Dictionary<string, string>[] rows)
        {
            return rows.SelectMany(dict => dict)
                       .ToDictionary(kv => kv.Key, kv => kv.Value);
        }

        private List<string> parseEpisodeIds(string input)
        {
            var episodeIds = new List<string>();
            try
            {
                episodeIds = parseIds(
                    input,
                    parseEpisodeId,
                    (left, right) =>
                    {
                        bool leftHasVersion = left.Version.HasValue;
                        bool rightHasVersion = right.Version.HasValue;

                        if (leftHasVersion != rightHasVersion)
                        {
                            throw new Exception("Both episode IDs in the range must either include or exclude a version number.");
                        }
                        // Validate based on Season and EpisodeNumber (and Version if present)
                        return validateIdRange(left, right, (l, r) =>
                            l.Season < r.Season ||
                            (l.Season == r.Season && l.EpisodeNumber <= r.EpisodeNumber) &&
                            (l.Version.HasValue && r.Version.HasValue ? l.Version.Value <= r.Version.Value : true)
                        );
                    },
                    generateEpisodeIdRange
                );
            }
            catch (Exception ex)
            {
                throw new Exception("Unable to parse Episode Ids");
            }
            return episodeIds;
        }

        private EpisodeIdComponents parseEpisodeId(string episodeId)
        {
            if (string.IsNullOrWhiteSpace(episodeId))
            {
                throw new ArgumentException("Episode ID cannot be empty.");
            }

            // The full SAM ID is expected to be 18 characters:
            // 3 (series) + 4 (season) + 4 (episode number) + 3 (platform) + 1 (literal 'D') + 3 (version) = 18.
            // If the id is shorter, assume it's a short id (i.e. version is omitted, which we’ll treat as missing).
            if (episodeId.Length < 18)
            {
                return new EpisodeIdComponents
                {
                    SeriesId = episodeId.Substring(0, 3),
                    Season = int.Parse(episodeId.Substring(3, 4)),
                    EpisodeNumber = int.Parse(episodeId.Substring(7, 4)),
                    PlatformId = null,  // No platform provided
                    Version = null,     // No version provided
                    FullId = episodeId
                };
            }
            else
            {
                // Optionally, you could verify that the character at position 14 (index 13) is 'D'
                // to ensure the format is as expected.
                return new EpisodeIdComponents
                {
                    SeriesId = episodeId.Substring(0, 3),
                    Season = int.Parse(episodeId.Substring(3, 4)),
                    EpisodeNumber = int.Parse(episodeId.Substring(7, 4)),
                    PlatformId = episodeId.Substring(11, 3),
                    Version = int.Parse(episodeId.Substring(15, 3)),
                    FullId = episodeId
                };
            }
        }

        private List<string> generateEpisodeIdRange(EpisodeIdComponents left, EpisodeIdComponents right)
        {
            var range = new List<string>();
            for (int season = left.Season; season <= right.Season; season++)
            {
                for (int episode = left.EpisodeNumber; episode <= right.EpisodeNumber; episode++)
                {
                    // If both IDs have a version then generate the full id.
                    if (left.Version.HasValue && right.Version.HasValue)
                    {
                        for (int version = left.Version.Value; version <= right.Version.Value; version++)
                        {
                            range.Add($"{left.SeriesId}{season:D4}{episode:D4}{left.PlatformId}D{version:D3}");
                        }
                    }
                    else
                    {
                        // Otherwise, generate the short id.
                        range.Add($"{left.SeriesId}{season:D4}{episode:D4}");
                    }
                }
            }
            return range;
        }

        private List<string> parseSegmentIds(string input)
        {
            var segmentIds = new List<string>();

            try
            {
                segmentIds = parseIds(
                    input,
                    parseSegmentId,
                    (left, right) => validateIdRange(left, right, (l, r) =>
                        l.Season < r.Season || l.ItemNumber <= r.ItemNumber), // Only enforce ItemNumber when Season matches
                    generateSegmentIdRange
                        );
            }
            catch (Exception ex)
            {
                throw new Exception("Unable to parse Segment Ids");
            }

            return segmentIds;
        }

        private SegmentIdComponents parseSegmentId(string segmentId)
        {
            return new SegmentIdComponents
            {
                SeriesId = segmentId.Substring(0, 3),
                Season = int.Parse(segmentId.Substring(3, 4)),
                ItemNumber = int.Parse(segmentId.Substring(7, 4)),
                FullId = segmentId
            };
        }

        private List<string> generateSegmentIdRange(SegmentIdComponents left, SegmentIdComponents right)
        {
            var range = new List<string>();

            for (int season = left.Season; season <= right.Season; season++)
            {
                for (int itemNo = left.ItemNumber; itemNo <= right.ItemNumber; itemNo++)
                {
                    range.Add($"{left.SeriesId}{season:D4}{itemNo:D4}");
                }
            }

            return range;
        }

        private List<string> parseIds<T>(
            string input,
            Func<string, T> parseFunc,
            Func<T, T, bool> validateRangeFunc,
            Func<T, T, List<string>> generateRangeFunc)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                throw new ArgumentException("Input cannot be empty.");
            }

            var normalizedInput = normalizeInput(input);

            if (normalizedInput.Contains(",") && normalizedInput.Contains("-"))
            {
                throw new ArgumentException("Input must contain either a single range, a single ID, or a list of IDs, but not a combination.");
            }

            var ids = new List<string>();

            if (normalizedInput.Contains(","))
            {
                var idList = normalizedInput.Split(',')
                                  .Select(id => id.Trim())
                                  .Where(id => !string.IsNullOrEmpty(id))
                                  .ToList();

                if (idList.Count == 0)
                {
                    throw new ArgumentException("No valid IDs were found in the input.");
                }

                foreach (var id in idList)
                {
                    parseFunc(id); // Ensures format is valid
                }

                ids.AddRange(idList);
            }
            else if (normalizedInput.Contains("-"))
            {
                var rangeBounds = normalizedInput.Split('-')
                                                 .Select(bound => bound.Trim())
                                                 .ToArray();

                if (rangeBounds.Length != 2)
                {
                    throw new ArgumentException($"Invalid range format: {input}");
                }

                var left = parseFunc(rangeBounds[0]);
                var right = parseFunc(rangeBounds[1]);

                if (!validateRangeFunc(left, right)) // Checking range validity
                {
                    throw new ArgumentException($"Invalid range: {input}");
                }

                ids.AddRange(generateRangeFunc(left, right));
            }
            else
            {
                var trimmedInput = normalizedInput.Trim();
                if (string.IsNullOrEmpty(trimmedInput))
                {
                    throw new ArgumentException("Input cannot be empty.");
                }

                parseFunc(trimmedInput);

                ids.Add(trimmedInput);
            }

            return ids;
        }


        private bool validateIdRange<T>(T left, T right, Func<T, T, bool> customValidation) where T : IIdComponents
        {
            if (left.SeriesId != right.SeriesId)
            {
                throw new ArgumentException("Series IDs must match in a range.");
            }

            if (left.Season > right.Season)
            {
                throw new ArgumentException($"Invalid range: '{left.FullId}' to '{right.FullId}'. The left-hand ID must be less than or equal to the right-hand ID.");
            }

            // For EpisodeIdComponents, check platform only if both have one.
            if (typeof(T) == typeof(EpisodeIdComponents))
            {
                var leftEpisode = left as EpisodeIdComponents;
                var rightEpisode = right as EpisodeIdComponents;
                if (!string.IsNullOrEmpty(leftEpisode.PlatformId) || !string.IsNullOrEmpty(rightEpisode.PlatformId))
                {
                    if (leftEpisode.PlatformId != rightEpisode.PlatformId)
                    {
                        throw new ArgumentException($"Invalid range: Platform IDs must match. Left ID: '{left.FullId}', Right ID: '{right.FullId}'.");
                    }
                }
            }

            if (!customValidation(left, right))
            {
                throw new ArgumentException($"Invalid range: '{left.FullId}' to '{right.FullId}'. The left-hand ID must be less than or equal to the right-hand ID.");
            }

            return true;
        }

        // Builds a comma-separated list of MySQL named parameters (e.g. "@seg0,@seg1") for an IN(...)
        // clause and appends each parameter to the supplied list. Returns "NULL" for an empty set so
        // the surrounding IN(...) remains valid SQL. Use instead of interpolating values into the query.
        private static string buildInClause(string baseName, IEnumerable<string> values, List<MySqlParameter> parameters)
        {
            var placeholders = new List<string>();
            var i = 0;

            foreach (var value in values)
            {
                var name = $"@{baseName}{i++}";
                placeholders.Add(name);
                parameters.Add(new MySqlParameter(name, MySqlDbType.String) { Value = value });
            }

            return placeholders.Count > 0 ? string.Join(",", placeholders) : "NULL";
        }

        private string getSeasonCondition(string seasons)
        {
            string seasonCondition = string.Empty;
            var normalizedSeasons = normalizeInput(seasons, "season");

            // Check if the input contains both commas normalizedSeasons dashes, which is invalid
            if (normalizedSeasons.Contains(",") && normalizedSeasons.Contains("-"))
            {
                throw new ArgumentException("Season(s) must contain either a single range, a single season, or a list of seasons, but not a combination.");
            }

            if (normalizedSeasons.Contains(","))
            {
                // Handle comma-separated list of seasons
                var seasonValues = normalizedSeasons.Split(',')
                                                    .Select(s => s.Trim())
                                                    .Where(s => !string.IsNullOrEmpty(s)) // Filter out empty entries
                                                    .ToList();
                if (!seasonValues.Any())
                {
                    throw new ArgumentException("No valid seasons were found in the input.");
                }

                // Seasons are always integers; validating guarantees these literals can't carry SQL injection.
                if (seasonValues.Any(s => !int.TryParse(s, out _)))
                {
                    throw new ArgumentException("Season list contains non-numeric values.");
                }

                var sanitizedSeasons = string.Join(",", seasonValues.Select(s => $"'{s}'"));

                seasonCondition = $"fEpisodeSeason.`value` IN ({sanitizedSeasons})";
            }
            else if (normalizedSeasons.Contains("-"))
            {
                // Split the range into lower and upper bounds
                var range = normalizedSeasons.Split('-')
                                               .Select(s => s.Trim())
                                               .ToArray();

                if (range.Length != 2)
                {
                    throw new ArgumentException("Invalid season range format.");
                }

                // Parse lower and upper bounds and validate the range
                if (!int.TryParse(range[0], out int lowerBound) || !int.TryParse(range[1], out int upperBound))
                {
                    throw new ArgumentException("Season range contains invalid numbers.");
                }

                if (lowerBound > upperBound)
                {
                    throw new ArgumentException("Season range is invalid. Left side must be less than or equal to the right side.");
                }

                // Build the SQL condition
                seasonCondition = $"CAST(fEpisodeSeason.`value` AS UNSIGNED) BETWEEN {lowerBound} AND {upperBound}";
            }
            else
            {
                // Single season
                var trimmedSeason = normalizedSeasons.Trim();
                if (string.IsNullOrEmpty(trimmedSeason))
                {
                    throw new ArgumentException("Season input cannot be empty.");
                }

                // Seasons are always integers; validating guarantees this literal can't carry SQL injection.
                if (!int.TryParse(trimmedSeason, out _))
                {
                    throw new ArgumentException("Season must be numeric.");
                }

                seasonCondition = $"fEpisodeSeason.`value` = '{trimmedSeason}'";
            }

            return seasonCondition;
        }

        private string normalizeInput(string input, string label = "ID")
        {
            // Step 1: Trim leading/trailing whitespace & newlines
            input = input.Trim();

            // Step 2: **Fix spaces around dashes FIRST** before normalizing other separators
            var normalizedInput = Regex.Replace(input, @"\s*-\s*", "-");

            // Step 3: Normalize all other separators (spaces, newlines, tabs, semicolons, periods) into commas
            normalizedInput = string.Join(",", normalizedInput.Split(new[] { "\r", "\n", "\t", ";", ".", " " }, StringSplitOptions.RemoveEmptyEntries)
                                                              .Select(s => s.Trim())); // Trim each entry

            // Step 4: Ensure valid format: only a **single range** OR a **comma-separated list** of single IDs
            if (normalizedInput.Contains(",") && normalizedInput.Contains("-"))
            {
                throw new ArgumentException($"Input must contain either a single range, a single {label}, or a list of {label}s, but not a combination.");
            }

            // Step 5: If input contains a dash, ensure it's a valid single range (ID1-ID2)
            if (normalizedInput.Contains("-") && !Regex.IsMatch(normalizedInput, @"^[\w\d]+-[\w\d]+$"))
            {
                throw new ArgumentException($"Invalid range format: '{normalizedInput}'. Ranges must be in the format 'ID1-ID2'.");
            }

            // Step 6: If input contains commas, ensure it's only a list of IDs (no ranges)
            if (normalizedInput.Contains(",") && Regex.IsMatch(normalizedInput, @"\w+-\w+"))
            {
                throw new ArgumentException($"Input must be a single range OR a list of single {label}s, not both.");
            }

            return normalizedInput;
        }
    }
}
