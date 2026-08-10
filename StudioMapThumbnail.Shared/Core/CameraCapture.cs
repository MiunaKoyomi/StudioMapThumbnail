using System;
using UnityEngine;
using UnityEngine.UI;

namespace StudioMapThumbnail
{
    internal static class CameraCapture
    {
        public static byte[] CaptureMainCameraPng(int width = 640, int height = 360)
        {
            return CaptureMainCameraPng(null, width, height);
        }

        /// <summary>截主相机；标题按 BakeFontSize 烤进 PNG，缩放到预览格后与灰底 OverlayFontSize 接近。</summary>
        public static byte[] CaptureMainCameraPng(string title, int width = 640, int height = 360)
        {
            Camera cam = FindCamera();
            if (cam == null)
                throw new InvalidOperationException("No active camera");

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            GameObject bakeRoot = null;
            try
            {
                cam.targetTexture = rt;
                cam.Render();

                if (!string.IsNullOrEmpty(title))
                    bakeRoot = BakeTitleOntoRenderTexture(rt, title, width, height);

                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                byte[] png = tex.EncodeToPNG();
                UnityEngine.Object.Destroy(tex);
                return png;
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                if (bakeRoot != null)
                    UnityEngine.Object.Destroy(bakeRoot);
                rt.Release();
                UnityEngine.Object.Destroy(rt);
            }
        }

        private static Camera FindCamera()
        {
            Camera cam = Camera.main;
            if (cam != null)
                return cam;
            foreach (var c in UnityEngine.Object.FindObjectsOfType<Camera>())
            {
                if (c != null && c.enabled && c.gameObject.activeInHierarchy)
                    return c;
            }

            return null;
        }

        private static GameObject BakeTitleOntoRenderTexture(RenderTexture rt, string title, int width, int height)
        {
            var root = new GameObject("StudioMapThumbTitleBake");
            UnityEngine.Object.DontDestroyOnLoad(root);

            var camGo = new GameObject("BakeCam", typeof(Camera));
            camGo.transform.SetParent(root.transform, false);
            var bakeCam = camGo.GetComponent<Camera>();
            bakeCam.clearFlags = CameraClearFlags.Depth;
            bakeCam.cullingMask = 1 << 31; // 独占临时层
            bakeCam.orthographic = true;
            bakeCam.orthographicSize = height * 0.5f;
            bakeCam.nearClipPlane = 0.1f;
            bakeCam.farClipPlane = 100f;
                bakeCam.depth = 100f;
                bakeCam.targetTexture = rt;
                camGo.transform.position = new Vector3(0f, 0f, -10f);

            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(root.transform, false);
            canvasGo.layer = 31;
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = bakeCam;
            canvas.planeDistance = 1f;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(width, height);
            scaler.matchWidthOrHeight = 0.5f;

            var rtCanvas = (RectTransform)canvasGo.transform;
            rtCanvas.sizeDelta = new Vector2(width, height);

            GameObject titleRoot;
            var text = ThumbnailTitleStyle.Ensure(canvasGo.transform, out titleRoot);
            SetLayerRecursive(titleRoot, 31);
            // 铺满顶部区域
            var titleRt = (RectTransform)titleRoot.transform;
            titleRt.anchorMin = new Vector2(0f, 0.72f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.offsetMin = new Vector2(10f, 0f);
            titleRt.offsetMax = new Vector2(-10f, -8f);
            text.text = ThumbnailTitleStyle.SanitizeTitle(title);
            text.fontSize = ThumbnailTitleStyle.BakeFontSize;
            ThumbnailTitleStyle.SyncEdgeText(text);
            Canvas.ForceUpdateCanvases();

            bakeCam.Render();
            return root;
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            if (go == null)
                return;
            go.layer = layer;
            var t = go.transform;
            for (int i = 0; i < t.childCount; i++)
                SetLayerRecursive(t.GetChild(i).gameObject, layer);
        }
    }
}
