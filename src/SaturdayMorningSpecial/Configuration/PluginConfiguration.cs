using System;
using MediaBrowser.Model.Plugins;

namespace SaturdayMorningSpecial.Configuration
{
    /// <summary>
    /// A single programming block definition (e.g. "Saturday Morning", "After School Classics").
    /// </summary>
    public class BlockConfig
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        public string Name { get; set; } = "Saturday Morning";

        public bool Enabled { get; set; } = true;

        /// <summary>Comma-separated Emby collection names containing animated series.</summary>
        public string CartoonCollections { get; set; } = "Saturday Morning Cartoons";

        /// <summary>Comma-separated Emby collection names containing youth live-action series.</summary>
        public string LiveActionCollections { get; set; } = "Saturday Morning Live Action";

        /// <summary>Include one live-action episode per block.</summary>
        public bool IncludeLiveAction { get; set; } = true;

        /// <summary>Total lineup duration budget, in minutes.</summary>
        public int TargetDurationMinutes { get; set; } = 180;

        /// <summary>Minimum episode runtime, in minutes.</summary>
        public int MinEpisodeMinutes { get; set; } = 10;

        /// <summary>Maximum episode runtime, in minutes.</summary>
        public int MaxEpisodeMinutes { get; set; } = 55;

        /// <summary>Only include content from this production year onward. 0 = no limit.</summary>
        public int MinYear { get; set; }

        /// <summary>Only include content up to this production year. 0 = no limit.</summary>
        public int MaxYear { get; set; }

        /// <summary>Comma-separated series names to exclude from this block.</summary>
        public string ExcludedSeries { get; set; } = "";

        /// <summary>Prefer episodes no user has watched yet.</summary>
        public bool PreferUnwatched { get; set; } = true;

        /// <summary>Shuffle the lineup order (after the opening cartoons / live-action slot placement).</summary>
        public bool ShuffleOrder { get; set; } = true;
    }

    public class PluginConfiguration : BasePluginConfiguration
    {
        public BlockConfig[] Blocks { get; set; }

        public PluginConfiguration()
        {
            Blocks = new[] { new BlockConfig() };
        }
    }
}
