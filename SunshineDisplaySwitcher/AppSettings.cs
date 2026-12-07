using System;
using System.Globalization;
using System.IO;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace SunshineDisplaySwitcher
{
    public class AppSettings
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "SunshineDisplaySwitcher";

        public bool Enabled { get; set; }
        public string SunshineLogPath { get; set; }
        public ConnectAction OnConnect { get; set; }
        public DisconnectAction OnDisconnect { get; set; }
        public string TargetDisplayDevicePath { get; set; }
        public int SwitchDelayMs { get; set; }
        public bool RestoreOnlyIfSwitched { get; set; }
        public bool StartMinimized { get; set; }
        public bool ShowNotifications { get; set; }
        public string Language { get; set; }

        public bool SwitchAudioOnStartup { get; set; }
        public bool SwitchAudioOnMainScreen { get; set; }
        public bool SwitchAudioOnWake { get; set; }
        public string MainAudioDeviceId { get; set; }
        public string MainAudioDeviceName { get; set; }
        public bool SetMainAudioVolumeEnabled { get; set; }
        public int MainAudioVolumePercent { get; set; }

        public AppSettings()
        {
            Enabled = true;
            SunshineLogPath = FindDefaultSunshineLogPath();
            OnConnect = ConnectAction.SecondScreenOnly;
            OnDisconnect = DisconnectAction.RestorePrevious;
            TargetDisplayDevicePath = "";
            SwitchDelayMs = 300;
            RestoreOnlyIfSwitched = true;
            StartMinimized = false;
            ShowNotifications = true;
            Language = DetectDefaultLanguageCode();

            SwitchAudioOnStartup = true;
            SwitchAudioOnMainScreen = true;
            SwitchAudioOnWake = true;
            MainAudioDeviceId = "";
            MainAudioDeviceName = "R27U81 (NVIDIA High Definition Audio)";
            SetMainAudioVolumeEnabled = false;
            MainAudioVolumePercent = 50;
        }

        private static string DetectDefaultLanguageCode()
        {
            string ui = CultureInfo.CurrentUICulture.Name;
            if (ui.StartsWith("zh-HK", StringComparison.OrdinalIgnoreCase) ||
                ui.StartsWith("zh-MO", StringComparison.OrdinalIgnoreCase))
            {
                return "yue";
            }
            if (ui.StartsWith("zh-TW", StringComparison.OrdinalIgnoreCase) ||
                ui.StartsWith("zh-Hant", StringComparison.OrdinalIgnoreCase))
            {
                return "zh-TW";
            }
            return "en";
        }

        public static string GetAppDataDirectory()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SunshineDisplaySwitcher");
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            return dir;
        }

        public static string GetSettingsPath()
        {
            return Path.Combine(GetAppDataDirectory(), "settings.json");
        }

        public static string GetSnapshotPath()
        {
            return Path.Combine(GetAppDataDirectory(), "snapshot.json");
        }

        public static string FindDefaultSunshineLogPath()
        {
            string[] candidates = new string[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Sunshine", "config", "sunshine.log"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Sunshine", "config", "sunshine.log"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Sunshine", "sunshine.log"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Sunshine", "sunshine.log")
            };

            foreach (string path in candidates)
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    return path;
                }
            }

            return candidates[0];
        }

        public static AppSettings Load()
        {
            string path = GetSettingsPath();
            if (!File.Exists(path))
            {
                return new AppSettings();
            }

            try
            {
                string json = File.ReadAllText(path);
                var serializer = new JavaScriptSerializer();
                var loaded = serializer.Deserialize<AppSettings>(json);
                if (loaded != null)
                {
                    if (string.IsNullOrEmpty(loaded.SunshineLogPath))
                    {
                        loaded.SunshineLogPath = FindDefaultSunshineLogPath();
                    }
                    if (loaded.SwitchDelayMs < 0) loaded.SwitchDelayMs = 0;
                    if (loaded.SwitchDelayMs > 15000) loaded.SwitchDelayMs = 15000;
                    if (string.IsNullOrEmpty(loaded.MainAudioDeviceName))
                    {
                        loaded.MainAudioDeviceName = "R27U81 (NVIDIA High Definition Audio)";
                    }
                    if (loaded.MainAudioVolumePercent < 0) loaded.MainAudioVolumePercent = 0;
                    if (loaded.MainAudioVolumePercent > 100) loaded.MainAudioVolumePercent = 100;
                    if (string.IsNullOrEmpty(loaded.Language)) loaded.Language = DetectDefaultLanguageCode();
                    return loaded;
                }
            }
            catch
            {
                // Return defaults if config is corrupted
            }

            return new AppSettings();
        }

        public void Save()
        {
            var serializer = new JavaScriptSerializer();
            string json = serializer.Serialize(this);
            File.WriteAllText(GetSettingsPath(), json);
        }

        public static DisplaySnapshot LoadSnapshot()
        {
            string path = GetSnapshotPath();
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                string json = File.ReadAllText(path);
                var serializer = new JavaScriptSerializer();
                serializer.MaxJsonLength = 10 * 1024 * 1024;
                return serializer.Deserialize<DisplaySnapshot>(json);
            }
            catch
            {
                return null;
            }
        }

        public static void SaveSnapshot(DisplaySnapshot snapshot)
        {
            string path = GetSnapshotPath();
            if (snapshot == null)
            {
                if (File.Exists(path)) File.Delete(path);
                return;
            }

            var serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = 10 * 1024 * 1024;
            string json = serializer.Serialize(snapshot);
            File.WriteAllText(path, json);
        }

        public static bool IsStartWithWindowsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(RunValueName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetStartWithWindows(bool enable, string exePath)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
            {
                if (key == null) return;
                if (enable)
                {
                    key.SetValue(RunValueName, "\"" + exePath + "\" --minimized");
                }
                else
                {
                    if (key.GetValue(RunValueName) != null)
                    {
                        key.DeleteValue(RunValueName, false);
                    }
                }
            }
        }
    }
}
