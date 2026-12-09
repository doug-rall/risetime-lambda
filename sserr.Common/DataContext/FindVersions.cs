using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;

namespace sserr.Common
{
    public partial class DataContext
    {
        private const int versionLockedStatus = 2;

        public IEnumerable<IEnumerable<string>> FindVersions(string likeVersionSamIdField, string likeEpisodeTitleField, string likeEpisodeNumberField, string series = null, Nullable<int> season = null)
        {
            var list = new List<List<string>>();

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    if (!string.IsNullOrWhiteSpace(likeVersionSamIdField))
                    {
                        var likeVersionSamIdParam = new MySqlParameter("@versionSamId", MySqlDbType.String);
                        likeVersionSamIdParam.Value = likeVersionSamIdField;
                        cmd.Parameters.Add(likeVersionSamIdParam);
                    }

                    if (!string.IsNullOrWhiteSpace(likeEpisodeTitleField))
                    {
                        var likeEpisodeTitleParam = new MySqlParameter("@episodeTitle", MySqlDbType.String);
                        likeEpisodeTitleParam.Value = likeEpisodeTitleField;
                        cmd.Parameters.Add(likeEpisodeTitleParam);
                    }

                    if (!string.IsNullOrWhiteSpace(likeEpisodeNumberField))
                    {
                        var episodeNumberParam = new MySqlParameter("@episodeNumber", MySqlDbType.String);
                        episodeNumberParam.Value = likeEpisodeNumberField;
                        cmd.Parameters.Add(episodeNumberParam);
                    }

                    if (!string.IsNullOrWhiteSpace(series))
                    {
                        var seriesParam = new MySqlParameter("@series", MySqlDbType.String);
                        seriesParam.Value = series;
                        cmd.Parameters.Add(seriesParam);
                    }

                    if (season.HasValue)
                    {
                        var seasonParam = new MySqlParameter("@season", MySqlDbType.String);
                        seasonParam.Value = season.ToString();
                        cmd.Parameters.Add(seasonParam);
                    }

                    cmd.CommandText = TableFields.Format(string.Format(@"


										SELECT `version`.`VersionSamId`,
											   `version`.`VersionGuid`,
											   `fCollectionTitle`.`value` AS `CollectionTitle`,
											   `fEpisodeNumber`.`value` AS `EpisodeNumber`,
											   `fSeriesName`.`value` AS `Series`,
											   `version`.`VersionStatus`,
											   `version`.`VersionPlatform`
										FROM (
											SELECT `fVersionSamId`.`value` AS `VersionSamId`,
												   `fCollectionGuid`.`value` AS `CollectionGuid`, 
												   `fVersionSamId`.`DataObjectid` AS `VersionGuid`,
												   `fVersionStatus`.`value` AS `VersionStatus`,
												   `kvp`.`value` AS `VersionPlatform`
											FROM Fields `fVersionSamId`
											LEFT OUTER JOIN Fields `fCollectionGuid` 
												ON `fVersionSamId`.`DataObjectid` = `fCollectionGuid`.`DataObjectid` 
												AND `fCollectionGuid`.`FieldTypeid` = UNHEX('<%Version.CollectionID.MySql%>')
											LEFT OUTER JOIN Fields `fVersionStatus` 
												ON `fVersionSamId`.`DataObjectid` = `fVersionStatus`.`DataObjectid` 
												AND `fVersionStatus`.`FieldTypeid` = UNHEX('<%Version.VersionStatus.MySql%>')
											LEFT OUTER JOIN Fields `fVersionPlatform` 
												ON `fVersionSamId`.`DataObjectid` = `fVersionPlatform`.`DataObjectid` 
												AND `fVersionPlatform`.`FieldTypeid` = UNHEX('<%Version.Platform.MySql%>')
											LEFT OUTER JOIN KeyValuePair `kvp` 
												ON `kvp`.`key` = `fVersionPlatform`.`value`
												AND `kvp`.`setId` = UNHEX('46AAA7D49F21F8498BD6A0D09A0A90F4')
											WHERE `fVersionSamId`.`FieldTypeid` = UNHEX('<%Version.SAMID.MySql%>')
											{0}
										) `version`
										INNER JOIN Fields `fCollectionTitle`
											ON `fCollectionTitle`.`DataObjectid` = UNHEX(CONCAT(
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 7, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 5, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 3, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 1, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 11, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 9, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 15, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 13, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 17, 17)
											))
											AND `fCollectionTitle`.`FieldTypeid` = UNHEX('<%Episode.Title.MySql%>')
										INNER JOIN Fields `fEpisodeNumber`
											ON `fEpisodeNumber`.`DataObjectid` = UNHEX(CONCAT(
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 7, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 5, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 3, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 1, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 11, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 9, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 15, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 13, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 17, 17)
											))
											AND `fEpisodeNumber`.`FieldTypeid` = UNHEX('<%Episode.ShowNumber.MySql%>')
										INNER JOIN Fields `fSeries`
											ON `fSeries`.`DataObjectid` = UNHEX(CONCAT(
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 7, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 5, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 3, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 1, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 11, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 9, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 15, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 13, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 17, 17)
											))
											AND `fSeries`.`FieldTypeid` = UNHEX('<%Episode.Series.MySql%>')
										INNER JOIN Fields `fSeriesName`
											ON `fSeriesName`.`DataObjectid` = UNHEX(CONCAT(
												SUBSTRING(UPPER(REPLACE(`fSeries`.`value`, '-', '')), 7, 2),
												SUBSTRING(UPPER(REPLACE(`fSeries`.`value`, '-', '')), 5, 2),
												SUBSTRING(UPPER(REPLACE(`fSeries`.`value`, '-', '')), 3, 2),
												SUBSTRING(UPPER(REPLACE(`fSeries`.`value`, '-', '')), 1, 2),
												SUBSTRING(UPPER(REPLACE(`fSeries`.`value`, '-', '')), 11, 2),
												SUBSTRING(UPPER(REPLACE(`fSeries`.`value`, '-', '')), 9, 2),
												SUBSTRING(UPPER(REPLACE(`fSeries`.`value`, '-', '')), 15, 2),
												SUBSTRING(UPPER(REPLACE(`fSeries`.`value`, '-', '')), 13, 2),
												SUBSTRING(UPPER(REPLACE(`fSeries`.`value`, '-', '')), 17, 17)
											))
											AND `fSeriesName`.`FieldTypeid` = UNHEX('<%Series.Name.MySql%>')
										INNER JOIN Fields `fSeason`
											ON `fSeason`.`DataObjectid` = UNHEX(CONCAT(
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 7, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 5, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 3, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 1, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 11, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 9, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 15, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 13, 2),
												SUBSTRING(UPPER(REPLACE(`version`.`CollectionGuid`, '-', '')), 17, 17)
											))
											AND `fSeason`.`FieldTypeid` = UNHEX('<%Episode.Season.MySql%>')
                                        WHERE TRUE
										{1}
										{2} 
										{3}
									    {4}
										;   

