using UnityEngine;

namespace GaliosDen.Game.Characters
{
    // Temporary stand-ins while the remaining biomes are written.
    public sealed partial class EnemyModels
    {
        private CharacterRig AbyssEye(Transform parent) => Gravedigger(parent);
        private CharacterRig RustSentinel(Transform parent) => Gravedigger(parent);
        private CharacterRig DenLeech(Transform parent) => Gravedigger(parent);
        private CharacterRig FirstKeeper(Transform parent) => Gravedigger(parent);
    }
}
