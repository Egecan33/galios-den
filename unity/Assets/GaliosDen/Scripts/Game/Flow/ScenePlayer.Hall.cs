using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using GaliosDen.Game.Audio;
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

        /// <summary>Seconds a name stays readable.</summary>
        private const float NameSeconds = 3.6f;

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
                StrikeDen();
                InHall = true;
                Hall.Show(true);
            }

            Hall.Lights.Recolor(HallLight.Mouth, Color.clear, Color.clear);
            bool heir = shot == SceneShot.EyesOpen || shot == SceneShot.Title;
            _c.Hero.Mover.gameObject.SetActive(heir);
            switch (shot)
            {
                case SceneShot.DenAtNight:
                    Hall.EyesTo(Color.clear);
                    Lights(0f, 0.12f, 0f, 0f, 1f);
                    Frame(HallPose(-1.9f, 1.5f, -9.5f, -1.45f, 3.4f, 8.8f, 40f), HallPose(-1.7f, 1.7f, -5.2f, -1.45f, 2.7f, 8.8f, 40f));
                    break;
                case SceneShot.LanternsCatch:
                    Hall.EyesTo(Color.clear);
                    Lights(0f, 0.12f, 0f, 0f, 1f);
                    Frame(HallPose(-1.55f, 1.7f, -1.6f, -1.45f, 2.15f, 8.8f, 40f), HallPose(-1.45f, 1.75f, 0.1f, -1.45f, 2.2f, 8.8f, 40f), 1.6f);
                    break;
                case SceneShot.MouthLights:
                    Hall.EyesTo(Color.clear);
                    Lights(1f, 0.12f, 0f, 0f, 1f);
                    Frame(HallPose(-1.45f, 1.15f, 2.9f, -1.45f, 1.15f, 9.2f, 42f), HallPose(-1.45f, 0.95f, 4.9f, -1.45f, 0.98f, 9.8f, 42f), 1.5f);
                    break;
                case SceneShot.EyesOpen:
                    Hall.EyesTo(Color.clear);
                    Lights(1f, 1f, 0f, 0f, 1f);
                    Dress();
                    _c.Hero.Mover.SetPositionAndRotation(Hall.HeirSpot.position, FacingGate());
                    Frame(HallPose(1.75f, 1.45f, -3.3f, -0.8f, 2.05f, 8.8f, 42f), HallPose(1.55f, 1.6f, -4.2f, -0.75f, 2.2f, 8.8f, 42f));
                    break;
                case SceneShot.Title:
                    Hall.EyesTo(Color.clear);
                    Lights(1f, 1f, 1f, 1f, 1f);
                    _c.Hero.Mover.SetPositionAndRotation(Hall.HeirSpot.position, FacingGate());
                    _c.Sound.Music?.Play(_hallMusic());
                    _seconds = 4.6f;
                    Frame(_menu(), _menu(), 3.8f);
                    break;
                case SceneShot.EyesTurnRed:
                    Hall.EyesTo(Color.clear);
                    Lights(1f, 0.55f, 1f, 0f, 1f);
                    Frame(HallPose(-1.1f, 1.5f, -3.6f, -1.45f, 2.4f, 8.8f, 40f), HallPose(-1.45f, 2.0f, 1.8f, -1.45f, 2.55f, 8.8f, 40f));
                    break;
                case SceneShot.SomethingWoke:
                    Hall.EyesTo(HallView.RedEyes);
                    Lights(0.3f, 0.55f, 1f, 0f, 1f);
                    Hall.Lights.Recolor(HallLight.Mouth, HallView.RedEyes, Color.clear);
                    Frame(HallPose(-1.45f, 1.3f, 3.2f, -1.45f, 1.5f, 9.4f, 42f), HallPose(-1.45f, 0.95f, 6.6f, -1.45f, 0.9f, 10.2f, 42f), 1.6f);
                    break;
                case SceneShot.NamesRise:
                    Hall.EyesTo(HallView.GoldEyes);
                    Lights(1f, 1f, 1f, 0f, 1f);
                    Frame(HallPose(-1.45f, 1.5f, -5.6f, -1.45f, 4.6f, 8.8f, 50f), HallPose(-1.45f, 1.9f, -8.6f, -1.45f, 5.6f, 8.8f, 50f));
                    PlanNames();
                    _c.Sound.Music?.PlayOnce(MusicKeys.Credits);
                    break;
                case SceneShot.GateOpen:
                    Hall.EyesTo(HallView.GoldEyes);
                    Hall.ShowKey(true);
                    Lights(1f, 1f, 1f, 0f, 1f);
                    _seconds = Mathf.Max(_seconds, 8f);
                    Frame(HallPose(0.35f, 1.9f, 3.1f, 0.3f, 1.95f, 8.8f, 34f), HallPose(-0.9f, 2.6f, -6.2f, -1.35f, 2.9f, 8.8f, 44f));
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
                    lights.Set(HallLight.Mouth, _still ? 0.16f : 0.12f + 0.07f * Mathf.Sin(t * 1.3f));
                    break;
                case SceneShot.LanternsCatch:
                    lights.Set(HallLight.LanternLeft, Catch(t, 0.9f));
                    lights.Set(HallLight.LanternRight, Catch(t, 1.9f));
                    if (Cue(0.9f)) Sound(Sfx.Tek, 0.5f, 0.8f);
                    if (Cue(1.9f)) Sound(Sfx.Tek, 0.5f, 0.92f);
                    break;
                case SceneShot.MouthLights:
                    lights.Set(HallLight.Mouth, Mathf.Lerp(0.12f, 1f, Ramp(0.5f, 3f)));
                    if (Cue(0.5f)) Sound(Sfx.Toll, 0.4f, 0.8f);
                    break;
                case SceneShot.EyesOpen:
                    lights.Set(HallLight.Camp, Catch(t, 0.15f));
                    Eyes(Ramp(2.3f, 3.3f));
                    if (Cue(0.15f)) Sound(Sfx.Tek, 0.35f, 0.7f);
                    if (Cue(2.3f)) Sound(Sfx.Dum, 0.8f, 0.7f);
                    if (Cue(2.75f)) Sound(Sfx.Dum, 0.45f, 0.62f);
                    break;
                case SceneShot.Title:
                    Hall.SetNight(1f - Ramp(0.2f, 3.4f), true);
                    _c.Hero.Mover.rotation = Quaternion.Slerp(FacingGate(), Hall.HeirSpot.rotation, Ramp(0.5f, 2.2f));
                    if (Cue(0.1f)) Sound(Sfx.FloorClear, 0.45f, 0.75f);
                    break;
                case SceneShot.EyesTurnRed:
                {
                    bool red = _still || t >= 2.3f;
                    Hall.EyesTo(red ? HallView.RedEyes : Color.clear);
                    Eyes(red ? Ramp(2.35f, 3f) : 1f - Ramp(1.2f, 2.1f));
                    float low = Mathf.Lerp(1f, 0.3f, Ramp(1.2f, 2.3f));
                    lights.Set(HallLight.LanternLeft, low);
                    lights.Set(HallLight.LanternRight, low);
                    if (Cue(1.2f)) Sound(Sfx.Toll, 0.4f, 0.7f);
                    if (Cue(2.35f)) Sound(Sfx.Dum, 0.9f, 0.6f);
                    if (Cue(2.8f)) Sound(Sfx.Dum, 0.55f, 0.55f);
                    break;
                }

                case SceneShot.SomethingWoke:
                {
                    // A slow pulse from below, like something breathing.
                    float breath = _still ? 1f : 0.55f + 0.4f * Mathf.Max(0f, Mathf.Sin((t - 0.6f) * 2.1f));
                    lights.Set(HallLight.Mouth, breath);
                    if (Cue(0.9f)) Sound(Sfx.Dum, 0.7f, 0.55f);
                    if (Cue(1.9f)) Sound(Sfx.Roar, 0.35f, 0.5f);
                    if (Cue(3.9f)) Sound(Sfx.Dum, 0.6f, 0.5f);
                    break;
                }

                case SceneShot.NamesRise:
                    RaiseNames(t);
                    break;
                case SceneShot.GateOpen:
                    Hall.SetNight(1f - Ramp(1.6f, 6.4f), true);
                    if (Cue(0.35f)) Sound(Sfx.Tink, 0.4f, 0.7f);
                    SendNamesHome(t);
                    break;
            }
        }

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
            float gone = _still ? 1f : Smooth(Mathf.InverseLerp(0.6f, 5.6f, t));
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
            // Four lanes, so two names on their way up never cross; its place in the sky is the light's own.
            float aspect = camera.aspect;
            float half = Mathf.Min(0.34f, 0.24f / Mathf.Max(0.1f, aspect));
            int lane = i % 4;
            float across = (lane == 0 ? -0.72f : lane == 1 ? 0.62f : lane == 2 ? -0.22f : 1f) + (Fraction(i * 0.7548f) - 0.5f) * 0.3f;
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
                float side = Smooth(k * 1.5f);
                at = new Vector2(
                    Mathf.Lerp(from.x, place.x, side) + Mathf.Sin(age * 1.1f + i * 1.9f) * 0.008f * (1f - k * 0.6f),
                    Mathf.Lerp(from.y, place.y, rise));
                float twinkle = 0.88f + 0.12f * Mathf.Sin(age * 2.3f + i * 2.1f);
                strength = Mathf.Clamp01(age / 0.5f) * Mathf.Lerp(1f, 0.72f, k) * twinkle * share;
            }

            float hold = _view.NamesGiven < 4 ? 60f : NameSeconds;
            name = Smooth((age - 0.45f) / 0.6f) * (1f - Smooth((age - hold) / 0.8f));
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
            if (Hall.Lights == null) return;
            Hall.Usual();
            InHall = false;
        }
    }
}
