using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace MengxinLauncher
{
    internal sealed class FunctionDef
    {
        public int Index;
        public string Key;
        public string Label;
        public string Kind; // bool, int, key
        public string DefaultValue;
        public int Min;
        public int Max;
        public string Unit;
        public string Tip;
    }

    internal static class FeatureCatalog
    {
        public static FunctionDef[] Create()
        {
            return new FunctionDef[]
            {
                Bool(1, "FpsUnlock", "解锁帧率限制", "1", "解除游戏默认的帧率限制，按“目标帧率”输出画面。"),
                Int(2, "TargetFps", "目标帧率", "131", 30, 1000, "FPS", "解锁后的帧率上限，截图默认为 131。实际帧率仍受显卡和场景负载影响。"),
                Bool(3, "PreventDetectionPopup", "解帧防弹窗", "1", "配合解锁帧率使用，抑制高帧率触发的异常提示弹窗。"),
                Bool(4, "VSync", "禁用垂直同步", "1", "关闭垂直同步，避免帧率被刷新率锁死并降低输入延迟。"),
                Bool(5, "FovUnlock", "启用广角修改", "1", "启用自定义视野（FOV）。广角较大时，边缘画面可能出现拉伸。"),
                Int(6, "FovValue", "自定义广角数值", "60", 30, 120, "度", "设置广角大小，范围 30–120，截图默认为 60。"),
                Bool(7, "DisableCameraMove", "禁用元素爆发动画", "1", "关闭元素爆发动画期间的强制镜头移动。"),
                Bool(8, "DisableFog", "禁用雾气效果", "0", "关闭场景雾气渲染，让远景更通透；部分场景的氛围会随之改变。"),
                Bool(9, "EnablePaimonFollow", "启用派蒙跟随", "0", "让派蒙在开放世界中跟随角色，属于实验性功能，配置不当可能影响性能。"),
                Bool(10, "EnableAntiCensor", "反和谐", "1", "启用核心内置的视觉表现修正选项。"),
                Bool(11, "DisableCharFade", "反角色虚化", "1", "角色贴近镜头时不再自动虚化或半透明。"),
                Bool(12, "RedirectCraft", "启用合成台重定向", "1", "允许通过合成台热键直接进入合成入口。"),
                Bool(13, "RemoveTeamAnim", "移除队伍打开加载条", "1", "打开队伍界面时跳过加载条动画。"),
                Key(14, "CraftKey", "合成台热键", "123", "按下该热键可直接打开合成台，默认为 F12。"),
                Bool(15, "FovLimitCheck", "广角特殊视角修复", "1", "修正修改广角后，瞄准、剧情等特殊视角出现的异常。"),
                Bool(16, "HideUID", "隐藏右下角UID", "1", "隐藏主界面右下角的 UID 显示。"),
                Bool(17, "HideProfileUID", "隐藏ESC资料页UID", "1", "隐藏 ESC 个人资料页中的 UID 显示。"),
                Bool(18, "ClockSpeedup", "快速调整时间", "0", "加快游戏内调整时间的速度，属于实验性功能。"),
                Bool(19, "DisableUnderwaterMask", "禁用下水遮罩", "1", "角色入水后不再显示水下遮罩效果。"),
                Bool(20, "DisableCameraSmooth", "禁用视角输入平滑", "0", "关闭鼠标视角输入的平滑处理，转视角更跟手；仅键鼠操作生效。"),
                Bool(21, "HideGrass", "隐藏草地（远距离传送后生效）", "0", "隐藏场景中的草地，减少植被渲染；远距离传送后生效。"),
                Bool(22, "HideGrassIndiscriminate", "无差别隐藏草（远距离传送后生效）", "0", "无差别隐藏场景中的草类植被；远距离传送后生效，部分场景会显得空旷。"),
                Bool(23, "EnableCameraDistance", "启用镜头距离上限修改", "0", "解除第三人称镜头默认约 6 米的最大距离限制；镜头可拉得更远，过大可能出现穿模。"),
                Int(24, "CameraMaxDistance", "镜头上限距离(默认6.0)", "12", 6, 100, "", "镜头最远距离上限，范围 6–100；仅在启用镜头距离上限修改后生效。"),
                Bool(25, "DisableCameraCollision", "禁用镜头碰撞处理", "0", "关闭第三人称镜头的碰撞回缩处理，镜头靠近墙体或障碍物时不再被自动拉回；可能出现镜头穿墙或穿模。")
            };
        }

        private static FunctionDef Bool(int index, string key, string label, string def, string tip)
        {
            FunctionDef d = new FunctionDef();
            d.Index = index; d.Key = key; d.Label = label; d.Kind = "bool"; d.DefaultValue = def; d.Tip = tip;
            return d;
        }

        private static FunctionDef Int(int index, string key, string label, string def, int min, int max, string unit, string tip)
        {
            FunctionDef d = new FunctionDef();
            d.Index = index; d.Key = key; d.Label = label; d.Kind = "int"; d.DefaultValue = def; d.Min = min; d.Max = max; d.Unit = unit; d.Tip = tip;
            return d;
        }

        private static FunctionDef Key(int index, string key, string label, string def, string tip)
        {
            FunctionDef d = new FunctionDef();
            d.Index = index; d.Key = key; d.Label = label; d.Kind = "key"; d.DefaultValue = def; d.Min = 112; d.Max = 123; d.Tip = tip;
            return d;
        }
    }

    internal sealed class ConfigStore
    {
        private readonly List<FunctionDef> _defs;
        private readonly Dictionary<string, string> _values;
        private readonly Dictionary<string, FunctionDef> _byKey;

        public string ConfigPath { get; private set; }
        public string DefaultPath { get; private set; }
        public bool LoadedFromDefaults { get; private set; }

        public ConfigStore(string configPath, string defaultPath)
        {
            ConfigPath = configPath;
            DefaultPath = defaultPath;
            _defs = new List<FunctionDef>(FeatureCatalog.Create());
            _values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            _byKey = new Dictionary<string, FunctionDef>(StringComparer.OrdinalIgnoreCase);
            foreach (FunctionDef d in _defs) _byKey[d.Key] = d;
        }

        public IList<FunctionDef> Definitions { get { return _defs; } }

        public void Load()
        {
            LoadedFromDefaults = false;
            if (!File.Exists(ConfigPath))
            {
                if (!File.Exists(DefaultPath)) throw new FileNotFoundException("缺少默认配置文件：" + DefaultPath);
                string dir = Path.GetDirectoryName(ConfigPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.Copy(DefaultPath, ConfigPath, true);
                LoadedFromDefaults = true;
            }

            Dictionary<string, string> parsed = ParseIni(File.ReadAllLines(ConfigPath, Encoding.UTF8));
            _values.Clear();
            foreach (FunctionDef d in _defs)
            {
                string raw;
                if (parsed.TryGetValue(d.Key, out raw)) _values[d.Key] = Normalize(d, raw);
                else _values[d.Key] = d.DefaultValue;
            }
        }

        private static Dictionary<string, string> ParseIni(string[] lines)
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string section = string.Empty;
            foreach (string line in lines)
            {
                string t = line.Trim();
                if (t.Length == 0 || t.StartsWith(";") || t.StartsWith("#")) continue;
                if (t.StartsWith("[") && t.EndsWith("]"))
                {
                    section = t.Substring(1, t.Length - 2).Trim();
                    continue;
                }
                int eq = t.IndexOf('=');
                if (eq <= 0) continue;
                string key = t.Substring(0, eq).Trim();
                string val = t.Substring(eq + 1).Trim();
                if (section.Length > 0 && string.Equals(key, "Value", StringComparison.OrdinalIgnoreCase))
                {
                    if (!result.ContainsKey(section)) result[section] = val;
                }
            }
            return result;
        }

        private static string Normalize(FunctionDef d, string raw)
        {
            if (raw == null) return d.DefaultValue;
            string t = raw.Trim();
            if (d.Kind == "bool")
            {
                if (t == "1" || string.Equals(t, "true", StringComparison.OrdinalIgnoreCase) || string.Equals(t, "on", StringComparison.OrdinalIgnoreCase)) return "1";
                return "0";
            }
            double num;
            if (double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out num))
            {
                if (double.IsNaN(num) || double.IsInfinity(num)) return d.DefaultValue;
                if (d.Kind == "key") return Math.Max(112, Math.Min(123, (int)Math.Round(num))).ToString(CultureInfo.InvariantCulture);
                int v = (int)Math.Round(num);
                v = Math.Max(d.Min, Math.Min(d.Max, v));
                return v.ToString(CultureInfo.InvariantCulture);
            }
            return d.DefaultValue;
        }

        public string GetRaw(string key)
        {
            string raw;
            if (_values.TryGetValue(key, out raw)) return raw;
            throw new KeyNotFoundException("未知配置项：" + key);
        }

        public int GetInt(string key)
        {
            return int.Parse(GetRaw(key), NumberStyles.Integer, CultureInfo.InvariantCulture);
        }

        public bool GetBool(string key)
        {
            return GetRaw(key) == "1";
        }

        public void SetRaw(string key, string raw)
        {
            FunctionDef d;
            if (!_byKey.TryGetValue(key, out d)) throw new KeyNotFoundException("未知配置项：" + key);
            _values[key] = Normalize(d, raw);
        }

        public bool IsDefault(string key)
        {
            FunctionDef d = _byKey[key];
            return GetRaw(key) == d.DefaultValue;
        }

        public bool AllDefaults
        {
            get
            {
                foreach (FunctionDef d in _defs) if (!IsDefault(d.Key)) return false;
                return true;
            }
        }

        public void ResetDefaults()
        {
            foreach (FunctionDef d in _defs) _values[d.Key] = d.DefaultValue;
        }

        public void Save()
        {
            string dir = Path.GetDirectoryName(ConfigPath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            string sourcePath = File.Exists(ConfigPath) ? ConfigPath : DefaultPath;
            List<string> lines = new List<string>(File.ReadAllLines(sourcePath, Encoding.UTF8));
            Dictionary<string, FunctionDef> remaining = new Dictionary<string, FunctionDef>(_byKey, StringComparer.OrdinalIgnoreCase);
            string section = string.Empty;

            for (int i = 0; i < lines.Count; i++)
            {
                string t = lines[i].Trim();
                if (t.StartsWith("[") && t.EndsWith("]"))
                {
                    section = t.Substring(1, t.Length - 2).Trim();
                    continue;
                }
                if (section.Length == 0 || !remaining.ContainsKey(section)) continue;
                int eq = t.IndexOf('=');
                if (eq <= 0) continue;
                string key = t.Substring(0, eq).Trim();
                if (!string.Equals(key, "Value", StringComparison.OrdinalIgnoreCase)) continue;
                FunctionDef def = remaining[section];
                lines[i] = "Value = " + _values[def.Key];
                remaining.Remove(section);
            }

            foreach (FunctionDef d in _defs)
            {
                if (!remaining.ContainsKey(d.Key)) continue;
                TypeText typeText = TypeTextFor(d);
                lines.Add(string.Empty);
                lines.Add("[" + d.Key + "]");
                lines.Add("Name = " + d.Label);
                lines.Add("Type = " + typeText.Text);
                lines.Add("Value = " + _values[d.Key]);
            }

            string text = string.Join("\r\n", lines.ToArray()) + "\r\n";
            string tempPath = ConfigPath + ".tmp";
            UTF8Encoding utf8 = new UTF8Encoding(false);
            File.WriteAllText(tempPath, text, utf8);
            try
            {
                File.Replace(tempPath, ConfigPath, null);
            }
            catch
            {
                File.Copy(tempPath, ConfigPath, true);
                File.Delete(tempPath);
            }
        }

        private sealed class TypeText { public string Text; }
        private static TypeText TypeTextFor(FunctionDef d)
        {
            TypeText t = new TypeText();
            t.Text = d.Kind == "bool" ? "bool" : (d.Kind == "key" ? "key" : (d.Key == "FovValue" ? "float" : "int"));
            return t;
        }

        public Dictionary<string, string> Snapshot()
        {
            return new Dictionary<string, string>(_values, StringComparer.OrdinalIgnoreCase);
        }
    }

    internal static class SettingsStore
    {
        private static string ReadValue(string settingsPath, string key)
        {
            try
            {
                if (!File.Exists(settingsPath)) return null;
                foreach (string line in File.ReadAllLines(settingsPath, Encoding.UTF8))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    if (string.Equals(line.Substring(0, eq).Trim(), key, StringComparison.OrdinalIgnoreCase))
                    {
                        return line.Substring(eq + 1).Trim();
                    }
                }
            }
            catch { }
            return null;
        }

        public static string LoadGamePath(string settingsPath)
        {
            string value = ReadValue(settingsPath, "GamePath");
            return string.IsNullOrEmpty(value) ? null : value;
        }

        public static string LoadLaunchArgs(string settingsPath)
        {
            return ReadValue(settingsPath, "LaunchArgs");
        }

        public static void SaveSettings(string settingsPath, string gamePath, string launchArgs)
        {
            try
            {
                string dir = Path.GetDirectoryName(settingsPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string gp = (gamePath ?? string.Empty).Replace("\r", " ").Replace("\n", " ");
                string la = (launchArgs ?? string.Empty).Replace("\r", " ").Replace("\n", " ");
                string text = "GamePath=" + gp + "\r\nLaunchArgs=" + la + "\r\n";
                string tempPath = settingsPath + ".tmp";
                File.WriteAllText(tempPath, text, new UTF8Encoding(false));
                try { File.Replace(tempPath, settingsPath, null); }
                catch
                {
                    File.Copy(tempPath, settingsPath, true);
                    try { File.Delete(tempPath); } catch { }
                }
            }
            catch { }
        }

        public static void SaveGamePath(string settingsPath, string gamePath)
        {
            string existingArgs = LoadLaunchArgs(settingsPath);
            SaveSettings(settingsPath, gamePath, existingArgs ?? string.Empty);
        }
    }

    internal static class GameLocator
    {
        private static readonly string[] RelativeCandidates = new string[]
        {
            @"yuanshenqidong\Genshin Impact Game\YuanShen.exe",
            @"Genshin Impact Game\YuanShen.exe",
            @"HoYoPlay\games\Genshin Impact Game\YuanShen.exe",
            @"Program Files\HoYoPlay\games\Genshin Impact Game\YuanShen.exe",
            @"Program Files\Genshin Impact Game\YuanShen.exe",
            @"Program Files\mihoyo\Genshin Impact Game\YuanShen.exe",
            @"Program Files\miHoYo Launcher\games\Genshin Impact Game\YuanShen.exe",
            @"Program Files (x86)\Genshin Impact Game\YuanShen.exe",
            @"Games\Genshin Impact Game\YuanShen.exe",
            @"Genshin Impact\Genshin Impact Game\YuanShen.exe",
            @"miHoYo Launcher\games\Genshin Impact Game\YuanShen.exe",
            @"mihoyo\Genshin Impact Game\YuanShen.exe"
        };

        public static bool IsSupportedExe(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string name = Path.GetFileName(path);
            return string.Equals(name, "YuanShen.exe", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "GenshinImpact.exe", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsValidGame(string path)
        {
            return !string.IsNullOrEmpty(path) && File.Exists(path) && IsSupportedExe(path);
        }

        public static string FindGame()
        {
            try
            {
                DriveInfo[] drives = DriveInfo.GetDrives();
                foreach (DriveInfo drive in drives)
                {
                    if (drive.DriveType != DriveType.Fixed || !drive.IsReady) continue;
                    foreach (string rel in RelativeCandidates)
                    {
                        string p = Path.Combine(drive.RootDirectory.FullName, rel);
                        if (File.Exists(p)) return p;
                    }
                }
            }
            catch { }

            string fromRegistry = FindFromRegistry();
            if (fromRegistry != null) return fromRegistry;
            return null;
        }

        private static string FindFromRegistry()
        {
            string[] uninstallRoots = new string[]
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\miHoYo",
                @"SOFTWARE\miHoYo"
            };
            RegistryHive[] hives = new RegistryHive[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser };
            RegistryView[] views = new RegistryView[] { RegistryView.Registry64, RegistryView.Registry32 };

            foreach (RegistryHive hive in hives)
            {
                foreach (RegistryView view in views)
                {
                    foreach (string rootPath in uninstallRoots)
                    {
                        try
                        {
                            using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                            using (RegistryKey root = baseKey.OpenSubKey(rootPath))
                            {
                                if (root == null) continue;
                                foreach (string subName in root.GetSubKeyNames())
                                {
                                    try
                                    {
                                        using (RegistryKey sub = root.OpenSubKey(subName))
                                        {
                                            if (sub == null) continue;
                                            string display = Convert.ToString(sub.GetValue("DisplayName"));
                                            string location = Convert.ToString(sub.GetValue("InstallLocation"));
                                            string icon = Convert.ToString(sub.GetValue("DisplayIcon"));
                                            string uninstall = Convert.ToString(sub.GetValue("UninstallString"));
                                            bool relevant = (!string.IsNullOrEmpty(display) &&
                                                (display.IndexOf("原神", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                                 display.IndexOf("Genshin", StringComparison.OrdinalIgnoreCase) >= 0)) ||
                                                (!string.IsNullOrEmpty(location) && location.IndexOf("Genshin", StringComparison.OrdinalIgnoreCase) >= 0);
                                            if (!relevant) continue;

                                            string found = CheckDir(location) ?? CheckExeLike(icon) ?? CheckExeLike(uninstall);
                                            if (found != null) return found;
                                        }
                                    }
                                    catch { }
                                }
                            }
                        }
                        catch { }
                    }
                }
            }
            return null;
        }

        private static string CheckDir(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return null;
            string[] rels = new string[]
            {
                "YuanShen.exe",
                "GenshinImpact.exe",
                @"Genshin Impact Game\YuanShen.exe",
                @"Genshin Impact Game\GenshinImpact.exe",
                @"..\Genshin Impact Game\YuanShen.exe"
            };
            foreach (string rel in rels)
            {
                try
                {
                    string p = Path.GetFullPath(Path.Combine(dir.Trim('"'), rel));
                    if (File.Exists(p) && IsSupportedExe(p)) return p;
                }
                catch { }
            }
            return null;
        }

        private static string CheckExeLike(string value)
        {
            if (string.IsNullOrEmpty(value)) return null;
            string v = value.Trim();
            if (v.StartsWith("\""))
            {
                int end = v.IndexOf('"', 1);
                if (end > 1) v = v.Substring(1, end - 1);
            }
            else
            {
                int exe = v.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
                if (exe > 0) v = v.Substring(0, exe + 4);
            }
            try
            {
                if (File.Exists(v) && IsSupportedExe(v)) return v;
                string dir = Path.GetDirectoryName(v.Trim('"'));
                return CheckDir(dir);
            }
            catch { return null; }
        }

        public static Process FindRunningGame()
        {
            string[] names = new string[] { "YuanShen", "GenshinImpact" };
            foreach (string name in names)
            {
                try
                {
                    Process[] list = Process.GetProcessesByName(name);
                    if (list != null && list.Length > 0)
                    {
                        Process p = list[0];
                        for (int i = 1; i < list.Length; i++) list[i].Dispose();
                        return p;
                    }
                }
                catch { }
            }
            return null;
        }
    }
}