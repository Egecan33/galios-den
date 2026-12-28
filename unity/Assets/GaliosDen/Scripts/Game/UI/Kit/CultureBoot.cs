using GaliosDen.Core.Locale;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>Puts <see cref="DenCulture"/> in force before the first scene and before any catalog writes its lines.</summary>
    internal static class CultureBoot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Boot() => DenCulture.Fix();
    }
}
