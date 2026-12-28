using GaliosDen.Game.Platform;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// The one real shadow of the game, on High only: the key light looks at a
    /// few metres around the fight and the toon shader asks its picture what
    /// stands in the light. Unity's own shadows would draw the whole
    /// place into a depth picture of the screen first; this draws the fighters
    /// and what stands about their feet once, into one small map. In a
    /// corridor the walls and the vault cast nothing: the key is the picture's
    /// light, not a lamp in the room, and a roof would put everything in the dark.
    /// </summary>
    public sealed class KeyShadow : MonoBehaviour
    {
        /// <summary>The map's side in texels, and the metres it covers from its middle.</summary>
        public const int Size = 1024;
        public const float Reach = 7f;

        /// <summary>How far in front of the camera the middle of the map lies.</summary>
        private const float Ahead = 6f;
        private const float Back = 18f;

        /// <summary>The blur of a shadow's edge, in texels between the 4 x 4 looks.</summary>
        private const float Softness = 1.7f;
        private const float Darkness = 0.86f;

        /// <summary>Set to the Hall's open air: there everything casts. In a corridor only what is lower and nearer than this does (half width, height).</summary>
        private static readonly Vector4 CorridorCasters = new Vector4(2.45f, 1.9f, 0.05f, 0f);
        private static readonly Vector4 OpenCasters = new Vector4(1000f, 1000f, 0.05f, 0f);

        private const string Keyword = "GD_HIGH";
        private static readonly int MapId = Shader.PropertyToID("_GD_KeyMap");
        private static readonly int MatrixId = Shader.PropertyToID("_GD_KeyMatrix");
        private static readonly int ShapeId = Shader.PropertyToID("_GD_KeyShape");
        private static readonly int CastersId = Shader.PropertyToID("_GD_Casters");

        private Camera _main;
        private Camera _light;
        private RenderTexture _map;
        private Shader _caster;

        /// <summary>False where the device has no shadow maps or the shader is missing; nothing is drawn then.</summary>
        public bool Ready => _map != null && _caster != null;

        /// <summary>True while shadows are really being drawn, for the info line and tests.</summary>
        public static bool Drawing { get; private set; }

        private void OnEnable()
        {
            _main = GetComponent<Camera>();
            if (_caster == null) _caster = Resources.Load<Shader>("GaliosDenCaster");
            if (_main == null || _caster == null || !_caster.isSupported || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.Shadowmap)) return;
            _map = new RenderTexture(Size, Size, 16, RenderTextureFormat.Shadowmap)
            {
                name = "KeyShadow",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            if (!_map.Create())
            {
                Release();
                return;
            }

            if (_light == null)
            {
                var go = new GameObject("KeyShadowEye") { hideFlags = HideFlags.HideAndDontSave };
                _light = go.AddComponent<Camera>();
                _light.enabled = false;
                _light.orthographic = true;
                _light.orthographicSize = Reach;
                _light.aspect = 1f;
                _light.nearClipPlane = 0.5f;
                _light.farClipPlane = Back + 14f;
                _light.clearFlags = CameraClearFlags.SolidColor;
                _light.allowHDR = false;
                _light.allowMSAA = false;
                _light.useOcclusionCulling = false;
                _light.depthTextureMode = DepthTextureMode.None;
            }

            _light.targetTexture = _map;
            Shader.SetGlobalTexture(MapId, _map);
        }

        private void OnDisable()
        {
            Drawing = false;
            Shader.DisableKeyword(Keyword);
            Release();
        }

        private void OnDestroy()
        {
            if (_light != null) DestroyImmediate(_light.gameObject);
        }

        private void Release()
        {
            if (_light != null) _light.targetTexture = null;
            if (_map == null) return;
            _map.Release();
            DestroyImmediate(_map);
            _map = null;
        }

        private void OnPreCull()
        {
            if (!Ready || _light == null) return;
            var air = WorldAtmosphere.Current;
            var turn = air.Shown.KeyRotation;
            if (turn.x == 0f && turn.y == 0f && turn.z == 0f && turn.w == 0f) return;

            // The middle lies on the floor ahead of the camera and moves in whole texels, so edges do not crawl while the hero walks.
            var ahead = _main.transform.forward;
            ahead.y = 0f;
            var middle = _main.transform.position + ahead.normalized * Ahead;
            middle.y = 0.8f;
            float texel = Reach * 2f / Size;
            var local = Quaternion.Inverse(turn) * middle;
            local.x = Mathf.Round(local.x / texel) * texel;
            local.y = Mathf.Round(local.y / texel) * texel;
            middle = turn * local;

            _light.transform.SetPositionAndRotation(middle - turn * Vector3.forward * Back, turn);
            _light.cullingMask = _main.cullingMask;
            Shader.SetGlobalVector(CastersId, air.OpenAir ? OpenCasters : CorridorCasters);
            // The map is drawn with the plain variant: nothing samples it while it is being written.
            Shader.DisableKeyword(Keyword);
            _light.RenderWithShader(_caster, "RenderType");

            Shader.SetGlobalMatrix(MatrixId, ToMap(_light));
            Shader.SetGlobalVector(ShapeId, new Vector4(1f / Size, Softness, Darkness, 0.028f));
            Shader.EnableKeyword(Keyword);
            Drawing = true;
        }

        /// <summary>From the world to the map: x and y 0..1 across it, z the depth as the device stores it.</summary>
        private static Matrix4x4 ToMap(Camera camera)
        {
            var projection = camera.projectionMatrix;
            if (SystemInfo.usesReversedZBuffer)
            {
                projection.m20 = -projection.m20;
                projection.m21 = -projection.m21;
                projection.m22 = -projection.m22;
                projection.m23 = -projection.m23;
            }

            var half = Matrix4x4.identity;
            half.m00 = half.m11 = half.m22 = 0.5f;
            half.m03 = half.m13 = half.m23 = 0.5f;
            return half * projection * camera.worldToCameraMatrix;
        }
    }
}
