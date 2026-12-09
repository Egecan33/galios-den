using System;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>The sounds menus ask for; the director maps them onto the synth.</summary>
    public enum UiCue
    {
        Click,
        Tab,
        Buy,
        Deny,
        Reveal,
        Coin,
        Unlock,
        Toggle,

        // The live side's stings.
        Deed,
        Gift,
        RankUp,
        Overtaken,

        /// <summary>A pact condition sworn (a rank raised).</summary>
        Swear,

        /// <summary>A pact bounty paid.</summary>
        Bounty,
        /// <summary>The living family: a wedding, a birth, a death of old age, the chronicle's page.</summary>
        Wedding,
        Birth,
        Toll,
        Page,
        // Gear
        /// <summary>An item goes on or comes off.</summary>
        Equip,

        /// <summary>An item is mended.</summary>
        Repair,

        /// <summary>An item gains a level.</summary>
        LevelUp,

        /// <summary>Shards land: a duplicate broke, an item was salvaged.</summary>
        Shards,

        /// <summary>An item drops or lands; played with the rarity as its step, it chimes higher the rarer it is.</summary>
        GearDrop,

        /// <summary>The shrine gathers before a reveal.</summary>
        ShrineBuild,

        /// <summary>The shrine's burst; played with the rarity as its step.</summary>
        ShrineReveal,

        /// <summary>A pack is torn open.</summary>
        PackTear,

        /// <summary>A shiny item is revealed; played with the rarity as its step, a Legendary shiny rings highest.</summary>
        Shiny,
    }

    /// <summary>What every menu needs: the kit, the top layer for toasts and modals, and a way to make a sound.</summary>
    public sealed class UiContext
    {
        public UiContext(Chrome chrome, RectTransform overlay)
        {
            Chrome = chrome;
            Overlay = overlay;
        }

        public Chrome Chrome { get; }

        public TypeKit Type => Chrome.Type;

        /// <summary>Above every screen: toasts, the heir story card, the settings sheet.</summary>
        public RectTransform Overlay { get; }

        public event Action<UiCue> Cue;

        /// <summary>A cue with a step, for sounds that climb (the drop chime and the shrine's reveal rise with the rarity).</summary>
        public event Action<UiCue, int> CueAt;

        public void Play(UiCue cue) => Cue?.Invoke(cue);

        /// <summary>Plays <paramref name="cue"/> at <paramref name="step"/> (0 is its lowest note).</summary>
        public void Play(UiCue cue, int step)
        {
            if (CueAt != null) CueAt.Invoke(cue, step);
            else Cue?.Invoke(cue);
        }

        public void Toast(string text, Color? tint = null, bool high = false) => Chrome.Toast(Overlay, text, tint, high);

        /// <summary>A locked thing was tapped: shake already happened; say why and make the "no" sound.</summary>
        public void Deny(string reason)
        {
            Play(UiCue.Deny);
            if (!string.IsNullOrEmpty(reason)) Toast(reason);
        }
    }
}
