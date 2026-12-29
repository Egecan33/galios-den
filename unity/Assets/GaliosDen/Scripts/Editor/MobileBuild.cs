using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Editor
{
    /// <summary>
    /// The iOS and Android builds and the player settings they need. Batch
    /// mode (see <c>tools/build-ios.sh</c> and <c>tools/build-android.sh</c>):
    /// <list type="bullet">
    /// <item><c>-buildTarget iOS -executeMethod GaliosDen.Editor.MobileBuild.BuildIOS</c>
    /// exports the Xcode project to <c>build/ios</c>;</item>
    /// <item><c>-buildTarget Android -executeMethod GaliosDen.Editor.MobileBuild.BuildAndroid</c>
    /// writes <c>build/android/galios-den.aab</c>, signed with the keystore
    /// named by the environment (see <see cref="Signing"/>), never by
    /// anything in the repository;</item>
    /// <item><c>-executeMethod GaliosDen.Editor.MobileBuild.Configure</c> only
    /// applies the settings, which works without either module installed.</item>
    /// </list>
    /// The web build does not come through here and its settings are left alone.
    /// </summary>
    public static class MobileBuild
    {
        public const string BundleId = "com.egecanaktan.galiosden";

        /// <summary>The Android application id: the game's current name (the iOS bundle id above is unchanged).</summary>
        public const string AndroidId = "com.egecanaktan.gabaliosden";
        public const string Version = "1.0.3";
        // The Android version code: 0.8.1 was released as 801, so it must only grow from there (802 was 0.9.0, 803 is 0.9.1).
        public const int BuildNumber = 1003;
        public const string MinimumIos = "15.0"; // the lowest Unity 6.3 builds for

        /// <summary>Overrides for one build, so a new upload does not need a commit: the marketing version and the build number.</summary>
        public const string VersionVariable = "GALIOSDEN_VERSION";
        public const string BuildNumberVariable = "GALIOSDEN_BUILD_NUMBER";

        /// <summary>The Apple Developer team (ten characters) for automatic signing in the exported Xcode project; optional.</summary>
        public const string AppleTeamVariable = "GALIOSDEN_APPLE_TEAM_ID";

        /// <summary>Set to 1 for an APK to put straight on a phone instead of the store's AAB.</summary>
        public const string ApkVariable = "GALIOSDEN_APK";

        /// <summary>The Android upload keystore, read from the environment at build time and never written to the project.</summary>
        public sealed class Signing
        {
            public const string KeystoreVariable = "GALIOSDEN_KEYSTORE";
            public const string KeystorePasswordVariable = "GALIOSDEN_KEYSTORE_PASS";
            public const string AliasVariable = "GALIOSDEN_KEY_ALIAS";
            public const string AliasPasswordVariable = "GALIOSDEN_KEY_PASS";

            public string Keystore;
            public string KeystorePassword;
            public string Alias;
            public string AliasPassword;

            /// <summary>The variables that are not set; empty when the build can be signed.</summary>
            public readonly List<string> Missing = new List<string>();

            public bool Complete => Missing.Count == 0;

            /// <summary>Nothing set at all: a build for a phone on the desk, signed with Android's debug key.</summary>
            public bool Absent => Missing.Count == 4;

            public static Signing Read(Func<string, string> environment)
            {
                var signing = new Signing();
                signing.Keystore = signing.Take(environment, KeystoreVariable);
                signing.KeystorePassword = signing.Take(environment, KeystorePasswordVariable);
                signing.Alias = signing.Take(environment, AliasVariable);
                signing.AliasPassword = signing.Take(environment, AliasPasswordVariable);
                return signing;
            }

            private string Take(Func<string, string> environment, string name)
            {
                string value = environment(name);
                if (string.IsNullOrEmpty(value)) Missing.Add(name);
                return value;
            }
        }

        private static string RepositoryRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

        // ---------- Settings ----------

        [MenuItem("Galio's Den/Mobile/Apply Player Settings")]
        public static void Configure()
        {
            string version = Environment.GetEnvironmentVariable(VersionVariable);
            string build = Environment.GetEnvironmentVariable(BuildNumberVariable);
            int buildNumber = int.TryParse(build, out int parsed) && parsed > 0 ? parsed : BuildNumber;

            PlayerSettings.productName = ProjectSetup.ProductName;
            PlayerSettings.bundleVersion = string.IsNullOrEmpty(version) ? Version : version;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidId);

            // Portrait only: the layout is 1080 x 1920 and nothing turns it.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.statusBarHidden = true;
            PlayerSettings.muteOtherAudioSources = false; // a podcast keeps playing under the game

            // The splash is off (ProjectSetup; Unity 6 Personal may skip it too); if it is ever shown, it and the launch screen share the den's dusk.
            PlayerSettings.SplashScreen.backgroundColor = AppIcons.Backdrop;
            PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.LightOnDark;

            // iOS: IL2CPP (the only backend there), 64-bit, iPhone and iPad, full screen.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.iOS, ManagedStrippingLevel.Low); // as the web build, which is IL2CPP too
            PlayerSettings.SetArchitecture(NamedBuildTarget.iOS, 1); // ARM64
            PlayerSettings.iOS.buildNumber = buildNumber.ToString();
            PlayerSettings.iOS.targetOSVersionString = MinimumIos;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.iOS.requiresFullScreen = true;
            PlayerSettings.iOS.hideHomeButton = false;
            // A swipe that starts at the bottom edge is more often a dodge than a trip home: the first one only wakes the home bar.
            PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.BottomEdge;
            PlayerSettings.iOS.SetiPhoneLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
            PlayerSettings.iOS.SetiPadLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
            string team = Environment.GetEnvironmentVariable(AppleTeamVariable);
            if (!string.IsNullOrEmpty(team))
            {
                PlayerSettings.iOS.appleDeveloperTeamID = team;
                PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            }

            // Android: IL2CPP, 64-bit plus ARMv7 for older phones, Android 7.1 (API 25, the lowest Unity 6.3 builds for) and up, the newest installed SDK as the target.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.bundleVersionCode = buildNumber;
            PlayerSettings.Android.forceInternetPermission = true; // the online boards (docs/LEADERBOARDS.md); declared, not left to Unity to guess
            PlayerSettings.Android.forceSDCardPermission = false;
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.renderOutsideSafeArea = true; // the world draws under a cutout; SafeAreaFitter keeps the interface out of it
            PlayerSettings.Android.appCategory = "game"; // what androidIsGame = true meant
            PlayerSettings.Android.androidTVCompatibility = false;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 }); // what the web build is tuned on
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.iOS, true); // Metal

            SetLaunchScreenColour(AppIcons.Backdrop);
            ApplyIcons();
            AssetDatabase.SaveAssets();
            Debug.Log($"Galio's Den: mobile player settings applied (iOS {BundleId}, Android {AndroidId}, {PlayerSettings.bundleVersion}, build {buildNumber}).");
        }

        /// <summary>The launch screen's plain colour has no scripting API; it lives in the settings asset.</summary>
        private static void SetLaunchScreenColour(Color colour)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var settings = new SerializedObject(assets[0]);
            foreach (string name in new[] { "iOSLaunchScreenBackgroundColor", "iOSLaunchScreeniPadBackgroundColor" })
            {
                var property = settings.FindProperty(name);
                if (property != null) property.colorValue = colour;
            }

            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// The default icon is the 1024 master, which every platform falls
        /// back to. The per-size slots belong to the iOS and Android modules:
        /// with a module installed its slots are filled from
        /// <see cref="AppIcons"/>'s files, without it there are none to fill.
        /// </summary>
        private static void ApplyIcons()
        {
            var master = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIcons.MasterPath);
            if (master == null)
            {
                Debug.LogWarning("Galio's Den: no app icon at " + AppIcons.MasterPath + "; run Galio's Den/Mobile/Render App Icons.");
                return;
            }

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { master }, IconKind.Any);
            FillIconSlots(NamedBuildTarget.iOS, master);
            FillIconSlots(NamedBuildTarget.Android, master);
        }

        private static void FillIconSlots(NamedBuildTarget group, Texture2D master)
        {
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(group))
            {
                var icons = PlayerSettings.GetPlatformIcons(group, kind);
                bool round = kind.ToString().IndexOf("Round", StringComparison.OrdinalIgnoreCase) >= 0;
                foreach (var icon in icons)
                {
                    if (icon.maxLayerCount >= 2)
                    {
                        // Adaptive: the back layer, then the front. A third (monochrome) layer, where there is one, stays empty.
                        var back = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIcons.AdaptiveBackgroundPath);
                        var front = Sized(AppIcons.AdaptiveForegroundPath(icon.width), AppIcons.AdaptiveForegroundPath(AppIcons.AdaptiveSizes[0]));
                        if (back != null) icon.SetTexture(back, 0);
                        if (front != null) icon.SetTexture(front, 1);
                    }
                    else if (group == NamedBuildTarget.Android)
                    {
                        icon.SetTexture(round
                            ? Sized(AppIcons.RoundPath(icon.width), AppIcons.RoundPath(AppIcons.AndroidSizes[0]))
                            : Sized(AppIcons.LegacyPath(icon.width), AppIcons.MasterPath));
                    }
                    else
                    {
                        icon.SetTexture(Sized(AppIcons.IosPath(icon.width), AppIcons.MasterPath));
                    }
                }

                PlayerSettings.SetPlatformIcons(group, kind, icons);
            }
        }

        /// <summary>The file drawn at exactly this size, or a larger one for Unity to scale.</summary>
        private static Texture2D Sized(string exact, string larger)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(exact);
            return texture != null ? texture : AssetDatabase.LoadAssetAtPath<Texture2D>(larger);
        }

        // ---------- Builds ----------

        [MenuItem("Galio's Den/Mobile/Build iOS (Xcode project)")]
        public static void BuildIOS()
        {
            if (!Supported(BuildTargetGroup.iOS, BuildTarget.iOS, "iOS Build Support")) return;
            ProjectSetup.Run();
            Configure();
            string output = Path.Combine(RepositoryRoot, "build", "ios");
            Finish(Build(BuildTargetGroup.iOS, BuildTarget.iOS, output,
                "Open build/ios/Unity-iPhone.xcodeproj in Xcode, pick your team under Signing & Capabilities, then Product > Archive."));
        }

        [MenuItem("Galio's Den/Mobile/Build Android (AAB)")]
        public static void BuildAndroid()
        {
            if (!Supported(BuildTargetGroup.Android, BuildTarget.Android, "Android Build Support (with OpenJDK and the Android SDK & NDK tools)")) return;
            ProjectSetup.Run();
            Configure();

            bool apk = Environment.GetEnvironmentVariable(ApkVariable) == "1";
            var signing = Signing.Read(Environment.GetEnvironmentVariable);
            if (!signing.Complete && !signing.Absent)
            {
                Fail("Galio's Den: the Android keystore is only half described. Not set: " + string.Join(", ", signing.Missing) + ".");
                return;
            }

            if (signing.Complete && !File.Exists(signing.Keystore))
            {
                Fail("Galio's Den: no keystore at " + signing.Keystore + " (" + Signing.KeystoreVariable + ").");
                return;
            }

            if (signing.Absent && !apk)
            {
                Debug.LogWarning("Galio's Den: no keystore in the environment, so this AAB is signed with Android's debug key. Google Play will refuse it. Set "
                    + Signing.KeystoreVariable + ", " + Signing.KeystorePasswordVariable + ", " + Signing.AliasVariable + " and " + Signing.AliasPasswordVariable + ".");
            }

            EditorUserBuildSettings.buildAppBundle = !apk;
            PlayerSettings.Android.useCustomKeystore = signing.Complete;
            if (signing.Complete)
            {
                PlayerSettings.Android.keystoreName = signing.Keystore;
                PlayerSettings.Android.keystorePass = signing.KeystorePassword;
                PlayerSettings.Android.keyaliasName = signing.Alias;
                PlayerSettings.Android.keyaliasPass = signing.AliasPassword;
            }

            bool built = false;
            try
            {
                string output = Path.Combine(RepositoryRoot, "build", "android", apk ? "galios-den.apk" : "galios-den.aab");
                built = Build(BuildTargetGroup.Android, BuildTarget.Android, output,
                    apk ? "Install it with: adb install -r build/android/galios-den.apk" : "Upload build/android/galios-den.aab to a Play Console testing track.");
            }
            finally
            {
                // The keystore's path and alias would otherwise be saved into ProjectSettings.asset.
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.keystoreName = string.Empty;
                PlayerSettings.Android.keyaliasName = string.Empty;
                AssetDatabase.SaveAssets();
            }

            Finish(built);
        }

        private static bool Supported(BuildTargetGroup group, BuildTarget target, string module)
        {
            if (BuildPipeline.IsBuildTargetSupported(group, target)) return true;
            Fail($"Galio's Den: this Unity ({Application.unityVersion}) has no {module}. Add the module in Unity Hub (Installs, the cog on this version, Add modules), then build again.");
            return false;
        }

        private static bool Build(BuildTargetGroup group, BuildTarget target, string output, string next)
        {
            if (EditorUserBuildSettings.activeBuildTarget != target)
            {
                // Batch builds start on the right target (-buildTarget); from the menu the editor switches here.
                EditorUserBuildSettings.SwitchActiveBuildTarget(group, target);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                target = target,
                targetGroup = group,
                locationPathName = output,
                options = BuildOptions.None,
            };

            var summary = BuildPipeline.BuildPlayer(options).summary;
            Debug.Log($"Galio's Den: {target} build {summary.result}, {summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalTime.TotalSeconds:0}s -> {output}");
            if (summary.result == BuildResult.Succeeded) Debug.Log("Galio's Den: " + next);
            return summary.result == BuildResult.Succeeded;
        }

        private static void Finish(bool built)
        {
            if (Application.isBatchMode) EditorApplication.Exit(built ? 0 : 1);
        }

        private static void Fail(string message)
        {
            Debug.LogError(message);
            if (Application.isBatchMode) EditorApplication.Exit(2);
        }
    }
}
