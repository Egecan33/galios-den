using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Fx;
using GaliosDen.Game.World;
using UnityEngine;

namespace GaliosDen.Game.Flow
{
    /// <summary>
    /// The shots below: the real corridor on the fallen boss's own floor, the
    /// boss's own model and the heir who beat them. The camera stays on one
    /// side of the line between the two (to the heir's right) in every shot, so
    /// the heir always looks the same way across the cut.
    /// </summary>
    public sealed partial class ScenePlayer
    {
        /// <summary>The key in a hand: as tall as an heir's shoulder.</summary>
        private const float KeyInHand = 0.6f;

        private BossId? _boss;
        private float _bossZ;
        private float _z0;
        private bool _below;
        private bool _dressedFloor;
        private BiomeId _biomeBefore;
        private int _floorBefore;
        private Vector3 _heirBefore;
        private Quaternion _heirTurnBefore;
        private Transform _set;
        private Light _lamp;
        private CharacterRig _bossRig;
        private WardenActing _warden;
        private GalioModel _galio;
        private Transform _bossPlace;
        private Transform _heldKey;
        private Transform _shut;
        private HeirActing _heir;
        private ParticleSystem _motes;

        /// <summary>A point of the set: x to the heir's right, z down the corridor from where the heir stands.</summary>
        private Vector3 At(float x, float y, float z) => new Vector3(x, y, z + _z0);

        private CameraPose Den(float x, float y, float z, float lx, float ly, float lz, float fov) => Pose(At(x, y, z), At(lx, ly, lz), fov);

        /// <summary>
        /// A camera standing <paramref name="off"/> from a subject and turned so
        /// that the subject lies at (<paramref name="u"/>, <paramref name="v"/>) of
        /// the framed picture. Between the bars the middle is 0.55 high, and a
        /// face sits well a little over it.
        /// </summary>
        private CameraPose On(Vector3 subject, Vector3 off, float fov, float u = 0.5f, float v = 0.6f)
        {
            _subject = subject;
            float half = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * off.magnitude;
            var right = Vector3.Cross(Vector3.up, -off).normalized;
            var up = Vector3.Cross(-off, right).normalized;
            return Pose(subject + off, subject - right * ((2f * u - 1f) * half * Aspect) - up * ((2f * v - 1f) * half), fov);
        }

        private static Vector3 HeadOf(Transform who, float height) => who.position + Vector3.up * height;

        /// <summary>Between the eyes of somebody, posed as they were just told to be.</summary>
        private static Vector3 FaceOf(CharacterRig rig)
        {
            rig.Tick(1f / 60f);
            var sum = Vector3.zero;
            int eyes = 0;
            foreach (var eye in rig.eyes)
            {
                if (eye == null) continue;
                sum += eye.position;
                eyes++;
            }

            if (eyes > 0) return sum / eyes;
            return rig.head != null ? rig.head.position + Vector3.up * 0.15f : rig.transform.position + Vector3.up * 1.4f;
        }

        private Vector3 HeirFace() => FaceOf(_c.Hero.Rig);

        private Vector3 BossFace() => FaceOf(_bossRig);

        /// <summary>How far down the corridor each stands from the heir at 0.</summary>
        private static float PlaceOf(BossId boss)
        {
            switch (boss)
            {
                case BossId.Galio: return 2.7f;
                case BossId.Hexmother: return 3.2f;
                case BossId.Colossus: return 3.5f;
                case BossId.ShadeKnight: return 2.9f;
                case BossId.FirstKeeper: return 4.6f;
                default: return 4.4f;
            }
        }

        private static int FloorOf(BossId boss) =>
            boss == BossId.UltimateGalio ? 18 : BossCatalog.Get(boss).Id == BossId.Galio ? 3 : 3 * ((int)boss + 1);

        /// <summary>Builds everybody the scene needs, once, behind the black.</summary>
        private void SetThePlace()
        {
            _boss = Scenes.BossOf(Id);
            _below = false;
            InHall = false;
            _z0 = _here ? _c.Hero.Z : 0f;
            _heirBefore = _c.Hero.Mover.position;
            _heirTurnBefore = _c.Hero.Mover.rotation;
            _dressedFloor = false;
            var dungeon = _c.Dungeon;
            if (_boss.HasValue && !_here)
            {
                _biomeBefore = dungeon.Theme.Biome;
                _floorBefore = dungeon.Theme.Floor;
                _dressedFloor = true;
                int floor = FloorOf(_boss.Value);
                dungeon.ClearExit();
                dungeon.SetBiome(BiomeCatalog.BiomeFor(floor), floor, true);
                dungeon.Follow(0f);
            }

            // In a run the heir stands there already, in the gear they fought in.
            if (!_here) _dress(_script.Hero ?? _c.Progression.Bloodline.Current);
            if (_c.Hero.Rig != null)
            {
                _c.Hero.Rig.walk = 0f;
                _heir = new HeirActing(_c.Hero.Rig);
            }

            if (!_boss.HasValue) return;
            _set = new GameObject("SceneSet").transform;
            _lamp = dungeon.Kit.Lamp(_set, Vector3.up, Palette.Torch, 5f, 1.5f);
            _bossZ = PlaceOf(_boss.Value);
            _bossPlace = new GameObject("Boss").transform;
            _bossPlace.SetParent(_set, false);
            _bossPlace.position = At(0f, 0f, _bossZ);
            _bossRig = _c.Cast.Enemy(_bossPlace, EnemyCatalog.BossDefinition(_boss.Value));
            _galio = GalioModel.Of(_bossRig);
            if (_galio == null) _warden = new WardenActing(_bossRig, _boss.Value);
            switch (_boss.Value)
            {
                case BossId.Hexmother:
                    SceneFx.Pages(_c.Art, _set, At(0f, 4.2f, 3.3f), new Vector3(4f, 0.4f, 2.6f));
                    break;
                case BossId.ShadeKnight:
                    _motes = SceneFx.Motes(_c.Art, _set, At(0f, 1f, _bossZ), new Vector3(1.1f, 1.7f, 0.8f), Palette.MonkOnly.WithAlpha(0.8f), 46f);
                    break;
                case BossId.FirstKeeper:
                    BuildShadow();
                    // His eyes are cut into the face: what goes out in them is covered.
                    _shut = dungeon.Kit.Solid(_bossRig.head, GalioShapes.Block, new Vector3(0f, 0.072f, -0.268f), new Vector3(0.31f, 0.075f, 0.03f), Palette.Hex(0x0C0910));
                    _shut.gameObject.SetActive(false);
                    break;
                case BossId.UltimateGalio:
                    _heldKey = dungeon.Kit.Instance(_set, GateKey.Mesh(dungeon.Kit), Vector3.zero, Vector3.zero, Vector3.one * KeyInHand);
                    _heldKey.gameObject.SetActive(false);
                    break;
            }
        }

