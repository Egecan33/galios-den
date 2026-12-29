using System.Collections.Generic;
using System.IO;
using System.Xml;
using GaliosDen.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace GaliosDen.Platform.Tests
{
    /// <summary>
    /// What the stores need from the project itself: the identifiers and
    /// player settings as committed, the icon, the privacy manifest, and a
    /// keystore that only ever comes from the environment.
    /// </summary>
    public sealed class MobileBuildTests
    {
        private static MobileBuild.Signing Read(Dictionary<string, string> environment) =>
            MobileBuild.Signing.Read(name => environment.TryGetValue(name, out var value) ? value : null);

        [Test]
        public void No_keystore_in_the_environment_is_a_debug_build()
        {
            var signing = Read(new Dictionary<string, string>());
            Assert.That(signing.Absent, Is.True);
            Assert.That(signing.Complete, Is.False);
            Assert.That(signing.Missing.Count, Is.EqualTo(4));
        }

        [Test]
        public void All_four_variables_sign_the_build()
        {
            var signing = Read(new Dictionary<string, string>
            {
                { MobileBuild.Signing.KeystoreVariable, "/keys/upload.keystore" },
                { MobileBuild.Signing.KeystorePasswordVariable, "one" },
                { MobileBuild.Signing.AliasVariable, "upload" },
                { MobileBuild.Signing.AliasPasswordVariable, "two" },
            });
            Assert.That(signing.Complete, Is.True);
            Assert.That(signing.Absent, Is.False);
            Assert.That(signing.Keystore, Is.EqualTo("/keys/upload.keystore"));
            Assert.That(signing.Alias, Is.EqualTo("upload"));
        }

        [Test]
        public void Half_a_keystore_is_refused_by_name()
        {
            var signing = Read(new Dictionary<string, string>
            {
                { MobileBuild.Signing.KeystoreVariable, "/keys/upload.keystore" },
                { MobileBuild.Signing.AliasVariable, string.Empty },
            });
            Assert.That(signing.Complete || signing.Absent, Is.False);
            Assert.That(signing.Missing, Is.EquivalentTo(new[]
            {
                MobileBuild.Signing.KeystorePasswordVariable, MobileBuild.Signing.AliasVariable, MobileBuild.Signing.AliasPasswordVariable,
            }));
        }

        [Test]
        public void No_keystore_is_written_into_the_project()
        {
            Assert.That(PlayerSettings.Android.useCustomKeystore, Is.False);
            Assert.That(string.IsNullOrEmpty(PlayerSettings.Android.keystoreName), Is.True);
            Assert.That(string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName), Is.True);
        }

        [Test]
        public void Each_store_gets_its_identifier_and_both_the_same_version()
        {
            Assert.That(PlayerSettings.productName, Is.EqualTo("Gabalio's Den"));
            Assert.That(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS), Is.EqualTo(MobileBuild.BundleId));
            Assert.That(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android), Is.EqualTo(MobileBuild.AndroidId));
            Assert.That(MobileBuild.BundleId, Is.EqualTo("com.egecanaktan.galiosden"));
            Assert.That(MobileBuild.AndroidId, Is.EqualTo("com.egecanaktan.gabaliosden"));
            Assert.That(PlayerSettings.bundleVersion, Is.EqualTo("1.0.4"));
            Assert.That(PlayerSettings.iOS.buildNumber, Is.EqualTo("1004"));
            Assert.That(PlayerSettings.Android.bundleVersionCode, Is.EqualTo(1004));
        }

        [Test]
        public void The_game_is_portrait_only_with_no_status_bar()
        {
            Assert.That(PlayerSettings.defaultInterfaceOrientation, Is.EqualTo(UIOrientation.Portrait));
            Assert.That(PlayerSettings.statusBarHidden, Is.True);
            Assert.That(PlayerSettings.muteOtherAudioSources, Is.False);
        }

        [Test]
        public void The_ios_settings_are_the_ones_the_app_store_needs()
        {
            Assert.That(PlayerSettings.GetScriptingBackend(NamedBuildTarget.iOS), Is.EqualTo(ScriptingImplementation.IL2CPP));
            Assert.That(PlayerSettings.GetArchitecture(NamedBuildTarget.iOS), Is.EqualTo(1));
            Assert.That(PlayerSettings.iOS.targetOSVersionString, Is.EqualTo("15.0"));
            Assert.That(PlayerSettings.iOS.requiresFullScreen, Is.True);
            Assert.That(PlayerSettings.iOS.targetDevice, Is.EqualTo(iOSTargetDevice.iPhoneAndiPad));
        }

        [Test]
        public void The_android_settings_are_the_ones_google_play_needs()
        {
            Assert.That(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android), Is.EqualTo(ScriptingImplementation.IL2CPP));
            Assert.That(PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64, Is.EqualTo(AndroidArchitecture.ARM64));
            Assert.That(PlayerSettings.Android.minSdkVersion, Is.EqualTo(AndroidSdkVersions.AndroidApiLevel25));
            Assert.That(PlayerSettings.Android.targetSdkVersion, Is.EqualTo(AndroidSdkVersions.AndroidApiLevelAuto));
            Assert.That(PlayerSettings.Android.forceInternetPermission, Is.True, "the online boards need the network");
        }

        [Test]
        public void The_icon_set_is_drawn_at_every_size_without_alpha_where_apple_forbids_it()
        {
            var master = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIcons.MasterPath);
            Assert.That(master, Is.Not.Null);
            Assert.That(master.width, Is.EqualTo(1024));
            Assert.That(master.height, Is.EqualTo(1024));
            Assert.That(((TextureImporter)AssetImporter.GetAtPath(AppIcons.MasterPath)).DoesSourceTextureHaveAlpha(), Is.False);

            foreach (int size in AppIcons.IosSizes) AssertIcon(AppIcons.IosPath(size), size, false);
            foreach (int size in AppIcons.AndroidSizes)
            {
                AssertIcon(AppIcons.LegacyPath(size), size, false);
                AssertIcon(AppIcons.RoundPath(size), size, true);
            }

            foreach (int size in AppIcons.AdaptiveSizes) AssertIcon(AppIcons.AdaptiveForegroundPath(size), size, false);
            AssertIcon(AppIcons.AdaptiveBackgroundPath, AppIcons.AdaptiveSizes[0], false);

            var icons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            Assert.That(icons.Length, Is.GreaterThan(0));
            Assert.That(icons[0] == master, Is.True);
        }

        private static void AssertIcon(string path, int size, bool alpha)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Assert.That(texture, Is.Not.Null, path);
            Assert.That(texture.width, Is.EqualTo(size), path);
            Assert.That(texture.height, Is.EqualTo(size), path);
            Assert.That(((TextureImporter)AssetImporter.GetAtPath(path)).DoesSourceTextureHaveAlpha(), Is.EqualTo(alpha), path);
        }

        [Test]
        public void The_privacy_manifest_declares_no_tracking_and_only_the_leaderboard_data()
        {
            string path = Path.Combine(Application.dataPath, "Plugins", "iOS", "PrivacyInfo.xcprivacy");
            Assert.That(File.Exists(path), Is.True);

            var document = new XmlDocument { XmlResolver = null };
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null };
            using (var reader = XmlReader.Create(path, settings)) document.Load(reader);

            var keys = document.SelectNodes("/plist/dict/key");
            var values = new Dictionary<string, XmlNode>();
            foreach (XmlNode key in keys) values[key.InnerText] = key.NextSibling;

            Assert.That(values["NSPrivacyTracking"].Name, Is.EqualTo("false"));
            Assert.That(values["NSPrivacyTrackingDomains"].ChildNodes.Count, Is.EqualTo(0));
            // The online leaderboards: scores (gameplay content) and the house name with the random game id (user id),
            // for the app's own functionality, never for tracking (docs/LEADERBOARDS.md).
            var collected = values["NSPrivacyCollectedDataTypes"].SelectNodes("dict");
            var types = new List<string>();
            foreach (XmlNode type in collected)
            {
                var fields = new Dictionary<string, XmlNode>();
                foreach (XmlNode key in type.SelectNodes("key")) fields[key.InnerText] = key.NextSibling;
                types.Add(fields["NSPrivacyCollectedDataType"].InnerText);
                Assert.That(fields["NSPrivacyCollectedDataTypeTracking"].Name, Is.EqualTo("false"));
                Assert.That(fields["NSPrivacyCollectedDataTypePurposes"].InnerText, Is.EqualTo("NSPrivacyCollectedDataTypePurposeAppFunctionality"));
            }

            Assert.That(types, Is.EquivalentTo(new[] { "NSPrivacyCollectedDataTypeGameplayContent", "NSPrivacyCollectedDataTypeUserID" }));

            // Every required-reason API it names comes with a reason.
            var apis = values["NSPrivacyAccessedAPITypes"].SelectNodes("dict");
            Assert.That(apis.Count, Is.GreaterThan(0));
            foreach (XmlNode api in apis)
            {
                Assert.That(api.SelectSingleNode("string").InnerText, Does.StartWith("NSPrivacyAccessedAPICategory"));
                Assert.That(api.SelectSingleNode("array/string").InnerText.Length, Is.EqualTo(6));
            }
        }
    }
}
