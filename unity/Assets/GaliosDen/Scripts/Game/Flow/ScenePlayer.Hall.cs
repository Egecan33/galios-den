using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Game.Art;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Fx;
using GaliosDen.Game.World;
using UnityEngine;

namespace GaliosDen.Game.Flow
{
    /// <summary>
    /// The shots at the den's mouth: the real Hall with its lights put out and
    /// lit again (<see cref="HallLights"/>), at night, and the names of the
    /// fallen rising out of the gate.
    /// </summary>
    public sealed partial class ScenePlayer
    {
        /// <summary>Seconds a rising name takes from the gate to its place in the sky.</summary>
        private const float RiseSeconds = 5.4f;

        /// <summary>Seconds after its light leaves the gate until a name fades: less in a full sky, or names would meet.</summary>
        private float NameSeconds => _view.NamesGiven < 4 ? 60f : Mathf.Clamp(_nameStagger * 9f, 3.6f, 4.2f);

        /// <summary>Lights without a name are shown one for one up to this many.</summary>
        private const int MaxUnnamedLights = 80;

        /// <summary>Where the heir looks while the eyes open: the gate.</summary>
        private static readonly Vector3 GateAt = new Vector3(-1.45f, 0f, 8.8f);

        private bool InHall { get; set; }

        private float _nameStagger;
        private float _namesEnd;

        private HallView Hall => _c.Dungeon.Hall;

        private Vector3 InHallAt(float x, float y, float z) => Hall.transform.TransformPoint(new Vector3(x, y, z));

        private CameraPose HallPose(float x, float y, float z, float lx, float ly, float lz, float fov) =>
            Pose(InHallAt(x, y, z), InHallAt(lx, ly, lz), fov);

        /// <summary>Every light of the Hall, said out loud at the start of each shot.</summary>
        private void Lights(float lanterns, float mouth, float eyes, float camp, float night)
        {
            var lights = Hall.Lights;
            lights.Set(HallLight.LanternLeft, lanterns);
            lights.Set(HallLight.LanternRight, lanterns);
            lights.Set(HallLight.Mouth, mouth);
            lights.Set(HallLight.Eyes, eyes);
            lights.Set(HallLight.Sigils, eyes);
            lights.Set(HallLight.Camp, camp);
            Hall.SetNight(night, true);
        }

        private void Eyes(float level)
        {
            Hall.Lights.Set(HallLight.Eyes, level);
            Hall.Lights.Set(HallLight.Sigils, level);
        }