        private void EnterDen(SceneShot shot)
        {
            if (!_below)
            {
                _below = true;
                InHall = false;
                Hall.Hide(true);
            }

            _bossPlace.gameObject.SetActive(true);
            _bossPlace.SetPositionAndRotation(At(0f, 0f, _bossZ), Quaternion.identity);
            _bossPlace.localScale = Vector3.one;
            _lamp.gameObject.SetActive(true);
            _c.Hero.Mover.gameObject.SetActive(true);
            HeirAt(0f, 0f, 0f);
            _heir.Rest();
            Vector3 face, leant;
            switch (shot)
            {
                // ---------- Floor 3: a statue on one knee ----------
                case SceneShot.PastTheStatue:
                    // Over the heir's shoulder: it is a statue again, until two eyes light in it.
                    Statue(embers: 0.04f);
                    Dark(0.5f, 7f);
                    Lamp(At(1.5f, 2.2f, 0.4f), Palette.Torch, 6f, 1.4f);
                    HeirAt(-0.45f, -0.6f, 0f);
                    Frame(Den(0.85f, 1.6f, -5.4f, -0.1f, 1.55f, 2.7f, 41f), Den(0.65f, 1.6f, -4.5f, -0.1f, 1.65f, 2.7f, 41f));
                    break;
                case SceneShot.BehindYou:
                    // The heir has walked on, toward us. Behind, out of the light, something large has turned round, and gets up.
                    Statue(embers: 0.3f);
                    _bossPlace.SetPositionAndRotation(At(-0.05f, 0f, -1.4f), Quaternion.Euler(0f, 180f, 0f));
                    Dark(0.55f, 4f);
                    Lamp(At(0.9f, 2.0f, 5.7f), Palette.Torch, 4f, 1.6f);
                    HeirAt(-0.24f, 3.2f, 0f);
                    Frame(Den(0.6f, 1.5f, 6.8f, 0.02f, 1.62f, 3.9f, 43f), Den(0.5f, 1.5f, 6.7f, 0.02f, 1.7f, 3.9f, 43f));
                    break;
                case SceneShot.StoneGetsUp:
                    // Turned round and on his feet. He does nothing. That is the joke.
                    _galio.Stand();
                    _galio.Embers = 1f;
                    _bossRig.eyelids = 0f;
                    _galio.Look = new Vector2(-12f, 0f);
                    _bossPlace.SetPositionAndRotation(At(0.3f, 0f, -1.0f), Quaternion.Euler(0f, 180f, 0f));
                    Dark(0.45f, 8f);
                    Lamp(At(1.5f, 1.4f, 1.8f), Palette.Torch, 6f, 1.5f);
                    HeirAt(-0.35f, 3.3f, 180f);
                    Frame(Den(0.5f, 1.25f, 6.9f, -0.05f, 1.75f, -1f, 47f), Den(0.45f, 1.25f, 6.7f, -0.05f, 1.8f, -1f, 47f));
                    Sound(Sfx.Dum, 0.9f, 0.62f);
                    break;

                // ---------- Floor 6: a woman who writes ----------
                case SceneShot.PagesFall:
                    Fallen(1f);
                    _warden.Look = new Vector2(-6f, 0f);
                    _warden.Settle();
                    Dark(0.4f, 6f);
                    Lamp(At(1.1f, 2.7f, 2.0f), HexLight, 6f, 1.6f);
                    HeirAt(-0.55f, 0f, 0f);
                    Frame(Den(1.0f, 1.7f, -3.8f, -0.1f, 1.45f, 3.2f, 43f), Den(0.75f, 1.6f, -3.0f, -0.1f, 1.45f, 3.2f, 43f));
                    break;
                case SceneShot.SheLooksUp:
                    Fallen(1f);
                    _warden.Look = new Vector2(-6f, 0f);
                    _warden.Settle();
                    Dark(0.5f, 3.5f);
                    Lamp(At(0.9f, 1.9f, 1.5f), HexLight, 5f, 1.8f);
                    _c.Hero.Mover.gameObject.SetActive(false);
                    face = BossFace();
                    Frame(On(face, new Vector3(0.75f, -0.25f, -2.4f), 42f), On(face, new Vector3(0.6f, -0.2f, -1.9f), 41f));
                    break;
                case SceneShot.TheOtherOne:
                    // Her words, the heir's face.
                    Fallen(1f);
                    Dark(0.55f, 2.6f);
                    Lamp(At(0.7f, 1.7f, 1.6f), HexLight, 4f, 1.9f);
                    _heir.Look = new Vector2(-9f, 12f);
                    _heir.Settle();
                    face = HeirFace();
                    Frame(On(face, new Vector3(0.75f, 0f, 2.75f), 38f), On(face, new Vector3(0.62f, 0f, 2.35f), 37f));
                    break;

                // ---------- Floor 9: a heap of people ----------
                case SceneShot.WhatItIsMadeOf:
                    // From the floor up over the ribs, one skull after another.
                    Fallen(1f);
                    Dark(0.35f, 5f);
                    Lamp(At(-1.5f, 0.35f, 2.3f), Palette.Ember, 6f, 2.2f);
                    _c.Hero.Mover.gameObject.SetActive(false);
                    Frame(Den(1.35f, 0.75f, 0.1f, 0.25f, 0.5f, 3.5f, 44f), Den(1.0f, 1.55f, -0.9f, 0f, 1.95f, 3.5f, 46f));
                    break;
                case SceneShot.TheyLeave:
                    Fallen(1f);
                    _warden.Look = new Vector2(4f, 0f);
                    _warden.Settle();
                    Dark(0.5f, 5f);
                    Lamp(At(-1.3f, 0.6f, 2.2f), Palette.Ember, 6f, 1.7f);
                    _c.Hero.Mover.gameObject.SetActive(false);
                    _view.PrepareNames(NoNames, SoulsLeaving);
                    Frame(Den(0.95f, 1.5f, -0.9f, 0.02f, 1.95f, 3.5f, 45f), Den(0.8f, 1.7f, -1.5f, 0.02f, 2.6f, 3.5f, 47f));
                    break;
                case SceneShot.OneStops:
                    // The heir's face, and one light that is in no hurry.
                    Fallen(1f);
                    _warden.Light = 0.05f;
                    Dark(0.65f, 2.8f);
                    Lamp(At(0.5f, 1.6f, 1.2f), Palette.Ember, 3.2f, 1.5f);
                    _view.PrepareNames(NoNames, SoulsLeaving);
                    _heir.Look = new Vector2(12f, 8f);
                    _heir.Settle();
                    face = HeirFace();
                    Frame(On(face, new Vector3(0.75f, 0f, 2.75f), 38f, 0.56f, 0.58f), On(face, new Vector3(0.64f, 0f, 2.4f), 38f, 0.56f, 0.57f));
                    break;

                // ---------- Floor 12: the first of the house ----------
                case SceneShot.SameStance:
                    Fallen(1f);
                    Dark(0.4f, 6f);
                    Lamp(At(1.2f, 2.3f, 1.4f), CourtLight, 6f, 1.6f);
                    HeirAt(-0.5f, -0.3f, 0f);
                    Frame(Den(0.95f, 1.45f, -4.0f, -0.12f, 1.05f, 2.9f, 41f), Den(0.72f, 1.35f, -3.2f, -0.12f, 1.05f, 2.9f, 41f));
                    break;
                case SceneShot.UnderTheHelmet:
                    Fallen(1f);
                    Dark(0.55f, 3f);
                    Lamp(At(0.8f, 1.9f, 1.4f), CourtLight, 4f, 1.7f);
                    _c.Hero.Mover.gameObject.SetActive(false);
                    face = BossFace();
                    Frame(On(face, new Vector3(0.75f, -0.35f, -2.3f), 41f), On(face, new Vector3(0.58f, -0.28f, -1.9f), 40f));
                    break;
                case SceneShot.NeverHeard:
                    Fallen(1f);
                    Dark(0.55f, 2.6f);
                    Lamp(At(0.7f, 1.8f, 1.6f), CourtLight, 4f, 1.8f);
                    _heir.Look = new Vector2(-4f, 10f);
                    _heir.Settle();
                    face = HeirFace();
                    Frame(On(face, new Vector3(0.75f, -0.05f, 2.75f), 39f), On(face, new Vector3(0.62f, -0.15f, 2.4f), 39f, 0.5f, 0.58f));
                    break;
                case SceneShot.CourtEmpties:
                    // He goes the way a held breath goes. The heir keeps standing the way he taught them to.
                    Fallen(1f);
                    Dark(0.5f, 6f);
                    Lamp(At(0.9f, 2.3f, 1.4f), CourtLight, 6f, 1.3f);
                    HeirAt(-0.62f, 0.2f, 0f);
                    _heir.Bow = 0.5f;
                    _heir.Settle();
                    Frame(Den(0.95f, 1.5f, -3.6f, -0.05f, 1.1f, 2.9f, 44f), Den(0.95f, 1.8f, -4.6f, -0.05f, 1.15f, 2.9f, 44f));
                    break;

                // ---------- Floor 15: the First Keeper ----------
                case SceneShot.KeeperStands:
                    Fallen(0.35f);
                    Dark(0.35f, 8f);
                    Lamp(_warden.LightPoint, Palette.Torch, 7f, 1.7f);
                    HeirAt(-0.55f, -0.2f, 0f);
                    Frame(Den(1.2f, 1.35f, -4.9f, -0.1f, 2.05f, 4.6f, 46f), Den(0.95f, 1.45f, -3.9f, -0.1f, 2.15f, 4.6f, 46f));
                    break;
                case SceneShot.KeeperFace:
                    // Up from the lock on his chest to the face.
                    Fallen(0.35f);
                    _warden.Look = new Vector2(8f, 0f);
                    _warden.Settle();
                    Dark(0.5f, 6f);
                    Lamp(_warden.LightPoint, Palette.Torch, 6f, 1.7f);
                    _c.Hero.Mover.gameObject.SetActive(false);
                    face = BossFace();
                    Frame(On(face - new Vector3(0f, 1.05f, 0.25f), new Vector3(0.9f, -0.35f, -3.5f), 42f, 0.5f, 0.56f), On(face, new Vector3(0.65f, -0.9f, -4.1f), 40f, 0.5f, 0.6f));
                    break;
                case SceneShot.HeirListens:
                    Fallen(0.35f);
                    Dark(0.55f, 2.8f);
                    Lamp(At(0.85f, 1.75f, 1.7f), Palette.Torch, 4.5f, 2f);
                    _heir.Look = new Vector2(14f, 6f);
                    _heir.Settle();
                    face = HeirFace();
                    Frame(On(face, new Vector3(0.85f, -0.05f, 2.75f), 38f), On(face, new Vector3(0.68f, -0.02f, 2.4f), 37f));
                    break;
                case SceneShot.KeeperLeans:
                    Fallen(0.4f);
                    _warden.Look = new Vector2(6f, 0f);
                    _warden.Settle();
                    Dark(0.6f, 5f);
                    Lamp(_warden.LightPoint, Palette.Torch, 6f, 1.6f);
                    _c.Hero.Mover.gameObject.SetActive(false);
                    face = BossFace();
                    _warden.Lean = 9f;
                    leant = BossFace();
                    _warden.Lean = 0f;
                    Frame(On(face, new Vector3(0.75f, -1.0f, -4.3f), 40f), On(leant, new Vector3(0.55f, -0.75f, -3.4f), 40f, 0.5f, 0.62f));
                    break;
                case SceneShot.LanternOffered:
                    // The lantern comes toward us; his face stays behind it.
                    Fallen(0.4f);
                    _warden.Look = new Vector2(4f, 0f);
                    _warden.Lean = 5f;
                    _warden.Settle();
                    Dark(0.6f, 6f);
                    Lamp(_warden.LightPoint, Palette.Torch, 7f, 1.9f);
                    HeirAt(-0.75f, 0.2f, 0f);
                    Frame(Den(1.55f, 1.5f, -3.3f, 0.35f, 2.15f, 4.2f, 47f), Den(1.4f, 1.5f, -2.7f, 0.4f, 2.2f, 4.0f, 47f));
                    break;
                case SceneShot.HeirRefuses:
                    Fallen(0.4f);
                    _warden.Offer = 1f;
                    Dark(0.55f, 2.8f);
                    Lamp(At(0.75f, 1.45f, 1.5f), Palette.Torch, 4f, 2.2f);
                    _heir.Look = new Vector2(-12f, 14f);
                    _heir.Settle();
                    // His lantern would swing between us and the heir's face.
                    _bossPlace.gameObject.SetActive(false);
                    face = HeirFace();
                    Frame(On(face, new Vector3(0.8f, 0.05f, 2.85f), 40f), On(face, new Vector3(0.72f, 0.05f, 2.65f), 40f));
                    break;
                case SceneShot.LanternGoesOut:
                    Fallen(0.4f);
                    _warden.Offer = 1f;
                    _warden.Lean = 5f;
                    Dark(0.6f, 5f);
                    _c.Hero.Mover.gameObject.SetActive(false);
                    _bossRig.Tick(1f / 60f);
                    face = _warden.LightPoint;
                    Lamp(face + BeforeTheGlass, Palette.Torch, 4f, 0.6f);
                    _warden.Light = 0.7f;
                    _warden.Haze = 0.6f;
                    Frame(On(face, new Vector3(0.6f, -0.1f, -3.1f), 42f, 0.52f, 0.55f), On(face, new Vector3(0.5f, -0.05f, -2.8f), 41f, 0.52f, 0.55f));
                    break;
                case SceneShot.WayDown:
                    Fallen(1f);
                    _warden.Light = 0f;
                    _warden.Dim = 0.75f;
                    _shut.gameObject.SetActive(true);
                    Dark(0.8f, 8f);
                    Lamp(At(0.6f, 1.7f, -1.0f), Palette.Torch, 5f, 1.7f);
                    Frame(Den(0.75f, 1.8f, -3.4f, 0f, 1.75f, 4.6f, 47f), Den(1.0f, 2.7f, -6.6f, 0f, 1.75f, 4.6f, 47f));
                    break;

                // ---------- Floor 18: Gabalio ----------
                case SceneShot.Kneels:
                    Galio(peace: 0f, offer: 0f, kneeling: false);
                    Dark(0.3f, 8f);
                    Lamp(At(1.4f, 2.4f, 1.0f), RedLight, 6f, 1.3f);
                    HeirAt(-0.6f, -0.2f, 0f);
                    Frame(Den(1.3f, 1.55f, -4.9f, -0.05f, 2.0f, 4.4f, 48f), Den(1.05f, 1.45f, -4.1f, -0.05f, 1.85f, 4.4f, 48f));
                    break;
                case SceneShot.HeadBowed:
                    Galio(peace: 0f, offer: 0f, kneeling: true);
                    Dark(0.45f, 6f);
                    Lamp(At(1.2f, 2.6f, 1.2f), RedLight, 6f, 1.3f);
                    _c.Hero.Mover.gameObject.SetActive(false);
                    face = BossFace();
                    Frame(On(face, new Vector3(1.05f, -0.95f, -4.7f), 45f, 0.5f, 0.62f), On(face, new Vector3(0.8f, -0.8f, -3.9f), 44f, 0.5f, 0.62f));
                    break;
                case SceneShot.RedLeaves:
                    Galio(peace: 0f, offer: 0f, kneeling: true);
                    _galio.Look = new Vector2(16f, 0f);
                    Dark(0.55f, 5f);
                    Lamp(At(0.9f, 2.8f, 1.6f), RedLight, 5f, 1.2f);
                    _c.Hero.Mover.gameObject.SetActive(false);
                    face = BossFace();
                    Frame(On(face, new Vector3(0.75f, -0.75f, -3.7f), 42f), On(face, new Vector3(0.6f, -0.65f, -3.2f), 42f));
                    break;
                case SceneShot.KeyOffered:
                    Galio(peace: 1f, offer: 0f, kneeling: true);
                    _galio.Look = new Vector2(10f, 0f);
                    Dark(0.4f, 6f);
                    Lamp(At(1.6f, 2.7f, 0.4f), Palette.Torch, 6f, 1.7f);
                    _c.Hero.Mover.gameObject.SetActive(false);
                    KeyAt(0f);
                    Frame(Den(1.9f, 1.75f, -3.3f, 0.75f, 2.2f, 2.7f, 47f), Den(1.75f, 1.75f, -2.8f, 0.75f, 2.25f, 2.7f, 47f));
                    break;
                case SceneShot.KeyTaken:
                    Galio(peace: 1f, offer: 1f, kneeling: true);
                    Dark(0.5f, 3.6f);
                    Lamp(At(0.25f, 1.9f, 2.4f), Palette.Torch, 5f, 2.3f);
                    // He is on our side of the camera now: only the key comes from him.
                    _bossPlace.gameObject.SetActive(false);
                    KeyAt(0f);
                    _heir.Look = new Vector2(16f, -10f);
                    _heir.Settle();
                    face = HeirFace();
                    Frame(On(face, new Vector3(0.75f, 0.05f, 3.7f), 43f, 0.4f, 0.64f), On(face, new Vector3(0.6f, 0.02f, 3.3f), 43f, 0.4f, 0.64f));
                    break;
            }
        }

