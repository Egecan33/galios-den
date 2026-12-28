using GaliosDen.Core.Gear;
using GaliosDen.Game.World;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The photographer's third picture beside the stills and the turning model: the shrine's and the packs' ceremony,
    /// a small scene of its own drawn every frame into the live texture while a reveal is open.
    /// </summary>
    public sealed partial class CodexPhotos
    {
        private TreasureStage _ceremony;

        /// <summary>
        /// Sets the ceremony up on the stage: the shrine, or <paramref name="pack"/>. Its picture is <see cref="LiveTexture"/>,
        /// <paramref name="width"/> by <paramref name="height"/>, until <see cref="StopLive()"/>. Null when nothing can be built.
        /// </summary>
        public TreasureStage Ceremony(PackId? pack, int width, int height)
        {
            StopLive();
            if (Cast == null) return null;
            Exclude();
            _ceremony = new TreasureStage(_liveStage, Cast, Treasure, pack) { Added = OnStage };
            OnStage(_ceremony.Root);
            _liveTexture = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32)
            {
                name = "codex-ceremony",
                filterMode = FilterMode.Bilinear,
                antiAliasing = 2,
            };
            _liveTexture.Create();
            DrawCeremony(0f);
            return _ceremony;
        }

        private static Material _ceremonyMaterial;

        /// <summary>Lays the ceremony on the screen with a soft border: the camera comes closer than the shrine is wide.</summary>
        public static Material CeremonyMaterial
        {
            get
            {
                if (_ceremonyMaterial != null) return _ceremonyMaterial;
                _ceremonyMaterial = new Material(LiveMaterial) { hideFlags = HideFlags.HideAndDontSave };
                _ceremonyMaterial.SetFloat("_Fade", 0.16f);
                return _ceremonyMaterial;
            }
        }

        /// <summary>The ceremony on the stage now, if one is.</summary>
        public TreasureStage Playing => _ceremony;

        private static void OnStage(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
        }

        private void DrawCeremony(float seconds)
        {
            _ceremony.Tick(seconds);
            _ceremony.Frame(out var aim, out float half);
            var forward = -CeremonyView.normalized;
            var right = Vector3.Cross(Vector3.up, forward).normalized;
            _camera.transform.position = aim - forward * (half / Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad));
            _camera.transform.rotation = Quaternion.LookRotation(forward, Vector3.Cross(forward, right));
            _key.transform.rotation = _camera.transform.rotation * Quaternion.Euler(30f, 30f, 0f);
            Light(_ceremony.Tint, _ceremony.TintStrength);
            Render(_liveTexture, new Rect(0f, 0f, 1f, 1f), _liveTexture.width / (float)_liveTexture.height);
            Unlight();
        }

        // Nearly straight on, a little from above: the arch stands square around the item.
        private static readonly Vector3 CeremonyView = new Vector3(-0.1f, 0.2f, 1f);

        private void EndCeremony()
        {
            if (_ceremony == null) return;
            _ceremony.Root.gameObject.SetActive(false);
            Destroy(_ceremony.Root.gameObject);
            _ceremony = null;
        }
    }
}
