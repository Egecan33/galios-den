using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Characters;
using GaliosDen.Game.World;
using UnityEngine;

namespace GaliosDen.Game.Flow
{
    /// <summary>
    /// The shots below: the real corridor on the First Keeper's floor and on
    /// the last one, with the bosses' own models and the heir who beat them.
    /// </summary>
    public sealed partial class ScenePlayer
    {
        private const int KeeperFloor = 15;
        private const int LastFloor = 18;

        /// <summary>How far down the corridor the boss stands from the heir at 0.</summary>
        private const float KeeperZ = 4.6f;
        private const float GalioZ = 4.4f;

        /// <summary>The key in a hand: as tall as an heir's shoulder.</summary>
        private const float KeyInHand = 0.6f;

        private bool _below;
        private BiomeId _biomeBefore;
        private int _floorBefore;
        private Transform _set;
        private Light _lamp;
        private KeeperFall _keeper;
        private CharacterRig _keeperRig;
        private GalioModel _galio;
        private Transform _heldKey;
        private Reach _reach;

        private void EnterDen(SceneShot shot)
        {
            if (!_below)
            {
                InHall = false;
                _below = true;
                Hall.Hide(true);
                SetBelow();
            }

            _c.Hero.Mover.gameObject.SetActive(true);
            _c.Hero.Mover.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            switch (shot)
            {
                case SceneShot.LanternGoesOut:
                    Dark(0f);
                    _keeper.Lantern = 1f;
                    _keeper.Fall = 0f;
                    Lamp(_keeper.LanternPoint, Palette.Torch, 6f, 1.6f);
                    _c.Hero.Mover.gameObject.SetActive(false);
                    Frame(Pose(new Vector3(0.5f, 1.3f, -1.6f), new Vector3(0f, 2.5f, KeeperZ), 46f), Pose(new Vector3(0.35f, 1.5f, -0.3f), new Vector3(0f, 2.45f, KeeperZ), 44f));
                    break;
                case SceneShot.HeirStands:
                    Dark(0.75f);
                    _keeper.Lantern = 0f;
                    _keeper.Fall = 1f;
                    Lamp(new Vector3(0.9f, 1.9f, 1.5f), Palette.Torch, 5f, 2.1f);
                    Frame(Pose(new Vector3(0.75f, 1.1f, 3.4f), new Vector3(-0.05f, 1.3f, 0f), 40f), Pose(new Vector3(0.45f, 1.25f, 2.7f), new Vector3(0f, 1.32f, 0f), 40f));
                    break;
                case SceneShot.WayDown:
                    Dark(0.75f);
                    _keeper.Lantern = 0f;
                    _keeper.Fall = 1f;
                    Lamp(new Vector3(0.5f, 1.6f, -0.9f), Palette.Torch, 5f, 1.8f);
                    Frame(Pose(new Vector3(0.4f, 1.9f, -3.4f), new Vector3(0f, 1.7f, KeeperZ), 46f), Pose(new Vector3(0.9f, 3.1f, -8.2f), new Vector3(0f, 1.6f, KeeperZ), 46f));
                    break;
                case SceneShot.Kneels:
                    Galio(peace: 0f, offer: 0f);
                    Dark(0.15f);
                    Lamp(new Vector3(-0.8f, 1.9f, -0.6f), Palette.Torch, 5f, 1.2f);
                    Frame(Pose(new Vector3(1.5f, 1.25f, -3.9f), new Vector3(0.1f, 2.5f, GalioZ), 48f), Pose(new Vector3(1.2f, 1.45f, -3.1f), new Vector3(0.05f, 2.1f, GalioZ), 48f));
                    break;
                case SceneShot.RedLeaves:
                    Kneeling(peace: 0f, offer: 0f);
                    Dark(0.35f);
                    Lamp(new Vector3(0f, 2.2f, 1.2f), Palette.Torch, 5f, 0.8f);
                    _c.Hero.Mover.gameObject.SetActive(false);
                    Frame(Pose(new Vector3(0.35f, 1.7f, -0.5f), new Vector3(0f, 2.75f, GalioZ), 44f), Pose(new Vector3(0.15f, 1.9f, 0.5f), new Vector3(0f, 2.85f, GalioZ), 42f));
                    break;
                case SceneShot.KeyOffered:
                    Kneeling(peace: 1f, offer: 0f);
                    Dark(0.35f);
                    Lamp(new Vector3(-1f, 2.4f, 1.2f), Palette.Torch, 6f, 1.6f);
                    KeyAt(0f);
                    Frame(Pose(new Vector3(-2.2f, 1.7f, -2.6f), new Vector3(0.3f, 1.9f, 3f), 46f), Pose(new Vector3(-1.7f, 1.6f, -1.7f), new Vector3(0.35f, 1.75f, 3f), 44f));
                    break;
                case SceneShot.KeyTaken:
                    Kneeling(peace: 1f, offer: 1f);
                    Dark(0.35f);
                    Lamp(new Vector3(0.9f, 2f, 1.5f), Palette.Torch, 5f, 1.9f);
                    KeyAt(0f);
                    Frame(Pose(new Vector3(1.2f, 1.35f, 3.4f), new Vector3(-0.1f, 1.25f, 0f), 42f), Pose(new Vector3(0.7f, 1.35f, 2.9f), new Vector3(-0.05f, 1.28f, 0f), 42f));
                    break;
            }
        }

