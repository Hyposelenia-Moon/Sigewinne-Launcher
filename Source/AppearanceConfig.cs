using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace MengxinLauncher
{
    internal static class AppearanceStore
    {
        public const int DefaultOpacity = 35;
        public const int MinOpacity = 0;
        public const int MaxOpacity = 100;

        public static int LoadOpacity(string path)
        {
            try
            {
                if (!File.Exists(path)) return DefaultOpacity;
                foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string line = raw.Trim();
                    if (line.StartsWith("#") || line.StartsWith(";")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    if (!string.Equals(key, "BackgroundOpacity", StringComparison.OrdinalIgnoreCase)) continue;
                    int value;
                    if (int.TryParse(line.Substring(eq + 1).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
                    {
                        return Math.Max(MinOpacity, Math.Min(MaxOpacity, value));
                    }
                }
            }
            catch { }
            return DefaultOpacity;
        }

        public static void SaveOpacity(string path, int value)
        {
            try
            {
                value = Math.Max(MinOpacity, Math.Min(MaxOpacity, value));
                File.WriteAllLines(path, new string[]
                {
                    "[Appearance]",
                    "BackgroundOpacity=" + value.ToString(CultureInfo.InvariantCulture)
                }, new UTF8Encoding(false));
            }
            catch { }
        }
    }
}