        private void EnterHall(SceneShot shot)
        {
            if (!InHall)
            {
                // Up out of the den: its set goes dark, the family's camp stands under the night.
                InHall = true;
                _below = false;
                if (_bossPlace != null) _bossPlace.gameObject.SetActive(false);
                Hall.Show(true);
            }

            Hall.Lights.Recolor(HallLight.Mouth, Color.clear, Color.clear);
            // Only the shots after the key is taken show it anywhere.
            Hall.ShowKey(shot == SceneShot.GateOpen || shot == SceneShot.BackDown);
            if (_heldKey != null) _heldKey.gameObject.SetActive(shot == SceneShot.KeyInTheStone || shot == SceneShot.KeyTurns);
            if (_shadow != null) _shadow.gameObject.SetActive(shot == SceneShot.LeavesTheGate);
            bool heir = shot == SceneShot.EyesOpen || shot == SceneShot.Title || shot == SceneShot.KeyTurns || shot == SceneShot.BackDown;
            _c.Hero.Mover.gameObject.SetActive(heir);
            _heir?.Rest();
            if (_lamp != null) _lamp.gameObject.SetActive(shot == SceneShot.KeyInTheStone);
            Walking(false, 0f);
            switch (shot)
            {
                // ---------- The opening ----------
                case SceneShot.DenAtNight:
                    // Down out of the night sky onto a hole in a mountain.
                    Hall.EyesTo(Color.clear);
                    Lights(0f, 0.12f, 0f, 0f, 1f);
                    Frame(HallPose(0.9f, 2.4f, -8.0f, -1.0f, 7.6f, 8.8f, 42f), HallPose(0.6f, 1.75f, -5.0f, -1.45f, 2.7f, 8.8f, 42f));
                    break;
                case SceneShot.LanternsCatch:
                    Hall.EyesTo(Color.clear);
                    Lights(0f, 0.12f, 0f, 0f, 1f);
                    Frame(HallPose(0.55f, 1.6f, -1.4f, -1.35f, 2.2f, 8.8f, 41f), HallPose(0.25f, 1.7f, 0.2f, -1.35f, 2.25f, 8.8f, 41f));
                    break;
                case SceneShot.MouthLights:
                    Hall.EyesTo(Color.clear);
                    Lights(1f, 0.12f, 0f, 0f, 1f);
                    Frame(HallPose(-0.95f, 1.15f, 3.0f, -1.45f, 1.15f, 9.2f, 42f), HallPose(-1.3f, 0.98f, 4.9f, -1.45f, 1.0f, 9.8f, 42f));
                    break;
                case SceneShot.EyesOpen:
                    // The first time there is anybody in the picture.
                    Hall.EyesTo(Color.clear);
                    Lights(1f, 1f, 0f, 0f, 1f);
                    _c.Hero.Mover.SetPositionAndRotation(Hall.HeirSpot.position, FacingGate());
                    Frame(HallPose(-0.35f, 1.7f, -4.4f, -0.55f, 2.0f, 8.8f, 44f), HallPose(-0.5f, 2.05f, -5.4f, -0.55f, 2.2f, 8.8f, 44f));
                    break;
                case SceneShot.Title:
                    Hall.EyesTo(Color.clear);
                    Lights(1f, 1f, 1f, 1f, 1f);
                    _c.Hero.Mover.SetPositionAndRotation(Hall.HeirSpot.position, FacingGate());
                    _c.Sound.Music?.Play(_hallMusic());
                    _seconds = 4.6f;
                    Frame(_menu(), _menu(), 3.8f);
                    break;

                // ---------- After the First Keeper ----------
                case SceneShot.GateHears:
                    Hall.EyesTo(Color.clear);
                    Lights(1f, 0.6f, 1f, 0f, 1f);
                    Frame(HallPose(0.7f, 1.6f, -3.8f, -1.35f, 2.2f, 8.8f, 41f), HallPose(0.1f, 1.8f, -0.8f, -1.4f, 2.35f, 8.8f, 41f));
                    break;
                case SceneShot.EyesTurnRed:
                    Hall.EyesTo(Color.clear);
                    Lights(1f, 0.6f, 1f, 0f, 1f);
                    Frame(HallPose(-0.75f, 1.95f, 2.6f, -1.45f, 2.75f, 8.8f, 37f), HallPose(-0.95f, 2.1f, 3.5f, -1.45f, 2.8f, 8.8f, 37f));
                    break;
                case SceneShot.LeavesTheGate:
                    Hall.EyesTo(HallView.RedEyes);
                    Lights(0.8f, 0.8f, 0f, 0f, 1f);
                    PlaceShadow(0f);
                    Frame(HallPose(-0.85f, 0.75f, 3.4f, -1.45f, 1.15f, 9.2f, 38f), HallPose(-1.05f, 0.72f, 4.6f, -1.45f, 0.95f, 9.4f, 38f));
                    break;

                // ---------- The end ----------
                case SceneShot.KeyInTheStone:
                    // Everything is out. One small light, the stone with his sign in it, and the key.
                    Hall.EyesTo(HallView.GoldEyes);
                    Lights(0f, 0.1f, 0f, 0f, 1f);
                    KeyInTheStone(0f);
                    _lamp.color = Palette.Torch;
                    _lamp.range = 3.6f;
                    _lamp.intensity = 3.4f;
                    _lamp.transform.position = Hall.transform.TransformPoint(StoneAt + new Vector3(0.35f, 0.6f, -1.15f));
                    Frame(On(Hall.transform.TransformPoint(StoneAt + new Vector3(0f, 0f, -0.45f)), new Vector3(1.35f, 0.35f, -1.75f), 38f, 0.5f, 0.56f),
                        On(Hall.transform.TransformPoint(StoneAt + new Vector3(0f, 0f, -0.3f)), new Vector3(1.2f, 0.3f, -1.5f), 38f, 0.5f, 0.56f));
                    break;
                case SceneShot.KeyTurns:
                    // From the side: the heir, the key in its stone, the gate waking up.
                    Hall.EyesTo(HallView.GoldEyes);
                    Lights(0f, 0.1f, 0f, 0.35f, 1f);
                    Hall.Lights.Set(HallLight.Sigils, 1f);
                    KeyInTheStone(9f);
                    AtTheDarkGate();
                    Frame(HallPose(1.75f, 1.3f, 3.6f, -1.35f, 1.3f, 7.7f, 42f), HallPose(1.45f, 1.35f, 2.9f, -1.35f, 1.7f, 8.0f, 45f));
                    break;
                case SceneShot.NamesRise:
                    Hall.EyesTo(HallView.GoldEyes);
                    Lights(1f, 1f, 1f, 0f, 1f);
                    Frame(HallPose(0.2f, 1.5f, -4.2f, -1.1f, 4.4f, 8.8f, 50f), HallPose(0.0f, 1.8f, -7.2f, -1.1f, 5.6f, 8.8f, 50f));
                    PlanNames();
                    _c.Sound.Music?.PlayOnce(MusicKeys.Credits);
                    break;
                case SceneShot.GateOpen:
                    Hall.EyesTo(HallView.GoldEyes);
                    Lights(1f, 1f, 1f, 0f, 1f);
                    Frame(HallPose(1.0f, 1.65f, 3.9f, 0.15f, 1.95f, 8.8f, 36f), HallPose(0.7f, 1.75f, 3.3f, -0.1f, 2.05f, 8.8f, 38f));
                    break;
                case SceneShot.BackDown:
                    Hall.EyesTo(HallView.GoldEyes);
                    Lights(1f, 1f, 1f, 0.6f, 0.65f);
                    Frame(HallPose(0.7f, 1.5f, 1.2f, -1.2f, 1.95f, 8.8f, 42f), HallPose(0.35f, 1.95f, -2.2f, -1.2f, 2.3f, 8.8f, 42f));
                    break;
            }
        }

