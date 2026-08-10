using System;
using System.IO;
using System.Text;

namespace StudioMapThumbnail
{
    /// <summary>UI 状态持久化（收藏过滤、Map编辑折叠）。</summary>
    internal sealed class UiPanelState
    {
        public bool FavoritesOnly;
        public bool MapEditExpanded = true;

        private readonly string _path;

        public UiPanelState(string gameId)
        {
            _path = PluginPaths.UiPanelsPath(gameId);
            Load();
        }

        public void Save()
        {
            try
            {
                var sb = new StringBuilder();
                sb.Append("{\"favoritesOnly\":");
                sb.Append(FavoritesOnly ? "true" : "false");
                sb.Append(",\"mapEditExpanded\":");
                sb.Append(MapEditExpanded ? "true" : "false");
                sb.Append('}');
                File.WriteAllText(_path, sb.ToString());
            }
            catch (Exception ex)
            {
                Log.Error("UiPanelState save: " + ex.Message);
            }
        }

        private void Load()
        {
            if (!File.Exists(_path))
                return;
            try
            {
                string text = File.ReadAllText(_path);
                FavoritesOnly = ContainsTrue(text, "favoritesOnly");
                MapEditExpanded = !ContainsFalse(text, "mapEditExpanded");
            }
            catch (Exception ex)
            {
                Log.Error("UiPanelState load: " + ex.Message);
            }
        }

        private static bool ContainsFalse(string json, string key)
        {
            string needle = "\"" + key + "\"";
            int i = json.IndexOf(needle, StringComparison.Ordinal);
            if (i < 0)
                return false;
            int colon = json.IndexOf(':', i + needle.Length);
            if (colon < 0)
                return false;
            string rest = json.Substring(colon + 1).TrimStart();
            return rest.StartsWith("false", StringComparison.OrdinalIgnoreCase);
        }

        private static bool ContainsTrue(string json, string key)
        {
            string needle = "\"" + key + "\"";
            int i = json.IndexOf(needle, StringComparison.Ordinal);
            if (i < 0)
                return false;
            int colon = json.IndexOf(':', i + needle.Length);
            if (colon < 0)
                return false;
            string rest = json.Substring(colon + 1).TrimStart();
            return rest.StartsWith("true", StringComparison.OrdinalIgnoreCase);
        }
    }
}
