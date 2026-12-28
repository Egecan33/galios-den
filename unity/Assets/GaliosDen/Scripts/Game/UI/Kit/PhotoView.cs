using System;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A photograph on a screen (<see cref="CodexPhotos"/>). It holds its picture while it can be seen: not while its
    /// screen is closed, nor while a list has scrolled it out of its window. Until the picture is there it draws nothing
    /// and its owner shows a stand-in; <see cref="Changed"/> says when to swap them. It has no update of its own.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PhotoView : MonoBehaviour
    {
        /// <summary>Seconds a picture that was waited for takes to come up over its stand-in.</summary>
        private const float FadeSeconds = 0.16f;

        private RawImage _image;
        private PhotoSubject _subject;
        private CodexPhotos.Photo _photo;
        private bool _culled;
        private bool _shown;
        private float _alpha;

        /// <summary>
        /// Called with true once the picture covers the stand-in, and with false when the stand-in is needed again. It can come
        /// while a list clips its rows, when nothing may be switched on or off: hide the stand-in with <see cref="Veil"/>.
        /// </summary>
        public Action<bool> Changed;

        public static PhotoView Create(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rt = UiKit.Rect(parent, name, anchor, position, size);
            var image = rt.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            var view = rt.gameObject.AddComponent<PhotoView>();
            view.Build(image);
            return view;
        }

        public RawImage Image => _image;

        public RectTransform Rect => (RectTransform)transform;

        public PhotoSubject Subject => _subject;

        /// <summary>True when the picture covers the stand-in.</summary>
        public bool Ready => _shown;

        /// <summary>True when the picture is there, even if it is still coming up.</summary>
        public bool Arrived => _photo != null && _photo.Ready && !_photo.Failed;

        /// <summary>Holds its picture while scrolled out of a list too: for a page whose pictures all fit, so none is taken twice.</summary>
        public bool Keeps { get; set; }

        /// <summary>Hides or shows a graphic under a picture without switching it off: it costs no rebuild and no draw while hidden.</summary>
        public static void Veil(Graphic graphic, bool hidden)
        {
            graphic.canvasRenderer.cullTransparentMesh = true;
            graphic.canvasRenderer.SetAlpha(hidden ? 0f : 1f);
        }

        /// <summary>How many pixels of the screen a picture is wide, for a live one drawn at just that size.</summary>
        public static int PixelsOf(RectTransform rt)
        {
            var canvas = rt.GetComponentInParent<Canvas>();
            float scale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
            // A canvas drawn by a camera (the tests' and the pictures') keeps its scale in its transform; there the full size will do.
            if (canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay) return CodexPhotos.LiveSize;
            return Mathf.CeilToInt(rt.rect.width * scale);
        }

        private void Build(RawImage image)
        {
            _image = image;
            _image.canvasRenderer.cullTransparentMesh = true;
            _image.onCullStateChanged.AddListener(OnCull);
            SetAlpha(0f);
        }

        /// <summary>Shows <paramref name="subject"/>: at once if its picture is at hand, else as soon as it is taken.</summary>
        public void Show(PhotoSubject subject)
        {
            if (subject.Key == _subject.Key) return;
            LetGo();
            _subject = subject;
            if (subject.IsNone) Hide();
            else Hold();
        }

        public void Clear() => Show(default);

        private void OnEnable()
        {
            if (_image == null) return;
            _image.canvasRenderer.SetAlpha(_alpha);
            _culled = _image.canvasRenderer.cull && !Keeps;
            Hold();
        }

        private void OnDisable() => LetGo();

        private void OnCull(bool culled)
        {
            _culled = culled && !Keeps;
            if (_culled) LetGo();
            // A closing scene opens its list windows once more: no new photographer is called for that.
            else if (CodexPhotos.Existing != null) Hold();
        }

        private void Hold()
        {
            if (_photo != null || _subject.IsNone || _culled || !isActiveAndEnabled || !Application.isPlaying) return;
            _photo = CodexPhotos.Shared.Hold(_subject, this);
            if (_photo.Ready) Refresh();
            else Hide();
        }

        /// <summary>Gives the picture back. What is drawn stays as it was: nobody sees it, and the next <see cref="Hold"/> puts it right.</summary>
        private void LetGo()
        {
            if (_photo == null) return;
            var photos = CodexPhotos.Existing;
            if (photos != null) photos.LetGo(_photo, this);
            _photo = null;
        }

        /// <summary>The picture came, or was lost.</summary>
        internal void Refresh()
        {
            if (_photo == null || !_photo.Ready || _photo.Failed)
            {
                Hide();
                return;
            }

            _image.texture = _photo.Texture;
            _image.uvRect = _photo.Uv;
            if (_shown) return;
            // Waited for: it comes up softly. At hand: it is simply there.
            bool waited = _waited && !Motion.Reduced;
            _waited = false;
            if (waited)
            {
                CodexPhotos.Shared.FadeIn(this);
                return;
            }

            Cover();
        }

        private bool _waited;

        /// <summary>One frame of the fade; false when it is over.</summary>
        internal bool FadeStep(float seconds)
        {
            if (_photo == null || !_photo.Ready || _shown) return false;
            SetAlpha(Mathf.Min(1f, _alpha + seconds / FadeSeconds));
            if (_alpha < 1f) return true;
            Cover();
            return false;
        }

        private void Cover()
        {
            SetAlpha(1f);
            _shown = true;
            Changed?.Invoke(true);
        }

        private void Hide()
        {
            _waited = true;
            SetAlpha(0f);
            if (!_shown) return;
            _shown = false;
            Changed?.Invoke(false);
        }

        private void SetAlpha(float alpha)
        {
            _alpha = alpha;
            _image.canvasRenderer.SetAlpha(alpha);
        }
    }
}
