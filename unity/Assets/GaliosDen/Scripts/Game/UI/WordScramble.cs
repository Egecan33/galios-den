using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Word-Blind: some of the words on screen come out as gibberish in Greek
    /// letters. A label's <c>text</c> is never changed; each label's
    /// <see cref="TextPipe"/> gets a reader that swaps the letters on their
    /// way to the mesh, after the translation, so everything that reads a
    /// label back still gets the real words.
    /// <para>
    /// Which words go is decided by the word itself and the heir, not by
    /// chance at draw time: the same word is always the same gibberish for
    /// this heir, on every screen and every frame. Numbers, symbols, rich
    /// text tags and words of one or two letters are left alone. Where the
    /// player chooses (the Hall, an heir's card, the picker, the gate, an
    /// event's card) most words go; elsewhere most stay.
    /// </para>
    /// The letters are seven Greek ones that look like no Latin letter in
    /// either case, so a label set in capitals is still plainly gibberish.
    /// Inter has them all and the display and lore faces have none of them,
    /// so a gibberish word in a heading is drawn whole in Inter (the display
    /// face does have a delta, an omega and a pi, which is why those three
    /// are not used: a word must not come out in two typefaces).
    /// </summary>
    public sealed class WordScramble
    {
        /// <summary>The share of words, in percent, that turn to gibberish where the player chooses.</summary>
        public const int ChoicePercent = 75;

        /// <summary>The share elsewhere: enough plain words survive to play by.</summary>
        public const int ElsewherePercent = 30;

        /// <summary>Shorter words are never touched.</summary>
        public const int ShortestWord = 3;

        /// <summary>Every letter a scrambled word can be made of: gamma, theta, lambda, xi, sigma, phi and psi, in capitals and small.</summary>
        public const string Letters = Capitals + Smalls;

        private const string Capitals = "\u0393\u0398\u039B\u039E\u03A3\u03A6\u03A8";
        private const string Smalls = "\u03B3\u03B8\u03BB\u03BE\u03C3\u03C6\u03C8";

        private static readonly Predicate<TMP_Text> Gone = label => label == null;
        private static readonly StringBuilder Builder = new StringBuilder(256);

        private readonly Reader _choice;
        private readonly Reader _elsewhere;
        private readonly List<TMP_Text> _found = new List<TMP_Text>(256);
        private readonly List<TMP_Text> _read = new List<TMP_Text>(256);
        private readonly List<Type> _choicePlaces = new List<Type>();
        private bool _on;
        private int _salt;
        private int _tidyAt = 512;

        public WordScramble()
        {
            _choice = new Reader(this, ChoicePercent);
            _elsewhere = new Reader(this, ElsewherePercent);
            _choicePlaces.Add(typeof(HallScreen));
            _choicePlaces.Add(typeof(HeirCard));
            _choicePlaces.Add(typeof(HeirPickerView));

            // The screens that stop a run for a decision: the gate between floors, an event's card.
            _choicePlaces.Add(typeof(ScreenView));
        }

        /// <summary>True while labels are being read as gibberish.</summary>
        public bool On => _on;

        /// <summary>How many labels have a reader right now.</summary>
        public int Reading => _read.Count;

        /// <summary>
        /// The heir's own mix: which words go differs from heir to heir.
        /// Changing it re-reads every label.
        /// </summary>
        public int Salt
        {
            get => _salt;
            set
            {
                if (value == _salt) return;
                _salt = value;
                _choice.Forget();
                _elsewhere.Forget();
                for (int i = 0; i < _read.Count; i++) Redraw(_read[i]);
            }
        }

        /// <summary>Adds a screen type whose labels count as a place of choice.</summary>
        public void AddChoicePlace(Type screen)
        {
            if (screen != null && !_choicePlaces.Contains(screen)) _choicePlaces.Add(screen);
        }

        /// <summary>
        /// Call every frame, late. While <paramref name="on"/>, every active
        /// label under <paramref name="roots"/> that has no reader yet gets
        /// one before the canvases are drawn, so a new screen never shows a
        /// frame of plain words. Turning off takes every reader away again.
        /// </summary>
        public void Tick(bool on, IReadOnlyList<Transform> roots)
        {
            if (!on)
            {
                if (_on) Stop();
                return;
            }

            _on = true;
            for (int r = 0; r < roots.Count; r++)
            {
                var root = roots[r];
                if (root == null) continue;
                root.GetComponentsInChildren(false, _found);
                for (int i = 0; i < _found.Count; i++)
                {
                    var label = _found[i];
                    var pipe = TextPipe.On(label);
                    if (pipe.Scramble != null || pipe.Unscrambled) continue;
                    pipe.Scramble = InChoicePlace(label.transform) ? _choice : _elsewhere;
                    _read.Add(label);
                    Redraw(label);
                }
            }

            _found.Clear();

            // Screens destroy and rebuild their rows; drop the labels that are gone before the list grows without end.
            if (_read.Count > _tidyAt)
            {
                _read.RemoveAll(Gone);
                _tidyAt = _read.Count * 2 + 512;
            }
        }

        /// <summary>Takes every reader away; labels show their real words from the next draw.</summary>
        public void Stop()
        {
            _on = false;
            for (int i = 0; i < _read.Count; i++)
            {
                var label = _read[i];
                if (label == null || !(label.textPreprocessor is TextPipe pipe)) continue;
                var reader = pipe.Scramble;
                if (!ReferenceEquals(reader, _choice) && !ReferenceEquals(reader, _elsewhere)) continue;
                pipe.Scramble = null;
                Redraw(label);
            }

            _read.Clear();
        }

        /// <summary>Marks a label as never to be scrambled (the Word-Blind picture's own plain word).</summary>
        public static void Keep(TMP_Text label)
        {
            var pipe = TextPipe.On(label);
            if (pipe != null) pipe.Unscrambled = true;
        }

        /// <summary>What a label really shows: its text as the mesh has it, after any reader.</summary>
        public static string Shown(TMP_Text label)
        {
            if (label == null) return string.Empty;
            label.ForceMeshUpdate(true, true);
            return label.GetParsedText();
        }

        /// <summary>
        /// <paramref name="text"/> with <paramref name="percent"/> of its words
        /// turned to gibberish, for the heir with <paramref name="salt"/>.
        /// Returns the same string when no word goes.
        /// </summary>
        public static string Garble(string text, int percent, int salt)
        {
            if (string.IsNullOrEmpty(text) || percent <= 0) return text;
            int length = text.Length;
            bool changed = false;
            Builder.Length = 0;
            int i = 0;
            while (i < length)
            {
                char c = text[i];

                // A rich text tag goes through whole, and so does an escape such as \n.
                if (c == '<')
                {
                    int close = TagEnd(text, i);
                    if (close > i)
                    {
                        Builder.Append(text, i, close - i + 1);
                        i = close + 1;
                        continue;
                    }
                }
                else if (c == '\\' && i + 1 < length)
                {
                    Builder.Append(c).Append(text[i + 1]);
                    i += 2;
                    continue;
                }

                if (!char.IsLetter(c))
                {
                    Builder.Append(c);
                    i++;
                    continue;
                }

                int end = i + 1;
                while (end < length && char.IsLetter(text[end])) end++;
                int letters = end - i;
                uint hash = Hash(text, i, letters, salt);
                if (letters >= ShortestWord && hash % 100u < (uint)percent)
                {
                    uint roll = hash;
                    for (int k = i; k < end; k++)
                    {
                        roll = roll * 1103515245u + 12345u;
                        int pick = (int)((roll >> 16) % (uint)Capitals.Length);
                        Builder.Append(char.IsUpper(text[k]) ? Capitals[pick] : Smalls[pick]);
                    }

                    changed = true;
                }
                else
                {
                    Builder.Append(text, i, letters);
                }

                i = end;
            }

            return changed ? Builder.ToString() : text;
        }

        /// <summary>True when <paramref name="text"/> has any of the gibberish letters in it.</summary>
        public static bool HasGibberish(string text)
        {
            if (text == null) return false;
            for (int i = 0; i < text.Length; i++) if (Letters.IndexOf(text[i]) >= 0) return true;
            return false;
        }

        private static void Redraw(TMP_Text label)
        {
            // An inactive label reads its text again when it is next shown.
            if (label != null && label.isActiveAndEnabled) label.SetAllDirty();
        }

        private bool InChoicePlace(Transform label)
        {
            for (var at = label; at != null; at = at.parent)
            {
                for (int i = 0; i < _choicePlaces.Count; i++)
                {
                    if (at.GetComponent(_choicePlaces[i]) != null) return true;
                }
            }

            return false;
        }

        /// <summary>The index of the '>' closing a tag that opens at <paramref name="open"/>, or -1 when it is only a less-than sign.</summary>
        private static int TagEnd(string text, int open)
        {
            if (open + 1 >= text.Length) return -1;
            char first = text[open + 1];
            if (!char.IsLetter(first) && first != '/' && first != '#') return -1;
            int limit = Mathf.Min(text.Length, open + 96);
            for (int i = open + 1; i < limit; i++)
            {
                if (text[i] == '>') return i;
                if (text[i] == '<') return -1;
            }

            return -1;
        }

        /// <summary>The word's own number, whatever its case, mixed with the heir's.</summary>
        private static uint Hash(string text, int start, int count, int salt)
        {
            uint hash = 2166136261u ^ (uint)salt;
            for (int i = start; i < start + count; i++)
            {
                hash ^= char.ToLowerInvariant(text[i]);
                hash *= 16777619u;
            }

            // The low bits of this hash follow the last letter too closely; fold the high ones in.
            hash ^= hash >> 15;
            hash *= 2246822519u;
            hash ^= hash >> 13;
            return hash;
        }

        /// <summary>The hook on one label: reads its text as the heir does.</summary>
        private sealed class Reader : ITextPreprocessor
        {
            private const int Remembered = 256;
            private readonly Dictionary<string, string> _seen = new Dictionary<string, string>();
            private readonly WordScramble _owner;
            private readonly int _percent;

            public Reader(WordScramble owner, int percent)
            {
                _owner = owner;
                _percent = percent;
            }

            public void Forget() => _seen.Clear();

            public string PreprocessText(string text)
            {
                if (_owner == null || string.IsNullOrEmpty(text)) return text;
                if (_seen.TryGetValue(text, out string known)) return known;
                string garbled = Garble(text, _percent, _owner._salt);

                // Only what changed is worth remembering; counters and timers pass through untouched.
                if (!ReferenceEquals(garbled, text))
                {
                    if (_seen.Count >= Remembered) _seen.Clear();
                    _seen[text] = garbled;
                }

                return garbled;
            }
        }
    }
}
