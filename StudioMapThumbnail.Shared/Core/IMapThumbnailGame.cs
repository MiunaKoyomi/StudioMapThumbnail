using Studio;
using UnityEngine;
using UnityEngine.UI;

namespace StudioMapThumbnail
{
    /// <summary>Game-specific differences (KK vs KKS).</summary>
    internal interface IMapThumbnailGame
    {
        string GameId { get; }
        string MapUiRootPath { get; }

        /// <summary>Clone / locate thumbnail window + map list content.</summary>
        void CreateWindowShell(MapList mapList, out GameObject thumbnailWindow, out Transform mapContentGui);

        void ConfigurePrototypeItem(GameObject prototype, MapList mapList, ThumbnailItem item);

        void OnThumbnailSpawned(ThumbnailItem item, Transform listNode);

        /// <summary>Apply official / embedded thumb. Returns false if none.</summary>
        bool TryApplyOfficialThumbnail(int mapKey, Image image, out bool destroyTex);

        string GetDisplayName(int mapKey, Transform listNode);

        /// <summary>
        /// 跨语言稳定身份：优先 MapLoadInfo.fileName（如 Pool / PDHM023）。
        /// 收藏持久化用这个，避免只靠会漂移的 mapNo / 会翻译的显示名。
        /// </summary>
        bool TryGetStableId(int mapKey, out string stableId);

        /// <summary>用稳定 id 反查当前会话的 mapNo；找不到返回 -1。多条同 fileName 时取最小 key。</summary>
        int FindMapKeyByStableId(string stableId);

        /// <summary>Currently loaded studio map no, or -1.</summary>
        int GetLoadedMapNo();

        /// <summary>LightSettings panel under thumbnail parent chain, or null.</summary>
        GameObject FindLightSettingsPanel(GameObject thumbnailWindow);
    }
}