        private void RunHall(SceneShot shot, float t)
        {
            var lights = Hall.Lights;
            switch (shot)
            {
                case SceneShot.DenAtNight:
                    // The gold far down in the dark: a glint that comes and goes.
                    lights.Set(HallLight.Mouth, _still ? 0.2f : 0.13f + 0.09f * Mathf.Sin(t * 1.3f));
                    break;
                case SceneShot.LanternsCatch:
                    lights.Set(HallLight.LanternLeft, Catch(t, 0.5f));
                    lights.Set(HallLight.LanternRight, Catch(t, 1.45f));
                    if (Cue(0.5f)) Sound(Sfx.Tek, 0.6f, 0.8f);
                    if (Cue(1.45f)) Sound(Sfx.Tek, 0.6f, 0.92f);
                    break;
                case SceneShot.MouthLights:
                    lights.Set(HallLight.Mouth, Mathf.Lerp(0.12f, 1f, Ramp(0.4f, 2.8f)));
                    if (Cue(0.4f)) Sound(Sfx.Toll, 0.4f, 0.8f);
                    break;
                case SceneShot.EyesOpen:
                    lights.Set(HallLight.Camp, Catch(t, 0.25f));
                    if (Cue(0.25f)) Sound(Sfx.Tek, 0.35f, 0.7f);
                    // "When one of you falls": it has been listening.
                    Eyes(Ramp(2.9f, 3.7f));
                    if (Cue(2.9f)) Sound(Sfx.Dum, 0.85f, 0.7f);
                    if (Cue(3.35f)) Sound(Sfx.Dum, 0.45f, 0.62f);
                    if (Cue(3.0f) || _still) _heir.Look = new Vector2(14f, 0f);
                    break;
                case SceneShot.Title:
                    Hall.SetNight(1f - Ramp(0.2f, 3.4f), true);
                    _c.Hero.Mover.rotation = Quaternion.Slerp(FacingGate(), Hall.HeirSpot.rotation, Ramp(0.7f, 2.4f));
                    if (Cue(0.1f)) Sound(Sfx.FloorClear, 0.45f, 0.75f);
                    break;

                case SceneShot.GateHears:
                    // Nothing moves up here. That is what is wrong with it.
                    if (Cue(0.5f)) Sound(Sfx.Toll, 0.28f, 0.6f);
                    break;
                case SceneShot.EyesTurnRed:
                {
                    bool red = _still || t >= 1.15f;
                    Hall.EyesTo(red ? HallView.RedEyes : Color.clear);
                    Eyes(red ? Ramp(1.15f, 1.4f) : 1f - Mathf.Clamp01((t - 0.35f) / 0.3f));
                    float low = Mathf.Lerp(1f, 0.55f, Ramp(1.15f, 1.6f));
                    lights.Set(HallLight.LanternLeft, low);
                    lights.Set(HallLight.LanternRight, low);
                    if (Cue(1.15f)) Sound(Sfx.Dum, 1f, 0.6f);
                    if (Cue(1.55f)) Sound(Sfx.Dum, 0.6f, 0.55f);
                    if (Cue(1.15f)) Quake(0.5f);
                    break;
                }

                case SceneShot.LeavesTheGate:
                {
                    PlaceShadow(t);
                    // He is between us and the gold, and takes it with him as he goes.
                    lights.Set(HallLight.Mouth, Mathf.Lerp(0.8f, 0.05f, Ramp(2.4f, 5.4f)));
                    lights.Set(HallLight.LanternRight, _still ? 0.1f : 0.8f * (1f - Ramp(4.2f, 4.5f)));
                    lights.Set(HallLight.LanternLeft, _still ? 0.1f : 0.8f * (1f - Ramp(5.1f, 5.4f)));
                    if (Cue(4.2f)) Sound(Sfx.Tek, 0.35f, 0.6f);
                    if (Cue(5.1f)) Sound(Sfx.Tek, 0.35f, 0.55f);
                    for (int i = 0; i < 5; i++)
                    {
                        if (Cue(1.9f + i * 0.8f)) Sound(Sfx.Slam, 0.5f - 0.08f * i, 0.5f - 0.02f * i);
                    }

                    break;
                }

                case SceneShot.KeyInTheStone:
                    KeyInTheStone(t);
                    if (Cue(0.85f)) Sound(Sfx.Tink, 0.4f, 0.55f);
                    if (Cue(1.3f)) Sound(Sfx.Ratchet, 0.4f, 0.6f);
                    if (Cue(1.85f)) Sound(Sfx.Dum, 1f, 0.6f);
                    lights.Set(HallLight.Sigils, Ramp(1.8f, 2.2f));
                    break;

                case SceneShot.KeyTurns:
                {
                    float open = Ramp(0.5f, 1.9f);
                    lights.Set(HallLight.Mouth, Mathf.Lerp(0.1f, 1f, open));
                    lights.Set(HallLight.LanternLeft, Catch(t, 1.1f));
                    lights.Set(HallLight.LanternRight, Catch(t, 1.5f));
                    if (Cue(0.5f)) Sound(Sfx.Slam, 0.45f, 0.45f);
                    if (Cue(0.5f)) Quake(0.4f);
                    if (Cue(1.1f)) Sound(Sfx.Tek, 0.45f, 0.8f);
                    if (Cue(1.5f)) Sound(Sfx.Tek, 0.45f, 0.92f);
                    lights.Set(HallLight.Eyes, Ramp(2.5f, 3.4f));
                    if (Cue(2.5f)) Sound(Sfx.ShrineReveal, 0.35f, 0.7f);
                    if (Cue(2.7f) || _still) _heir.Look = new Vector2(16f, 0f);
                    break;
                }

                case SceneShot.NamesRise:
                    RaiseNames(t);
                    break;
                case SceneShot.GateOpen:
                    Hall.SetNight(1f - 0.35f * Ramp(0f, 5f), true);
                    if (Cue(0.3f)) Sound(Sfx.Tink, 0.45f, 0.7f);
                    SendNamesHome(t);
                    break;
                case SceneShot.BackDown:
                {
                    Hall.SetNight(0.65f - 0.65f * Ramp(0f, 5f), true);
                    float walk = _still ? 0.35f : Mathf.InverseLerp(0.6f, 5.6f, t);
                    var from = GateAt + new Vector3(0.45f, 0f, -4.4f);
                    var to = GateAt + new Vector3(0f, 0f, -0.2f);
                    _c.Hero.Mover.SetPositionAndRotation(Hall.transform.TransformPoint(Vector3.Lerp(from, to, walk)), Quaternion.LookRotation(to - from));
                    Walking(walk > 0f && walk < 1f, 0.75f);
                    break;
                }
            }
        }

