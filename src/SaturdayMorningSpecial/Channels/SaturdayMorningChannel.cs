using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Controller.Channels;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Channels;
using MediaBrowser.Model.Drawing;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Logging;
using MediaBrowser.Model.Serialization;
using SaturdayMorningSpecial.Blocks;
using SaturdayMorningSpecial.Configuration;

namespace SaturdayMorningSpecial.Channels
{
    /// <summary>
    /// The "Saturday Morning Special" channel. Shows the current programming block
    /// lineups, playing episodes straight from the local library.
    /// </summary>
    public class SaturdayMorningChannel : IChannel, IRequiresMediaInfoCallback, IHasChangeEvent
    {
        private const string FolderPrefix = "block|";

        private static readonly object BuildLock = new object();

        private readonly ILibraryManager _libraryManager;
        private readonly IUserManager _userManager;
        private readonly IUserDataManager _userDataManager;
        private readonly ILogger _logger;
        private readonly BlockStateStore _stateStore;
        private readonly BlockBuilder _builder;

        public SaturdayMorningChannel(
            ILibraryManager libraryManager,
            IUserManager userManager,
            IUserDataManager userDataManager,
            IJsonSerializer jsonSerializer,
            ILogManager logManager)
        {
            _libraryManager = libraryManager;
            _userManager = userManager;
            _userDataManager = userDataManager;
            _logger = logManager.GetLogger(Plugin.Instance.Name);
            _stateStore = new BlockStateStore(jsonSerializer, _logger);
            _builder = new BlockBuilder(libraryManager, userManager, userDataManager, _logger);

            RefreshNotifier.LineupsChanged += (sender, args) => ContentChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Raised when lineups are rebuilt, so the server refreshes cached channel content.</summary>
        public event EventHandler ContentChanged;

        public string Name => "Saturday Morning Special";

        public string Description => "Nostalgic Saturday-morning style programming blocks built from your library.";

        public ChannelParentalRating ParentalRating => ChannelParentalRating.GeneralAudience;

        public Task<ChannelItemResult> GetChannelItems(InternalChannelItemQuery query, CancellationToken cancellationToken)
        {
            var blocks = (Plugin.Instance.Configuration.Blocks ?? Array.Empty<BlockConfig>())
                .Where(b => b.Enabled)
                .ToList();

            List<ChannelItemInfo> items;

            if (!string.IsNullOrEmpty(query.FolderId) && query.FolderId.StartsWith(FolderPrefix, StringComparison.Ordinal))
            {
                var blockId = query.FolderId.Substring(FolderPrefix.Length);
                var block = blocks.FirstOrDefault(b => string.Equals(b.Id, blockId, StringComparison.OrdinalIgnoreCase));
                items = block == null ? new List<ChannelItemInfo>() : GetLineupItems(block);
            }
            else if (blocks.Count == 1)
            {
                // A single block plays as the channel's root lineup.
                items = GetLineupItems(blocks[0]);
            }
            else
            {
                items = blocks.Select(CreateFolderItem).ToList();
            }

            return Task.FromResult(new ChannelItemResult
            {
                Items = items,
                TotalRecordCount = items.Count
            });
        }

        private ChannelItemInfo CreateFolderItem(BlockConfig block)
        {
            return new ChannelItemInfo
            {
                Id = FolderPrefix + block.Id,
                Name = block.Name,
                Type = ChannelItemType.Folder,
                FolderType = ChannelFolderType.Container
            };
        }

        private List<ChannelItemInfo> GetLineupItems(BlockConfig block)
        {
            var state = EnsureState(block);
            var items = new List<ChannelItemInfo>();

            foreach (var entry in state.Lineup.OrderBy(e => e.Order))
            {
                if (!(_libraryManager.GetItemById(entry.ItemId) is Episode episode))
                {
                    continue;
                }

                var imagePath = episode.HasImage(ImageType.Primary, 0)
                    ? episode.GetImagePath(ImageType.Primary, 0)
                    : episode.Series != null && episode.Series.HasImage(ImageType.Primary, 0)
                        ? episode.Series.GetImagePath(ImageType.Primary, 0)
                        : null;

                items.Add(new ChannelItemInfo
                {
                    Id = episode.InternalId.ToString(),
                    Name = episode.Name,
                    SeriesName = episode.SeriesName,
                    OriginalTitle = episode.SeriesName,
                    Type = ChannelItemType.Media,
                    ContentType = ChannelMediaContentType.Episode,
                    MediaType = ChannelMediaType.Video,
                    RunTimeTicks = episode.RunTimeTicks,
                    Overview = episode.Overview,
                    OfficialRating = episode.OfficialRating,
                    ProductionYear = episode.ProductionYear,
                    PremiereDate = episode.PremiereDate,
                    IndexNumber = episode.IndexNumber,
                    ParentIndexNumber = episode.ParentIndexNumber,
                    ImageUrl = imagePath,
                    DateModified = state.GeneratedAtUtc
                });
            }

            return items;
        }

        /// <summary>
        /// Loads the block's saved lineup, building one on the spot the first time
        /// the channel is browsed (before the scheduled task has ever run).
        /// </summary>
        private BlockState EnsureState(BlockConfig block)
        {
            var state = _stateStore.Load(block.Id);
            if (state != null)
            {
                return state;
            }

            lock (BuildLock)
            {
                state = _stateStore.Load(block.Id);
                if (state != null)
                {
                    return state;
                }

                _logger.Info("SaturdayMorningSpecial: no saved lineup for block '{0}', building now.", block.Name);
                state = _builder.Build(block, null);
                _stateStore.Save(state);
                return state;
            }
        }

        public Task<IEnumerable<MediaSourceInfo>> GetChannelItemMediaInfo(string id, CancellationToken cancellationToken)
        {
            var item = _libraryManager.GetItemById(long.Parse(id));
            if (item == null)
            {
                return Task.FromResult(Enumerable.Empty<MediaSourceInfo>());
            }

            var sources = item.GetMediaSources(false, false, _libraryManager.GetLibraryOptions(item));
            return Task.FromResult<IEnumerable<MediaSourceInfo>>(sources);
        }

        public Task<DynamicImageResponse> GetChannelImage(ImageType type, CancellationToken cancellationToken)
        {
            var pluginType = Plugin.Instance.GetType();
            var stream = pluginType.Assembly.GetManifestResourceStream(pluginType.Namespace + ".Images.thumb.png");

            return Task.FromResult(new DynamicImageResponse
            {
                Stream = stream,
                Format = ImageFormat.Png
            });
        }

        public IEnumerable<ImageType> GetSupportedChannelImages()
        {
            return new[] { ImageType.Primary, ImageType.Thumb };
        }

    }
}
