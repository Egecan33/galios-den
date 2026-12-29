using System;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Game.Art;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Challenges;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Fx;
using GaliosDen.Game.Platform;
using GaliosDen.Game.UI;
using GaliosDen.Game.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace GaliosDen.Game.Flow
{
    /// <summary>Everything the director talks to, built once by <see cref="GameBootstrap"/>.</summary>
    public sealed class GameContext
    {
        public GameArt Art;
        public LaunchOptions Options;
        public SaveService Saves;
        public Progression Progression;
        public SoundBank Sound;
        public TimeFx Time;
        public FrameStats Frames;
        public CameraRig Camera;
        public FxFactory Fx;
        public CastBuilder Cast;
        public DungeonView Dungeon;
        public HeroView Hero;
        public UiContext Ui;
        public HudView Hud;
        public RingView Ring;
        public PopupLayer Popups;
        public HallScreen Hall;
        public HeirPickerView Picker;
        public RunSummaryView Summary;
        public SettingsSheet Settings;
        public HouseNameSheet HouseName;
        public CreditsView Credits;
        public SceneView Scene;
        public GateView Gate;
        public EventCardView Events;
        public SpeechPlate Speech;
        public PauseView Pause;
        public ShareSheet Share;
        public Fader Fader;
        public SidewaysCard Sideways;

        /// <summary>The focus ring: every menu without a pointer.</summary>
        public MenuFocus Focus;

        /// <summary>The "DEV" mark of developer mode; null in the plain game.</summary>
        public TMPro.TextMeshProUGUI DevMark;
    }

    /// <summary>
    /// Composition root. The scene holds this one object; camera, light, world,
    /// audio and every screen are created here in code, so nothing depends on
    /// hand-wired scene references.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private GameArt art;

        /// <summary>The live context, for PlayMode tests and the gallery.</summary>
        public static GameContext Current { get; private set; }

        /// <summary>Test hook: runs on the family after it loads and before the Hall is built around it.</summary>
        public static Action<Progression> PrepareFamily { get; set; }

        private void Awake()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Application.targetFrameRate = -1; // let requestAnimationFrame pace the game
#else
            Application.targetFrameRate = 60;
#endif
            QualitySettings.vSyncCount = 0;
            Time.maximumDeltaTime = 0.1f; // a hitch slows the game instead of skipping a timing window
            QualitySettings.pixelLightCount = GfxDiagnostics.PixelLights; // GfxDiagnostics.Apply may lower it again for oldlights
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.antiAliasing = GraphicsQuality.StandardSamples; // GraphicsQuality raises it on High

            if (art == null) art = Resources.Load<GameArt>("GameArt");
            if (art == null)
            {
                Debug.LogError("Galio's Den: GameArt asset missing. Run the menu item Galio's Den/Set Up Project.");
                enabled = false;
                return;
            }

            var options = LaunchOptions.Read();
            // ?gfx= switches graphics suspects off for this session only (a diagnostic for one phone's glitch).
            GfxDiagnostics.Apply(options.Gfx);
            var context = new GameContext { Art = art, Options = options, Saves = new SaveService(options.SaveSlot) };
            // Developer mode (?dev=1): its own slot only; "fresh" wipes that slot and builds the developer house again.
            if (options.Dev && options.DevFresh) context.Saves.EraseAll();
            var saved = context.Options.Fresh ? null : context.Saves.Load();
            // The language: the launch option for this session, else the saved one, else (once) the device's.
            // A new family is founded in it, so its founder and house suggestion come from that name pack.
            string forced = context.Options.Language;
            // A device language the text is not offered in starts the family in English.
            string device = context.Options.UseDeviceLanguage ? LocTables.TextLanguage(DeviceLanguage.Code) : null;
            bool devBuilt = false;
            if (options.Dev && saved == null)
            {
                saved = DevHouse.Build(context.Options.Seed ?? DevHouse.DefaultSeed, forced ?? device, options.DevPreset);
                devBuilt = true;
            }

            // The half-built house (?dev=2) keeps the finite purse it was built with.
            if (options.Dev) saved.BottomlessPurse = options.DevPreset == DevPreset.Maxed;
            bool founding = saved == null;
            context.Progression = saved
                ?? Progression.NewGame(context.Options.Seed.HasValue ? new SeededRandom(context.Options.Seed.Value) : SeededRandom.FromTime(), forced ?? device);
            bool resolved = false;
            if (forced != null)
            {
                context.Progression.UseLanguageForSession(forced);
            }
            else if (device != null && context.Progression.NeedsLanguage)
            {
                context.Progression.Language = device;
                resolved = true;
            }

            // The text follows the same choice, and changes with it at once (everything on screen redraws).
            LocTables.Load();
            Loc.Use(context.Progression.Language);
            context.Progression.LanguageChanged += Loc.Use;
            // The loading page's language follows the player's house; developer mode leaves it alone.
            if (!options.Dev)
            {
                WebBridge.RememberLanguage(Loc.Language);
                context.Progression.LanguageChanged += WebBridge.RememberLanguage;
            }

            if (founding && WebBridge.PrefersReducedMotion) context.Progression.ReducedMotion = true;
            if (context.Options.Stock && context.Options.Fresh) PlaytestStock.Apply(context.Progression, context.Options.Seed ?? 7);
            if (context.Options.House > 0 && context.Options.Fresh) BigHouse.Grow(context.Progression, context.Options.House, (int)(context.Options.Seed ?? 7));
            if ((founding || resolved || devBuilt) && !context.Options.Fresh) context.Saves.Save(context.Progression);
            PrepareFamily?.Invoke(context.Progression);
            GraphicsQuality.Choose((GraphicsChoice)context.Progression.Graphics);
            Current = context;

            var services = new GameObject("Services");
            context.Sound = services.AddComponent<SoundBank>();
            context.Sound.Initialise(context.Progression.Muted || context.Options.Muted);
            context.Time = services.AddComponent<TimeFx>();
            context.Time.BaseScale = context.Options.Speed;
            context.Frames = services.AddComponent<FrameStats>();

            context.Camera = CreateCamera();
            CreateLight();

            var world = new GameObject("World").transform;
            var fxRoot = new GameObject("Fx").transform;
            fxRoot.SetParent(world, false);
            context.Fx = new FxFactory(art, fxRoot);
            var kit = new ModelKit(art);
            context.Cast = new CastBuilder(kit);
            context.Dungeon = new GameObject("Dungeon").AddComponent<DungeonView>();
            context.Dungeon.transform.SetParent(world, false);
            context.Dungeon.Initialise(kit, context.Fx);
            context.Hero = new HeroView(context.Cast, context.Fx);
            context.Hero.Mover.SetParent(world, false);
            context.Camera.target = context.Hero.Mover;

            BuildInterface(context);

            if (context.Options.Lab)
            {
                gameObject.AddComponent<Challenges.Lab.ChallengeLab>().Initialise(context);
                return;
            }

            var director = gameObject.AddComponent<GameDirector>();
            director.Initialise(context, founding && !context.Options.Fresh);
        }

        private static CameraRig CreateCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Fog;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 60f;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            go.AddComponent<AudioListener>();
            // Edge smoothing when the scene's target turns out to have no MSAA (added before any sense pass, so it runs first).
            go.AddComponent<Platform.SceneAntialias>();
            var rig = go.AddComponent<CameraRig>();
            // On High: the key light's shadow and the picture's last pass.
            go.AddComponent<SceneLook>();
            return rig;
        }

        private static void CreateLight()
        {
            var go = new GameObject("Moonlight");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.78f, 0.74f, 0.95f);
            light.intensity = 0.85f;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            go.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.25f, 0.22f, 0.32f);
        }

        private static void BuildInterface(GameContext context)
        {
            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            events.AddComponent<StandaloneInputModule>();

            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            canvasGo.AddComponent<GraphicRaycaster>();
            canvasGo.AddComponent<ScalerFit>().Bind(scaler);

            var ui = new UiKit(context.Art.font, context.Art.fontOutline);
            var type = new TypeKit(Resources.Load<TypeArt>("TypeArt"), context.Art.font);
            // With the letters of the language, so names in their true spelling never hitch a first frame.
            type.Prewarm(Languages.Get(context.Progression.Language).Letters);
            // The challenges' carved lettering (verb pills, judgements, the stagger) in the display face.
            if (type.HasFamilies) Draw.DisplayFont = type.Display;
            if (type.HasFamilies) Draw.TextFont = type.UiSemi;
            UiArt.Build();
            var chrome = new Chrome(type);
            var root = canvasGo.transform;

            context.Ring = RingView.Create(ui, root);
            context.Popups = PopupLayer.Create(ui, type, root, context.Camera.Camera);
            var overlay = UiKit.Stretch(root, "Overlay");
            SafeAreaFitter.Fit(overlay); // sheets, lesson cards and toasts stay clear of the notch; their scrims bleed back out
            context.Ui = new UiContext(chrome, overlay);
            context.Hud = HudView.Create(context.Ui, root);
            context.Hall = HallScreen.Create(context.Ui, root);
            context.Gate = GateView.Create(context.Ui, root);
            context.Events = EventCardView.Create(context.Ui, root);
            context.Speech = SpeechPlate.Create(context.Ui, root);
            context.Speech.Frozen = () => context.Time.Stopped;
            context.Picker = HeirPickerView.Create(context.Ui, root);
            context.Summary = RunSummaryView.Create(context.Ui, root);
            context.Pause = PauseView.Create(context.Ui, root);
            context.Credits = CreditsView.Create(context.Ui, root);
            context.Scene = SceneView.Create(context.Ui, root);
            overlay.SetAsLastSibling();
            UiKit.SubCanvas(overlay, true);
            UiKit.KeepDrawn(overlay);
            context.Settings = SettingsSheet.Create(context.Ui);
            context.Share = ShareSheet.Create(context.Ui);
            context.HouseName = HouseNameSheet.Create(context.Ui);
            context.Focus = MenuFocus.Create(root);
            context.Fader = Fader.Create(root);
            SideShade.Create(root); // under the vignette and every screen; asleep up to 21:9
            context.Sideways = SidewaysCard.Create(context.Ui, root);
            if (context.Options.Dev) context.DevMark = DevMark.Create(ui, root, context.Options.DevPreset);
        }
    }

    /// <summary>
    /// Keeps the portrait layout inside any window: match width on tall
    /// screens, height on wide ones. On a phone the window is the safe area,
    /// so the 1080 x 1920 layout never reaches under a notch or cutout
    /// (<see cref="SafeArea.Fit"/>).
    /// </summary>
    public sealed class ScalerFit : MonoBehaviour
    {
        private CanvasScaler _scaler;
        private Vector2 _screen;
        private Rect _safe;

        public void Bind(CanvasScaler scaler) => _scaler = scaler;

        private Canvas _canvas;

        private void Update()
        {
            if (_canvas == null) _canvas = GetComponent<Canvas>();
            var safe = SafeArea.Read(_canvas, out var screen);
            if ((screen == _screen && safe == _safe) || _scaler == null) return;
            _screen = screen;
            _safe = safe;
            SafeArea.Fit(safe, screen, out float match, out var reference);
            _scaler.matchWidthOrHeight = match;
            _scaler.referenceResolution = reference;
        }
    }
}