        private void RunDen(SceneShot shot, float t)
        {
            switch (shot)
            {
                case SceneShot.LanternGoesOut:
                {
                    // It gutters twice, catches itself, and is gone on the words "goes out".
                    float flame = _still ? 0f : Gutter(t);
                    _keeper.Lantern = flame;
                    _keeper.Fall = Ramp(3.4f, 5.6f);
                    _lamp.transform.position = _keeper.LanternPoint;
                    _lamp.intensity = 1.6f * flame;
                    Dark(_still ? 0.7f : 0.75f * (1f - flame));
                    if (Cue(1.5f)) Sound(Sfx.Tek, 0.3f, 0.6f);
                    if (Cue(2.3f)) Sound(Sfx.Tek, 0.35f, 0.55f);
                    if (Cue(3.1f)) Sound(Sfx.Toll, 0.6f, 0.75f);
                    if (Cue(4.9f)) Sound(Sfx.Slam, 0.35f, 0.6f);
                    break;
                }

                case SceneShot.Kneels:
                    if (Cue(1.3f))
                    {
                        if (_still) Settle();
                        else _galio.Kneel();
                    }

                    if (Cue(1.3f + 0.62f * 3f)) Sound(Sfx.Slam, 0.6f, 0.65f);
                    break;
                case SceneShot.RedLeaves:
                    _galio.Peace = Ramp(1.2f, 4.2f);
                    if (Cue(1.2f)) Sound(Sfx.Birth, 0.4f, 0.6f);
                    break;
                case SceneShot.KeyOffered:
                    _galio.Offer = Ramp(0.3f, 1.9f);
                    KeyAt(0f);
                    if (Cue(0.4f)) Sound(Sfx.Ratchet, 0.25f, 0.6f);
                    break;
                case SceneShot.KeyTaken:
                    _reach.Amount = Ramp(0.4f, 1.3f);
                    KeyAt(Ramp(1.0f, 2.4f));
                    if (Cue(1.1f)) Sound(Sfx.Tink, 0.4f, 0.6f);
                    if (Cue(2.3f)) Sound(Sfx.Equip, 0.6f, 0.75f);
                    if (Cue(2.5f)) Sound(Sfx.ShrineReveal, 0.35f, 0.75f);
                    break;
            }
        }

        private static float Gutter(float t)
        {
            float flame = 1f;
            flame -= 0.6f * Bump(t, 1.35f, 1.55f, 1.95f);
            flame -= 0.75f * Bump(t, 2.15f, 2.35f, 2.65f);
            if (t > 2.8f) flame *= 1f - Smooth((t - 2.8f) / 0.45f);
            return Mathf.Clamp01(flame);
        }

        private static float Bump(float t, float a, float b, float c) =>
            t <= a || t >= c ? 0f : t < b ? Smooth((t - a) / (b - a)) : 1f - Smooth((t - b) / (c - b));

        /// <summary>Dresses the floor of the scene and builds who stands on it, behind the black.</summary>
        private void SetBelow()
        {
            var dungeon = _c.Dungeon;
            _biomeBefore = dungeon.Theme.Biome;
            _floorBefore = dungeon.Theme.Floor;
            bool keeper = Id == SceneId.KeeperFalls;
            dungeon.HideStairs();
            dungeon.ClearExit();
            dungeon.SetBiome(BiomeId.Deep, keeper ? KeeperFloor : LastFloor, true);
            dungeon.Follow(0f);
            _set = new GameObject("SceneSet").transform;
            _lamp = dungeon.Kit.Lamp(_set, Vector3.up, Palette.Torch, 5f, 1.5f);
            Dress();
            var place = new GameObject("Boss").transform;
            place.SetParent(_set, false);
            place.position = new Vector3(0f, 0f, keeper ? KeeperZ : GalioZ);
            if (keeper)
            {
                _keeperRig = _c.Cast.Enemy(place, EnemyCatalog.FirstKeeper);
                _keeper = new KeeperFall(_keeperRig);
            }
            else
            {
                _galio = GalioModel.Of(_c.Cast.Enemy(place, EnemyCatalog.UltimateGalio));
                _heldKey = dungeon.Kit.Instance(_set, GateKey.Mesh(dungeon.Kit), Vector3.zero, Vector3.zero, Vector3.one * KeyInHand);
                _heldKey.gameObject.SetActive(false);
                var glow = dungeon.Kit.LiveShine(_heldKey, MeshFactory.Quad, new Vector3(0f, GateKey.Length * 0.5f, 0.12f), new Vector3(1.6f, 3.6f, 1f), HallView.GoldEyes.WithAlpha(0.16f));
                glow.localRotation = Quaternion.identity;
                _reach = new Reach(_c.Hero.Rig);
            }
        }

