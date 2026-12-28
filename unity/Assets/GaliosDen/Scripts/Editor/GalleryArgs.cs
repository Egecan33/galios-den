using System;
using System.Runtime.ExceptionServices;
using UnityEditor;
using UnityEngine;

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

        /// <summary>
        /// What a gallery does with an error it has logged: a batch run of its own ends with code 1;
        /// under a caller that set <see cref="Override"/> the error goes to that caller and the editor stays open.
        /// </summary>
        public static void Failed(Exception error)
        {
            if (Override != null) ExceptionDispatchInfo.Capture(error).Throw();
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
