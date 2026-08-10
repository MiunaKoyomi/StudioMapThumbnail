using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace StudioMapThumbnail
{
    /// <summary>
    /// 灰底标题：单层白字加粗，不用 Outline、不用双层描边。
    /// </summary>
    internal static class ThumbnailTitleStyle
    {
        public const int MaxTitleChars = 48;
        public const int OverlayFontSize = 20;
        public const int BakeFontSize = 68;

        private static readonly Color TitleColor = Color.white;

        private static Font _titleFont;

        public static string SanitizeTitle(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return string.Empty;

            var sb = new StringBuilder(raw.Length);
            int newlines = 0;
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c == '\r')
                    continue;
                if (c == '\n')
                {
                    if (newlines >= 2)
                        continue;
                    newlines++;
                    sb.Append(' ');
                    continue;
                }

                if (c < 32 && c != '\t')
                    continue;
                newlines = 0;
                sb.Append(c);
                if (sb.Length >= MaxTitleChars)
                    break;
            }

            string s = sb.ToString().Trim();
            bool truncated = raw.Length > s.Length || sb.Length >= MaxTitleChars;
            if (s.Length > MaxTitleChars)
            {
                s = s.Substring(0, MaxTitleChars).TrimEnd();
                truncated = true;
            }

            if (truncated && s.Length > 0)
                s += "…";
            return s;
        }

        public static Text Ensure(Transform parent, out GameObject root)
        {
            var old = parent.Find("TitleLabel");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            root = new GameObject("TitleLabel", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            PlaceBelowFav(parent, root.transform);

            var rootRt = (RectTransform)root.transform;
            rootRt.anchorMin = new Vector2(0f, 0.42f);
            rootRt.anchorMax = new Vector2(1f, 1f);
            rootRt.offsetMin = new Vector2(5f, 0f);
            rootRt.offsetMax = new Vector2(-28f, -4f);

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(root.transform, false);
            var textRt = (RectTransform)textGo.transform;
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;

            var text = textGo.GetComponent<Text>();
            ApplySimpleStyle(text, OverlayFontSize);
            return text;
        }

        public static Text EnsureOnThumb(Transform thumbParent, float fontSize)
        {
            GameObject root;
            var text = Ensure(thumbParent, out root);
            if (text != null)
            {
                ApplySimpleStyle(text, Mathf.RoundToInt(fontSize));
                var rt = (RectTransform)root.transform;
                rt.anchorMin = new Vector2(0f, 0.35f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.offsetMin = new Vector2(4f, 0f);
                rt.offsetMax = new Vector2(-4f, -4f);
            }

            return text;
        }

        public static void ApplySimpleStyle(Text text, int fontSize)
        {
            if (text == null)
                return;

            // 清掉历史 Edge / Outline / Shadow
            if (text.transform.parent != null)
            {
                var edge = text.transform.parent.Find("Edge");
                if (edge != null)
                    Object.DestroyImmediate(edge.gameObject);
            }

            StripEffects(text);
            text.font = ResolveTitleFont();
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.UpperLeft;
            text.color = TitleColor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            text.lineSpacing = 0.95f;
            text.resizeTextForBestFit = false;
            text.supportRichText = false;
        }

        public static void ApplyArtStyle(Text text, int fontSize) => ApplySimpleStyle(text, fontSize);

        public static void SyncEdgeText(Text face)
        {
            // 已无 Edge；顺带清残留
            if (face == null || face.transform.parent == null)
                return;
            var edge = face.transform.parent.Find("Edge");
            if (edge != null)
                Object.DestroyImmediate(edge.gameObject);
        }

        private static void StripEffects(Text text)
        {
            if (text == null)
                return;
            var outlines = text.GetComponents<Outline>();
            for (int i = 0; i < outlines.Length; i++)
                Object.DestroyImmediate(outlines[i]);
            var shadows = text.GetComponents<Shadow>();
            for (int i = 0; i < shadows.Length; i++)
                Object.DestroyImmediate(shadows[i]);
        }

        private static void PlaceBelowFav(Transform parent, Transform title)
        {
            int fav = -1;
            for (int i = 0; i < parent.childCount; i++)
            {
                if (parent.GetChild(i).name == "FavBtn")
                {
                    fav = i;
                    break;
                }
            }

            if (fav >= 0)
                title.SetSiblingIndex(fav);
            else
                title.SetAsLastSibling();
        }

        private static Font ResolveTitleFont()
        {
            if (_titleFont != null)
                return _titleFont;

            string[] prefer =
            {
                "SimHei",
                "Microsoft YaHei",
                "Microsoft YaHei UI",
                "Source Han Sans SC",
                "Noto Sans CJK SC",
                "Noto Sans SC",
                "YouYuan",
                "Meiryo",
                "Yu Gothic",
                "MS Gothic"
            };

            var all = Resources.FindObjectsOfTypeAll<Font>();
            for (int p = 0; p < prefer.Length; p++)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    var f = all[i];
                    if (f != null && f.name == prefer[p])
                    {
                        _titleFont = f;
                        Log.Info("Title font: " + f.name);
                        return _titleFont;
                    }
                }
            }

            for (int i = 0; i < all.Length; i++)
            {
                var f = all[i];
                if (f == null || string.IsNullOrEmpty(f.name))
                    continue;
                string n = f.name;
                if (n.IndexOf("YaHei", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || n.IndexOf("Hei", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || n.IndexOf("Gothic", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || n.IndexOf("Sans", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _titleFont = f;
                    Log.Info("Title font (fallback): " + f.name);
                    return _titleFont;
                }
            }

            var anyList = Object.FindObjectOfType<Text>();
            if (anyList != null && anyList.font != null)
            {
                _titleFont = anyList.font;
                Log.Info("Title font (UI Text): " + _titleFont.name);
                return _titleFont;
            }

            _titleFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return _titleFont;
        }
    }
}
