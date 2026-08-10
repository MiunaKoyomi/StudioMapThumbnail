using BepInEx.Logging;

namespace StudioMapThumbnail
{
    internal static class Log
    {
        private static ManualLogSource _logger;

        public static void Init(ManualLogSource logger) => _logger = logger;

        public static void Debug(object data) => _logger?.LogDebug(data);
        public static void Info(object data) => _logger?.LogInfo(data);
        public static void Warning(object data) => _logger?.LogWarning(data);
        public static void Error(object data) => _logger?.LogError(data);
    }
}
