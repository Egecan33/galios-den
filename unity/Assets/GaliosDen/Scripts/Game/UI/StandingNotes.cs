using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// What a den event left hanging over the run, kept in sight on the HUD's
    /// left edge: the vow's three orders with the obeyed ones ticked, the
    /// line signed in the Ledger for the next fight, the bound shade's
    /// strikes and a floor whose gate has shut. Nothing shows while none of
    /// them is open.
    /// </summary>
    public sealed class StandingNotes : MonoBehaviour
    {
        private const float Left = 14f;
        private const float TopY = -392f;
        private const float VowWidth = 268f;
        private const float OrderHeight = 34f;
        private const float ChipHeight = 42f;
        private const float Scale = 1.35f;

        /// <summary>The kit's smallest text, in this strip's own (scaled) units.</summary>
        private const float LeastText = UiSpace.MinText / Scale;

        private UiContext _ui;
        private RectTransform _root;
        private RectTransform _vow;
        private readonly Image[] _marks = new Image[DenEventTuning.VowDeeds];
        private readonly TextMeshProUGUI[] _orders = new TextMeshProUGUI[DenEventTuning.VowDeeds];
        private RectTransform _trial;
        private RectTransform _shade;
        private RectTransform _gate;
        private string _signature;

        public bool VowShown { get; private set; }

        public bool TrialShown { get; private set; }

        public bool ShadeShown { get; private set; }

        public bool GateShown { get; private set; }

        /// <summary>Everything on show in one line, for tests and the playtest bridge: "VOW 1/3: PARRY > KILL > STAGGER | SHADE x3".</summary>
        public string Summary { get; private set; } = string.Empty;

        public static StandingNotes Create(UiContext ui, RectTransform hud)
        {
            var root = UiKit.Rect(hud, "Standing", new Vector2(0, 1), new Vector2(Left, TopY), new Vector2(VowWidth, 10), new Vector2(0, 1));
            root.localScale = new Vector3(Scale, Scale, 1f); // drawn a third larger than laid out: these are read at a glance in a fight
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            var notes = root.gameObject.AddComponent<StandingNotes>();
            notes._ui = ui;
            notes._root = root;
            notes.Build();
            return notes;
        }

        private void Build()
        {
            var chrome = _ui.Chrome;
            var type = _ui.Type;
            float height = 44f + _orders.Length * OrderHeight + 12f;
            _vow = chrome.Panel(_root, "Vow", new Vector2(0, 1), new Vector2(VowWidth * 0.5f, -height * 0.5f), new Vector2(VowWidth, height), PanelStyle.Glass);
            var head = type.Text(_vow, "Head", "VOW", TextStyle.Label, new Vector2(0, 1), new Vector2(VowWidth * 0.5f, -24f), new Vector2(VowWidth - 32f, 30f), TextAlignmentOptions.Left);
            head.fontSize = LeastText;
            head.color = UiColors.Gold;
            for (int i = 0; i < _orders.Length; i++)
            {
                float y = -44f - i * OrderHeight - OrderHeight * 0.5f;
                _marks[i] = chrome.Icon(_vow, "Mark" + i, IconId.Check, new Vector2(0, 1), new Vector2(28f, y), 22f, UiColors.Heal);
                _orders[i] = type.Text(_vow, "Order" + i, "", TextStyle.Label, new Vector2(0, 1), new Vector2(48f + (VowWidth - 64f) * 0.5f, y), new Vector2(VowWidth - 64f, OrderHeight), TextAlignmentOptions.Left);
                _orders[i].textWrappingMode = TextWrappingModes.NoWrap;
                _orders[i].enableAutoSizing = true;
                _orders[i].characterSpacing = 0f;
                _orders[i].fontSizeMin = 20f;
                _orders[i].fontSizeMax = 23f;
                type.Shaded(_orders[i]);
            }

            _trial = chrome.Chip(_root, "Trial", "", IconId.Book, Palette.MonkOnly, new Vector2(0, 1), Vector2.zero, ChipHeight);
            _shade = chrome.Chip(_root, "Shade", "", IconId.Skull, Palette.Hex(0x9AA4FF), new Vector2(0, 1), Vector2.zero, ChipHeight);
            _gate = chrome.Chip(_root, "Gate", "", IconId.Lock, UiColors.Danger, new Vector2(0, 1), Vector2.zero, ChipHeight);
            _vow.gameObject.SetActive(false);
            _trial.gameObject.SetActive(false);
            _shade.gameObject.SetActive(false);
            _gate.gameObject.SetActive(false);
        }

        /// <summary>Shows what is open on <paramref name="run"/> now; null clears the lot. Cheap to call after every event.</summary>
        public void Refresh(Run run)
        {
            var vow = run != null ? run.Vow : null;
            var trial = run != null ? run.Trial : null;
            int strikes = run != null ? run.ShadeStrikesLeft : 0;
            bool shut = run != null && run.EventGateShut;
            string signature = (vow != null ? vow.Line + "#" + vow.Done : "-") + "|" + (trial.HasValue ? trial.Value.ToString() : "-") + "|" + strikes + "|" + shut;
            if (signature == _signature) return;
            _signature = signature;

            var chrome = _ui.Chrome;
            float y = 0f;
            string summary = string.Empty;

            VowShown = vow != null;
            _vow.gameObject.SetActive(VowShown);
            if (VowShown)
            {
                for (int i = 0; i < _orders.Length; i++)
                {
                    bool has = i < vow.Deeds.Count;
                    _orders[i].gameObject.SetActive(has);
                    _marks[i].gameObject.SetActive(has);
                    if (!has) continue;
                    bool done = i < vow.Done;
                    bool next = i == vow.Done;
                    _orders[i].text = (i + 1) + "  " + DenVow.NameOf(vow.Deeds[i]);
                    _orders[i].color = done ? UiColors.Heal.WithAlpha(0.75f) : next ? UiColors.Gold : TypeKit.Parchment;
                    _marks[i].sprite = done ? UiArt.Icon(IconId.Check) : UiArt.Diamond;
                    _marks[i].color = done ? UiColors.Heal : next ? UiColors.Gold : TypeKit.Faint;
                    _marks[i].rectTransform.sizeDelta = done ? new Vector2(22f, 22f) : new Vector2(14f, 14f);
                }

                y += _vow.sizeDelta.y + 10f;
                summary = "VOW " + vow.Done + "/" + vow.Deeds.Count + ": " + vow.Line;
            }

            TrialShown = trial.HasValue;
            if (TrialShown)
            {
                string text = trial.Value == DenTrialKind.Untouched ? "NEXT FIGHT: NO BLOWS" : "NEXT FIGHT: " + DenEventTuning.TrialPerfects + " PERFECTS";
                y = Chip(_trial, text, IconId.Book, Palette.MonkOnly, y);
                summary = Join(summary, text);
            }
            else
            {
                _trial.gameObject.SetActive(false);
            }

            ShadeShown = strikes > 0;
            if (ShadeShown)
            {
                string text = "SHADE x" + strikes;
                y = Chip(_shade, text, IconId.Skull, Palette.Hex(0x9AA4FF), y);
                summary = Join(summary, text);
            }
            else
            {
                _shade.gameObject.SetActive(false);
            }

            GateShown = shut;
            if (GateShown)
            {
                y = Chip(_gate, "GATE SHUT", IconId.Lock, UiColors.Danger, y);
                summary = Join(summary, "GATE SHUT");
            }
            else
            {
                _gate.gameObject.SetActive(false);
            }

            Summary = summary;
        }

        private float Chip(RectTransform chip, string text, IconId icon, Color tint, float y)
        {
            bool fresh = !chip.gameObject.activeSelf;
            chip.gameObject.SetActive(true);
            _ui.Chrome.SetChip(chip, text, icon, tint);
            chip.anchoredPosition = new Vector2(chip.sizeDelta.x * 0.5f, -y - ChipHeight * 0.5f);
            if (fresh) Motion.Punch(chip, 0.12f, 0.22f);
            return y + ChipHeight + 8f;
        }

        private static string Join(string a, string b) => string.IsNullOrEmpty(a) ? b : a + " | " + b;
    }
}
