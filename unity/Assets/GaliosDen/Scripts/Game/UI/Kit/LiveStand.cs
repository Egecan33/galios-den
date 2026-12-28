using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A model standing live on a page for as long as the page is up (the
    /// shrine on its shelf). There is one live picture at a time: a sheet or a
    /// ceremony that opens over the page takes it, and it comes back here when
    /// they close. The still photograph behind it shows in between.
    /// </summary>
    public sealed class LiveStand : MonoBehaviour
    {
        private RawImage _image;
        private PhotoSubject _subject;
        private float _scale = 1f;
        private int _pixels;

        /// <summary>How much bigger than its rectangle the picture is on the screen: it is asked for at that size.</summary>
        public float Scale
        {
            get => _scale;
            set => _scale = Mathf.Max(0.1f, value);
        }

        public bool Standing => _image != null && _image.texture != null;

        public static LiveStand Create(RectTransform parent, PhotoSubject subject, Vector2 size)
        {
            var rt = UiKit.Rect(parent, "Live", new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var stand = rt.gameObject.AddComponent<LiveStand>();
            stand._image = rt.gameObject.AddComponent<RawImage>();
            stand._image.raycastTarget = false;
            stand._image.material = CodexPhotos.LiveMaterial;
            stand._image.enabled = false;
            stand._subject = subject;
            return stand;
        }

        private void LateUpdate()
        {
            var photos = CodexPhotos.Existing;
            int pixels = Mathf.CeilToInt(PhotoView.PixelsOf((RectTransform)transform) * _scale);
            bool grown = Standing && Mathf.Abs(pixels - _pixels) > 64;
            if (photos != null && (grown || (!Standing && photos.LiveIdle)))
            {
                if (grown) photos.StopLive(_image.texture);
                _pixels = pixels;
                _image.texture = photos.Live(_subject, pixels, CodexPhotos.SheetSize);
            }

            _image.enabled = Standing;
        }

        private void OnDisable()
        {
            var photos = CodexPhotos.Existing;
            if (photos != null && Standing) photos.StopLive(_image.texture);
            _image.texture = null;
            _image.enabled = false;
        }
    }
}
