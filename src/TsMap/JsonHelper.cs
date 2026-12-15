using System;
using System.IO;
using System.Text.Json;

namespace TsMap
{
    public class JsonHelper
    {
        private static readonly string _settingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ts-map");
        public static void SaveSettings(Settings settings)
        {
            Directory.CreateDirectory(_settingsPath);
            File.WriteAllText(Path.Combine(_settingsPath, "Settings.json"), JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true, IncludeFields = true }));
        }

        public static Settings LoadSettings()
        {
            if (!File.Exists(Path.Combine(_settingsPath, "Settings.json"))) return new Settings();
            return JsonSerializer.Deserialize<Settings>(File.ReadAllText(Path.Combine(_settingsPath, "Settings.json")), new JsonSerializerOptions { IncludeFields = true });
        }
    }
}
