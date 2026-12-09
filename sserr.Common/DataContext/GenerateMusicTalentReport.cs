using Amazon.Lambda.Core;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;

namespace sserr.Common
{
    #region DataModels
    public enum MusicTalentFilter
    {
        All = 0,
        ComposersAndLyricists = 1,
        Musicians = 2
    }

    public class MusicEpisodeData
    {
        public string Id { get; set; }
        public string Platform { get; set; }
        public string Series { get; set; }
        public string SamId { get; set; }
        public string Title { get; set; }
        public string Season { get; set; }
        public int? ShowNumber { get; set; }
        public string AirDate { get; set; }
        public Guid RundownId { get; set; }
        public List<MusicSegmentData> Segments { get; set; }
    }

    public class MusicSegmentData
    {
        public Guid Guid { get; set; }
        public string SamId { get; set; }
        public string Id { get; set; }
        public string SeriesId { get; set; }
        public string Title { get; set; }
        public int? Sequence { get; set; }
        public int MusicCount { get; set; }
        public string Type { get; set; }
        public string TypeId { get; set; }
        public Guid AudioId { get; set; }
        public List<MusicData> Music { get; set; }
    }

    public class MusicData
    {
        public Guid Guid { get; set; }
        public int UsageId { get; set; }
        public string Usage { get; set; }
        public int SourceId { get; set; }
        public string Source { get; set; }
        public string ElapsedTime { get; set; }
        public int ElapsedTimeSeconds { get; set; }
        public int? Id { get; set; }
        public string Title { get; set; }
        public int Sequence { get; set; }
        public string Subtitle { get; set; }
        public string RecordedDate { get; set; }
        public string ArrangerLastPaid { get; set; }
        public Guid ContributorsId { get; set; }
        public string Series { get; set; }
        public string PagesOfMusic { get; set; }
        public string RecordedTime { get; set; }
        public int RecordedTimeSeconds { get; set; }
        public string LegalNotes { get; set; }
        public string Notes { get; set; }
        public string Keywords { get; set; }
        public string SeasonProduced { get; set; }
        public List<MusicTalentData> Talent { get; set; }
    }

    public class MusicTalentData
    {
        public string Id { get; set; }
        public Guid Guid { get; set; }
        public string LastName { get; set; }
        public string FirstName { get; set; }
        public string MiddleInitial { get; set; }
        public string Name { get; set; }
        public int PayeeTypeId { get; set; }
        public string PayeeType { get; set; }
        public string PayeeName { get; set; }
        public string Ein { get; set; }
        public int PayModeId { get; set; }
        public string PayMode { get; set; }
        public bool Pension { get; set; }
        public string Deceased { get; set; }
        public int FunctionId { get; set; }
        public string Function { get; set; }
        public int GuildId { get; set; }
        public string Rate { get; set; }
        public int PaycodeId { get; set; }
        public string Paycode { get; set; }
        public string Notes { get; set; }
        public int PerformanceClassId { get; set; }
        public string PerformanceClass { get; set; }
        public int PublisherId { get; set; }
        public string Publisher { get; set; }
        public int PerfRtsId { get; set; }
        public string PerfRts { get; set; }
        public decimal? WriterShare { get; set; }
        public decimal? PercentOwn { get; set; }
        public decimal? PercentUsPerf { get; set; }
        public decimal? PercentIntlPerf { get; set; }
        public decimal? PercentCollMech { get; set; }
        public decimal? PercentPayMech { get; set; }
        public decimal? PercentIntPty { get; set; }
        public string LoanoutCompany { get; set; }
        public bool IsStaff { get; set; }
    }
    #endregion

    public partial class DataContext
    {
        #region HeaderMappings
        private readonly Dictionary<string, string> musicEpisodeHeaderMapping = new Dictionary<string, string>
        {
            { "Episode[0].Platform", "PRODUCTION_TYPE" },
            { "Episode[0].Series", "SERIES" },
            { "Episode[0].Id", "PROD SAMID" },
            { "Episode[0].Title", "EPISODE_TITLE" },
            { "Episode[0].Season", "SEASON" },
            { "Episode[0].ShowNumber", "EPISODE" },
            { "Episode[0].AirDate", "AIR_DATE" },
            { "Segments[0].SamId", "SEG SAM ID" },
            { "Episode[0].SamId", "DISTRIBUTION_SAMID" },
            { "Segments[0].SeriesId", "SEGMENT SERIES ID" },
            { "Segments[0].Id", "SEGMENT ID" },
            { "Segments[0].Title", "SEGMENT TITLE" },
            { "Segments[0].Sequence", "Segment Sequence" },
            { "Segments[0].MusicCount", "Music Count" },
            { "Segments[0].Type", "SEGMENT_TYPE" },
            { "Music[0].Usage", "USAGE"},
            { "Music[0].Source", "SOURCE"},
            { "Music[0].ElapsedTime", "TIME"},
            { "Music[0].ElapsedTimeSeconds", "TIME (number of seconds)"},
            { "Music[0].Id", "MUSIC_ID"},
            { "Music[0].Series", "ORIGINAL SERIES"},
            { "Music[0].SeasonProduced", "Season Produced"},
            { "Music[0].Title", "MUSIC_TITLE"},
            { "Music[0].Sequence", "Music Sequence" },
            { "Music[0].SubTitle", "MUSIC SUBTITLE #1"},
            { "Music[0].RecordedDate", "RECORDED DATE"},
            { "Music[0].ArrangerLastPaid", "SEASON ARRANGER LAST PAID"},
            { "Music[0].PagesOfMusic", "PAGES OF MUSIC"},
            { "Talent[0].Id", "PARTICIPANT_ID" },
            { "Talent[0].LastName", "LAST_NAME" },
            { "Talent[0].FirstName", "FIRST_NAME" },
            { "Talent[0].MiddleInitial", "MIDDLE INITIAL" },
            { "Talent[0].Name", "PARTICIPANT NAME" },
            { "Talent[0].PayeeType", "Payee Type" },
            { "Talent[0].PayeeName", "PAYEE CHECK" },
            { "Talent[0].Ein", "FED. ID" },
            { "Talent[0].PayMode", "PAYMENT_MODE" },
            { "Talent[0].Pension", "PENSION_WELFARE_FLAG" },
            { "Talent[0].Deceased", "DECEASED FLAG" },
            { "Talent[0].Function", "FUNCTION_NAME" },
            //{ "Talent[0].Rate", "RATE CATEGORY" },
            { "Talent[0].Paycode", "PAY CODE" },
            //{ "Talent[0].Notes", "TALENT PAY NOTES" },
            //{ "Talent[0].PerformanceClass", "PERFORMANCE_CLASS" },
            { "Talent[0].Publisher", "MUSIC_PUBLISHER" },
            { "Talent[0].PerfRts", "S_PERF_RTS" },
            { "Talent[0].WriterShare", "WRITER_SHARE_PERC" },
            { "Talent[0].PercentOwn", "PERC_OWN" },
            { "Talent[0].PercentUsPerf", "PERC_US_PERF" },
            { "Talent[0].PercentIntlPerf", "PERC_INTL_PERF" },
            { "Talent[0].PercentCollMech", "PERC_COLLECT_MECH" },
            { "Talent[0].PercentPayMech", "PERC_PAY_MECH" },
            { "Talent[0].PercentIntPty", "INT_PTY" },
            { "Music[0].Keywords", "Keywords" },
            { "Music[0].Notes", "Notes" },
            { "Music[0].LegalNotes", "Legal Notes" }
        };

        private readonly Dictionary<string, string> musicSegmentHeaderMapping = new Dictionary<string, string>
        {
            { "Segments[0].SeriesId", "SEGMENT SERIES ID" },
            { "Segments[0].SamId", "SEG SAM ID" },
            { "Segments[0].Id", "SEGMENT ID" },
            { "Segments[0].Title", "SEGMENT TITLE" },
            { "Segments[0].Sequence", "Segment Sequence" },
            { "Segments[0].MusicCount", "Music Count" },
            { "Segments[0].Type", "SEGMENT_TYPE" },
            { "Music[0].Usage", "USAGE"},
            { "Music[0].Source", "SOURCE"},
            { "Music[0].ElapsedTime", "TIME"},
            { "Music[0].ElapsedTimeSeconds", "TIME (number of seconds)"},
            { "Music[0].Id", "MUSIC_ID"},
            { "Music[0].Series", "ORIGINAL SERIES"},
            { "Music[0].SeasonProduced", "Season Produced"},
            { "Music[0].Title", "MUSIC_TITLE"},
            { "Music[0].Sequence", "Music Sequence" },
            { "Music[0].SubTitle", "MUSIC SUBTITLE #1"},
            { "Music[0].RecordedDate", "RECORDED DATE"},
            { "Music[0].ArrangerLastPaid", "SEASON ARRANGER LAST PAID"},
            { "Music[0].PagesOfMusic", "PAGES OF MUSIC"},
            { "Talent[0].Id", "PARTICIPANT_ID" },
            { "Talent[0].LastName", "LAST_NAME" },
            { "Talent[0].FirstName", "FIRST_NAME" },
            { "Talent[0].MiddleInitial", "MIDDLE INITIAL" },
            { "Talent[0].Name", "PARTICIPANT NAME" },
            { "Talent[0].PayeeType", "Payee Type" },
            { "Talent[0].PayeeName", "PAYEE CHECK" },
            { "Talent[0].Ein", "FED. ID" },
            { "Talent[0].PayMode", "PAYMENT_MODE" },
            { "Talent[0].Pension", "PENSION_WELFARE_FLAG" },
            { "Talent[0].Deceased", "DECEASED FLAG" },
            { "Talent[0].Function", "FUNCTION_NAME" },
            //{ "Talent[0].Rate", "RATE CATEGORY" },
            { "Talent[0].Paycode", "PAY CODE" },
            //{ "Talent[0].Notes", "TALENT PAY NOTES" },
            //{ "Talent[0].PerformanceClass", "PERFORMANCE_CLASS" },
            { "Talent[0].Publisher", "MUSIC_PUBLISHER" },
            { "Talent[0].PerfRts", "S_PERF_RTS" },
            { "Talent[0].WriterShare", "WRITER_SHARE_PERC" },
            { "Talent[0].PercentOwn", "PERC_OWN" },
            { "Talent[0].PercentUsPerf", "PERC_US_PERF" },
            { "Talent[0].PercentIntlPerf", "PERC_INTL_PERF" },
            { "Talent[0].PercentCollMech", "PERC_COLLECT_MECH" },
            { "Talent[0].PercentPayMech", "PERC_PAY_MECH" },
            { "Talent[0].PercentIntPty", "INT_PTY" },
            { "Music[0].Keywords", "Keywords" },
            { "Music[0].Notes", "Notes" },
            { "Music[0].LegalNotes", "Legal Notes" }
        };

