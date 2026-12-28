using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>Marks a point light as one of the world's lamps, so <see cref="WorldLamps"/> can hand it to the toon shader.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Light))]
    public sealed class WorldLamp : MonoBehaviour
    {
        private Light _light;

        public Light Light => _light != null ? _light : _light = GetComponent<Light>();

        /// <summary>True while the lamp gives any light at all.</summary>
        public bool Burning => Light != null && _light.enabled && _light.intensity > 0.003f && _light.range > 0.05f;

        private void OnEnable() => WorldLamps.Add(this);

        private void OnDisable() => WorldLamps.Remove(this);
    }
}
