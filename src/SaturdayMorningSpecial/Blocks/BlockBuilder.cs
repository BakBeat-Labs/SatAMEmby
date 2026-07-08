using System;
using System.Collections.Generic;
using System.Linq;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Logging;
using MediaBrowser.Model.Querying;
using SaturdayMorningSpecial.Configuration;

namespace SaturdayMorningSpecial.Blocks
{
    /// <summary>
    /// Builds a programming block lineup from the library:
    /// continues multi-part arcs, picks one live-action episode, then fills
    /// the remaining time with randomized cartoons (one episode per series).
    /// </summary>
    public class BlockBuilder
    {
        private const int RecentHistoryLimit = 200;

        private readonly ILibraryManager _libraryManager;
        private readonly IUserManager _userManager;
        private readonly IUserDataManager _userDataManager;
        private readonly ILogger _logger;
        private readonly Random _random = new Random();
        private User[] _users;

        public BlockBuilder(ILibraryManager libraryManager, IUserManager userManager, IUserDataManager userDataManager, ILogger logger)
        {
            _libraryManager = libraryManager;
            _userManager = userManager;
            _userDataManager = userDataManager;
            _logger = logger;
        }

        public BlockState Build(BlockConfig config, BlockState previous)
        {
            _users = _userManager.GetUserList(new UserQuery());

            var state = new BlockState
            {
                BlockId = config.Id,
                GeneratedAtUtc = DateTime.UtcNow,
                RecentEpisodeIds = previous?.RecentEpisodeIds != null
                    ? new List<long>(previous.RecentEpisodeIds)
                    : new List<long>()
            };

            var excludedSeries = SplitCsv(config.ExcludedSeries);
            var cartoonSeries = GetSeries(config.CartoonCollections, excludedSeries);
            var liveActionSeries = config.IncludeLiveAction
                ? GetSeries(config.LiveActionCollections, excludedSeries)
                : new List<Series>();

            if (cartoonSeries.Count == 0 && liveActionSeries.Count == 0)
            {
                _logger.Warn("SaturdayMorningSpecial: block '{0}' found no series. Check that the collections exist and contain TV series.", config.Name);
                return state;
            }

            var remainingMinutes = (double)config.TargetDurationMinutes;
            var usedSeries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var recent = new HashSet<long>(state.RecentEpisodeIds);
            var cartoonPicks = new List<Episode>();
            Episode liveActionPick = null;

            // 1. Continue multi-part arcs from the previous lineup. If the scheduled
            //    part was watched, line up the next part; otherwise repeat it.
            var continuityPicks = new List<Episode>();
            foreach (var arc in previous?.Arcs ?? Enumerable.Empty<ArcState>())
            {
                var episode = ResolveArcEpisode(arc, config, out var newArcState);
                if (episode == null)
                {
                    continue;
                }

                var minutes = GetRuntimeMinutes(episode);
                if (minutes > remainingMinutes)
                {
                    // Doesn't fit this time; keep the arc pending for a future block.
                    state.Arcs.Add(arc);
                    continue;
                }

                continuityPicks.Add(episode);
                usedSeries.Add(episode.SeriesName ?? string.Empty);
                remainingMinutes -= minutes;

                if (newArcState != null)
                {
                    state.Arcs.Add(newArcState);
                }

                _logger.Info("SaturdayMorningSpecial: continuing arc '{0}' with '{1}' ({2})", arc.ArcTitle, episode.Name, episode.SeriesName);
            }

            // 2. One live-action episode per block.
            if (config.IncludeLiveAction)
            {
                foreach (var series in Shuffle(liveActionSeries))
                {
                    if (usedSeries.Contains(series.Name ?? string.Empty))
                    {
                        continue;
                    }

                    var episode = PickEpisode(series, config, recent, remainingMinutes, previous);
                    if (episode == null)
                    {
                        continue;
                    }

                    liveActionPick = episode;
                    usedSeries.Add(series.Name ?? string.Empty);
                    remainingMinutes -= GetRuntimeMinutes(episode);
                    RecordArcIfMultipart(episode, series, state);
                    break;
                }
            }

            // 3. Fill the rest with cartoons, one episode per series.
            foreach (var series in Shuffle(cartoonSeries))
            {
                if (remainingMinutes < config.MinEpisodeMinutes)
                {
                    break;
                }

                if (usedSeries.Contains(series.Name ?? string.Empty))
                {
                    continue;
                }

                var episode = PickEpisode(series, config, recent, remainingMinutes, previous);
                if (episode == null)
                {
                    continue;
                }

                cartoonPicks.Add(episode);
                usedSeries.Add(series.Name ?? string.Empty);
                remainingMinutes -= GetRuntimeMinutes(episode);
                RecordArcIfMultipart(episode, series, state);
            }

            // 4. Assemble: continuity + cartoons open the block, the live-action pick
            //    airs after the first two cartoons (classic block pacing).
            var cartoons = continuityPicks.Concat(cartoonPicks).ToList();
            if (config.ShuffleOrder)
            {
                cartoons = Shuffle(cartoons).ToList();
            }

            var lineup = new List<Episode>();
            lineup.AddRange(cartoons.Take(2));
            if (liveActionPick != null)
            {
                lineup.Add(liveActionPick);
            }
            lineup.AddRange(cartoons.Skip(2));

            for (var i = 0; i < lineup.Count; i++)
            {
                var episode = lineup[i];
                state.Lineup.Add(new LineupEntry
                {
                    ItemId = episode.InternalId,
                    Order = i,
                    SeriesName = episode.SeriesName,
                    Title = episode.Name,
                    IsLiveAction = ReferenceEquals(episode, liveActionPick)
                });

                state.RecentEpisodeIds.Remove(episode.InternalId);
                state.RecentEpisodeIds.Add(episode.InternalId);
            }

            if (state.RecentEpisodeIds.Count > RecentHistoryLimit)
            {
                state.RecentEpisodeIds.RemoveRange(0, state.RecentEpisodeIds.Count - RecentHistoryLimit);
            }

            _logger.Info("SaturdayMorningSpecial: built block '{0}' with {1} episodes, {2:F0} of {3} minutes filled.",
                config.Name, state.Lineup.Count, config.TargetDurationMinutes - remainingMinutes, config.TargetDurationMinutes);

            return state;
        }

