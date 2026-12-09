// Compiled only while the editor's build target is iOS, which needs the iOS
// module: UnityEditor.iOS.Xcode does not exist without it.
#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace GaliosDen.Editor
{
    /// <summary>
    /// After the Xcode project is exported: tells App Store Connect the game
    /// uses no encryption of its own (it never goes online), so every upload
    /// is not held back by the export-compliance question.
    /// </summary>
    public static class IosPostBuild
    {
        [PostProcessBuild]
        public static void OnPostProcessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string plistPath = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.WriteToFile(plistPath);
        }
    }
}
#endif
