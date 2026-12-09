using System;
using GaliosDen.Core.Gear;
using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A piece of gear leaving an enemy: its model pops out and turns in a
    /// beam of its rarity's colour, then flies as an icon to the satchel on
    /// the HUD. The rigs are pooled and move on unscaled time without
    /// allocating; only the item's model is built, once, when it drops.
    /// </summary>
    public sealed class GearDropFx : MonoBehaviour
    {
        private const int Pool = 3;

        /// <summary>The model rising out of the enemy.</summary>
        public const float PopSeconds = 0.35f;

        /// <summary>The model turning in its beam, long enough to be read.</summary>
        public const float HoverSeconds = 0.8f;

        /// <summary>The icon's flight to the satchel.</summary>
        public const float FlySeconds = 0.5f;

        /// <summary>Reduced Motion plays the same beats in this share of the time, without the spin.</summary>
        public const float ReducedShare = 0.5f;

        private const float RiseHeight = 1.15f;
        private const float PropSize = 1.05f;
        private const float SpinDegrees = 300f;
        private const float BeamHeight = 760f;

        private sealed class Rig
        {
            public RectTransform Root;
            public RectTransform BeamRect;
            public Image Beam;
            public Image Core;
            public Image Glow;
            public RectTransform Flyer;
            public Image Plate;
            public Image Rim;
            public Image Icon;
            public GameObject Prop;
            public Vector3 World;
            public Vector2 FlyFrom;
            public Color Color;
            public Color Bright;
            public Color Hot;
            public Action Arrived;
            public float Time;
            public bool Live;
            public bool Flying;
        }

        private readonly Rig[] _rigs = new Rig[Pool];
        private PopupLayer _popups;
        private RectTransform _target;
        private Transform _world;
        private Func<Transform, GearItem, GameObject> _build;
        private int _next;

        /// <summary>True while the game is paused: the drop waits with it.</summary>
        public Func<bool> Paused { get; set; }

        /// <summary>How many drops are on screen now.</summary>
        public int Playing { get; private set; }

        /// <summary>The last item that dropped (tests read it).</summary>
        public GearItem Last { get; private set; }

        /// <summary>How many drops have been shown since the scene loaded.</summary>
        public int Shown { get; private set; }

        /// <param name="world">Where the item's model lives: the moving world, beside the enemy.</param>
        /// <param name="build">Builds a loose model of an item (see <c>HeroModelFactory.BuildGearProp</c>).</param>
        public static GearDropFx Create(UiContext ui, PopupLayer popups, RectTransform target, Transform world, Func<Transform, GearItem, GameObject> build)
        {
            var root = UiKit.Stretch(popups.transform, "GearDrops");
            root.SetAsFirstSibling();
            var fx = root.gameObject.AddComponent<GearDropFx>();
            fx._popups = popups;
            fx._target = target;
            fx._world = world;
            fx._build = build;
            var chrome = ui.Chrome;
            for (int i = 0; i < Pool; i++)
            {
                var rig = new Rig();
                rig.Root = UiKit.Rect(root, "Drop", Vector2.zero, Vector2.zero, new Vector2(10, 10));
                rig.Glow = chrome.Sprite(rig.Root, "Glow", UiArt.Glow, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(520, 520), Color.clear);
                rig.Beam = chrome.Sprite(rig.Root, "Beam", UiArt.Glow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, BeamHeight), Color.clear);
                rig.BeamRect = rig.Beam.rectTransform;
                rig.BeamRect.pivot = new Vector2(0.5f, 0.18f);
                // A thin, nearly white core keeps the beam readable where the room is lit in the rarity's own colour.
                rig.Core = chrome.Sprite(rig.BeamRect, "Core", UiArt.Glow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46, BeamHeight * 0.9f), Color.clear);
                rig.Glow.raycastTarget = false;
                rig.Beam.raycastTarget = false;
                rig.Core.raycastTarget = false;

                rig.Flyer = UiKit.Rect(root, "Flyer", Vector2.zero, Vector2.zero, new Vector2(96, 96));
                rig.Plate = chrome.Sprite(rig.Flyer, "Plate", UiArt.Disc, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96, 96), Color.black);
                rig.Rim = chrome.Sprite(rig.Flyer, "Rim", UiArt.Ring, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 100), Color.white);
                rig.Icon = chrome.Icon(rig.Flyer, "Icon", IconId.GearSword, new Vector2(0.5f, 0.5f), Vector2.zero, 66, Color.white);
                rig.Plate.raycastTarget = false;
                rig.Rim.raycastTarget = false;
                rig.Icon.raycastTarget = false;
                rig.Root.gameObject.SetActive(false);
                rig.Flyer.gameObject.SetActive(false);
                fx._rigs[i] = rig;
            }

            return fx;
        }

        /// <summary>Plays the drop of <paramref name="item"/> from <paramref name="at"/>; <paramref name="arrived"/> runs as it reaches the satchel.</summary>
        public void Drop(GearItem item, Vector3 at, Action arrived)
        {
            var rig = _rigs[_next];
            _next = (_next + 1) % Pool;
            if (rig.Live) Finish(rig, true);

            Last = item;
            Shown++;
            Playing++;
            var colour = GearUi.RarityColor(item.Rarity);
            rig.Color = colour;
            rig.World = at;
            rig.Arrived = arrived;
            rig.Time = 0f;
            rig.Live = true;
            rig.Flying = false;

            rig.Prop = _build != null ? _build(_world, item) : null;
            if (rig.Prop != null)
            {
                rig.Prop.transform.position = at;
                rig.Prop.transform.localScale = Vector3.zero;
            }

            rig.Plate.color = Color.Lerp(colour, Color.black, 0.72f);
            rig.Rim.color = colour;
            rig.Icon.sprite = UiArt.Icon(GearUi.IconOf(item));
            rig.Icon.color = Color.Lerp(colour, Color.white, 0.55f);
            rig.Beam.color = Color.clear;
            rig.Core.color = Color.clear;
            rig.Glow.color = Color.clear;
            rig.Bright = Color.Lerp(colour, Color.white, 0.4f);
            rig.Hot = Color.Lerp(colour, Color.white, 0.85f);
            rig.Root.gameObject.SetActive(true);
            rig.Flyer.gameObject.SetActive(false);
            Step(rig, 0f);
        }

        /// <summary>Ends every drop at once (the run is over or the room is cleared away); arrivals still count.</summary>
        public void Clear()
        {
            for (int i = 0; i < Pool; i++)
            {
                if (_rigs[i].Live) Finish(_rigs[i], true);
            }
        }

        private void Update()
        {
            if (Playing == 0) return;
            if (Paused != null && Paused()) return;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < Pool; i++)
            {
                if (_rigs[i].Live) Step(_rigs[i], dt);
            }
        }

        private void Step(Rig rig, float dt)
        {
            bool reduced = Motion.Reduced;
            float share = reduced ? ReducedShare : 1f;
            float pop = PopSeconds * share, hover = HoverSeconds * share, fly = FlySeconds * share;
            rig.Time += dt;
            float t = rig.Time;

            if (t < pop + hover)
            {
                float k = Mathf.Clamp01(t / pop);
                float rise = Eases.Apply(Ease.OutBack, k);
                float bob = reduced || t < pop ? 0f : Mathf.Sin((t - pop) * 5f) * 0.05f;
                var at = rig.World + Vector3.up * (RiseHeight * rise + bob);
                if (rig.Prop != null)
                {
                    var prop = rig.Prop.transform;
                    prop.position = at;
                    prop.localScale = Vector3.one * (PropSize * Mathf.Max(0f, rise));
                    prop.rotation = Quaternion.Euler(0f, reduced ? 200f : 200f + SpinDegrees * t, 0f);
                }

                rig.Root.anchoredPosition = _popups.WorldToCanvas(rig.World);
                float grow = Eases.Apply(Ease.OutCubic, k);
                float pulse = reduced ? 1f : 0.88f + 0.12f * Mathf.Sin(t * 9f);
                rig.BeamRect.localScale = new Vector3(0.5f + 0.5f * grow, grow, 1f);
                rig.Beam.color = rig.Bright.WithAlpha(0.85f * grow * pulse);
                rig.Core.color = rig.Hot.WithAlpha(0.9f * grow);
                rig.Glow.color = rig.Color.WithAlpha(0.42f * grow);
                return;
            }

            if (!rig.Flying)
            {
                rig.Flying = true;
                rig.FlyFrom = _popups.WorldToCanvas(rig.World + Vector3.up * RiseHeight);
                DestroyProp(rig);
                rig.Flyer.gameObject.SetActive(true);
            }

            float f = Mathf.Clamp01((t - pop - hover) / fly);
            var target = _popups.ScreenOf(_target);
            var control = (rig.FlyFrom + target) * 0.5f + new Vector2(-120f, 120f);
            float e = Eases.Apply(Ease.InOutCubic, f);
            rig.Flyer.anchoredPosition = Vector2.Lerp(Vector2.Lerp(rig.FlyFrom, control, e), Vector2.Lerp(control, target, e), e);
            float size = f < 0.2f ? Mathf.Lerp(0.5f, 1.1f, f / 0.2f) : Mathf.Lerp(1.1f, 0.6f, (f - 0.2f) / 0.8f);
            rig.Flyer.localScale = new Vector3(size, size, 1f);
            rig.Beam.color = rig.Bright.WithAlpha(0.85f * (1f - f));
            rig.Core.color = rig.Hot.WithAlpha(0.9f * (1f - f));
            rig.Glow.color = rig.Color.WithAlpha(0.42f * (1f - f));
            if (f >= 1f) Finish(rig, true);
        }

        private void Finish(Rig rig, bool arrive)
        {
            rig.Live = false;
            Playing = Mathf.Max(0, Playing - 1);
            DestroyProp(rig);
            rig.Root.gameObject.SetActive(false);
            rig.Flyer.gameObject.SetActive(false);
            var arrived = rig.Arrived;
            rig.Arrived = null;
            if (arrive) arrived?.Invoke();
        }

        /// <summary>The model is built for this one drop, so its meshes go with it.</summary>
        private static void DestroyProp(Rig rig)
        {
            if (rig.Prop == null) return;
            foreach (var filter in rig.Prop.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh != null) Destroy(filter.sharedMesh);
            }

            Destroy(rig.Prop);
            rig.Prop = null;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < Pool; i++)
            {
                if (_rigs[i] != null) DestroyProp(_rigs[i]);
            }
        }
    }
}
