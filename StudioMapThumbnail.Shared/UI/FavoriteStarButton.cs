using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StudioMapThumbnail
{
    /// <summary>
    /// 收藏星标：透明命中区；悬停用底层略大黄星做轮廓（禁止 Outline，星形四向复制会严重叠影）。
    /// </summary>
    internal sealed class FavoriteStarButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private static Sprite _whiteSprite;

        private Image _bg;
        private Text _label;
        private Text _edge;
        private Vector3 _baseScale = Vector3.one;
        private bool _hovered;

        private static readonly Color InvisibleBg = new Color(1f, 1f, 1f, 0.01f);
        private static readonly Color NormalStar = new Color(1f, 1f, 1f, 0.95f);
        private static readonly Color HoverStar = new Color(1f, 0.95f, 0.45f, 1f);
        private static readonly Color FavStar = new Color(1f, 0.84f, 0.2f, 1f);
        private static readonly Color EdgeHover = new Color(1f, 0.82f, 0.12f, 1f);
        private static readonly Color EdgeFav = new Color(1f, 0.7f, 0.08f, 0.9f);

        public static FavoriteStarButton Setup(Button button, Text label)
        {
            if (button == null)
                return null;
            var comp = button.GetComponent<FavoriteStarButton>() ?? button.gameObject.AddComponent<FavoriteStarButton>();
            comp._bg = button.GetComponent<Image>();
            comp._label = label;
            comp._baseScale = button.transform.localScale;
            if (comp._baseScale == Vector3.zero)
                comp._baseScale = Vector3.one;
            if (comp._label != null && comp._label.fontSize < 18)
                comp._label.fontSize = 18;
            comp.EnsureRaycastTarget();
            comp.RemoveLegacyHoverFrame();
            comp.StripLabelEffects();
            comp.EnsureEdgeLayer();
            comp.ApplyVisual(false);
            return comp;
        }

        public void RefreshFavoriteState(bool isFavorite)
        {
            if (_label != null)
            {
                _label.text = isFavorite ? "★" : "☆";
                if (_edge != null)
                    _edge.text = _label.text;
                if (!_hovered)
                    ApplyVisual(false);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            ApplyVisual(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            ApplyVisual(false);
        }

        private void EnsureRaycastTarget()
        {
            if (_bg == null)
                _bg = GetComponent<Image>();
            if (_bg == null)
                return;
            if (_bg.sprite == null)
                _bg.sprite = GetWhiteSprite();
            _bg.type = Image.Type.Simple;
            _bg.color = InvisibleBg;
            _bg.raycastTarget = true;
            var btn = GetComponent<Button>();
            if (btn != null)
            {
                btn.transition = Selectable.Transition.None;
                btn.interactable = true;
                btn.targetGraphic = _bg;
            }
        }

        private void RemoveLegacyHoverFrame()
        {
            var existing = transform.Find("HoverFrame");
            if (existing != null)
                Object.Destroy(existing.gameObject);
        }

        private void StripLabelEffects()
        {
            if (_label == null)
                return;
            var outlines = _label.GetComponents<Outline>();
            for (int i = 0; i < outlines.Length; i++)
                Object.DestroyImmediate(outlines[i]);
            var shadows = _label.GetComponents<Shadow>();
            for (int i = 0; i < shadows.Length; i++)
                Object.DestroyImmediate(shadows[i]);
        }

        private void EnsureEdgeLayer()
        {
            if (_label == null)
                return;

            var edgeTf = _label.transform.parent != null
                ? _label.transform.parent.Find("StarEdge")
                : null;
            if (edgeTf == null)
            {
                var go = new GameObject("StarEdge", typeof(RectTransform), typeof(Text));
                go.transform.SetParent(_label.transform.parent, false);
                go.transform.SetSiblingIndex(_label.transform.GetSiblingIndex());
                var rt = (RectTransform)go.transform;
                var src = (RectTransform)_label.transform;
                rt.anchorMin = src.anchorMin;
                rt.anchorMax = src.anchorMax;
                rt.pivot = src.pivot;
                rt.anchoredPosition = src.anchoredPosition;
                rt.sizeDelta = src.sizeDelta;
                rt.offsetMin = src.offsetMin;
                rt.offsetMax = src.offsetMax;
                edgeTf = go.transform;
            }

            _edge = edgeTf.GetComponent<Text>();
            StripTextEffects(_edge);
            _edge.font = _label.font;
            _edge.fontStyle = _label.fontStyle;
            _edge.alignment = _label.alignment;
            _edge.horizontalOverflow = HorizontalWrapMode.Overflow;
            _edge.verticalOverflow = VerticalWrapMode.Overflow;
            _edge.raycastTarget = false;
            _edge.resizeTextForBestFit = false;
            _edge.text = _label.text;
            // 略大一号，露出一圈黄边，不会四向叠影
            _edge.fontSize = _label.fontSize + 3;
            _label.transform.SetAsLastSibling();
        }

        private static void StripTextEffects(Text text)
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

        private void ApplyVisual(bool hover)
        {
            if (_bg != null)
                _bg.color = InvisibleBg;

            bool fav = _label != null && _label.text == "★";
            if (_label != null)
                _label.color = hover ? HoverStar : (fav ? FavStar : NormalStar);

            if (_edge != null)
            {
                _edge.text = _label != null ? _label.text : "☆";
                _edge.fontSize = (_label != null ? _label.fontSize : 18) + 3;
                if (hover)
                {
                    _edge.enabled = true;
                    _edge.gameObject.SetActive(true);
                    _edge.color = EdgeHover;
                }
                else if (fav)
                {
                    _edge.enabled = true;
                    _edge.gameObject.SetActive(true);
                    _edge.color = EdgeFav;
                }
                else
                {
                    _edge.enabled = false;
                    _edge.gameObject.SetActive(false);
                }
            }

            transform.localScale = hover ? _baseScale * 1.06f : _baseScale;
        }

        private static Sprite GetWhiteSprite()
        {
            if (_whiteSprite != null)
                return _whiteSprite;
            var tex = Texture2D.whiteTexture;
            _whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            return _whiteSprite;
        }
    }
}
