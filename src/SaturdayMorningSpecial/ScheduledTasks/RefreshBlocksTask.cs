using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Logging;
using MediaBrowser.Model.Serialization;
using MediaBrowser.Model.Tasks;
using SaturdayMorningSpecial.Blocks;
using SaturdayMorningSpecial.Configuration;

namespace SaturdayMorningSpecial.ScheduledTasks
{
    /// <summary>
    /// Rebuilds every enabled programming block. Runs Saturday at 5 AM by default
    /// (edit the triggers in Dashboard > Scheduled Tasks, or run it manually to
    /// reshuffle the lineups right away).
    /// </summary>
    public class RefreshBlocksTask : IScheduledTask
    {
        private readonly ILibraryManager _libraryManager;
        private readonly IUserManager _userManager;
        private readonly IUserDataManager _userDataManager;
        private readonly IJsonSerializer _jsonSerializer;
        private readonly ILogger _logger;

        public RefreshBlocksTask(
            ILibraryManager libraryManager,
            IUserManager userManager,
            IUserDataManager userDataManager,
            IJsonSerializer jsonSerializer,
            ILogManager logManager)
        {
            _libraryManager = libraryManager;
            _userManager = userManager;
            _userDataManager = userDataManager;
            _jsonSerializer = jsonSerializer;
            _logger = logManager.GetLogger("Saturday Morning Special");
        }

        public string Name => "Refresh programming blocks";

        public string Key => "SaturdayMorningSpecialRefresh";

        public string Description => "Rebuilds the Saturday Morning Special lineups: continues multi-part arcs and reshuffles the schedule.";

        public string Category => "Saturday Morning Special";

        public Task Execute(CancellationToken cancellationToken, IProgress<double> progress)
        {
            var stateStore = new BlockStateStore(_jsonSerializer, _logger);
            var builder = new BlockBuilder(_libraryManager, _userManager, _userDataManager, _logger);

            var blocks = (Plugin.Instance.Configuration.Blocks ?? Array.Empty<BlockConfig>())
                .Where(b => b.Enabled)
                .ToList();

            for (var i = 0; i < blocks.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var block = blocks[i];
                var previous = stateStore.Load(block.Id);
                var state = builder.Build(block, previous);
                stateStore.Save(state);

                progress.Report((i + 1) * 100.0 / blocks.Count);
            }

            RefreshNotifier.NotifyLineupsChanged();

            progress.Report(100);
            return Task.CompletedTask;
        }

        public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
        {
            return new[]
            {
                new TaskTriggerInfo
                {
                    Type = TaskTriggerInfo.TriggerWeekly,
                    DayOfWeek = DayOfWeek.Saturday,
                    TimeOfDayTicks = TimeSpan.FromHours(5).Ticks
                }
            };
        }
    }
}
