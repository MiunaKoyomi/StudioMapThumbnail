using System;
using System.Collections.Generic;
using System.Text;
using Illusion.Game;
using Studio;
using UnityEngine;
using UnityEngine.UI;

namespace StudioMapThumbnail
{
    internal sealed class KKMapThumbnailGame : IMapThumbnailGame
    {
        private Dictionary<string, MapInfo.Param> _byBundle;
        private int _loadLogOnce;

        public string GameId => "KK";
        public string MapUiRootPath => "/StudioScene/Canvas Main Menu/01_Add/03_Map";

        public void CreateWindowShell(MapList mapList, out GameObject thumbnailWindow, out Transform mapContentGui)
        {
            var original = GameObject.Find(MapUiRootPath);
            if (original == null)
                original = mapList != null ? mapList.gameObject : null;
            if (original == null)
                throw new InvalidOperationException("Cannot find Map UI at " + MapUiRootPath);

            mapContentGui = original.transform.Find("Viewport/Content");
            if (mapContentGui == null)
                throw new InvalidOperationException("Map UI missing Viewport/Content");

            // 必须挂在 03_Map 下：随 Map 二级页显隐，不会污染角色卡 Add 页
            thumbnailWindow = UnityEngine.Object.Instantiate(original, original.transform);
            thumbnailWindow.name = "StudioMapThumbnailWindow";
            thumbnailWindow.SetActive(true);

            var rt = (RectTransform)thumbnailWindow.transform;
            var src = (RectTransform)original.transform;
            var rect = src.rect;
            rt.offsetMax = rt.offsetMax.AssignX(rect.width + 606f + 6f);
            rt.offsetMin = rt.offsetMin.AssignX(rect.width + 6f);
            rt.position = rt.position + new Vector3(0f, 10f, 0f);
            rt.sizeDelta = rt.sizeDelta.AssignY(620f);

            Log.Info("KK CreateWindowShell ok parent=" + original.name + " mapChildren=" + mapContentGui.childCount);
        }