        private readonly Dictionary<string, string> musicHeaderMapping = new Dictionary<string, string>
        {
            { "Music[0].Usage", "USAGE"},
            { "Music[0].Source", "SOURCE"},
            { "Music[0].RecordedTime", "TIME"},
            { "Music[0].RecordedTimeSeconds", "TIME (number of seconds)"},
            { "Music[0].Id", "MUSIC_ID"},
            { "Music[0].Series", "ORIGINAL SERIES"},
            { "Music[0].SeasonProduced", "Season Produced"},
            { "Music[0].Title", "MUSIC_TITLE"},
            { "Music[0].Sequence", "Music Sequence" },
            { "Music[0].SubTitle", "MUSIC SUBTITLE #1"},
            { "Music[0].RecordedDate", "RECORDED DATE"},
            { "Music[0].ArrangerLastPaid", "SEASON ARRANGER LAST PAID"},
            { "Music[0].PagesOfMusic", "PAGES OF MUSIC"},
            { "Talent[0].Id", "PARTICIPANT_ID" },
            { "Talent[0].LastName", "LAST_NAME" },
            { "Talent[0].FirstName", "FIRST_NAME" },
            { "Talent[0].MiddleInitial", "MIDDLE INITIAL" },
            { "Talent[0].Name", "PARTICIPANT NAME" },
            { "Talent[0].PayeeType", "Payee Type" },
            { "Talent[0].PayeeName", "PAYEE CHECK" },
            { "Talent[0].Ein", "FED. ID" },
            { "Talent[0].PayMode", "PAYMENT_MODE" },
            { "Talent[0].Pension", "PENSION_WELFARE_FLAG" },
            { "Talent[0].Deceased", "DECEASED FLAG" },
            { "Talent[0].Function", "FUNCTION_NAME" },
            //{ "Talent[0].Rate", "RATE CATEGORY" },
            { "Talent[0].Paycode", "PAY CODE" },
            //{ "Talent[0].Notes", "TALENT PAY NOTES" },
            //{ "Talent[0].PerformanceClass", "PERFORMANCE_CLASS" },
            { "Talent[0].Publisher", "MUSIC_PUBLISHER" },
            { "Talent[0].PerfRts", "S_PERF_RTS" },
            { "Talent[0].WriterShare", "WRITER_SHARE_PERC" },
            { "Talent[0].PercentOwn", "PERC_OWN" },
            { "Talent[0].PercentUsPerf", "PERC_US_PERF" },
            { "Talent[0].PercentIntlPerf", "PERC_INTL_PERF" },
            { "Talent[0].PercentCollMech", "PERC_COLLECT_MECH" },
            { "Talent[0].PercentPayMech", "PERC_PAY_MECH" },
            { "Talent[0].PercentIntPty", "INT_PTY" },
            { "Music[0].Keywords", "Keywords" },
            { "Music[0].Notes", "Notes" },
            { "Music[0].LegalNotes", "Legal Notes" }
        };
        #endregion