        private static readonly Color HexLight = Palette.Hex(0xC9A0FF);
        private static readonly Color CourtLight = Palette.Hex(0xF0C48A);
        private static readonly Color RedLight = Palette.Hex(0xFF8A6A);
        private static readonly string[] NoNames = new string[0];
        private const int SoulsLeaving = 16;

        /// <summary>Where the lamp hangs that stands in for the lantern's own light: before the glass, so it falls on it and not only on the robe behind.</summary>
        private static readonly Vector3 BeforeTheGlass = new Vector3(0.3f, 0.25f, -0.9f);

        private void RunDen(SceneShot shot, float t)
        {
            switch (shot)
            {
                case SceneShot.PastTheStatue:
                {
                    // The eyes come up just before the words: somebody is in there.
                    _galio.Embers = Mathf.Lerp(0.04f, 0.7f, Ramp(_wordsAt - 0.55f, _wordsAt + 0.15f));
                    _bossRig.eyelids = 1f - Ramp(_wordsAt - 0.45f, _wordsAt + 0.05f);
                    if (Cue(_wordsAt - 0.5f)) Sound(Sfx.Dum, 0.5f, 0.6f);
                    // The heir has already started past him.
                    float walk = Ramp(3.0f, 5.6f);
                    HeirAt(Mathf.Lerp(-0.45f, -1.75f, Smooth(walk * 1.3f)), Mathf.Lerp(-0.6f, 1.9f, walk), Mathf.Lerp(0f, -10f, Bump(t, 3f, 4.2f, 5.6f)));
                    Walking(t > 3.0f && t < 5.6f, 0.8f);
                    break;
                }

                case SceneShot.BehindYou:
                {
                    float walk = Ramp(0f, 1.15f);
                    HeirAt(Mathf.Lerp(-0.4f, -0.24f, walk), Mathf.Lerp(3.2f, 4.0f, walk), 0f);
                    Walking(t < 1.1f, 0.8f);
                    _heir.Look = t > 2.3f || _still ? new Vector2(3f, 52f) : new Vector2(0f, 0f);
                    _heir.Turn = t > 2.5f || _still ? 16f : 0f;
                    // The heir hears it before we look: the focus goes back to what is standing up.
                    if (Cue(0.1f)) Pull(HeadOf(_c.Hero.Mover, 1.35f), 0.9f, 0.7f, 0.2f);
                    if (Cue(1.5f)) Pull(HeadOf(_bossPlace, 2.3f), 1.4f, 0.7f, 0.5f);
                    if (Cue(2.0f)) _galio.Stand();
                    _galio.Embers = Mathf.Lerp(0.3f, 1f, Ramp(1.5f, 2.6f));
                    _bossRig.eyelids = 1f - Ramp(1.45f, 1.7f);
                    if (Cue(2.15f)) Sound(Sfx.Slam, 0.32f, 0.5f);
                    if (Cue(2.9f)) Sound(Sfx.Slam, 0.42f, 0.45f);
                    if (Cue(2.9f)) Quake(0.45f);
                    break;
                }

                case SceneShot.SheLooksUp:
                    // Down at the page for the first son; then at the heir.
                    if (Cue(1.5f) || _still) _warden.Look = new Vector2(15f, -2f);
                    if (Cue(0.4f)) Sound(Sfx.Page, 0.35f, 0.85f);
                    break;
                case SceneShot.PagesFall:
                    if (Cue(0.35f)) Sound(Sfx.Page, 0.45f, 0.75f);
                    if (Cue(3.4f)) Sound(Sfx.Page, 0.3f, 0.65f);
                    break;
                case SceneShot.TheOtherOne:
                    if (Cue(1.3f) || _still) _heir.Look = new Vector2(3f, 9f);
                    break;

                case SceneShot.WhatItIsMadeOf:
                    if (Cue(0.4f)) Sound(Sfx.Slam, 0.3f, 0.55f);
                    if (Cue(1.6f)) Sound(Sfx.Tek, 0.25f, 0.5f);
                    break;
                case SceneShot.TheyLeave:
                    _warden.Light = Mathf.Lerp(1f, 0.05f, Ramp(1.2f, 4.2f));
                    _warden.Look = new Vector2(4f - 14f * Ramp(2.8f, 4.6f), 0f);
                    SoulsGo(t, 0.9f);
                    if (Cue(0.9f)) Sound(Sfx.Birth, 0.35f, 0.6f);
                    // The last one out leaves the skull dark.
                    if (Cue(4.5f) || _still) _warden.Sees = false;
                    break;
                case SceneShot.OneStops:
                    SoulsPass(t);
                    if (Cue(1.0f)) _c.Sound.Note(4, 0.3f, 1);
                    if (Cue(2.7f)) _c.Sound.Note(7, 0.25f, 1);
                    _heir.Look = t > 2.7f || _still ? new Vector2(30f, 6f) : new Vector2(6f, 13f);
                    break;

                case SceneShot.UnderTheHelmet:
                    if (Cue(1.0f) || _still) _warden.Look = new Vector2(17f, 0f);
                    break;
                case SceneShot.NeverHeard:
                    // The heir has no answer, and shows it.
                    if (Cue(1.9f)) _heir.Look = new Vector2(-8f, -14f);
                    if (Cue(3.0f) || _still) _heir.Bow = 0.06f;
                    _heir.Lids = 0.5f * Ramp(2.7f, 3.2f);
                    break;
                case SceneShot.CourtEmpties:
                    if (Cue(0.25f))
                    {
                        _motes.Play();
                        Sound(Sfx.Birth, 0.35f, 0.5f);
                    }

                    if (_still && _motes.isStopped) _bossPlace.gameObject.SetActive(false);
                    _warden.Dim = Ramp(0.5f, 1.5f);
                    if (Cue(1.2f)) _warden.Sees = false;
                    _bossPlace.localScale = Vector3.one * Mathf.Lerp(1f, 0.92f, Ramp(0.6f, 1.6f));
                    if (Cue(1.6f))
                    {
                        _motes.Emit(70);
                        _bossPlace.gameObject.SetActive(false);
                        _motes.Stop();
                    }

                    break;

                case SceneShot.KeeperStands:
                case SceneShot.KeeperFace:
                    LampAtLantern(1.7f, t);
                    break;
                case SceneShot.HeirListens:
                    _lamp.intensity = 2f * Flame(t);
                    break;
                case SceneShot.KeeperLeans:
                    LampAtLantern(1.6f, t);
                    _warden.Lean = 9f * Ramp(0.3f, 3.6f);
                    if (Cue(2.6f)) _warden.Look = new Vector2(9f, 5f);
                    break;
                case SceneShot.LanternOffered:
                    _warden.Offer = Ramp(0.7f, 2.3f);
                    LampAtLantern(1.9f, t);
                    if (Cue(1.9f)) Pull(_warden.LightPoint, 1.0f, 0.6f, 0.6f);
                    if (Cue(0.75f)) Sound(Sfx.Ratchet, 0.22f, 0.5f);
                    break;
                case SceneShot.HeirRefuses:
                    _lamp.intensity = 2.2f * Flame(t);
                    // At the lantern, at him, and away.
                    if (Cue(1.3f)) _heir.Look = new Vector2(18f, 4f);
                    if (Cue(2.7f) || _still)
                    {
                        _heir.Look = new Vector2(0f, -34f);
                        _heir.Turn = -30f;
                    }

                    break;
                case SceneShot.LanternGoesOut:
                {
                    float flame = _still ? 0f : Gutter(t);
                    _warden.Light = 0.7f * flame;
                    _lamp.transform.position = _warden.LightPoint + BeforeTheGlass;
                    _lamp.intensity = 0.6f * flame;
                    Dark(Mathf.Lerp(0.95f, 0.6f, flame), 5f);
                    if (Cue(0.45f)) Sound(Sfx.Tek, 0.3f, 0.6f);
                    if (Cue(1.15f)) Sound(Sfx.Tek, 0.35f, 0.55f);
                    if (Cue(1.95f)) Sound(Sfx.Toll, 0.65f, 0.75f);
                    break;
                }

                case SceneShot.WayDown:
                    if (Cue(0.6f)) Sound(Sfx.Slam, 0.3f, 0.5f);
                    break;

                case SceneShot.Kneels:
                    if (Cue(0.35f))
                    {
                        if (_still) _galio.KneelAtOnce();
                        else _galio.Kneel();
                    }

                    if (Cue(0.35f + 0.62f * 3f))
                    {
                        Sound(Sfx.Slam, 0.8f, 0.6f);
                        Quake(1f);
                        _c.Fx.Poof(At(0.75f, 0.05f, _bossZ - 1.2f), Palette.InkSoft, 0.6f);
                    }

                    break;
                case SceneShot.HeadBowed:
                    // The eyes find the heir on the first word.
                    if (Cue(0.5f) || _still) _galio.Look = new Vector2(16f, 0f);
                    break;
                case SceneShot.RedLeaves:
                    _galio.Peace = Ramp(0.9f, 3.0f);
                    _lamp.color = Color.Lerp(RedLight, Palette.Torch, Ramp(0.9f, 3.0f));
                    // "He could have said so": he looks away.
                    if (Cue(3.1f)) _galio.Look = new Vector2(4f, 11f);
                    if (Cue(0.9f)) Sound(Sfx.Birth, 0.4f, 0.5f);
                    break;
                case SceneShot.KeyOffered:
                    _galio.Offer = Ramp(0.15f, 1.7f);
                    KeyAt(0f);
                    if (Cue(1.6f)) Pull(_galio.OpenHand.position, 1.0f, 0.6f, 0.6f);
                    if (Cue(0.25f)) Sound(Sfx.Ratchet, 0.25f, 0.6f);
                    if (Cue(1.7f)) Sound(Sfx.Tink, 0.35f, 0.6f);
                    break;
                case SceneShot.KeyTaken:
                    KeyAt(Ramp(0.5f, 2.2f));
                    if (Cue(2.1f)) Sound(Sfx.Equip, 0.6f, 0.75f);
                    if (Cue(2.3f)) Sound(Sfx.ShrineReveal, 0.3f, 0.75f);
                    if (Cue(2.4f)) _heir.Look = new Vector2(-10f, -20f);
                    break;
            }
        }

