using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using Microsoft.Win32;

namespace ShakeCursor
{
    [DataContract]
    public class AppSettings
    {
        private const string AutoStartRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AutoStartValueName = "ShakeCursor";

        [DataMember]
        public bool Enabled { get; set; }

        [DataMember]
        public bool AutoStart { get; set; }

        [DataMember]
        public bool PauseInFullscreen { get; set; }

        [DataMember]
        public bool AutoDetectGames { get; set; }

        [DataMember]
        public int Sensitivity { get; set; }

        [DataMember]
        public double MaxScale { get; set; }

        [DataMember]
        public string CursorStyle { get; set; }

        [DataMember]
        public List<string> ExcludedProcesses { get; set; }

        [DataMember]
        public List<string> AutoExcludedWhitelist { get; set; }

        [DataMember]
        public List<string> AutoAddedProcesses { get; set; }

        [DataMember]
        public string Language { get; set; }

        [DataMember]
        public bool DoubleCtrlLocate { get; set; }

        [DataMember]
        public bool MonitorTeleportHotkey { get; set; }

        [DataMember]
        public bool ShowLocateRing { get; set; }

        [DataMember]
        public string HoldDurationPreset { get; set; }

        [DataMember]
        public int HoldDurationMs { get; set; }

        [DataMember]
        public bool ClickHighlight { get; set; }

        [DataMember]
        public string RingColorPreset { get; set; }

        [DataMember]
        public bool ShowTrayIcon { get; set; }

        [DataMember]
        public string ThemeMode { get; set; }

        [DataMember]
        public bool SpotlightOnLocate { get; set; }

        [DataMember]
        public bool QuickHotkeys { get; set; }

        [DataMember]
        public bool AllowFullscreenBrowsers { get; set; }

        [DataMember]
        public bool CrosshairOnLocate { get; set; }

        [DataMember]
        public bool LocateOnWake { get; set; }

        [DataMember]
        public string HotkeyPause { get; set; }

        [DataMember]
        public string HotkeySettings { get; set; }

        [DataMember]
        public string HotkeyTeleportLeft { get; set; }

        [DataMember]
        public string HotkeyTeleportRight { get; set; }

        public AppSettings()
        {
            ApplyDefaults();
        }

        [OnDeserializing]
        private void OnDeserializing(StreamingContext context)
        {
            // DataContractJsonSerializer skips constructors during deserialization.
            // Pre-populate defaults so fields absent in older settings.json keep sane values.
            ApplyDefaults();
            // Zero marker lets Normalize() migrate legacy HoldDurationPreset -> HoldDurationMs
            // when HoldDurationMs is absent in settings.json.
            HoldDurationMs = 0;
        }

        private void ApplyDefaults()
        {
            Enabled = true;
            AutoStart = false;
            PauseInFullscreen = true;
            AutoDetectGames = true;
            Sensitivity = 5;
            MaxScale = 4.0;
            CursorStyle = "Auto";
            ExcludedProcesses = new List<string>();
            AutoExcludedWhitelist = new List<string>();
            AutoAddedProcesses = new List<string>();
            Language = "Auto";
            DoubleCtrlLocate = false;
            MonitorTeleportHotkey = true;
            ShowLocateRing = false;
            HoldDurationPreset = "Mac";
            HoldDurationMs = 450;
            ClickHighlight = false;
            RingColorPreset = "Sapphire";
            ShowTrayIcon = true;
            ThemeMode = "Auto";
            SpotlightOnLocate = false;
            QuickHotkeys = true;
            AllowFullscreenBrowsers = true;
            CrosshairOnLocate = false;
            LocateOnWake = false;
            HotkeyPause = "Ctrl+Alt+P";
            HotkeySettings = "Ctrl+Alt+S";
            HotkeyTeleportLeft = "Ctrl+Alt+Left";
            HotkeyTeleportRight = "Ctrl+Alt+Right";
        }

        public void ApplyStylePreset(string presetName)
        {
            if (string.Equals(presetName, "Ultra", StringComparison.OrdinalIgnoreCase))
            {
                Sensitivity = 6;
                MaxScale = 5.0;
                HoldDurationMs = 650;
                ShowLocateRing = true;
                SpotlightOnLocate = true;
                CrosshairOnLocate = true;
                ClickHighlight = false;
                DoubleCtrlLocate = true;
                LocateOnWake = true;
            }
            else if (string.Equals(presetName, "Presentation", StringComparison.OrdinalIgnoreCase))
            {
                Sensitivity = 5;
                MaxScale = 4.5;
                HoldDurationMs = 700;
                ShowLocateRing = true;
                SpotlightOnLocate = true;
                CrosshairOnLocate = false;
                ClickHighlight = true;
                DoubleCtrlLocate = true;
            }
            else
            {
                Sensitivity = 5;
                MaxScale = 4.0;
                HoldDurationMs = 450;
                ShowLocateRing = false;
                SpotlightOnLocate = false;
                CrosshairOnLocate = false;
                ClickHighlight = false;
            }

            Normalize();
        }

