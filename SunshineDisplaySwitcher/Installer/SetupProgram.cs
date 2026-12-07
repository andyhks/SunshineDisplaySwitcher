using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace SunshineDisplaySwitcherSetup
{
    internal static class SetupProgram
    {
        [STAThread]
        private static int Main(string[] args)
        {
            bool uninstall = false;
            bool silent = false;
            bool noLaunch = false;
            bool removeSettings = false;
            string customDir = null;

            string exeName = Path.GetFileName(Assembly.GetExecutingAssembly().Location);
            if (string.Equals(exeName, SetupCore.UninstallExeName, StringComparison.OrdinalIgnoreCase))
            {
                uninstall = true;
            }

            if (args != null)
            {
                foreach (string arg in args)
                {
                    if (string.Equals(arg, "--uninstall", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(arg, "/uninstall", StringComparison.OrdinalIgnoreCase))
                    {
                        uninstall = true;
                    }
                    else if (string.Equals(arg, "--silent", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(arg, "/S", StringComparison.OrdinalIgnoreCase))
                    {
                        silent = true;
                    }
                    else if (string.Equals(arg, "--no-launch", StringComparison.OrdinalIgnoreCase))
                    {
                        noLaunch = true;
                    }
                    else if (string.Equals(arg, "--remove-settings", StringComparison.OrdinalIgnoreCase))
                    {
                        removeSettings = true;
                    }
                    else if (arg.StartsWith("--dir=", StringComparison.OrdinalIgnoreCase))
                    {
                        customDir = arg.Substring(6).Trim('"');
                    }
                }
            }

            if (silent)
            {
                try
                {
                    if (uninstall)
                    {
                        SetupCore.Uninstall(customDir, removeSettings, null);
                    }
                    else
                    {
                        string dir = string.IsNullOrEmpty(customDir)
                            ? SetupCore.GetDefaultInstallDir()
                            : customDir;
                        SetupCore.Install(dir, true, true, true, !noLaunch, null);
                    }
                    return 0;
                }
                catch
                {
                    return 1;
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm(uninstall));
            return 0;
        }
    }
}