        /// <summary>The heir of the scene in the heir's place: whoever did it, or the one who lives now.</summary>
        private void Dress()
        {
            _dress(_script.Hero ?? _c.Progression.Bloodline.Current);
            if (_c.Hero.Rig != null) _c.Hero.Rig.walk = 0f;
        }

        private void Lamp(Vector3 at, Color color, float range, float intensity)
        {
            _lamp.transform.position = at;
            _lamp.color = color;
            _lamp.range = range;
            _lamp.intensity = intensity;
        }

        /// <summary>Turns the floor's own light down: 0 as the floor is, 1 nearly nothing left of it.</summary>
        private void Dark(float amount)
        {
            var own = Atmosphere.From(_c.Dungeon.Biome);
            var dark = own;
            dark.Fog = Color.Lerp(own.Fog, Color.black, 0.8f);
            dark.FogStart = own.FogStart * 0.6f;
            dark.FogEnd = own.FogEnd * 0.6f;
            dark.AmbientTop = own.AmbientTop * 0.35f;
            dark.AmbientBottom = own.AmbientBottom * 0.35f;
            dark.KeyIntensity = own.KeyIntensity * 0.2f;
            WorldAtmosphere.Current.SetOverride(Atmosphere.Lerp(own, dark, Mathf.Clamp01(amount)), true);
        }

        private void Galio(float peace, float offer)
        {
            _galio.Peace = peace;
            _galio.Offer = offer;
            _heldKey.gameObject.SetActive(false);
            _reach.Amount = 0f;
        }

        /// <summary>He is already down when the shot begins, however quickly the one before was tapped away.</summary>
        private void Kneeling(float peace, float offer)
        {
            Galio(peace, offer);
            Settle();
        }

        private void Settle() => _galio.KneelAtOnce();

        /// <summary>The key between his open hand (0) and the heir's (1), upright by the heir's side at the end.</summary>
        private void KeyAt(float given)
        {
            _heldKey.gameObject.SetActive(true);
            _galio.ShowKey(false);
            var hand = _galio.OpenHand.position;
            // Across his palm, the bow to his left; then on the floor by the heir with the bow at the shoulder.
            var lying = Quaternion.Euler(0f, 12f, 82f);
            var from = hand + new Vector3(0f, 0.34f, -0.12f) - lying * Vector3.up * (GateKey.Length * 0.5f * KeyInHand);
            var to = _c.Hero.Mover.position + new Vector3(-0.62f, 0.02f, 0.34f);
            var arc = Vector3.up * (0.35f * Mathf.Sin(given * Mathf.PI));
            _heldKey.SetPositionAndRotation(Vector3.Lerp(from, to, given) + arc, Quaternion.Slerp(lying, Quaternion.Euler(0f, 0f, 4f), given));
        }

        private void StrikeDen()
        {
            if (!_below) return;
            _below = false;
            _reach?.Release();
            _reach = null;
            _keeper = null;
            _keeperRig = null;
            _galio = null;
            _heldKey = null;
            _lamp = null;
            if (_set != null) Object.Destroy(_set.gameObject);
            _set = null;
            _c.Dungeon.SetBiome(_biomeBefore, _floorBefore, true);
            WorldAtmosphere.Current.ClearOverride(true);
        }

        /// <summary>
        /// The heir's free hand going out to the key: laid over whatever the
        /// heir's own idle does, and taken off again with <see cref="Release"/>.
        /// </summary>
        private sealed class Reach : RigActions
        {
            private readonly CharacterRig _rig;
            private readonly RigActions _own;

            public Reach(CharacterRig rig)
            {
                _rig = rig;
                _own = rig.actions;
                rig.actions = this;
            }

            public float Amount { get; set; }

            public void Release()
            {
                if (_rig != null && _rig.actions == this) _rig.actions = _own;
            }

            public override void Tick(CharacterRig rig, float dt)
            {
                _own?.Tick(rig, dt);
                if (Amount <= 0f) return;
                rig.act.Off = Vector3.Lerp(rig.act.Off, new Vector3(-58f, 0f, -16f), Amount);
                rig.act.OffWeight = Mathf.Max(rig.act.OffWeight, Amount);
                rig.act.HeadEuler += new Vector3(-6f * Amount, 0f, 0f);
            }
        }
    }
}
