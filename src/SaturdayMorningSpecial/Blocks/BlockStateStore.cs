using System;
using System.IO;
using MediaBrowser.Model.Logging;
using MediaBrowser.Model.Serialization;

namespace SaturdayMorningSpecial.Blocks
{
    /// <summary>
    /// Persists per-block state as JSON files in the plugin's data folder.
    /// </summary>
    public class BlockStateStore
    {
        private readonly IJsonSerializer _json;
        private readonly ILogger _logger;

        public BlockStateStore(IJsonSerializer json, ILogger logger)
        {
            _json = json;
            _logger = logger;
        }

        private static string GetPath(string blockId)
        {
            return Path.Combine(Plugin.Instance.DataFolderPath, "block-" + blockId + ".json");
        }

        public BlockState Load(string blockId)
        {
            var path = GetPath(blockId);

            try
            {
                if (File.Exists(path))
                {
                    return _json.DeserializeFromFile<BlockState>(path);
                }
            }
            catch (Exception ex)
            {
                _logger.ErrorException("SaturdayMorningSpecial: failed to load state from {0}", ex, path);
            }

            return null;
        }

        public void Save(BlockState state)
        {
            var path = GetPath(state.BlockId);

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                _json.SerializeToFile(state, path);
            }
            catch (Exception ex)
            {
                _logger.ErrorException("SaturdayMorningSpecial: failed to save state to {0}", ex, path);
            }
        }
    }
}
