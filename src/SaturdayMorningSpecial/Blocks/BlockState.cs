using System;
using System.Collections.Generic;

namespace SaturdayMorningSpecial.Blocks
{
    /// <summary>
    /// Persisted state for one programming block: the current lineup,
    /// multi-part arc continuity, and recently-shown episodes.
    /// </summary>
    public class BlockState
    {
        public string BlockId { get; set; }

        public DateTime GeneratedAtUtc { get; set; }

        public List<LineupEntry> Lineup { get; set; } = new List<LineupEntry>();

        public List<ArcState> Arcs { get; set; } = new List<ArcState>();

        /// <summary>Episode ids shown in recent lineups, newest last. Used to avoid quick repeats.</summary>
        public List<long> RecentEpisodeIds { get; set; } = new List<long>();
    }

    public class LineupEntry
    {
        public long ItemId { get; set; }

        public int Order { get; set; }

        public string SeriesName { get; set; }

        public string Title { get; set; }

        public bool IsLiveAction { get; set; }
    }

    /// <summary>
    /// Tracks a multi-part episode arc in progress. When the scheduled part has been
    /// watched, the next refresh lines up the following part; otherwise the same part
    /// is scheduled again.
    /// </summary>
    public class ArcState
    {
        public string SeriesName { get; set; }

        public string ArcTitle { get; set; }

        public int ScheduledPart { get; set; }

        public int TotalParts { get; set; }

        public long EpisodeId { get; set; }
    }
}
