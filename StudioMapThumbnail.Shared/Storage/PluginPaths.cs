using System.IO;
using BepInEx;

namespace StudioMapThumbnail
{
    internal static class PluginPaths
    {
        public static string Root(string gameId)
        {
            // net35 Path.Combine 最多 2 参
            string baseDir = Path.Combine(Path.Combine(Path.Combine(Paths.GameRootPath, "UserData"), "StudioMapThumbnail"), gameId);
            Directory.CreateDirectory(baseDir);
            return baseDir;
        }

        public static string CustomDir(string gameId)
        {
            string dir = Path.Combine(Root(gameId), "custom");
            Directory.CreateDirectory(dir);
            return dir;
        }

        public static string CustomThumbPath(string gameId, int mapNo)
        {
            return Path.Combine(CustomDir(gameId), mapNo + ".png");
        }

        /// <summary>首次从官方资源加载后落盘的原版预览，永不被截图覆盖。</summary>
        public static string OriginalDir(string gameId)
        {
            string dir = Path.Combine(Root(gameId), "original");
            Directory.CreateDirectory(dir);
            return dir;
        }

        public static string OriginalThumbPath(string gameId, int mapNo)
        {
            return Path.Combine(OriginalDir(gameId), mapNo + ".png");
        }

        /// <summary>
        /// 旧版按 No 查缩略图会串图并污染 original/ 缓存；升到此版本时清空重缓存。
        /// </summary>
        public static void EnsureOriginalCacheVersion(string gameId, string version)
        {
            string dir = OriginalDir(gameId);
            string marker = Path.Combine(dir, ".cachever");
            try
            {
                if (File.Exists(marker) && File.ReadAllText(marker).Trim() == version)
                    return;

                foreach (string file in Directory.GetFiles(dir, "*.png"))
                    File.Delete(file);

                File.WriteAllText(marker, version);
                Log.Info("Cleared original thumb cache for version " + version);
            }
            catch (System.Exception ex)
            {
                Log.Error("EnsureOriginalCacheVersion: " + ex.Message);
            }
        }

        public static string FavoritesPath(string gameId)
        {
            return Path.Combine(Root(gameId), "favorites.json");
        }

        public static string UiPanelsPath(string gameId)
        {
            return Path.Combine(Root(gameId), "ui-panels.json");
        }
    }
}
