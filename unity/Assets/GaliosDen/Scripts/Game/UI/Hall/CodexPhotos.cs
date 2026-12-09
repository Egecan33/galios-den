using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Flow;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The Codex's photographs: the game's real 3D models (enemies, bosses, an
    /// heir wearing a gene) rendered at runtime by a hidden camera far below the
    /// world, on a layer no other camera or light sees.
    /// <para>
    /// Tile photos go into atlas pages of <see cref="Columns"/> by <see cref="Rows"/>
    /// cells of <see cref="Cell"/> pixels (about 4 MB a page). Each photo is shot at
    /// twice the cell size and filtered down, one model per frame at most, and kept
    /// for the session; <see cref="Release"/> frees every page when the Hall closes.
    /// A locked entry uses the same photo tinted dark: its silhouette.
    /// </para>
    /// <para>
    /// The open detail sheet gets a live photo instead (<see cref="Live"/>): the model
    /// stays built, breathes its idle and turns slowly (still under Reduced motion),
    /// drawn each frame into one <see cref="LiveSize"/> texture freed when the sheet closes.
    /// </para>
    /// </summary>
    public sealed class CodexPhotos : MonoBehaviour
    {
        public const int Cell = 176;
        public const int Columns = 8;
        public const int Rows = 4;
        public const int LiveSize = 512;

        /// <summary>The layer the photo stage lives on; other cameras and lights are told to ignore it.</summary>
        public const int Layer = 30;

        private const int PerPage = Columns * Rows;
        private const float TurnDegreesPerSecond = 16f;
        private static readonly Vector3 StagePosition = new Vector3(0f, -400f, 0f);
        private static readonly Vector3 LivePosition = new Vector3(60f, -400f, 0f);

        // Enemies face -Z and heirs +Z: each is shot from a little to one side and above, the way the lesson art shows them.
        private static readonly Vector3 EnemyView = new Vector3(0.42f, 0.2f, -1f);
        private static readonly Vector3 HeirView = new Vector3(-0.62f, 0.22f, 0.8f);

        /// <summary>A photo in an atlas page: its texture and rectangle, ready once it has been shot.</summary>
        public sealed class Photo
        {
            internal CodexPicture Picture;

            public Texture Texture { get; internal set; }

            public Rect Uv { get; internal set; }

            public bool Ready { get; internal set; }

            /// <summary>True when the model could not be built: the tile keeps its drawn stand-in.</summary>
            public bool Failed { get; internal set; }

            internal int Page;
            internal int Index;
        }

        private readonly Dictionary<string, Photo> _photos = new Dictionary<string, Photo>();
        private readonly List<RenderTexture> _pages = new List<RenderTexture>();
        private readonly Queue<Photo> _queue = new Queue<Photo>();
        private readonly List<Light> _lights = new List<Light>();
        private int _used;
        private Camera _camera;
        private Light _key;
        private Transform _stage;
        private Transform _liveStage;
        private CastBuilder _cast;
        private bool _copy;
        private float _checkedAt = -10f;

        private Transform _live;
        private RenderTexture _liveTexture;
        private CodexPicture _livePicture;
        private Bounds _liveBounds;
        private float _liveYaw;

        /// <summary>Raised after each tile photo is shot.</summary>
        public event Action<Photo> Shot;

        /// <summary>Photos asked for and not shot yet.</summary>
        public int Pending => _queue.Count;

        /// <summary>Photos shot since the last <see cref="Release"/>.</summary>
        public int Taken { get; private set; }

        /// <summary>Bumped by <see cref="Release"/>: a tile holding an older photo asks again.</summary>
        public int Generation { get; private set; }

        public int Pages => _pages.Count;

        /// <summary>Texture memory held now, in bytes (colour only; the live texture's depth and MSAA are estimated).</summary>
        public long Bytes => (long)_pages.Count * Columns * Cell * Rows * Cell * 4 + (_liveTexture != null ? (long)LiveSize * LiveSize * 4 * 4 : 0);

        /// <summary>The live photo's texture while a sheet shows one.</summary>
        public RenderTexture LiveTexture => _liveTexture;

        public static CodexPhotos Create()
        {
            var go = new GameObject("CodexPhotos");
            var photos = go.AddComponent<CodexPhotos>();
            photos.Build();
            return photos;
        }

        private void Build()
        {
            _stage = new GameObject("Stage").transform;
            _stage.SetParent(transform, false);
            _stage.position = StagePosition;
            _liveStage = new GameObject("LiveStage").transform;
            _liveStage.SetParent(transform, false);
            _liveStage.position = LivePosition;

            _camera = new GameObject("PhotoCamera").AddComponent<Camera>();
            _camera.transform.SetParent(transform, false);
            _camera.enabled = false;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _camera.cullingMask = 1 << Layer;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 60f;
            _camera.fieldOfView = 30f;
            _camera.allowHDR = false;
            _camera.allowMSAA = false;
            _camera.useOcclusionCulling = false;

            _key = new GameObject("PhotoKey").AddComponent<Light>();
            _key.transform.SetParent(transform, false);
            _key.type = LightType.Directional;
            _key.color = new Color(1f, 0.95f, 0.88f);
            _key.intensity = 1.1f;
            _key.shadows = LightShadows.None;
            _key.renderMode = LightRenderMode.ForcePixel;
            _key.cullingMask = 1 << Layer;

            var support = SystemInfo.copyTextureSupport;
            _copy = (support & CopyTextureSupport.RTToTexture) != 0 || (support & CopyTextureSupport.Basic) != 0;
            Hide();
        }

        /// <summary>The CastBuilder the game uses, or one of our own when the Codex is built without the game around it.</summary>
        private CastBuilder Cast
        {
            get
            {
                if (_cast != null) return _cast;
                var context = GameBootstrap.Current;
                if (context != null && context.Cast != null) return _cast = context.Cast;
                var art = Resources.Load<GameArt>("GameArt");
                if (art != null) _cast = new CastBuilder(new ModelKit(art));
                return _cast;
            }
        }

        // ---------- Tile photos ----------

        /// <summary>The photo for <paramref name="picture"/>: cached, or queued and shot within a few frames.</summary>
        public Photo Request(CodexPicture picture)
        {
            string key = picture.PhotoKey;
            if (key == null) throw new ArgumentException("Not a photo: " + picture.Kind, nameof(picture));
            if (_photos.TryGetValue(key, out var photo)) return photo;

            int page = _used / PerPage;
            int index = _used % PerPage;
            _used++;
            while (_pages.Count <= page) _pages.Add(NewPage());
            int column = index % Columns;
            int row = index / Columns;
            photo = new Photo
            {
                Picture = picture,
                Texture = _pages[page],
                Uv = new Rect(column / (float)Columns, row / (float)Rows, 1f / Columns, 1f / Rows),
                Page = page,
                Index = index,
            };
            _photos[key] = photo;
            _queue.Enqueue(photo);
            return photo;
        }

        private RenderTexture NewPage()
        {
            var page = new RenderTexture(Columns * Cell, Rows * Cell, _copy ? 0 : 16, RenderTextureFormat.ARGB32)
            {
                name = "CodexPhotos" + _pages.Count,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = false,
                antiAliasing = 1,
            };
            page.Create();
            var previous = RenderTexture.active;
            RenderTexture.active = page;
            GL.Clear(true, true, new Color(0f, 0f, 0f, 0f));
            RenderTexture.active = previous;
            return page;
        }

        /// <summary>False while nobody can see the Codex (the Hall is closed for a run): the pages are then freed.</summary>
        public Func<bool> InUse { get; set; }

        private void LateUpdate()
        {
            if (InUse != null && (_pages.Count > 0 || _live != null) && !InUse())
            {
                Release();
                return;
            }

            if (_queue.Count > 0) Shoot(_queue.Dequeue());
            if (_live != null) DrawLive();
        }

        /// <summary>Shoots every queued photo now (tests and gallery captures).</summary>
        public void Flush()
        {
            while (_queue.Count > 0) Shoot(_queue.Dequeue());
        }

        private void Shoot(Photo photo)
        {
            if (photo.Texture == null) return;
            Exclude();
            var model = BuildModel(photo.Picture, _stage);
            if (model == null)
            {
                photo.Failed = true;
                photo.Ready = true;
                Shot?.Invoke(photo);
                return;
            }

            if (_live != null) _live.gameObject.SetActive(false);
            Settle(model, 0.5f);
            Frame(Measure(model), photo.Picture.Kind == CodexPictureKind.Heir ? HeirView : EnemyView);

            var page = (RenderTexture)photo.Texture;
            int x = (photo.Index % Columns) * Cell;
            int y = (photo.Index / Columns) * Cell;
            if (_copy)
            {
                // Twice the size, then a bilinear halving: a 2x2 box filter, clean edges without MSAA.
                var big = RenderTexture.GetTemporary(Cell * 2, Cell * 2, 16, RenderTextureFormat.ARGB32);
                big.filterMode = FilterMode.Bilinear;
                var small = RenderTexture.GetTemporary(Cell, Cell, 0, RenderTextureFormat.ARGB32);
                Render(big, new Rect(0f, 0f, 1f, 1f));
                var previous = RenderTexture.active;
                Graphics.Blit(big, small);
                Graphics.CopyTexture(small, 0, 0, 0, 0, Cell, Cell, page, 0, 0, x, y);
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(small);
                RenderTexture.ReleaseTemporary(big);
            }
            else
            {
                Render(page, new Rect(x / (float)page.width, y / (float)page.height, Cell / (float)page.width, Cell / (float)page.height));
            }

            model.gameObject.SetActive(false);
            Destroy(model.gameObject);
            if (_live != null) _live.gameObject.SetActive(true);
            photo.Ready = true;
            Taken++;
            Shot?.Invoke(photo);
        }

        // ---------- The live photo ----------

        /// <summary>Builds <paramref name="picture"/>'s model for a detail sheet and returns the texture it is drawn into each frame; null if it cannot be built.</summary>
        public RenderTexture Live(CodexPicture picture)
        {
            StopLive();
            if (!picture.IsPhoto) return null;
            Exclude();
            var model = BuildModel(picture, _liveStage);
            if (model == null) return null;
            Settle(model, 0.3f);
            _live = model;
            _livePicture = picture;
            _liveBounds = Measure(model);
            _liveYaw = 0f;
            _liveTexture = new RenderTexture(LiveSize, LiveSize, 16, RenderTextureFormat.ARGB32)
            {
                name = "CodexLivePhoto",
                filterMode = FilterMode.Bilinear,
                antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing),
            };
            _liveTexture.Create();
            DrawLive();
            return _liveTexture;
        }

        public void StopLive()
        {
            if (_live != null)
            {
                _live.gameObject.SetActive(false);
                Destroy(_live.gameObject);
                _live = null;
            }

            if (_liveTexture != null)
            {
                _liveTexture.Release();
                Destroy(_liveTexture);
                _liveTexture = null;
            }
        }

        private void DrawLive()
        {
            if (!Motion.Reduced) _liveYaw = Mathf.Repeat(_liveYaw + TurnDegreesPerSecond * Time.unscaledDeltaTime, 360f);
            _live.localRotation = Quaternion.Euler(0f, _liveYaw, 0f);
            // Framed on the bounds measured once, wide enough for any turn, so the model does not breathe in and out of frame.
            var b = _liveBounds;
            float reach = Mathf.Max(b.extents.x, b.extents.z);
            var steady = new Bounds(b.center, new Vector3(reach * 1.5f, b.size.y, reach * 1.5f));
            Frame(steady, _livePicture.Kind == CodexPictureKind.Heir ? HeirView : EnemyView, 0.4f);
            Render(_liveTexture, new Rect(0f, 0f, 1f, 1f));
        }

        // ---------- Shared ----------

        /// <summary>Frees every page and the live photo. Tiles ask again (see <see cref="Generation"/>).</summary>
        public void Release()
        {
            StopLive();
            _queue.Clear();
            foreach (var photo in _photos.Values)
            {
                photo.Texture = null;
                photo.Ready = false;
            }

            _photos.Clear();
            foreach (var page in _pages)
            {
                if (page == null) continue;
                page.Release();
                Destroy(page);
            }

            _pages.Clear();
            _used = 0;
            Taken = 0;
            Generation++;
        }

        private void OnDestroy() => Release();

        private Transform BuildModel(CodexPicture picture, Transform parent)
        {
            var cast = Cast;
            if (cast == null) return null;
            var holder = new GameObject(picture.PhotoKey).transform;
            holder.SetParent(parent, false);
            try
            {
                if (picture.Kind == CodexPictureKind.Enemy)
                {
                    cast.Enemy(holder, picture.Enemy);
                }
                else
                {
                    // The founder's look, so only the genes differ between two pictures; Haunted's ghost copies the same face.
                    var spec = new HeroSpec(HeroClassId.Knight, picture.Genes, HeroLooks.Default, HeroLooks.Default);
                    cast.Heroes.Build(holder, spec);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Codex] could not build a photo of " + picture.PhotoKey + ": " + e.Message);
                holder.gameObject.SetActive(false);
                Destroy(holder.gameObject);
                return null;
            }

            foreach (var t in holder.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            foreach (var life in holder.GetComponentsInChildren<EnemyLife>(true)) life.Viewer = _camera;
            foreach (var model in holder.GetComponentsInChildren<HeroModel>(true)) model.Viewer = _camera;
            foreach (var outline in holder.GetComponentsInChildren<EliteOutline>(true)) outline.Viewer = _camera;
            return holder;
        }

        /// <summary>Steps the rigs into their idle the way the frame loop would, so a photo never shows the bind pose.</summary>
        private static void Settle(Transform root, float seconds)
        {
            const float step = 1f / 30f;
            var rigs = root.GetComponentsInChildren<CharacterRig>(true);
            var models = root.GetComponentsInChildren<HeroModel>(true);
            var lives = root.GetComponentsInChildren<EnemyLife>(true);
            for (float t = 0f; t < seconds; t += step)
            {
                foreach (var rig in rigs) rig.Tick(step);
                foreach (var model in models) model.Tick(step);
                foreach (var life in lives) life.Tick(step);
            }
        }

        private static Bounds Measure(Transform root)
        {
            bool any = false;
            var bounds = new Bounds(root.position + Vector3.up, Vector3.one);
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || !r.enabled) continue;
                string n = r.name;
                if (n == "BlobShadow" || n == "Halo" || n == EliteOutline.AuraName) continue;
                if (!any)
                {
                    bounds = r.bounds;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }

            return bounds;
        }

        private void Frame(Bounds b, Vector3 view, float depth = 1f)
        {
            float half = Mathf.Max(b.extents.y, Mathf.Max(b.extents.x, b.extents.z)) * 1.08f + 0.04f;
            float distance = half / Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad) + Mathf.Max(b.extents.x, b.extents.z) * depth;
            _camera.transform.position = b.center + view.normalized * distance;
            _camera.transform.LookAt(b.center);
            _key.transform.rotation = _camera.transform.rotation * Quaternion.Euler(28f, 32f, 0f);
        }

        private void Render(RenderTexture target, Rect viewport)
        {
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            _camera.targetTexture = target;
            _camera.rect = viewport;
            _camera.aspect = 1f;
            _camera.Render();
            _camera.targetTexture = null;
            _camera.rect = new Rect(0f, 0f, 1f, 1f);
            RenderSettings.fog = fog;
        }

        /// <summary>Keeps the stage out of every other camera and light: the Hall's fire and dusk do not light the photos.</summary>
        private void Exclude()
        {
            if (Time.unscaledTime - _checkedAt < 2f) return;
            _checkedAt = Time.unscaledTime;
            int mask = ~(1 << Layer);
            _lights.Clear();
            _lights.AddRange(FindObjectsByType<Light>(FindObjectsSortMode.InstanceID));
            foreach (var light in _lights)
            {
                if (light != _key) light.cullingMask &= mask;
            }

            _lights.Clear();
            foreach (var camera in Camera.allCameras)
            {
                if (camera != _camera) camera.cullingMask &= mask;
            }
        }

        private void Hide()
        {
            if (Camera.main != null) Camera.main.cullingMask &= ~(1 << Layer);
        }
    }
}