        // ---------- The actors ----------

        /// <summary>The heir at a spot of the set, facing <paramref name="yaw"/> degrees from down the corridor.</summary>
        private void HeirAt(float x, float z, float yaw) => _c.Hero.Mover.SetPositionAndRotation(At(x, 0f, z), Quaternion.Euler(0f, yaw, 0f));

        private void Walking(bool on, float pace)
        {
            if (_c.Hero.Rig != null) _c.Hero.Rig.walk = on && !_still ? pace : 0f;
        }

        /// <summary>A warden as far down as the shot begins with.</summary>
        private void Fallen(float how)
        {
            _warden.Fall = how;
            _warden.Look = default;
            _warden.Offer = 0f;
            _warden.Lean = 0f;
            _warden.Light = 1f;
            _warden.Dim = 0f;
            _warden.Sees = true;
            _warden.Haze = 1f;
            if (_shut != null) _shut.gameObject.SetActive(false);
            _warden.Settle();
        }

        /// <summary>Gabalio of floor 3: on one knee, dark but for his embers, facing the way the heir came.</summary>
        private void Statue(float embers)
        {
            _galio.Look = new Vector2(8f, 0f);
            _bossRig.eyelids = 1f;
            _galio.Embers = embers;
            _galio.KneelAtOnce();
        }