        // ---------- The one at the gate ----------

        private Transform _shadow;
        private CharacterRig _shadowRig;
        private GalioModel _shadowGalio;

        /// <summary>He as he stands in the mouth of the den, seen from outside: a shape against the gold, with two red eyes.</summary>
        private void BuildShadow()
        {
            _shadow = new GameObject("AtTheGate").transform;
            _shadow.SetParent(_set, false);
            // Small enough to stand under the teeth, so his eyes are seen.
            _shadow.localScale = Vector3.one * 0.31f;
            _shadowRig = _c.Cast.Enemy(_shadow, EnemyCatalog.Galio);
            _shadowGalio = GalioModel.Of(_shadowRig);
            _shadowGalio.Wrath = true;
            _shadowRig.restFlashColor = ShadowInk;
            _shadowRig.restFlash = 0.95f;
            // The light in his stone is out; what is left are two eyes.
            _shadowGalio.Embers = 0f;
            _shadowGalio.Glares = true;
            _shadow.gameObject.SetActive(false);
        }

        private static readonly Color ShadowInk = Palette.Hex(0x120A16);

        /// <summary>He looks out, once; then he turns his back on the gate and goes down.</summary>
        private void PlaceShadow(float t)
        {
            if (_shadow == null) return;
            float turn = _still ? 0f : Ramp(0.8f, 1.9f);
            float walk = _still ? 0f : Mathf.InverseLerp(1.8f, 6f, t);
            var at = new Vector3(-1.45f, 0.3f - 1.7f * walk * walk, 9.15f + 2.6f * walk);
            _shadow.SetPositionAndRotation(Hall.transform.TransformPoint(at), Quaternion.Euler(0f, 180f * turn, 0f));
            _shadowRig.walk = walk > 0f && walk < 1f ? 0.7f : 0f;
        }

