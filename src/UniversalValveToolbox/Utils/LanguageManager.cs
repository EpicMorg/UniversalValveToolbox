using System.Globalization;

namespace UniversalValveToolbox.Utils {
    static class LanguageManager {
        /// <summary>
        /// Sets the UI language (resx translations; the VGUI theme's own strings follow CurrentUICulture too).
        /// Call before the Avalonia application starts; changing it later needs a restart (App.Restart).
        /// </summary>
        public static void UpdateLanguage(string newLanguage) {
            CultureInfo culture;
            try {
                culture = new CultureInfo(string.IsNullOrWhiteSpace(newLanguage) ? "en-US" : newLanguage);
            } catch (CultureNotFoundException) {
                culture = new CultureInfo("en-US");
            }

            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = culture;
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = culture;
        }
    }
}
