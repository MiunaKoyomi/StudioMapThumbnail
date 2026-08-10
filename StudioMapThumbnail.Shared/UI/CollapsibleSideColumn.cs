using System;
using UnityEngine;
using UnityEngine.UI;

namespace StudioMapThumbnail
{
    /// <summary>缩略图右侧可侧向折叠的栏目。</summary>
    internal sealed class CollapsibleSideColumn
    {
        public const float ExpandedWidth = 192f;
        public const float CollapsedWidth = 26f;

        public RectTransform Root { get; private set; }
        public Transform Body { get; private set; }
        public bool Expanded { get; private set; }

        public float CurrentWidth
        {
            get { return Expanded ? ExpandedWidth : CollapsedWidth; }
        }

        private Text _toggleLabel;
        private readonly string _expandedTitle;
        private readonly string _collapsedGlyph;
        private Action<bool> _onChanged;

        public static CollapsibleSideColumn Create(
            Transform parent,
            string name,
            string expandedTitle,
            string collapsedGlyph,
            Color bg,
            Font font,
            bool startExpanded,
            Action<bool> onChanged)
        {
            var col = new CollapsibleSideColumn(expandedTitle, collapsedGlyph, onChanged);
            col.Build(parent, name, bg, font, startExpanded);
            return col;
        }

        private CollapsibleSideColumn(string expandedTitle, string collapsedGlyph, Action<bool> onChanged)
        {
            _expandedTitle = expandedTitle;
            _collapsedGlyph = collapsedGlyph;
            _onChanged = onChanged;
        }

        private void Build(Transform parent, string name, Color bg, Font font, bool startExpanded)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Root = (RectTransform)go.transform;
            Root.anchorMin = new Vector2(1f, 0f);
            Root.anchorMax = new Vector2(1f, 1f);
            Root.pivot = new Vector2(0f, 0.5f);
            Root.localScale = Vector3.one;
            go.GetComponent<Image>().color = bg;

            // 顶栏：折叠按钮（展开时显示标题+◀，收起时显示竖标）
            var toggleGo = new GameObject("Toggle", typeof(RectTransform), typeof(Image), typeof(Button));
            toggleGo.transform.SetParent(go.transform, false);
            var toggleRt = (RectTransform)toggleGo.transform;
            toggleRt.anchorMin = new Vector2(0f, 1f);
            toggleRt.anchorMax = new Vector2(1f, 1f);
            toggleRt.pivot = new Vector2(0.5f, 1f);
            toggleRt.anchoredPosition = Vector2.zero;
            toggleRt.sizeDelta = new Vector2(0f, 28f);
            toggleGo.GetComponent<Image>().color = new Color(0.12f, 0.12f, 0.12f, 0.95f);
            var btn = toggleGo.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(Toggle);

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(toggleGo.transform, false);
            var lrt = (RectTransform)labelGo.transform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(2f, 0f);
            lrt.offsetMax = new Vector2(-2f, 0f);
            _toggleLabel = labelGo.GetComponent<Text>();
            _toggleLabel.font = font;
            _toggleLabel.fontSize = 13;
            _toggleLabel.fontStyle = FontStyle.Bold;
            _toggleLabel.alignment = TextAnchor.MiddleCenter;
            _toggleLabel.color = Color.white;
            _toggleLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            _toggleLabel.verticalOverflow = VerticalWrapMode.Truncate;
            _toggleLabel.raycastTarget = false;

            var bodyGo = new GameObject("Body", typeof(RectTransform));
            bodyGo.transform.SetParent(go.transform, false);
            var bodyRt = (RectTransform)bodyGo.transform;
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = new Vector2(0f, 0f);
            bodyRt.offsetMax = new Vector2(0f, -28f);
            Body = bodyGo.transform;

            SetExpanded(startExpanded, false);
        }

        public void Toggle()
        {
            SetExpanded(!Expanded, true);
        }

        public void SetExpanded(bool expanded, bool notify)
        {
            Expanded = expanded;
            if (Body != null)
                Body.gameObject.SetActive(expanded);
            if (Root != null)
                Root.sizeDelta = new Vector2(CurrentWidth, 0f);
            if (_toggleLabel != null)
            {
                // 收起：只显示短标记；展开：标题 + 收起箭头
                _toggleLabel.text = expanded ? (_expandedTitle + " ◀") : _collapsedGlyph;
                _toggleLabel.fontSize = expanded ? 13 : 16;
            }

            if (notify && _onChanged != null)
                _onChanged(expanded);
        }
    }
}
