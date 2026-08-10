using System.Collections.Generic;
using BepInEx.Bootstrap;
using Studio;
using UnityEngine;
using UnityEngine.UI;

namespace StudioMapThumbnail
{
    /// <summary>Shared thumbnail window, custom capture, favorites sidebar.</summary>
    internal sealed class ThumbnailWindowController
    {
        public const string PluginGuid = "StudioMapThumbnail";
        public const string PluginName = "StudioMapThumbnail";
        public const string Version = "1.5.18";

        public static bool IsClickRight;

        private const float SideColumnGap = 4f;
        private const float SideStartX = 6f;
        private const float TabButtonHeight = 20f;

        private readonly MonoBehaviour _host;
        private readonly IMapThumbnailGame _game;
        private readonly FavoritesStore _favorites;
        private readonly UiPanelState _uiPanels;
        private readonly Dictionary<GameObject, int> _nodeToKey = new Dictionary<GameObject, int>();
        private readonly Queue<ThumbnailItem> _loadQueue = new Queue<ThumbnailItem>();
        private readonly List<ThumbnailItem> _liveItems = new List<ThumbnailItem>();

        private GameObject _thumbnailWindow;
        private Transform _mapContentGui;
        private Transform _thumbnailParent;
        private Transform _thumbnailHiddenPool;
        private GridLayoutGroup _thumbnailGrid;
        private CollapsibleSideColumn _mapEditColumn;
        private Button _favoritesFilterButton;
        private Text _favoritesFilterLabel;
        private Button _mapEditCaptureButton;
        private Text _mapEditCaptureLabel;
        private Button _mapEditResetButton;
        private Text _mapEditResetLabel;
        private Text _mapEditStatusLabel;
        private MapList _activeMapList;
        private GameObject _thumbnailPrototype;
        private ScrollRect _thumbnailScroll;
        private ScrollRect _mapScroll;
        private bool _lightSettingsInstalled;
        private GameObject _lightSettingsObject;
        private Vector2 _tabButtonPos;
        private bool _favoritesOnly;

        private bool _confirmOpen;
        private int _confirmMapNo = -1;
        private string _statusMessage = "";
        private float _statusUntil;

        public ThumbnailWindowController(MonoBehaviour host, IMapThumbnailGame game)
        {
            _host = host;
            _game = game;
            PluginPaths.EnsureOriginalCacheVersion(game.GameId, "1.4.5");
            _favorites = new FavoritesStore(game.GameId);
            _uiPanels = new UiPanelState(game.GameId);
            _favoritesOnly = _uiPanels.FavoritesOnly;
        }

        public void RegisterNode(GameObject node, int key) => _nodeToKey[node] = key;

        public void BeginMapListInit(MapList mapList)
        {
            try
            {
                _loadQueue.Clear();
                _nodeToKey.Clear();
                var node = MapListAccess.GetObjectNode(mapList);
                if (node == null)
                {
                    Log.Error("MapList.objectNode is null");
                    return;
                }

                var sync = node.GetOrAddComponent<SyncHighlight>();
                if (_mapScroll == null)
                {
                    var root = GameObject.Find(_game.MapUiRootPath);
                    if (root != null)
                        _mapScroll = root.GetComponent<ScrollRect>() ?? mapList.GetComponent<ScrollRect>();
                    else
                        _mapScroll = mapList.GetComponent<ScrollRect>();
                }

                sync.parent = _mapScroll;
                sync.EnsureImage();
            }
            catch (System.Exception ex)
            {
                Log.Error("BeginMapListInit failed: " + ex);
            }
        }

        public void OpenThumbnailWindow(MapList mapList)
        {
            try
            {
                if (_thumbnailWindow == null)
                {
                    CreateGui(mapList);
                    _lightSettingsInstalled = Chainloader.PluginInfos.ContainsKey("starstorm.lightsettings");
                    if (_lightSettingsInstalled)
                        SetupTabGui();
                    Log.Info("Thumbnail window created under " + (_thumbnailWindow != null ? _thumbnailWindow.transform.parent.name : "null"));
                }

                if (_thumbnailWindow == null || _thumbnailParent == null)
                {
                    Log.Error("Thumbnail window/parent missing after CreateGui");
                    return;
                }

                _activeMapList = mapList;
                // 用 fileName 把收藏的 mapNo 重绑到当前会话（语言/重装 mod 后 id 可能变）
                _favorites.Remap(
                    key =>
                    {
                        string sid;
                        return _game.TryGetStableId(key, out sid) ? sid : null;
                    },
                    sid => _game.FindMapKeyByStableId(sid));
                // 不强制把窗口提到 Add 层；显隐跟随 Map 父节点
                RebuildGrid(mapList);
                ApplyFavoritesFilter();
                RefreshMapEditPanel();
                RefreshFavoritesFilterButton();
                if (_thumbnailScroll != null && _mapScroll != null)
                    _thumbnailScroll.verticalNormalizedPosition = _mapScroll.verticalNormalizedPosition;
            }
            catch (System.Exception ex)
            {
                Log.Error("OpenThumbnailWindow failed: " + ex);
            }
        }

