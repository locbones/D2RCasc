using System.Text.Json;

namespace CascManager
{
    public static class AppSettings
    {
        private static string SettingsPath =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "D2RCasc",
                "settings.json");

        public static bool AutoLoadLastPath { get; set; } = true;
        public static bool ResumeFromLastPath { get; set; }
        public static bool DarkMode { get; set; }
        public static string LastCascPath { get; set; } = "";
        /// <summary>Storage path that the resume state (expanded/selected) applies to.</summary>
        public static string ResumeStateForPath { get; set; } = "";
        public static string LastSelectedPath { get; set; } = "";
        public static List<string> ExpandedFolderPaths { get; set; } = new();

        public static void Load()
        {
            try
            {
                string path = SettingsPath;
                if (!File.Exists(path)) return;
                string json = File.ReadAllText(path);
                var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (root.TryGetProperty(nameof(AutoLoadLastPath), out var a)) AutoLoadLastPath = a.GetBoolean();
                if (root.TryGetProperty(nameof(ResumeFromLastPath), out var r)) ResumeFromLastPath = r.GetBoolean();
                if (root.TryGetProperty(nameof(DarkMode), out var d)) DarkMode = d.GetBoolean();
                if (root.TryGetProperty(nameof(LastCascPath), out var p)) LastCascPath = p.GetString() ?? "";
                if (root.TryGetProperty(nameof(ResumeStateForPath), out var rp)) ResumeStateForPath = rp.GetString() ?? "";
                if (root.TryGetProperty(nameof(LastSelectedPath), out var lp)) LastSelectedPath = lp.GetString() ?? "";
                ExpandedFolderPaths.Clear();
                if (root.TryGetProperty(nameof(ExpandedFolderPaths), out var arr) && arr.ValueKind == JsonValueKind.Array)
                    foreach (var el in arr.EnumerateArray())
                        ExpandedFolderPaths.Add(el.GetString() ?? "");
            }
            catch { /* ignore */ }
        }

        public static void Save()
        {
            try
            {
                string path = SettingsPath;
                string? dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var obj = new Dictionary<string, object>
                {
                    [nameof(AutoLoadLastPath)] = AutoLoadLastPath,
                    [nameof(ResumeFromLastPath)] = ResumeFromLastPath,
                    [nameof(DarkMode)] = DarkMode,
                    [nameof(LastCascPath)] = LastCascPath,
                    [nameof(ResumeStateForPath)] = ResumeStateForPath,
                    [nameof(LastSelectedPath)] = LastSelectedPath,
                    [nameof(ExpandedFolderPaths)] = ExpandedFolderPaths
                };
                string json = JsonSerializer.Serialize(obj, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(path, json);
            }
            catch { /* ignore */ }
        }
    }
}
