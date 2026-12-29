using System.Collections.Generic;
using GaliosDen.Game.Platform;
using NUnit.Framework;
using UnityEngine;

namespace GaliosDen.Platform.Tests
{
    /// <summary>The playtest switches come from a URL or the command line; a phone has neither and must get the plain game.</summary>
    public sealed class LaunchOptionsTests
    {
        private static void AssertPlainGame(LaunchOptions options)
        {
            Assert.That(options.Seed.HasValue, Is.False);
            Assert.That(options.Autopilot, Is.Null);
            Assert.That(options.Speed, Is.EqualTo(1f));
            Assert.That(options.Fresh, Is.False);
            Assert.That(options.Lab, Is.False);
            Assert.That(options.LabPick, Is.Null);
            Assert.That(options.LabDepth, Is.EqualTo(1));
            Assert.That(options.LabGenes, Is.Null);
            Assert.That(options.Shiny, Is.Null);
            Assert.That(options.Dev, Is.False);
            Assert.That(options.DevFresh, Is.False);
            Assert.That(options.SaveSlot, Is.Null, "the plain game uses the player's own save keys");
        }

        [Test]
        public void Only_a_players_own_game_meets_the_server_and_a_local_copy_is_a_machines_own_address()
        {
            LaunchOptions From(string query) => LaunchOptions.From(WebBridge.ParseQuery(query));
            Assert.That(OnlineConfig.IsPlayers(From("?lang=tr&muted=1")), Is.True);
            foreach (string other in new[] { "?fresh=1", "?dev=1", "?dev=2", "?autopilot=good" }) Assert.That(OnlineConfig.IsPlayers(From(other)), Is.False, other);
            Assert.That(OnlineConfig.IsPlayers(LaunchOptions.Create(null, fresh: false, saveSlot: "a-test")), Is.False, "a test's slot");
            Assert.That(OnlineConfig.IsPlayers(null), Is.False);

            const string released = "https://egecan33.github.io/galios-den/play/";
            Assert.That(OnlineConfig.TryGet(From(string.Empty), out _), Is.False, "the editor and its tests never reach the players' server");
            Assert.That(OnlineConfig.TryGet(From("?boards=live"), out _), Is.False, "not even when told to");
            Assert.That(OnlineConfig.Choose(From(string.Empty), released, true), Is.Null);
            Assert.That(OnlineConfig.Choose(From(string.Empty), released, false), Is.EqualTo(OnlineConfig.Url), "the released page");
            Assert.That(OnlineConfig.Choose(From(string.Empty), string.Empty, false), Is.EqualTo(OnlineConfig.Url), "a phone or a Mac");
            foreach (string page in new[] { "http://localhost:8000/", "http://127.0.0.1:8000/play/index.html", "http://[::1]:8000/", "http://192.168.1.20:8000/", "file:///tmp/play/index.html" })
            {
                Assert.That(OnlineConfig.Choose(From(string.Empty), page, false), Is.Null, page);
                Assert.That(OnlineConfig.Choose(From("?boards=live"), page, false), Is.EqualTo(OnlineConfig.Url), page + " when told to");
            }

            foreach (string other in new[] { "?fresh=1", "?dev=1", "?autopilot=good", "?fresh=1&boards=live" }) Assert.That(OnlineConfig.Choose(From(other), released, false), Is.Null, other);
            Assert.That(OnlineConfig.TryGet(From("?fresh=1&boards=http://127.0.0.1:8787/"), out string url), Is.True, "a local copy serves any session");
            Assert.That(url, Is.EqualTo("http://127.0.0.1:8787"));
            Assert.That(OnlineConfig.TryGet(From("?boards=http://example.com:8787"), out _), Is.False);
            Assert.That(OnlineConfig.TryGet(From("?boards=http://127.0.0.1.example.com"), out _), Is.False);
        }

