using System;

namespace GaliosDen.Editor
{
    /// <summary>
    /// The arguments the gallery tools read: the editor's command line, or the list a caller
    /// sets when one open editor renders several galleries in a row.
    /// </summary>
    public static class GalleryArgs
    {
        /// <summary>Set to replace the command line; null reads the command line again.</summary>
        public static string[] Override;

        public static string[] All => Override ?? Environment.GetCommandLineArgs();
    }
}
