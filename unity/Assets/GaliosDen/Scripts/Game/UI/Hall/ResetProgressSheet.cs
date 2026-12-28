using System;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// "Reset all progress" asks three times before it wipes the house, each
    /// time in a different voice and with the confirming control somewhere
    /// else, so three absent-minded taps cannot erase a save: the first
    /// "RESET" sits on the left, the second "YES, ALL OF IT" on the right,
    /// and the last is a seal that must be held for <see cref="HoldSeconds"/>
    /// while its ring fills. The safe choice, "KEEP MY HOUSE", is always the
    /// big gold button. A tap outside, Back, Escape or closing Settings
    /// cancels at any step and changes nothing.
    /// </summary>
    public sealed class ResetProgressSheet : MonoBehaviour
    {
        public const int Steps = 3;
        public const float HoldSeconds = 1.2f;

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _panel;
        private TextMeshProUGUI _step;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _body;
        private CarvedButton _keep;
        private CarvedButton _reset;
        private RectTransform _seal;
        private Image _ring;
        private TextMeshProUGUI _sealLabel;
        private HoldSensor _hold;
        private Func<string> _founder;

        /// <summary>The player held the seal on the third step: the house is to be wiped.</summary>
        public event Action Confirmed;

        /// <summary>1, 2 or 3 while asking; 0 when closed.</summary>
        public int Step { get; private set; }

        public bool Open => Step > 0;

        /// <summary>The confirming control of this step (tests read where it sits and what it says).</summary>
        public CarvedButton ResetButton => _reset;

        public CarvedButton KeepButton => _keep;

        /// <summary>The seal of the last step; its ring fills while it is held.</summary>
        public RectTransform Seal => _seal;

        /// <summary>How far the seal has been held, 0 to 1.</summary>
        public float HoldProgress => _hold != null ? _hold.Progress : 0f;

        public RectTransform Panel => _panel;

        public string Title => _title.text;

        public string Body => _body.text;

        public static ResetProgressSheet Create(UiContext ui, RectTransform parent, Func<string> founder)
        {
            var root = UiKit.Stretch(parent, "Reset progress");
            var sheet = root.gameObject.AddComponent<ResetProgressSheet>();
            sheet._ui = ui;
            sheet._root = root;
            sheet._founder = founder;
            sheet.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => sheet.Open, sheet.Cancel);
            return sheet;
        }

        private void Build()
        {
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            var scrim = _ui.Chrome.Scrim(_root, "Scrim", 0.78f);
            var cancel = scrim.gameObject.AddComponent<Button>();
            cancel.transition = Selectable.Transition.None;
            cancel.onClick.AddListener(Cancel);

            _panel = _ui.Chrome.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(900, 900));
            var block = _panel.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var top = new Vector2(0.5f, 1f);
            _step = _ui.Type.Text(_panel, "Step", "", TextStyle.Caption, top, new Vector2(0, -62), new Vector2(780, 40));
            _step.color = UiColors.Danger;
            _step.characterSpacing = 6f;
            _title = _ui.Type.Text(_panel, "Title", "", TextStyle.Subheading, top, new Vector2(0, -124), new Vector2(800, 70));
            _ui.Type.Gold(_title, glow: false);
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 30;
            _title.fontSizeMax = 48;
            _ui.Chrome.Divider(_panel, top, new Vector2(0, -176), 520f, 0.6f);
            _body = _ui.Type.Text(_panel, "Body", "", TextStyle.Body, top, new Vector2(0, -290), new Vector2(760, 200));
            _body.fontSize = 32;
            _body.color = TypeKit.Parchment;
            _body.enableAutoSizing = true;
            _body.fontSizeMin = 30;
            _body.fontSizeMax = 32;
            _body.textWrappingMode = TextWrappingModes.Normal;

            var bottom = new Vector2(0.5f, 0f);
            _keep = _ui.Chrome.Button(_panel, "Keep", "KEEP MY HOUSE", bottom, new Vector2(0, 114), new Vector2(640, 124), ButtonKind.Primary, Cancel, IconId.Shield);
            _reset = _ui.Chrome.Button(_panel, "Reset", "RESET", bottom, new Vector2(-130, 268), new Vector2(380, 122), ButtonKind.Danger, Advance);

            // The last step: a seal held down while its ring fills.
            _seal = UiKit.Rect(_panel, "Seal", bottom, new Vector2(0, 352), new Vector2(220, 220));
            var hit = UiKit.Image(_seal, null, new Color(0, 0, 0, 0), raycast: true);
            hit.raycastTarget = true;
            _ui.Chrome.Medallion(_seal, "Face", new Vector2(0.5f, 0.5f), Vector2.zero, 150, IconId.Skull, Palette.Hex(0x2A1218), UiColors.Danger);
            var track = _ui.Chrome.Sprite(_seal, "Track", UiArt.RingThick, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(210, 210), UiColors.Danger.WithAlpha(0.22f));
            track.raycastTarget = false;
            _ring = _ui.Chrome.Sprite(_seal, "Ring", UiArt.RingThick, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(210, 210), UiColors.Danger);
            _ring.raycastTarget = false;
            _ring.type = Image.Type.Filled;
            _ring.fillMethod = Image.FillMethod.Radial360;
            _ring.fillOrigin = (int)Image.Origin360.Top;
            _ring.fillClockwise = true;
            _ring.fillAmount = 0f;
            _sealLabel = _ui.Type.Text(_panel, "SealLabel", "HOLD THE SEAL TO RESET", TextStyle.Caption, bottom, new Vector2(0, 216), new Vector2(760, 40));
            _sealLabel.color = UiColors.Danger;
            _sealLabel.characterSpacing = 3f;
            _hold = hit.gameObject.AddComponent<HoldSensor>();
            FocusMark.On(hit.gameObject, holds: true);
            _hold.Seconds = HoldSeconds;
            _hold.Progressed += p => _ring.fillAmount = p;
            _hold.Completed += Advance;
        }

        /// <summary>Opens the first of the three questions.</summary>
        public void Ask()
        {
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            ShowStep(1);
            SheetMotion.Arrive(_root, _group, _panel);
        }

        /// <summary>No, at any step: nothing changes.</summary>
        public void Cancel()
        {
            if (!Open) return;
            _ui.Play(UiCue.Click);
            Step = 0;
            _hold.Release();
            SheetMotion.Leave(_root, _group, _panel);
        }

        /// <summary>The step's confirming control was used: the next question, or after the third, the reset.</summary>
        public void Advance()
        {
            if (!Open) return;
            if (Step < Steps)
            {
                _ui.Play(UiCue.Click);
                ShowStep(Step + 1);
                SheetMotion.Settle(_root);
                Motion.Shake(_panel, 10f, 0.3f);
                return;
            }

            Step = 0;
            _hold.Release();
            _root.gameObject.SetActive(false);
            Confirmed?.Invoke();
        }

        private void ShowStep(int step)
        {
            Step = step;
            _step.text = "STEP " + step + " OF " + Steps;
            string founder = _founder?.Invoke();
            if (string.IsNullOrEmpty(founder)) founder = "The founder";
            switch (step)
            {
                case 1:
                    _title.text = "RESET ALL PROGRESS?";
                    _body.text = "Every heir, every coin, the manor, the gear and the whole Codex will be gone.\nYour ancestors look up from their portraits.";
                    break;
                case 2:
                    _title.text = "ARE YOU QUITE SURE?";
                    _body.text = founder + " has put the tea down.\nNothing comes back from this. Nothing at all.";
                    break;
                default:
                    _title.text = "LAST CHANCE";
                    _body.text = "The whole family has gathered to glare at you.\nHold the seal, and Gabalio's Den forgets them.";
                    break;
            }

            // The confirming control never waits in the same place with the same words.
            bool seal = step == Steps;
            _reset.gameObject.SetActive(!seal);
            _seal.gameObject.SetActive(seal);
            _sealLabel.gameObject.SetActive(seal);
            _hold.Release();
            _ring.fillAmount = 0f;
            if (!seal)
            {
                _reset.SetLabel(step == 1 ? "RESET" : "YES, ALL OF IT");
                _reset.Rect.anchoredPosition = new Vector2(step == 1 ? -130f : 130f, 268f);
            }
        }

        /// <summary>Fills while a pointer is held down on it; completes once after <see cref="Seconds"/>; letting go empties it.</summary>
        public sealed class HoldSensor : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
        {
            public float Seconds = 1f;
            public event Action<float> Progressed;
            public event Action Completed;

            private bool _down;

            public float Progress { get; private set; }

            public void OnPointerDown(PointerEventData eventData) => Press();

            public void OnPointerUp(PointerEventData eventData) => Release();

            public void OnPointerExit(PointerEventData eventData) => Release();

            /// <summary>Starts holding (a pointer down; tests call it too).</summary>
            public void Press() => _down = true;

            public void Release()
            {
                _down = false;
                Progress = 0f;
                Progressed?.Invoke(0f);
            }

            private void Update()
            {
                if (!_down) return;
                Progress = Mathf.Min(1f, Progress + Time.unscaledDeltaTime / Mathf.Max(0.05f, Seconds));
                Progressed?.Invoke(Progress);
                if (Progress < 1f) return;
                _down = false;
                Completed?.Invoke();
            }
        }
    }
}
