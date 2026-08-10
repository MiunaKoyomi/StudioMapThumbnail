using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace StudioMapThumbnail
{
    internal static class CustomThumbStore
    {
        public static bool Exists(string gameId, int mapNo)
        {
            return File.Exists(PluginPaths.CustomThumbPath(gameId, mapNo));
        }

        public static bool OriginalExists(string gameId, int mapNo)
        {
            return File.Exists(PluginPaths.OriginalThumbPath(gameId, mapNo));
        }

        public static bool TryApply(string gameId, int mapNo, Image image, out bool destroyTex)
        {
            return TryApplyFile(PluginPaths.CustomThumbPath(gameId, mapNo), image, out destroyTex);
        }

        public static bool TryApplyOriginal(string gameId, int mapNo, Image image, out bool destroyTex)
        {
            return TryApplyFile(PluginPaths.OriginalThumbPath(gameId, mapNo), image, out destroyTex);
        }

        public static void SavePng(string gameId, int mapNo, byte[] png)
        {
            string path = PluginPaths.CustomThumbPath(gameId, mapNo);
            File.WriteAllBytes(path, png);
            Log.Info("Saved custom map thumb: " + path);
        }

        public static bool DeleteCustom(string gameId, int mapNo)
        {
            string path = PluginPaths.CustomThumbPath(gameId, mapNo);
            if (!File.Exists(path))
                return false;
            File.Delete(path);
            Log.Info("Deleted custom map thumb: " + path);
            return true;
        }

        /// <summary>
        /// 把当前 Image 上的官方预览缓存到 original/，已存在则跳过。截图只写 custom/，不会碰这里。
        /// </summary>
        public static void CacheOriginalFromImage(string gameId, int mapNo, Image image)
        {
            if (mapNo < 0 || image == null || image.sprite == null || image.sprite.texture == null)
                return;
            string path = PluginPaths.OriginalThumbPath(gameId, mapNo);
            if (File.Exists(path))
                return;

            try
            {
                byte[] png = EncodeImagePng(image);
                if (png == null || png.Length == 0)
                    return;
                File.WriteAllBytes(path, png);
                Log.Info("Cached original map thumb: " + path);
            }
            catch (Exception ex)
            {
                Log.Error("Cache original thumb failed: " + ex.Message);
            }
        }

        public static void ApplyTexture(Image image, Texture2D tex)
        {
            if (image == null || tex == null)
                return;
            image.enabled = true;
            image.color = Color.white;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f));
        }

        private static bool TryApplyFile(string path, Image image, out bool destroyTex)
        {
            destroyTex = false;
            if (string.IsNullOrEmpty(path) || !File.Exists(path) || image == null)
                return false;

            try
            {
                byte[] data = File.ReadAllBytes(path);
                var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
                if (!tex.LoadImage(data))
                {
                    UnityEngine.Object.Destroy(tex);
                    return false;
                }

                ApplyTexture(image, tex);
                destroyTex = true;
                return true;
            }
            catch (Exception ex)
            {
                Log.Error("Load thumb file failed: " + ex.Message);
                return false;
            }
        }

        private static byte[] EncodeImagePng(Image image)
        {
            Texture src = image.sprite.texture;
            int w = src.width;
            int h = src.height;
            if (w <= 0 || h <= 0)
                return null;

            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            RenderTexture prev = RenderTexture.active;
            try
            {
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0f, 0f, w, h), 0, 0);
                tex.Apply();
                byte[] png = tex.EncodeToPNG();
                UnityEngine.Object.Destroy(tex);
                return png;
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
            }
        }
    }
}
