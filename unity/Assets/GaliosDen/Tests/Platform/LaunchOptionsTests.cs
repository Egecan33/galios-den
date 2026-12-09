using System.Collections.Generic;
using GaliosDen.Game.Platform;
using NUnit.Framework;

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
    }
}