        [Test]
        public void Dev_uses_its_own_slot_and_fresh_rebuilds_it_instead_of_never_saving()
        {
            var dev = LaunchOptions.From(WebBridge.ParseQuery("?dev=1&naming=0&lang=tr&gfx=info"));
            Assert.That(dev.Dev, Is.True);
            Assert.That(dev.SaveSlot, Is.EqualTo(LaunchOptions.DevSlot));
            Assert.That(dev.Fresh, Is.False, "developer mode saves, in its own slot");
            Assert.That(dev.DevFresh, Is.False);
            Assert.That(dev.Language, Is.EqualTo("tr"), "works with the other switches");
            Assert.That(dev.NameHouse, Is.False);
            Assert.That(dev.Gfx, Is.EqualTo(GfxSwitch.Info));

            var again = LaunchOptions.From(WebBridge.ParseQuery("?dev=1&fresh"));
            Assert.That(again.Dev && again.DevFresh, Is.True);
            Assert.That(again.Fresh, Is.False);
            Assert.That(again.SaveSlot, Is.EqualTo(LaunchOptions.DevSlot));
            Assert.That(dev.DevPreset, Is.EqualTo(GaliosDen.Core.Meta.DevPreset.Maxed));
            Assert.That(LaunchOptions.From(WebBridge.ParseQuery("?dev=true")).DevPreset, Is.EqualTo(GaliosDen.Core.Meta.DevPreset.Maxed), "any other value is the full house");

            // ?dev=2: the half-built house, in a slot apart from the player's and from ?dev=1's.
            var half = LaunchOptions.From(WebBridge.ParseQuery("?dev=2&muted=1"));
            Assert.That(half.Dev, Is.True);
            Assert.That(half.DevPreset, Is.EqualTo(GaliosDen.Core.Meta.DevPreset.Half));
            Assert.That(half.SaveSlot, Is.EqualTo(LaunchOptions.HalfDevSlot));
            Assert.That(LaunchOptions.HalfDevSlot, Is.Not.EqualTo(LaunchOptions.DevSlot));
            Assert.That(half.Fresh || half.DevFresh, Is.False);
            Assert.That(half.Muted, Is.True);
            var halfAgain = LaunchOptions.From(WebBridge.ParseQuery("?dev=2&fresh"));
            Assert.That(halfAgain.DevFresh && !halfAgain.Fresh, Is.True, "fresh rebuilds the half house in its own slot");
            Assert.That(halfAgain.SaveSlot, Is.EqualTo(LaunchOptions.HalfDevSlot));
            Assert.That(LaunchOptions.From(WebBridge.ParseArguments(new[] { "Gabalio", "-gd-dev", "2" })).SaveSlot, Is.EqualTo(LaunchOptions.HalfDevSlot), "and on the desktop");

            Assert.That(LaunchOptions.From(WebBridge.ParseQuery("?dev=0")).Dev, Is.False);
            Assert.That(LaunchOptions.From(WebBridge.ParseQuery("?dev=0")).SaveSlot, Is.Null);
            Assert.That(LaunchOptions.From(WebBridge.ParseQuery("?fresh")).DevFresh, Is.False, "plain fresh still never saves");
            Assert.That(LaunchOptions.From(WebBridge.ParseQuery("?fresh")).Fresh, Is.True);

            var desktop = LaunchOptions.From(WebBridge.ParseArguments(new[] { "Gabalio", "-gd-dev", "-gd-seed", "4" }));
            Assert.That(desktop.Dev, Is.True, "the desktop build turns it on from the command line");
            Assert.That(desktop.SaveSlot, Is.EqualTo(LaunchOptions.DevSlot));

            var lab = LaunchOptions.From(WebBridge.ParseQuery("?lab=1&pick=Sigil&dev=1"));
            Assert.That(lab.Lab && lab.Fresh, Is.True, "the lab still never saves");
            Assert.That(lab.Dev, Is.False);
        }

        [Test]
        public void The_shiny_switch_names_a_rarity_and_zero_turns_it_off()
        {
            Assert.That(LaunchOptions.From(WebBridge.ParseQuery("?shiny=Legendary")).Shiny, Is.EqualTo("Legendary"));
            Assert.That(LaunchOptions.From(WebBridge.ParseQuery("?shiny=1")).Shiny, Is.EqualTo("1"));
            Assert.That(LaunchOptions.From(WebBridge.ParseQuery("?shiny=0")).Shiny, Is.Null);
        }

        [Test]
        public void No_url_and_no_arguments_give_the_plain_game()
        {
            Assert.That(WebBridge.ParseQuery(null).Count, Is.EqualTo(0));
            Assert.That(WebBridge.ParseQuery(string.Empty).Count, Is.EqualTo(0));
            Assert.That(WebBridge.ParseQuery("?").Count, Is.EqualTo(0));
            Assert.That(WebBridge.ParseArguments(null).Count, Is.EqualTo(0));
            Assert.That(WebBridge.ParseArguments(new string[0]).Count, Is.EqualTo(0));

            AssertPlainGame(LaunchOptions.From(null));
            AssertPlainGame(LaunchOptions.From(new Dictionary<string, string>()));
            AssertPlainGame(LaunchOptions.From(WebBridge.ParseQuery(null)));
            AssertPlainGame(LaunchOptions.From(WebBridge.ParseArguments(null)));
        }

