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

        public void Play(UiCue cue) => Cue?.Invoke(cue);

        public void Toast(string text, Color? tint = null, bool high = false) => Chrome.Toast(Overlay, text, tint, high);

        /// <summary>A locked thing was tapped: shake already happened; say why and make the "no" sound.</summary>
        public void Deny(string reason)
        {
            Play(UiCue.Deny);
            if (!string.IsNullOrEmpty(reason)) Toast(reason);
        }
    }
}