        public string GetMatchingStylePreset()
        {
            double hold = GetEffectiveHoldDurationMs();

            if (Sensitivity == 5 &&
                Math.Abs(MaxScale - 4.0) < 0.01 &&
                Math.Abs(hold - 450.0) < 1.0 &&
                !ShowLocateRing &&
                !SpotlightOnLocate &&
                !CrosshairOnLocate &&
                !ClickHighlight)
            {
                return "Mac";
            }

            if (Sensitivity == 6 &&
                Math.Abs(MaxScale - 5.0) < 0.01 &&
                Math.Abs(hold - 650.0) < 1.0 &&
                ShowLocateRing &&
                SpotlightOnLocate &&
                CrosshairOnLocate &&
                !ClickHighlight &&
                DoubleCtrlLocate &&
                LocateOnWake)
            {
                return "Ultra";
            }

            if (Sensitivity == 5 &&
                Math.Abs(MaxScale - 4.5) < 0.01 &&
                Math.Abs(hold - 700.0) < 1.0 &&
                ShowLocateRing &&
                SpotlightOnLocate &&
                !CrosshairOnLocate &&
                ClickHighlight &&
                DoubleCtrlLocate)
            {
                return "Presentation";
            }

            return null;
        }

        public void ResetToDefaults()
        {
            ApplyDefaults();
            Normalize();
        }

        public void Normalize()
        {
            if (Sensitivity < 1)
            {
                Sensitivity = 1;
            }
            else if (Sensitivity > 10)
            {
                Sensitivity = 10;
            }

            if (double.IsNaN(MaxScale) || double.IsInfinity(MaxScale))
            {
                MaxScale = 4.0;
            }
            else if (MaxScale < 2.0)
            {
                MaxScale = 2.0;
            }
            else if (MaxScale > 7.0)
            {
                MaxScale = 7.0;
            }

            CursorStyle = NormalizeCursorStyle(CursorStyle);
            Language = Localizer.NormalizeLanguageSetting(Language);
            HoldDurationPreset = NormalizeHoldPreset(HoldDurationPreset);
            if (HoldDurationMs <= 0)
            {
                HoldDurationMs = (int)Math.Round(GetHoldDurationMs(HoldDurationPreset));
            }
            else
            {
                HoldDurationMs = ClampHoldDurationMs(HoldDurationMs);
            }
            RingColorPreset = NormalizeRingColorPreset(RingColorPreset);
            ThemeMode = ThemePalette.NormalizeThemeMode(ThemeMode);
            HotkeyPause = HotkeySpec.NormalizeOrDefault(HotkeyPause, "Ctrl+Alt+P");
            HotkeySettings = HotkeySpec.NormalizeOrDefault(HotkeySettings, "Ctrl+Alt+S");
            HotkeyTeleportLeft = HotkeySpec.NormalizeOrDefault(HotkeyTeleportLeft, "Ctrl+Alt+Left");
            HotkeyTeleportRight = HotkeySpec.NormalizeOrDefault(HotkeyTeleportRight, "Ctrl+Alt+Right");
            ExcludedProcesses = NormalizeProcessList(ExcludedProcesses);
            AutoExcludedWhitelist = NormalizeProcessList(AutoExcludedWhitelist);
            AutoAddedProcesses = NormalizeProcessList(AutoAddedProcesses);
        }

        public static string NormalizeCursorStyle(string raw)
        {
            // Unified automatic mode: always detects the user's real cursor at runtime.
            // Property is retained solely for backward compatibility with older settings.json files.
            return "Auto";
        }

        public static string NormalizeHoldPreset(string raw)
        {
            if (string.Equals(raw, "Fast", StringComparison.OrdinalIgnoreCase))
            {
                return "Fast";
            }
            if (string.Equals(raw, "Long", StringComparison.OrdinalIgnoreCase))
            {
                return "Long";
            }
            return "Mac";
        }