        /// <summary>The stone beside the mouth with his sign cut in it, in the Hall's own measure: where the key goes.</summary>
        private static readonly Vector3 StoneAt = GateAt + new Vector3(1.38f, 1.12f, -0.24f);

        /// <summary>The key goes into the stone, level, and turns once. The hand is outside the picture.</summary>
        private void KeyInTheStone(float t)
        {
            if (_heldKey == null) return;
            const float size = 0.42f;
            float push = _still ? 1f : Smooth(Mathf.InverseLerp(0.1f, 0.9f, t));
            float turn = _still ? 1f : Smooth((t - 1.3f) / 0.55f);
            _heldKey.localScale = Vector3.one * size;
            _heldKey.SetPositionAndRotation(
                Hall.transform.TransformPoint(StoneAt + new Vector3(0f, 0f, 0.1f - 0.75f * (1f - push))),
                Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, 90f * turn, 0f));
        }

        /// <summary>The heir before the mouth, looking into it.</summary>
        private void AtTheDarkGate() =>
            _c.Hero.Mover.SetPositionAndRotation(Hall.transform.TransformPoint(GateAt + new Vector3(0.05f, 0f, -1.95f)), Quaternion.identity);

        /// <summary>A flame catching: a jump, a dip and then steady.</summary>
        private float Catch(float t, float at)
        {
            if (_still) return 1f;
            float s = t - at;
            if (s <= 0f) return 0f;
            if (s < 0.12f) return s / 0.12f * 0.8f;
            if (s < 0.32f) return Mathf.Lerp(0.8f, 0.35f, (s - 0.12f) / 0.2f);
            return Mathf.Lerp(0.35f, 1f, Smooth((s - 0.32f) / 0.7f));
        }

        private Quaternion FacingGate()
        {
            var to = Hall.transform.TransformPoint(GateAt) - Hall.HeirSpot.position;
            to.y = 0f;
            return Quaternion.LookRotation(to);
        }

        // ---------- The names ----------

        /// <summary>
        /// One light a name, out of the gate and up. The more there are the
        /// closer they follow each other, and the shot is as long as the list
        /// needs: the last name can still be read before it ends.
        /// </summary>
        private void PlanNames()
        {
            int named = _script.Names.Count;
            int unnamed = Mathf.Min(_script.Unnamed, MaxUnnamedLights);
            var names = new string[named];
            for (int i = 0; i < named; i++) names[i] = _script.Names[i].Name;
            _view.PrepareNames(names, unnamed);
            _nameStagger = named > 1 ? Mathf.Clamp(14f / named, 0.36f, 1.5f) : 0f;
            _namesEnd = NamesLead + Mathf.Max(0, named - 1) * _nameStagger;
            if (named > 0) _seconds = Mathf.Max(_seconds, _namesEnd + (named < 4 ? 5.5f : 4.4f));
        }

        private const float NamesLead = 0.9f;
        private const float NameAfter = 0.9f;

