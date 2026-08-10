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
            _controller = new ThumbnailWindowController(this, new KKSMapThumbnailGame());
            Harmony.CreateAndPatchAll(typeof(StudioMapThumbnailPlugin), ThumbnailWindowController.PluginGuid);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapList), "AddNode")]
        private static void AddNodePostfix(MapList __instance, int _key, string _name)
        {
            var root = MapListAccess.GetTransformRoot(__instance);
            var go = root.GetChild(root.childCount - 1).gameObject;
            _instance._controller.RegisterNode(go, _key);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(MapList), "InitList")]
        private static void MapListInitListPrefix(MapList __instance)
        {
            _instance._controller.BeginMapListInit(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapList), "InitList")]
        private static void MapListInitListPostfix(MapList __instance)
        {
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