        /// <summary>Gabalio of the last floor. He is already down when the shot begins with him kneeling, however quickly the one before was tapped away.</summary>
        private void Galio(float peace, float offer, bool kneeling)
        {
            _galio.Peace = peace;
            _galio.Offer = offer;
            _galio.Look = default;
            _heldKey.gameObject.SetActive(false);
            if (kneeling) _galio.KneelAtOnce();
        }

        /// <summary>The key between his open hand (0) and the heir's (1), upright by the heir's side at the end.</summary>
        private void KeyAt(float given)
        {
            _heldKey.gameObject.SetActive(true);
            _heldKey.localScale = Vector3.one * KeyInHand;
            _galio.ShowKey(false);
            var hand = _galio.OpenHand.position;
            // Across his palm, the bow to his left; then on the floor by the heir with the bow at the shoulder.
            var lying = Quaternion.Euler(0f, 12f, 82f);
            var from = hand + new Vector3(0f, 0.34f, -0.12f) - lying * Vector3.up * (GateKey.Length * 0.5f * KeyInHand);
            var heir = _c.Hero.Mover.position;
            // In the heir's own shot the giving hand is out of the picture: the key comes in over the camera's shoulder.
            if (Shot == SceneShot.KeyTaken) from = heir + new Vector3(-1.1f, 2.1f, 0.9f);
            // Upright on the floor before the heir's shield, the bow beside the chin.
            var to = heir + new Vector3(-0.17f, -0.1f, 0.74f);
            _heldKey.SetPositionAndRotation(Vector3.Lerp(from, to, given), Quaternion.Slerp(lying, Quaternion.Euler(0f, 14f, 5f), given));
        }

