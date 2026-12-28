using GaliosDen.Core.Lineage;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A face for a rival house on a board. The house's name decides the look, so a house is known by its face from one
    /// day to the next; nothing is saved. The class is the one it played, or its own when the board does not say.
    /// </summary>
    public static class RivalFace
    {
        public static Heir Of(string house, HeroClassId? played)
        {
            uint hash = 2166136261u;
            foreach (char c in house ?? string.Empty) hash = (hash ^ c) * 16777619u;
            // The low bits of this hash follow the last letter: mixed once more so that near names do not look alike.
            hash = (hash ^ hash >> 15) * 2246822519u;
            hash ^= hash >> 13;
            var look = new Look((int)(hash & 7), (int)(hash >> 3 & 7), (int)(hash >> 6 & 7), (int)(hash >> 9 & 3), (int)(hash >> 11 & 7), (int)(hash >> 14 & 7));
            var heroClass = played ?? HeroClassCatalog.All[(int)(hash >> 17 & 1023) % HeroClassCatalog.All.Count].Id;
            return new Heir(1, Heir.NoParent, 1, string.IsNullOrEmpty(house) ? "?" : house, heroClass, new GeneId[0], new GeneId[0], look);
        }
    }
}