                    ",
                    !string.IsNullOrWhiteSpace(likeVersionSamIdField) ? "AND `fVersionSamId`.`value` LIKE CONCAT('%', @versionSamId, '%')" : string.Empty,
                    !string.IsNullOrWhiteSpace(likeEpisodeTitleField) ? "AND `fCollectionTitle`.`value` LIKE CONCAT('%', @episodeTitle, '%')" : string.Empty,
                    !string.IsNullOrWhiteSpace(likeEpisodeNumberField) ? "AND `fEpisodeNumber`.`value` LIKE CONCAT('%', @episodeNumber, '%')" : string.Empty,
                    !string.IsNullOrWhiteSpace(series) ? "AND `fSeries`.`value` = @series" : string.Empty,
                    season.HasValue ? "AND `fSeason`.`value` = @season" : string.Empty));

                    using (var result = cmd.ExecuteReader())
                    {
                        while (result.Read())
                        {
                            var versionSamId = result.IsDBNull(0) ? null : result.GetStringLoose(0);
                            var versionGuid = new Guid((byte[])result.GetValue(1));
                            var collectionTitle = result.IsDBNull(2) ? null : result.GetStringLoose(2);
                            var collectionNumber = result.IsDBNull(3) ? null : result.GetStringLoose(3);
                            var seriesName = result.IsDBNull(4) ? null : result.GetStringLoose(4);
                            var platform = result.IsDBNull(6) ? null : result.GetStringLoose(6);

                            var versionStatus = -1;

                            if (!result.IsDBNull(5) && int.TryParse(result.GetStringLoose(5), out int status))
                            {
                                versionStatus = status;
                            }

                            list.Add(new List<string>() {
                                    versionSamId,
                                    versionGuid.ToString(),
                                    collectionTitle,
                                    collectionNumber,
                                    seriesName,
                                    "false", // I don't think we care about adding locked versions to asset packages
									//(versionStatus == versionLockedStatus).ToString().ToLower(),
									platform
                                });
                        }
                    }
                }
            }

            return list;
        }
    }
}
