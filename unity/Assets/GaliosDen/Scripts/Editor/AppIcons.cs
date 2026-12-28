using System;
using System.Globalization;
using System.IO;
using GaliosDen.Game.Art;
using GaliosDen.Game.Fx;
using GaliosDen.Game.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GaliosDen.Editor
{
    /// <summary>
    /// Renders the app icon from the game itself: the den's carved face at
    /// dusk, built by the same code the Hall runs, seen square on. Writes
    /// the 1024 master, every iOS and Android size (legacy, round, and the
    /// adaptive foreground and background) under <see cref="Folder"/>, and
    /// the store's own images under <c>docs/store</c>. Needs a graphics
    /// device (batch mode without -nographics):
    /// <c>-executeMethod GaliosDen.Editor.AppIcons.Render</c>.
    /// While tuning the framing, <c>-iconProof &lt;folder&gt;</c> writes only
    /// the master there, and <c>-iconFov</c>, <c>-iconLift</c>,
    /// <c>-iconSide</c> and <c>-iconBack</c> override the framing below.
    /// </summary>
    public static class AppIcons
    {
        public const string Folder = "Assets/GaliosDen/Art/AppIcon";
        public const string MasterPath = Folder + "/icon-1024.png";
        /// <summary>The icons of the installed web game (manifest.webmanifest); they go out with the page as they are.</summary>
        public const string WebFolder = "Assets/WebGLTemplates/GaliosDen/icons";
        public const string AdaptiveBackgroundPath = Folder + "/android/adaptive-background-432.png";

        public static readonly int[] IosSizes = { 180, 167, 152, 120, 87, 80, 76, 60, 58, 40, 29, 20 };
        public static readonly int[] AndroidSizes = { 192, 144, 96, 72, 48, 36 };
        public static readonly int[] WebSizes = { 512, 192, 180 };
        public static readonly int[] AdaptiveSizes = { 432, 324, 216, 162, 108, 81 };

        /// <summary>The sky behind the den at dusk; also the launch screen and the adaptive icon's back layer.</summary>
        public static readonly Color Backdrop = Palette.Hex(0x1B1426);

        private const string ArtPath = "Assets/GaliosDen/Resources/GameArt.asset";
        private const int Master = 1024;
        private const int Supersample = 2048;
        private const float SampleTime = 3.7f;

        // The framing, relative to the Hall's own "den square on" pose.
        private const float IconFov = 31f;
        private const float IconLift = 0.75f;
        private const float IconSide = -0.7f;
        private const float IconBack = 0f;

        /// <summary>The icon's camera starts drawing this far out, past the camp's tent and fire, which stand between it and the den.</summary>
        private const float CampCut = 5.6f;

        /// <summary>
        /// An adaptive icon is 108 units wide and the launcher only promises
        /// the middle 66 of them, so the same picture is taken from further
        /// back: what fills the square icon fills the promised circle.
        /// </summary>
        private const float AdaptiveWiden = 108f / 66f;

        /// <summary>A web page's maskable icon keeps its middle 80 percent on every launcher.</summary>
        private const float MaskableWiden = 1f / 0.8f;

        public static string WebPath(int size) => $"{WebFolder}/icon-{size}.png";

        public static string WebMaskablePath => WebFolder + "/maskable-512.png";

        public static string IosPath(int size) => $"{Folder}/ios/icon-{size}.png";

        public static string LegacyPath(int size) => $"{Folder}/android/legacy-{size}.png";

        public static string RoundPath(int size) => $"{Folder}/android/round-{size}.png";

        public static string AdaptiveForegroundPath(int size) => $"{Folder}/android/adaptive-foreground-{size}.png";

        /// <summary>Draws only the web page's icons, from the same view.</summary>
        [MenuItem("Galio's Den/Render Web Icons")]
        public static void RenderWeb() => Render(true);

        [MenuItem("Galio's Den/Mobile/Render App Icons")]
        public static void Render() => Render(false);

        private static void Render(bool webOnly)
        {
            // The Hall is lit the way the game lights it; the project's own quality levels are put back afterwards.
            int usualLights = QualitySettings.pixelLightCount;
            var usualShadows = QualitySettings.shadows;
            try
            {
                Draw(webOnly);
            }
            finally
            {
                QualitySettings.pixelLightCount = usualLights;
                QualitySettings.shadows = usualShadows;
            }
        }

        private static void Draw(bool webOnly)
        {
            var art = AssetDatabase.LoadAssetAtPath<GameArt>(ArtPath);
            if (art == null) throw new FileNotFoundException("GameArt asset missing; run Galio's Den/Set Up Project.", ArtPath);

            float fov = ReadFloat("-iconFov", IconFov);
            float lift = ReadFloat("-iconLift", IconLift);
            float side = ReadFloat("-iconSide", IconSide);
            float back = ReadFloat("-iconBack", IconBack);
            string proof = ReadArg("-iconProof");

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            QualitySettings.pixelLightCount = 4;
            QualitySettings.shadows = ShadowQuality.Disable;
            var camera = WorldGallery.CreateCamera();
            WorldGallery.CreateKeyLight();
            var world = new GameObject("World").transform;
            var fxRoot = new GameObject("Fx").transform;
            fxRoot.SetParent(world, false);
            var fx = new FxFactory(art, fxRoot);
            var kit = new ModelKit(art);
            var dungeon = new GameObject("Dungeon").AddComponent<DungeonView>();
            dungeon.transform.SetParent(world, false);
            dungeon.Initialise(kit, fx);
            dungeon.Rooms.Hide();
            dungeon.Hall.Show(true);

            var den = dungeon.Hall.DenPose;
            var forward = (den.Focus - den.Position).normalized;
            var position = den.Position + Vector3.right * side + Vector3.up * lift - forward * back;
            var focus = den.Focus + Vector3.up * lift;
            var square = Shoot(camera, new CameraPose(position, focus, fov), Supersample, Supersample, 0f, CampCut);
            var master = Scaled(square, Master, Master);

            if (!string.IsNullOrEmpty(proof))
            {
                Directory.CreateDirectory(proof);
                string name = string.Format(CultureInfo.InvariantCulture, "icon-fov{0}-lift{1}-side{2}-back{3}.png", fov, lift, side, back);
                Write(Path.Combine(proof, name), master, false);
                float proofFov = 2f * Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * AdaptiveWiden) * Mathf.Rad2Deg;
                Write(Path.Combine(proof, "adaptive.png"), Scaled(Shoot(camera, new CameraPose(position, focus, proofFov), Supersample, Supersample, 0f, CampCut), Master, Master), false);
                var wide = Shoot(camera, dungeon.Hall.HallPose, 2048, 1000, 62f);
                Write(Path.Combine(proof, "feature.png"), Scaled(wide, 1024, 500), false);
                Debug.Log("App icons: proof written to " + proof);
                return;
            }

            Directory.CreateDirectory(WebFolder);
            foreach (int size in WebSizes) Write(WebPath(size), Scaled(master, size, size), false);
            float maskFov = 2f * Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * MaskableWiden) * Mathf.Rad2Deg;
            Write(WebMaskablePath, Scaled(Shoot(camera, new CameraPose(position, focus, maskFov), Supersample, Supersample, 0f, CampCut), 512, 512), false);
            if (webOnly)
            {
                AssetDatabase.Refresh();
                Debug.Log("Web icons: written under " + WebFolder + ".");
                return;
            }

            Directory.CreateDirectory(Folder + "/ios");
            Directory.CreateDirectory(Folder + "/android");
            Write(MasterPath, master, false);
            foreach (int size in IosSizes) Write(IosPath(size), Scaled(master, size, size), false);
            foreach (int size in AndroidSizes) Write(LegacyPath(size), Scaled(master, size, size), false);

            // The adaptive foreground: the same face from further back, so every launcher's mask keeps it whole.
            float wideFov = 2f * Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * AdaptiveWiden) * Mathf.Rad2Deg;
            var foreground = Scaled(Shoot(camera, new CameraPose(position, focus, wideFov), Supersample, Supersample, 0f, CampCut), Master, Master);
            foreach (int size in AdaptiveSizes) Write(AdaptiveForegroundPath(size), Scaled(foreground, size, size), false);
            Write(AdaptiveBackgroundPath, Flat(AdaptiveSizes[0], Backdrop), false);

            // The round icon (Android 7.1) is what a round launcher would cut from the adaptive pair: the middle 72 of 108.
            var middle = Cropped(foreground, 72f / 108f);
            foreach (int size in AndroidSizes) Write(RoundPath(size), Disc(Scaled(middle, size, size)), true);

            // The stores' own uploads: Play's 512 icon and 1024 x 500 feature graphic, and the App Store's 1024 icon.
            string store = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "store"));
            Directory.CreateDirectory(store);
            Write(Path.Combine(store, "app-store-icon-1024.png"), master, false);
            Write(Path.Combine(store, "play-icon-512.png"), Scaled(master, 512, 512), false);
            var feature = Shoot(camera, dungeon.Hall.HallPose, 2048, 1000, 62f);
            Write(Path.Combine(store, "play-feature-graphic-1024x500.png"), Scaled(feature, 1024, 500), false);

            AssetDatabase.Refresh();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder })) ImportAsIcon(AssetDatabase.GUIDToAssetPath(guid));
            AssetDatabase.SaveAssets();
            Debug.Log("App icons: written under " + Folder + " and docs/store.");
        }

        /// <summary>One frame of the Hall from <paramref name="pose"/>, with the fires and banners frozen at a fixed moment.</summary>
        private static Texture2D Shoot(Camera camera, CameraPose pose, int width, int height, float fov = 0f, float near = 0f)
        {
            float usualNear = camera.nearClipPlane;
            if (near > 0f) camera.nearClipPlane = near;
            WorldAtmosphere.Current.Snap();
            foreach (var motion in Object.FindObjectsByType<WorldMotion>(FindObjectsSortMode.InstanceID)) motion.Sample(SampleTime);
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.InstanceID)) ps.Simulate(SampleTime, false, true, true);

            camera.transform.SetPositionAndRotation(pose.Position, pose.Rotation);
            camera.fieldOfView = fov > 0f ? fov : pose.Fov;
            camera.aspect = width / (float)height;
            var msaa = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            camera.targetTexture = msaa;
            camera.Render();
            camera.targetTexture = null;
            camera.nearClipPlane = usualNear;
            var texture = Read(msaa, width, height);
            msaa.Release();
            Object.DestroyImmediate(msaa);
            return texture;
        }

        /// <summary>A render texture's pixels as a texture with mipmaps, so shrinking it later stays smooth.</summary>
        private static Texture2D Read(RenderTexture source, int width, int height)
        {
            var resolved = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(source, resolved);
            var previous = RenderTexture.active;
            RenderTexture.active = resolved;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.filterMode = FilterMode.Trilinear;
            texture.Apply(true);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(resolved);
            return texture;
        }

        private static Texture2D Scaled(Texture2D source, int width, int height)
        {
            var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(source, target);
            var texture = Read(target, width, height);
            RenderTexture.ReleaseTemporary(target);
            return texture;
        }

        /// <summary>The middle <paramref name="share"/> of a square picture.</summary>
        private static Texture2D Cropped(Texture2D source, float share)
        {
            int size = Mathf.RoundToInt(source.width * share);
            int from = (source.width - size) / 2;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            texture.SetPixels(source.GetPixels(from, from, size, size));
            texture.filterMode = FilterMode.Trilinear;
            texture.Apply(true);
            return texture;
        }

        private static Texture2D Flat(int size, Color color)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>Cuts a square picture to a disc with a soft one-pixel edge.</summary>
        private static Texture2D Disc(Texture2D source)
        {
            int size = source.width;
            var pixels = source.GetPixels();
            float radius = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
                    pixels[y * size + x].a = Mathf.Clamp01(radius - distance);
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>Writes a PNG; without <paramref name="alpha"/> it has no alpha channel at all, which the App Store insists on.</summary>
        private static void Write(string path, Texture2D texture, bool alpha)
        {
            var output = new Texture2D(texture.width, texture.height, alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, false);
            output.SetPixels(texture.GetPixels(0));
            output.Apply();
            File.WriteAllBytes(path, output.EncodeToPNG());
            Object.DestroyImmediate(output);
        }

        /// <summary>Icons are kept as drawn: no mipmaps, no compression, no power-of-two resize.</summary>
        private static void ImportAsIcon(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return;
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = importer.DoesSourceTextureHaveAlpha();
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }

        private static float ReadFloat(string name, float fallback)
        {
            string value = ReadArg(name);
            return value != null && float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) ? parsed : fallback;
        }

        private static string ReadArg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name) return args[i + 1];
            }

            return null;
        }
    }
}