        private void RaiseNames(float t)
        {
            int named = _view.NamesGiven;
            var camera = _c.Camera.Camera;
            var from = camera.WorldToViewportPoint(Hall.MouthPoint);
            for (int i = 0; i < _view.LightCount; i++)
            {
                bool hasName = i < named;
                float start = hasName ? NamesLead + i * _nameStagger : Mathf.Lerp(2f, Mathf.Max(3f, _seconds - 2.5f), Fraction(i * 0.618f));
                float age = t - start;
                if (age <= 0f)
                {
                    _view.Light(i, from, 0f, Color.clear, 0f);
                    continue;
                }

                if (hasName && !_still && _before < start) _c.Sound.Note(NoteOf(i), 0.22f, 1);
                PlaceName(i, age, 1f, camera, from, out var at, out float strength, out float name);
                float size = Mathf.Lerp(120f, 46f, Smooth(age / RiseSeconds)) * (hasName ? 1f : 0.6f);
                _view.Light(i, at, size, NameGold.WithAlpha(strength), name);
            }
        }

        /// <summary>With the morning the lights go on, up and out of sight.</summary>
        private void SendNamesHome(float t)
        {
            var camera = _c.Camera.Camera;
            var from = camera.WorldToViewportPoint(Hall.MouthPoint);
            float gone = _still ? 1f : Smooth(Mathf.InverseLerp(0f, 3.4f, t));
            for (int i = 0; i < _view.LightCount; i++)
            {
                PlaceName(i, 99f, 1f, camera, from, out var at, out float strength, out _);
                at.y += gone * (0.35f + 0.25f * Fraction(i * 0.377f));
                _view.Light(i, at, 46f, NameGold.WithAlpha(strength * (1f - gone)), 0f);
            }
        }

        private static readonly Color NameGold = new Color(1f, 0.83f, 0.5f, 1f);

        /// <summary>Where a light is <paramref name="age"/> seconds after it left the gate, and how strongly it and its name show.</summary>
        private void PlaceName(int i, float age, float share, Camera camera, Vector3 from, out Vector2 at, out float strength, out float name)
        {
            // Four lanes as wide as a name, so no two names that can be read ever cross. Once a name has gone, its light
            // drifts out of the lane to a place of its own: a sky, not four columns.
            float aspect = camera.aspect;
            float half = Mathf.Min(0.34f, 0.24f / Mathf.Max(0.1f, aspect));
            int lane = i % 4;
            float hold = NameSeconds;
            float free = i >= _view.NamesGiven ? 1f : _view.NamesGiven < 4 ? 0f : Smooth((age - hold - 0.4f) / 3f);
            float across = Mathf.Lerp(
                (lane == 0 ? -1f : lane == 1 ? 0.33f : lane == 2 ? -0.33f : 1f) + (Fraction(i * 0.7548f) - 0.5f) * 0.12f,
                Mathf.Lerp(-1.15f, 1.15f, Fraction(i * 0.7548f + 0.2f)), free);
            float up = Mathf.Lerp(0.66f, 0.88f, Fraction(i * 0.5698f + 0.31f));
            if (_still)
            {
                // Still pictures: the names stand in rows, each where nobody else is being read.
                across = i % 2 == 0 ? -0.6f : 0.6f;
                up = 0.62f + 0.045f * (i / 2 % 6);
            }

            var place = new Vector2(0.5f + across * half, up);
            if (_still)
            {
                at = place;
                strength = Mathf.Clamp01(age / 0.6f) * 0.9f;
            }
            else
            {
                float k = Mathf.Clamp01(age / RiseSeconds);
                float rise = 1f - (1f - k) * (1f - k);
                float side = Smooth(k * 2.5f);
                at = new Vector2(
                    Mathf.Lerp(from.x, place.x, side) + Mathf.Sin(age * 1.1f + i * 1.9f) * 0.008f * (1f - k * 0.6f),
                    Mathf.Lerp(from.y, place.y, rise));
                float twinkle = 0.88f + 0.12f * Mathf.Sin(age * 2.3f + i * 2.1f);
                strength = Mathf.Clamp01(age / 0.5f) * Mathf.Lerp(1f, 0.72f, k) * twinkle * share;
            }

            // The name comes when its light has found its lane.
            name = Smooth((age - NameAfter) / 0.6f) * (1f - Smooth((age - hold) / 0.8f));
        }

        /// <summary>The notes the names rise on: up and down the first steps of the scale, softly.</summary>
        private static int NoteOf(int i)
        {
            int k = i % 8;
            return k < 5 ? k : 8 - k;
        }

        private static float Fraction(float x) => x - Mathf.Floor(x);

        private void StrikeHall()
        {
            if (Hall.Lights != null) Hall.Usual();
            InHall = false;
        }
    }
}