        // ---------- The ones inside the Colossus ----------

        /// <summary>Lights leave its ribs, one after another, and go up past its bowed head.</summary>
        private void SoulsGo(float t, float from)
        {
            var camera = _c.Camera.Camera;
            var ribs = _warden.LightPoint;
            for (int i = 0; i < SoulsLeaving; i++)
            {
                float age = _still ? 1.2f + 0.16f * i : t - from - i * 0.24f;
                if (age <= 0f)
                {
                    _view.Light(i, Vector2.zero, 0f, Color.clear, 0f);
                    continue;
                }

                float side = (Fraction(i * 0.618f) - 0.5f) * 2f;
                float out1 = Smooth(age / 1.4f);
                var at = ribs + new Vector3(side * (0.35f + 1.1f * out1) * out1, 0.25f * age + 0.33f * age * age, -0.5f * out1 + 0.3f * Mathf.Sin(age * 1.7f + i));
                Soul(i, camera, at, Mathf.Clamp01(age / 0.35f) * (1f - Smooth((age - 2.4f) / 1.2f)), 1f);
            }
        }

        /// <summary>They go by the heir on their way up. One stops in front of the heir's face for a moment, then follows the others.</summary>
        private void SoulsPass(float t)
        {
            var camera = _c.Camera.Camera;
            for (int i = 0; i < SoulsLeaving; i++)
            {
                Vector3 at;
                float strength;
                if (i == 0)
                {
                    float come = Ramp(0.1f, 1.1f);
                    float go = _still ? 0f : Smooth((t - 2.6f) / 1.6f);
                    at = At(Mathf.Lerp(1.05f, 0.5f, come), Mathf.Lerp(0.9f, 1.44f, come) + 0.02f * Mathf.Sin(t * 3.1f) + 1.7f * go * go, 0.62f - 0.1f * go);
                    strength = come * (1f - Smooth((t - 3.6f) / 0.7f));
                    _lamp.transform.position = at + new Vector3(0.1f, 0.1f, 0.5f);
                    _lamp.intensity = 1.0f * strength + 0.4f;
                }
                else
                {
                    float age = (_still ? 1.6f : t) + Fraction(i * 0.755f) * 3.2f;
                    // Past the heir on both sides, never over the face.
                    float side = (i % 2 == 0 ? 1f : -1f) * (0.62f + 0.9f * Fraction(i * 0.618f));
                    at = At(side, 0.1f + 0.62f * age, -0.9f - 1.6f * Fraction(i * 0.37f));
                    strength = 0.7f * Mathf.Clamp01(age / 0.5f) * (1f - Smooth((age - 3.4f) / 1.2f));
                }

                Soul(i, camera, at, i == 0 ? strength : strength * 0.75f, i == 0 ? 0.95f : 0.7f);
            }
        }