        [Test]
        public void Arguments_that_are_not_ours_are_ignored()
        {
            // What a phone or the editor passes on its own.
            var parsed = WebBridge.ParseArguments(new[] { "/var/containers/Bundle/Application/GaliosDen.app/GaliosDen", "-batchmode", "-projectPath", "unity", null });
            Assert.That(parsed.Count, Is.EqualTo(0));
            AssertPlainGame(LaunchOptions.From(parsed));
        }

        [Test]
        public void The_web_query_still_sets_every_switch()
        {
            var options = LaunchOptions.From(WebBridge.ParseQuery("?seed=7&autopilot=Human&speed=2.5&fresh"));
            Assert.That(options.Seed, Is.EqualTo(7ul));
            Assert.That(options.Autopilot, Is.EqualTo("human"));
            Assert.That(options.Speed, Is.EqualTo(2.5f));
            Assert.That(options.Fresh, Is.True);
            Assert.That(options.Lab, Is.False);

            var lab = LaunchOptions.From(WebBridge.ParseQuery("lab=1&pick=Sigil&depth=7&genes=Colorblind%2CSeasick"));
            Assert.That(lab.Lab, Is.True);
            Assert.That(lab.Fresh, Is.True);
            Assert.That(lab.LabPick, Is.EqualTo("Sigil"));
            Assert.That(lab.LabDepth, Is.EqualTo(7));
            Assert.That(lab.LabGenes, Is.EqualTo("Colorblind,Seasick"));
        }

        [Test]
        public void Command_line_switches_read_like_the_query()
        {
            var options = LaunchOptions.From(WebBridge.ParseArguments(new[] { "game", "-gd-seed", "12", "-gd-fresh", "-gd-autopilot", "perfect", "-other" }));
            Assert.That(options.Seed, Is.EqualTo(12ul));
            Assert.That(options.Fresh, Is.True);
            Assert.That(options.Autopilot, Is.EqualTo("perfect"));
        }

        [Test]
        public void Nonsense_values_fall_back_to_the_plain_game()
        {
            var options = LaunchOptions.From(WebBridge.ParseQuery("seed=abc&speed=fast&depth=x&lab=0&&=&%zz=1"));
            Assert.That(options.Seed.HasValue, Is.False);
            Assert.That(options.Speed, Is.EqualTo(1f));
            Assert.That(options.Lab, Is.False);
            Assert.That(options.Fresh, Is.False);

            // Speed is kept inside what the game can play at.
            Assert.That(LaunchOptions.From(WebBridge.ParseQuery("speed=900")).Speed, Is.EqualTo(8f));
            Assert.That(LaunchOptions.From(WebBridge.ParseQuery("speed=0")).Speed, Is.EqualTo(0.25f));
        }

        [Test]
        public void Graphics_switches_are_off_unless_the_url_asks_and_each_word_switches_one_suspect()
        {
            Assert.That(LaunchOptions.From(null).Gfx, Is.EqualTo(GfxSwitch.None));
            Assert.That(LaunchOptions.From(WebBridge.ParseQuery("?seed=7&fresh")).Gfx, Is.EqualTo(GfxSwitch.None));
            Assert.That(LaunchOptions.From(WebBridge.ParseQuery("?gfx=")).Gfx, Is.EqualTo(GfxSwitch.None));

            Assert.That(GfxSwitches.Parse("nopost"), Is.EqualTo(GfxSwitch.NoPost));
            Assert.That(GfxSwitches.Parse("noadd"), Is.EqualTo(GfxSwitch.NoAdd));
            Assert.That(GfxSwitches.Parse("noinst"), Is.EqualTo(GfxSwitch.NoInstancing));
            Assert.That(GfxSwitches.Parse("noaa"), Is.EqualTo(GfxSwitch.NoAntiAliasing));
            Assert.That(GfxSwitches.Parse("nofog"), Is.EqualTo(GfxSwitch.NoFog));
            Assert.That(GfxSwitches.Parse("dpr1"), Is.EqualTo(GfxSwitch.Dpr1));
            Assert.That(GfxSwitches.Parse("info"), Is.EqualTo(GfxSwitch.Info));
            Assert.That(GfxSwitches.Parse("safe"), Is.EqualTo(GfxSwitch.NoPost | GfxSwitch.NoAdd | GfxSwitch.NoInstancing | GfxSwitch.NoAntiAliasing | GfxSwitch.NoFog | GfxSwitch.Dpr1));
            Assert.That(GfxSwitches.Parse("safe") & GfxSwitch.Info, Is.EqualTo(GfxSwitch.None), "safe switches suspects off; it shows nothing");

            // Combined, in any case and spacing, with unknown words skipped; and alongside a normal saved game.
            var options = LaunchOptions.From(WebBridge.ParseQuery("?gfx=SAFE,%20info,sparkle"));
            Assert.That(options.Gfx, Is.EqualTo(GfxSwitches.Safe | GfxSwitch.Info));
            Assert.That(options.Fresh, Is.False, "the switches leave the saved game alone");
            Assert.That(LaunchOptions.From(WebBridge.ParseQuery("gfx=nofog,noadd")).Gfx, Is.EqualTo(GfxSwitch.NoFog | GfxSwitch.NoAdd));
            Assert.That(GfxSwitches.Describe(GfxSwitch.NoFog | GfxSwitch.Info), Is.EqualTo("nofog,info"));
        }

