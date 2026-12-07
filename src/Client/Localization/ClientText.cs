using System.Globalization;

namespace Client.Localization
{
    internal static class ClientText
    {
        public static string Language { get; private set; } = "en";

        public static bool IsRussian =>
            Language == "ru";

        public static void Initialize(string? language)
        {
            Language = language == "ru"
                ? "ru"
                : "en";

            CultureInfo culture =
                CultureInfo.GetCultureInfo(
                    IsRussian ? "ru-RU" : "en-US");

            CultureInfo.DefaultThreadCurrentUICulture =
                culture;

            CultureInfo.CurrentUICulture =
                culture;
        }

        public static string Get(
            string english,
            string russian)
        {
            return IsRussian &&
                   !string.IsNullOrWhiteSpace(russian)
                ? russian
                : english;
        }
    }
}
