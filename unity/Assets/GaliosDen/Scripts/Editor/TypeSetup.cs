using System.IO;
using GaliosDen.Game.UI;
using UnityEditor;
using UnityEngine;

namespace GaliosDen.Editor
{
    /// <summary>
    /// Creates the TypeArt asset (the three OFL families and the two SDF
    /// materials whose keyword variants a WebGL build must keep). Run once from
    /// the menu, or in batch mode with
    /// <c>-executeMethod GaliosDen.Editor.TypeSetup.Run</c>.
    /// </summary>
    public static class TypeSetup
    {
        private const string Fonts = "Assets/GaliosDen/Fonts/";
        private const string Materials = "Assets/GaliosDen/Art/Materials/";
        private const string ArtPath = "Assets/GaliosDen/Resources/TypeArt.asset";
        private const string MobileSdf = "TextMeshPro/Mobile/Distance Field";

        [MenuItem("Galio's Den/Set Up Type")]
        public static void Run()
        {
            AssetDatabase.Refresh();
            var art = AssetDatabase.LoadAssetAtPath<TypeArt>(ArtPath);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<TypeArt>();
                Directory.CreateDirectory(Path.GetDirectoryName(ArtPath));
                AssetDatabase.CreateAsset(art, ArtPath);
            }

            art.display = Font("Cinzel.ttf");
            art.ui = Font("Inter-Regular.ttf");
            art.uiSemiBold = Font("Inter-SemiBold.ttf");
            art.uiBold = Font("Inter-Bold.ttf");
            art.lore = Font("IMFellEnglish.ttf");
            art.loreItalic = Font("IMFellEnglish-Italic.ttf");
            art.outline = SdfMaterial("TextOutline.mat", false);
            art.glow = SdfMaterial("TextGlow.mat", true);
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            Debug.Log("Galio's Den: TypeArt ready at " + ArtPath);
        }

        private static Font Font(string file)
        {
            string path = Fonts + file;
            var importer = AssetImporter.GetAtPath(path) as TrueTypeFontImporter;
            if (importer != null && (!importer.includeFontData || importer.fontTextureCase != FontTextureCase.Dynamic))
            {
                importer.includeFontData = true;
                importer.fontTextureCase = FontTextureCase.Dynamic;
                importer.SaveAndReimport();
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>(path);
            if (font == null) throw new FileNotFoundException("Font missing", path);
            return font;
        }

        private static Material SdfMaterial(string file, bool underlay)
        {
            string path = Materials + file;
            var shader = Shader.Find(MobileSdf);
            if (shader == null) throw new FileNotFoundException("TMP shader missing: import TMP Essential Resources", MobileSdf);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.EnableKeyword("OUTLINE_ON");
            if (underlay) material.EnableKeyword("UNDERLAY_ON");
            else material.DisableKeyword("UNDERLAY_ON");
            material.SetFloat("_OutlineWidth", underlay ? 0.12f : 0.2f);
            material.SetColor("_OutlineColor", new Color(0.05f, 0.03f, 0.07f, 1f));
            if (underlay)
            {
                material.SetColor("_UnderlayColor", new Color(1f, 0.6f, 0.18f, 0.42f));
                material.SetFloat("_UnderlaySoftness", 0.8f);
                material.SetFloat("_UnderlayDilate", 0.45f);
            }

            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