        public static string NormalizeRingColorPreset(string raw)
        {
            if (string.Equals(raw, "White", StringComparison.OrdinalIgnoreCase))
            {
                return "White";
            }
            if (string.Equals(raw, "Emerald", StringComparison.OrdinalIgnoreCase))
            {
                return "Emerald";
            }
            if (string.Equals(raw, "Amber", StringComparison.OrdinalIgnoreCase))
            {
                return "Amber";
            }
            if (string.Equals(raw, "System", StringComparison.OrdinalIgnoreCase))
            {
                return "System";
            }
            return "Sapphire";
        }

        public static int ClampHoldDurationMs(int ms)
        {
            if (ms < 150) return 150;
            if (ms > 1500) return 1500;
            return ms;
        }

        public double GetEffectiveHoldDurationMs()
        {
            int effective = HoldDurationMs > 0
                ? HoldDurationMs
                : (int)Math.Round(GetHoldDurationMs(HoldDurationPreset));
            return (double)ClampHoldDurationMs(effective);
        }

        public static double GetHoldDurationMs(string preset)
        {
            string normalized = NormalizeHoldPreset(preset);
            if (normalized == "Fast")
            {
                return 250.0;
            }
            if (normalized == "Long")
            {
                return 800.0;
            }
            return 450.0;
        }

        private static List<string> NormalizeProcessList(List<string> source)
        {
            List<string> normalized = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (source != null)
            {
                for (int i = 0; i < source.Count; i++)
                {
                    string item = NormalizeProcessName(source[i]);
                    if (item.Length > 0 && seen.Add(item))
                    {
                        normalized.Add(item);
                    }
                }
            }

            normalized.Sort(StringComparer.OrdinalIgnoreCase);
            return normalized;
        }

        public bool AddManualExclusion(string rawName)
        {
            string normalized = NormalizeProcessName(rawName);
            if (normalized.Length == 0)
            {
                return false;
            }

            bool changed = false;
            if (AutoExcludedWhitelist != null)
            {
                changed = RemoveCaseInsensitive(AutoExcludedWhitelist, normalized) || changed;
            }

            if (AutoAddedProcesses != null)
            {
                changed = RemoveCaseInsensitive(AutoAddedProcesses, normalized) || changed;
            }

            if (ExcludedProcesses == null)
            {
                ExcludedProcesses = new List<string>();
            }

            if (!ContainsCaseInsensitive(ExcludedProcesses, normalized))
            {
                ExcludedProcesses.Add(normalized);
                changed = true;
            }

            Normalize();
            return changed;
        }

        public bool AddAutoExclusion(string rawName)
        {
            string normalized = NormalizeProcessName(rawName);
            if (normalized.Length == 0)
            {
                return false;
            }

            if (ExcludedProcesses == null)
            {
                ExcludedProcesses = new List<string>();
            }

            if (ContainsCaseInsensitive(ExcludedProcesses, normalized))
            {
                return false;
            }

            if (AutoExcludedWhitelist != null && ContainsCaseInsensitive(AutoExcludedWhitelist, normalized))
            {
                return false;
            }

            if (AutoAddedProcesses == null)
            {
                AutoAddedProcesses = new List<string>();
            }

            ExcludedProcesses.Add(normalized);
            if (!ContainsCaseInsensitive(AutoAddedProcesses, normalized))
            {
                AutoAddedProcesses.Add(normalized);
            }

            Normalize();
            return true;
        }

        public bool RemoveExclusion(string rawName)
        {
            string normalized = NormalizeProcessName(rawName);
            if (normalized.Length == 0)
            {
                return false;
            }

            bool removed = false;
            if (ExcludedProcesses != null)
            {
                removed = RemoveCaseInsensitive(ExcludedProcesses, normalized);
            }

            if (AutoAddedProcesses != null)
            {
                RemoveCaseInsensitive(AutoAddedProcesses, normalized);
            }

            if (AutoExcludedWhitelist == null)
            {
                AutoExcludedWhitelist = new List<string>();
            }

            if (!ContainsCaseInsensitive(AutoExcludedWhitelist, normalized))
            {
                AutoExcludedWhitelist.Add(normalized);
            }

            Normalize();
            return removed;
        }

        public bool IsAutoAdded(string exeName)
        {
            if (AutoAddedProcesses == null || AutoAddedProcesses.Count == 0)
            {
                return false;
            }

            string normalized = NormalizeProcessName(exeName);
            return normalized.Length > 0 && ContainsCaseInsensitive(AutoAddedProcesses, normalized);
        }