        public void LateUpdateTick()
        {
            SyncThumbnailVisibilityToList();
            DrainLoadQueue();
            RefreshMapEditPanel();
            if (!string.IsNullOrEmpty(_statusMessage) && Time.realtimeSinceStartup > _statusUntil)
                _statusMessage = "";
        }

        public void OnGuiTick()
        {
            DrawLightSettingsTabs();
            DrawConfirmDialog();
            DrawStatus();
        }

        private void CreateGui(MapList mapList)
        {
            _game.CreateWindowShell(mapList, out _thumbnailWindow, out _mapContentGui);
            if (_thumbnailWindow == null)
                throw new System.InvalidOperationException("CreateWindowShell returned null window");
            if (_mapContentGui == null)
                throw new System.InvalidOperationException("CreateWindowShell returned null mapContent");

            var windowRt = (RectTransform)_thumbnailWindow.transform;

            foreach (var node in _thumbnailWindow.GetComponentsInChildren<ListNode>(true))
                Object.DestroyImmediate(node.gameObject);

            var bg = _thumbnailWindow.GetComponent<Image>();
            if (bg != null && bg.sprite != null)
            {
                var sp = bg.sprite;
                bg.sprite = Sprite.Create(sp.texture, sp.textureRect, new Vector2(0f, 0f), sp.pixelsPerUnit, 0,
                    SpriteMeshType.Tight, new Vector4(24f, 12f, 24f, 12f));
                bg.type = Image.Type.Sliced;
            }

            var nodeTf = _thumbnailWindow.transform.Find("node");
            if (nodeTf != null)
            {
                var ln = nodeTf.GetComponent<ListNode>();
                if (ln != null)
                    Object.DestroyImmediate(ln);
                ((RectTransform)nodeTf).sizeDelta = new Vector2(180f, 101.25f);
                _thumbnailPrototype = nodeTf.gameObject;
            }
            else
            {
                _thumbnailPrototype = new GameObject("node", typeof(RectTransform), typeof(Image));
                _thumbnailPrototype.transform.SetParent(_thumbnailWindow.transform, false);
                ((RectTransform)_thumbnailPrototype.transform).sizeDelta = new Vector2(180f, 101.25f);
            }

            var sync = _thumbnailPrototype.GetOrAddComponent<SyncHighlight>();
            sync.otherSync = false;
            _thumbnailScroll = _thumbnailWindow.GetComponent<ScrollRect>();
            sync.parent = _thumbnailScroll;

            var item = _thumbnailPrototype.GetOrAddComponent<ThumbnailItem>();
            item.mapList = mapList;
            item.image = _thumbnailPrototype.GetComponent<Image>();
            if (item.image != null)
                item.image.enabled = true;
            _game.ConfigurePrototypeItem(_thumbnailPrototype, mapList, item);
            EnsureItemChrome(_thumbnailPrototype, item);
            _thumbnailPrototype.SetActive(false);

            // 原版：Content 上直接挂 GridLayoutGroup（不要再拆 HorizontalLayout 塞收藏，KK 上会把窗弄没）
            var content = _thumbnailWindow.transform.Find("Viewport/Content");
            if (content == null)
                throw new System.InvalidOperationException("Viewport/Content missing on thumbnail window");

            var vlg = content.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
                Object.DestroyImmediate(vlg);
            var oldH = content.GetComponent<HorizontalLayoutGroup>();
            if (oldH != null)
                Object.DestroyImmediate(oldH);

            var grid = content.GetComponent<GridLayoutGroup>() ?? content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(190f, 106.875f);
            grid.spacing = new Vector2(2f, 2f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.padding = new RectOffset(0, 0, 0, 0);
            _thumbnailGrid = grid;
            var fitter = content.GetComponent<ContentSizeFitter>() ?? content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            _thumbnailParent = content;
            if (_thumbnailScroll != null)
                _thumbnailScroll.content = (RectTransform)content;

            // 过滤隐藏的格子挪到这里，避免 Content 里残留大量 inactive 子节点把滚动高度撑爆
            var poolGo = new GameObject("HiddenThumbPool", typeof(RectTransform));
            poolGo.transform.SetParent(_thumbnailWindow.transform, false);
            poolGo.SetActive(false);
            _thumbnailHiddenPool = poolGo.transform;

            var sb = _thumbnailWindow.transform.Find("Scrollbar Vertical");
            if (sb != null)
            {
                var sbrt = (RectTransform)sb.GetComponent<Scrollbar>().transform;
                sbrt.sizeDelta = sbrt.sizeDelta.AssignY(windowRt.sizeDelta.y - 30f);
            }

            CreateSideColumns(windowRt);
            CreateFavoritesFilterButton(windowRt);

            CallUtil.DelayCall(1, () =>
            {
                var camVp = GameObject.Find("/StudioScene/Canvas System Menu/02_Camera/Scroll/Viewport");
                if (camVp != null)
                    ((RectTransform)camVp.transform).sizeDelta = Vector2.zero;
            });
        }

        private void CreateSideColumns(RectTransform thumbWindowRt)
        {
            Font font = ResolveUiFont();
            _mapEditColumn = CollapsibleSideColumn.Create(
                thumbWindowRt,
                "StudioMapEdit",
                "Map编辑",
                "✎",
                new Color(0.05f, 0.08f, 0.12f, 0.65f),
                font,
                _uiPanels.MapEditExpanded,
                expanded =>
                {
                    _uiPanels.MapEditExpanded = expanded;
                    _uiPanels.Save();
                    RelayoutSideColumns();
                });
            BuildMapEditBody(_mapEditColumn.Body);
            RelayoutSideColumns();
        }

        private void RelayoutSideColumns()
        {
            if (_mapEditColumn == null || _mapEditColumn.Root == null)
                return;
            _mapEditColumn.Root.anchoredPosition = new Vector2(SideStartX, 0f);
            _mapEditColumn.Root.sizeDelta = new Vector2(_mapEditColumn.CurrentWidth, 0f);
        }

        private void CreateFavoritesFilterButton(RectTransform thumbWindowRt)
        {
            var go = new GameObject("FavoritesFilter", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(thumbWindowRt, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-10f, -8f);
            rt.sizeDelta = new Vector2(108f, 28f);
            go.GetComponent<Image>().color = new Color(0.1f, 0.1f, 0.1f, 0.92f);
            _favoritesFilterButton = go.GetComponent<Button>();
            _favoritesFilterButton.transition = Selectable.Transition.None;
            _favoritesFilterButton.onClick.AddListener(ToggleFavoritesFilter);

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(go.transform, false);
            var lrt = (RectTransform)labelGo.transform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            _favoritesFilterLabel = labelGo.GetComponent<Text>();
            _favoritesFilterLabel.font = ResolveUiFont();
            _favoritesFilterLabel.fontSize = 13;
            _favoritesFilterLabel.fontStyle = FontStyle.Bold;
            _favoritesFilterLabel.alignment = TextAnchor.MiddleCenter;
            _favoritesFilterLabel.color = Color.white;
            _favoritesFilterLabel.raycastTarget = false;
            RefreshFavoritesFilterButton();
        }

        private void ToggleFavoritesFilter()
        {
            _favoritesOnly = !_favoritesOnly;
            _uiPanels.FavoritesOnly = _favoritesOnly;
            _uiPanels.Save();
            RefreshFavoritesFilterButton();
            ApplyFavoritesFilter();
            ShowStatus(_favoritesOnly ? "仅显示收藏地图" : "显示全部地图");
        }

        private void RefreshFavoritesFilterButton()
        {
            if (_favoritesFilterLabel == null)
                return;
            _favoritesFilterLabel.text = _favoritesOnly ? "★ 收藏中" : "☆ 收藏";
            if (_favoritesFilterButton != null)
            {
                var img = _favoritesFilterButton.GetComponent<Image>();
                if (img != null)
                    img.color = _favoritesOnly
                        ? new Color(0.45f, 0.32f, 0.05f, 0.95f)
                        : new Color(0.1f, 0.1f, 0.1f, 0.92f);
            }
        }

        private void ApplyFavoritesFilter() => SyncThumbnailVisibilityToList();

        /// <summary>
        /// 预览格显隐 = Map 列表项是否显示（搜索会 SetActive）× 收藏过滤。
        /// 隐藏项移出 Content 到 HiddenThumbPool，并按可见数量重算高度，避免滑条虚长。
        /// </summary>
        private void SyncThumbnailVisibilityToList()
        {
            if (_thumbnailParent == null)
                return;
            if (_thumbnailHiddenPool == null && _thumbnailWindow != null)
            {
                var poolGo = new GameObject("HiddenThumbPool", typeof(RectTransform));
                poolGo.transform.SetParent(_thumbnailWindow.transform, false);
                poolGo.SetActive(false);
                _thumbnailHiddenPool = poolGo.transform;
            }

            int visible = 0;
            bool changed = false;
            foreach (var item in _liveItems)
            {
                if (item == null)
                    continue;

                bool listVisible = true;
                var thumbSync = item.GetComponent<SyncHighlight>();
                if (thumbSync != null && thumbSync.Paired != null)
                    listVisible = thumbSync.Paired.gameObject.activeSelf;

                bool favOk = !_favoritesOnly || (item.key >= 0 && item.isFavorite);
                bool show = listVisible && favOk;

                if (show)
                {
                    visible++;
                    if (item.transform.parent != _thumbnailParent)
                    {
                        item.transform.SetParent(_thumbnailParent, false);
                        changed = true;
                    }

                    if (!item.gameObject.activeSelf)
                    {
                        item.gameObject.SetActive(true);
                        changed = true;
                        if (item.key >= 0 && !item.hasImage)
                            _loadQueue.Enqueue(item);
                    }
                }
                else if (_thumbnailHiddenPool != null)
                {
                    if (item.transform.parent != _thumbnailHiddenPool)
                    {
                        item.transform.SetParent(_thumbnailHiddenPool, false);
                        changed = true;
                    }

                    if (item.gameObject.activeSelf)
                    {
                        item.gameObject.SetActive(false);
                        changed = true;
                    }
                }
                else if (item.gameObject.activeSelf)
                {
                    item.gameObject.SetActive(false);
                    changed = true;
                }
            }

            // SetParent 会接到末尾；按列表顺序重排。仅成员变化时重算高度，避免点收藏把滚动打回顶部。
            bool orderFixed = false;
            int sibling = 0;
            for (int i = 0; i < _liveItems.Count; i++)
            {
                var item = _liveItems[i];
                if (item == null || item.transform.parent != _thumbnailParent)
                    continue;
                if (item.transform.GetSiblingIndex() != sibling)
                {
                    item.transform.SetSiblingIndex(sibling);
                    orderFixed = true;
                }

                sibling++;
            }

            if (changed)
                RebuildThumbnailContentHeight(visible, preserveScroll: true);
            else if (orderFixed && _thumbnailParent != null)
            {
                float saved = SaveScroll();
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_thumbnailParent);
                RestoreScroll(saved);
            }
        }

        private float SaveScroll()
        {
            if (_thumbnailScroll == null)
                return 1f;
            float v = _thumbnailScroll.verticalNormalizedPosition;
            if (float.IsNaN(v) || float.IsInfinity(v))
                return 1f;
            return Mathf.Clamp01(v);
        }

        private void RestoreScroll(float saved)
        {
            if (_thumbnailScroll == null)
                return;
            Canvas.ForceUpdateCanvases();
            _thumbnailScroll.verticalNormalizedPosition = Mathf.Clamp01(saved);
        }

        private void RebuildThumbnailContentHeight(int visibleCount, bool preserveScroll = true)
        {
            var content = _thumbnailParent as RectTransform;
            if (content == null)
                return;

            float saved = preserveScroll ? SaveScroll() : 1f;

            var grid = _thumbnailGrid != null ? _thumbnailGrid : content.GetComponent<GridLayoutGroup>();
            int cols = grid != null && grid.constraintCount > 0 ? grid.constraintCount : 3;
            Vector2 cell = grid != null ? grid.cellSize : new Vector2(190f, 106.875f);
            Vector2 spacing = grid != null ? grid.spacing : new Vector2(2f, 2f);
            var pad = grid != null ? grid.padding : new RectOffset();

            int rows = visibleCount <= 0 ? 0 : Mathf.CeilToInt(visibleCount / (float)cols);
            float h = pad.top + pad.bottom;
            if (rows > 0)
                h += rows * cell.y + (rows - 1) * spacing.y;

            content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(0f, h));
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            Canvas.ForceUpdateCanvases();

            if (_thumbnailScroll != null)
            {
                float viewH = _thumbnailScroll.viewport != null
                    ? _thumbnailScroll.viewport.rect.height
                    : ((RectTransform)_thumbnailScroll.transform).rect.height;
                bool needScroll = h > viewH + 1f;
                _thumbnailScroll.vertical = needScroll;
                if (!needScroll)
                    _thumbnailScroll.verticalNormalizedPosition = 1f;
                else if (preserveScroll)
                    RestoreScroll(saved);
                else
                    _thumbnailScroll.verticalNormalizedPosition = 1f;
            }
        }

