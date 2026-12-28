using System.Collections.Generic;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Story;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The Codex shelf of the scenes (unity/DESIGN.md, "Scenes"): a page for
    /// each, in the order of the story, sealed until the family has seen it or
    /// done what it tells. The page has the words again and plays the scene. The
    /// secret boss's is not listed before then, like his own page.
    /// </summary>
    public static class CodexSceneShelf
    {
        public const string Id = "scenes";

        public static string KeyOf(SceneId id) => "scene:" + id;

        private static CodexPicture PictureOf(SceneId id)
        {
            var boss = Scenes.BossOf(id);
            if (!boss.HasValue) return CodexPicture.Medallion(IconId.Gatekeeper, UiColors.ObsidianRow, UiColors.Gold);
            return BossCatalog.IsSecret(boss.Value) ? CodexPicture.Wrath() : CodexPicture.Of(EnemyCatalog.BossDefinition(boss.Value), UiColors.Gold);
        }

        internal static IEnumerable<CodexEntry> Entries(Progression family)
        {
            foreach (var id in Scenes.All)
            {
                bool known = Scenes.CanWatch(family, id);
                if (!known && Scenes.IsSecret(id)) continue;
                if (!known)
                {
                    var sealedEntry = new CodexEntry(KeyOf(id), "Not seen yet", false, PictureOf(id)) { Kicker = "SCENE" };
                    sealedEntry.Fact("Sealed", id == SceneId.Opening ? "It plays before a new family's first descent." : "It plays where a boss of the den falls to the family for the first time.", true);
                    yield return sealedEntry;
                    continue;
                }

                var entry = new CodexEntry(KeyOf(id), Scenes.TitleOf(id), true, PictureOf(id)) { Kicker = "SCENE", Scene = id };
                entry.Fact(string.Empty, Scenes.AboutOf(id));
                foreach (var line in Scenes.Build(family, id).Lines)
                {
                    if (line.Silent || line.Shot == SceneShot.Title) continue;
                    entry.Fact(SpeakerOf(line.Speaker) ?? string.Empty, line.Text);
                }

                yield return entry;
            }
        }

        /// <summary>The name over a character's line; null for the voice that tells the story and for words that are only read.</summary>
        public static string SpeakerOf(SceneSpeaker speaker)
        {
            switch (speaker)
            {
                case SceneSpeaker.Gabalio: return BossCatalog.Get(BossId.Galio).Name;
                case SceneSpeaker.Hexmother: return BossCatalog.Get(BossId.Hexmother).Name;
                case SceneSpeaker.Colossus: return BossCatalog.Get(BossId.Colossus).Name;
                case SceneSpeaker.ShadeKnight: return BossCatalog.Get(BossId.ShadeKnight).Name;
                case SceneSpeaker.FirstKeeper: return BossCatalog.Get(BossId.FirstKeeper).Name;
                default: return null;
            }
        }
    }
}
