using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace AntigravityProxySetup
{
    public static class AppDetector
    {
        private static readonly Regex VersionDirRegex = new Regex(@"^app-[0-9]", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex DedicatedProxyConstRegex = new Regex(@"^\s*Const\s+DEDICATED_PROXY\s*=\s*""([^""]*)""", RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled);

        public static string NormalizeDetectedExePath(string candidatePath, AppSpec spec)
        {
            if (string.IsNullOrWhiteSpace(candidatePath)) return null;
            string cleaned = candidatePath.Trim().Trim('"');
            try
            {
                if (Directory.Exists(cleaned) && spec != null)
                {
                    cleaned = Path.Combine(cleaned, spec.ExeName);
                }
                if (!File.Exists(cleaned)) return null;
                string full = Path.GetFullPath(cleaned);

                if (spec != null && spec.PreferParentStub)
                {
                    string dir = Path.GetDirectoryName(full);
                    if (!string.IsNullOrEmpty(dir))
                    {
                        string dirLeaf = Path.GetFileName(dir);
                        if (!string.IsNullOrEmpty(dirLeaf) && VersionDirRegex.IsMatch(dirLeaf))
                        {
                            string parentDir = Path.GetDirectoryName(dir);
                            if (!string.IsNullOrEmpty(parentDir))
                            {
                                string parentStub = Path.Combine(parentDir, spec.ExeName);
                                if (File.Exists(parentStub))
                                {
                                    return Path.GetFullPath(parentStub);
                                }
                            }
                        }
                    }
                }
                return full;
            }
            catch
            {
                return null;
            }
        }

        public static AppDetectionResult DetectApp(AppSpec spec)
        {
            var result = new AppDetectionResult
            {
                Spec = spec,
                ExePath = FindAppExe(spec),
                ShortcutState = ShortcutConfigState.Missing,
                ExistingDedicatedProxy = "",
                HasBackupShortcut = false,
                HasVbsLauncher = false,
                HasNativeProxyResolverEnabled = spec.EnableGeminiNativeProxyResolver && ShortcutManager.IsGeminiNativeProxyResolverEnabled()
            };

            string startMenuDir = ShortcutManager.GetStartMenuProgramsDir();
            string desktopDir = ShortcutManager.GetDesktopDir();
            string startLnk = string.IsNullOrEmpty(startMenuDir) ? "" : Path.Combine(startMenuDir, spec.ShortcutName);
            string startBak = string.IsNullOrEmpty(startLnk) ? "" : startLnk + ".bak";
            string desktopLnk = string.IsNullOrEmpty(desktopDir) ? "" : Path.Combine(desktopDir, spec.ShortcutName);
            string vbsPath = VbsGenerator.GetVbsPath(spec);

            try { result.HasBackupShortcut = !string.IsNullOrEmpty(startBak) && File.Exists(startBak); } catch { }
            try { result.HasVbsLauncher = !string.IsNullOrEmpty(vbsPath) && File.Exists(vbsPath); } catch { }

            string dedicated = "";
            if (result.HasVbsLauncher)
            {
                try
                {
                    string vbsText = File.ReadAllText(vbsPath);
                    Match m = DedicatedProxyConstRegex.Match(vbsText);
                    if (m.Success)
                    {
                        dedicated = m.Groups[1].Value.Trim();
                    }
                }
                catch
                {
                }
            }
            result.ExistingDedicatedProxy = dedicated;

            bool anyShortcutExists = false;
            bool pointsToVbs = false;
            var existingArgChunks = new List<string>();
            foreach (string lnk in new[] { startLnk, desktopLnk })
            {
                if (string.IsNullOrEmpty(lnk)) continue;
                try
                {
                    if (!File.Exists(lnk)) continue;
                    anyShortcutExists = true;
                    ShortcutInfo info = ShortcutManager.ReadShortcut(lnk);
                    if (info != null)
                    {
                        string extracted = LaunchArgsHelper.ExtractCustomLaunchArgs(info.TargetPath, info.Arguments, spec.ExeName);
                        if (!string.IsNullOrEmpty(extracted))
                        {
                            existingArgChunks.Add(extracted);
                        }
                        string leaf = string.IsNullOrEmpty(info.TargetPath) ? "" : Path.GetFileName(info.TargetPath.Trim().Trim('"'));
                        if ((string.Equals(leaf, "wscript.exe", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(leaf, "cscript.exe", StringComparison.OrdinalIgnoreCase)) &&
                            !string.IsNullOrEmpty(info.Arguments) &&
                            info.Arguments.IndexOf("launch-with-sysproxy.vbs", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            pointsToVbs = true;
                        }
                    }
                }
                catch
                {
                }
            }
            result.ExistingLaunchArgs = LaunchArgsHelper.MergeLaunchArgs(existingArgChunks);

            if (pointsToVbs)
            {
                result.ShortcutState = string.IsNullOrEmpty(dedicated)
                    ? ShortcutConfigState.ProxySystem
                    : ShortcutConfigState.ProxyDedicated;
            }
            else if (anyShortcutExists)
            {
                result.ShortcutState = ShortcutConfigState.Original;
            }
            else
            {
                result.ShortcutState = ShortcutConfigState.Missing;
            }

            return result;
        }

        public static string FindAppExe(AppSpec spec)
        {
            string exeName = spec.ExeName;

            // 1. Existing shortcuts
            string startMenuDir = ShortcutManager.GetStartMenuProgramsDir();
            string desktopDir = ShortcutManager.GetDesktopDir();
            var shortcuts = new List<string>();
            if (!string.IsNullOrEmpty(startMenuDir)) shortcuts.Add(Path.Combine(startMenuDir, spec.ShortcutName));
            if (!string.IsNullOrEmpty(desktopDir)) shortcuts.Add(Path.Combine(desktopDir, spec.ShortcutName));

            foreach (string lnkPath in shortcuts)
            {
                try
                {
                    if (!File.Exists(lnkPath)) continue;
                    ShortcutInfo info = ShortcutManager.ReadShortcut(lnkPath);
                    if (info != null && !string.IsNullOrEmpty(info.TargetPath) &&
                        info.TargetPath.EndsWith(@"\" + exeName, StringComparison.OrdinalIgnoreCase))
                    {
                        string norm = NormalizeDetectedExePath(info.TargetPath, spec);
                        if (!string.IsNullOrEmpty(norm)) return norm;
                    }
                }
                catch
                {
                }
            }

            // 2. Running process
            try
            {
                Process[] procs = Process.GetProcessesByName(spec.ProcessName);
                foreach (Process p in procs)
                {
                    try
                    {
                        string procPath = p.MainModule != null ? p.MainModule.FileName : null;
                        string norm = NormalizeDetectedExePath(procPath, spec);
                        if (!string.IsNullOrEmpty(norm)) return norm;
                    }
                    catch
                    {
                    }
                    finally
                    {
                        try { p.Dispose(); } catch { }
                    }
                }
            }
            catch
            {
            }

            // 3. Uninstall registry keys
            var roots = new[]
            {
                new KeyValuePair<RegistryKey, string>(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Uninstall"),
                new KeyValuePair<RegistryKey, string>(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"),
                new KeyValuePair<RegistryKey, string>(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall")
            };

            foreach (KeyValuePair<RegistryKey, string> root in roots)
            {
                try
                {
                    using (RegistryKey uninstallKey = root.Key.OpenSubKey(root.Value, false))
                    {
                        if (uninstallKey == null) continue;
                        foreach (string subName in uninstallKey.GetSubKeyNames())
                        {
                            try
                            {
                                using (RegistryKey entry = uninstallKey.OpenSubKey(subName, false))
                                {
                                    if (entry == null) continue;
                                    string displayName = Convert.ToString(entry.GetValue("DisplayName")) ?? "";
                                    if (!spec.UninstallNameMatcher(displayName)) continue;

                                    string installLoc = Convert.ToString(entry.GetValue("InstallLocation")) ?? "";
                                    if (!string.IsNullOrWhiteSpace(installLoc))
                                    {
                                        string cand = Path.Combine(installLoc.Trim().Trim('"'), exeName);
                                        string norm = NormalizeDetectedExePath(cand, spec);
                                        if (!string.IsNullOrEmpty(norm)) return norm;
                                    }

                                    string displayIcon = Convert.ToString(entry.GetValue("DisplayIcon")) ?? "";
                                    if (!string.IsNullOrWhiteSpace(displayIcon))
                                    {
                                        string iconPath = displayIcon.Split(',')[0].Trim().Trim('"');
                                        if (iconPath.EndsWith(@"\" + exeName, StringComparison.OrdinalIgnoreCase))
                                        {
                                            string norm = NormalizeDetectedExePath(iconPath, spec);
                                            if (!string.IsNullOrEmpty(norm)) return norm;
                                        }
                                    }
                                }
                            }
                            catch
                            {
                            }
                        }
                    }
                }
                catch
                {
                }
            }

            // 4. Common paths
            if (spec.CommonPaths != null)
            {
                foreach (string c in spec.CommonPaths)
                {
                    string norm = NormalizeDetectedExePath(c, spec);
                    if (!string.IsNullOrEmpty(norm)) return norm;
                }
            }

            // 5. PATH lookup
            try
            {
                string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
                foreach (string dir in pathEnv.Split(';'))
                {
                    if (string.IsNullOrWhiteSpace(dir)) continue;
                    string cand = Path.Combine(dir.Trim().Trim('"'), exeName);
                    string norm = NormalizeDetectedExePath(cand, spec);
                    if (!string.IsNullOrEmpty(norm)) return norm;
                }
            }
            catch
            {
            }

            return null;
        }
    }
}