        private void BuildMapEditBody(Transform body)
        {
            var statusGo = new GameObject("Status", typeof(RectTransform), typeof(Text));
            statusGo.transform.SetParent(body, false);
            var statusRt = (RectTransform)statusGo.transform;
            statusRt.anchorMin = new Vector2(0f, 1f);
            statusRt.anchorMax = new Vector2(1f, 1f);
            statusRt.pivot = new Vector2(0.5f, 1f);
            statusRt.anchoredPosition = new Vector2(0f, -6f);
            statusRt.sizeDelta = new Vector2(-12f, 40f);
            _mapEditStatusLabel = statusGo.GetComponent<Text>();
            _mapEditStatusLabel.font = ResolveUiFont();
            _mapEditStatusLabel.fontSize = 12;
            _mapEditStatusLabel.alignment = TextAnchor.UpperCenter;
            _mapEditStatusLabel.color = new Color(0.85f, 0.85f, 0.85f, 1f);
            _mapEditStatusLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            _mapEditStatusLabel.verticalOverflow = VerticalWrapMode.Truncate;
            _mapEditStatusLabel.text = "当前地图：—";

            _mapEditCaptureButton = CreateFooterButton(body, "CaptureBtn",
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(8f, -56f), new Vector2(-8f, -96f),
                "截图替代预览图", out _mapEditCaptureLabel);
            var capRt = (RectTransform)_mapEditCaptureButton.transform;
            capRt.anchorMin = new Vector2(0f, 1f);
            capRt.anchorMax = new Vector2(1f, 1f);
            capRt.pivot = new Vector2(0.5f, 1f);
            capRt.anchoredPosition = new Vector2(0f, -52f);
            capRt.sizeDelta = new Vector2(-16f, 40f);
            _mapEditCaptureButton.onClick.AddListener(OnMapEditCaptureClicked);

            _mapEditResetButton = CreateFooterButton(body, "ResetBtn",
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(8f, -104f), new Vector2(-8f, -144f),
                "恢复默认", out _mapEditResetLabel);
            var resetRt = (RectTransform)_mapEditResetButton.transform;
            resetRt.anchorMin = new Vector2(0f, 1f);
            resetRt.anchorMax = new Vector2(1f, 1f);
            resetRt.pivot = new Vector2(0.5f, 1f);
            resetRt.anchoredPosition = new Vector2(0f, -100f);
            resetRt.sizeDelta = new Vector2(-16f, 40f);
            _mapEditResetButton.onClick.AddListener(OnMapEditResetClicked);

            var tipGo = new GameObject("Tip", typeof(RectTransform), typeof(Text));
            tipGo.transform.SetParent(body, false);
            var tipRt = (RectTransform)tipGo.transform;
            tipRt.anchorMin = new Vector2(0f, 1f);
            tipRt.anchorMax = new Vector2(1f, 1f);
            tipRt.pivot = new Vector2(0.5f, 1f);
            tipRt.anchoredPosition = new Vector2(0f, -150f);
            tipRt.sizeDelta = new Vector2(-12f, 80f);
            var tip = tipGo.GetComponent<Text>();
            tip.font = ResolveUiFont();
            tip.fontSize = 11;
            tip.alignment = TextAnchor.UpperLeft;
            tip.color = new Color(0.7f, 0.7f, 0.7f, 1f);
            tip.horizontalOverflow = HorizontalWrapMode.Wrap;
            tip.verticalOverflow = VerticalWrapMode.Truncate;
            tip.text = "先加载目标地图，再用当前相机截图替换主列表预览。恢复默认会删除自定义截图。";
        }

