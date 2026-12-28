using System.Collections.Generic;
using GaliosDen.Core.Minigames;
using GaliosDen.Game.Art;
using GaliosDen.Game.Fx;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// The setpiece for an event room, standing in the corridor ahead of the
    /// hero and dressed in the current biome's stone. Each room names the
    /// transforms its minigame acts on (the lock, the lanes, the glyph centre,
    /// the flasks, the holes, the anvil, the winch), so the minigame interface can map
    /// them to the screen with <see cref="Camera.WorldToScreenPoint(Vector3)"/>,
    /// and offers a camera pose that frames them on a portrait screen.
    ///
    /// Anchor names, all children of <see cref="Origin"/>:
    /// Lockpick "Lock" (keyhole, facing the camera), "Chest";
    /// SpikeRun "Lane0".."Lane2" (left to right, at the near edge, +z along the lane) each with a child "End";
    /// RuneDoor "GlyphCenter" (on the door face, <see cref="GlyphRadius"/> across);
    /// Brew "Flask0".."Flask3" (0 back left, 1 back right, 2 front left, 3 front right), "Cauldron";
    /// RatChase "Hole0".."Hole5" (row by row from the top left, as seen);
    /// Temper "Anvil" (the strike point), "Hammer", "Blade";
    /// SkullCups "Table" (the felt where the cups play), "Dealer";
    /// DartHall "Guard" (the niche the darts fly at, facing the camera);
    /// ChainHaul "Winch" (the drum the chain winds on), "Water" (where the chain goes under).
    /// </summary>
    public sealed class EventRoomView : MonoBehaviour
    {
        /// <summary>How far ahead of the hero a room's origin stands when shown without a position.</summary>
        public const float RoomAhead = 6f;

        /// <summary>Radius of the rune door's glyph circle in world units.</summary>
        public const float GlyphRadius = RoomBuilder.GlyphRadius;

        /// <summary>Length of each spike lane in world units, from its anchor to its "End".</summary>
        public const float LaneLength = RoomBuilder.LaneLength;

        private const float FlashSeconds = 0.4f;

        /// <summary>The share of a flash spent coming up: about three frames, so it swells instead of popping on.</summary>
        private const float FlashRise = 0.12f;

        private readonly Dictionary<string, Transform> _anchors = new Dictionary<string, Transform>();
        private DungeonView _dungeon;
        private WorldKit _kit;
        private WorldFx _fx;
        private Transform _root;
        private WorldMotion _motion;
        private RoomBuilder.Result _built;
        private readonly List<Mesh> _owned = new List<Mesh>();
        private WorldBaker.Baked _baked;
        private Transform _flash;
        private Renderer _flashRenderer;
        private Color _flashColor;
        private float _flashAge = -1f;
        private float _flashSize = 1f;
        private float _resolveAge = -1f;
        private bool _resolvedWell;

        /// <summary>The room on show, if any.</summary>
        public MinigameId Current { get; private set; }

        public bool Showing => _root != null;

        /// <summary>The room's root: its position is the room's origin on the corridor.</summary>
        public Transform Origin => _root;

        /// <summary>A pose framing the room's interactive parts for a portrait screen. Valid while showing.</summary>
        public CameraPose CameraPose { get; private set; }

        /// <summary>Where the hero should stand to face the room.</summary>
        public Vector3 HeroSpot => _root != null ? _root.position + new Vector3(0, 0, -RoomBuilder.HeroBack) : Vector3.zero;

        public IReadOnlyDictionary<string, Transform> Anchors => _anchors;

        // Typed shortcuts for each room's anchors (null when another room is shown).
        public Transform Lock => Anchor("Lock");
        public Transform GlyphCenter => Anchor("GlyphCenter");
        public Transform Cauldron => Anchor("Cauldron");
        public Transform Anvil => Anchor("Anvil");
        public Transform Hammer => Anchor("Hammer");
        public Transform Blade => Anchor("Blade");
        public Transform[] Lanes => Many("Lane", 3);
        public Transform[] Flasks => Many("Flask", 4);
        public Transform[] Holes => Many("Hole", 6);

        public void Initialise(DungeonView dungeon, WorldKit kit, WorldFx fx)
        {
            _dungeon = dungeon;
            _kit = kit;
            _fx = fx;
        }

        /// <summary>Shows a room a little ahead of where the corridor was last built.</summary>
        public void Show(MinigameId id) => Show(id, _dungeon.FollowZ + RoomAhead);

        /// <summary>Shows a room with its origin at a corridor z. Replaces any room already shown.</summary>
        public void Show(MinigameId id, float z)
        {
            Hide();
            Current = id;
            _root = new GameObject("Room " + id).transform;
            _root.SetParent(transform, false);
            _root.position = new Vector3(0, 0, z);
            var staticRoot = new GameObject("Static").transform;
            staticRoot.SetParent(_root, false);
            _motion = _root.gameObject.AddComponent<WorldMotion>();

            var theme = _dungeon.Biome ?? BiomeThemes.For(Core.World.BiomeId.Crypt);
            var build = new RoomBuilder(_kit, _fx, theme, staticRoot, _root, _motion, _anchors);
            _built = build.Build(id);
            _baked = WorldBaker.Bake(staticRoot, _kit.Art);
            foreach (var mesh in build.Scratch) WorldKit.Discard(mesh);
            _owned.AddRange(build.Owned);

            CameraPose = _built.CameraAspect > 0f
                ? new CameraPose(_root.TransformPoint(_built.CameraPosition), _root.TransformPoint(_built.CameraFocus), _built.CameraFov, _built.CameraAspect, true)
                : new CameraPose(_root.TransformPoint(_built.CameraPosition), _root.TransformPoint(_built.CameraFocus), _built.CameraFov);
            _flash = _kit.LiveShine(_root, MeshFactory.Quad, Vector3.zero, Vector3.one, Color.clear).transform;
            _flashRenderer = _flash.GetComponent<Renderer>();
            _flash.gameObject.SetActive(false);
            _resolveAge = -1f;
        }

        public void Hide()
        {
            _anchors.Clear();
            if (_baked != null) _baked.Release();
            foreach (var mesh in _owned) WorldKit.Discard(mesh);
            _owned.Clear();
            _baked = null;
            if (_root != null) WorldKit.Discard(_root.gameObject);
            _root = null;
            _motion = null;
            _built = null;
            _flash = null;
            _flashAge = -1f;
            _resolveAge = -1f;
        }

        public Transform Anchor(string name) => _anchors.TryGetValue(name, out var t) ? t : null;

        /// <summary>
        /// Flashes a soft disc of light on an anchor: a flask lighting up in a
        /// Brew sequence, a hole the rat just left, a hammer beat landing.
        /// </summary>
        public void Highlight(Transform anchor, Color color, float size = 1.2f)
        {
            if (_flash == null || anchor == null) return;
            var camera = Camera.main;
            _flash.position = anchor.position + (camera != null ? (camera.transform.position - anchor.position).normalized * 0.25f : Vector3.zero);
            _flash.rotation = camera != null ? Quaternion.LookRotation(_flash.position - camera.transform.position) : Quaternion.identity;
            _flashSize = size;
            _flashColor = color;
            DrawFlash(0f);
            _flashAge = 0f;
            _flash.gameObject.SetActive(true);
        }

        /// <summary>
        /// Plays the room's outcome. Lockpick: the lid flies open (or snaps
        /// shut). Rune Door: the leaves part (or the seal flares red). The
        /// others flare their centrepiece.
        /// </summary>
        public void Resolve(bool success)
        {
            if (_built == null) return;
            _resolvedWell = success;
            _resolveAge = 0f;
            var focus = _built.Focus != null ? _built.Focus : _root;
            Highlight(focus, success ? Palette.Perfect : Palette.Miss, 2.4f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_flashAge >= 0f && _flash != null)
            {
                _flashAge += dt;
                DrawFlash(Mathf.Clamp01(_flashAge / FlashSeconds));
                if (_flashAge >= FlashSeconds)
                {
                    _flashAge = -1f;
                    _flash.gameObject.SetActive(false);
                }
            }

            if (_resolveAge >= 0f && _built != null)
            {
                _resolveAge += dt;
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_resolveAge / RoomBuilder.ResolveSeconds));
                _built.Resolve?.Invoke(_resolvedWell, e);
                if (_resolveAge >= RoomBuilder.ResolveSeconds) _resolveAge = -1f;
            }
        }

        /// <summary>One moment of the flash, 0 to 1: up at once, then thinning out as it spreads.</summary>
        private void DrawFlash(float u)
        {
            float rise = Mathf.Clamp01(0.35f + 0.65f * u / FlashRise);
            float k = 1f - Mathf.Clamp01((u - FlashRise) / (1f - FlashRise));
            _flash.localScale = Vector3.one * (_flashSize * Mathf.Lerp(0.8f, 1.15f, 1f - (1f - u) * (1f - u)));
            _kit.Tint(_flashRenderer, _flashColor.WithAlpha(_flashColor.a * rise * k * k));
        }

        private Transform[] Many(string prefix, int count)
        {
            if (!_anchors.ContainsKey(prefix + "0")) return null;
            var result = new Transform[count];
            for (int i = 0; i < count; i++) result[i] = Anchor(prefix + i);
            return result;
        }

        private void OnDestroy() => Hide();
    }
}
