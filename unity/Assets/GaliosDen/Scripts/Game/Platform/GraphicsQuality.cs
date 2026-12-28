using System;
using UnityEngine;

namespace GaliosDen.Game.Platform
{
    /// <summary>What the player chose in Settings under Graphics. Saved as its number; an old save reads as Auto.</summary>
    public enum GraphicsChoice
    {
        Auto = 0,
        High = 1,
        Light = 2,
    }

    /// <summary>What the picture is made of: the same world, with or without what only a computer can carry.</summary>
    public enum GraphicsLevel
    {
        /// <summary>All light baked or in the surface's own pass: no second look at any object, no pass over the screen.</summary>
        Standard,

        /// <summary>Standard, and a real shadow of the key light, bloom, a grade, blur on heavy blows, four samples a pixel.</summary>
        High,
    }

    /// <summary>
    /// Which level this session draws. Auto starts High on a computer and
    /// Standard on a phone, and goes down once, for good, when High makes
    /// frames late (<see cref="LateFrames"/>): it never climbs back by itself, so
    /// the picture cannot flicker between the two. Choosing in Settings starts over.
    /// </summary>
    public static class GraphicsQuality
    {
        /// <summary>Samples a pixel: what the browser gave every device before, and what High asks for.</summary>
        public const int StandardSamples = 2, HighSamples = 4;

        public static GraphicsChoice Choice { get; private set; }

        /// <summary>True once Auto had to go down this session.</summary>
        public static bool SteppedDown { get; private set; }

        /// <summary>The level in force.</summary>
        public static GraphicsLevel Level { get; private set; }

        public static bool High => Level == GraphicsLevel.High;

        /// <summary>
        /// A phone or a tablet: the app on one, or the page in its browser. The app's own check does not
        /// see the second (to Unity a browser is a browser), and most phones play in one.
        /// </summary>
        public static bool OnPhone => Phone.IsHandheld || WebBridge.TouchFirst;

        /// <summary>The level changed: Settings, the URL, or late frames.</summary>
        public static event Action Changed;

        /// <summary>The level for a choice: <c>?gfx=high</c> and <c>light</c> win over everything, then the player's word, then the device.</summary>
        public static GraphicsLevel Pick(GraphicsChoice choice, bool handheld, bool steppedDown, GfxSwitch switches)
        {
            if ((switches & (GfxSwitch.OldGfx | GfxSwitch.Light)) != 0 || (switches & GfxSwitches.Safe) == GfxSwitches.Safe) return GraphicsLevel.Standard;
            if ((switches & GfxSwitch.High) != 0 || choice == GraphicsChoice.High) return GraphicsLevel.High;
            return choice == GraphicsChoice.Light || handheld || steppedDown ? GraphicsLevel.Standard : GraphicsLevel.High;
        }

        /// <summary>The player's choice, from the save or from Settings.</summary>
        public static void Choose(GraphicsChoice choice)
        {
            Choice = Enum.IsDefined(typeof(GraphicsChoice), choice) ? choice : GraphicsChoice.Auto;
            SteppedDown = false;
            Settle();
        }

        /// <summary>High could not keep up: Standard from here on. Only Auto listens; a player who chose High keeps it.</summary>
        public static bool StepDown()
        {
            if (Choice != GraphicsChoice.Auto || !High || GfxSwitches.On(GfxSwitch.High)) return false;
            SteppedDown = true;
            Settle();
            return true;
        }

        /// <summary>Works the level out again and puts it in force.</summary>
        public static void Settle()
        {
            Level = Pick(Choice, OnPhone, SteppedDown, GfxSwitches.Current);
            if (!GfxSwitches.On(GfxSwitch.NoAntiAliasing)) QualitySettings.antiAliasing = High ? HighSamples : StandardSamples;
            Changed?.Invoke();
        }
    }

    /// <summary>
    /// Decides when frames are late for good. Frames are counted in windows of
    /// three seconds; the first seconds (loading, shaders warming up) and single
    /// long hitches (a hidden tab, a new floor) do not count. Two late windows
    /// in a row are the answer.
    /// </summary>
    public sealed class LateFrames
    {
        /// <summary>Slower than this is late: a 60 Hz screen that misses every fourth frame.</summary>
        public const float SlowestFps = 48f;

        public const float WarmUp = 8f;
        public const float Window = 3f;
        private const float Hitch = 0.25f;
        private const int WindowsNeeded = 2;

        private float _warm;
        private float _time;
        private int _frames;
        private int _late;

        /// <summary>Counts one frame; true at the moment the frames have been late for too long.</summary>
        public bool Add(float seconds)
        {
            if (seconds <= 0f || seconds > Hitch) return false;
            if (_warm < WarmUp)
            {
                _warm += seconds;
                return false;
            }

            _time += seconds;
            _frames++;
            if (_time < Window) return false;
            _late = _frames / _time < SlowestFps ? _late + 1 : 0;
            _time = 0f;
            _frames = 0;
            if (_late < WindowsNeeded) return false;
            Restart();
            return true;
        }

        public void Restart()
        {
            _warm = _time = 0f;
            _frames = _late = 0;
        }
    }
}
