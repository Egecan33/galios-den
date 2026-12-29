using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using GaliosDen.Core.Locale;
using UnityEngine;

namespace GaliosDen.Game.Platform
{
    /// <summary>The device's language as one of the game's.</summary>
    public static class DeviceLanguage
    {
        /// <summary>
        /// The code for <see cref="Application.systemLanguage"/> (in a browser
        /// Unity fills it from the page's language): one of the seven of
        /// <see cref="Languages"/>, English for any other.
        /// </summary>
        public static string Code => CodeFor(Application.systemLanguage);

        public static string CodeFor(SystemLanguage language)
        {
            switch (language)
            {
                case SystemLanguage.Turkish: return Languages.Turkish;
                case SystemLanguage.German: return Languages.German;
                case SystemLanguage.French: return Languages.French;
                case SystemLanguage.Spanish: return Languages.Spanish;
                case SystemLanguage.Italian: return Languages.Italian;
                case SystemLanguage.Portuguese: return Languages.Portuguese;
                default: return Languages.English;
            }
        }
    }

    /// <summary>
    /// The page around the WebGL build: reads the query string and
    /// prefers-reduced-motion, and publishes a small state object as
    /// <c>window.galiosDen</c> so automated playtests can read the game.
    /// Outside WebGL it falls back to command-line arguments, and a phone
    /// build made for the stores takes no switches at all.
    /// </summary>
    public static class WebBridge
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern string GaliosDen_Query();
        [DllImport("__Internal")] private static extern int GaliosDen_PrefersReducedMotion();
        [DllImport("__Internal")] private static extern void GaliosDen_Publish(string json);
        [DllImport("__Internal")] private static extern void GaliosDen_RunEnded(string json);
        [DllImport("__Internal")] private static extern int GaliosDen_TouchFirst();
        [DllImport("__Internal")] private static extern int GaliosDen_PageHeight();
        [DllImport("__Internal")] private static extern string GaliosDen_Prompt(string title, string current);
        [DllImport("__Internal")] private static extern void GaliosDen_WatchPage(Action hidden, Action shown);
        [DllImport("__Internal")] private static extern void GaliosDen_RememberLanguage(string code);
#endif

        /// <summary>
        /// Keeps the text language where the page can read it before the game
        /// loads (localStorage <c>galiosden.lang</c>), so the next loading
        /// screen speaks it too. Nothing off the web.
        /// </summary>
        public static void RememberLanguage(string code)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            GaliosDen_RememberLanguage(code ?? string.Empty);
#endif
        }

        private static bool _watching;

        /// <summary>
        /// Raised when the page is hidden or goes away (visibilitychange to
        /// hidden, pagehide): pause and write the saves now. The sound is
        /// already off when it is raised, and the page then flushes the saves
        /// to IndexedDB. Never raised off the web.
        /// </summary>
        public static event Action PageHidden;

        /// <summary>Starts listening for the page going away and coming back (once; nothing off the web).</summary>
        public static void WatchPage()
        {
            if (_watching) return;
            _watching = true;
#if UNITY_WEBGL && !UNITY_EDITOR
            GaliosDen_WatchPage(OnPageHidden, OnPageShown);
#endif
        }

        [AOT.MonoPInvokeCallback(typeof(Action))]
        private static void OnPageHidden()
        {
            Phone.OnPageHidden(true);
            try
            {
                PageHidden?.Invoke();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Galio's Den: saving as the page went away failed. " + exception.Message);
            }
        }

        /// <summary>The page is on screen again: the sound comes back. A fight stays on its pause sheet until the player resumes it.</summary>
        [AOT.MonoPInvokeCallback(typeof(Action))]
        private static void OnPageShown() => Phone.OnPageHidden(false);

        /// <summary>Test hook: what the page does when it is hidden.</summary>
        public static void SimulatePageHidden() => OnPageHidden();

        /// <summary>Test hook: what the page does when it is shown again.</summary>
        public static void SimulatePageShown() => OnPageShown();

        /// <summary>
        /// Test hook: stands in for the page's text prompt. When set,
        /// <see cref="UsesPrompt"/> is true and <see cref="Prompt"/> returns
        /// what it returns (null for "cancelled").
        /// </summary>
        public static Func<string, string, string> PromptOverride { get; set; }

        /// <summary>Test hook: what <see cref="TouchFirst"/> answers instead of asking the page.</summary>
        public static bool? TouchFirstOverride { get; set; }

        /// <summary>
        /// True on a touch-first device in a browser (a phone or tablet: a
        /// coarse pointer and no hover). Unity's soft keyboard is unreliable
        /// there, so text is asked for with the page's own prompt instead.
        /// </summary>
        public static bool TouchFirst
        {
            get
            {
                if (TouchFirstOverride.HasValue) return TouchFirstOverride.Value;
#if UNITY_WEBGL && !UNITY_EDITOR
                return GaliosDen_TouchFirst() == 1;
#else
                return false;
#endif
            }
        }

        /// <summary>The game's height in the page's own pixels (not the screen's finer ones); 0 off the web.</summary>
        public static int PageHeight
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return GaliosDen_PageHeight();
#else
                return 0;