        // Synchronous, SQS-bypass entry point used when debugging locally in Visual Studio.
        // Opens its own connection/transaction so the report is generated and returned inline,
        // instead of going through the ReportJobs/SQS/S3 async pipeline used in production.
        public byte[] GenerateMusicTalentReport(TalentReportRequest request)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var transaction = conn.BeginTransaction(IsolationLevel.ReadCommitted))
                {
                    var bytes = GenerateMusicTalentReport(conn, transaction, request);
                    transaction.Commit();

                    return bytes;
                }
            }
        }

        public byte[] GenerateMusicTalentReport(
            DbConnection conn,
            DbTransaction transaction,
            TalentReportRequest request)
        {
            switch ((TalentSearchByType)request.SearchType)
            {
                case TalentSearchByType.SeriesPlatformSeason:
                case TalentSearchByType.EpisodeSamIds:
                    return generateMusicEpisodeReport(conn, transaction, request);
                case TalentSearchByType.SegmentSamIds:
                    if (!request.SegmentIds.Any())
                    {
                        throw new ArgumentException("Segment IDs are required for this search type.");
                    }

                    return generateMusicSegmentReport(conn, transaction, request);
                case TalentSearchByType.MusicIds:
                    if (!request.MusicIds.Any())
                    {
                        throw new ArgumentException("MusicIds IDs are required for this search type.");
                    }

                    return generateMusicReport(conn, transaction, request);
                default:
                    throw new ArgumentException($"Unsupported search type: {request.SearchType}");
            }
        }

        private TalentReportRequest getRequestFromJobId(DbConnection conn, DbTransaction transaction, string jobId, out TalentSearchType type)
        {
            LambdaLogger.Log("getting request from job id: " + jobId);

            using (var cmd = conn.CreateCommand())
            {
                var jobIdParam = new MySqlParameter("@jobId", MySqlDbType.String);
                jobIdParam.Value = jobId;
                cmd.Parameters.Add(jobIdParam);

                cmd.Transaction = transaction;
                cmd.CommandText = "SELECT params, `type` FROM ReportJobs WHERE jobId = @jobId";

                using (var result = cmd.ExecuteReader())
                {
                    if (result.Read() && !result.IsDBNull(0) && !result.IsDBNull(1))
                    {
                        var param = result.GetStringLoose(0);
                        type = (TalentSearchType)result.GetInt32(1);

                        LambdaLogger.Log("params from db: " + param);

                        return JsonSerializer.Deserialize<TalentReportRequest>(param);
                    }

                    LambdaLogger.Log("result.IsDBNull(0) == true");
                    throw new Exception("Job not found");
                }
            }
        }

        private void markJobAsComplete(
            DbConnection conn,
            DbTransaction transaction,
            string jobId,
            string s3Url = null)
        {
            using (var cmd = conn.CreateCommand())
            {
                var s3UrlParam = new MySqlParameter("@s3Url", MySqlDbType.String);
                s3UrlParam.Value = s3Url;
                cmd.Parameters.Add(s3UrlParam);

                var jobIdParam = new MySqlParameter("@jobId", MySqlDbType.String);
                jobIdParam.Value = jobId;
                cmd.Parameters.Add(jobIdParam);

                cmd.Transaction = transaction;
                cmd.CommandText = "UPDATE ReportJobs SET `status` = 'COMPLETED', resultS3Key = @s3Url WHERE jobId = @jobId";

                cmd.ExecuteNonQuery();
            }
        }

        // Distinct-track identity that never drops a track: the business MUSIC_ID when present,
        // otherwise the track's data-object GUID. Prefixed so an id value can't collide with a guid.
        // Mirrors the segment report's SamId-with-DataObjectId fallback for "Unique segments included".
        private static string musicTrackKey(MusicData m)
        {
            return m.Id.HasValue ? "id:" + m.Id.Value.ToString() : "guid:" + m.Guid.ToString();
        }

        private byte[] generateMusicEpisodeReport(
            DbConnection conn,
            DbTransaction transaction,
            TalentReportRequest request)
        {
            var episodes = getMusicEpisodes(conn, transaction, request);

            var episodeRenderedMusic = episodes
                .Where(e => e.Segments != null)
                .SelectMany(e => e.Segments)
                .Where(s => s.Music != null)
                .SelectMany(s => s.Music)
                .Where(m => m.Talent != null && m.Talent.Any())
                .ToList();

            // Segments that actually contributed at least one rendered row (a music track with talent),
            // counted per episode occurrence. Unlike the segment report — which emits a row for every
            // segment regardless of talent — the music report only renders segments that have music
            // with talent, so this is labelled "Segments with talent included" to avoid implying all
            // segments in scope are present.
            int episodeSegmentCount = episodes
                .Where(e => e.Segments != null)
                .SelectMany(e => e.Segments)
                .Count(s => s.Music != null && s.Music.Any(m => m.Talent != null && m.Talent.Any()));

            // Distinct people across the report — the figure the PASS/WARNING line refers to, now
            // surfaced on the sheet so the "covering N participant(s)" count is cross-checkable.
            int uniqueParticipantCount = episodeRenderedMusic
                .SelectMany(m => m.Talent)
                .Where(t => !string.IsNullOrWhiteSpace(t.Id))
                .Select(t => t.Id)
                .Distinct()
                .Count();

            var reconciliation = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("Report generated (UTC)", DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")),
                new KeyValuePair<string, string>("Search type", ((TalentSearchByType)request.SearchType).ToString()),
                new KeyValuePair<string, string>("Episodes included", episodes.Count.ToString()),
                new KeyValuePair<string, string>("Segments with talent included", episodeSegmentCount.ToString()),
                new KeyValuePair<string, string>("Music tracks with talent included", episodeRenderedMusic.Count.ToString()),
                new KeyValuePair<string, string>("Unique music tracks with talent", episodeRenderedMusic.Select(musicTrackKey).Distinct().Count().ToString()),
                new KeyValuePair<string, string>("Talent rows included", episodeRenderedMusic.Sum(m => m.Talent.Count).ToString()),
                new KeyValuePair<string, string>("Unique participants included", uniqueParticipantCount.ToString()),            };

            return generateExcelReport(
                episodes,
                musicEpisodeHeaderMapping,
                episode =>
                {
                    // Build the episode's base row.
                    var episodeRow = buildRowFromObject(episode, "Episode[0].", musicEpisodeHeaderMapping);

                    // Build child rows from segments → music → talent.
                    var childRows = episode.Segments?.SelectMany(segment =>
                    {
                        var segmentRow = buildRowFromObject(segment, "Segments[0].", musicEpisodeHeaderMapping);

                        // If the segment has no music, skip it.
                        if (segment.Music == null || !segment.Music.Any())
                            return Enumerable.Empty<Dictionary<string, string>>();

                        return segment.Music.SelectMany(music =>
                        {
                            // If the music has no talent, skip it.
                            if (music.Talent == null || !music.Talent.Any())
                                return Enumerable.Empty<Dictionary<string, string>>();

                            var musicRow = buildRowFromObject(music, "Music[0].", musicEpisodeHeaderMapping);

                            // Generate one row per talent.
                            return music.Talent.Select(talent =>
                            {
                                var talentRow = buildRowFromObject(talent, "Talent[0].", musicEpisodeHeaderMapping);
                                return combineRows(segmentRow, musicRow, talentRow);
                            });
                        });
                    }) ?? Enumerable.Empty<Dictionary<string, string>>();

                    // Only include the episode if there is at least one child row;
                    // and for each child row, combine it with the episode row.
                    return childRows.Any()
                        ? childRows.Select(childRow => combineRows(episodeRow, childRow))
                        : Enumerable.Empty<Dictionary<string, string>>();
                },
                reconciliation,
                _lastDropCheck
            );
        }

        private byte[] generateMusicSegmentReport(
            DbConnection conn, 
            DbTransaction transaction, 
            TalentReportRequest request)
        {
            var segmentDict = getMusicSegments(conn, transaction, null, request);
            var segments = segmentDict.SelectMany(sd => sd.Value).ToList();

            var requestedSegmentSamIds = parseSegmentIds(request.SegmentIds);
            var foundSegmentSamIds = new HashSet<string>(
                segments.Select(s => s.SamId).Where(id => !string.IsNullOrEmpty(id)),
                StringComparer.OrdinalIgnoreCase);
            var unmatchedSegmentSamIds = requestedSegmentSamIds.Where(id => !foundSegmentSamIds.Contains(id)).ToList();
            var renderedMusic = segments
                .Where(s => s.Music != null)
                .SelectMany(s => s.Music)
                .Where(m => m.Talent != null && m.Talent.Any())
                .ToList();
            int segMusicTalentRows = renderedMusic.Sum(m => m.Talent.Count);
            int segUniqueParticipantCount = renderedMusic
                .SelectMany(m => m.Talent)
                .Where(t => !string.IsNullOrWhiteSpace(t.Id))
                .Select(t => t.Id)
                .Distinct()
                .Count();

            var reconciliation = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("Report generated (UTC)", DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")),
                new KeyValuePair<string, string>("Search type", "Segment SAM IDs"),
                new KeyValuePair<string, string>("SAM IDs requested", requestedSegmentSamIds.Count.ToString()),
                new KeyValuePair<string, string>("Segments matched & included", segments.Count.ToString()),
                new KeyValuePair<string, string>("SAM IDs with no matching segment", unmatchedSegmentSamIds.Count.ToString()),
                new KeyValuePair<string, string>("Music tracks with talent included", renderedMusic.Count.ToString()),
                new KeyValuePair<string, string>("Unique music tracks with talent", renderedMusic.Select(musicTrackKey).Distinct().Count().ToString()),
                new KeyValuePair<string, string>("Talent rows included", segMusicTalentRows.ToString()),
                new KeyValuePair<string, string>("Unique participants included", segUniqueParticipantCount.ToString()),            };
            if (unmatchedSegmentSamIds.Any())
            {
                reconciliation.Add(new KeyValuePair<string, string>("Unmatched SAM IDs", string.Join(", ", unmatchedSegmentSamIds)));
            }

            return generateExcelReport(
            segments,
                musicSegmentHeaderMapping,
                segment => buildRows(
                    new[] { segment },
                    request.FilterTalentByName,
                    seg => buildRowFromObject(seg, "Segments[0].", musicSegmentHeaderMapping),
                    seg => seg.Music?.SelectMany(music => buildRows(
                        new[] { music },
                        request.FilterTalentByName,
                        mus => buildRowFromObject(mus, "Music[0].", musicSegmentHeaderMapping),
                        mus => mus.Talent?.Select(talent => buildRowFromObject(talent, "Talent[0].", musicSegmentHeaderMapping))
                    ))
                ),
                reconciliation,
                _lastDropCheck
            );
        }

        private byte[] generateMusicReport(
            DbConnection conn, 
            DbTransaction transaction, 
            TalentReportRequest request)
        {
            var audioDict = getMusic(conn, transaction, null, request);
            var audios = audioDict.SelectMany(ad => ad.Value).ToList();

            audios.Sort((m1, m2) =>
            {
                if (m1.Id == null && m2.Id == null) return 0; // Both are null, consider them equal
                if (m1.Id == null) return -1; // Null values come first
                if (m2.Id == null) return 1;  // Null values come first

                return m1.Id.Value.CompareTo(m2.Id.Value);
            });

            foreach (var audio in audios)
            {
                audio.Talent.Sort((t1, t2) =>
                {
                    int nameComparison = string.Compare(t1.Name, t2.Name, StringComparison.Ordinal);
                    return nameComparison != 0 ? nameComparison : string.Compare(t1.Function, t2.Function, StringComparison.Ordinal);
                });
            }

            var requestedMusicIds = parseMusicIds(request.MusicIds);
            var foundMusicIds = new HashSet<string>(
                audios.Where(a => a.Id.HasValue).Select(a => a.Id.Value.ToString()),
                StringComparer.OrdinalIgnoreCase);
            var unmatchedMusicIds = requestedMusicIds.Where(id => !foundMusicIds.Contains(id)).ToList();
            int musicTalentRowCount = audios.Sum(a => a.Talent?.Count ?? 0);
            int musicUniqueParticipantCount = audios
                .Where(a => a.Talent != null)
                .SelectMany(a => a.Talent)
                .Where(t => !string.IsNullOrWhiteSpace(t.Id))
                .Select(t => t.Id)
                .Distinct()
                .Count();

            var reconciliation = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("Report generated (UTC)", DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")),
                new KeyValuePair<string, string>("Search type", "Music IDs"),
                new KeyValuePair<string, string>("Music IDs requested", requestedMusicIds.Count.ToString()),
                new KeyValuePair<string, string>("Music tracks matched & included", audios.Count.ToString()),
                new KeyValuePair<string, string>("Music IDs with no matching track", unmatchedMusicIds.Count.ToString()),
                new KeyValuePair<string, string>("Talent rows included", musicTalentRowCount.ToString()),
                new KeyValuePair<string, string>("Unique participants included", musicUniqueParticipantCount.ToString()),            };
            if (unmatchedMusicIds.Any())
            {
                reconciliation.Add(new KeyValuePair<string, string>("Unmatched Music IDs", string.Join(", ", unmatchedMusicIds)));
            }

            return generateExcelReport(
                audios,
                musicHeaderMapping,
                audio => buildRows(
                    new[] { audio },
                    request.FilterTalentByName,
                    a => buildRowFromObject(a, "Music[0].", musicHeaderMapping),
                    a => a.Talent?.Select(talent => buildRowFromObject(talent, "Talent[0].", musicHeaderMapping))
                ),
                reconciliation,
                _lastDropCheck
            );
        }

        private List<MusicEpisodeData> getMusicEpisodes(
            DbConnection conn,
            DbTransaction transaction,
            TalentReportRequest request)
        {
            var watch = Stopwatch.StartNew();
            var episodes = new List<MusicEpisodeData>();
            var platforms = GetKeyValueMappings(conn, transaction, "46AAA7D49F21F8498BD6A0D09A0A90F4");
            var whereClause = string.Empty;
            var parameters = new List<MySqlParameter>();

            switch ((TalentSearchByType)request.SearchType)
            {
                case TalentSearchByType.SeriesPlatformSeason:
                    if (string.IsNullOrEmpty(request.Series) || !request.Platform.HasValue || string.IsNullOrWhiteSpace(request.Seasons) || string.IsNullOrWhiteSpace(request.Distributor))
                    {
                        throw new ArgumentException("Series, Platform, Distributor and Season(s) must be specified.");
                    }

                    whereClause = $@"
                        fEpisodeSeries.`value` = @series
                            AND {getSeasonCondition(request.Seasons)}
                            AND fVersionPlatform.`value` = @platform
                            AND fDistributionPlatform.`value` = @platform
                            AND fDistributionDistributor.`value` = @distributor";

                    parameters.Add(new MySqlParameter("@series", MySqlDbType.String) { Value = request.Series });
                    parameters.Add(new MySqlParameter("@platform", MySqlDbType.String) { Value = request.Platform.Value.ToString() });
                    parameters.Add(new MySqlParameter("@distributor", MySqlDbType.String) { Value = request.Distributor });

                    break;
                case TalentSearchByType.EpisodeSamIds:
                    if (string.IsNullOrEmpty(request.EpisodeIds))
                    {
                        throw new ArgumentException("Episode IDs are required for this search type.");
                    }

                    // Validate and parse episode IDs
                    var validEpisodeIds = parseEpisodeIds(request.EpisodeIds);

                    whereClause = $"fVersionSamId.`value` IN ({buildInClause("epId", validEpisodeIds, parameters)})";

                    break;
                default:
                    throw new ArgumentException($"Unsupported search type: {request.SearchType}");
            }

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = TableFields.Format(string.Format(@"

                                SELECT 
	                                fEpisodeId.`value`,
	                                fEpisodeSeason.`value`,
	                                fVersionSamId.`value`,
	                                fVersionPlatform.`value`,
	                                fSeriesName.`value`,
	                                fEpisodeShowNumber.`value`,
	                                fEpisodeTitle.`value`,
	                                fDistributionAirDate.`value`,
                                    SUBSTRING_INDEX(fVersionRundown.`value`, '_', -1)
                                FROM Fields fEpisodeId
                                INNER JOIN Fields fEpisodeSeries 
	                                ON fEpisodeId.DataObjectid = fEpisodeSeries.DataObjectid 
		                                AND fEpisodeSeries.FieldTypeid = UNHEX('<%Episode.Series.MySql%>')
                                LEFT JOIN Fields fSeriesName 
	                                ON fEpisodeSeries.`value` = fSeriesName.DotNetDataObjectid
		                                AND fSeriesName.FieldTypeid = UNHEX('<%Series.Name.MySql%>')
                                INNER JOIN Fields fEpisodeSeason 
	                                ON fEpisodeId.DataObjectid = fEpisodeSeason.DataObjectid 
		                                AND fEpisodeSeason.FieldTypeid = UNHEX('<%Episode.Season.MySql%>')
                                LEFT JOIN Fields fEpisodeShowNumber 
	                                ON fEpisodeId.DataObjectid = fEpisodeShowNumber.DataObjectid 
		                                AND fEpisodeShowNumber.FieldTypeid = UNHEX('<%Episode.ShowNumber.MySql%>')
                                LEFT JOIN Fields fEpisodeTitle 
	                                ON fEpisodeId.DataObjectid = fEpisodeTitle.DataObjectid 
		                                AND fEpisodeTitle.FieldTypeid = UNHEX('<%Episode.Title.MySql%>')
                                INNER JOIN Fields fEpisodeVersions 
	                                ON fEpisodeId.DataObjectid = fEpisodeVersions.DataObjectid 
		                                AND fEpisodeVersions.FieldTypeid = UNHEX('<%Episode.Versions.MySql%>')
                                INNER JOIN DataObjects dVersions 
	                                ON fEpisodeVersions.`value` = dVersions.collection
                                INNER JOIN Fields fVersionPlatform 
	                                ON dVersions.id = fVersionPlatform.DataObjectid 
		                                AND fVersionPlatform.FieldTypeid = UNHEX('<%Version.Platform.MySql%>')
                                INNER JOIN Fields fVersionRundown 
	                                ON dVersions.id = fVersionRundown.DataObjectid 
		                                AND fVersionRundown.FieldTypeid = UNHEX('<%Version.Rundown.MySql%>')
                                INNER JOIN Fields fVersionSamId 
	                                ON dVersions.id = fVersionSamId.DataObjectid 
		                                AND fVersionSamId.FieldTypeid = UNHEX('<%Version.SAMID.MySql%>')
                                INNER JOIN Fields fDistributionSamId 
	                                ON fVersionSamId.`value` = fDistributionSamId.`value` 
		                                AND fDistributionSamId.FieldTypeid = UNHEX('<%Distribution.SAMID.MySql%>')
                                LEFT JOIN Fields fDistributionAirDate 
	                                ON fDistributionSamId.DataObjectid = fDistributionAirDate.DataObjectid 
		                                AND fDistributionAirDate.FieldTypeid = UNHEX('<%Distribution.FirstAirOrPublishDate.MySql%>')
                                LEFT JOIN Fields fDistributionPlatform
	                                ON fDistributionSamId.DataObjectid = fDistributionPlatform.DataObjectid
		                                AND fDistributionPlatform.FieldTypeid = UNHEX('<%Distribution.Platform.MySql%>')
                                LEFT JOIN Fields fDistributionDistributor
	                                ON fDistributionSamId.DataObjectid = fDistributionDistributor.DataObjectid
		                                AND fDistributionDistributor.FieldTypeid = UNHEX('<%Distribution.Distributor.MySql%>')
                                WHERE fEpisodeId.FieldTypeid = UNHEX('<%Episode.EpisodeCollectionId.MySql%>') 
                                    AND dVersions.`status` = 1
									AND dVersions.`templateId` = UNHEX('<%Version.DataObjectType.MySql%>')
                                    AND fVersionRundown.`value` IS NOT NULL AND TRIM(fVersionRundown.`value`) != ''
                                    AND {0}
                                ORDER BY fVersionSamId.`value`;

                            ", whereClause));

                cmd.Parameters.AddRange(parameters.ToArray());

                using (var result = cmd.ExecuteReader(CommandBehavior.SequentialAccess))
                {
                    while (result.Read())
                    {
                        var id = result.IsDBNull(0) ? null : result.GetStringLoose(0);
                        var season = result.IsDBNull(1) ? null : result.GetStringLoose(1);
                        var samId = result.IsDBNull(2) ? null : result.GetStringLoose(2);
                        var platform = result.IsDBNull(3) ? null : TransformIdsToNames(result.GetStringLoose(3), platforms, false);
                        var series = result.IsDBNull(4) ? null : result.GetStringLoose(4);

                        int? showNumber = GetSafeInt(result, 5);

                        if (showNumber.HasValue && showNumber.Value == -1)
                        {
                            showNumber = null;
                        }

                        var title = result.IsDBNull(6) ? null : result.GetStringLoose(6);
                        var airDate = result.IsDBNull(7) ? null : result.GetStringLoose(7);
                        Guid? rundownId = result.IsDBNull(8) ? null : Guid.TryParse(result.GetStringLoose(8), out Guid g) ? g : null;

                        if (rundownId != null)
                        {
                            episodes.Add(new MusicEpisodeData()
                            {
                                SamId = samId,
                                Id = id,
                                Season = season,
                                Platform = platform,
                                Series = series,
                                ShowNumber = showNumber,
                                Title = title,
                                AirDate = airDate,
                                RundownId = rundownId.Value
                            });
                        }
                    }
                }
            }

            watch.Stop();
            var ts = watch.Elapsed;
            var elapsedTime = string.Format("{0:00}:{1:00}:{2:00}.{3:00}",
                ts.Hours, ts.Minutes, ts.Seconds,
                ts.Milliseconds / 10);

            LambdaLogger.Log($"getMusicEpisodes elapsedTime: {elapsedTime}");

            addSegmentsToMusicEpisodes(conn, transaction, episodes, request);

            return episodes;
        }

        private void addSegmentsToMusicEpisodes(
            DbConnection conn,
            DbTransaction transaction,
            List<MusicEpisodeData> episodes,
            TalentReportRequest request)
        {
            // Gather version rundown collection ids
            var rundownIds = episodes
                .Select(e => e.RundownId)
                .Distinct()
                .ToList();

            if (rundownIds.Any())
            {
                var values = string.Join(",\n", rundownIds.Select(id => $"{ConvertGuidForMySql(id)}"));

                // Fetch segments
                var segmentDict = getMusicSegments(conn, transaction, values, request);

                // Map segments back to episodes
                foreach (var episode in episodes)
                {
                    var segmentList = new List<MusicSegmentData>();

                    if (segmentDict.ContainsKey(episode.RundownId))
                    {
                        segmentList = segmentDict[episode.RundownId];
                    }

                    episode.Segments = segmentList.OrderBy(s => s.Sequence).ToList();
                }
            }
        }

        private Dictionary<Guid, List<MusicSegmentData>> getMusicSegments(
            DbConnection conn,
            DbTransaction transaction,
            string mySqlRundownIdsInClause,
            TalentReportRequest request)
        {
            var watch = Stopwatch.StartNew();
            var segmentDict = new Dictionary<Guid, List<MusicSegmentData>>();
            var types = GetKeyValueMappings(conn, transaction, "3099BCF9EEA5D74C8A301405C4D41773");
            var searchBySamId = false;

            string query;
            var parameters = new List<MySqlParameter>();
            if (!string.IsNullOrWhiteSpace(mySqlRundownIdsInClause))
            {
                query = getSegmentQueryByContainer(mySqlRundownIdsInClause);
            }
            else if (!string.IsNullOrEmpty(request.SegmentIds))
            {
                searchBySamId = true;

                var validSegmentIds = parseSegmentIds(request.SegmentIds);
                query = getSegmentQueryBySamId(validSegmentIds, parameters);
            }
            else
            {
                throw new ArgumentException("Segment IDs or Rundown IDs are required.");
            }

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = TableFields.Format(query);
                cmd.Parameters.AddRange(parameters.ToArray());

                LambdaLogger.Log("getMusicSegments query: " + cmd.CommandText);

                using (var result = cmd.ExecuteReader(CommandBehavior.SequentialAccess))
                {
                    while (result.Read())
                    {
                        var id = result.IsDBNull(0) ? null : result.GetStringLoose(0);
                        var samId = result.IsDBNull(1) ? null : result.GetStringLoose(1);
                        Guid? guid = result.IsDBNull(2) ? null : result.GetGuid(2);
                        var title = result.IsDBNull(3) ? null : result.GetStringLoose(3);
                        var type = result.IsDBNull(4) ? null : result.GetStringLoose(4);

                        int? sequence = result.IsDBNull(5) ? null : result.GetInt32(5);

                        if (sequence.HasValue && sequence.Value == -1)
                        {
                            sequence = null;
                        }

                        Guid? audioId = result.IsDBNull(6) ? null : Guid.TryParse(result.GetStringLoose(6), out Guid g) ? g : null;
                        var seriesId = result.IsDBNull(7) ? null : result.GetStringLoose(7);

                        if (audioId != null && (searchBySamId || guid != null))
                        {
                            var segment = new MusicSegmentData
                            {
                                Id = id,
                                SamId = samId,
                                Guid = guid.HasValue ? guid.Value : Guid.NewGuid(),
                                Title = title,
                                TypeId = type,
                                Sequence = sequence.HasValue ? sequence.Value : 0,
                                AudioId = audioId.Value,
                                SeriesId = seriesId
                            };

                            segment.Type = TransformIdsToNames(segment.TypeId, types, false);

                            if (!segmentDict.ContainsKey(segment.Guid))
                            {
                                segmentDict[segment.Guid] = new List<MusicSegmentData>();
                            }

                            segmentDict[segment.Guid].Add(segment);
                        }
                    }
                }
            }

            watch.Stop();
            var ts = watch.Elapsed;
            var elapsedTime = string.Format("{0:00}:{1:00}:{2:00}.{3:00}",
                ts.Hours, ts.Minutes, ts.Seconds,
                ts.Milliseconds / 10);

            LambdaLogger.Log($"getMusicSegments elapsedTime: {elapsedTime}");

            addMusicToMusicSegments(conn, transaction, segmentDict, request);

            return segmentDict;
        }

        private string getSegmentQueryByContainer(string rundownIdsInClause)
        {
            return $@"
                SELECT 
                    fSegmentId.`value`,
                    fSegmentSamId.`value`,
                    dSegmentContainers.collectionId,
                    fSegmentTitle.`value`,
                    fSegmentType.`value`,
                    fSegmentContainerSequenceNo.`value`,
                    SUBSTRING_INDEX(fSegmentAudio.`value`, '_', -1),
                    fSeriesId.`value`
                FROM DataObjects dSegmentContainers
                INNER JOIN Fields fSegmentContainerVideo 
                    ON dSegmentContainers.id = fSegmentContainerVideo.DataObjectid 
                    AND fSegmentContainerVideo.FieldTypeid = UNHEX('<%SegmentContainer.Video.MySql%>')
                LEFT JOIN Fields fSegmentContainerSequenceNo 
                    ON dSegmentContainers.id = fSegmentContainerSequenceNo.DataObjectid 
                    AND fSegmentContainerSequenceNo.FieldTypeid = UNHEX('<%SegmentContainer.Sequence.MySql%>')
                INNER JOIN Fields fSegmentSamId 
                    ON fSegmentContainerVideo.`value` = fSegmentSamId.DotNetDataObjectid 
                    AND fSegmentSamId.FieldTypeid = UNHEX('<%Segment.SamId.MySql%>')
                LEFT JOIN Fields fSegmentTitle 
                    ON fSegmentSamId.DataObjectid = fSegmentTitle.DataObjectid 
                    AND fSegmentTitle.FieldTypeid = UNHEX('<%Segment.Title.MySql%>')
                LEFT JOIN Fields fSegmentId 
                    ON fSegmentSamId.DataObjectid = fSegmentId.DataObjectid 
                    AND fSegmentId.FieldTypeid = UNHEX('<%Segment.Id.MySql%>')
                LEFT JOIN Fields fSegmentType 
                    ON fSegmentSamId.DataObjectid = fSegmentType.DataObjectid 
                    AND fSegmentType.FieldTypeid = UNHEX('<%Segment.SegmentType.MySql%>')
                INNER JOIN Fields fSegmentAudio 
                    ON fSegmentSamId.DataObjectid = fSegmentAudio.DataObjectid 
                    AND fSegmentAudio.FieldTypeid = UNHEX('<%Segment.Audio.MySql%>')
                LEFT JOIN Fields fSegmentSeries
                    ON fSegmentSamId.DataObjectid = fSegmentSeries.DataObjectid
                        AND fSegmentSeries.FieldTypeid = UNHEX('<%Segment.Series.MySql%>')
                LEFT JOIN Fields fSeriesId
                    ON fSegmentSeries.`value` = fSeriesId.DotNetDataObjectid
                        AND fSeriesId.FieldTypeid = UNHEX('<%Series.Id.MySql%>')
                WHERE dSegmentContainers.`status` = 1 
                    AND dSegmentContainers.templateId = UNHEX('<%SegmentContainer.DataObjectType.MySql%>')
                    AND fSegmentAudio.`value` IS NOT NULL 
                    AND TRIM(fSegmentAudio.`value`) != ''
                    AND dSegmentContainers.collectionId IN ({rundownIdsInClause})
            ";
        }

        private string getSegmentQueryBySamId(List<string> segmentSamIds, List<MySqlParameter> parameters)
        {
            return getSegmentFieldJoins() + $" AND fSegmentSamId.`value` IN ({buildInClause("segId", segmentSamIds, parameters)})";
        }

        private static string getSegmentFieldJoins()
        {
            return @"
                SELECT 
                    fSegmentId.`value`,
                    fSegmentSamId.`value`,
                    NULL AS collectionId,
                    fSegmentTitle.`value`,
                    fSegmentType.`value`,
                    NULL AS sequence,
                    SUBSTRING_INDEX(fSegmentAudio.`value`, '_', -1),
                    fSeriesId.`value`
                FROM Fields fSegmentSamId
                LEFT JOIN Fields fSegmentId 
                    ON fSegmentSamId.DataObjectid = fSegmentId.DataObjectid 
                    AND fSegmentId.FieldTypeid = UNHEX('<%Segment.Id.MySql%>')
                LEFT JOIN Fields fSegmentTitle 
                    ON fSegmentSamId.DataObjectid = fSegmentTitle.DataObjectid 
                    AND fSegmentTitle.FieldTypeid = UNHEX('<%Segment.Title.MySql%>')
                LEFT JOIN Fields fSegmentType 
                    ON fSegmentSamId.DataObjectid = fSegmentType.DataObjectid 
                    AND fSegmentType.FieldTypeid = UNHEX('<%Segment.SegmentType.MySql%>')
                INNER JOIN Fields fSegmentAudio 
                    ON fSegmentSamId.DataObjectid = fSegmentAudio.DataObjectid 
                    AND fSegmentAudio.FieldTypeid = UNHEX('<%Segment.Audio.MySql%>')
                LEFT JOIN Fields fSegmentSeries
                    ON fSegmentSamId.DataObjectid = fSegmentSeries.DataObjectid
                        AND fSegmentSeries.FieldTypeid = UNHEX('<%Segment.Series.MySql%>')
                LEFT JOIN Fields fSeriesId
                    ON fSegmentSeries.`value` = fSeriesId.DotNetDataObjectid
                        AND fSeriesId.FieldTypeid = UNHEX('<%Series.Id.MySql%>')
                WHERE fSegmentSamId.FieldTypeid = UNHEX('<%Segment.SamId.MySql%>')
                    AND fSegmentAudio.`value` IS NOT NULL 
                    AND TRIM(fSegmentAudio.`value`) != ''
            ";
        }

        private void addMusicToMusicSegments(
            DbConnection conn,
            DbTransaction transaction,
            Dictionary<Guid, List<MusicSegmentData>> segmentDict,
            TalentReportRequest request)
        {
            // Gather segments
            var segments = segmentDict.SelectMany(sd => sd.Value).ToList();

            // Gather segment audio ids
            var audioIds = segmentDict
                .SelectMany(sd => sd.Value.Select(s => s.AudioId))
                .Distinct()
                .ToList();

            if (audioIds.Any())
            {
                var values = string.Join(",\n", audioIds.Select(id => $"{ConvertGuidForMySql(id)}"));

                // Fetch audio
                var audioDict = getMusic(conn, transaction, values, request);

                // Map audio back to segments
                foreach (var segment in segments)
                {
                    var audioList = new List<MusicData>();

                    if (audioDict.ContainsKey(segment.AudioId))
                    {
                        audioList = audioDict[segment.AudioId];
                    }

                    for (var i = 0; i < audioList.Count; i++)
                    {
                        audioList[i].Sequence = i + 1;
                    }

                    segment.Music = audioList;
                    segment.MusicCount = audioList.Count;
                }
            }
        }

        private Dictionary<Guid, List<MusicData>> getMusic(
            DbConnection conn,
            DbTransaction transaction,
            string mySqlAudioIdsInClause,
            TalentReportRequest request)
        {
            var watch = Stopwatch.StartNew();
            var audioDict = new Dictionary<Guid, List<MusicData>>();
            var usages = GetKeyValueMappings(conn, transaction, "6C422304B0C498409982B8412A8907C7");
            var sources = GetKeyValueMappings(conn, transaction, "60BED551D52DF24DA91BEA7AAA337C23");
            var searchByAudioId = false;

            string query;
            var parameters = new List<MySqlParameter>();
            if (!string.IsNullOrWhiteSpace(mySqlAudioIdsInClause))
            {
                query = getAudioQueryByContainer(mySqlAudioIdsInClause);
            }
            else if (!string.IsNullOrEmpty(request.MusicIds))
            {
                searchByAudioId = true;

                var validMusicIds = parseMusicIds(request.MusicIds);
                query = getAudioQueryByMusicIds(validMusicIds, parameters);
            }
            else
            {
                throw new ArgumentException("Segment IDs or Rundown IDs are required.");
            }

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = TableFields.Format(query);
                cmd.Parameters.AddRange(parameters.ToArray());

                LambdaLogger.Log("getMusic query: " + cmd.CommandText);

                using (var result = cmd.ExecuteReader(CommandBehavior.SequentialAccess))
                {
                    while (result.Read())
                    {
                        if (searchByAudioId || !result.IsDBNull(0))
                        {
                            Guid? guid = result.IsDBNull(0) ? null : result.GetGuid(0);
                            var title = result.IsDBNull(1) ? null : result.GetStringLoose(1);

                            int? id = GetSafeInt(result, 2);

                            if (id.HasValue && id.Value == -1)
                            {
                                id = null;
                            }

                            var series = result.IsDBNull(3) ? null : result.GetStringLoose(3);
                            var usageId = GetSafeInt(result, 4);
                            var sourceId = GetSafeInt(result, 5);
                            var subtitle = result.IsDBNull(6) ? null : result.GetStringLoose(6);
                            var arrangerLastPaid = result.IsDBNull(7) ? null : result.GetStringLoose(7);
                            var pagesOfMusic = result.IsDBNull(8) ? null : result.GetStringLoose(8);
                            Guid? contributorsId = result.IsDBNull(9) ? null : Guid.TryParse(result.GetStringLoose(9), out Guid g) ? g : null;
                            var recordedTime = result.IsDBNull(10) ? null : result.GetStringLoose(10);
                            var recordedTimeSeconds = GetSafeInt(result, 11, 0);
                            var recordedDate = result.IsDBNull(12) ? null : result.GetStringLoose(12);
                            var seasonProduced = result.IsDBNull(13) ? null : result.GetStringLoose(13);
                            var keywords = result.IsDBNull(14) ? null : result.GetStringLoose(14);
                            var notes = result.IsDBNull(15) ? null : result.GetStringLoose(15);
                            var legalNotes = result.IsDBNull(16) ? null : result.GetStringLoose(16);

                            if (contributorsId != null)
                            {
                                var audio = new MusicData()
                                {
                                    Guid = guid.HasValue ? guid.Value : Guid.NewGuid(),
                                    Title = title,
                                    Id = id,
                                    Series = series,
                                    UsageId = usageId,
                                    SourceId = sourceId,
                                    Subtitle = subtitle,
                                    ArrangerLastPaid = arrangerLastPaid,
                                    PagesOfMusic = pagesOfMusic,
                                    ContributorsId = contributorsId.Value,
                                    ElapsedTime = recordedTime,
                                    ElapsedTimeSeconds = recordedTimeSeconds,
                                    RecordedDate = recordedDate,
                                    SeasonProduced = seasonProduced,
                                    Keywords = keywords,
                                    Notes = notes,
                                    LegalNotes = legalNotes
                                };

                                audio.Usage = TransformIdsToNames(audio.UsageId.ToString(), usages, false);
                                audio.Source = TransformIdsToNames(audio.SourceId.ToString(), sources, false);

                                if (!audioDict.ContainsKey(audio.Guid))
                                {
                                    audioDict[audio.Guid] = new List<MusicData>();
                                }

                                audioDict[audio.Guid].Add(audio);
                            }
                        }
                    }
                }
            }

            watch.Stop();
            var ts = watch.Elapsed;
            var elapsedTime = string.Format("{0:00}:{1:00}:{2:00}.{3:00}",
                ts.Hours, ts.Minutes, ts.Seconds,
                ts.Milliseconds / 10);

            LambdaLogger.Log($"getMusic elapsedTime: {elapsedTime}");

            addTalentToMusic(conn, transaction, audioDict, request);

            return audioDict;
        }

        private string getAudioQueryByMusicIds(List<string> musicIds, List<MySqlParameter> parameters)
        {
            string whereClause = $"AND fAudioId.`value` IN ({buildInClause("musicId", musicIds, parameters)})";

            return $@"
                SELECT
                    NULL AS collectionId,
                    fAudioTitle.`value`,
                    fAudioId.`value`,
                    fSeriesName.`value`,
                    fAudioUsage.`value`,
                    fAudioSource.`value`,
                    fAudioSubtitle.`value`,
                    fAudioArrangerLastPaid.`value`,
                    fAudioPagesOfMusic.`value`,
                    SUBSTRING_INDEX(fAudioContributorsId.`value`, '_', -1),
                    NULL AS elapsedTime,                    
                    NULL AS elapsedTimeSeconds,
                    fAudioRecordedDate.`value`,
                    fAudioSeasonProduced.`value`,
                    fAudioKeywords.`value`,
                    fAudioNotes.`value`,
                    fAudioLegalNotes.`value`
                FROM Fields fAudioId
                LEFT JOIN Fields fAudioTitle ON fAudioId.DataObjectid = fAudioTitle.DataObjectid AND fAudioTitle.FieldTypeid = UNHEX('<%Audio.Title.MySql%>')
                LEFT JOIN Fields fAudioSeries ON fAudioId.DataObjectid = fAudioSeries.DataObjectid AND fAudioSeries.FieldTypeid = UNHEX('<%Audio.OriginalSeries.MySql%>')
                LEFT JOIN Fields fAudioUsage ON fAudioId.DataObjectid = fAudioUsage.DataObjectid AND fAudioUsage.FieldTypeid = UNHEX('<%Audio.Usage.MySql%>')
                LEFT JOIN Fields fAudioSource ON fAudioId.DataObjectid = fAudioSource.DataObjectid AND fAudioSource.FieldTypeid = UNHEX('<%Audio.Source.MySql%>')
                LEFT JOIN Fields fAudioSubtitle ON fAudioId.DataObjectid = fAudioSubtitle.DataObjectid AND fAudioSubtitle.FieldTypeid = UNHEX('<%Audio.Subtitle.MySql%>')
                LEFT JOIN Fields fAudioArrangerLastPaid ON fAudioId.DataObjectid = fAudioArrangerLastPaid.DataObjectid AND fAudioArrangerLastPaid.FieldTypeid = UNHEX('<%Audio.ArrangerLastPaid.MySql%>')
                LEFT JOIN Fields fAudioPagesOfMusic ON fAudioId.DataObjectid = fAudioPagesOfMusic.DataObjectid AND fAudioPagesOfMusic.FieldTypeid = UNHEX('<%Audio.PagesOfMusic.MySql%>')
                INNER JOIN Fields fAudioContributorsId ON fAudioId.DataObjectid = fAudioContributorsId.DataObjectid AND fAudioContributorsId.FieldTypeid = UNHEX('<%Audio.Contributors.MySql%>')
                LEFT JOIN Fields fAudioRecordedDate ON fAudioId.DataObjectid = fAudioRecordedDate.DataObjectid AND fAudioRecordedDate.FieldTypeid = UNHEX('<%Audio.RecordedDate.MySql%>')
                LEFT JOIN Fields fAudioSeasonProduced ON fAudioId.DataObjectid = fAudioSeasonProduced.DataObjectid AND fAudioSeasonProduced.FieldTypeid = UNHEX('<%Audio.SeasonProduced.MySql%>')
                LEFT JOIN Fields fAudioKeywords ON fAudioId.DataObjectid = fAudioKeywords.DataObjectid AND fAudioKeywords.FieldTypeid = UNHEX('<%Audio.Keywords.MySql%>')
                LEFT JOIN Fields fAudioNotes ON fAudioId.DataObjectid = fAudioNotes.DataObjectid AND fAudioNotes.FieldTypeid = UNHEX('<%Audio.Notes.MySql%>')
                LEFT JOIN Fields fAudioLegalNotes ON fAudioId.DataObjectid = fAudioLegalNotes.DataObjectid AND fAudioLegalNotes.FieldTypeid = UNHEX('<%Audio.LegalNotes.MySql%>')
                LEFT JOIN Fields fSeriesName ON fAudioSeries.`value` = fSeriesName.DotNetDataObjectid AND fSeriesName.FieldTypeid = UNHEX('<%Series.Name.MySql%>')
                WHERE fAudioId.FieldTypeid = UNHEX('<%Audio.Id.MySql%>')
                  {whereClause} AND fAudioContributorsId.`value` IS NOT NULL AND TRIM(fAudioContributorsId.`value`) != ''
            ";
        }

        private string getAudioQueryByContainer(string audioContainerIdsInClause)
        {
            return $@"
                SELECT dAudioContainers.collectionId,
                       fAudioTitle.`value`,
                       fAudioId.`value`,
                       fSeriesName.`value`,
                       fAudioUsage.`value`,
                       fAudioSource.`value`,
                       fAudioSubtitle.`value`,
                       fAudioArrangerLastPaid.`value`,
                       fAudioPagesOfMusic.`value`,
                       SUBSTRING_INDEX(fAudioContributorsId.`value`, '_', -1),
                       fAudioContainerElapsedTime.`value`,
                       TIME_TO_SEC(fAudioContainerElapsedTime.`value`),
                       fAudioRecordedDate.`value`,
                       fAudioSeasonProduced.`value`,
                       fAudioKeywords.`value`,
                       fAudioNotes.`value`,
                       fAudioLegalNotes.`value`
                FROM DataObjects dAudioContainers
                INNER JOIN Fields fAudioContainerAudio ON dAudioContainers.id = fAudioContainerAudio.DataObjectid AND fAudioContainerAudio.FieldTypeid = UNHEX('<%AudioContainer.Audio.MySql%>')
                LEFT JOIN Fields fAudioContainerElapsedTime ON dAudioContainers.id = fAudioContainerElapsedTime.DataObjectid AND fAudioContainerElapsedTime.FieldTypeid = UNHEX('<%AudioContainer.ElapsedTime.MySql%>')
                INNER JOIN Fields fAudioId ON fAudioContainerAudio.`value` = fAudioId.DotNetDataObjectid AND fAudioId.FieldTypeid = UNHEX('<%Audio.Id.MySql%>')
                LEFT JOIN Fields fAudioTitle ON fAudioId.DataObjectid = fAudioTitle.DataObjectid AND fAudioTitle.FieldTypeid = UNHEX('<%Audio.Title.MySql%>')
                LEFT JOIN Fields fAudioSeries ON fAudioId.DataObjectid = fAudioSeries.DataObjectid AND fAudioSeries.FieldTypeid = UNHEX('<%Audio.OriginalSeries.MySql%>')
                LEFT JOIN Fields fAudioUsage ON fAudioId.DataObjectid = fAudioUsage.DataObjectid AND fAudioUsage.FieldTypeid = UNHEX('<%Audio.Usage.MySql%>')
                LEFT JOIN Fields fAudioSource ON fAudioId.DataObjectid = fAudioSource.DataObjectid AND fAudioSource.FieldTypeid = UNHEX('<%Audio.Source.MySql%>')
                LEFT JOIN Fields fAudioSubtitle ON fAudioId.DataObjectid = fAudioSubtitle.DataObjectid AND fAudioSubtitle.FieldTypeid = UNHEX('<%Audio.Subtitle.MySql%>')
                LEFT JOIN Fields fAudioArrangerLastPaid ON fAudioId.DataObjectid = fAudioArrangerLastPaid.DataObjectid AND fAudioArrangerLastPaid.FieldTypeid = UNHEX('<%Audio.ArrangerLastPaid.MySql%>')
                LEFT JOIN Fields fAudioPagesOfMusic ON fAudioId.DataObjectid = fAudioPagesOfMusic.DataObjectid AND fAudioPagesOfMusic.FieldTypeid = UNHEX('<%Audio.PagesOfMusic.MySql%>')
                INNER JOIN Fields fAudioContributorsId ON fAudioId.DataObjectid = fAudioContributorsId.DataObjectid AND fAudioContributorsId.FieldTypeid = UNHEX('<%Audio.Contributors.MySql%>')
                LEFT JOIN Fields fAudioRecordedDate ON fAudioId.DataObjectid = fAudioRecordedDate.DataObjectid AND fAudioRecordedDate.FieldTypeid = UNHEX('<%Audio.RecordedDate.MySql%>')
                LEFT JOIN Fields fAudioSeasonProduced ON fAudioId.DataObjectid = fAudioSeasonProduced.DataObjectid AND fAudioSeasonProduced.FieldTypeid = UNHEX('<%Audio.SeasonProduced.MySql%>')
                LEFT JOIN Fields fAudioKeywords ON fAudioId.DataObjectid = fAudioKeywords.DataObjectid AND fAudioKeywords.FieldTypeid = UNHEX('<%Audio.Keywords.MySql%>')
                LEFT JOIN Fields fAudioNotes ON fAudioId.DataObjectid = fAudioNotes.DataObjectid AND fAudioNotes.FieldTypeid = UNHEX('<%Audio.Notes.MySql%>')
                LEFT JOIN Fields fAudioLegalNotes ON fAudioId.DataObjectid = fAudioLegalNotes.DataObjectid AND fAudioLegalNotes.FieldTypeid = UNHEX('<%Audio.LegalNotes.MySql%>')
                LEFT JOIN Fields fSeriesName ON fAudioSeries.`value` = fSeriesName.DotNetDataObjectid AND fSeriesName.FieldTypeid = UNHEX('<%Series.Name.MySql%>')                
                WHERE dAudioContainers.`status` = 1
                  AND dAudioContainers.templateId = UNHEX('<%AudioContainer.DataObjectType.MySql%>')
                  AND fAudioContributorsId.`value` IS NOT NULL AND TRIM(fAudioContributorsId.`value`) != ''
                  AND dAudioContainers.collectionId IN ({audioContainerIdsInClause})
            ";
        }

        private void addTalentToMusic(
            DbConnection conn,
            DbTransaction transaction,
            Dictionary<Guid, List<MusicData>> audioDict,
            TalentReportRequest request)
        {
            // Gather audio
            var audios = audioDict.SelectMany(ad => ad.Value).ToList();

            // Gather audio contributor ids
            var contributorsId = audioDict
                .SelectMany(ad => ad.Value.Select(a => a.ContributorsId))
                .Distinct()
                .ToList();

            if (contributorsId.Any())
            {
                var values = string.Join(",\n", contributorsId.Select(id => $"{ConvertGuidForMySql(id)}"));

                // Fetch talent
                var talentDict = getTalent(conn, transaction, values, request);

                // Map segments back to episodes
                foreach (var audio in audios)
                {
                    var talentList = new List<MusicTalentData>();

                    if (talentDict.ContainsKey(audio.ContributorsId))
                    {
                        talentList = talentDict[audio.ContributorsId];
                    }

                    audio.Talent = talentList.OrderBy(t => t.Name).ToList();
                }
            }
        }

        private Dictionary<Guid, List<MusicTalentData>> getTalent(
            DbConnection conn, 
            DbTransaction transaction, 
            string contributorIds, 
            TalentReportRequest request)
        {
            var watch = Stopwatch.StartNew();
            var talentDict = new Dictionary<Guid, List<MusicTalentData>>();
            var hireTypes = GetKeyValueMappings(conn, transaction, "4A3F18D1A83711EBA705126CC98F7A19");
            var paycodes = GetKeyValueMappings(conn, transaction, "9B002D233F5283C690B8C9749EF5D336");
            var payModes = GetKeyValueMappings(conn, transaction, "B594C3ACBFC511EBA705126CC98F7A19");
            var functions = GetKeyValueMappings(conn, transaction, "2AD77C16BED711E9BF57129D27A4875A");
            var performanceClasses = GetKeyValueMappings(conn, transaction, "2AD77C16BED711E9BF57129D27A4875A");
            var publishers = GetKeyValueMappings(conn, transaction, "96B09F06476611EABF57129D27A4875A");
            var perfRts = GetKeyValueMappings(conn, transaction, "CCD0148D420F11EABF57129D27A4875A");

            var talentFilters = new List<string>();
            var parameters = new List<MySqlParameter>();

            if (!string.IsNullOrEmpty(request.FirstName))
            {
                talentFilters.Add("fFirstName.`value` LIKE @firstName");
                parameters.Add(new MySqlParameter("@firstName", MySqlDbType.String) { Value = $"%{request.FirstName}%" });
            }

            if (!string.IsNullOrEmpty(request.LastName))
            {
                talentFilters.Add("fLastName.`value` LIKE @lastName");
                parameters.Add(new MySqlParameter("@lastName", MySqlDbType.String) { Value = $"%{request.LastName}%" });
            }

            if (request.TalentFilter == MusicTalentFilter.Musicians)
            {
                talentFilters.Add("fFunction.`value` NOT IN (16, 17)");
            }
            else if (request.TalentFilter == MusicTalentFilter.ComposersAndLyricists)
            {
                talentFilters.Add("fFunction.`value` IN (16, 17)");
            }

            // Build the dynamic WHERE clause
            var whereClause = talentFilters.Any()
                ? $"AND {string.Join(" AND ", talentFilters)}"
                : string.Empty;

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = TableFields.Format(string.Format(@"

                   SELECT  contributors.collectionId,
	                       contributors.ParticipantId,
                           contributors.LastName,
                           contributors.FirstName,
                           contributors.MiddleInitial,
                           contributors.`Name`,
                           contributors.HireTypeId,
                           NULL AS PayeeCheck, -- ignore
                           contributors.Ein,
                           NULL AS Paymode,
                           contributors.Pension,
                           CASE
						        WHEN contributors.`Status` = 4 THEN 'Yes'
						        ELSE 'No'
					       END AS Deceased,
                           contributors.FunctionId,
                           NULL AS PayCodeId,
                           NULL AS TalentPayNotes,
                           contributors.PerformanceClassId,
                           CASE 
                               WHEN fSplitsParticipant.`value` IS NULL THEN contributors.PublisherId
                               ELSE NULL
                           END AS PublisherId,
                           CASE 
                               WHEN fSplitsParticipant.`value` IS NULL THEN contributors.PerfRtsId
                               ELSE NULL
                           END AS PerfRtsId,
                           fSplitsWriterShare.`value` AS WrtShr,
                           fSplitsPercOwn.`value` AS PercOwn,
                           fSplitsPercUsPerf.`value` AS PercUsPerf,
                           fSplitsPercIntlPerf.`value` AS PercIntlPerf,
                           fSplitsPercCollMech.`value` AS PercCollMech,
                           fSplitsPercPayMech.`value` AS PercPayMech,
                           fSplitsIntPty.`value` AS IntPty,
                           contributors.IsStaff,
                           contributors.LoanoutCompany
                    FROM (
                        SELECT roles.collectionId,
                               fContributorParticipant.DotNetDataObjectid AS Id,
                               fParticipantId.`value` AS ParticipantId,
                               fLastName.`value` AS LastName,
                               fFirstName.`value` AS FirstName,
                               fMiddleInitial.`value` AS MiddleInitial,
                               fName.`value` AS `Name`,
                               fIsStaff.`value` AS IsStaff,
                               fLoanoutCompany.`value` AS LoanoutCompany,
                               fHireTypeId.`value` AS HireTypeId,
                               fPension.`value` AS Pension,
                               fParticipantStatus.`value` AS `Status`,
                               CASE
                                    WHEN fEin.value IS NULL OR fEin.value = '' THEN fEin.value
                                    WHEN REPLACE(fEin.value, '-', '') REGEXP '^[0-9]{{9}}$'
                                         AND REPLACE(fEin.value, '-', '') != '000000000'
                                        THEN fEin.value
                                    ELSE NULL
                               END AS Ein,
                               fFunction.`value` AS FunctionId,
                               fPerformanceClass.`value` AS PerformanceClassId,
                               fPublisher.`value` AS PublisherId,
                               fPerfRts.`value` AS PerfRtsId
                        FROM DataObjects roles
                        INNER JOIN Fields fContributorParticipant
	                        ON roles.id = fContributorParticipant.DataObjectid
		                        AND fContributorParticipant.FieldTypeid = UNHEX('<%AudioContributor.Contributor.MySql%>')
                        INNER JOIN Fields fParticipantId
	                        ON fContributorParticipant.`value` = fParticipantId.DotNetDataObjectid
		                        AND fParticipantId.FieldTypeid = UNHEX('<%Participant.Id.MySql%>')
                        LEFT JOIN Fields fLastName
	                        ON fParticipantId.DataObjectid = fLastName.DataObjectid
		                        AND fLastName.FieldTypeid = UNHEX('<%Participant.LastName.MySql%>')
                        LEFT JOIN Fields fFirstName
	                        ON fParticipantId.DataObjectid = fFirstName.DataObjectid
		                        AND fFirstName.FieldTypeid = UNHEX('<%Participant.FirstName.MySql%>')
                        LEFT JOIN Fields fMiddleInitial
	                        ON fParticipantId.DataObjectid = fMiddleInitial.DataObjectid
		                        AND fMiddleInitial.FieldTypeid = UNHEX('<%Participant.MiddleInitial.MySql%>')
                        LEFT JOIN Fields fName
	                        ON fParticipantId.DataObjectid = fName.DataObjectid
		                        AND fName.FieldTypeid = UNHEX('<%Participant.FullName.MySql%>')
                        LEFT JOIN Fields fIsStaff
	                        ON fParticipantId.DataObjectid = fIsStaff.DataObjectid
		                        AND fIsStaff.FieldTypeid = UNHEX('<%Participant.IsStaff.MySql%>')
                        LEFT JOIN Fields fLoanoutCompany
	                        ON fParticipantId.DataObjectid = fLoanoutCompany.DataObjectid
		                        AND fLoanoutCompany.FieldTypeid = UNHEX('<%Participant.LoanoutCompany.MySql%>')
                        LEFT JOIN Fields fHireTypeId
	                        ON fParticipantId.DataObjectid = fHireTypeId.DataObjectid
		                        AND fHireTypeId.FieldTypeid = UNHEX('<%Participant.HireType.MySql%>')
                        LEFT JOIN Fields fPension 
                            ON fParticipantId.DataObjectid = fPension.DataObjectid 
                                AND fPension.FieldTypeid = UNHEX('<%Participant.Pension.MySql%>')
                        LEFT JOIN Fields fParticipantStatus 
                            ON fParticipantId.DataObjectid = fParticipantStatus.DataObjectid 
                                AND fParticipantStatus.FieldTypeid = UNHEX('<%Participant.Status.MySql%>')
                        LEFT JOIN Fields fEin 
                            ON fParticipantId.DataObjectid = fEin.DataObjectid 
                                AND fEin.FieldTypeid = UNHEX('<%Participant.LoanoutEIN.MySql%>')
                        LEFT JOIN Fields fFunction
	                        ON roles.id = fFunction.DataObjectid
		                        AND fFunction.FieldTypeid = UNHEX('<%AudioContributor.Function.MySql%>')
                        LEFT JOIN Fields fPerformanceClass
	                        ON roles.id = fPerformanceClass.DataObjectid
		                        AND fPerformanceClass.FieldTypeid = UNHEX('<%AudioContributor.PerformanceClass.MySql%>')
                        LEFT JOIN Fields fPublisher
	                        ON roles.id = fPublisher.DataObjectid
		                        AND fPublisher.FieldTypeid = UNHEX('<%AudioContributor.Publishers.MySql%>')
                        LEFT JOIN Fields fPerfRts
	                        ON roles.id = fPerfRts.DataObjectid
		                        AND fPerfRts.FieldTypeid = UNHEX('<%AudioContributor.PerfRts.MySql%>')
                        WHERE roles.`status` = 1
	                        AND roles.templateId = UNHEX('<%AudioContributor.DataObjectType.MySql%>')
	                        AND roles.collectionId IN ({0})
                            {1} -- Inject dynamic filters
                    ) contributors
                    LEFT JOIN Fields fSplitsContributor -- LEFT JOINs because not all contributors will have corresponding splits
	                    ON contributors.Id = fSplitsContributor.`value`
		                    AND fSplitsContributor.FieldTypeid = UNHEX('<%AudioSplit.Contributor.MySql%>')
                    LEFT JOIN Fields fSplitsParticipant
	                    ON fSplitsContributor.DataObjectid = fSplitsParticipant.DataObjectid
		                    AND fSplitsParticipant.FieldTypeid = UNHEX('<%AudioSplit.ParticipantId.MySql%>')
                    LEFT JOIN Fields fSplitsWriterShare
	                    ON fSplitsContributor.DataObjectid = fSplitsWriterShare.DataObjectid
		                    AND fSplitsWriterShare.FieldTypeid = UNHEX('<%AudioSplit.Wrt_share.MySql%>')
                    LEFT JOIN Fields fSplitsPercOwn
	                    ON fSplitsContributor.DataObjectid = fSplitsPercOwn.DataObjectid
		                    AND fSplitsPercOwn.FieldTypeid = UNHEX('<%AudioSplit.PercentOwn.MySql%>')
                    LEFT JOIN Fields fSplitsPercUsPerf
	                    ON fSplitsContributor.DataObjectid = fSplitsPercUsPerf.DataObjectid
		                    AND fSplitsPercUsPerf.FieldTypeid = UNHEX('<%AudioSplit.Percent_us_perf.MySql%>')
                    LEFT JOIN Fields fSplitsPercIntlPerf
	                    ON fSplitsContributor.DataObjectid = fSplitsPercIntlPerf.DataObjectid
		                    AND fSplitsPercIntlPerf.FieldTypeid = UNHEX('<%AudioSplit.Percent_intl_perf.MySql%>')
                    LEFT JOIN Fields fSplitsPercCollMech
	                    ON fSplitsContributor.DataObjectid = fSplitsPercCollMech.DataObjectid
		                    AND fSplitsPercCollMech.FieldTypeid = UNHEX('<%AudioSplit.Percent_int_pty.MySql%>')
                    LEFT JOIN Fields fSplitsPercPayMech
	                    ON fSplitsContributor.DataObjectid = fSplitsPercPayMech.DataObjectid
		                    AND fSplitsPercPayMech.FieldTypeid = UNHEX('<%AudioSplit.Percent_pay_mech.MySql%>')
                    LEFT JOIN Fields fSplitsIntPty
	                    ON fSplitsContributor.DataObjectid = fSplitsIntPty.DataObjectid
		                    AND fSplitsIntPty.FieldTypeid = UNHEX('<%AudioSplit.Percent_int_pty.MySql%>');

                ", contributorIds, whereClause));

                cmd.Parameters.AddRange(parameters.ToArray());

                LambdaLogger.Log("getTalent query: " + cmd.CommandText);

                using (var result = cmd.ExecuteReader(CommandBehavior.SequentialAccess))
                {
                    while (result.Read())
                    {
                        Guid? guid = result.IsDBNull(0) ? null : result.GetGuid(0);
                        var id = result.IsDBNull(1) ? null : result.GetStringLoose(1);
                        var lastName = result.IsDBNull(2) ? null : result.GetStringLoose(2);
                        var firstName = result.IsDBNull(3) ? null : result.GetStringLoose(3);
                        var middleInitial = result.IsDBNull(4) ? null : result.GetStringLoose(4);
                        var name = result.IsDBNull(5) ? null : result.GetStringLoose(5);
                        var payeeTypeId = result.IsDBNull(6) ? null : result.GetStringLoose(6);
                        var payeeCheck = result.IsDBNull(7) ? null : result.GetStringLoose(7);
                        var ein = result.IsDBNull(8) ? null : result.GetStringLoose(8);
                        var paymode = result.IsDBNull(9) ? null : result.GetStringLoose(9);
                        var pension = result.IsDBNull(10) ? false : result.GetStringLoose(10).Trim().Equals("true", StringComparison.OrdinalIgnoreCase);
                        var deceased = result.IsDBNull(11) ? null : result.GetStringLoose(11);
                        var functionId = result.IsDBNull(12) ? null : result.GetStringLoose(12);
                        var paycodeId = result.IsDBNull(13) ? null : result.GetStringLoose(13);
                        var notes = result.IsDBNull(14) ? null : result.GetStringLoose(14);
                        var performanceClassId = GetSafeInt(result, 15);
                        var publisherId = GetSafeInt(result, 16);
                        var perfRtsId = GetSafeInt(result, 17);
                        var writerShare = tryGetDecimal(result, 18);
                        var percentOwn = tryGetDecimal(result, 19);
                        var percentUsPerf = tryGetDecimal(result, 20);
                        var percentIntlPerf = tryGetDecimal(result, 21);
                        var percentCollMech = tryGetDecimal(result, 22);
                        var percentPayMech = tryGetDecimal(result, 23);
                        var percentIntPty = tryGetDecimal(result, 24);
                        var isStaff = result.IsDBNull(25) ? false : result.GetStringLoose(25).Trim().Equals("true", StringComparison.OrdinalIgnoreCase);
                        var loanout = result.IsDBNull(26) ? null : result.GetStringLoose(26);

                        if (guid.HasValue)
                        {
                            var talent = new MusicTalentData
                            {
                                Guid = guid.Value,
                                Id = id,
                                LastName = lastName,
                                FirstName = firstName,
                                MiddleInitial = middleInitial,
                                Name = name,
                                PayeeTypeId = Convert.ToInt32(payeeTypeId),
                                Ein = ein,
                                Pension = pension,
                                Deceased = deceased,
                                FunctionId = Convert.ToInt32(functionId),
                                PaycodeId = Convert.ToInt32(paycodeId),
                                Notes = notes,
                                PerformanceClassId = performanceClassId,
                                PublisherId = publisherId,
                                PerfRtsId = perfRtsId,
                                WriterShare = writerShare,
                                PercentOwn = percentOwn,
                                PercentUsPerf = percentUsPerf,
                                PercentIntlPerf = percentIntlPerf,
                                PercentCollMech = percentCollMech,
                                PercentPayMech = percentPayMech,
                                PercentIntPty = percentIntPty,
                                IsStaff = isStaff,
                                LoanoutCompany = loanout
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

                            talent.PayeeType = TransformIdsToNames(talent.PayeeTypeId.ToString(), hireTypes, false);
                            talent.Paycode = TransformIdsToNames(talent.PaycodeId.ToString(), paycodes, false);
                            talent.PayMode = TransformIdsToNames(talent.PayModeId.ToString(), payModes, false);
                            talent.Function = TransformIdsToNames(talent.FunctionId.ToString(), functions, false);
                            talent.PerformanceClass = TransformIdsToNames(talent.PerformanceClassId.ToString(), performanceClasses, false);
                            talent.Publisher = TransformIdsToNames(talent.PublisherId.ToString(), publishers, false);
                            talent.PerfRts = TransformIdsToNames(talent.PerfRtsId.ToString(), perfRts, false);

                            if (!talentDict.ContainsKey(guid.Value))
                            {
                                talentDict[guid.Value] = new List<MusicTalentData>();
                            }

                            talentDict[guid.Value].Add(talent);
                        }
                    }
                }
            }

            watch.Stop();
            var ts = watch.Elapsed;
            var elapsedTime = string.Format("{0:00}:{1:00}:{2:00}.{3:00}",
                ts.Hours, ts.Minutes, ts.Seconds,
                ts.Milliseconds / 10);

            LambdaLogger.Log($"getTalent elapsedTime: {elapsedTime}");

            // Row-grain identity of everything that actually rendered. talentDict is keyed by the audio
            // collection Guid (roles.collectionId read via GetGuid); getGuidForMySql produces the same
            // byte-swapped HEX string the anchor emits via HEX(roles.collectionId). FunctionId is 0 when
            // the function field is absent, matching the anchor's IFNULL(function,'0').
            var renderedRowKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kvp in talentDict)
            {
                foreach (var t in kvp.Value)
                {
                    if (string.IsNullOrWhiteSpace(t.Id))
                        continue;

                    renderedRowKeys.Add(makeTalentRowKey(getGuidForMySql(kvp.Key), t.Id, t.FunctionId.ToString()));
                }
            }

            _lastDropCheck = runMusicTalentDropCheck(conn, transaction, contributorIds, request, renderedRowKeys);

            return talentDict;
        }

        // Independent preflight for music talent: recompute the talent ROWS the report SHOULD contain
        // from the AudioContributor anchor (contributor -> participant link), mirroring ONLY the report's
        // row-affecting conditions (scope, spine, name filter, musician/composer function filter) and none
        // of its optional attribute joins, then compare to what actually rendered. The grain is
        // (audio collection, participant, function) — see makeTalentRowKey — so a participant dropped
        // from one track/function but surviving on another is caught. Fail-safe.
        private ReconciliationStatus runMusicTalentDropCheck(
            DbConnection conn,
            DbTransaction transaction,
            string contributorIds,
            TalentReportRequest request,
            HashSet<string> renderedRowKeys)
        {
            var status = new ReconciliationStatus();

            try
            {
                if (string.IsNullOrWhiteSpace(contributorIds))
                {
                    return status; // no talent scope; leave unevaluated
                }

                var parameters = new List<MySqlParameter>();

                var nameJoins = string.Empty;
                var filterWhere = string.Empty;
                if (!string.IsNullOrEmpty(request.FirstName))
                {
                    nameJoins += " LEFT JOIN Fields fFirstName ON fParticipantId.DataObjectid = fFirstName.DataObjectid AND fFirstName.FieldTypeid = UNHEX('<%Participant.FirstName.MySql%>')";
                    filterWhere += " AND fFirstName.`value` LIKE @firstName";
                    parameters.Add(new MySqlParameter("@firstName", MySqlDbType.String) { Value = $"%{request.FirstName}%" });
                }
                if (!string.IsNullOrEmpty(request.LastName))
                {
                    nameJoins += " LEFT JOIN Fields fLastName ON fParticipantId.DataObjectid = fLastName.DataObjectid AND fLastName.FieldTypeid = UNHEX('<%Participant.LastName.MySql%>')";
                    filterWhere += " AND fLastName.`value` LIKE @lastName";
                    parameters.Add(new MySqlParameter("@lastName", MySqlDbType.String) { Value = $"%{request.LastName}%" });
                }

                // fFunction is always joined now: the report's optional function filter needs it, and it
                // also supplies the function component of the row key. LEFT JOIN so it can never drop a row.
                var functionJoin = " LEFT JOIN Fields fFunction ON roles.id = fFunction.DataObjectid AND fFunction.FieldTypeid = UNHEX('<%AudioContributor.Function.MySql%>')";
                if (request.TalentFilter == MusicTalentFilter.Musicians)
                {
                    filterWhere += " AND fFunction.`value` NOT IN (16, 17)";
                }
                else if (request.TalentFilter == MusicTalentFilter.ComposersAndLyricists)
                {
                    filterWhere += " AND fFunction.`value` IN (16, 17)";
                }

                // contributorIds is a DB-sourced UNHEX(...) list (same value the report embeds) — safe to inline.
                // HEX(roles.collectionId) matches getGuidForMySql on the rendered side; IFNULL('0') matches
                // MusicTalentData.FunctionId's sentinel (Convert.ToInt32(null) == 0) for a missing function.
                var query = TableFields.Format($@"
                    SELECT DISTINCT HEX(roles.collectionId), fParticipantId.`value`, IFNULL(fFunction.`value`, '0')
                    FROM DataObjects roles
                    INNER JOIN Fields fContributorParticipant ON roles.id = fContributorParticipant.DataObjectid AND fContributorParticipant.FieldTypeid = UNHEX('<%AudioContributor.Contributor.MySql%>')
                    INNER JOIN Fields fParticipantId ON fContributorParticipant.`value` = fParticipantId.DotNetDataObjectid AND fParticipantId.FieldTypeid = UNHEX('<%Participant.Id.MySql%>')
                    {nameJoins}
                    {functionJoin}
                    WHERE roles.`status` = 1
                        AND roles.templateId = UNHEX('<%AudioContributor.DataObjectType.MySql%>')
                        AND roles.collectionId IN ({contributorIds}) {filterWhere};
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
                                var functionToken = reader.IsDBNull(2) ? "0" : reader.GetStringLoose(2);
                                expected.Add(makeTalentRowKey(reader.GetStringLoose(0), reader.GetStringLoose(1), functionToken));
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
                LambdaLogger.Log("runMusicTalentDropCheck failed (report still generated): " + ex);
                status.Evaluated = false;
                status.Summary = "Data-integrity check could not be evaluated for this report.";
            }

            return status;
        }

        private decimal? tryGetDecimal(DbDataReader reader, int index)
        {
            if (reader.IsDBNull(index))
                return null;

            var stringValue = reader.GetValue(index)?.ToString()?.Trim();
            if (decimal.TryParse(stringValue, out var result))
                return result;

            return null; // or 0 if you'd rather default to zero
        }

        private List<string> parseMusicIds(string input)
        {
            var musicIds = new List<string>();

            try
            {
                musicIds = parseIds(
                    input,
                    parseMusicId,
                    (left, right) => left <= right,
                    generateMusicIdRange
                );
            }
            catch (Exception ex)
            {
                throw new Exception("Unable to parse Music Ids");
            }

            return musicIds;
        }

        private int parseMusicId(string musicId)
        {
            return Convert.ToInt32(musicId);
        }

        private List<string> generateMusicIdRange(int left, int right)
        {
            var range = new List<string>();

            for (int id = left; id <= right; id++)
            {
                range.Add(id.ToString());
            }

            return range;
        }
    }
}
