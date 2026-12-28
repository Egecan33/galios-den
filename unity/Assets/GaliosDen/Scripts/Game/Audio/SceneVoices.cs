using GaliosDen.Core.Locale;
using UnityEngine;

namespace GaliosDen.Game.Audio
{
    /// <summary>
    /// Finds the recording of a spoken line by its id (<c>keeper.fall.1</c>, see
    /// <see cref="Core.Story.SceneLines"/>): <c>Resources/Voice/&lt;language&gt;/&lt;id&gt;</c>
    /// first, then <c>Resources/Voice/&lt;id&gt;</c>, one for every language. No
    /// recording is no mistake: the line is read, not heard, and the scene
    /// keeps its own time.
    /// </summary>
    public static class SceneVoices
    {
        public const string Folder = "Voice/";

        public static AudioClip Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var clip = Resources.Load<AudioClip>(Folder + Loc.Language + "/" + id);
            return clip != null ? clip : Resources.Load<AudioClip>(Folder + id);
        }
    }
}