        /// <summary>
        /// Works out which episode an in-progress arc should schedule next.
        /// Returns null (and no new arc state) when the arc should be dropped.
        /// </summary>
        private Episode ResolveArcEpisode(ArcState arc, BlockConfig config, out ArcState newArcState)
        {
            newArcState = null;

            var scheduled = _libraryManager.GetItemById(arc.EpisodeId) as Episode;
            if (scheduled == null)
            {
                return null;
            }

            if (!IsPlayedByAnyUser(scheduled))
            {
                // Not watched yet - keep the same part in the lineup.
                newArcState = arc;
                return scheduled;
            }

            // Scheduled part was watched: find the next part in the same series.
            var nextPart = arc.ScheduledPart + 1;
            if (arc.TotalParts > 0 && nextPart > arc.TotalParts)
            {
                return null;
            }

            var series = scheduled.Series;
            if (series == null)
            {
                return null;
            }

            var next = GetEpisodes(series)
                .FirstOrDefault(e =>
                    MultipartParser.TryParse(e.Name, out var baseTitle, out var part)
                    && part == nextPart
                    && string.Equals(baseTitle, arc.ArcTitle, StringComparison.OrdinalIgnoreCase));

            if (next == null)
            {
                return null;
            }

            if (nextPart < arc.TotalParts)
            {
                newArcState = new ArcState
                {
                    SeriesName = arc.SeriesName,
                    ArcTitle = arc.ArcTitle,
                    ScheduledPart = nextPart,
                    TotalParts = arc.TotalParts,
                    EpisodeId = next.InternalId
                };
            }

            return next;
        }

