using System;
using System.Globalization;
using System.IO;

namespace Sahran
{
    internal enum AppLang
    {
        En = 0,
        Ar = 1
    }

    /// <summary>Tiny settings file (%APPDATA%\Sahran\settings.ini).</summary>
    internal static class AppSettings
    {
        private static readonly string Folder =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Sahran");

        private static string SettingsPath => Path.Combine(Folder, "settings.ini");

        public static AppLang LoadLanguage()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    foreach (var line in File.ReadAllLines(SettingsPath))
                    {
                        var parts = line.Split(new[] { '=' }, 2);
                        if (parts.Length == 2 && parts[0].Trim().Equals("lang", StringComparison.OrdinalIgnoreCase))
                        {
                            return parts[1].Trim().Equals("ar", StringComparison.OrdinalIgnoreCase)
                                ? AppLang.Ar
                                : AppLang.En;
                        }
                    }
                }
            }
            catch
            {
                // Ignore a broken or unreadable settings file.
            }

            // First run: follow the Windows display language.
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar" ? AppLang.Ar : AppLang.En;
        }

        public static void SaveLanguage(AppLang language)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(
                    SettingsPath,
                    "lang=" + (language == AppLang.Ar ? "ar" : "en") + Environment.NewLine);
            }
            catch
            {
                // Not critical: the language still applies for this session.
            }
        }
    }
}