#endif
            }
        }

        /// <summary>Whether text should be asked for with <see cref="Prompt"/> instead of an input field.</summary>
        public static bool UsesPrompt => PromptOverride != null || TouchFirst;

        /// <summary>
        /// Asks the player for a line of text with the page's prompt, showing
        /// <paramref name="current"/> ready to edit. Null when the player
        /// cancels, and always null off the web (use an input field there).
        /// </summary>
        public static string Prompt(string title, string current)
        {
            if (PromptOverride != null) return PromptOverride(title, current);
#if UNITY_WEBGL && !UNITY_EDITOR
            return GaliosDen_Prompt(Core.Locale.Loc.Translate(title ?? string.Empty), current ?? string.Empty);
#else
            return null;
#endif
        }

        public static bool PrefersReducedMotion
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return GaliosDen_PrefersReducedMotion() == 1;
#else
                return false;
#endif
            }
        }

        /// <summary>The last published state, for tests and the editor.</summary>
        public static string LastState { get; private set; } = "{}";

        public static void Publish(string json)
        {
            LastState = json;
#if UNITY_WEBGL && !UNITY_EDITOR
            GaliosDen_Publish(json);
#endif
        }

        /// <summary>Tells the page that a descent ended (a <see cref="Core.Live.DescentNote"/>), for the day's totals. Nothing off the web.</summary>
        public static void RunEnded(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            GaliosDen_RunEnded(json);
#endif
        }

        /// <summary>Query parameters (<c>?seed=7&amp;autopilot=human</c>), or <c>-gd-key value</c> arguments off the web.</summary>
        public static Dictionary<string, string> Parameters()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return ParseQuery(GaliosDen_Query());
#elif (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            // A store build has no URL and listens to no switches; a development build still takes them (adb, an Xcode scheme).
            return ParseArguments(Debug.isDebugBuild ? Environment.GetCommandLineArgs() : null);
#else
            return ParseArguments(Environment.GetCommandLineArgs());
