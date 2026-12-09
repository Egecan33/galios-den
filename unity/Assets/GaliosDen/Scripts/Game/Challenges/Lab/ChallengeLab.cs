using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Flow;
using GaliosDen.Game.UI;
using GaliosDen.Game.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Lab
{
    /// <summary>What one lab play produced, for the panel and the tests.</summary>
    public sealed class LabResult
    {
        public string Name;
        public int Verdicts;
        public int Judged;
        public bool Finished;
        public StrikeJudgement Last;
    }

    /// <summary>
    /// The Challenge Lab (<c>?lab=1</c>): the real world, hero, enemy, rooms and
    /// views, with a panel to pick any pattern, chain, stagger or minigame, the
    /// depth, the heir's genes and who plays (you or the autopilot). URL keys:
    /// <c>pick</c> (a name or <c>all</c>), <c>depth</c>, <c>genes</c>
    /// (comma-separated, or <c>all</c>), <c>autopilot</c>, <c>speed</c>, <c>seed</c>.
    /// Keys: PageUp/PageDown pick, Enter plays, R runs everything, 0-3 pilot.
    /// </summary>
    public sealed class ChallengeLab : MonoBehaviour
    {
        private static readonly string[] PilotNames = { "YOU", "PERFECT", "HUMAN", "NOVICE" };

        private readonly List<GeneId> _genes = new List<GeneId>();
        private readonly List<LabResult> _results = new List<LabResult>();
        private readonly List<Image> _geneChips = new List<Image>();
        private GameContext _c;
        private UiKit _ui;
        private EnemyView _enemy;
        private ulong _seed;
        private int _index;
        private int _depth = 1;
        private int _pilot;
        private bool _runAll;
        private bool _busy;
        private LabResult _current;
        private TextMeshProUGUI _pickLabel;
        private TextMeshProUGUI _depthLabel;
        private TextMeshProUGUI _pilotLabel;
        private TextMeshProUGUI _status;
        private RectTransform _genePanel;

        public static ChallengeLab Current { get; private set; }

        public ChallengePresenter Presenter { get; private set; }

        public IReadOnlyList<LabResult> Results => _results;

        /// <summary>True while a challenge (or a run through all of them) is playing.</summary>
        public bool Busy => _busy;

        /// <summary>Set once a run through every entry has finished.</summary>
        public bool RanAll { get; private set; }

        public LabEntry Selected => LabCatalog.All[_index];

        public void Initialise(GameContext context)
        {
            _c = context;
            Current = this;
            var options = context.Options;
            _seed = options.Seed ?? (ulong)System.DateTime.UtcNow.Ticks;
            _depth = Mathf.Max(1, options.LabDepth);
            _genes.AddRange(LabProfile.Parse(options.LabGenes));
            _pilot = PilotIndex(options.Autopilot);
            string pick = options.LabPick;
            _runAll = string.Equals(pick, "all", System.StringComparison.OrdinalIgnoreCase);
            _index = Mathf.Max(0, LabCatalog.IndexOf(pick));

            StageWorld();
            _ui = new UiKit(context.Art.font, context.Art.fontOutline);
            Presenter = ChallengePresenter.Create(_ui, context.Camera.Camera);
            Presenter.Judged += OnJudged;
            BuildPanel();
            Refresh();

            if (_runAll) StartCoroutine(RunAll());
            else if (!string.IsNullOrEmpty(pick) && _pilot > 0) Play();
        }

        // ---------- The world ----------

        private void StageWorld()
        {
            _c.Hall.Hide();
            _c.Picker.Hide();
            _c.Summary.Hide();
            _c.Settings.Close();
            _c.Dungeon.Hall.Hide(true);
            _c.Gate.Hide();
            _c.Pause.Hide();
            _c.Ring.Hide();
            _c.Hud.gameObject.SetActive(false);
            _c.Fader.SetBlack(0f);
            _c.Dungeon.SetBiome(FloorThemeBiome(_depth), _depth, true);
            // The floor's music, as a descent plays it, so the lab hears its cues over the same bed.
            var biome = FloorThemeBiome(_depth);
            _c.Sound?.Music?.PlayDescent(Audio.MusicKeys.For(biome), Audio.MusicKeys.Borrowed(biome), Audio.MusicKeys.For(Core.World.BiomeId.Crypt));
            if (!_c.Hero.Alive) _c.Hero.Rebuild();
            _c.Hero.Place(0f);
            _c.Dungeon.Follow(0f);
            _c.Camera.Showcase = false;
            _c.Camera.target = _c.Hero.Mover;
            _c.Camera.ReducedMotion = _c.Progression.ReducedMotion;
            _c.Camera.SnapToTarget();
            SpawnEnemy();
        }

        private static Core.World.BiomeId FloorThemeBiome(int depth) => FloorTheme.For(depth).Biome;

        private void SpawnEnemy()
        {
            if (_enemy != null) _enemy.Destroy();
            var roster = EnemyCatalog.Commons;
            var definition = roster[(int)(_seed % (ulong)roster.Count)];
            var enemy = new StandardEnemy(definition, _depth, _depth, new SeededRandom(_seed));
            _enemy = new EnemyView(_c.Cast, _c.Fx, enemy);
            _enemy.Mover.SetParent(_c.Dungeon.transform.parent, true);
            _enemy.Place(_c.Hero.Z + _enemy.Gap);
            _c.Camera.Frame(_enemy.Gap > 2.4f ? 0.45f : 0f);
        }

        private IEnumerator StageFor(LabEntry entry)
        {
            var rooms = _c.Dungeon.Rooms;
            if (entry.IsMinigame && rooms != null)
            {
                if (_enemy != null && _enemy.Rig != null) _enemy.Rig.gameObject.SetActive(false);
                // The room is built ahead of the hero, who stays put: its camera pose looks past them.
                _c.Hero.Place(0f);
                rooms.Show(entry.Minigame);
                if (rooms.CameraPose.IsSet) _c.Camera.GoTo(rooms.CameraPose, 0.45f);
                yield return Wait(0.5f);
                yield break;
            }

            bool moved = rooms != null && rooms.Showing;
            if (moved)
            {
                rooms.Hide();
                _c.Hero.Place(0f);
                _c.Camera.FollowTarget(0.35f);
            }

            if (_enemy == null || !_enemy.Alive) SpawnEnemy();
            else if (_enemy.Rig != null) _enemy.Rig.gameObject.SetActive(true);
            if (moved) yield return Wait(0.4f);
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end) yield return null;
        }

        // ---------- Playing ----------

        /// <summary>Picks what plays next, for tests and the gallery; null leaves a setting as it is.</summary>
        public void Configure(string pick, int? depth = null, IReadOnlyList<GeneId> genes = null, string pilot = null)
        {
            int index = LabCatalog.IndexOf(pick);
            if (index >= 0) _index = index;
            if (depth.HasValue) _depth = Mathf.Clamp(depth.Value, 1, 30);
            if (genes != null)
            {
                _genes.Clear();
                _genes.AddRange(genes);
            }

            if (pilot != null) _pilot = PilotIndex(pilot);
            Refresh();
        }

        public void Play()
        {
            if (_busy) return;
            StartCoroutine(PlayOne(Selected));
        }

        public void PlayAll()
        {
            if (_busy) return;
            StartCoroutine(RunAll());
        }

        private IEnumerator RunAll()
        {
            _runAll = true;
            RanAll = false;
            for (int i = 0; i < LabCatalog.All.Count; i++)
            {
                _index = i;
                Refresh();
                yield return PlayOne(LabCatalog.All[i]);
            }

            _runAll = false;
            RanAll = true;
            SetStatus("Ran all " + LabCatalog.All.Count + " challenges.");
        }

        private IEnumerator PlayOne(LabEntry entry)
        {
            _busy = true;
            yield return StageFor(entry);

            var timing = LabProfile.For(_genes);
            var challenge = LabCatalog.Create(entry, _depth, timing, LabProfile.Tempo(_genes), new SeededRandom(_seed++));
            var context = new ChallengeViewContext
            {
                Enemy = entry.IsMinigame ? null : _enemy,
                Hero = _c.Hero,
                Room = entry.IsMinigame ? _c.Dungeon.Rooms : null,
                Genes = _genes.ToArray(),
                Timing = timing,
                BeatPips = false,
                ReducedMotion = _c.Progression.ReducedMotion,
                Sound = _c.Sound,
                Time = _c.Time,
                Camera = _c.Camera,
                Fx = _c.Fx,
                Autopilot = LabProfile.Skill(_pilot > 0 ? PilotNames[_pilot] : null),
                AutopilotRandom = new SeededRandom(_seed * 31 + 7),
                RuleLine = entry.Rule,
            };

            _current = new LabResult { Name = entry.Name };
            _results.Add(_current);
            SetStatus(entry.Name + "…");
            yield return Presenter.Play(challenge, context);
            _current.Finished = challenge.IsDone;
            _current.Verdicts = challenge.Verdicts.Count;
            SetStatus(Describe(_current));
            if (entry.IsMinigame && _c.Dungeon.Rooms != null) yield return Wait(0.6f);
            yield return Wait(_runAll ? 0.35f : 0.2f);
            _busy = false;
        }

        private void OnJudged(ChallengeVerdict verdict)
        {
            if (_current == null) return;
            _current.Judged++;
            _current.Last = verdict.Judgement;
        }

        private static string Describe(LabResult r) =>
            r.Name + ": " + r.Last + (r.Verdicts > 1 ? " (" + r.Verdicts + " verdicts)" : "");

        private void Update()
        {
            _c.Fx.Tick();
            if (UnityEngine.Input.GetKeyDown(KeyCode.PageDown)) Step(1);
            if (UnityEngine.Input.GetKeyDown(KeyCode.PageUp)) Step(-1);
            if (UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter)) Play();
            if (UnityEngine.Input.GetKeyDown(KeyCode.R)) PlayAll();
            for (int i = 0; i < PilotNames.Length; i++)
                if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha0 + i)) SetPilot(i);
        }

        // ---------- The panel ----------

        private void BuildPanel()
        {
            var go = new GameObject("LabPanel", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            go.AddComponent<ScalerFit>().Bind(scaler);
            go.AddComponent<GraphicRaycaster>();
            var root = go.transform;

            var top = new Vector2(0.5f, 1f);
            UiKit.Panel(root, "Bar", top, new Vector2(0f, -110f), new Vector2(1080f, 220f), new Color(0.05f, 0.03f, 0.08f, 0.82f));
            Color button = new Color(0.2f, 0.14f, 0.26f, 0.95f);
            Color ink = new Color(1f, 0.93f, 0.7f);
            _ui.Button(root, "Prev", "<", top, new Vector2(-470f, -60f), new Vector2(110f, 90f), button, ink, () => Step(-1), fontSize: 48);
            _ui.Button(root, "Next", ">", top, new Vector2(-130f, -60f), new Vector2(110f, 90f), button, ink, () => Step(1), fontSize: 48);
            _pickLabel = _ui.Label(root, "Pick", "", 40, Color.white, top, new Vector2(-300f, -60f), new Vector2(240f, 90f));
            _pickLabel.enableAutoSizing = true;
            _pickLabel.fontSizeMin = 22;
            _pickLabel.fontSizeMax = 40;
            _ui.Button(root, "Less", "-", top, new Vector2(10f, -60f), new Vector2(80f, 90f), button, ink, () => SetDepth(_depth - 1), fontSize: 48);
            _depthLabel = _ui.Label(root, "Depth", "", 36, Color.white, top, new Vector2(100f, -60f), new Vector2(100f, 90f));
            _ui.Button(root, "More", "+", top, new Vector2(190f, -60f), new Vector2(80f, 90f), button, ink, () => SetDepth(_depth + 1), fontSize: 48);
            var play = _ui.Button(root, "Play", "PLAY", top, new Vector2(380f, -60f), new Vector2(250f, 90f), new Color(0.85f, 0.6f, 0.15f), new Color(0.1f, 0.05f, 0.1f), Play, fontSize: 44);
            play.name = "Play";

            var pilot = _ui.Button(root, "Pilot", "", top, new Vector2(-370f, -165f), new Vector2(300f, 80f), button, ink, () => SetPilot((_pilot + 1) % PilotNames.Length), fontSize: 34);
            _pilotLabel = pilot.GetComponentInChildren<TextMeshProUGUI>();
            _ui.Button(root, "Genes", "GENES", top, new Vector2(-50f, -165f), new Vector2(300f, 80f), button, ink, ToggleGenes, fontSize: 34);
            _ui.Button(root, "All", "RUN ALL", top, new Vector2(300f, -165f), new Vector2(330f, 80f), button, ink, PlayAll, fontSize: 34);

            _status = _ui.Label(root, "Status", "Challenge Lab", 30, new Color(1f, 1f, 1f, 0.85f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1000f, 70f));

            _genePanel = UiKit.Panel(root, "GenePanel", top, new Vector2(0f, -620f), new Vector2(1040f, 780f), new Color(0.05f, 0.03f, 0.08f, 0.92f)).rectTransform;
            var genes = LabProfile.Perception;
            for (int i = 0; i < genes.Length; i++)
            {
                var gene = genes[i];
                int col = i % 3;
                int row = i / 3;
                var chip = _ui.Button(_genePanel, gene.ToString(), gene.ToString(), new Vector2(0.5f, 1f), new Vector2((col - 1) * 340f, -60f - row * 92f),
                    new Vector2(320f, 80f), button, ink, () => ToggleGene(gene), fontSize: 30);
                _geneChips.Add(chip.GetComponent<Image>());
            }

            _genePanel.gameObject.SetActive(false);
        }

        private void Step(int delta)
        {
            if (_busy) return;
            int count = LabCatalog.All.Count;
            _index = (_index + delta + count) % count;
            Refresh();
        }

        private void SetDepth(int depth)
        {
            if (_busy) return;
            _depth = Mathf.Clamp(depth, 1, 30);
            Refresh();
        }

        private void SetPilot(int pilot)
        {
            _pilot = Mathf.Clamp(pilot, 0, PilotNames.Length - 1);
            Refresh();
        }

        private void ToggleGenes() => _genePanel.gameObject.SetActive(!_genePanel.gameObject.activeSelf);

        private void ToggleGene(GeneId gene)
        {
            if (_genes.Contains(gene)) _genes.Remove(gene);
            else _genes.Add(gene);
            Refresh();
        }

        private void Refresh()
        {
            if (_pickLabel == null) return;
            _pickLabel.text = Selected.Name;
            _depthLabel.text = "D" + _depth;
            if (_pilotLabel != null) _pilotLabel.text = "PILOT: " + PilotNames[_pilot];
            var genes = LabProfile.Perception;
            for (int i = 0; i < _geneChips.Count; i++)
                _geneChips[i].color = _genes.Contains(genes[i]) ? new Color(0.85f, 0.6f, 0.15f) : new Color(0.2f, 0.14f, 0.26f, 0.95f);
        }

        private void SetStatus(string text)
        {
            if (_status != null) _status.text = text;
        }

        private static int PilotIndex(string mode)
        {
            for (int i = 1; i < PilotNames.Length; i++)
                if (string.Equals(PilotNames[i], mode, System.StringComparison.OrdinalIgnoreCase)) return i;
            return 0;
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }
    }
}