        private void Soul(int i, Camera camera, Vector3 at, float strength, float scale)
        {
            var p = camera.WorldToViewportPoint(at);
            if (p.z < 0.1f) strength = 0f;
            // As large as a light the size of a fist at that distance.
            float size = 1920f * 0.34f * scale / Mathf.Max(0.5f, p.z * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 2f);
            _view.Light(i, p, size, SoulLight.WithAlpha(Mathf.Clamp01(strength) * 0.9f), 0f);
        }

        private static readonly Color SoulLight = Palette.Hex(0xFFE7B8);

        // ---------- Light ----------

        private void Lamp(Vector3 at, Color color, float range, float intensity)
        {
            _lamp.transform.position = at;
            _lamp.color = color;
            _lamp.range = range;
            _lamp.intensity = intensity;
        }

        /// <summary>The lantern in his hand is what lights the picture.</summary>
        private void LampAtLantern(float intensity, float t)
        {
            _lamp.transform.position = _warden.LightPoint;
            _lamp.intensity = intensity * Flame(t);
        }

        private float Flame(float t) => _still ? 1f : 1f + 0.07f * Mathf.Sin(t * 8.3f) * Mathf.Sin(t * 5.1f + 1f);

        private static float Gutter(float t)
        {
            float flame = 1f;
            flame -= 0.6f * Bump(t, 0.35f, 0.5f, 0.85f);
            flame -= 0.75f * Bump(t, 1.0f, 1.2f, 1.5f);
            if (t > 1.65f) flame *= 1f - Smooth((t - 1.65f) / 0.35f);
            return Mathf.Clamp01(flame);
        }