#endif
        }

        /// <summary>A URL's query string (with or without the leading '?') as key and value pairs; null or empty gives none.</summary>
        public static Dictionary<string, string> ParseQuery(string query)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(query)) return result;
            foreach (var pair in query.TrimStart('?').Split('&'))
            {
                if (pair.Length == 0) continue;
                int eq = pair.IndexOf('=');
                string key = Uri.UnescapeDataString(eq < 0 ? pair : pair.Substring(0, eq));
                string value = eq < 0 ? "1" : Uri.UnescapeDataString(pair.Substring(eq + 1));
                result[key] = value;
            }

            return result;
        }

        /// <summary>Command-line switches of the form <c>-gd-key value</c> (a bare switch reads as "1"); null gives none.</summary>
        public static Dictionary<string, string> ParseArguments(string[] args)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (args == null) return result;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == null || !args[i].StartsWith("-gd-", StringComparison.Ordinal)) continue;
                string key = args[i].Substring(4);
                result[key] = i + 1 < args.Length && args[i + 1] != null && !args[i + 1].StartsWith("-", StringComparison.Ordinal) ? args[i + 1] : "1";
            }

            return result;
        }
    }

    /// <summary>
    /// Launch switches for playtests and the attract mode. URL options:
    /// <c>seed</c>, <c>autopilot</c>, <c>speed</c>, <c>fresh</c>, <c>lang</c>,
    /// <c>naming</c>, <c>scenes</c>, <c>blight</c>, <c>pact</c>, <c>event</c>, <c>genes</c>,
    /// <c>hallgenes</c>, <c>mode</c>, <c>menusenses</c>, <c>stock</c>,
    /// <c>lab</c> (with <c>pick</c> and <c>depth</c>), <c>dev</c> (developer
    /// mode in a save of its own, see <see cref="Dev"/>), and
    /// <c>gfx</c>: comma-separated graphics diagnostics, each switching one
    /// suspect off for the session (<c>nopost</c> no full-screen passes,
    /// <c>noadd</c> no per-pixel added lights, <c>noinst</c> no GPU instancing,
    /// <c>noaa</c> no MSAA, <c>nofog</c> no fog, <c>dpr1</c> canvas at device
    /// pixel ratio 1, <c>safe</c> all of these) and <c>info</c>, a line of
    /// graphics facts on top; it works with the saved game and is never saved.
    /// </summary>
    public sealed class LaunchOptions
    {
        public ulong? Seed { get; private set; }

        /// <summary>null, "human" or "perfect".</summary>
        public string Autopilot { get; private set; }

        public float Speed { get; private set; } = 1f;

        /// <summary>Starts from an empty save and never writes one: for playtests that must not touch a real save.</summary>
        public bool Fresh { get; private set; }

        /// <summary>Opens the Challenge Lab instead of the game (<c>?lab=1</c>).</summary>
        public bool Lab { get; private set; }

        /// <summary>The lab's first challenge: a pattern, chain, stagger or minigame name, or "all" to play each once (<c>?pick=Sigil</c>).</summary>
        public string LabPick { get; private set; }

        /// <summary>The lab's depth (<c>?depth=7</c>).</summary>
        public int LabDepth { get; private set; } = 1;

        /// <summary>Comma-separated gene names for the lab's heir (<c>?genes=Colorblind,Seasick</c>).</summary>
        public string LabGenes { get; private set; }

        /// <summary>
        /// Forces the game language for this session (<c>?lang=tr</c>): one
        /// of the codes of <see cref="Languages"/>, or null to use the saved
        /// one. The save keeps its own choice.
        /// </summary>
        public string Language { get; private set; }

        /// <summary>
        /// The language a family with none yet starts in: English on every
        /// device, and the naming sheet offers the others. Null for options
        /// made by <see cref="Create"/>, so tests name their heirs from the
        /// classic pack.
        /// </summary>
        public string FirstLanguage { get; private set; } = Languages.English;

        /// <summary>
        /// The switch for the "Name your house" sheet: when on, a family
        /// whose house was never named is asked for its name on entering the
        /// Hall. On for players (<c>?naming=0</c> turns it off); off for
        /// options made by <see cref="Create"/> unless the test asks, so
        /// tests that start from a fresh save are not stopped by the sheet.
        /// The autopilot never sees the sheet either way.
        /// </summary>
        public bool NameHouse { get; private set; } = true;

        /// <summary>
        /// The short scenes of the story (the opening, and one after each of
        /// the two last bosses). On for players (<c>?scenes=0</c> turns them
        /// off); off for options made by <see cref="Create"/> unless the test
        /// asks. The autopilot never sees one, and the opening also needs
        /// <see cref="NameHouse"/>, whose sheet it hands over to.
        /// </summary>
        public bool Scenes { get; private set; } = true;

        /// <summary>
        /// A separate save for this session, by name (see <see cref="SaveService"/>);
        /// null is the player's own. Only <see cref="Create"/> sets it: tests
        /// that load and save use a slot of their own.
        /// </summary>
        public string SaveSlot { get; private set; }

        /// <summary>The save slot of developer mode: its own keys, never the player's.</summary>
        public const string DevSlot = "dev";

        /// <summary>
        /// Developer mode (<c>?dev=1</c>, <c>-gd-dev</c> off the web): the
        /// developer house (<see cref="GaliosDen.Core.Meta.DevHouse"/>) with
        /// everything open and a bottomless purse, kept in <see cref="DevSlot"/>
        /// so the player's own house is never read or written, and a small
        /// DEV mark on screen. It persists between visits.
        /// </summary>
        public bool Dev { get; private set; }

        /// <summary>The save slot of the half-built developer house (<c>?dev=2</c>): apart from the player's and from <see cref="DevSlot"/>.</summary>
        public const string HalfDevSlot = "dev2";

        /// <summary>
        /// Which developer house <see cref="Dev"/> builds: <c>?dev=2</c> the
        /// half-built one (finite purse, <see cref="HalfDevSlot"/>), any other
        /// <c>dev</c> value the house with everything open.
        /// </summary>
        public GaliosDen.Core.Meta.DevPreset DevPreset { get; private set; } = GaliosDen.Core.Meta.DevPreset.Maxed;

        /// <summary>
        /// With <see cref="Dev"/>, <c>fresh</c> builds the developer house
        /// again (its slot is wiped first) and then saves as usual, instead of
        /// the plain game's "never save".
        /// </summary>
        public bool DevFresh { get; private set; }

        /// <summary>A pact for every run (<c>?blight=12</c>, the standard pact for that Blight), never saved.</summary>
        public int? Blight { get; private set; }

        /// <summary>Exact pact conditions (<c>?pact=WhettedFangs:2,Hourglass:1</c>); wins over <see cref="Blight"/>.</summary>
        public string Pact { get; private set; }

        /// <summary>The playtest pact these options ask for, or null.</summary>
        public GaliosDen.Core.Meta.Pact PlaytestPact =>
            !string.IsNullOrEmpty(Pact) ? GaliosDen.Core.Meta.Pact.Parse(Pact)
            : Blight.HasValue ? GaliosDen.Core.Meta.PactRules.Standard(Blight.Value) : null;

        /// <summary>The same options with a playtest pact (tests).</summary>
        public LaunchOptions WithPact(int? blight, string pact = null)
        {
            Blight = blight;
            Pact = pact;
            return this;
        }

        /// <summary>A den event dealt after the first fight of every floor (<c>?event=TitheBowl</c>): a playtest switch.</summary>
        public string Event { get; set; }

        /// <summary>
        /// A test switch (<c>?shiny=Rare</c>, any rarity; <c>?shiny=1</c> is Rare): on entering the Hall the
        /// family receives a shiny weapon of that rarity and a plain copy of the same base, to see them side by side.
        /// </summary>
        public string Shiny { get; set; }

        /// <summary>Comma-separated gene names given to the heir of every run (<c>?genes=Gambler,Grudge</c>): a playtest switch.</summary>
        public string Genes { get; set; }

        /// <summary>With <see cref="Genes"/>, the heir by the Hall's fire and the child highlighted in the picker wear them too (<c>?hallgenes=1</c>): a playtest switch for looking at a gene at home.</summary>
        public bool HallGenes { get; set; }

        /// <summary>
        /// A fresh family that has been down a while (<c>?fresh&amp;stock=1</c>):
        /// every boss but the secret one beaten, curses and the pact open, part
        /// of the manor built, gear in the satchel. A playtest switch for
        /// reaching the late screens; it only ever acts on a fresh family.
        /// </summary>
        public bool Stock { get; set; }

        /// <summary>
        /// A fresh family grown to this many generations (<c>?fresh&amp;house=12</c>):
        /// a big house with many alive and a cousin of a cadet branch, to look
        /// at the family tree and the picker at scale (see <see cref="GaliosDen.Core.Meta.BigHouse"/>).
        /// A playtest switch; only on a fresh family, 2 to 24.
        /// </summary>
        public int House { get; set; }

        /// <summary>Starts with the game's sound off for this visit, saved setting untouched (<c>?muted=1</c>): a playtest switch for the sound games' "sound is off" line.</summary>
        public bool Muted { get; set; }

        /// <summary>The mode the autopilot descends in (<c>?mode=BossRush</c>), if the family has it: a playtest switch.</summary>
        public string Mode { get; set; }

        /// <summary>
        /// Graphics suspects switched off for this session, to hunt a glitch on
        /// one device (<c>?gfx=nopost,noadd,noinst,noaa,nofog,dpr1</c>, <c>safe</c>
        /// for all of them, <c>info</c> for a line of graphics facts on top; see
        /// <see cref="GfxSwitches"/>). Works with a normal saved game and is never saved.
        /// </summary>
        public GfxSwitch Gfx { get; set; }

        /// <summary>
        /// The autopilot plays with the lesson cards on and reads each for <see cref="GaliosDen.Game.UI.LessonCard.AutoRead"/>
        /// seconds (<c>?autopilot=human&amp;lessons=1</c>): a playtest switch for timing the lessons a new player meets.
        /// </summary>
        public bool Lessons { get; set; }

        /// <summary>
        /// A local copy of the online server for this session (<c>?boards=http://127.0.0.1:8787</c>);
        /// only an address on this machine is taken (<see cref="OnlineConfig.IsLocal"/>),
        /// or <see cref="OnlineConfig.Live"/> to let a locally served page use the players' server.
        /// </summary>
        public string BoardsUrl { get; set; }

        /// <summary>Set by tests before the scene loads; wins over the URL.</summary>
        public static LaunchOptions Override { get; set; }

        /// <summary>Options for the Challenge Lab; <paramref name="autopilot"/> is null, "perfect", "human" or "novice".</summary>
        public static LaunchOptions CreateLab(string pick, int depth = 1, string genes = null, string autopilot = null, float speed = 1f, ulong? seed = null) =>
            new LaunchOptions
            {
                Lab = true, LabPick = pick, LabDepth = Mathf.Max(1, depth), LabGenes = genes, Autopilot = autopilot, Speed = speed, Seed = seed, Fresh = true,
                FirstLanguage = null, NameHouse = false, Scenes = false,
            };

        /// <summary>
        /// Options for tests and playtests. <paramref name="nameHouse"/> opens
        /// the "Name your house" sheet on a new family (off by default here);
        /// <paramref name="language"/> forces the session's language, and
        /// without one the family keeps the classic name pack. With
        /// <paramref name="fresh"/> off the family loads from and saves to
        /// <paramref name="saveSlot"/>. <paramref name="scenes"/> lets the story's
        /// scenes play when they are due (off by default here).
        /// </summary>
        public static LaunchOptions Create(string autopilot, float speed = 1f, ulong? seed = null, bool fresh = true, bool nameHouse = false, string language = null,
            string saveSlot = null, bool scenes = false) =>
            new LaunchOptions
            {
                Autopilot = autopilot, Speed = speed, Seed = seed, Fresh = fresh, NameHouse = nameHouse, FirstLanguage = null, SaveSlot = saveSlot, Scenes = scenes,
                Language = Languages.IsSupported(language) ? Languages.Normalize(language) : null,
            };

        public static LaunchOptions Read() => Override ?? From(WebBridge.Parameters());

        /// <summary>Options from key and value pairs; none (no URL, no arguments) gives the plain game.</summary>
        public static LaunchOptions From(IDictionary<string, string> parameters)
        {
            var options = new LaunchOptions();
            if (parameters == null || parameters.Count == 0) return options;
            var p = parameters;
            if (p.TryGetValue("seed", out var seed) && ulong.TryParse(seed, out var s)) options.Seed = s;
            if (p.TryGetValue("autopilot", out var pilot)) options.Autopilot = pilot.ToLowerInvariant();
            if (p.TryGetValue("speed", out var speed) && float.TryParse(speed, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var f))
            {
                options.Speed = Mathf.Clamp(f, 0.25f, 8f);
            }

            options.Fresh = p.ContainsKey("fresh");
            if (p.TryGetValue("lang", out var lang) && Languages.IsSupported(lang)) options.Language = Languages.Normalize(lang);
            if (p.TryGetValue("naming", out var naming) && (naming == "0" || naming == "false")) options.NameHouse = false;
            if (p.TryGetValue("scenes", out var scenes) && (scenes == "0" || scenes == "false")) options.Scenes = false;
            if (p.TryGetValue("blight", out var blight) && int.TryParse(blight, out var b)) options.Blight = Mathf.Clamp(b, 0, GaliosDen.Core.Meta.PactCatalog.MaxBlight);
            if (p.TryGetValue("pact", out var pact)) options.Pact = pact;
            if (p.TryGetValue("event", out var denEvent)) options.Event = denEvent;
            if (p.TryGetValue("shiny", out var shiny) && shiny != "0" && shiny != "false") options.Shiny = shiny;
            if (p.TryGetValue("genes", out var genes)) options.Genes = genes;
            if (p.TryGetValue("hallgenes", out var hallGenes) && hallGenes != "0" && hallGenes != "false") options.HallGenes = true;
            if (p.TryGetValue("mode", out var mode)) options.Mode = mode;
            if (p.TryGetValue("gfx", out var gfx)) options.Gfx = GfxSwitches.Parse(gfx);
            // ?menusenses=fight: the menus keep a fight's full blur, to compare (a playtest switch).
            if (p.TryGetValue("menusenses", out var menuSenses) && menuSenses == "fight") GaliosDen.Game.Challenges.HeirSenses.MenuBlurShare = 1f;
            if (p.TryGetValue("stock", out var stock) && stock != "0" && stock != "false") options.Stock = true;
            if (p.TryGetValue("house", out var house) && int.TryParse(house, out var h)) options.House = Mathf.Clamp(h, 2, 24);
            if (p.TryGetValue("muted", out var muted) && muted != "0" && muted != "false") options.Muted = true;
            if (p.TryGetValue("lessons", out var lessons) && lessons != "0" && lessons != "false") options.Lessons = true;
            if (p.TryGetValue("boards", out var boards) && (boards == OnlineConfig.Live || OnlineConfig.IsLocal(boards))) options.BoardsUrl = boards;
            if (p.TryGetValue("lab", out var lab) && lab != "0" && lab != "false")
            {
                options.Lab = true;
                options.Fresh = true;
                if (p.TryGetValue("pick", out var pick)) options.LabPick = pick;
                if (p.TryGetValue("depth", out var depth) && int.TryParse(depth, out var d)) options.LabDepth = Mathf.Clamp(d, 1, 30);
                options.LabGenes = options.Genes;
            }
            else if (p.TryGetValue("dev", out var dev) && dev != "0" && dev != "false")
            {
                // Developer mode: its own save slot; "fresh" rebuilds the developer house there instead of never saving.
                options.Dev = true;
                options.DevPreset = dev.Trim() == "2" ? GaliosDen.Core.Meta.DevPreset.Half : GaliosDen.Core.Meta.DevPreset.Maxed;
                options.SaveSlot = options.DevPreset == GaliosDen.Core.Meta.DevPreset.Half ? HalfDevSlot : DevSlot;
                options.DevFresh = options.Fresh;
                options.Fresh = false;
            }

            return options;
        }
    }
}
