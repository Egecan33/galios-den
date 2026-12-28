using System;
using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Locale;
using GaliosDen.Game.Art;
using GaliosDen.Game.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// What the shrine and the packs show when they give, played on their
    /// models (<see cref="TreasureStage"/>): the shrine takes the gold, a pack
    /// opens; then the light climbs through the rarities' colours up to the
    /// item's own, the item rises out of it and turns, its card comes in below,
    /// and a copy of something already owned visibly breaks into shards. A
    /// ten-pull or a pack reveals its items one after another, each going to its
    /// place in the row at the foot of the screen; a tap skips to the summary,
    /// which lists everything that came out. Reduced Motion shortens every beat
    /// and drops the flight, the spin, the sparks and the shake.
    /// </summary>
    public sealed class GearReveal : MonoBehaviour
    {
        private const int MaxTiles = 10;
        private const int SparkCount = 12;
        private const float ReducedShare = 0.3f;

        private struct Entry
        {
            public GearItem Item;
            public bool Duplicate;
            public int Shards;
            public PullGuarantee Guarantee;
        }

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _counter;
        private TextMeshProUGUI _hint;

        // Stage
        private RectTransform _stage;
        private Image _beam;
        private Image _ring;
        private Image _flash;
        private readonly Image[] _sparks = new Image[SparkCount];
        private RectTransform _card;
        private CanvasGroup _cardGroup;
        private Image _cardTrim;
        private Image _cardGlow;
        private RarityPips _cardPips;
        private TextMeshProUGUI _cardRarity;
        private TextMeshProUGUI _cardName;
        private TextMeshProUGUI _cardSlot;
        private TextMeshProUGUI _cardLines;
        private TextMeshProUGUI _cardTag;
        private ShinyGleam _cardGleam;

        // The ceremony in 3D, and the row its items go to
        private RawImage _scene;
        private TreasureStage _act;
        private RectTransform _row;
        private readonly Seat[] _seats = new Seat[MaxTiles];
        private float _coinHeard;

        /// <summary>The scene's place on the stage, and where the item hangs in it: the bursts start there.</summary>
        private static readonly Vector2 SceneAt = new Vector2(0, 150);
        private const float HeartAbove = 40f;

        /// <summary>Below this height of the screen (390 x 664) the scene draws in, so the arch stays clear of the counter.</summary>
        private const float ShortScreen = 2000f;

        private Vector2 Heart => _scene.rectTransform.anchoredPosition + new Vector2(0, HeartAbove * _scene.rectTransform.localScale.y);

        // Summary
        private RectTransform _summary;
        private CanvasGroup _summaryGroup;
        private readonly Tile[] _tiles = new Tile[MaxTiles];
        private TextMeshProUGUI _totals;
        private TextMeshProUGUI _pity;

        private readonly List<Entry> _entries = new List<Entry>();
        private Action _done;
        private Coroutine _routine;
        private bool _skip;
        private string _totalsText;
        private string _pityText;
        private PackId? _pack;

        /// <summary>True from the first beat until DONE is pressed.</summary>
        public bool Showing => _root != null && _root.gameObject.activeSelf;

        /// <summary>True once the reveals are over and the list of what came out is up.</summary>
        public bool InSummary { get; private set; }

        /// <summary>How many items have been revealed one by one so far (a skip stops the count).</summary>
        public int Revealed { get; private set; }

        /// <summary>How many items this reveal holds.</summary>
        public int Count => _entries.Count;

        public CarvedButton DoneButton { get; private set; }

        public CarvedButton SkipButton { get; private set; }

        public string TotalsText => _totals.text;

        public string PityText => _pity.text;

        public string TileName(int index) => _tiles[index].Name.text;

        public string TileTag(int index) => _tiles[index].Tag.text;

        /// <summary>The ceremony's models while it plays; null on the summary.</summary>
        public TreasureStage Act => _act;

        /// <summary>How many places of the row at the foot of the screen are filled.</summary>
        public int Seated { get; private set; }

        public bool TileShown(int index) => _tiles[index].Rect.gameObject.activeSelf;

        public static GearReveal Create(UiContext ui)
        {
            var root = UiKit.Stretch(ui.Overlay, "GearReveal");
            UiKit.SubCanvas(root, true);
            var reveal = root.gameObject.AddComponent<GearReveal>();
            reveal._ui = ui;
            reveal._root = root;
            reveal._group = root.gameObject.AddComponent<CanvasGroup>();
            reveal.Build();
            root.gameObject.SetActive(false);
            // Back skips to the summary; on the summary it is DONE (it used to do nothing there, so the reveal could not be left by key).
            BackStack.Register(root, () => reveal.Showing, () => { if (reveal.InSummary) reveal.Finish(); else reveal.Skip(); });
            return reveal;
        }

        private void Build()
        {
            var chrome = _ui.Chrome;
            var type = _ui.Type;
            var centre = new Vector2(0.5f, 0.5f);

            var scrim = chrome.Scrim(_root, "Scrim", 0.965f);
            var tap = scrim.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(Skip);

            _title = type.Text(_root, "Title", string.Empty, TextStyle.Subheading, new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(980, 70));
            type.Gold(_title, glow: false);
            _title.characterSpacing = 6f;
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.enableAutoSizing = true;
            _title.fontSizeMax = 44;
            _title.fontSizeMin = UiSpace.MinText;
            _counter = type.Text(_root, "Counter", string.Empty, TextStyle.Label, new Vector2(0.5f, 1f), new Vector2(0, -212), new Vector2(600, 36));
            _counter.color = UiColors.Parchment;

            _stage = UiKit.Rect(_root, "Stage", centre, new Vector2(0, 40), new Vector2(1080, 1300));
            _beam = chrome.Sprite(_stage, "Beam", UiArt.Glow, centre, Vector2.zero, new Vector2(520, 1900), Color.clear);
            var scene = UiKit.Rect(_stage, "Scene", centre, SceneAt, new Vector2(1000, 1250));
            _scene = scene.gameObject.AddComponent<RawImage>();
            _scene.raycastTarget = false;
            _scene.material = CodexPhotos.CeremonyMaterial;
            _scene.enabled = false;
            _ring = chrome.Sprite(_stage, "Ring", UiArt.Ring, centre, Heart, new Vector2(520, 520), Color.clear);
            for (int i = 0; i < SparkCount; i++)
            {
                _sparks[i] = chrome.Sprite(_stage, "Spark", UiArt.Spark, centre, Vector2.zero, new Vector2(54, 54), Color.clear);
            }

            BuildCard(chrome, type, centre);

            _row = UiKit.Rect(_root, "Row", new Vector2(0.5f, 0f), new Vector2(0, 334), new Vector2(1040, 110));
            for (int i = 0; i < MaxTiles; i++) _seats[i] = Seat.Create(chrome, _row, i);

            _flash = chrome.Sprite(_root, "Flash", UiArt.Glow, centre, new Vector2(0, 40) + Heart, new Vector2(2600, 2600), Color.clear);

            _hint = type.Text(_root, "Hint", "TAP TO SKIP", TextStyle.Label, new Vector2(0.5f, 0f), new Vector2(0, 250), new Vector2(600, 36));
            _hint.color = UiColors.Faint;
            SkipButton = chrome.Button(_root, "Skip", "SKIP", new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(360, 104), ButtonKind.Secondary, Skip, IconId.ChevronRight);

            BuildSummary(chrome, type, centre);
        }

        private void BuildCard(Chrome chrome, TypeKit type, Vector2 centre)
        {
            var size = new Vector2(640, 470);
            _card = UiKit.Rect(_stage, "Card", centre, new Vector2(0, -330), size);
            _cardGroup = _card.gameObject.AddComponent<CanvasGroup>();
            _cardGlow = chrome.Sprite(_card, "Glow", UiArt.Glow, centre, Vector2.zero, new Vector2(1160, 940), Color.clear);
            chrome.Sprite(_card, "Shadow", UiArt.Shadow, centre, new Vector2(0, -14), size + new Vector2(70, 70), new Color(0, 0, 0, 0.6f), true);
            var fill = chrome.Sprite(_card, "Fill", UiArt.Fill, centre, Vector2.zero, size, Color.white, true);
            fill.gameObject.AddComponent<VerticalGradient>().Set(UiColors.ObsidianTop, UiColors.ObsidianBottom);
            _cardTrim = chrome.Sprite(_card, "Trim", UiArt.Trim, centre, Vector2.zero, size - new Vector2(12, 12), UiColors.Gold, true);
            var top = new Vector2(0.5f, 1f);
            _cardRarity = type.Text(_card, "Rarity", string.Empty, TextStyle.Label, top, new Vector2(0, -48), new Vector2(560, 40));
            _cardRarity.fontSize = 30;
            _cardRarity.characterSpacing = 8f;
            _cardPips = RarityPips.Create(chrome, _card, top, new Vector2(0, -88), 24f);
            _cardName = type.Text(_card, "Name", string.Empty, TextStyle.Subheading, top, new Vector2(0, -152), new Vector2(580, 96));
            _cardName.enableAutoSizing = true;
            _cardName.fontSizeMax = 46;
            _cardName.fontSizeMin = 30;
            _cardName.lineSpacing = -16f;
            _cardSlot = type.Text(_card, "Slot", string.Empty, TextStyle.Label, top, new Vector2(0, -218), new Vector2(580, 40));
            _cardSlot.characterSpacing = 2f;
            _cardSlot.textWrappingMode = TextWrappingModes.NoWrap;
            _cardSlot.enableAutoSizing = true;
            _cardSlot.fontSizeMin = 24f;
            _cardSlot.fontSizeMax = UiSpace.MinText;
            _cardSlot.color = UiColors.Parchment;
            _cardLines = type.Text(_card, "Lines", string.Empty, TextStyle.Caption, top, new Vector2(0, -314), new Vector2(580, 146), TextAlignmentOptions.Top);
            _cardLines.color = UiColors.Parchment;
            _cardLines.enableAutoSizing = true;
            _cardLines.fontSizeMax = 31;
            _cardLines.fontSizeMin = 24;
            _cardTag = type.Text(_card, "Tag", string.Empty, TextStyle.BodyStrong, new Vector2(0.5f, 0f), new Vector2(0, 46), new Vector2(560, 50));
            _cardTag.fontSize = 36;
            _cardTag.textWrappingMode = TextWrappingModes.NoWrap;
            _cardGleam = ShinyGleam.Create(chrome, _card, size - new Vector2(16, 16), new Vector2(-272, 186), 52f);
            _card.gameObject.SetActive(false);
        }

        /// <summary>How many shiny items the reveal has shown so far (tests).</summary>
        public int ShinyShown { get; private set; }

        /// <summary>True while the card on the stage wears the shiny mark.</summary>
        public bool CardIsShiny => _cardGleam != null && _cardGleam.On;

        private void BuildSummary(Chrome chrome, TypeKit type, Vector2 centre)
        {
            _summary = UiKit.Rect(_root, "Summary", centre, new Vector2(0, 30), new Vector2(1040, 1240));
            _summaryGroup = _summary.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < MaxTiles; i++) _tiles[i] = Tile.Create(_ui, _summary, i);
            _totals = type.Text(_summary, "Totals", string.Empty, TextStyle.BodyStrong, new Vector2(0.5f, 0f), new Vector2(0, 330), new Vector2(1000, 50));
            _totals.fontSize = 32;
            _totals.textWrappingMode = TextWrappingModes.NoWrap;
            _totals.enableAutoSizing = true;
            _totals.fontSizeMax = 34;
            _totals.fontSizeMin = 26;
            _pity = type.Text(_summary, "Pity", string.Empty, TextStyle.Caption, new Vector2(0.5f, 0f), new Vector2(0, 274), new Vector2(1000, 44));
            _pity.color = UiColors.Parchment;
            _pity.textWrappingMode = TextWrappingModes.NoWrap;
            _pity.enableAutoSizing = true;
            _pity.fontSizeMax = UiSpace.MinText;
            _pity.fontSizeMin = 25;
            DoneButton = chrome.Button(_summary, "Done", "DONE", new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(640, 124), ButtonKind.Primary, Finish, IconId.Check);
            _summary.gameObject.SetActive(false);
        }

        // ---------- Public ----------

        /// <summary>Plays the shrine's answer: every pull in order, then the summary. <paramref name="done"/> runs when DONE is pressed.</summary>
        public void Shrine(ShrineResult result, Action done)
        {
            if (result == null) return;
            _entries.Clear();
            foreach (var pull in result.Pulls)
            {
                _entries.Add(new Entry { Item = pull.Item, Duplicate = pull.IsDuplicate, Shards = pull.ShardsGained, Guarantee = pull.Guarantee });
            }

            _totalsText = Totals(result.ShardsGained, result.GoldSpent);
            _pityText = "An Epic within " + Pulls(result.PityAfter.PullsToEpic) + ", a Legendary within " + Pulls(result.PityAfter.PullsToLegendary);
            Begin(result.Pulls.Count == 1 ? "THE SHRINE ANSWERS" : "THE SHRINE ANSWERS " + result.Pulls.Count + " TIMES", null, done);
        }

        /// <summary>Tears a pack open and shows what was inside.</summary>
        public void Pack(PackResult result, Action done)
        {
            if (result == null) return;
            _entries.Clear();
            foreach (var grant in result.Grants)
            {
                _entries.Add(new Entry { Item = grant.Item, Duplicate = grant.IsDuplicate, Shards = grant.ShardsGained });
            }

            _totalsText = Totals(result.ShardsGained, result.GoldSpent);
            _pityText = "Holds " + GearUi.RarityName(result.Pack.GuaranteeFloor) + " or better, every time";
            Begin(result.Pack.Name.ToUpperInvariant(), result.Pack.Id, done);
        }

        /// <summary>Plays the ceremony with chosen items, nothing bought (pictures and tests).</summary>
        public void Stage(IReadOnlyList<GearItem> items, PackId? pack, Func<int, bool> copy)
        {
            _entries.Clear();
            for (int i = 0; i < items.Count; i++) _entries.Add(new Entry { Item = items[i], Duplicate = copy != null && copy(i), Shards = 10 });
            _totalsText = Totals(10, 0);
            _pityText = string.Empty;
            Begin(pack.HasValue ? PackCatalog.Get(pack.Value).Name.ToUpperInvariant() : "THE SHRINE ANSWERS", pack, null);
        }

        /// <summary>Stops the one-by-one reveals and goes straight to the summary.</summary>
        public void Skip()
        {
            if (!Showing || InSummary) return;
            _skip = true;
        }

        private static string Pulls(int pulls) => pulls == 1 ? "1 pull" : pulls + " pulls";

        private string Totals(int shards, int gold)
        {
            int copies = 0;
            foreach (var entry in _entries)
            {
                if (entry.Duplicate) copies++;
            }

            int fresh = _entries.Count - copies;
            string ink = UiColors.HexOf(UiColors.Gold), ink2 = UiColors.HexOf(UiColors.Magic);
            if (copies == 0) return Loc.Format("{0} new  ·  <color=#{ink}>{1} gold</color> spent", ("0", fresh), ("1", gold), ("ink", ink));
            if (copies == 1)
                return Loc.Format("{0} new, 1 copy broke into <color=#{ink2}>{1} shards</color>  ·  <color=#{ink}>{2} gold</color> spent",
                    ("0", fresh), ("1", shards), ("2", gold), ("ink", ink), ("ink2", ink2));
            return Loc.Format("{0} new, {1} copies broke into <color=#{ink2}>{2} shards</color>  ·  <color=#{ink}>{3} gold</color> spent",
                ("0", fresh), ("1", copies), ("2", shards), ("3", gold), ("ink", ink), ("ink2", ink2));
        }

        private void Begin(string title, PackId? pack, Action done)
        {
            _done = done;
            _pack = pack;
            _skip = false;
            InSummary = false;
            Revealed = 0;
            Seated = 0;
            bool many = _entries.Count > 1 || pack.HasValue;
            _root.gameObject.SetActive(true);
            SheetOrder.Front(_root, SheetOrder.Layer.Reveal);
            _title.text = title;
            _counter.text = string.Empty;
            _stage.gameObject.SetActive(true);
            _summary.gameObject.SetActive(false);
            _card.gameObject.SetActive(false);
            _hint.gameObject.SetActive(many);
            SkipButton.gameObject.SetActive(many);
            ClearStage();
            SetScene();
            _row.gameObject.SetActive(many);
            int seats = Mathf.Min(MaxTiles, _entries.Count);
            for (int i = 0; i < MaxTiles; i++) _seats[i].Clear(i, many ? seats : 0);
            // Their photographs, for the row and the summary, are taken while the ceremony plays.
            foreach (var entry in _entries) CodexPhotos.Shared.Request(PhotoSubject.Of(entry.Item));
            Motion.Fade(_group, 0f, 1f, 0.2f);
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(Play());
        }

        /// <summary>The shrine or the pack goes on the stage.</summary>
        private void SetScene()
        {
            bool low = _root.rect.height < ShortScreen;
            _scene.rectTransform.localScale = Vector3.one * (low ? 0.88f : 1f);
            _scene.rectTransform.anchoredPosition = SceneAt - new Vector2(0, low ? 34f : 0f);
            _ring.rectTransform.anchoredPosition = Heart;
            _flash.rectTransform.anchoredPosition = _stage.anchoredPosition + Heart;
            int width = Mathf.Clamp(PhotoView.PixelsOf(_scene.rectTransform) / 64 * 64, 320, 512);
            _act = CodexPhotos.Shared.Ceremony(_pack, width, width * 5 / 4);
            _scene.texture = _act != null ? CodexPhotos.Shared.LiveTexture : null;
            _scene.enabled = _act != null;
            _scene.color = Color.white;
            if (_act != null) _act.CoinLanded += OnCoin;
        }

        private void StrikeScene()
        {
            if (_act == null) return;
            _act = null;
            var photos = CodexPhotos.Existing;
            if (photos != null) photos.StopLive(_scene.texture);
            _scene.texture = null;
            _scene.enabled = false;
        }

        private void OnDisable() => StrikeScene();

        /// <summary>Ten coins in a second are heard as a few.</summary>
        private void OnCoin()
        {
            if (Time.unscaledTime - _coinHeard < 0.13f) return;
            _coinHeard = Time.unscaledTime;
            _ui.Play(UiCue.Coin);
        }

        private void Finish()
        {
            if (!Showing) return;
            _ui.Play(UiCue.Click);
            if (_routine != null) StopCoroutine(_routine);
            _routine = null;
            InSummary = false;
            Motion.Fade(_group, _group.alpha, 0f, 0.16f, Ease.InCubic, 0f, true);
            var done = _done;
            _done = null;
            done?.Invoke();
        }

        // ---------- The sequence ----------

        private IEnumerator Play()
        {
            bool many = _entries.Count > 1 || _pack.HasValue;
            if (_pack.HasValue) yield return OpenPack();
            else yield return Offer();
            for (int i = 0; i < _entries.Count && !_skip; i++)
            {
                _counter.text = _entries.Count > 1 ? (i + 1) + " OF " + _entries.Count : string.Empty;
                yield return RevealOne(_entries[i], many, i);
                if (!_skip) Revealed = i + 1;
            }

            ShowSummary();
            _routine = null;
        }

        /// <summary>The shrine takes the gold, a handful for one pull and a rain of it for ten, and its fire answers.</summary>
        private IEnumerator Offer()
        {
            bool ten = _entries.Count > 1;
            float seconds = ten ? 1.05f : 0.7f;
            Motion.Scale(_scene.rectTransform, 0.9f, 1f, 0.4f, Ease.OutCubic);
            _act?.Prepare(_entries[0].Item);
            _act?.Offer(ten ? 14 : 6, seconds);
            if (Motion.Reduced) _ui.Play(UiCue.Coin);
            yield return Hold(seconds + 0.12f);
        }

        /// <summary>The pack lands, something inside wants out, and the lid goes back.</summary>
        private IEnumerator OpenPack()
        {
            bool reduced = Motion.Reduced;
            Motion.Scale(_scene.rectTransform, 0.6f, 1f, 0.36f, Ease.OutBack);
            _act?.Prepare(_entries[0].Item);
            yield return Hold(0.42f);
            if (!_skip && !reduced)
            {
                _act?.Rattle(0.7f);
                _ui.Play(UiCue.ShrineBuild, 0);
                yield return Hold(0.36f);
                _act?.Rattle(1.1f);
                _ui.Play(UiCue.ShrineBuild, 2);
                yield return Hold(0.38f);
            }

            if (_skip) yield break;
            _ui.Play(UiCue.PackTear);
            Flash(UiColors.Gold, 0.35f);
            _act?.Open();
            Burst(UiColors.Gold, reduced);
            yield return Hold(0.6f);
        }

        private IEnumerator RevealOne(Entry entry, bool quick, int index)
        {
            bool reduced = Motion.Reduced;
            var item = entry.Item;
            int rarity = (int)item.Rarity;
            var colour = GearUi.RarityColor(item.Rarity);
            _card.gameObject.SetActive(false);

            // The build-up climbs through the rarities up to the item's own.
            float step = quick ? 0.13f : 0.2f;
            _act?.Prepare(item);
            _beam.rectTransform.localScale = new Vector3(0.12f, 1f, 1f);
            for (int r = 0; r <= rarity && !_skip; r++)
            {
                var c = GearUi.RarityColor((GearRarity)r);
                float wide = 0.25f + 0.19f * r;
                Motion.ScaleXY(_beam.rectTransform, _beam.rectTransform.localScale, new Vector2(wide, 1f), step, Ease.OutCubic);
                Motion.TintTo(_beam, c.WithAlpha(0.3f + 0.09f * r), step);
                _act?.Climb((GearRarity)r, c);
                Motion.Tint(_ring, c.WithAlpha(0.7f), c.WithAlpha(0f), step * 1.6f);
                Motion.Scale(_ring.rectTransform, 1.5f, 0.5f, step * 1.6f, Ease.InCubic);
                _ui.Play(UiCue.ShrineBuild, r);
                yield return Hold(step);
            }

            if (_skip) yield break;

            // The burst, the item rising out of it, and its card coming in below.
            _ui.Play(UiCue.ShrineReveal, rarity);
            Flash(colour, 0.25f + 0.09f * rarity);
            Burst(colour, reduced);
            _act?.Raise(item);
            Motion.TintTo(_beam, colour.WithAlpha(0.22f), 0.5f);
            PaintCard(entry);
            _card.gameObject.SetActive(true);
            _card.localEulerAngles = Vector3.zero;
            Motion.Fade(_cardGroup, 0f, 1f, 0.14f);
            Motion.ScaleXY(_card, new Vector2(0.04f, 0.86f), Vector2.one, reduced ? 0.16f : 0.38f, Ease.OutBack);
            if (!reduced && rarity >= (int)GearRarity.Epic) Motion.Shake(_stage, 6f + 6f * (rarity - 2), 0.3f);
            yield return Hold(quick ? 0.5f : 0.7f);

            if (item.IsShiny && !_skip)
            {
                // A shiny: a second answer in the gleam's gold, the mark lighting on the card; a Legendary shiny rings twice.
                bool legendary = item.Rarity == GearRarity.Legendary;
                ShinyShown++;
                _ui.Play(UiCue.Shiny, rarity);
                Flash(ShinyGleam.Colour, legendary ? 0.8f : 0.5f);
                Burst(ShinyGleam.Colour, reduced);
                Motion.Punch(_card, legendary ? 0.14f : 0.08f, 0.3f);
                Motion.Scale(_cardRarity.rectTransform, 1.4f, 1f, 0.3f, Ease.OutBack);
                if (!reduced && legendary) Motion.Shake(_stage, 22f, 0.5f);
                yield return Hold(legendary ? 0.6f : 0.4f);
                if (legendary && !_skip)
                {
                    _ui.Play(UiCue.Shiny, rarity);
                    Burst(Color.Lerp(colour, ShinyGleam.Colour, 0.5f), reduced);
                    yield return Hold(0.6f);
                }
            }

            if (entry.Duplicate && !_skip)
            {
                // A copy of something owned: the item breaks into shards where the player can see it.
                _ui.Play(UiCue.Shards);
                Motion.Punch(_card, 0.1f, 0.24f);
                if (!reduced) Motion.Shake(_card, 12f, 0.3f);
                _act?.Shatter();
                Motion.TintTo(_cardTrim, UiColors.Magic.WithAlpha(0.9f), 0.3f);
                _cardTag.text = "+" + entry.Shards + " SHARDS";
                _cardTag.color = Color.Lerp(UiColors.Magic, Color.white, 0.3f);
                Motion.Scale(_cardTag.rectTransform, 1.5f, 1f, 0.3f, Ease.OutBack);
                Burst(UiColors.Magic, reduced);
                yield return Hold(quick ? 0.55f : 0.75f);
            }
            else
            {
                yield return Hold(quick ? 0.25f : 0.9f);
            }

            if (_skip) yield break;
            if (quick)
            {
                Motion.Fade(_cardGroup, 1f, 0f, 0.14f, Ease.InCubic);
                Motion.TintTo(_beam, colour.WithAlpha(0f), 0.14f);
                _act?.TakeAway(index + 1 < _entries.Count);
                if (index < MaxTiles)
                {
                    _seats[index].Take(entry, _stage.anchoredPosition + Heart);
                    Seated = index + 1;
                }

                yield return Hold(0.16f);
            }
        }

        private IEnumerator Hold(float seconds)
        {
            float until = Time.unscaledTime + (Motion.Reduced ? seconds * ReducedShare : seconds);
            while (!_skip && Time.unscaledTime < until) yield return null;
        }

        private void PaintCard(Entry entry)
        {
            var item = entry.Item;
            var colour = GearUi.RarityColor(item.Rarity);
            _cardTrim.color = colour.WithAlpha(0.95f);
            _cardGlow.color = colour.WithAlpha(0.2f + 0.07f * (int)item.Rarity);
            _cardRarity.text = GearUi.Rarity(item).ToUpperInvariant();
            _cardRarity.color = item.IsShiny ? ShinyGleam.Colour : Color.Lerp(colour, Color.white, 0.2f);
            _cardRarity.rectTransform.localScale = Vector3.one;
            _cardPips.Show(item.Rarity);
            _cardGleam.Show(item.IsShiny, item.Rarity == GearRarity.Legendary ? 1.6f : 1.1f);
            _cardName.text = item.Name;
            _cardSlot.text = GearUi.SlotName(item.Slot).ToUpperInvariant() + GuaranteeNote(entry.Guarantee);
            var lines = new System.Text.StringBuilder();
            foreach (var line in item.Lines)
            {
                if (lines.Length > 0) lines.Append('\n');
                lines.Append(line.Text);
            }

            if (item.HasPerk) lines.Append('\n').Append(GearUi.Tinted(item.PerkName, Color.Lerp(colour, Color.white, 0.3f)));
            _cardLines.text = lines.ToString();
            _cardTag.rectTransform.localScale = Vector3.one;
            _cardTag.text = entry.Duplicate ? "ALREADY OWNED" : "NEW";
            _cardTag.color = entry.Duplicate ? UiColors.Parchment : UiColors.Gold;
        }

        private static string GuaranteeNote(PullGuarantee guarantee)
        {
            switch (guarantee)
            {
                case PullGuarantee.TenPull: return "  ·  TEN-PULL PROMISE";
                case PullGuarantee.EpicPity: return "  ·  EPIC PROMISE KEPT";
                case PullGuarantee.LegendaryPity: return "  ·  LEGENDARY PROMISE KEPT";
                default: return string.Empty;
            }
        }

        private void Flash(Color colour, float alpha)
        {
            if (Motion.Reduced) alpha *= 0.3f;
            Motion.Tint(_flash, Color.Lerp(colour, Color.white, 0.5f).WithAlpha(alpha), colour.WithAlpha(0f), 0.45f);
        }

        private void Burst(Color colour, bool reduced)
        {
            Motion.Tint(_ring, colour.WithAlpha(0.9f), colour.WithAlpha(0f), 0.5f);
            Motion.Scale(_ring.rectTransform, 0.4f, 2.4f, 0.5f, Ease.OutCubic);
            if (reduced) return;
            for (int i = 0; i < SparkCount; i++)
            {
                var spark = _sparks[i];
                float angle = (i + UnityEngine.Random.value * 0.6f) * Mathf.PI * 2f / SparkCount;
                var to = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * UnityEngine.Random.Range(300f, 560f);
                var tint = Color.Lerp(colour, Color.white, UnityEngine.Random.Range(0.2f, 0.7f));
                Motion.Move(spark.rectTransform, Heart + to * 0.12f, Heart + to, 0.6f, Ease.OutCubic);
                Motion.Tint(spark, tint, tint.WithAlpha(0f), 0.6f, Ease.InCubic);
                Motion.Scale(spark.rectTransform, 1.3f, 0.3f, 0.6f, Ease.OutCubic);
            }
        }

        private void ClearStage()
        {
            Motion.Kill(_beam);
            Motion.Kill(_ring);
            Motion.Kill(_flash);
            _beam.color = Color.clear;
            _ring.color = Color.clear;
            _flash.color = Color.clear;
            foreach (var spark in _sparks)
            {
                Motion.Kill(spark);
                spark.color = Color.clear;
            }
        }

        private void ShowSummary()
        {
            InSummary = true;
            ClearStage();
            Motion.Kill(_stage);
            _stage.anchoredPosition = new Vector2(0, 40);
            _stage.gameObject.SetActive(false);
            _row.gameObject.SetActive(false);
            StrikeScene();
            _hint.gameObject.SetActive(false);
            SkipButton.gameObject.SetActive(false);
            _counter.text = string.Empty;
            _summary.gameObject.SetActive(true);
            Motion.Fade(_summaryGroup, 0f, 1f, 0.2f);

            int count = Mathf.Min(MaxTiles, _entries.Count);
            int columns = count <= 3 ? count : count <= 4 ? 2 : count <= 6 ? 3 : 4;
            int rows = Mathf.CeilToInt(count / (float)Mathf.Max(1, columns));
            for (int i = 0; i < MaxTiles; i++)
            {
                var tile = _tiles[i];
                bool on = i < count;
                tile.Rect.gameObject.SetActive(on);
                if (!on) continue;
                int row = i / columns;
                int inRow = Mathf.Min(columns, count - row * columns);
                float x = (i % columns - (inRow - 1) * 0.5f) * Tile.PitchX;
                float y = 250f + ((rows - 1) * 0.5f - row) * Tile.PitchY;
                tile.Rect.anchoredPosition = new Vector2(x, y);
                tile.Show(_entries[i]);
                Motion.PopIn(tile.Rect, tile.Group, 0.05f + i * (Motion.Reduced ? 0.01f : 0.05f), 0.24f, 0.8f);
            }

            _totals.text = _totalsText;
            _pity.text = _pityText;
            Motion.Scale(DoneButton.Rect, 0.7f, 1f, 0.3f, Ease.OutBack, 0.15f + count * 0.03f);
            _ui.Play(UiCue.Reveal);
        }

        /// <summary>One place in the row at the foot of the ceremony: empty and dim, then the item that flew there, or the shards it became.</summary>
        private sealed class Seat
        {
            private RectTransform _rect;
            private Image _rim;
            private GearPicture _picture;

            public static Seat Create(Chrome chrome, RectTransform row, int index)
            {
                var centre = new Vector2(0.5f, 0.5f);
                var seat = new Seat { _rect = UiKit.Rect(row, "Seat" + index, centre, Vector2.zero, new Vector2(80, 80)) };
                chrome.Sprite(seat._rect, "Seat", UiArt.Disc, centre, Vector2.zero, new Vector2(80, 80), new Color(0.07f, 0.05f, 0.1f, 0.9f));
                seat._rim = chrome.Sprite(seat._rect, "Rim", UiArt.Ring, centre, Vector2.zero, new Vector2(86, 86), UiColors.Gold.WithAlpha(0.25f));
                seat._picture = GearPicture.Create(chrome, seat._rect, centre, Vector2.zero, 76f);
                return seat;
            }

            public void Clear(int index, int count)
            {
                bool on = index < count;
                _rect.gameObject.SetActive(on);
                if (!on) return;
                float pitch = count > 6 ? 102f : 128f;
                _rect.anchoredPosition = new Vector2((index - (count - 1) * 0.5f) * pitch, 0f);
                _rim.color = UiColors.Gold.WithAlpha(0.25f);
                _picture.Rect.gameObject.SetActive(false);
            }

            /// <summary>The item flies here from <paramref name="from"/>, counted from the middle of the screen.</summary>
            public void Take(Entry entry, Vector2 from)
            {
                var colour = GearUi.RarityColor(entry.Item.Rarity);
                _picture.Rect.gameObject.SetActive(true);
                if (entry.Duplicate) _picture.ShowIcon(IconId.Shard, UiColors.Magic);
                else _picture.Show(entry.Item);
                Motion.Tint(_rim, Color.white, entry.Duplicate ? UiColors.Magic.WithAlpha(0.8f) : colour, 0.5f);
                Motion.Kill(_picture.Rect);
                _picture.Rect.anchoredPosition = Vector2.zero;
                _picture.Rect.localScale = Vector3.one;
                if (Motion.Reduced) return;
                var row = (RectTransform)_rect.parent;
                float up = ((RectTransform)row.parent).rect.height * 0.5f - row.anchoredPosition.y;
                Motion.Move(_picture.Rect, from + new Vector2(-_rect.anchoredPosition.x, up), Vector2.zero, 0.36f, Ease.InOutCubic);
                Motion.Scale(_picture.Rect, 4.4f, 1f, 0.36f, Ease.OutCubic);
            }
        }

        /// <summary>One item in the summary: its picture in its rarity's colour, its name, and NEW or the shards a copy gave.</summary>
        private sealed class Tile
        {
            public const float PitchX = 250f;
            public const float PitchY = 298f;

            public RectTransform Rect;
            public CanvasGroup Group;
            public TextMeshProUGUI Name;
            public TextMeshProUGUI Tag;
            private Image _trim;
            private GearPicture _picture;
            private RarityPips _pips;

            public static Tile Create(UiContext ui, RectTransform parent, int index)
            {
                var chrome = ui.Chrome;
                var centre = new Vector2(0.5f, 0.5f);
                var size = new Vector2(236, 286);
                var tile = new Tile();
                tile.Rect = UiKit.Rect(parent, "Tile" + index, centre, Vector2.zero, size);
                tile.Group = tile.Rect.gameObject.AddComponent<CanvasGroup>();
                var fill = chrome.Sprite(tile.Rect, "Fill", UiArt.FillSmall, centre, Vector2.zero, size, Color.white, true);
                fill.gameObject.AddComponent<VerticalGradient>().Set(UiColors.ObsidianRow, UiColors.ObsidianBottom);
                tile._trim = chrome.Sprite(tile.Rect, "Trim", UiArt.TrimSmall, centre, Vector2.zero, size - new Vector2(8, 8), UiColors.Gold, true);
                var top = new Vector2(0.5f, 1f);
                tile._picture = GearPicture.Create(chrome, tile.Rect, top, new Vector2(0, -68), 104f);
                tile._pips = RarityPips.Create(chrome, tile.Rect, top, new Vector2(0, -122), 16f);
                tile.Name = ui.Type.Text(tile.Rect, "Name", string.Empty, TextStyle.Caption, top, new Vector2(0, -174), new Vector2(214, 100));
                tile.Name.enableAutoSizing = true;
                tile.Name.fontSizeMax = UiSpace.MinText;
                tile.Name.fontSizeMin = 24;
                tile.Name.lineSpacing = -14f;
                tile.Name.overflowMode = TextOverflowModes.Ellipsis;
                tile.Tag = ui.Type.Text(tile.Rect, "Tag", string.Empty, TextStyle.Label, new Vector2(0.5f, 0f), new Vector2(0, 34), new Vector2(222, 40));
                tile.Tag.characterSpacing = 1f;
                tile.Tag.enableAutoSizing = true;
                tile.Tag.fontSizeMin = 24;
                tile.Tag.fontSizeMax = UiSpace.MinText;
                tile.Tag.textWrappingMode = TextWrappingModes.NoWrap;
                tile.Rect.gameObject.SetActive(false);
                return tile;
            }

            public void Show(Entry entry)
            {
                var item = entry.Item;
                var colour = GearUi.RarityColor(item.Rarity);
                _trim.color = colour.WithAlpha(0.9f);
                _picture.Show(item);
                _pips.Show(item.Rarity);
                Name.text = item.IsShiny ? "Shiny " + item.Name : item.Name;
                Name.color = item.IsShiny ? ShinyGleam.Colour : Color.Lerp(colour, Color.white, 0.55f);
                Tag.text = entry.Duplicate ? "+" + entry.Shards + " SHARDS" : "NEW";
                Tag.color = entry.Duplicate ? Color.Lerp(UiColors.Magic, Color.white, 0.3f) : UiColors.Gold;
            }
        }
    }
}