        private static bool ContainsCaseInsensitive(List<string> list, string target)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], target, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool RemoveCaseInsensitive(List<string> list, string target)
        {
            bool removed = false;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (string.Equals(list[i], target, StringComparison.OrdinalIgnoreCase))
                {
                    list.RemoveAt(i);
                    removed = true;
                }
            }
            return removed;
        }

        public static string NormalizeProcessName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return string.Empty;
            }

            string trimmed = raw.Trim().Trim('"');
            if (trimmed.Length == 0)
            {
                return string.Empty;
            }

            int slashIdx = trimmed.LastIndexOfAny(new char[] { '\\', '/' });
            if (slashIdx >= 0 && slashIdx < trimmed.Length - 1)
            {
                trimmed = trimmed.Substring(slashIdx + 1);
            }

            trimmed = trimmed.Trim().ToLowerInvariant();
            if (trimmed.Length == 0)
            {
                return string.Empty;
            }

            if (!trimmed.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                trimmed = trimmed + ".exe";
            }

            return trimmed;
        }

        public AppSettings Clone()
        {
            AppSettings copy = new AppSettings();
            copy.Enabled = Enabled;
            copy.AutoStart = AutoStart;
            copy.PauseInFullscreen = PauseInFullscreen;
            copy.AutoDetectGames = AutoDetectGames;
            copy.Sensitivity = Sensitivity;
            copy.MaxScale = MaxScale;
            copy.CursorStyle = CursorStyle;
            copy.Language = Language;
            copy.DoubleCtrlLocate = DoubleCtrlLocate;
            copy.MonitorTeleportHotkey = MonitorTeleportHotkey;
            copy.ShowLocateRing = ShowLocateRing;
            copy.HoldDurationPreset = HoldDurationPreset;
            copy.HoldDurationMs = HoldDurationMs;
            copy.ClickHighlight = ClickHighlight;
            copy.RingColorPreset = RingColorPreset;
            copy.ShowTrayIcon = ShowTrayIcon;
            copy.ThemeMode = ThemeMode;
            copy.SpotlightOnLocate = SpotlightOnLocate;
            copy.QuickHotkeys = QuickHotkeys;
            copy.AllowFullscreenBrowsers = AllowFullscreenBrowsers;
            copy.CrosshairOnLocate = CrosshairOnLocate;
            copy.LocateOnWake = LocateOnWake;
            copy.HotkeyPause = HotkeyPause;
            copy.HotkeySettings = HotkeySettings;
            copy.HotkeyTeleportLeft = HotkeyTeleportLeft;
            copy.HotkeyTeleportRight = HotkeyTeleportRight;
            copy.ExcludedProcesses = new List<string>(ExcludedProcesses ?? new List<string>());
            copy.AutoExcludedWhitelist = new List<string>(AutoExcludedWhitelist ?? new List<string>());
            copy.AutoAddedProcesses = new List<string>(AutoAddedProcesses ?? new List<string>());
            copy.Normalize();
            return copy;
        }

        public static bool IsPortableMode(string exeDirectory)
        {
            if (string.IsNullOrEmpty(exeDirectory))
            {
                return false;
            }

            try
            {
                return File.Exists(Path.Combine(exeDirectory, "portable.txt"));
            }
            catch
            {
                return false;
            }
        }

        public static bool IsCurrentProcessPortable()
        {
            try
            {
                string exeDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                return IsPortableMode(exeDir);
            }
            catch
            {
                return false;
            }
        }

        public static string ResolveSettingsPath(string exeDirectory, string appDataDirectory)
        {
            if (IsPortableMode(exeDirectory))
            {
                return Path.Combine(exeDirectory, "settings.json");
            }

            return Path.Combine(appDataDirectory, "ShakeCursor", "settings.json");
        }

        public static string GetDefaultSettingsPath()
        {
            string exeDir = null;
            try
            {
                exeDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            }
            catch
            {
                exeDir = null;
            }

            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return ResolveSettingsPath(exeDir, appData);
        }

        public static AppSettings Load(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                {
                    AppSettings defaults = new AppSettings();
                    defaults.Normalize();
                    return defaults;
                }

                byte[] bytes = File.ReadAllBytes(path);
                if (bytes.Length == 0)
                {
                    AppSettings defaults = new AppSettings();
                    defaults.Normalize();
                    return defaults;
                }

                // Strip optional UTF-8 BOM in case user edited settings.json manually
                int offset = 0;
                if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                {
                    offset = 3;
                }

                using (MemoryStream ms = new MemoryStream(bytes, offset, bytes.Length - offset))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppSettings));
                    AppSettings loaded = serializer.ReadObject(ms) as AppSettings;
                    if (loaded == null)
                    {
                        loaded = new AppSettings();
                    }
                    loaded.Normalize();
                    return loaded;
                }
            }
            catch
            {
                AppSettings defaults = new AppSettings();
                defaults.Normalize();
                return defaults;
            }
        }

        public static void Export(AppSettings settings, string path)
        {
            if (settings == null || string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("Invalid settings export target.");
            }

            settings.Normalize();
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppSettings));
            using (MemoryStream ms = new MemoryStream())
            {
                serializer.WriteObject(ms, settings);
                File.WriteAllBytes(path, ms.ToArray());
            }
        }

        public static bool TryImport(string path, out AppSettings imported, out string error)
        {
            imported = null;
            error = null;

            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                {
                    error = "File not found.";
                    return false;
                }

                byte[] bytes = File.ReadAllBytes(path);
                if (bytes.Length == 0)
                {
                    error = "File is empty.";
                    return false;
                }

                int offset = 0;
                if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                {
                    offset = 3;
                }

                string text = System.Text.Encoding.UTF8.GetString(bytes, offset, bytes.Length - offset).Trim();
                if (!text.StartsWith("{", StringComparison.Ordinal))
                {
                    error = "Invalid JSON object.";
                    return false;
                }

                string[] recognizedKeys = new string[]
                {
                    "\"Sensitivity\"",
                    "\"MaxScale\"",
                    "\"HoldDurationPreset\"",
                    "\"HoldDurationMs\"",
                    "\"Enabled\"",
                    "\"CursorStyle\"",
                    "\"RingColorPreset\"",
                    "\"ClickHighlight\"",
                    "\"ShowTrayIcon\"",
                    "\"ThemeMode\"",
                    "\"SpotlightOnLocate\"",
                    "\"QuickHotkeys\"",
                    "\"AllowFullscreenBrowsers\"",
                    "\"CrosshairOnLocate\"",
                    "\"LocateOnWake\"",
                    "\"HotkeyPause\"",
                    "\"HotkeySettings\"",
                    "\"HotkeyTeleportLeft\"",
                    "\"HotkeyTeleportRight\""
                };

                bool hasRecognizedKey = false;
                for (int i = 0; i < recognizedKeys.Length; i++)
                {
                    if (text.IndexOf(recognizedKeys[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        hasRecognizedKey = true;
                        break;
                    }
                }

                if (!hasRecognizedKey)
                {
                    error = "JSON does not contain ShakeCursor settings.";
                    return false;
                }

                using (MemoryStream ms = new MemoryStream(bytes, offset, bytes.Length - offset))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppSettings));
                    AppSettings loaded = serializer.ReadObject(ms) as AppSettings;
                    if (loaded == null)
                    {
                        error = "Could not deserialize settings.";
                        return false;
                    }

                    loaded.Normalize();
                    imported = loaded;
                    return true;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static void Save(AppSettings settings, string path)
        {
            if (settings == null || string.IsNullOrEmpty(path))
            {
                return;
            }

            settings.Normalize();

            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string tempPath = path + ".tmp";
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppSettings));

            using (MemoryStream ms = new MemoryStream())
            {
                serializer.WriteObject(ms, settings);
                File.WriteAllBytes(tempPath, ms.ToArray());
            }

            try
            {
                if (File.Exists(path))
                {
                    File.Replace(tempPath, path, null);
                }
                else
                {
                    File.Move(tempPath, path);
                }
            }
            catch
            {
                try
                {
                    File.Copy(tempPath, path, true);
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }
                }
                catch
                {
                    // Ignore write races on shutdown
                }
            }
        }

        public static void ApplyAutoStart(bool enable, string exePath)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AutoStartRegistryPath, true))
                {
                    if (key == null)
                    {
                        return;
                    }

                    if (enable && !string.IsNullOrEmpty(exePath))
                    {
                        key.SetValue(AutoStartValueName, "\"" + exePath + "\"", RegistryValueKind.String);
                    }
                    else
                    {
                        object existing = key.GetValue(AutoStartValueName);
                        if (existing != null)
                        {
                            key.DeleteValue(AutoStartValueName, false);
                        }
                    }
                }
            }
            catch
            {
                // Registry permissions or policy prevented update; keep app running.
            }
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AutoStartRegistryPath, false))
                {
                    if (key == null)
                    {
                        return false;
                    }

                    object value = key.GetValue(AutoStartValueName);
                    return value != null && !string.IsNullOrWhiteSpace(value.ToString());
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
