using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SunshineDisplaySwitcherSetup
{
    public static class SetupCore
    {
        public const string AppName = "Sunshine Display Switcher";
        public const string AppVersion = "1.1.0";
        public const string ExeName = "SunshineDisplaySwitcher.exe";
        public const string UninstallExeName = "Uninstall.exe";
        public const string UninstallRegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\SunshineDisplaySwitcher";
        public const string RunRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string RunValueName = "SunshineDisplaySwitcher";

        public static string GetDefaultInstallDir()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs",
                "SunshineDisplaySwitcher");
        }

        public static string GetStartMenuShortcutPath()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                AppName + ".lnk");
        }

        public static string GetDesktopShortcutPath()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                AppName + ".lnk");
        }

        public static string GetSavedSettingsDir()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SunshineDisplaySwitcher");
        }

        public static void StopRunningInstances(Action<string> log)
        {
            var procs = Process.GetProcessesByName("SunshineDisplaySwitcher");
            if (procs == null || procs.Length == 0) return;

            if (log != null) log("Stopping running SunshineDisplaySwitcher process...");
            foreach (var p in procs)
            {
                try
                {
                    if (!p.HasExited)
                    {
                        p.CloseMainWindow();
                        if (!p.WaitForExit(1500))
                        {
                            p.Kill();
                            p.WaitForExit(3000);
                        }
                    }
                }
                catch
                {
                    // Ignore process errors
                }
                finally
                {
                    p.Dispose();
                }
            }
            Thread.Sleep(300);
        }

        public static void Install(
            string installDir,
            bool createStartMenuShortcut,
            bool createDesktopShortcut,
            bool startWithWindows,
            bool launchAfterInstall,
            Action<string> log)
        {
            if (string.IsNullOrEmpty(installDir))
            {
                throw new ArgumentException("Install directory cannot be empty.");
            }

            StopRunningInstances(log);

            if (!Directory.Exists(installDir))
            {
                Directory.CreateDirectory(installDir);
            }

            string targetExe = Path.Combine(installDir, ExeName);
            string targetReadme = Path.Combine(installDir, "README.md");
            string targetUninstall = Path.Combine(installDir, UninstallExeName);

            if (log != null) log("Extracting " + ExeName + "...");
            ExtractEmbeddedResource("SunshineDisplaySwitcher.exe", targetExe);

            if (HasEmbeddedResource("README.md"))
            {
                if (log != null) log("Extracting README.md...");
                ExtractEmbeddedResource("README.md", targetReadme);
            }

            if (log != null) log("Creating Uninstaller...");
            string selfPath = Assembly.GetExecutingAssembly().Location;
            if (!string.Equals(Path.GetFullPath(selfPath), Path.GetFullPath(targetUninstall), StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(selfPath, targetUninstall, true);
            }

            if (createStartMenuShortcut)
            {
                if (log != null) log("Creating Start Menu shortcut...");
                CreateShortcut(GetStartMenuShortcutPath(), targetExe, installDir, AppName, "");
            }

            if (createDesktopShortcut)
            {
                if (log != null) log("Creating Desktop shortcut...");
                CreateShortcut(GetDesktopShortcutPath(), targetExe, installDir, AppName, "");
            }

            if (startWithWindows)
            {
                if (log != null) log("Configuring Windows startup...");
                using (RegistryKey runKey = Registry.CurrentUser.CreateSubKey(RunRegKey))
                {
                    if (runKey != null)
                    {
                        runKey.SetValue(RunValueName, "\"" + targetExe + "\" --minimized");
                    }
                }
            }

            if (log != null) log("Registering in Windows Installed Apps...");
            long estimatedKb = new FileInfo(targetExe).Length / 1024;
            using (RegistryKey uninstKey = Registry.CurrentUser.CreateSubKey(UninstallRegKey))
            {
                if (uninstKey != null)
                {
                    uninstKey.SetValue("DisplayName", AppName);
                    uninstKey.SetValue("DisplayVersion", AppVersion);
                    uninstKey.SetValue("Publisher", "Sunshine Display Switcher");
                    uninstKey.SetValue("InstallLocation", installDir);
                    uninstKey.SetValue("DisplayIcon", targetExe + ",0");
                    uninstKey.SetValue("UninstallString", "\"" + targetUninstall + "\" --uninstall");
                    uninstKey.SetValue("QuietUninstallString", "\"" + targetUninstall + "\" --uninstall --silent");
                    uninstKey.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    uninstKey.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    uninstKey.SetValue("EstimatedSize", (int)Math.Max(100, estimatedKb), RegistryValueKind.DWord);
                }
            }

            if (launchAfterInstall)
            {
                if (log != null) log("Launching " + AppName + "...");
                Process.Start(new ProcessStartInfo
                {
                    FileName = targetExe,
                    WorkingDirectory = installDir,
                    UseShellExecute = true
                });
            }

            if (log != null) log("Installation completed successfully.");
        }

        public static void Uninstall(string installDirHint, bool removeSavedSettings, Action<string> log)
        {
            StopRunningInstances(log);

            string installDir = installDirHint;
            if (string.IsNullOrEmpty(installDir))
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(UninstallRegKey, false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("InstallLocation");
                        if (val != null) installDir = val.ToString();
                    }
                }
            }
            if (string.IsNullOrEmpty(installDir))
            {
                installDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            }

            // Remove shortcuts
            TryDeleteFile(GetStartMenuShortcutPath(), log, "Removing Start Menu shortcut...");
            TryDeleteFile(GetDesktopShortcutPath(), log, "Removing Desktop shortcut...");

            // Remove Run key
            try
            {
                using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(RunRegKey, true))
                {
                    if (runKey != null && runKey.GetValue(RunValueName) != null)
                    {
                        if (log != null) log("Removing Windows startup entry...");
                        runKey.DeleteValue(RunValueName, false);
                    }
                }
            }
            catch
            {
                // Ignore registry error
            }

            // Remove Uninstall registry entry
            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(UninstallRegKey, false);
            }
            catch
            {
                // Ignore registry error
            }

            if (!string.IsNullOrEmpty(installDir) && Directory.Exists(installDir))
            {
                TryDeleteFile(Path.Combine(installDir, ExeName), log, "Removing application executable...");
                TryDeleteFile(Path.Combine(installDir, "README.md"), null, null);
            }

            if (removeSavedSettings)
            {
                string settingsDir = GetSavedSettingsDir();
                if (Directory.Exists(settingsDir))
                {
                    if (log != null) log("Removing saved settings...");
                    try { Directory.Delete(settingsDir, true); } catch { }
                }
            }

            // Schedule self-deletion if running from Uninstall.exe inside installDir
            string selfPath = Assembly.GetExecutingAssembly().Location;
            if (!string.IsNullOrEmpty(installDir) &&
                selfPath.StartsWith(installDir, StringComparison.OrdinalIgnoreCase))
            {
                ScheduleSelfCleanup(installDir, selfPath);
            }
            else if (!string.IsNullOrEmpty(installDir) && Directory.Exists(installDir))
            {
                TryDeleteFile(Path.Combine(installDir, UninstallExeName), null, null);
                try { Directory.Delete(installDir, false); } catch { }
            }

            if (log != null) log("Uninstall completed.");
        }

        private static void ScheduleSelfCleanup(string installDir, string selfPath)
        {
            try
            {
                string cmd = "/c ping 127.0.0.1 -n 3 > nul & del /f /q \"" + selfPath + "\" & rmdir \"" + installDir + "\"";
                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = cmd,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
            }
            catch
            {
                // Ignore cleanup launch errors
            }
        }

        private static void TryDeleteFile(string path, Action<string> log, string msg)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            if (log != null && !string.IsNullOrEmpty(msg)) log(msg);
            try { File.Delete(path); } catch { }
        }

        private static bool HasEmbeddedResource(string resourceName)
        {
            var asm = Assembly.GetExecutingAssembly();
            return asm.GetManifestResourceInfo(resourceName) != null;
        }

        private static void ExtractEmbeddedResource(string resourceName, string outputPath)
        {
            var asm = Assembly.GetExecutingAssembly();
            using (Stream stream = asm.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException("Embedded resource not found: " + resourceName);
                }
                using (var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.CopyTo(fs);
                }
            }
        }

        private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string description, string arguments)
        {
            string dir = Path.GetDirectoryName(shortcutPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;

            object shell = Activator.CreateInstance(shellType);
            try
            {
                object shortcut = shellType.InvokeMember(
                    "CreateShortcut",
                    BindingFlags.InvokeMethod,
                    null,
                    shell,
                    new object[] { shortcutPath });

                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description });
                if (!string.IsNullOrEmpty(arguments))
                {
                    scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { arguments });
                }
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
            }
            finally
            {
                System.Runtime.InteropServices.Marshal.ReleaseComObject(shell);
            }
        }
    }
}