        private static float Bump(float t, float a, float b, float c) =>
            t <= a || t >= c ? 0f : t < b ? Smooth((t - a) / (b - a)) : 1f - Smooth((t - b) / (c - b));

        /// <summary>
        /// Turns the floor's own light down (0 as the floor is, 1 nearly nothing
        /// left of it), and lets everything past <paramref name="focus"/> units
        /// from the camera sink into the haze: the eye goes where it is clear.
        /// </summary>
        private void Dark(float amount, float focus)
        {
            var own = Atmosphere.From(_c.Dungeon.Biome);
            var dark = own;
            dark.Fog = Color.Lerp(own.Fog, Color.black, 0.8f);
            dark.FogStart = Mathf.Min(own.FogStart, focus);
            dark.FogEnd = Mathf.Min(own.FogEnd, focus + 9f);
            dark.AmbientTop = own.AmbientTop * 0.35f;
            dark.AmbientBottom = own.AmbientBottom * 0.35f;
            dark.KeyIntensity = own.KeyIntensity * 0.2f;
            WorldAtmosphere.Current.SetOverride(Atmosphere.Lerp(own, dark, Mathf.Clamp01(amount)), true);
        }

        // ---------- The end of it ----------

        /// <summary>Everybody the scene brought goes; the floor, the heir and the light are what they were.</summary>
        private void StrikeSet()
        {
            _heir?.Release();
            _heir = null;
            _warden = null;
            _bossRig = null;
            _galio = null;
            _bossPlace = null;
            _heldKey = null;
            _shut = null;
            _motes = null;
            _lamp = null;
            _shadow = null;
            _shadowRig = null;
            _shadowGalio = null;
            if (_set != null) Object.Destroy(_set.gameObject);
            _set = null;
            if (_below) WorldAtmosphere.Current.ClearOverride(true);
            _below = false;
            if (_dressedFloor) _c.Dungeon.SetBiome(_biomeBefore, _floorBefore, true);
            _dressedFloor = false;
            if (!_here) return;
            _c.Hero.Mover.gameObject.SetActive(true);
            _c.Hero.Mover.SetPositionAndRotation(_heirBefore, _heirTurnBefore);
        }
    }
}