        [Test]
        public void The_second_round_of_graphics_switches_each_parse_to_one_word_and_safe_leaves_them_off()
        {
            var words = new (string word, GfxSwitch value)[]
            {
                ("unlit", GfxSwitch.Unlit), ("near", GfxSwitch.Near),
                ("nodust", GfxSwitch.NoDust), ("dpr2", GfxSwitch.Dpr2), ("oldgfx", GfxSwitch.OldGfx),
                ("nofxaa", GfxSwitch.NoFxaa), ("oldlights", GfxSwitch.OldLights),
                ("high", GfxSwitch.High), ("light", GfxSwitch.Light), ("noshadow", GfxSwitch.NoShadow),
                ("nobloom", GfxSwitch.NoBloom), ("nograde", GfxSwitch.NoGrade), ("noblur", GfxSwitch.NoBlur),
            };
            var all = GfxSwitch.None;
            foreach (var (word, value) in words)
            {
                Assert.That(GfxSwitches.Parse(word), Is.EqualTo(value), word);
                Assert.That(GfxSwitches.Parse(" " + word.ToUpperInvariant() + " "), Is.EqualTo(value), word + " in capitals and spaces");
                Assert.That(GfxSwitches.Describe(value), Is.EqualTo(word), "the info line names it as the URL does");
                Assert.That(GfxSwitches.Safe & value, Is.EqualTo(GfxSwitch.None), "safe keeps its old meaning without " + word);
                Assert.That(all & value, Is.EqualTo(GfxSwitch.None), word + " has its own bit");
                all |= value;
            }

            Assert.That(LaunchOptions.From(null).Gfx & all, Is.EqualTo(GfxSwitch.None), "all off unless the URL asks");
            var options = LaunchOptions.From(WebBridge.ParseQuery("?gfx=oldgfx,info"));
            Assert.That(options.Gfx, Is.EqualTo(GfxSwitch.OldGfx | GfxSwitch.Info));
            Assert.That(options.Fresh, Is.False, "the switches leave the saved game alone");
        }

        [Test]
        public void Old_graphics_and_its_single_switches_each_restore_their_own_part_and_none_restores_the_new_default()
        {
            try
            {
                GfxDiagnostics.Apply(GfxSwitch.OldGfx);
                Assert.That(GaliosDen.Game.Art.FaceSeparation.Enabled, Is.False);
                Assert.That(QualitySettings.pixelLightCount, Is.EqualTo(GfxDiagnostics.OldPixelLights));
                Assert.That(SceneAntialias.Wanted(), Is.False);
                GfxDiagnostics.Apply(GfxSwitch.OldLights);
                Assert.That(GaliosDen.Game.Art.FaceSeparation.Enabled, Is.True, "oldlights changes only the lights");
                Assert.That(QualitySettings.pixelLightCount, Is.EqualTo(GfxDiagnostics.OldPixelLights));
                GfxDiagnostics.Apply(GfxSwitch.NoFxaa);
                Assert.That(SceneAntialias.Wanted(), Is.False);
                Assert.That(QualitySettings.pixelLightCount, Is.EqualTo(GfxDiagnostics.PixelLights));
                GfxDiagnostics.Apply(GfxSwitch.None);
                Assert.That(GaliosDen.Game.Art.FaceSeparation.Enabled, Is.True);
                Assert.That(QualitySettings.pixelLightCount, Is.EqualTo(GfxDiagnostics.PixelLights));
                Assert.That(SceneAntialias.Wanted(), Is.True);
            }
            finally
            {
                GfxDiagnostics.Apply(GfxSwitch.None);
            }
        }
    }
}