        /// <summary>
        /// Picks a random valid episode from a series: within runtime/year limits,
        /// never starting mid-arc, avoiding recent repeats and (optionally) watched episodes.
        /// </summary>
        private Episode PickEpisode(Series series, BlockConfig config, HashSet<long> recent, double remainingMinutes, BlockState previous)
        {
            var candidates = GetEpisodes(series)
                .Where(e =>
                {
                    var minutes = GetRuntimeMinutes(e);
                    if (minutes < config.MinEpisodeMinutes || minutes > config.MaxEpisodeMinutes || minutes > remainingMinutes)
                    {
                        return false;
                    }

                    var year = e.ProductionYear ?? series.ProductionYear;
                    if (config.MinYear > 0 && year.HasValue && year.Value < config.MinYear)
                    {
                        return false;
                    }
                    if (config.MaxYear > 0 && year.HasValue && year.Value > config.MaxYear)
                    {
                        return false;
                    }

                    // Never start an arc in the middle; parts 2+ only ever come from continuity.
                    if (MultipartParser.TryParse(e.Name, out _, out var part) && part > 1)
                    {
                        return false;
                    }

                    return true;
                })
                .ToList();

            if (candidates.Count == 0)
            {
                return null;
            }

            // Preference tiers: unwatched & not recently shown, then not recently shown,
            // then unwatched, then anything valid.
            var tiers = new[]
            {
                candidates.Where(e => !recent.Contains(e.InternalId) && (!config.PreferUnwatched || !IsPlayedByAnyUser(e))).ToList(),
                candidates.Where(e => !recent.Contains(e.InternalId)).ToList(),
                config.PreferUnwatched ? candidates.Where(e => !IsPlayedByAnyUser(e)).ToList() : new List<Episode>(),
                candidates
            };

            var pool = tiers.First(t => t.Count > 0);
            return pool[_random.Next(pool.Count)];
        }

        /// <summary>
        /// When a part-1 episode of a multi-part arc is scheduled, start tracking the arc
        /// so the next refresh can continue it.
        /// </summary>
        private void RecordArcIfMultipart(Episode episode, Series series, BlockState state)
        {
            if (!MultipartParser.TryParse(episode.Name, out var baseTitle, out var part))
            {
                return;
            }

            var totalParts = GetEpisodes(series)
                .Select(e => MultipartParser.TryParse(e.Name, out var b, out var p)
                    && string.Equals(b, baseTitle, StringComparison.OrdinalIgnoreCase) ? p : 0)
                .DefaultIfEmpty(0)
                .Max();

            if (totalParts <= part)
            {
                return;
            }

            state.Arcs.Add(new ArcState
            {
                SeriesName = series.Name,
                ArcTitle = baseTitle,
                ScheduledPart = part,
                TotalParts = totalParts,
                EpisodeId = episode.InternalId
            });

            _logger.Info("SaturdayMorningSpecial: tracking arc '{0}' ({1}), part {2} of {3}.", baseTitle, series.Name, part, totalParts);
        }

        private List<Series> GetSeries(string collectionsCsv, List<string> excludedSeries)
        {
            var collectionIds = new List<long>();

            foreach (var name in SplitCsv(collectionsCsv))
            {
                var matches = _libraryManager.GetItemList(new InternalItemsQuery
                {
                    IncludeItemTypes = new[] { "BoxSet" },
                    Name = name,
                    Recursive = true
                });

                if (matches.Length == 0)
                {
                    _logger.Warn("SaturdayMorningSpecial: collection '{0}' was not found.", name);
                }

                collectionIds.AddRange(matches.Select(m => m.InternalId));
            }

            if (collectionIds.Count == 0)
            {
                return new List<Series>();
            }

            return _libraryManager.GetItemList(new InternalItemsQuery
                {
                    IncludeItemTypes = new[] { "Series" },
                    CollectionIds = collectionIds.ToArray(),
                    Recursive = true
                })
                .OfType<Series>()
                .Where(s => !excludedSeries.Contains(s.Name ?? string.Empty, StringComparer.OrdinalIgnoreCase))
                .ToList();
        }

        private List<Episode> GetEpisodes(Series series)
        {
            return _libraryManager.GetItemList(new InternalItemsQuery
                {
                    IncludeItemTypes = new[] { "Episode" },
                    AncestorIds = new[] { series.InternalId },
                    IsVirtualItem = false,
                    Recursive = true
                })
                .OfType<Episode>()
                .ToList();
        }

        private bool IsPlayedByAnyUser(BaseItem item)
        {
            foreach (var user in _users ?? Array.Empty<User>())
            {
                var data = _userDataManager.GetUserData(user, item);
                if (data != null && data.Played)
                {
                    return true;
                }
            }

            return false;
        }

        private static double GetRuntimeMinutes(BaseItem item)
        {
            return item.RunTimeTicks.HasValue
                ? item.RunTimeTicks.Value / (double)TimeSpan.TicksPerMinute
                : 0;
        }

        private IEnumerable<T> Shuffle<T>(IEnumerable<T> source)
        {
            var list = source.ToList();
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = _random.Next(i + 1);
                var tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }

            return list;
        }

        private static List<string> SplitCsv(string csv)
        {
            return (csv ?? string.Empty)
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .ToList();
        }
    }
}
