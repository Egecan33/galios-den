using System.IO;
using GaliosDen.Game.Art;
using GaliosDen.Game.Flow;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace GaliosDen.Editor
{
    /// <summary>
    /// Creates every asset the game needs from code: materials, the GameArt
    /// asset, the one scene, and player and graphics settings for WebGL.
    /// Safe to run again; it updates what exists. Batch mode:
    /// <c>-executeMethod GaliosDen.Editor.ProjectSetup.Run</c>.
    /// </summary>
    public static class ProjectSetup
    {
        private const string Root = "Assets/GaliosDen";
        private const string MaterialFolder = Root + "/Art/Materials";
        private const string ArtPath = Root + "/Resources/GameArt.asset";
        public const string ScenePath = Root + "/Scenes/Main.unity";
        private const string TmpSettings = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string TmpPackage = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
        private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        [MenuItem("Galio's Den/Set Up Project")]
        public static void Run()
        {
            if (!ImportTextMeshPro()) return;

            Directory.CreateDirectory(MaterialFolder);
            Directory.CreateDirectory(Root + "/Resources");
            Directory.CreateDirectory(Root + "/Scenes");

            var art = AssetDatabase.LoadAssetAtPath<GameArt>(ArtPath);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<GameArt>();
                AssetDatabase.CreateAsset(art, ArtPath);
            }

            art.toon = MaterialAsset("Toon", "GaliosDen/Toon", m => m.SetFloat("_UseVertexColor", 0));
            art.toonBaked = MaterialAsset("ToonBaked", "GaliosDen/Toon", m => m.SetFloat("_UseVertexColor", 1));
            art.unlit = MaterialAsset("Unlit", "GaliosDen/Unlit", null);
            art.glowAdditive = MaterialAsset("GlowAdditive", "GaliosDen/SoftGlow", m =>
            {
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.One);
                m.SetFloat("_Falloff", 1f);
            });
            art.glowAlpha = MaterialAsset("GlowAlpha", "GaliosDen/SoftGlow", m =>
            {
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            });
            art.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            art.fontOutline = FontOutline(art.font);
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();

            CreateScene(art);
            ConfigurePlayer();
            ConfigureGraphics();
            AssetDatabase.SaveAssets();
            Debug.Log("Galio's Den: project set up.");
        }

        private static bool ImportTextMeshPro()
        {
            if (File.Exists(TmpSettings)) return true;
            Debug.Log("Galio's Den: importing TMP Essential Resources.");
            AssetDatabase.ImportPackage(TmpPackage, false);
            AssetDatabase.Refresh();
            if (File.Exists(TmpSettings)) return true;
            Debug.LogWarning("Galio's Den: TMP Essential Resources are importing; run Set Up Project again once it finishes.");
            return false;
        }

        private static Material MaterialAsset(string name, string shaderName, System.Action<Material> configure)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new FileNotFoundException("Shader not found: " + shaderName);

            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.enableInstancing = true;
            configure?.Invoke(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material FontOutline(TMP_FontAsset font)
        {
            string path = MaterialFolder + "/FontOutline.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(font.material) { name = "FontOutline" };
                AssetDatabase.CreateAsset(material, path);
            }

            material.CopyPropertiesFromMaterial(font.material);
            material.EnableKeyword("OUTLINE_ON");
            material.SetFloat("_OutlineWidth", 0.2f);
            material.SetColor("_OutlineColor", new Color32(20, 12, 30, 255));
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void CreateScene(GameArt art)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var game = new GameObject("Game");
            var bootstrap = game.AddComponent<GameBootstrap>();
            var serialized = new SerializedObject(bootstrap);
            serialized.FindProperty("art").objectReferenceValue = art;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // Fog is driven at runtime; saving it on here keeps the linear fog shader variants in builds.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Palette.Fog;
            RenderSettings.fogStartDistance = 9f;
            RenderSettings.fogEndDistance = 34f;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.25f, 0.22f, 0.32f);
            var lighting = new LightingSettings { bakedGI = false, realtimeGI = false };
            Lightmapping.lightingSettings = lighting;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// <summary>
        /// The name under the icon, in the Mac's menu bar and on its window. No save depends on it: the web keeps the
        /// save under the page's address, the phones and the Mac app under the identifier.
        /// </summary>
        public const string ProductName = "Gabalio's Den";

        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Egecan Aktan";
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = MobileBuild.Version;
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.runInBackground = false;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.WebGL.template = "PROJECT:GaliosDen";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;
        }

        private static void ConfigureGraphics()
        {
            var graphics = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
            var so = new SerializedObject(graphics);
            SetInt(so, "m_FogStripping", 1); // custom
            SetBool(so, "m_FogKeepLinear", true);
            SetInt(so, "m_InstancingStripping", 2); // keep all
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(SerializedObject so, string name, int value)
        {
            var property = so.FindProperty(name);
            if (property != null) property.intValue = value;
        }

        private static void SetBool(SerializedObject so, string name, bool value)
        {
            var property = so.FindProperty(name);
            if (property != null) property.boolValue = value;
        }
    }
}
