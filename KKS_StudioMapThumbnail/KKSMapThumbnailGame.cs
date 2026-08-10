using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using KKAPI.Utilities;
using Studio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StudioMapThumbnail
{
    internal sealed class KKSMapThumbnailGame : IMapThumbnailGame
    {
        private readonly Dictionary<string, MapThumbnailInfo.Param> _byBundle;
        private readonly HashSet<string> _embedded = new HashSet<string>();

        public KKSMapThumbnailGame()
        {
            _byBundle = LoadMapSceneToThumbnailInfo();
            string prefix = Assembly.GetExecutingAssembly().GetName().Name + ".thumbnail.";
            foreach (string name in Assembly.GetExecutingAssembly().GetManifestResourceNames())
            {
                if (name.StartsWith(prefix, StringComparison.Ordinal))
                    _embedded.Add(name.Substring(prefix.Length, name.Length - prefix.Length - 4));
            }
        }

        public string GameId => "KKS";
        public string MapUiRootPath => "/StudioScene/Canvas Main Menu/01_Add/03_Map/Map Category";

        public void CreateWindowShell(MapList mapList, out GameObject thumbnailWindow, out Transform mapContentGui)
        {
            var original = GameObject.Find(MapUiRootPath);
            var mapRoot = original.transform.parent.Find("Map");
            mapContentGui = mapRoot.Find("Viewport/Content");
            original.SetActive(false);
            thumbnailWindow = UnityEngine.Object.Instantiate(original, mapRoot);
            var cat = thumbnailWindow.GetComponent<MapCategoryList>();
            if (cat != null)
                UnityEngine.Object.DestroyImmediate(cat);
            original.SetActive(true);
            thumbnailWindow.SetActive(true);
            var rt = (RectTransform)thumbnailWindow.transform;
            var rect = ((RectTransform)mapRoot).rect;
            rt.offsetMax = rt.offsetMax.AssignX(rect.width + 606f + 6f);
            rt.offsetMin = rt.offsetMin.AssignX(rect.width + 6f);
            rt.sizeDelta = rt.sizeDelta.AssignY(rect.height);
        }

        public void ConfigurePrototypeItem(GameObject prototype, MapList mapList, ThumbnailItem item)
        {
            var tmp = prototype.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp == null)
                return;
            tmp.outlineColor = new Color32(0, 0, 0, 255);
            tmp.outlineWidth = 0.2f;
            var tr = (RectTransform)tmp.transform;
            tr.anchorMax = tr.anchorMax.AssignY(0.33f);
        }

        public void OnThumbnailSpawned(ThumbnailItem item, Transform listNode)
        {
            var tmp = item.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp == null || listNode == null)
                return;
            var ln = listNode.GetComponent<ListNode>();
            if (ln != null)
                tmp.SetText(ln.text);
        }

        public bool TryApplyOfficialThumbnail(int mapKey, Image image, out bool destroyTex)
        {
            destroyTex = false;
            Info.MapLoadInfo loadInfo;
            if (!Singleton<Info>.Instance.dicMapLoadInfo.TryGetValue(mapKey, out loadInfo))
                return false;

            string path = loadInfo.bundlePath.Replace("_studio", "").Replace("studio/map", "map/scene/").Replace("//", "/");
            MapThumbnailInfo.Param param;
            if (_byBundle.TryGetValue(path, out param) && param != null)
            {
                var tex = param.GetThumbnail();
                if (tex != null)
                {
                    CustomThumbStore.ApplyTexture(image, tex);
                    destroyTex = true;
                    return true;
                }
            }

            string stem = Path.GetFileNameWithoutExtension(path);
            if (!_embedded.Contains(stem))
                return false;

            try
            {
                string res = Assembly.GetExecutingAssembly().GetName().Name + ".thumbnail." + stem + ".png";
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(res))
                {
                    if (stream == null)
                        return false;
                    byte[] data = stream.ReadAllBytes();
                    var tex = new Texture2D(1, 1);
                    tex.LoadImage(data);
                    CustomThumbStore.ApplyTexture(image, tex);
                    destroyTex = true;
                    var tmp = image.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (tmp != null)
                        tmp.enabled = false;
                    return true;
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex);
                return false;
            }
        }

        public string GetDisplayName(int mapKey, Transform listNode)
        {
            Info.MapLoadInfo info;
            if (Singleton<Info>.Instance.dicMapLoadInfo.TryGetValue(mapKey, out info) && info != null)
            {
                if (!string.IsNullOrEmpty(info.fileName))
                    return info.fileName;
                if (!string.IsNullOrEmpty(info.name))
                    return info.name;
            }

            if (listNode != null)
            {
                var ln = listNode.GetComponent<ListNode>();
                if (ln != null && !string.IsNullOrEmpty(ln.text))
                    return ln.text;
            }

            return "Map " + mapKey;
        }

        public bool TryGetStableId(int mapKey, out string stableId)
        {
            stableId = null;
            Info.MapLoadInfo info;
            if (!Singleton<Info>.Instance.dicMapLoadInfo.TryGetValue(mapKey, out info) || info == null)
                return false;
            if (string.IsNullOrEmpty(info.fileName))
                return false;
            stableId = info.fileName;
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

        public int GetLoadedMapNo()
        {
            var studio = Singleton<Studio.Studio>.Instance;
            if (studio == null || studio.sceneInfo == null)
                return -1;
            return studio.sceneInfo.map;
        }

        public GameObject FindLightSettingsPanel(GameObject thumbnailWindow)
        {
            var t = thumbnailWindow.transform.parent.parent.Find("LightSettings Panel Container");
            return t != null ? t.gameObject : null;
        }

        private static Dictionary<string, MapThumbnailInfo.Param> LoadMapSceneToThumbnailInfo()
        {
            var byId = new Dictionary<int, MapThumbnailInfo.Param>();
            foreach (string ab in CommonLib.GetAssetBundleNameListFromPath("map/list/mapthumbnailinfo/", true).OrderBy(s => s))
            {
                foreach (var info in AssetBundleManager.LoadAllAsset(ab, typeof(MapThumbnailInfo)).GetAllAssets<MapThumbnailInfo>())
                {
                    foreach (var p in info.param)
                        byId[p.ID] = p;
                }

                AssetBundleManager.UnloadAssetBundle(ab, false);
            }

            var byBundle = new Dictionary<string, MapThumbnailInfo.Param>();
            foreach (string ab in CommonLib.GetAssetBundleNameListFromPath("map/list/mapinfo/"))
            {
                try
                {
                    foreach (var mapInfo in AssetBundleManager.LoadAllAsset(ab, typeof(MapInfo)).GetAllAssets<MapInfo>())
                    {
                        foreach (var p in mapInfo.param)
                        {
                            if (p == null)
                                continue;
                            int? thumbId;
                            try
                            {
                                thumbId = p.FindThumbnailID();
                            }
                            catch
                            {
                                continue;
                            }

                            MapThumbnailInfo.Param thumb;
                            if (thumbId.HasValue && byId.TryGetValue(thumbId.Value, out thumb))
                                byBundle[p.AssetBundleName] = thumb;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(ex);
                }
                finally
                {
                    AssetBundleManager.UnloadAssetBundle(ab, false);
                }
            }

            return byBundle;
        }
    }
}
