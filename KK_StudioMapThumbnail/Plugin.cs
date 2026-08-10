using BepInEx;
using HarmonyLib;
using Studio;
using UnityEngine;

namespace StudioMapThumbnail
{
    [BepInPlugin(ThumbnailWindowController.PluginGuid, ThumbnailWindowController.PluginName, ThumbnailWindowController.Version)]
    [BepInProcess("CharaStudio")]
    public class StudioMapThumbnailPlugin : BaseUnityPlugin
    {
        private static StudioMapThumbnailPlugin _instance;
        private ThumbnailWindowController _controller;

        private void Awake()
        {
            Log.Init(Logger);
            CallUtil.Init(this);
            _instance = this;
            try
            {
                _controller = new ThumbnailWindowController(this, new KKMapThumbnailGame());
                Harmony.CreateAndPatchAll(typeof(StudioMapThumbnailPlugin), ThumbnailWindowController.PluginGuid);
                Log.Info("Harmony patched MapList.Init/AddNode + Studio.AddMap");
            }
            catch (System.Exception ex)
            {
                Log.Error("Awake failed: " + ex);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapList), "AddNode")]
        private static void AddNodePostfix(MapList __instance, int _key, string _name)
        {
            try
            {
                var root = MapListAccess.GetTransformRoot(__instance);
                if (root == null || root.childCount == 0)
                    return;
                var go = root.GetChild(root.childCount - 1).gameObject;
                _instance._controller.RegisterNode(go, _key);
            }
            catch (System.Exception ex)
            {
                Log.Error("AddNodePostfix: " + ex);
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(MapList), "Init")]
        private static void MapListInitPrefix(MapList __instance)
        {
            Log.Info("MapList.Init prefix");
            _instance._controller.BeginMapListInit(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapList), "Init")]
        private static void MapListInitPostfix(MapList __instance)
        {
            Log.Info("MapList.Init postfix → open thumbnail window");
            _instance._controller.OpenThumbnailWindow(__instance);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Studio.Studio), "AddMap", new[] { typeof(int), typeof(bool), typeof(bool), typeof(bool) })]
        private static void AddMapPrefix(int _no, ref bool _close, bool _wait, bool _coroutine)
        {
            if (ThumbnailWindowController.IsClickRight)
                _close = false;
        }

        private void LateUpdate() => _controller.LateUpdateTick();

        private void OnGUI() => _controller.OnGuiTick();
    }
}
