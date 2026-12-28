using System;
using System.Collections.Generic;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Flow;
using GaliosDen.Game.World;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The game's photographs: its real 3D models (enemies, an heir's face, an
    /// item) rendered at runtime by a hidden camera far below the world, on a
    /// layer no other camera or light sees. Every screen that shows a person or a
    /// thing asks here, through a <see cref="PhotoView"/>, so one picture serves
    /// the tree, the picker, the armory and the Codex alike.
    /// <para>
    /// Pictures lie in atlas pages of <see cref="Columns"/> by <see cref="Rows"/>
    /// cells of <see cref="Cell"/> pixels (2.5 MB a page), <see cref="MaxPages"/>
    /// at most; a large one takes four cells. A view holds its picture while it
    /// is on screen. A picture nobody holds stays until its cells are needed:
    /// the one unseen longest goes first. When every cell is held, a new view
    /// keeps its stand-in until one comes free.
    /// </para>
    /// <para>
    /// A shot is two steps, building the model and drawing it, and a frame does
    /// as many as fit in <see cref="FrameBudget"/>, one at least; after a slow
    /// step it rests a frame or two, so a list keeps scrolling on a slow phone.
    /// While <see cref="Busy"/> says a fight is on, nothing is built or drawn.
    /// </para>
    /// <para>
    /// A detail sheet gets a live photo instead (<see cref="Live(PhotoSubject,int)"/>): the model
    /// stays built, breathes its idle and turns slowly (still under Reduced motion),
    /// drawn each frame into one texture of at most <see cref="LiveSize"/>, freed when the sheet closes.
    /// </para>
    /// </summary>
    public sealed partial class CodexPhotos : MonoBehaviour
    {
        public const int Cell = 144;
        public const int Columns = 8;
        public const int Rows = 4;
        public const int LiveSize = 512;

        /// <summary>The most a Codex page asks for, where the creature has most of a tall card to itself (6 MB while the page is open).</summary>
        public const int SheetSize = 896;

        /// <summary>192 cells: a whole Codex, or a big house's faces and its stash side by side. 15.2 MB.</summary>
        public const int MaxPages = 6;

        /// <summary>The layer the photo stage lives on; other cameras and lights are told to ignore it.</summary>
        public const int Layer = 30;

        /// <summary>Seconds of a frame the photographer may use.</summary>
        public const float FrameBudget = 0.005f;

        private const int PerPage = Columns * Rows;
        private const float TurnDegreesPerSecond = 16f;

        /// <summary>How much of the frame's half-width the model may reach from the middle: the rest is margin on every side.</summary>
        private const float FrameFill = 0.9f;
        private static readonly Vector3 StagePosition = new Vector3(0f, -400f, 0f);
        private static readonly Vector3 LivePosition = new Vector3(60f, -400f, 0f);

        // Enemies face -Z and heirs +Z: each is shot from a little to one side and above, the way the lesson art shows them.
        private static readonly Vector3 EnemyView = new Vector3(0.42f, 0.2f, -1f);
        private static readonly Vector3 HeirView = new Vector3(-0.62f, 0.22f, 0.8f);
        private static readonly Vector3 FaceView = new Vector3(-0.3f, 0.05f, 1f);
        private static readonly Vector3 GearView = new Vector3(-0.42f, 0.3f, 1f);
        private static readonly Vector3 TreasureView = new Vector3(-0.34f, 0.3f, 1f);

        /// <summary>A photo in an atlas page: its texture and rectangle, once it has been shot.</summary>
        public sealed class Photo
        {
            internal PhotoSubject Subject;

            /// <summary>The views showing it now; while there is one the picture stays.</summary>
            internal readonly List<PhotoView> Views = new List<PhotoView>(2);

            /// <summary>Asked for without a view: shot once, then kept like any other nobody holds.</summary>
            internal bool Wanted;

            internal bool Queued;
            internal int Page = -1;
            internal int Index;
            internal int LastSeen;

            public Texture Texture { get; internal set; }

            public Rect Uv { get; internal set; }

            public bool Ready { get; internal set; }

            /// <summary>True when the model could not be built: the view keeps its drawn stand-in.</summary>
            public bool Failed { get; internal set; }

            /// <summary>Where the model's bounds landed in the shot, 0 to 1 from the bottom left (tests check the margins).</summary>
            public Rect Framed { get; internal set; }

            /// <summary>How many views hold it.</summary>
            public int Holds => Views.Count;
        }

        private readonly Dictionary<ulong, Photo> _photos = new Dictionary<ulong, Photo>();
        private readonly List<RenderTexture> _pages = new List<RenderTexture>();
        private readonly List<Photo[]> _cells = new List<Photo[]>();
        private readonly List<Photo> _queue = new List<Photo>();
        private readonly List<PhotoView> _fading = new List<PhotoView>();
        private readonly List<PhotoView> _telling = new List<PhotoView>();
        private readonly List<Light> _lights = new List<Light>();
        private readonly List<Vector3> _framePoints = new List<Vector3>();
        private Camera _camera;
        private Light _key;
        private Light _edge;
        private Transform _stage;
        private Transform _liveStage;
        private CastBuilder _cast;
        private Material _finish;
        private float _checkedAt = -10f;
        private int _clock;
        private int _rest;

        private Photo _posed;
        private Transform _model;

        private Transform _live;
        private RenderTexture _liveTexture;
        private PhotoSubject _liveSubject;
        private Bounds _liveBounds;
        private float _liveRadius;
        private bool _warm;
        private PhotoKind _last;
        private float _liveYaw;

        private static CodexPhotos _shared;

        /// <summary>The one photographer every screen shares, made on first use.</summary>
        public static CodexPhotos Shared
        {
            get
            {
                if (_shared == null) _shared = Create();
                return _shared;
            }
        }

        /// <summary>The shared photographer if there is one, without making it.</summary>
        public static CodexPhotos Existing => _shared;

        /// <summary>True while a fight runs: nothing is photographed then, and pages nobody holds are freed. Set by the flow.</summary>
        public static Func<bool> Busy { get; set; }

        /// <summary>Raised after each photo is shot.</summary>
        public event Action<Photo> Shot;

        /// <summary>Photos asked for and not shot yet.</summary>
        public int Pending
        {
            get
            {
                int waiting = _posed != null ? 1 : 0;
                foreach (var photo in _queue) if (Needed(photo)) waiting++;
                return waiting;
            }
        }

        /// <summary>Photos shot since the game started.</summary>
        public int Taken { get; private set; }

        /// <summary>The most time one frame has spent on photos since <see cref="ForgetTimes"/>, and the total, in milliseconds.</summary>
        public float WorstMs { get; private set; }

        /// <summary>What that frame ended with: the picture, and whether its model was built (or drawn).</summary>
        public PhotoKind WorstKind { get; private set; }

        public bool WorstBuilt { get; private set; }

        public float TotalMs { get; private set; }

        public void ForgetTimes() => WorstMs = TotalMs = 0f;

        public int Pages => _pages.Count;

        /// <summary>Cells that hold a picture now.</summary>
        public int CellsInUse
        {
            get
            {
                int used = 0;
                foreach (var page in _cells) foreach (var photo in page) if (photo != null) used++;
                return used;
            }
        }

        /// <summary>What one page takes: colour only, the pages have no depth.</summary>
        public const long PageBytes = (long)Columns * Cell * Rows * Cell * 4;

        /// <summary>Texture memory held now, in bytes: the pages, and the live photo with its samples, their depth and the picture they resolve to.</summary>
        public long Bytes => _pages.Count * PageBytes
            + (_liveTexture != null ? (long)_liveTexture.width * _liveTexture.height * 4 * (_liveTexture.antiAliasing > 1 ? 2 * _liveTexture.antiAliasing + 1 : 2) : 0);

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

            // From behind, low and to the side: the class colour on a cheek, the rarity on an edge.
            _edge = new GameObject("PhotoEdge").AddComponent<Light>();
            _edge.transform.SetParent(transform, false);
            _edge.type = LightType.Directional;
            _edge.shadows = LightShadows.None;
            _edge.renderMode = LightRenderMode.ForcePixel;
            _edge.cullingMask = 1 << Layer;
            _edge.intensity = 0f;
            _edge.enabled = false;

            var shader = Resources.Load<Shader>("GaliosDenPhoto");
            _finish = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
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

        private TreasureModels _treasure;

        /// <summary>Builds the shrine and the packs.</summary>
        private TreasureModels Treasure => _treasure ??= new TreasureModels(Cast.Kit);

        // ---------- The pictures ----------

        public Photo Request(CodexPicture picture) => Request(PhotoSubject.Of(picture));

        /// <summary>Asks for a picture without showing it: cached, or shot within a few frames and kept while there is room.</summary>
        public Photo Request(PhotoSubject subject)
        {
            var photo = Find(subject);
            if (!photo.Ready)
            {
                photo.Wanted = true;
                Queue(photo);
            }

            return photo;
        }

        /// <summary>
        /// Under a black screen: the face the Hall is about to show and, with <paramref name="things"/>, an item, the shrine and a
        /// turning model. A browser compiles what they are drawn with on first use, a quarter of a second each, and nobody sees it here.
        /// </summary>
        public void WarmUp(Heir heir, bool things)
        {
            if (heir != null) Request(PhotoSubject.Face(heir, true));
            if (things && !_warm)
            {
                _warm = true;
                var item = PhotoSubject.Of(new GearLook(GearSlot.Weapon, "sword", GearRarity.Legendary, false, 0, true));
                Request(item);
                Request(PhotoSubject.Shrine());
                // Turned once and laid on a scrap of a screen, so what puts a live picture on the interface is ready too.
                var previous = RenderTexture.active;
                var scrap = RenderTexture.GetTemporary(8, 8);
                Graphics.Blit(Live(item, 256), scrap, LiveMaterial);
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(scrap);
                StopLive();
            }

            Flush();
        }

        /// <summary>A view starts to show <paramref name="subject"/>: its picture stays until <see cref="LetGo"/>.</summary>
        internal Photo Hold(PhotoSubject subject, PhotoView view)
        {
            var photo = Find(subject);
            photo.Views.Add(view);
            photo.LastSeen = ++_clock;
            if (!photo.Ready) Queue(photo);
            return photo;
        }

        internal void LetGo(Photo photo, PhotoView view)
        {
            photo.Views.Remove(view);
            photo.LastSeen = ++_clock;
        }

        /// <summary>A view whose picture just came fades it in over its stand-in.</summary>
        internal void FadeIn(PhotoView view)
        {
            if (!_fading.Contains(view)) _fading.Add(view);
        }

        private Photo Find(PhotoSubject subject)
        {
            if (subject.IsNone) throw new ArgumentException("Nothing to photograph", nameof(subject));
            if (_photos.TryGetValue(subject.Key, out var photo)) return photo;
            photo = new Photo { Subject = subject };
            _photos[subject.Key] = photo;
            return photo;
        }

        private void Queue(Photo photo)
        {
            if (photo.Queued || photo == _posed) return;
            photo.Queued = true;
            _queue.Add(photo);
        }

        private static bool Needed(Photo photo) => !photo.Ready && (photo.Wanted || photo.Views.Count > 0);

        private void LateUpdate()
        {
            for (int i = _fading.Count - 1; i >= 0; i--)
            {
                if (_fading[i] == null || !_fading[i].FadeStep(Time.unscaledDeltaTime)) _fading.RemoveAt(i);
            }

            if (Busy != null && Busy())
            {
                if (_posed != null) Unpose(true);
                if (_pages.Count > 0) FreeIdlePages();
                return;
            }

            // A browser that lost its graphics context, or a phone that slept, has empty pages: everything shown is shot again.
            for (int i = 0; i < _pages.Count; i++)
            {
                if (_pages[i] != null && _pages[i].IsCreated()) continue;
                Release();
                break;
            }

            if (_rest > 0) _rest--;
            else if (_posed != null || _queue.Count > 0) Work();
            if (_live != null) DrawLive();
            else if (_ceremony != null) DrawCeremony(Mathf.Min(Time.unscaledDeltaTime, 0.05f));
        }

        private void Work()
        {
            double start = Time.realtimeSinceStartupAsDouble;
            float spent = 0f;
            while (spent < FrameBudget && Step()) spent = (float)(Time.realtimeSinceStartupAsDouble - start);
            if (spent * 1000f > WorstMs)
            {
                WorstMs = spent * 1000f;
                WorstKind = _last;
                WorstBuilt = _posed != null;
            }

            TotalMs += spent * 1000f;
            // A step this phone took long over is followed by frames that are all the screen's.
            _rest = Mathf.Clamp((int)(spent / 0.012f), 0, 3);
        }

        /// <summary>Shoots every photo asked for now (tests and gallery captures).</summary>
        public void Flush()
        {
            while (Step())
            {
            }
        }

        /// <summary>Half a photo: the next model is built, or the one that is built is drawn. False when there is nothing to do.</summary>
        private bool Step()
        {
            if (_posed != null)
            {
                Develop();
                return true;
            }

            while (_queue.Count > 0)
            {
                var photo = _queue[0];
                _queue.RemoveAt(0);
                photo.Queued = false;
                if (!Needed(photo))
                {
                    // Scrolled past before its turn came.
                    if (!photo.Ready) _photos.Remove(photo.Subject.Key);
                    continue;
                }

                if (!Place(photo))
                {
                    Queue(photo);
                    return false;
                }

                Pose(photo);
                return true;
            }

            return false;
        }

        private void Pose(Photo photo)
        {
            _last = photo.Subject.Kind;
            Exclude();
            _model = BuildModel(photo.Subject, _stage);
            if (_model != null)
            {
                _posed = photo;
                return;
            }

            Vacate(photo);
            photo.Failed = true;
            photo.Ready = true;
            Tell(photo);
        }

        /// <summary>Takes the model off the stage; its photo, if it was not drawn, waits in the queue again.</summary>
        private void Unpose(bool again)
        {
            var photo = _posed;
            _posed = null;
            if (_model != null)
            {
                _model.gameObject.SetActive(false);
                Destroy(_model.gameObject);
                _model = null;
            }

            if (!again || photo == null) return;
            Vacate(photo);
            Queue(photo);
        }

        private void Develop()
        {
            var photo = _posed;
            var subject = photo.Subject;
            _last = subject.Kind;
            if (_live != null) _live.gameObject.SetActive(false);
            Settle(_model, 0.5f);
            if (subject.Kind == PhotoKind.Face)
            {
                FrameFace(_model);
                photo.Framed = new Rect(0f, 0f, 1f, 1f);
            }
            else
            {
                var bounds = Measure(_model);
                Frame(bounds, ViewOf(subject.Kind));
                photo.Framed = Landed(bounds);
            }

            // Drawn two or three times the size and filtered down: clean edges without multisampling.
            int side = subject.Large ? Cell * 2 : Cell;
            int times = subject.Large ? 2 : 3;
            var big = RenderTexture.GetTemporary(side * times, side * times, 16, RenderTextureFormat.ARGB32);
            big.filterMode = FilterMode.Bilinear;
            Light(subject);
            Render(big, new Rect(0f, 0f, 1f, 1f));
            Unlight();
            Print(big, photo, side, times);
            RenderTexture.ReleaseTemporary(big);

            Unpose(false);
            if (_live != null) _live.gameObject.SetActive(true);
            photo.Ready = true;
            photo.Wanted = false;
            photo.LastSeen = ++_clock;
            Taken++;
            Tell(photo);
        }

        private static readonly int BackId = Shader.PropertyToID("_Back");
        private static readonly int TapId = Shader.PropertyToID("_Tap");

        /// <summary>Filters the shot down into its cell; a face gets its wall and its round edge on the way.</summary>
        private void Print(RenderTexture shot, Photo photo, int side, int times)
        {
            var page = (RenderTexture)photo.Texture;
            float x = (photo.Index % Columns) * Cell;
            float y = (photo.Index / Columns) * Cell;
            _finish.mainTexture = shot;
            _finish.SetColor(BackId, photo.Subject.Tint);
            _finish.SetFloat(TapId, times * 0.25f);
            var previous = RenderTexture.active;
            RenderTexture.active = page;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, page.width, 0f, page.height);
            _finish.SetPass(photo.Subject.Kind == PhotoKind.Face ? 1 : 0);
            GL.Begin(GL.QUADS);
            GL.TexCoord2(0f, 0f);
            GL.Vertex3(x, y, 0f);
            GL.TexCoord2(0f, 1f);
            GL.Vertex3(x, y + side, 0f);
            GL.TexCoord2(1f, 1f);
            GL.Vertex3(x + side, y + side, 0f);
            GL.TexCoord2(1f, 0f);
            GL.Vertex3(x + side, y, 0f);
            GL.End();
            GL.PopMatrix();
            RenderTexture.active = previous;
            _finish.mainTexture = null;
        }

        private void Tell(Photo photo)
        {
            _telling.Clear();
            _telling.AddRange(photo.Views);
            foreach (var view in _telling) if (view != null) view.Refresh();
            _telling.Clear();
            Shot?.Invoke(photo);
        }

        // ---------- The atlas ----------

        /// <summary>Finds cells for a photo: free ones, then a new page, then those of the pictures unseen longest. False when every cell is held.</summary>
        private bool Place(Photo photo)
        {
            int span = photo.Subject.Large ? 2 : 1;
            if (!FindBlock(span, false, out int page, out int index))
            {
                if (_pages.Count < MaxPages)
                {
                    page = _pages.Count;
                    index = 0;
                    _pages.Add(NewPage());
                    _cells.Add(new Photo[PerPage]);
                }
                else if (!FindBlock(span, true, out page, out index))
                {
                    return false;
                }
            }

            for (int r = 0; r < span; r++)
            {
                for (int c = 0; c < span; c++)
                {
                    int cell = index + r * Columns + c;
                    var old = _cells[page][cell];
                    if (old != null)
                    {
                        Vacate(old);
                        _photos.Remove(old.Subject.Key);
                    }

                    _cells[page][cell] = photo;
                }
            }

            photo.Page = page;
            photo.Index = index;
            photo.Texture = _pages[page];
            photo.Uv = new Rect(index % Columns / (float)Columns, index / Columns / (float)Rows, span / (float)Columns, span / (float)Rows);
            return true;
        }

        /// <summary>The first free block of cells, or with <paramref name="evict"/> the one whose pictures were seen longest ago.</summary>
        private bool FindBlock(int span, bool evict, out int page, out int index)
        {
            page = index = 0;
            int best = int.MaxValue;
            for (int p = 0; p < _cells.Count; p++)
            {
                for (int row = 0; row < Rows; row += span)
                {
                    for (int column = 0; column < Columns; column += span)
                    {
                        int seen = -1;
                        for (int i = 0; i < span * span && seen < int.MaxValue; i++)
                        {
                            var there = _cells[p][(row + i / span) * Columns + column + i % span];
                            if (there != null) seen = !evict || there.Views.Count > 0 || there == _posed ? int.MaxValue : Mathf.Max(seen, there.LastSeen);
                        }

                        if (seen >= best) continue;
                        best = seen;
                        page = p;
                        index = row * Columns + column;
                        if (!evict) return true;
                    }
                }
            }

            return best < int.MaxValue;
        }

        private void Vacate(Photo photo)
        {
            if (photo.Page >= 0)
            {
                var cells = _cells[photo.Page];
                for (int i = 0; i < cells.Length; i++) if (cells[i] == photo) cells[i] = null;
            }

            photo.Page = -1;
            photo.Texture = null;
            photo.Ready = false;
        }

        /// <summary>Frees every page without a picture on screen: the Hall has closed for a descent.</summary>
        private void FreeIdlePages()
        {
            for (int p = _pages.Count - 1; p >= 0; p--)
            {
                bool held = false;
                foreach (var photo in _cells[p]) held |= photo != null && photo.Views.Count > 0;
                if (held) continue;
                for (int i = 0; i < PerPage; i++)
                {
                    var photo = _cells[p][i];
                    if (photo == null) continue;
                    Vacate(photo);
                    _photos.Remove(photo.Subject.Key);
                }

                Free(_pages[p]);
                _pages.RemoveAt(p);
                _cells.RemoveAt(p);
                for (int q = p; q < _cells.Count; q++)
                    foreach (var photo in _cells[q])
                        if (photo != null) photo.Page = q;
            }
        }

        private static void Free(RenderTexture page)
        {
            if (page == null) return;
            page.Release();
            Destroy(page);
        }

        private RenderTexture NewPage()
        {
            var page = new RenderTexture(Columns * Cell, Rows * Cell, 0, RenderTextureFormat.ARGB32)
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
            GL.Clear(false, true, new Color(0f, 0f, 0f, 0f));
            RenderTexture.active = previous;
            return page;
        }

        // ---------- Light and framing ----------

        private static readonly int AmbientTopId = Shader.PropertyToID("_GD_AmbientTop");
        private static readonly int AmbientBottomId = Shader.PropertyToID("_GD_AmbientBottom");
        private static readonly int RimId = Shader.PropertyToID("_GD_RimColor");

        private Vector4 _wasTop;
        private Vector4 _wasBottom;
        private Vector4 _wasRim;

        private static Vector3 ViewOf(PhotoKind kind) =>
            kind == PhotoKind.Heir ? HeirView : kind == PhotoKind.Gear ? GearView : kind >= PhotoKind.Shrine ? TreasureView : EnemyView;

        /// <summary>
        /// The studio's own light, the same in the Hall at dusk and in the crypt: the place's ambient and rim
        /// are set aside for the shot. An item's edges take its rarity's colour, a face's the class colour.
        /// </summary>
        private void Light(PhotoSubject subject)
        {
            switch (subject.Kind)
            {
                case PhotoKind.Gear:
                    Light(Color.Lerp(subject.Tint, Color.white, 0.1f), 1.1f, Color.Lerp(Rim, subject.Tint, 0.8f) * 1.25f);
                    break;
                case PhotoKind.Face:
                    Light(Color.Lerp(subject.Tint, new Color(0.75f, 0.8f, 1f), 0.6f), 0.6f, Color.Lerp(Rim, subject.Tint, 0.25f));
                    break;
                case PhotoKind.Shrine:
                case PhotoKind.Pack:
                    Light(subject.Tint, 0.8f);
                    break;
                default:
                    Light(Color.white, 0f, Rim);
                    break;
            }
        }

        private static readonly Color Rim = new Color(0.98f, 0.86f, 0.82f);

        private void Light(Color edge, float strength) => Light(edge, strength, Color.Lerp(Rim, edge, 0.5f));

        /// <summary><paramref name="edge"/> falls from behind, <paramref name="rim"/> is the shader's own thin line of light.</summary>
        private void Light(Color edge, float strength, Color rim)
        {
            _wasTop = Shader.GetGlobalVector(AmbientTopId);
            _wasBottom = Shader.GetGlobalVector(AmbientBottomId);
            _wasRim = Shader.GetGlobalVector(RimId);
            Shader.SetGlobalVector(AmbientTopId, new Color(0.4f, 0.39f, 0.46f));
            Shader.SetGlobalVector(AmbientBottomId, new Color(0.24f, 0.19f, 0.26f));
            Shader.SetGlobalVector(RimId, rim);
            _edge.enabled = strength > 0f;
            if (!_edge.enabled) return;
            _edge.color = edge;
            _edge.intensity = strength;
            _edge.transform.rotation = _camera.transform.rotation * Quaternion.Euler(-18f, 152f, 0f);
        }

        private void Unlight()
        {
            Shader.SetGlobalVector(AmbientTopId, _wasTop);
            Shader.SetGlobalVector(AmbientBottomId, _wasBottom);
            Shader.SetGlobalVector(RimId, _wasRim);
            _edge.enabled = false;
        }

        /// <summary>The head and the collar, close: the face fills the medallion whatever the heir's height, and a big head stays a little bigger.</summary>
        private void FrameFace(Transform root)
        {
            var rig = root.GetComponentInChildren<CharacterRig>(true);
            var head = rig != null ? rig.head : null;
            if (head == null)
            {
                Frame(Measure(root), HeirView);
                return;
            }

            float scale = head.lossyScale.y;
            var forward = -FaceView.normalized;
            var right = Vector3.Cross(Vector3.up, forward).normalized;
            var up = Vector3.Cross(forward, right);
            float half = FaceHalf * Mathf.Lerp(1f, scale, 0.85f);
            float distance = half / Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            _camera.transform.position = head.position + Vector3.up * (FaceAim * scale) - forward * distance;
            _camera.transform.rotation = Quaternion.LookRotation(forward, up);
            _key.transform.rotation = _camera.transform.rotation * Quaternion.Euler(26f, 34f, 0f);
        }

        private const float FaceHalf = 0.47f;
        private const float FaceAim = 0.14f;

        // ---------- One heir, large ----------

        /// <summary>
        /// One heir as they stood, in their gear, on nothing: the picture a run
        /// is shared with. Drawn at twice <paramref name="size"/> and halved.
        /// The caller releases the texture (<see cref="RenderTexture.ReleaseTemporary"/>); null when the model cannot be built.
        /// </summary>
        public RenderTexture Portrait(HeroSpec spec, IReadOnlyList<GearItem> loadout, int size)
        {
            var cast = Cast;
            if (cast == null) return null;
            Exclude();
            var holder = new GameObject("Portrait").transform;
            holder.SetParent(_stage, false);
            var hero = cast.Heroes.Build(holder, spec);
            if (loadout != null) hero.Wear(loadout);
            foreach (var t in holder.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            foreach (var model in holder.GetComponentsInChildren<HeroModel>(true)) model.Viewer = _camera;
            Settle(holder, 0.5f);
            Frame(Measure(holder), HeirView);
            var big = RenderTexture.GetTemporary(size * 2, size * 2, 16, RenderTextureFormat.ARGB32);
            big.filterMode = FilterMode.Bilinear;
            var small = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
            Render(big, new Rect(0f, 0f, 1f, 1f));
            var previous = RenderTexture.active;
            Graphics.Blit(big, small);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(big);
            holder.gameObject.SetActive(false);
            Destroy(holder.gameObject);
            return small;
        }

        // ---------- The live photo ----------

        /// <summary>Builds <paramref name="picture"/>'s model for a detail sheet and returns the texture it is drawn into each frame; null if it cannot be built.</summary>
        public RenderTexture Live(CodexPicture picture) => picture.IsPhoto ? Live(PhotoSubject.Of(picture)) : Live(default(PhotoSubject));

        /// <summary>The same for any subject, <paramref name="pixels"/> wide on the screen: a phone needs no 512.</summary>
        public RenderTexture Live(PhotoSubject subject, int pixels = LiveSize, int most = LiveSize)
        {
            StopLive();
            if (subject.IsNone) return null;
            Exclude();
            var model = BuildModel(subject, _liveStage);
            if (model == null) return null;
            Settle(model, 0.3f);
            _live = model;
            _liveSubject = subject;
            _liveBounds = Measure(model);
            _liveRadius = ReachOf(_liveBounds, model.position);
            _liveYaw = 0f;
            int size = Mathf.Clamp((pixels + 63) / 64 * 64, 192, most);
            _liveTexture = new RenderTexture(size, size, 16, RenderTextureFormat.ARGB32)
            {
                name = "CodexLivePhoto",
                filterMode = FilterMode.Bilinear,
                // Many small pixels need fewer samples each: the largest picture stays under 6 MB.
                antiAliasing = size > 384 ? 2 : Mathf.Clamp(QualitySettings.antiAliasing, 2, 4),
            };
            _liveTexture.Create();
            DrawLive();
            return _liveTexture;
        }

        private static Material _liveMaterial;

        /// <summary>What a live picture is laid on the screen with: the camera leaves it premultiplied.</summary>
        public static Material LiveMaterial
        {
            get
            {
                if (_liveMaterial == null) _liveMaterial = new Material(Resources.Load<Shader>("GaliosDenLive")) { hideFlags = HideFlags.HideAndDontSave };
                return _liveMaterial;
            }
        }

        /// <summary>Stops the live photo if it is still <paramref name="mine"/>: another screen may have started its own.</summary>
        public void StopLive(Texture mine)
        {
            if (mine != null && mine == _liveTexture) StopLive();
        }

        /// <summary>No model stands live and no ceremony plays: a page may take the place.</summary>
        public bool LiveIdle => _live == null && _ceremony == null;

        public void StopLive()
        {
            EndCeremony();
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

        /// <summary>How far the model reaches from the axis it turns about.</summary>
        private static float ReachOf(Bounds b, Vector3 axis)
        {
            float x = Mathf.Max(Mathf.Abs(b.min.x - axis.x), Mathf.Abs(b.max.x - axis.x));
            float z = Mathf.Max(Mathf.Abs(b.min.z - axis.z), Mathf.Abs(b.max.z - axis.z));
            return new Vector2(x, z).magnitude;
        }

        private void DrawLive()
        {
            if (!Motion.Reduced) _liveYaw = Mathf.Repeat(_liveYaw + TurnDegreesPerSecond * Time.unscaledDeltaTime, 360f);
            // The shrine has a front: it leans a little to each side instead of turning its back.
            float yaw = _liveSubject.Kind == PhotoKind.Shrine ? 20f * Mathf.Sin(_liveYaw * 2f * Mathf.Deg2Rad) : _liveYaw;
            _live.localRotation = Quaternion.Euler(0f, yaw, 0f);
            // Framed once on the bounds measured unturned, as the upright cylinder the model sweeps as it turns
            // about its own root, so it never breathes in and out of frame nor leaves it.
            var b = _liveBounds;
            var axis = _live.position;
            float radius = _liveRadius;
            var aim = new Vector3(axis.x, b.center.y, axis.z);
            _framePoints.Clear();
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f;
                var round = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                _framePoints.Add(round + Vector3.up * b.extents.y);
                _framePoints.Add(round - Vector3.up * b.extents.y);
            }

            Frame(aim, _framePoints, ViewOf(_liveSubject.Kind));
            Light(_liveSubject);
            Render(_liveTexture, new Rect(0f, 0f, 1f, 1f));
            Unlight();
        }

        // ---------- Shared ----------

        /// <summary>Frees every page and the live photo. What is on screen shows its stand-in and is shot again.</summary>
        public void Release()
        {
            StopLive();
            Unpose(false);
            foreach (var page in _pages) Free(page);
            _pages.Clear();
            _cells.Clear();
            _queue.Clear();
            _again.Clear();
            foreach (var photo in _photos.Values)
            {
                photo.Page = -1;
                photo.Texture = null;
                photo.Ready = false;
                photo.Queued = false;
                photo.Wanted = false;
                if (photo.Views.Count > 0 && !_closing) _again.Add(photo);
            }

            _photos.Clear();
            foreach (var photo in _again)
            {
                _photos[photo.Subject.Key] = photo;
                Queue(photo);
            }

            foreach (var photo in _again) Tell(photo);
            _again.Clear();
        }

        private readonly List<Photo> _again = new List<Photo>();
        private bool _closing;

        private void OnDestroy()
        {
            _closing = true;
            Release();
            if (_finish != null) Destroy(_finish);
            if (_shared == this) _shared = null;
        }

        private Transform BuildModel(PhotoSubject subject, Transform parent)
        {
            var cast = Cast;
            if (cast == null) return null;
            var holder = new GameObject("Photo " + subject.Kind).transform;
            holder.SetParent(parent, false);
            try
            {
                switch (subject.Kind)
                {
                    case PhotoKind.Enemy:
                        cast.Enemy(holder, subject.Enemy);
                        break;
                    case PhotoKind.Gear:
                        // The item on its own, as the shrine and the floor show it: the model, the trim, the material.
                        cast.Heroes.BuildGearProp(holder, subject.Gear);
                        break;
                    case PhotoKind.Shrine:
                        Still(Treasure.Shrine(holder));
                        break;
                    case PhotoKind.Pack:
                        Still(Treasure.Pack(holder, subject.Pack));
                        break;
                    case PhotoKind.Face:
                        cast.Heroes.BuildBust(holder, subject.Spec);
                        break;
                    default:
                        // The founder's look, so only the genes differ between two pictures; Haunted's ghost copies the same face.
                        cast.Heroes.Build(holder, new HeroSpec(subject.HeroClass, subject.Genes, HeroLooks.Default, HeroLooks.Default));
                        break;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Photos] could not build " + subject.Kind + ": " + e.Message);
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

        /// <summary>A still has no light in the air: the interface lays its own glow behind the picture.</summary>
        private static void Still(TreasureModel model) => model.Light.gameObject.SetActive(false);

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
                var drawn = Drawn(r);
                if (!drawn.HasValue) continue;
                if (!any)
                {
                    bounds = drawn.Value;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(drawn.Value);
                }
            }

            return bounds;
        }

        /// <summary>
        /// The box a renderer really draws in. A mesh rewritten every frame (the Gatekeeper's chains,
        /// light and falling pieces) carries a fixed culling box metres wider than the model, so its
        /// vertices are measured instead; null when such a mesh has nothing in it yet.
        /// </summary>
        private static Bounds? Drawn(Renderer r)
        {
            if (!(r is MeshRenderer)) return r.bounds;
            var filter = r.GetComponent<MeshFilter>();
            var mesh = filter != null ? filter.sharedMesh : null;
            if (mesh == null || !mesh.isReadable || mesh.vertexCount > 20000) return r.bounds;
            mesh.GetVertices(_vertices);
            if (_vertices.Count == 0) return null;
            var toWorld = r.transform.localToWorldMatrix;
            var drawn = new Bounds(toWorld.MultiplyPoint3x4(_vertices[0]), Vector3.zero);
            for (int i = 1; i < _vertices.Count; i++) drawn.Encapsulate(toWorld.MultiplyPoint3x4(_vertices[i]));
            return drawn;
        }

        private static readonly List<Vector3> _vertices = new List<Vector3>();

        /// <summary>Frames a box: every corner inside the shot with <see cref="FrameFill"/>'s margin.</summary>
        private void Frame(Bounds b, Vector3 view)
        {
            _framePoints.Clear();
            var e = b.extents;
            for (int i = 0; i < 8; i++)
                _framePoints.Add(new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z));
            Frame(b.center, _framePoints, view);
        }

        /// <summary>
        /// Puts the camera on <paramref name="view"/>'s line through <paramref name="aim"/>, just far enough
        /// that every point (offsets from <paramref name="aim"/>) lands inside the shot. Measured in
        /// perspective, point by point: a camera above a deep group sees its back row higher up the
        /// frame, which a fit on the box's size alone misses (the skeletons touched the top).
        /// </summary>
        private void Frame(Vector3 aim, List<Vector3> points, Vector3 view)
        {
            var forward = -view.normalized;
            var right = Vector3.Cross(Vector3.up, forward).normalized;
            var up = Vector3.Cross(forward, right);
            float tan = Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * FrameFill;
            float distance = _camera.nearClipPlane * 2f;
            foreach (var o in points)
            {
                float depth = Vector3.Dot(o, forward);
                distance = Mathf.Max(distance, Mathf.Abs(Vector3.Dot(o, right)) / tan - depth, Mathf.Abs(Vector3.Dot(o, up)) / tan - depth, _camera.nearClipPlane * 2f - depth);
            }

            _camera.transform.position = aim - forward * distance;
            _camera.transform.rotation = Quaternion.LookRotation(forward, up);
            _key.transform.rotation = _camera.transform.rotation * Quaternion.Euler(28f, 32f, 0f);
        }

        /// <summary>Where a box's corners land in the shot just framed, 0 to 1 from the bottom left.</summary>
        private Rect Landed(Bounds b)
        {
            _camera.aspect = 1f;
            float xMin = 1f, yMin = 1f, xMax = 0f, yMax = 0f;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                var v = _camera.WorldToViewportPoint(corner);
                xMin = Mathf.Min(xMin, v.x);
                xMax = Mathf.Max(xMax, v.x);
                yMin = Mathf.Min(yMin, v.y);
                yMax = Mathf.Max(yMax, v.y);
            }

            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private void Render(RenderTexture target, Rect viewport, float aspect = 1f)
        {
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            _camera.targetTexture = target;
            _camera.rect = viewport;
            _camera.aspect = aspect;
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
