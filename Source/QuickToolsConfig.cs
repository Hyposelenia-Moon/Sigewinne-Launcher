using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace MengxinLauncher
{
    /// <summary>快捷操作模式与连点器的持久化配置（保存在程序目录 quick.ini）。</summary>
    internal sealed class QuickToolsConfig
    {
        public const int SlotCount = 3;
        public const int MinSlotFps = 30;
        public const int MinHotkeyFps = 60;
        public const int MaxFps = 1000;

        public bool QuickFpsEnabled;
        public bool SwitchPresetsEnabled = true;
        public bool AdjustEnabled = true;
        public int AdjustStep = 10;
        public int IncreaseKey = 0x26; // Up
        public int DecreaseKey = 0x28; // Down
        public int[] SlotFps = new int[] { 133, 131, 90 };
        public int[] SlotKeys = new int[] { 0x50, 0x4F, 0 }; // P / O / 未绑定

        public bool AutoClickerEnabled;
        public int AutoClickerMode; // 0 = 键盘, 1 = 鼠标左键, 2 = 鼠标右键
        public int TriggerKey = 0x77; // F8
        public int ClickKey = 0x46;   // F
        public int StopKey = 0;       // 0 = 未绑定

        public QuickToolsConfig Clone()
        {
            QuickToolsConfig c = new QuickToolsConfig();
            c.QuickFpsEnabled = QuickFpsEnabled;
            c.SwitchPresetsEnabled = SwitchPresetsEnabled;
            c.AdjustEnabled = AdjustEnabled;
            c.AdjustStep = AdjustStep;
            c.IncreaseKey = IncreaseKey;
            c.DecreaseKey = DecreaseKey;
            c.SlotFps = new int[SlotCount];
            c.SlotKeys = new int[SlotCount];
            for (int i = 0; i < SlotCount; i++)
            {
                c.SlotFps[i] = SlotFps[i];
                c.SlotKeys[i] = SlotKeys[i];
            }
            c.AutoClickerEnabled = AutoClickerEnabled;
            c.AutoClickerMode = AutoClickerMode;
            c.TriggerKey = TriggerKey;
            c.ClickKey = ClickKey;
            c.StopKey = StopKey;
            return c;
        }

        public void Normalize()
        {
            if (!(SwitchPresetsEnabled || AdjustEnabled)) SwitchPresetsEnabled = true;
            AdjustStep = Math.Max(1, Math.Min(100, AdjustStep));
            IncreaseKey = (IncreaseKey > 0 && IncreaseKey <= 255) ? IncreaseKey : 0x26;
            DecreaseKey = (DecreaseKey > 0 && DecreaseKey <= 255) ? DecreaseKey : 0x28;
            if (SlotFps == null || SlotFps.Length < SlotCount) SlotFps = new int[] { 133, 131, 90 };
            if (SlotKeys == null || SlotKeys.Length < SlotCount) SlotKeys = new int[] { 0x50, 0x4F, 0 };
            for (int i = 0; i < SlotCount; i++)
            {
                SlotFps[i] = Math.Max(MinSlotFps, Math.Min(MaxFps, SlotFps[i]));
                SlotKeys[i] = Math.Max(0, Math.Min(255, SlotKeys[i]));
            }
            AutoClickerMode = Math.Max(0, Math.Min(2, AutoClickerMode));
            TriggerKey = (TriggerKey > 0 && TriggerKey <= 255) ? TriggerKey : 0x77;
            ClickKey = (ClickKey > 0 && ClickKey <= 255) ? ClickKey : 0x46;
            StopKey = Math.Max(0, Math.Min(255, StopKey));
            if (AutoClickerMode != 0 && StopKey == 0) AutoClickerMode = 0;
        }

        public static QuickToolsConfig Load(string path)
        {
            QuickToolsConfig cfg = new QuickToolsConfig();
            try
            {
                if (!File.Exists(path)) return cfg;
                Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (string rawLine in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    map[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
                }
                cfg.QuickFpsEnabled = ReadBool(map, "QuickFpsEnabled", cfg.QuickFpsEnabled);
                cfg.SwitchPresetsEnabled = ReadBool(map, "SwitchPresetsEnabled", cfg.SwitchPresetsEnabled);
                cfg.AdjustEnabled = ReadBool(map, "AdjustEnabled", cfg.AdjustEnabled);
                cfg.AdjustStep = ReadInt(map, "AdjustStep", cfg.AdjustStep);
                cfg.IncreaseKey = ReadInt(map, "IncreaseKey", cfg.IncreaseKey);
                cfg.DecreaseKey = ReadInt(map, "DecreaseKey", cfg.DecreaseKey);
                for (int i = 0; i < SlotCount; i++)
                {
                    string idx = (i + 1).ToString(CultureInfo.InvariantCulture);
                    cfg.SlotFps[i] = ReadInt(map, "Slot" + idx + "Fps", cfg.SlotFps[i]);
                    cfg.SlotKeys[i] = ReadInt(map, "Slot" + idx + "Key", cfg.SlotKeys[i]);
                }
                cfg.AutoClickerEnabled = ReadBool(map, "AutoClickerEnabled", cfg.AutoClickerEnabled);
                cfg.AutoClickerMode = ReadInt(map, "AutoClickerMode", cfg.AutoClickerMode);
                cfg.TriggerKey = ReadInt(map, "TriggerKey", cfg.TriggerKey);
                cfg.ClickKey = ReadInt(map, "ClickKey", cfg.ClickKey);
                cfg.StopKey = ReadInt(map, "StopKey", cfg.StopKey);
            }
            catch { }
            cfg.Normalize();
            return cfg;
        }

        private static bool ReadBool(Dictionary<string, string> map, string key, bool fallback)
        {
            string raw;
            if (!map.TryGetValue(key, out raw)) return fallback;
            return raw == "1" || string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
        }

        private static int ReadInt(Dictionary<string, string> map, string key, int fallback)
        {
            string raw;
            if (!map.TryGetValue(key, out raw)) return fallback;
            int value;
            if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out value)) return value;
            return fallback;
        }

        public static void Save(string path, QuickToolsConfig cfg)
        {
            try
            {
                if (cfg == null) return;
                cfg.Normalize();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# 梦心启动器 · 快捷操作与连点器设置");
                sb.AppendLine("QuickFpsEnabled=" + (cfg.QuickFpsEnabled ? "1" : "0"));
                sb.AppendLine("SwitchPresetsEnabled=" + (cfg.SwitchPresetsEnabled ? "1" : "0"));
                sb.AppendLine("AdjustEnabled=" + (cfg.AdjustEnabled ? "1" : "0"));
                sb.AppendLine("AdjustStep=" + cfg.AdjustStep.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("IncreaseKey=" + cfg.IncreaseKey.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("DecreaseKey=" + cfg.DecreaseKey.ToString(CultureInfo.InvariantCulture));
                for (int i = 0; i < SlotCount; i++)
                {
                    string n = (i + 1).ToString(CultureInfo.InvariantCulture);
                    sb.AppendLine("Slot" + n + "Fps=" + cfg.SlotFps[i].ToString(CultureInfo.InvariantCulture));
                    sb.AppendLine("Slot" + n + "Key=" + cfg.SlotKeys[i].ToString(CultureInfo.InvariantCulture));
                }
                sb.AppendLine("AutoClickerEnabled=" + (cfg.AutoClickerEnabled ? "1" : "0"));
                sb.AppendLine("AutoClickerMode=" + cfg.AutoClickerMode.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("TriggerKey=" + cfg.TriggerKey.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("ClickKey=" + cfg.ClickKey.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("StopKey=" + cfg.StopKey.ToString(CultureInfo.InvariantCulture));

                string temp = path + ".tmp";
                File.WriteAllText(temp, sb.ToString(), new UTF8Encoding(false));
                try { File.Replace(temp, path, null); }
                catch
                {
                    File.Copy(temp, path, true);
                    try { File.Delete(temp); } catch { }
                }
            }
            catch { }
        }
    }

    internal static class KeyText
    {
        public static string Describe(int vk)
        {
            if (vk <= 0) return "未绑定";
            if (vk >= 0x70 && vk <= 0x87) return "F" + (vk - 0x6F).ToString(CultureInfo.InvariantCulture);
            if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
            if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
            if (vk >= 0x60 && vk <= 0x69) return "Num" + (vk - 0x60).ToString(CultureInfo.InvariantCulture);
            switch (vk)
            {
                case 0x05: return "鼠标侧键1";
                case 0x06: return "鼠标侧键2";
                case 0x08: return "Backspace";
                case 0x09: return "Tab";
                case 0x0D: return "Enter";
                case 0x10: return "Shift";
                case 0x11: return "Ctrl";
                case 0x12: return "Alt";
                case 0x13: return "Pause";
                case 0x14: return "Caps";
                case 0x1B: return "Esc";
                case 0x20: return "Space";
                case 0x21: return "PageUp";
                case 0x22: return "PageDown";
                case 0x23: return "End";
                case 0x24: return "Home";
                case 0x25: return "←";
                case 0x26: return "↑";
                case 0x27: return "→";
                case 0x28: return "↓";
                case 0x2C: return "Print";
                case 0x2D: return "Insert";
                case 0x2E: return "Delete";
                case 0x5B: return "LWin";
                case 0x5C: return "RWin";
                case 0x5D: return "Menu";
                case 0x90: return "NumLock";
                case 0x91: return "ScrollLock";
                case 0xA0: return "LShift";
                case 0xA1: return "RShift";
                case 0xA2: return "LCtrl";
                case 0xA3: return "RCtrl";
                case 0xA4: return "LAlt";
                case 0xA5: return "RAlt";
                case 0x6A: return "Num*";
                case 0x6B: return "Num+";
                case 0x6D: return "Num-";
                case 0x6E: return "Num.";
                case 0x6F: return "Num/";
                case 0xBA: return ";";
                case 0xBB: return "=";
                case 0xBC: return ",";
                case 0xBD: return "-";
                case 0xBE: return ".";
                case 0xBF: return "/";
                case 0xC0: return "`";
                case 0xDB: return "[";
                case 0xDC: return "\\";
                case 0xDD: return "]";
                case 0xDE: return "'";
            }
            return "VK" + vk.ToString("X2", CultureInfo.InvariantCulture);
        }

        public static bool IsModifierOnly(int vk)
        {
            return vk == 0x10 || vk == 0x11 || vk == 0x12 || (vk >= 0xA0 && vk <= 0xA5) || vk == 0x5B || vk == 0x5C;
        }
    }
}