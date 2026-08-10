using Studio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StudioMapThumbnail
{
    internal class ThumbnailItem : MonoBehaviour, IPointerClickHandler
    {
        public MapList mapList;
        public int key = -1;
        public Image image;
        public bool destroyTex;
        public string displayName;
        public bool hasImage;
        public bool isFavorite;
        /// <summary>仅灰底/无预览图时叠标题；有官方或自定义图时为 false。</summary>
        public bool showTitleOverlay;

        public Button captureButton;
        public Button favoriteButton;
        public Text captureLabel;
        public Text favoriteLabel;
        public Text titleLabel;

        public System.Action<ThumbnailItem> onCaptureClicked;
        public System.Action<ThumbnailItem> onFavoriteClicked;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (mapList == null)
                return;
            try
            {
                ThumbnailWindowController.IsClickRight = eventData.button == PointerEventData.InputButton.Right;
                mapList.OnClick(key);
            }
            finally
            {
                ThumbnailWindowController.IsClickRight = false;
            }
        }

        public void RefreshChrome()
        {
            var star = favoriteButton != null
                ? favoriteButton.GetComponent<FavoriteStarButton>()
                : null;
            if (star != null)
                star.RefreshFavoriteState(isFavorite);
            else if (favoriteLabel != null)
                favoriteLabel.text = isFavorite ? "★" : "☆";

            RefreshTitle();
        }

        public void RefreshTitle()
        {
            if (titleLabel == null)
                return;

            bool show = showTitleOverlay && key >= 0;
            string label = !string.IsNullOrEmpty(displayName) ? displayName : ("Map #" + key);
            if (show)
            {
                titleLabel.text = ThumbnailTitleStyle.SanitizeTitle(label);
                ThumbnailTitleStyle.SyncEdgeText(titleLabel);
            }

            GameObject root = titleLabel.gameObject;
            if (titleLabel.transform.parent != null && titleLabel.transform.parent.name == "TitleLabel")
                root = titleLabel.transform.parent.gameObject;
            root.SetActive(show);

            if (!hasImage && key >= 0 && image != null)
            {
                image.enabled = true;
                image.sprite = null;
                image.color = new Color(0.22f, 0.22f, 0.22f, 1f);
            }
        }

        private void OnDestroy()
        {
            if (!destroyTex || image == null || image.sprite == null)
                return;
            var tex = image.sprite.texture;
            if (tex != null)
                Destroy(tex);
        }
    }
}
