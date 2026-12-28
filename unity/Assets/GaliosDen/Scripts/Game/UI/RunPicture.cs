using System.Collections.Generic;
using System.Globalization;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>What a run's picture says. Everything on the picture is here, and nothing else goes with it.</summary>
    public struct RunPictureFacts
    {
        public bool Escaped;
        public int Floor;
        public int Gold;
        public int Kills;

        /// <summary>Who felled the heir; null for the den itself.</summary>
        public string Killer;

        /// <summary>The heir's name with the epithet.</summary>
        public string Heir;

        /// <summary>The heir's class.</summary>
        public string Class;

        /// <summary>0 for a guest who is of no generation.</summary>
        public int Generation;

        public string House;
        public int Year;

        /// <summary>The house's crest colour: the light behind the heir.</summary>
        public Color Crest;

        /// <summary>How the heir looks, and what they wore.</summary>
        public HeroSpec Look;
        public IReadOnlyList<GearItem> Loadout;
    }

    /// <summary>
    /// The picture a run is shared with, 1080 by 1350: the heir in 3D as they
    /// stood, how it ended, the numbers, the house and the game's name. Drawn
    /// once, when the player asks for it, by a camera of its own on a card that
    /// stands far under the world, and kept only as long as its sheet is open.
    /// </summary>
    public static class RunPicture
    {
        public const int Width = 1080;
        public const int Height = 1350;

        private const int HeirSize = 1080;
        private const int Quality = 90;
        private static readonly Vector3 Spot = new Vector3(0f, -800f, 0f);

        /// <summary>Draws the picture. The caller destroys the texture.</summary>
        public static Texture2D Draw(UiContext ui, RunPictureFacts facts)
        {
            var photos = Object.FindFirstObjectByType<CodexPhotos>();
            bool own = photos == null;
            if (own) photos = CodexPhotos.Create();
            RenderTexture heir = null;
            var root = new GameObject("RunPicture", typeof(RectTransform));
            RenderTexture target = null;
            var previous = RenderTexture.active;
            try
            {
                heir = photos.Portrait(facts.Look, facts.Loadout, HeirSize);
                var camera = Stand(root);
                Compose(ui, (RectTransform)root.transform, facts, heir);
                foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = CodexPhotos.Layer;
                Canvas.ForceUpdateCanvases();

                target = RenderTexture.GetTemporary(Width, Height, 16, RenderTextureFormat.ARGB32);
                camera.targetTexture = target;
                camera.aspect = Width / (float)Height;
                bool fog = RenderSettings.fog;
                RenderSettings.fog = false;
                camera.Render();
                RenderSettings.fog = fog;
                camera.targetTexture = null;

                var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false) { name = "RunPicture", wrapMode = TextureWrapMode.Clamp };
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                picture.Apply(false);
                return picture;
            }
            finally
            {
                RenderTexture.active = previous;
                if (target != null) RenderTexture.ReleaseTemporary(target);
                if (heir != null) RenderTexture.ReleaseTemporary(heir);
                root.SetActive(false);
                Object.Destroy(root);
                if (own) Object.Destroy(photos.gameObject);
            }
        }

        public static byte[] Encode(Texture2D picture) => picture.EncodeToJPG(Quality);

        /// <summary>A card of 1080 by 1350 units in the world, one hundredth of a metre each, and the camera before it.</summary>
        private static Camera Stand(GameObject root)
        {
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2 | AdditionalCanvasShaderChannels.TexCoord3 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            var rt = (RectTransform)root.transform;
            rt.position = Spot;
            rt.localScale = Vector3.one * 0.01f;
            rt.sizeDelta = new Vector2(Width, Height);
            var camera = new GameObject("RunPictureCamera").AddComponent<Camera>();
            camera.transform.SetParent(rt, false);
            camera.transform.localPosition = new Vector3(0f, 0f, -500f);
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = Height * 0.005f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 10f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Hex(0x0B0711);
            camera.cullingMask = 1 << CodexPhotos.Layer;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            return camera;
        }

        private static void Compose(UiContext ui, RectTransform root, RunPictureFacts facts, Texture heir)
        {
            var chrome = ui.Chrome;
            var type = ui.Type;
            var middle = new Vector2(0.5f, 0.5f);
            var top = new Vector2(0.5f, 1f);
            var bottom = new Vector2(0.5f, 0f);
            var mood = facts.Escaped ? UiColors.Gold : UiColors.Danger;

            // The den's dusk: the house's own colour behind the heir, a warm or a red light under them.
            var dusk = UiKit.Stretch(root, "Dusk").gameObject.AddComponent<Image>();
            dusk.sprite = null;
            dusk.color = Color.white;
            dusk.gameObject.AddComponent<VerticalGradient>().Set(Palette.Hex(0x2A1E3C), Palette.Hex(0x0B0711));
            chrome.Sprite(root, "CrestLight", UiArt.Glow, middle, new Vector2(0, 170), new Vector2(1500, 1300), Color.Lerp(facts.Crest, Color.white, 0.12f).WithAlpha(0.55f));
            chrome.Sprite(root, "MoodLight", UiArt.Glow, middle, new Vector2(0, -230), new Vector2(1300, 560), mood.WithAlpha(0.32f));
            chrome.Sprite(root, "Ground", UiArt.Glow, middle, new Vector2(0, -138), new Vector2(640, 110), new Color(0f, 0f, 0f, 0.5f));

            if (heir != null)
            {
                var photo = UiKit.Rect(root, "Heir", middle, new Vector2(0, 186), new Vector2(HeirSize, HeirSize)).gameObject.AddComponent<RawImage>();
                photo.texture = heir;
                photo.raycastTarget = false;
            }

            // The words stand on their own dark, so no cloak or blade runs through them.
            var shade = UiKit.Rect(root, "Shade", bottom, new Vector2(0, 340), new Vector2(Width, 680)).gameObject.AddComponent<Image>();
            shade.color = Color.white;
            shade.gameObject.AddComponent<VerticalGradient>().Set(new Color(0.043f, 0.027f, 0.067f, 0f), new Color(0.043f, 0.027f, 0.067f, 1f));

            var game = type.Text(root, "Game", "GABALIO'S DEN", TextStyle.Heading, top, new Vector2(0, -92), new Vector2(900, 76));
            type.Gold(game, glow: false);
            game.fontSize = 54;
            game.characterSpacing = 8f;
            chrome.Divider(root, top, new Vector2(0, -144), 560f, 0.6f);

            var banner = Line(type, root, "Banner", facts.Escaped ? "ESCAPED" : "FALLEN", TextStyle.Banner, 470, 130, 108);
            if (facts.Escaped) type.Gold(banner);
            else type.Tinted(banner, UiColors.Danger);
            var name = Line(type, root, "Name", facts.Heir, TextStyle.Subheading, 382, 66, 50);
            name.color = TypeKit.Ivory;
            var who = Line(type, root, "Who", facts.Generation > 0
                ? Core.Locale.Loc.Format("{class}  ·  Generation {generation}", ("class", Core.Locale.Loc.T(facts.Class)), ("generation", Lexicon.Roman(facts.Generation)))
                : facts.Class, TextStyle.Caption, 328, 46, 34);
            who.color = TypeKit.Parchment;
            var story = Line(type, root, "Story", facts.Escaped
                ? $"Climbed out of floor {facts.Floor} with {facts.Gold} gold."
                : $"Fell to {(string.IsNullOrEmpty(facts.Killer) ? "the den" : facts.Killer)} on floor {facts.Floor}.", TextStyle.LoreItalic, 274, 54, 40);
            story.color = TypeKit.Parchment;

            Number(chrome, type, root, -300f, "FLOOR", facts.Floor);
            Number(chrome, type, root, 0f, "GOLD", facts.Gold);
            Number(chrome, type, root, 300f, "KILLS", facts.Kills);

            var house = Line(type, root, "House", Core.Locale.Loc.Format("The House of {house}", ("house", facts.House)) + "  ·  " + Core.Locale.Loc.Format("Year {year}", ("year", facts.Year)), TextStyle.Caption, 74, 46, 34);
            house.color = UiColors.Gold;

            var trim = UiKit.Rect(root, "Trim", middle, Vector2.zero, new Vector2(Width - 44, Height - 44));
            var line = trim.gameObject.AddComponent<Image>();
            line.sprite = UiArt.Trim;
            line.type = Image.Type.Sliced;
            line.color = UiColors.Gold.WithAlpha(0.8f);
            chrome.Corners(trim, 96f, UiColors.Gold);
        }

        private static TextMeshProUGUI Line(TypeKit type, RectTransform root, string name, string text, TextStyle style, float y, float height, float size)
        {
            var line = type.Text(root, name, text, style, new Vector2(0.5f, 0f), new Vector2(0, y), new Vector2(940, height));
            line.textWrappingMode = TextWrappingModes.NoWrap;
            line.enableAutoSizing = true;
            line.fontSizeMin = 26;
            line.fontSizeMax = size;
            return line;
        }

        private static void Number(Chrome chrome, TypeKit type, RectTransform root, float x, string label, int value)
        {
            var bottom = new Vector2(0.5f, 0f);
            var number = type.Text(root, label, value.ToString("N0", CultureInfo.InvariantCulture), TextStyle.Number, bottom, new Vector2(x, 188), new Vector2(290, 72));
            number.textWrappingMode = TextWrappingModes.NoWrap;
            number.enableAutoSizing = true;
            number.fontSizeMin = 40;
            number.fontSizeMax = 68;
            type.Gold(number, glow: false);
            var word = type.Text(root, label + "Word", label, TextStyle.Label, bottom, new Vector2(x, 134), new Vector2(290, 40));
            word.fontSize = 28;
            word.color = TypeKit.Parchment;
            word.characterSpacing = 5f;
            if (x < 299f)
            {
                var rule = chrome.Sprite(root, "Rule", UiArt.Highlight, bottom, new Vector2(x + 150f, 164), new Vector2(110, 3), UiColors.GoldFaint);
                rule.rectTransform.localRotation = Quaternion.Euler(0, 0, 90f);
            }
        }
    }
}
