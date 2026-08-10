using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StudioMapThumbnail
{
    /// <summary>
    /// Map 列表项与预览格成对：悬停 = 黄色边框 + 预览变暗；滚动改为把配对项滚进视口（勿直接拷贝 normalized，搜索后会空白）。
    /// 显隐由 ThumbnailWindowController 按列表 activeSelf 同步，勿在 OnDisable 里 SetActive 配对对象。
    /// </summary>
    internal class SyncHighlight : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private SyncHighlight _other;
        public ScrollRect parent;
        private Image _image;
        private GameObject _border;
        private Image _borderImage;
        public bool otherSync = true;

        private static Sprite _whiteSprite;
        private static readonly Color BorderColor = new Color(1f, 0.85f, 0.12f, 1f);
        private static readonly Color HoverDim = new Color(0.72f, 0.72f, 0.72f, 1f);
        private static readonly Color NormalColor = Color.white;

        public SyncHighlight Paired => _other;

        private void Awake() => EnsureChrome();

        private void OnEnable()
        {
            EnsureChrome();
            SetHover(false);
        }

        private void OnDisable() => SetHover(false);

        public void OnPointerEnter(PointerEventData eventData)
        {
            EnsureChrome();
            if (_other != null)
            {
                _other.EnsureChrome();
                BringIntoView(_other);
                _other.SetHover(true);
            }

            SetHover(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            SetHover(false);
            if (_other != null)
                _other.SetHover(false);
        }

        public void Pairing(SyncHighlight other)
        {
            if (other == null)
                return;
            EnsureChrome();
            other.EnsureChrome();
            _other = other;
            other._other = this;
        }

        public void EnsureImage() => EnsureChrome();

        public void EnsureChrome()
        {
            if (_image == null)
                _image = GetComponent<Image>();

            if (_border != null)
                return;

            var existing = transform.Find("HoverBorder");
            if (existing != null)
            {
                _border = existing.gameObject;
                _borderImage = _border.GetComponent<Image>();
            }
            else
            {
                _border = new GameObject("HoverBorder", typeof(RectTransform), typeof(Image));
                _border.transform.SetParent(transform, false);
                var rt = (RectTransform)_border.transform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                int favIndex = -1;
                for (int i = 0; i < transform.childCount; i++)
                {
                    string n = transform.GetChild(i).name;
                    if (n == "FavBtn" || n == "TitleLabel")
                    {
                        favIndex = i;
                        break;
                    }
                }

                if (favIndex >= 0)
                    _border.transform.SetSiblingIndex(favIndex);
                else
                    _border.transform.SetAsLastSibling();

                _borderImage = _border.GetComponent<Image>();
                _borderImage.color = new Color(0f, 0f, 0f, 0f);
                _borderImage.raycastTarget = false;
                BuildEdgeBars(_border.transform);
            }

            if (_borderImage != null)
                _borderImage.enabled = false;

            if (_border != null)
                _border.SetActive(false);
        }

        private void SetHover(bool on)
        {
            EnsureChrome();
            if (_image != null)
            {
                // 无图灰底时不要刷成白色把标题冲掉
                var item = GetComponent<ThumbnailItem>();
                if (item != null && !item.hasImage && item.key >= 0)
                    _image.color = on
                        ? new Color(0.18f, 0.18f, 0.18f, 1f)
                        : new Color(0.28f, 0.28f, 0.28f, 1f);
                else
                    _image.color = on ? HoverDim : NormalColor;
            }

            if (_border != null)
                _border.SetActive(on);
        }

        /// <summary>把 target 滚进其 ScrollRect 视口；搜索过滤后列表/预览高度不一致，不能互拷 normalized。</summary>
        private static void BringIntoView(SyncHighlight target)
        {
            if (target == null)
                return;
            var scroll = target.parent;
            var itemRt = target.transform as RectTransform;
            if (scroll == null || itemRt == null || scroll.content == null || scroll.viewport == null)
                return;
            if (!target.gameObject.activeInHierarchy)
                return;

            Canvas.ForceUpdateCanvases();
            var content = scroll.content;
            var viewport = scroll.viewport;
            float contentH = content.rect.height;
            float viewH = viewport.rect.height;
            if (contentH <= viewH + 0.5f)
            {
                scroll.verticalNormalizedPosition = 1f;
                return;
            }

            Vector3 itemWorld = itemRt.TransformPoint(new Vector3(itemRt.rect.center.x, itemRt.rect.yMax, 0f));
            Vector3 localInContent = content.InverseTransformPoint(itemWorld);
            // content 本地：pivot 常见为顶中，y 向下为负
            float topOffset = content.rect.yMax - localInContent.y;
            float scrollable = contentH - viewH;
            float norm = 1f - Mathf.Clamp01(topOffset / scrollable);
            scroll.verticalNormalizedPosition = norm;
        }

        private static void BuildEdgeBars(Transform parent)
        {
            const float t = 3.5f;
            CreateEdge(parent, "T", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -t), new Vector2(0f, 0f));
            CreateEdge(parent, "B", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, t));
            CreateEdge(parent, "L", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, t), new Vector2(t, -t));
            CreateEdge(parent, "R", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-t, t), new Vector2(0f, -t));
        }

        private static void CreateEdge(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = offMin;
            rt.offsetMax = offMax;
            var img = go.GetComponent<Image>();
            img.sprite = GetWhiteSprite();
            img.color = BorderColor;
            img.raycastTarget = false;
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