        public void ConfigurePrototypeItem(GameObject prototype, MapList mapList, ThumbnailItem item)
        {
            if (item.image != null)
            {
                item.image.enabled = true;
                item.image.sprite = null;
                item.image.color = Color.white;
                item.image.type = Image.Type.Simple;
                item.image.preserveAspect = true;
            }

            if (prototype != null)
            {
                for (int i = prototype.transform.childCount - 1; i >= 0; i--)
                {
                    var child = prototype.transform.GetChild(i);
                    if (child.name == "CaptureBtn" || child.name == "FavBtn" || child.name == "HoverBorder" || child.name == "TitleLabel")
                        continue;
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
            }
        }

        public void OnThumbnailSpawned(ThumbnailItem item, Transform listNode)
        {
            if (item.image != null)
            {
                item.image.enabled = true;
                item.image.sprite = null;
                item.image.color = Color.white;
            }
        }

        public bool TryApplyOfficialThumbnail(int mapKey, Image image, out bool destroyTex)
        {
            destroyTex = false;
            if (mapKey < 0 || image == null)
                return false;

            EnsureBundleMap();

            Info.MapLoadInfo loadInfo;
            if (!Singleton<Info>.Instance.dicMapLoadInfo.TryGetValue(mapKey, out loadInfo) || loadInfo == null)
                return false;

            // 必须与原版一致：用 bundlePath → AssetBundleName 查 Param。
            // 按 mapKey/No 查会串图（1F/2F、教室/厕所等同 No 冲突）。
            string path = NormalizeBundlePath(loadInfo.bundlePath);
            MapInfo.Param param;
            if (!_byBundle.TryGetValue(path, out param) || param == null)
            {
                if (_loadLogOnce < 8)
                {
                    _loadLogOnce++;
                    Log.Warning("No MapInfo.Param for mapKey=" + mapKey + " path=" + path);
                }

                return false;
            }

            image.sprite = null;
            image.color = Color.white;
            SetThumbnailImage(param, image);

            if (image.sprite == null || image.sprite.texture == null
                || image.sprite.texture.width <= 4 || image.sprite.texture.height <= 4)
                return false;

            destroyTex = false;
            image.enabled = true;
            image.color = Color.white;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            return true;
        }

        public string GetDisplayName(int mapKey, Transform listNode)
        {
            // 标题必须跨语言稳定：优先 fileName（Pool / Gymnasium / PDHM023）。
            // 不要用 ListNode.text / 会翻译的 name / 烤在官方图上的本地化字。
            Info.MapLoadInfo loadInfo;
            if (Singleton<Info>.Instance.dicMapLoadInfo.TryGetValue(mapKey, out loadInfo) && loadInfo != null)
            {
                if (!string.IsNullOrEmpty(loadInfo.fileName))
                    return loadInfo.fileName;

                if (!string.IsNullOrEmpty(loadInfo.name))
                {
                    string stripped = StripPackPrefix(loadInfo.name);
                    if (!string.IsNullOrEmpty(stripped))
                        return stripped;
                }
            }

            if (listNode != null)
            {
                var ln = listNode.GetComponent<ListNode>();
                if (ln != null && !string.IsNullOrEmpty(ln.text))
                    return StripPackPrefix(ln.text);
            }

            return "Map " + mapKey;
        }

        public bool TryGetStableId(int mapKey, out string stableId)
        {
            stableId = null;
            Info.MapLoadInfo loadInfo;
            if (!Singleton<Info>.Instance.dicMapLoadInfo.TryGetValue(mapKey, out loadInfo) || loadInfo == null)
                return false;
            if (string.IsNullOrEmpty(loadInfo.fileName))
                return false;
            stableId = loadInfo.fileName;
            return true;
        }

        public int FindMapKeyByStableId(string stableId)
        {
            if (string.IsNullOrEmpty(stableId))
                return -1;
            int best = -1;
            foreach (var kv in Singleton<Info>.Instance.dicMapLoadInfo)
            {
                if (kv.Value == null || string.IsNullOrEmpty(kv.Value.fileName))
                    continue;
                if (!string.Equals(kv.Value.fileName, stableId, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (best < 0 || kv.Key < best)
                    best = kv.Key;
            }

            return best;
        }

        private static string StripPackPrefix(string name)
        {
            if (string.IsNullOrEmpty(name))
                return name;
            string t = name.Trim();
            if (t.Length < 3 || t[0] != '[')
                return t;
            int close = t.IndexOf(']');
            if (close < 0 || close + 1 >= t.Length)
                return t;
            return t.Substring(close + 1).Trim();
        }

        public int GetLoadedMapNo()
        {
            var studio = Singleton<Studio.Studio>.Instance;
            if (studio == null || studio.sceneInfo == null)
                return -1;
            return studio.sceneInfo.map;
        }

        public GameObject FindLightSettingsPanel(GameObject thumbnailWindow)
        {
            if (thumbnailWindow == null)
                return null;
            Transform add = thumbnailWindow.transform.parent;
            while (add != null && add.name != "01_Add")
                add = add.parent;
            if (add == null)
                return null;
            var t = add.Find("LightSettings Panel Container");
            return t != null ? t.gameObject : null;
        }

        private static string NormalizeBundlePath(string bundlePath)
        {
            if (string.IsNullOrEmpty(bundlePath))
                return string.Empty;
            return bundlePath.Replace("_studio", "").Replace("studio/map", "map/scene/").Replace("//", "/");
        }

        /// <summary>对齐原版 _SetTumbnailImage：只加载第一个合法 index。</summary>
        private static void SetThumbnailImage(MapInfo.Param mapInfo, Image image)
        {
            if (mapInfo == null || string.IsNullOrEmpty(mapInfo.ThumbnailAsset) || string.IsNullOrEmpty(mapInfo.ThumbnailBundle))
                return;

            for (int index = 0; index < 4; index++)
            {
                bool skip = (mapInfo.No == 65 && index != 2)
                    || ((mapInfo.No == 63 || mapInfo.No == 64) && index != 0);
                if (skip)
                    continue;

                var sb = new StringBuilder(mapInfo.ThumbnailAsset);
                if (sb.Length >= 2)
                    sb.Remove(sb.Length - 2, 2);
                sb.Append(index.ToString("00"));
                Utils.Bundle.LoadSprite(mapInfo.ThumbnailBundle, sb.ToString(), image, false);
                break;
            }
        }

        private void EnsureBundleMap()
        {
            if (_byBundle != null)
                return;
            _byBundle = new Dictionary<string, MapInfo.Param>();
            try
            {
                CommonLib.GetAssetBundleNameListFromPath("map/list/mapinfo/", true).ForEach(file =>
                {
                    try
                    {
                        foreach (var mapInfo in AssetBundleManager.LoadAllAsset(file, typeof(MapInfo)).GetAllAssets<MapInfo>())
                        {
                            foreach (var p in mapInfo.param)
                            {
                                if (p == null || string.IsNullOrEmpty(p.AssetBundleName))
                                    continue;
                                _byBundle[p.AssetBundleName] = p;
                            }
                        }
                    }
                    finally
                    {
                        AssetBundleManager.UnloadAssetBundle(file, false);
                    }
                });
            }
            catch (Exception ex)
            {
                Log.Error("LoadMapSceneToThumbnailInfo: " + ex);
            }

            Log.Info("Loaded map thumbnail infos: byBundle=" + _byBundle.Count);
        }
    }
}
