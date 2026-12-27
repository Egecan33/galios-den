using System.Globalization;

namespace GaliosDen.Core.Locale
{
    /// <summary>
    /// The culture the whole game runs in. Text, saves and ids are written in
    /// English form and Loc turns the sentences into the player's language, so
    /// the phone's own culture must never reach them: a Turkish phone writes
    /// 1.5 as "1,5" and a Swedish one a minus sign no parser reads.
    /// </summary>
    public static class DenCulture
    {
        /// <summary>Called once, before anything of the game runs.</summary>
        public static void Fix()
        {
            var culture = CultureInfo.InvariantCulture;
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }
    }
}
