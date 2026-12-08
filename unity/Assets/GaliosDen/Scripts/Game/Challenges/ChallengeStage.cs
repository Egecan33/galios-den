using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Gestures;
using GaliosDen.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// The canvas the challenge views draw on: a portrait stage of 1080 x 1920
    /// centred in the window, over the 3D scene. It is split into layers, each
    /// a nested canvas, so a ring closing every frame never rebuilds the
    /// static tracks under it or the popups over it:
    /// <list type="bullet">
    /// <item><see cref="Back"/>: lanes, tracks, guides that change rarely;</item>
    /// <item><see cref="Cues"/>: rings, markers, bombs, moving every frame;</item>
    /// <item><see cref="Touch"/>: the finger's ripples and trails;</item>
    /// <item><see cref="Popups"/>: the verb pill and judgement words;</item>
    /// <item><see cref="Screen"/>: full-window overlays (edge flash, haze), not swayed.</item>
    /// </list>
    /// </summary>
    public sealed class ChallengeStage : MonoBehaviour
    {
        public Canvas Canvas { get; private set; }

        public RectTransform Root { get; private set; }

        /// <summary>The 1080 x 1920 stage; its centre is action space (0, 0).</summary>
        public RectTransform Stage { get; private set; }

        public RectTransform Back { get; private set; }

        public RectTransform Cues { get; private set; }

        public RectTransform Touch { get; private set; }

        public RectTransform Popups { get; private set; }

        public RectTransform Screen { get; private set; }

        public UiKit Ui { get; private set; }

        /// <summary>The camera of the 3D scene, for world anchors.</summary>
        public Camera WorldCamera { get; set; }

        /// <summary>Null for an overlay canvas; the render camera when the gallery draws the stage into a texture.</summary>
        public Camera CanvasCamera { get; private set; }

        public static ChallengeStage Create(UiKit ui, Camera worldCamera, Transform parent = null, int sortingOrder = 20)
        {
            var go = new GameObject("Challenge Stage", typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            var stage = go.AddComponent<ChallengeStage>();
            stage.Ui = ui;
            stage.WorldCamera = worldCamera;

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            canvas.pixelPerfect = false;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            go.AddComponent<ScalerFit>().Bind(scaler);
            stage.Canvas = canvas;
            stage.Root = (RectTransform)go.transform;

            stage.Stage = UiKit.Rect(go.transform, "Stage", new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(ActionSpace.HalfWidth * 2f, ActionSpace.HalfHeight * 2f));
            stage.Back = Layer(stage.Stage, "Back");
            stage.Cues = Layer(stage.Stage, "Cues");
            stage.Touch = Layer(stage.Stage, "Touch");
            stage.Popups = Layer(stage.Stage, "Popups");
            stage.Screen = Layer(go.transform, "Screen");
            return stage;
        }

        /// <summary>A centred child of the stage (anchored at its middle), for views to hang their parts on.</summary>
        public static RectTransform Group(Transform parent, string name)
        {
            var rt = UiKit.Rect(parent, name, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return rt;
        }

        private static RectTransform Layer(Transform parent, string name)
        {
            var rt = UiKit.Stretch(parent, name);
            var canvas = rt.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = false;
            return rt;
        }

        /// <summary>Draws into <paramref name="camera"/>'s target instead of over the screen (the gallery).</summary>
        public void UseCamera(Camera camera)
        {
            CanvasCamera = camera;
            Canvas.renderMode = camera != null ? RenderMode.ScreenSpaceCamera : RenderMode.ScreenSpaceOverlay;
            Canvas.worldCamera = camera;
            Canvas.planeDistance = camera != null ? Mathf.Max(camera.nearClipPlane * 2f, 0.3f) : 100f;
        }

        public static Vector2 ToStage(ActionPoint point) => ActionSpace.ToStage(point);

        public static Vector2 ToStage(double x, double y) => ActionSpace.ToStage(x, y);

        /// <summary>A world point on the stage; false when it is behind the camera.</summary>
        public bool WorldToStage(Vector3 world, out Vector2 stagePosition)
        {
            stagePosition = Vector2.zero;
            if (WorldCamera == null) return false;
            var screen = WorldCamera.WorldToScreenPoint(world);
            if (screen.z <= 0f) return false;
            // The world camera may render into a texture of another size (the gallery); map through its pixel rect.
            if (CanvasCamera != null && WorldCamera.targetTexture != null)
            {
                var rect = WorldCamera.pixelRect;
                screen.x = screen.x / rect.width * CanvasCamera.pixelWidth;
                screen.y = screen.y / rect.height * CanvasCamera.pixelHeight;
            }

            return RectTransformUtility.ScreenPointToLocalPointInRectangle(Stage, screen, CanvasCamera, out stagePosition);
        }

        /// <summary>The stage's visible half-height: taller than 960 on tall phones, so views can reach the real edges.</summary>
        public float VisibleHalfHeight => Mathf.Max(ActionSpace.HalfHeight, Root.rect.height * 0.5f);
    }
}
