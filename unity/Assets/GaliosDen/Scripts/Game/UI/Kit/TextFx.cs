using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Living words, applied to a TMP label's vertices so the text stays one
    /// crisp SDF mesh: a shimmer band that sweeps the letters every few
    /// seconds (titles, boss names, new unlocks) and a spelled-in reveal where
    /// each letter rises 6 px, fades in and leaves a short spark (banners;
    /// lore text types in faster, without sparks). Base vertices are captured
    /// whenever TMP rebuilds the mesh, and the effect writes over a copy, so
    /// nothing allocates per frame. Reduced motion keeps the colour and drops
    /// the shimmer, the rise and the sparks.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class MagicText : MonoBehaviour
    {
        private const int MaxSparks = 10;

        private TMP_Text _text;
        private Vector3[][] _baseVerts = new Vector3[0][];
        private Color32[][] _baseColors = new Color32[0][];
        private bool _captured;

        // Shimmer
        private bool _shimmer;
        private float _period = 3.6f;
        private float _sweep = 1.1f;
        private float _clock;
        private bool _shimmerDirty;

        // Spell-in
        private bool _revealing;
        private float _revealClock;
        private float _perLetter;
        private float _letterTime;
        private float _rise;
        private bool _sparks;
        private int _sparked;
        private RectTransform[] _sparkPool;
        private Image[] _sparkImages;
        private int _sparkNext;

        public static bool Reduced { get; set; }

        /// <summary>True while letters are still appearing.</summary>
        public bool Revealing => _revealing;

        public static MagicText On(TMP_Text text)
        {
            var fx = text.GetComponent<MagicText>();
            if (fx == null) fx = text.gameObject.AddComponent<MagicText>();
            return fx;
        }

        private void Awake()
        {
            _text = GetComponent<TMP_Text>();
        }

        private void OnEnable()
        {
            TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
            _captured = false;
        }

        private void OnDisable()
        {
            TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
        }

        /// <summary>Turns the periodic shimmer on or off. The first sweep starts after <paramref name="delay"/> seconds.</summary>
        public MagicText Shimmer(bool on = true, float period = 3.6f, float delay = 0.8f)
        {
            _shimmer = on;
            _period = Mathf.Max(1.5f, period);
            _clock = -delay;
            if (!on) _shimmerDirty = true;
            return this;
        }

        /// <summary>Writes the text letter by letter. Banners: 40 ms a letter with sparks. Lore: 12 ms, no sparks.</summary>
        public void SpellIn(float perLetter = 0.04f, bool sparks = true, float rise = 6f, float letterTime = 0.28f)
        {
            if (_text == null) _text = GetComponent<TMP_Text>();
            _perLetter = Reduced ? perLetter * 0.35f : perLetter;
            _letterTime = Reduced ? 0.12f : letterTime;
            _rise = Reduced ? 0f : rise;
            _sparks = sparks && !Reduced;
            _revealClock = 0f;
            _sparked = 0;

            // Capture the clean mesh first: the regeneration fires OnTextChanged,
            // which must not write hidden letters into the captured base.
            _revealing = false;
            _captured = false;
            _text.ForceMeshUpdate();
            if (!_captured) Capture();
            _revealing = true;
            Write();
        }

        /// <summary>Shows everything at once (skips a reveal in progress).</summary>
        public void Finish()
        {
            if (!_revealing) return;
            _revealing = false;
            Restore();
        }

        /// <summary>Seconds a reveal of the current text takes.</summary>
        public float RevealSeconds => _text == null ? 0f : _text.textInfo.characterCount * _perLetter + _letterTime;

        private void OnTextChanged(Object changed)
        {
            if (changed != _text) return;
            Capture();
            if (_revealing || _shimmerActive) Write();
        }

        private bool _shimmerActive;

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            bool write = false;

            if (_revealing)
            {
                _revealClock += dt;
                write = true;
                if (_text.textInfo != null && _revealClock > _text.textInfo.characterCount * _perLetter + _letterTime)
                {
                    _revealing = false;
                    Restore();
                    write = false;
                }
            }

            if (_shimmer && !Reduced)
            {
                _clock += dt;
                if (_clock >= _period) _clock -= _period;
                bool active = _clock >= 0f && _clock < _sweep;
                if (active) write = true;
                else if (_shimmerActive) _shimmerDirty = true;
                _shimmerActive = active;
            }
            else if (_shimmerActive)
            {
                _shimmerActive = false;
                _shimmerDirty = true;
            }

            if (write) Write();
            else if (_shimmerDirty)
            {
                _shimmerDirty = false;
                Restore();
            }
        }

        private void Capture()
        {
            var info = _text.textInfo;
            if (info == null || info.meshInfo == null) return;
            int meshes = info.meshInfo.Length;
            if (_baseVerts.Length < meshes)
            {
                System.Array.Resize(ref _baseVerts, meshes);
                System.Array.Resize(ref _baseColors, meshes);
            }

            for (int m = 0; m < meshes; m++)
            {
                var mesh = info.meshInfo[m];
                if (mesh.vertices == null) continue;
                int n = mesh.vertices.Length;
                if (_baseVerts[m] == null || _baseVerts[m].Length < n)
                {
                    _baseVerts[m] = new Vector3[n];
                    _baseColors[m] = new Color32[n];
                }

                System.Array.Copy(mesh.vertices, _baseVerts[m], n);
                System.Array.Copy(mesh.colors32, _baseColors[m], Mathf.Min(n, mesh.colors32.Length));
            }

            _captured = true;
        }

        private void Restore()
        {
            if (!_captured || _text == null) return;
            var info = _text.textInfo;
            for (int m = 0; m < info.meshInfo.Length && m < _baseVerts.Length; m++)
            {
                var mesh = info.meshInfo[m];
                if (mesh.vertices == null || _baseVerts[m] == null) continue;
                int n = Mathf.Min(mesh.vertices.Length, _baseVerts[m].Length);
                System.Array.Copy(_baseVerts[m], mesh.vertices, n);
                System.Array.Copy(_baseColors[m], mesh.colors32, Mathf.Min(n, mesh.colors32.Length));
            }

            _text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        }

        private void Write()
        {
            if (!_captured || _text == null) return;
            var info = _text.textInfo;
            int count = info.characterCount;
            if (count == 0) return;

            // Shimmer band across the text's bounds, slanted like light on metal.
            float left = float.MaxValue, right = float.MinValue;
            if (_shimmerActive)
            {
                for (int i = 0; i < count; i++)
                {
                    var c = info.characterInfo[i];
                    if (!c.isVisible) continue;
                    left = Mathf.Min(left, c.bottomLeft.x);
                    right = Mathf.Max(right, c.topRight.x);
                }
            }

            float width = Mathf.Max(1f, right - left);
            float band = _shimmerActive ? Mathf.Lerp(left - width * 0.25f, right + width * 0.25f, Eases.Apply(Ease.InOutCubic, _clock / _sweep)) : 0f;
            float bandHalf = Mathf.Max(24f, width * 0.09f);

            for (int i = 0; i < count; i++)
            {
                var c = info.characterInfo[i];
                if (!c.isVisible) continue;
                int m = c.materialReferenceIndex;
                if (m >= _baseVerts.Length || _baseVerts[m] == null) continue;
                var mesh = info.meshInfo[m];
                int v = c.vertexIndex;
                if (v + 3 >= _baseVerts[m].Length || v + 3 >= mesh.vertices.Length) continue;

                float alpha = 1f;
                float lift = 0f;
                if (_revealing)
                {
                    float p = Mathf.Clamp01((_revealClock - i * _perLetter) / _letterTime);
                    float e = Eases.Apply(Ease.OutCubic, p);
                    alpha = e;
                    lift = -_rise * (1f - e);
                    if (_sparks && p > 0.25f && i >= _sparked)
                    {
                        _sparked = i + 1;
                        Spark((c.topLeft + c.topRight) * 0.5f);
                    }
                }

                for (int k = 0; k < 4; k++)
                {
                    var bv = _baseVerts[m][v + k];
                    mesh.vertices[v + k] = new Vector3(bv.x, bv.y + lift, bv.z);
                    Color32 bc = _baseColors[m][v + k];
                    if (_shimmerActive)
                    {
                        float d = (bv.x + bv.y * 0.35f - band) / bandHalf;
                        float glint = Mathf.Exp(-d * d) * 0.85f;
                        bc = Color32.Lerp(bc, new Color32(255, 255, 240, bc.a), glint);
                    }

                    bc.a = (byte)(bc.a * alpha);
                    mesh.colors32[v + k] = bc;
                }
            }

            _text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        }

        private void Spark(Vector3 local)
        {
            if (_sparkPool == null)
            {
                _sparkPool = new RectTransform[MaxSparks];
                _sparkImages = new Image[MaxSparks];
                for (int i = 0; i < MaxSparks; i++)
                {
                    var rt = UiKit.Rect(transform, "Spark", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26));
                    var image = rt.gameObject.AddComponent<Image>();
                    image.sprite = UiArt.Spark;
                    image.color = new Color(1f, 0.92f, 0.6f, 0.95f);
                    image.raycastTarget = false;
                    rt.localScale = Vector3.zero;
                    _sparkPool[i] = rt;
                    _sparkImages[i] = image;
                }
            }

            var spark = _sparkPool[_sparkNext];
            _sparkNext = (_sparkNext + 1) % MaxSparks;
            var rect = _text.rectTransform.rect;
            // TMP vertices are in the label's local space; the spark's anchor is the centre.
            var at = new Vector2(local.x - rect.center.x, local.y - rect.center.y + 6f);
            spark.anchoredPosition = at;
            spark.localEulerAngles = new Vector3(0, 0, Random.Range(0f, 90f));
            Motion.Scale(spark, 0f, 1.1f, 0.42f, Ease.Bump);
            Motion.Move(spark, at, at + new Vector2(Random.Range(-10f, 10f), 26f), 0.42f, Ease.OutCubic);
        }
    }

    /// <summary>
    /// A number that rolls to its new value instead of jumping; the last digit
    /// lands with a tiny bump. Formats through TMP's allocation-free SetText.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class RollingNumber : MonoBehaviour
    {
        private TMP_Text _text;
        private string _format = "{0}";
        private float _from;
        private float _to;
        private float _t = 1f;
        private float _seconds = 0.6f;
        private int _shown = int.MinValue;
        private bool _bump = true;

        public int Value => Mathf.RoundToInt(_to);

        public static RollingNumber On(TMP_Text text, string format = "{0}")
        {
            var n = text.GetComponent<RollingNumber>();
            if (n == null) n = text.gameObject.AddComponent<RollingNumber>();
            n._text = text;
            n._format = format;
            return n;
        }

        private void Awake()
        {
            if (_text == null) _text = GetComponent<TMP_Text>();
        }

        public RollingNumber Format(string format)
        {
            _format = format;
            _shown = int.MinValue;
            Show(Mathf.RoundToInt(Mathf.Lerp(_from, _to, Eases.Apply(Ease.OutCubic, _t))));
            return this;
        }

        /// <summary>Rolls from the shown value to <paramref name="value"/>; big jumps take a little longer.</summary>
        public void Set(int value, bool animate = true, float delay = 0f, bool bump = true)
        {
            float current = Mathf.Lerp(_from, _to, Eases.Apply(Ease.OutCubic, Mathf.Clamp01(_t)));
            if (_shown == int.MinValue) current = value;
            _from = current;
            _to = value;
            _bump = bump;
            if (!animate || !isActiveAndEnabled || Mathf.Approximately(current, value))
            {
                _t = 1f;
                _from = value;
                Show(value);
                return;
            }

            float diff = Mathf.Abs(value - current);
            _seconds = Mathf.Clamp(0.35f + Mathf.Log10(diff + 1f) * 0.22f, 0.35f, 1.1f);
            _t = -delay / _seconds;
        }

        /// <summary>Starts from <paramref name="from"/> and rolls to <paramref name="to"/>.</summary>
        public void Roll(int from, int to, float delay = 0f)
        {
            _t = 1f;
            _from = from;
            _to = from;
            _shown = int.MinValue;
            Show(from);
            Set(to, true, delay);
        }

        private void Update()
        {
            if (_t >= 1f) return;
            _t += Time.unscaledDeltaTime / _seconds;
            float k = Mathf.Clamp01(_t);
            Show(Mathf.RoundToInt(Mathf.Lerp(_from, _to, Eases.Apply(Ease.OutCubic, k))));
            if (_t >= 1f && _bump) Motion.Punch(_text.rectTransform, 0.1f, 0.2f);
        }

        private void Show(int value)
        {
            if (value == _shown || _text == null) return;
            _shown = value;
            _text.text = _format.Replace("{0}", value.ToString());
        }
    }
}