        private static Button CreateFooterButton(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            string label,
            out Text labelText)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            go.GetComponent<Image>().color = new Color(0.15f, 0.15f, 0.15f, 0.95f);

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(go.transform, false);
            var lrt = (RectTransform)labelGo.transform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(2f, 1f);
            lrt.offsetMax = new Vector2(-2f, -1f);
            labelText = labelGo.GetComponent<Text>();
            labelText.font = ResolveUiFont();
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.fontSize = 11;
            labelText.fontStyle = FontStyle.Bold;
            labelText.color = Color.white;
            labelText.text = label;
            labelText.horizontalOverflow = HorizontalWrapMode.Wrap;
            labelText.verticalOverflow = VerticalWrapMode.Truncate;
            labelText.raycastTarget = false;
            return go.GetComponent<Button>();
        }

        private static Font ResolveUiFont()
        {
            // 按钮中文：优先系统日文/中文字体，避免 Arial 缺字
            string[] prefer =
            {
                "Yu Gothic",
                "Yu Gothic UI",
                "Meiryo",
                "MS Gothic",
                "Microsoft YaHei",
                "SimHei",
                "Arial"
            };
            var all = Resources.FindObjectsOfTypeAll<Font>();
            for (int p = 0; p < prefer.Length; p++)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].name == prefer[p])
                        return all[i];
                }
            }

            var font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (font != null)
                return font;
            var any = Object.FindObjectOfType<Text>();
            return any != null ? any.font : null;
        }

        private void EnsureItemChrome(GameObject go, ThumbnailItem item)
        {
            // 预览格只留星标；截图/恢复默认在 Map编辑 栏
            if (item.captureButton != null)
            {
                Object.Destroy(item.captureButton.gameObject);
                item.captureButton = null;
                item.captureLabel = null;
            }

            if (item.favoriteButton == null)
            {
                var existing = go.transform.Find("FavBtn");
                if (existing != null)
                {
                    item.favoriteButton = existing.GetComponent<Button>();
                    item.favoriteLabel = existing.GetComponentInChildren<Text>(true);
                }
            }

            if (item.favoriteButton == null)
            {
                item.favoriteButton = CreateCornerButton(go.transform, "FavBtn", new Vector2(1f, 1f), new Vector2(-3f, -3f), new Vector2(26f, 24f));
                item.favoriteLabel = item.favoriteButton.GetComponentInChildren<Text>(true);
            }
            else if (item.favoriteLabel == null)
            {
                item.favoriteLabel = item.favoriteButton.GetComponentInChildren<Text>(true);
            }

            // Instantiate 不会复制运行时 AddListener，必须每次重新接线到当前 item
            item.favoriteButton.onClick.RemoveAllListeners();
            ThumbnailItem captured = item;
            item.favoriteButton.onClick.AddListener(() =>
            {
                if (captured != null && captured.onFavoriteClicked != null)
                    captured.onFavoriteClicked(captured);
            });

            FavoriteStarButton.Setup(item.favoriteButton, item.favoriteLabel);

            GameObject titleGo;
            item.titleLabel = ThumbnailTitleStyle.Ensure(go.transform, out titleGo);
            item.RefreshTitle();
        }

        private static Button CreateCornerButton(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            // 无 sprite 时部分 Unity 版本无法命中射线；颜色几乎透明，只留文字星标
            var tex = Texture2D.whiteTexture;
            img.sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            img.color = new Color(1f, 1f, 1f, 0.01f);
            img.raycastTarget = true;

            var btn = go.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = img;

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(go.transform, false);
            var lrt = (RectTransform)labelGo.transform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            var text = labelGo.GetComponent<Text>();
            text.font = ResolveUiFont();
            text.alignment = TextAnchor.MiddleCenter;
            text.fontSize = 18;
            text.color = Color.white;
            text.raycastTarget = false;
            return btn;
        }

        private void RebuildGrid(MapList mapList)
        {
            for (int i = _thumbnailParent.childCount - 1; i >= 0; i--)
                Object.Destroy(_thumbnailParent.GetChild(i).gameObject);
            if (_thumbnailHiddenPool != null)
            {
                for (int i = _thumbnailHiddenPool.childCount - 1; i >= 0; i--)
                    Object.Destroy(_thumbnailHiddenPool.GetChild(i).gameObject);
            }
            _liveItems.Clear();
            _loadQueue.Clear();

            int count = _mapContentGui.childCount;
            for (int i = 0; i < count; i++)
            {
                var child = _mapContentGui.GetChild(i);
                var go = Object.Instantiate(_thumbnailPrototype, _thumbnailParent);
                var listSync = child.GetComponent<SyncHighlight>();
                if (listSync == null)
                    listSync = child.gameObject.AddComponent<SyncHighlight>();
                listSync.parent = _mapScroll;
                listSync.EnsureImage();
                var thumbSync = go.GetComponent<SyncHighlight>();
                thumbSync.parent = _thumbnailScroll;
                thumbSync.otherSync = false;
                thumbSync.EnsureImage();
                thumbSync.Pairing(listSync);

                var item = go.GetComponent<ThumbnailItem>();
                int key;
                if (!_nodeToKey.TryGetValue(child.gameObject, out key))
                    key = -1;
                item.key = key;
                item.mapList = mapList;
                item.displayName = _game.GetDisplayName(key, child);
                item.isFavorite = _favorites.Contains(key);
                // 加载前先按无图处理；ApplyThumbnail 有图后会关掉 overlay
                item.showTitleOverlay = key >= 0;
                item.hasImage = false;
                item.onCaptureClicked = null;
                item.onFavoriteClicked = OnFavoriteClicked;
                EnsureItemChrome(go, item);
                _game.OnThumbnailSpawned(item, child);
                if (item.image != null)
                    item.image.enabled = true;
                item.RefreshChrome();
                _liveItems.Add(item);
                _loadQueue.Enqueue(item);
                go.SetActive(true);
            }

            // 保留 _nodeToKey，过滤收藏时仍可用；下次 Init prefix 会清空
            ApplyFavoritesFilter();
        }

        private void RefreshMapEditPanel()
        {
            int mapNo = _game.GetLoadedMapNo();
            bool hasCustom = mapNo >= 0 && CustomThumbStore.Exists(_game.GameId, mapNo);

            if (_mapEditCaptureLabel != null)
                _mapEditCaptureLabel.text = "截图替代预览图";
            if (_mapEditResetLabel != null)
                _mapEditResetLabel.text = "恢复默认";
            if (_mapEditResetButton != null)
                _mapEditResetButton.interactable = hasCustom;

            if (_mapEditStatusLabel != null)
            {
                if (mapNo < 0)
                    _mapEditStatusLabel.text = "当前地图：未加载";
                else
                {
                    string name = ThumbnailTitleStyle.SanitizeTitle(_game.GetDisplayName(mapNo, null));
                    _mapEditStatusLabel.text = hasCustom
                        ? ("当前：#" + mapNo + "\n" + name + "\n(已自定义预览)")
                        : ("当前：#" + mapNo + "\n" + name);
                }
            }
        }

        private void OnMapEditCaptureClicked()
        {
            int mapNo = _game.GetLoadedMapNo();
            if (mapNo < 0)
            {
                ShowStatus("请先加载一张地图再截图");
                return;
            }

            if (CustomThumbStore.Exists(_game.GameId, mapNo))
            {
                _confirmMapNo = mapNo;
                _confirmOpen = true;
                return;
            }

            DoCapture(mapNo);
        }

        private void OnMapEditResetClicked()
        {
            int mapNo = _game.GetLoadedMapNo();
            if (mapNo < 0)
            {
                ShowStatus("请先加载一张地图再恢复默认");
                return;
            }

            if (!CustomThumbStore.Exists(_game.GameId, mapNo))
            {
                ShowStatus("当前没有自定义预览可恢复");
                return;
            }

            CustomThumbStore.DeleteCustom(_game.GameId, mapNo);
            foreach (var item in _liveItems)
            {
                if (item == null || item.key != mapNo)
                    continue;
                ApplyThumbnail(item);
                item.RefreshChrome();
            }

            if (_activeMapList != null)
                ApplyFavoritesFilter();
            RefreshMapEditPanel();
            ShowStatus("已恢复地图 " + mapNo + " 的默认预览");
        }

        private void DrainLoadQueue()
        {
            if (_loadQueue.Count == 0)
                return;
            int loaded = 0;
            int spun = 0;
            while (_loadQueue.Count > 0 && loaded < 3 && spun < _loadQueue.Count)
            {
                var item = _loadQueue.Dequeue();
                if (item == null || item.key < 0)
                    continue;
                if (!item.isActiveAndEnabled)
                {
                    _loadQueue.Enqueue(item);
                    spun++;
                    continue;
                }

                if (ApplyThumbnail(item))
                    loaded++;
                item.RefreshChrome();
            }
        }

        private bool ApplyThumbnail(ThumbnailItem item)
        {
            if (item.image != null)
                item.image.enabled = true;

            bool destroy;
            // 自定义截图优先；原版永远在 original/ 或官方 AB，重置只删 custom
            if (CustomThumbStore.TryApply(_game.GameId, item.key, item.image, out destroy))
            {
                item.destroyTex = destroy;
                item.hasImage = true;
                // 有预览图：不叠 UI 字（截图已 bake / 官方图自带或无需盖字）
                item.showTitleOverlay = false;
                item.image.enabled = true;
                item.RefreshTitle();
                return true;
            }

            if (_game.TryApplyOfficialThumbnail(item.key, item.image, out destroy))
            {
                CustomThumbStore.CacheOriginalFromImage(_game.GameId, item.key, item.image);
                item.destroyTex = destroy;
                item.hasImage = true;
                item.showTitleOverlay = false;
                item.image.enabled = true;
                item.RefreshTitle();
                return true;
            }

            if (CustomThumbStore.TryApplyOriginal(_game.GameId, item.key, item.image, out destroy))
            {
                item.destroyTex = destroy;
                item.hasImage = true;
                item.showTitleOverlay = false;
                item.image.enabled = true;
                item.RefreshTitle();
                return true;
            }

            item.hasImage = false;
            item.showTitleOverlay = item.key >= 0;
            item.RefreshTitle();
            return false;
        }

        private string GetTitleForMap(int mapNo)
        {
            if (mapNo < 0)
                return null;
            foreach (var item in _liveItems)
            {
                if (item != null && item.key == mapNo && !string.IsNullOrEmpty(item.displayName))
                    return item.displayName;
            }

            return _game.GetDisplayName(mapNo, null);
        }

        private void OnFavoriteClicked(ThumbnailItem item)
        {
            if (item == null || item.key < 0)
                return;

            float savedScroll = SaveScroll();
            string sid;
            _game.TryGetStableId(item.key, out sid);
            item.isFavorite = _favorites.Toggle(item.key, sid);
            item.RefreshChrome();
            foreach (var live in _liveItems)
            {
                if (live != null && live.key == item.key)
                {
                    live.isFavorite = item.isFavorite;
                    live.RefreshChrome();
                }
            }

            ApplyFavoritesFilter();
            RestoreScroll(savedScroll);
            // 布局重建可能拖到下一帧才稳定，再补一次
            CallUtil.DelayCall(1, () => RestoreScroll(savedScroll));

            ShowStatus(item.isFavorite
                ? ("已收藏 #" + item.key + " " + item.displayName)
                : ("已取消收藏 #" + item.key));
        }

        private void DoCapture(int mapNo)
        {
            try
            {
                byte[] png = CameraCapture.CaptureMainCameraPng(GetTitleForMap(mapNo));
                CustomThumbStore.SavePng(_game.GameId, mapNo, png);
                foreach (var item in _liveItems)
                {
                    if (item != null && item.key == mapNo)
                        ApplyThumbnail(item);
                    if (item != null)
                        item.RefreshChrome();
                }

                if (_activeMapList != null)
                    ApplyFavoritesFilter();
                RefreshMapEditPanel();
                ShowStatus("已保存地图 " + mapNo + " 的预览图");
            }
            catch (System.Exception ex)
            {
                Log.Error(ex);
                ShowStatus("截图失败: " + ex.Message);
            }
        }

        private void ShowStatus(string msg)
        {
            _statusMessage = msg;
            _statusUntil = Time.realtimeSinceStartup + 3.5f;
            Log.Info(msg);
        }

        private void DrawConfirmDialog()
        {
            if (!_confirmOpen)
                return;
            float w = 360f, h = 120f;
            var rect = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            GUI.Box(rect, "替换自定义预览");
            GUI.Label(new Rect(rect.x + 16, rect.y + 28, w - 32, 40),
                "地图 " + _confirmMapNo + " 已有自定义预览，确认用当前相机截图替换？");
            if (GUI.Button(new Rect(rect.x + 40, rect.y + 75, 100, 28), "确认替换"))
            {
                int no = _confirmMapNo;
                _confirmOpen = false;
                _confirmMapNo = -1;
                DoCapture(no);
            }

            if (GUI.Button(new Rect(rect.x + 220, rect.y + 75, 100, 28), "取消"))
            {
                _confirmOpen = false;
                _confirmMapNo = -1;
            }
        }

        private void DrawStatus()
        {
            if (string.IsNullOrEmpty(_statusMessage))
                return;
            GUI.Label(new Rect(20, Screen.height - 40, Screen.width - 40, 24), _statusMessage);
        }

        private void SetupTabGui()
        {
            _lightSettingsObject = _game.FindLightSettingsPanel(_thumbnailWindow);
            if (_lightSettingsObject == null)
                return;
            _lightSettingsObject.transform.position = _lightSettingsObject.transform.position.AddY(-TabButtonHeight);
            _thumbnailWindow.transform.position = _thumbnailWindow.transform.position.AddY(-TabButtonHeight);
            _thumbnailWindow.SetActive(true);
            _lightSettingsObject.SetActive(false);
            _tabButtonPos = _thumbnailWindow.transform.position;
            _tabButtonPos.y = Screen.height - _tabButtonPos.y - TabButtonHeight - 1f;
        }

        private void DrawLightSettingsTabs()
        {
            if (!_lightSettingsInstalled || _thumbnailWindow == null || _lightSettingsObject == null)
                return;
            if (!_thumbnailWindow.transform.parent.gameObject.activeInHierarchy)
                return;

            float num = 100f;
            var position = new Rect(_tabButtonPos, new Vector2(num - 1f, TabButtonHeight));
            if (GUI.Button(position, "Map"))
            {
                _thumbnailWindow.SetActive(true);
                _lightSettingsObject.SetActive(false);
            }

            position.position = position.position.AddX(num + 2f);
            if (GUI.Button(position, "Light"))
            {
                _thumbnailWindow.SetActive(false);
                _lightSettingsObject.SetActive(true);
            }
        }
    }
}
