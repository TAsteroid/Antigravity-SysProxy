using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace AntigravityProxySetup
{
    public sealed class ShortcutInfo
    {
        public string TargetPath { get; set; }
        public string Arguments { get; set; }
        public string WorkingDirectory { get; set; }
        public string IconLocation { get; set; }
        public string Description { get; set; }
    }

    public static class ShortcutManager
    {
        public const string GeminiAppRegSubKey = @"Software\Google\GeminiApp";
        public const string GeminiProxyResolverValueName = "EnableProxyResolver";

        public static bool IsGeminiNativeProxyResolverEnabled(string subKeyPath = GeminiAppRegSubKey)
        {
            if (string.IsNullOrWhiteSpace(subKeyPath)) return false;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(subKeyPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(GeminiProxyResolverValueName);
                    if (val == null) return false;
                    return Convert.ToInt32(val) != 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public static void EnableGeminiNativeProxyResolver(string subKeyPath = GeminiAppRegSubKey)
        {
            if (string.IsNullOrWhiteSpace(subKeyPath)) return;
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(subKeyPath))
            {
                if (key == null)
                {
                    throw new InvalidOperationException(@"Failed to open HKCU\" + subKeyPath);
                }
                key.SetValue(GeminiProxyResolverValueName, 1, RegistryValueKind.DWord);
            }
        }

        public static bool ClearGeminiNativeProxyResolver(string subKeyPath = GeminiAppRegSubKey)
        {
            if (string.IsNullOrWhiteSpace(subKeyPath)) return false;
            bool removed = false;
            bool shouldDeleteEmptyKey = false;
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(subKeyPath, true))
            {
                if (key == null) return false;
                if (key.GetValue(GeminiProxyResolverValueName) != null)
                {
                    key.DeleteValue(GeminiProxyResolverValueName, false);
                    removed = true;
                }
                if (removed && key.ValueCount == 0 && key.SubKeyCount == 0)
                {
                    shouldDeleteEmptyKey = true;
                }
            }
            if (shouldDeleteEmptyKey)
            {
                try { Registry.CurrentUser.DeleteSubKey(subKeyPath, false); } catch { }
            }
            return removed;
        }

        public static string GetStartMenuProgramsDir()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(appData)) return "";
            return Path.Combine(appData, @"Microsoft\Windows\Start Menu\Programs");
        }

        public static string GetDesktopDir()
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (!string.IsNullOrWhiteSpace(desktop)) return desktop;
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return string.IsNullOrWhiteSpace(profile) ? "" : Path.Combine(profile, "Desktop");
        }

        public static string GetWScriptExePath()
        {
            string sysDir = Environment.GetFolderPath(Environment.SpecialFolder.System);
            if (!string.IsNullOrWhiteSpace(sysDir))
            {
                return Path.Combine(sysDir, "wscript.exe");
            }
            return @"C:\Windows\System32\wscript.exe";
        }

        public static ShortcutInfo ReadShortcut(string lnkPath)
        {
            if (string.IsNullOrWhiteSpace(lnkPath) ||
                !lnkPath.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ||
                !File.Exists(lnkPath))
            {
                return null;
            }

            object shellObj = null;
            object scObj = null;
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return null;
                shellObj = Activator.CreateInstance(shellType);
                dynamic shell = shellObj;
                scObj = shell.CreateShortcut(lnkPath);
                dynamic sc = scObj;
                return new ShortcutInfo
                {
                    TargetPath = Convert.ToString(sc.TargetPath) ?? "",
                    Arguments = Convert.ToString(sc.Arguments) ?? "",
                    WorkingDirectory = Convert.ToString(sc.WorkingDirectory) ?? "",
                    IconLocation = Convert.ToString(sc.IconLocation) ?? "",
                    Description = Convert.ToString(sc.Description) ?? ""
                };
            }
            catch
            {
                return null;
            }
            finally
            {
                ReleaseCom(scObj);
                ReleaseCom(shellObj);
            }
        }

        public static void WriteShortcut(string lnkPath, ShortcutInfo info)
        {
            string dir = Path.GetDirectoryName(lnkPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            object shellObj = null;
            object scObj = null;
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null)
                {
                    throw new InvalidOperationException("WScript.Shell COM object is unavailable.");
                }
                shellObj = Activator.CreateInstance(shellType);
                dynamic shell = shellObj;
                scObj = shell.CreateShortcut(lnkPath);
                dynamic sc = scObj;
                sc.TargetPath = info.TargetPath ?? "";
                sc.Arguments = info.Arguments ?? "";
                sc.WorkingDirectory = info.WorkingDirectory ?? "";
                sc.IconLocation = info.IconLocation ?? "";
                sc.Description = info.Description ?? "";
                sc.Save();
            }
            finally
            {
                ReleaseCom(scObj);
                ReleaseCom(shellObj);
            }
        }

        public static ApplyResult ApplyForApp(ApplyRequest request)
        {
            AppSpec spec = request.Spec;
            string exe = AppDetector.NormalizeDetectedExePath(request.ExePath, spec);
            if (string.IsNullOrWhiteSpace(exe))
            {
                throw new FileNotFoundException("Executable not found for " + spec.DisplayNameEn + ": " + request.ExePath);
            }

            string appDir = Path.GetDirectoryName(exe) ?? "";
            string dedicated = (request.Mode == ProxyMode.Dedicated) ? (request.DedicatedProxy ?? "") : "";
            string vbsPath = VbsGenerator.WriteVbsFile(spec, exe, dedicated);

            string startMenuDir = GetStartMenuProgramsDir();
            if (!string.IsNullOrEmpty(startMenuDir) && !Directory.Exists(startMenuDir))
            {
                Directory.CreateDirectory(startMenuDir);
            }
            string desktopDir = GetDesktopDir();
            string startMenuLnk = Path.Combine(startMenuDir, spec.ShortcutName);
            string desktopLnk = Path.Combine(desktopDir, spec.ShortcutName);

            bool createdBackup = false;
            string bakPath = startMenuLnk + ".bak";
            if (File.Exists(startMenuLnk) && !File.Exists(bakPath))
            {
                File.Copy(startMenuLnk, bakPath, false);
                createdBackup = true;
            }

            var argChunks = new List<string>();
            if (!string.IsNullOrWhiteSpace(request.ExtraArgs))
            {
                argChunks.Add(request.ExtraArgs);
            }

            if (request.PreserveArgs)
            {
                foreach (string existingPath in new[] { startMenuLnk, desktopLnk })
                {
                    ShortcutInfo existing = ReadShortcut(existingPath);
                    if (existing != null)
                    {
                        string extracted = LaunchArgsHelper.ExtractCustomLaunchArgs(existing.TargetPath, existing.Arguments, spec.ExeName);
                        if (!string.IsNullOrEmpty(extracted))
                        {
                            argChunks.Add(extracted);
                        }
                    }
                }

                if (spec.CheckAntigravityExtras)
                {
                    argChunks.AddRange(LaunchArgsHelper.CollectAntigravityExtraChunks());
                }
            }

            string mergedArgs = LaunchArgsHelper.MergeLaunchArgs(argChunks);
            string finalShortcutArgs = string.IsNullOrEmpty(mergedArgs)
                ? "\"" + vbsPath + "\""
                : "\"" + vbsPath + "\" " + mergedArgs;

            string wscriptExe = GetWScriptExePath();
            var scInfo = new ShortcutInfo
            {
                TargetPath = wscriptExe,
                Arguments = finalShortcutArgs,
                WorkingDirectory = appDir,
                IconLocation = exe + ",0",
                Description = spec.ShortcutDescription
            };

            WriteShortcut(startMenuLnk, scInfo);
            if (!string.IsNullOrWhiteSpace(desktopDir))
            {
                WriteShortcut(desktopLnk, scInfo);
            }

            bool enabledNativeProxyResolver = false;
            if (spec.EnableGeminiNativeProxyResolver)
            {
                EnableGeminiNativeProxyResolver();
                enabledNativeProxyResolver = true;
            }

            return new ApplyResult
            {
                Spec = spec,
                ExePath = exe,
                VbsPath = vbsPath,
                ExtraArgs = mergedArgs,
                StartMenuLnk = startMenuLnk,
                DesktopLnk = desktopLnk,
                CreatedBackup = createdBackup,
                EnabledNativeProxyResolver = enabledNativeProxyResolver
            };
        }

        public static RestoreResult RestoreForApp(AppSpec spec, bool isZh)
        {
            var res = new RestoreResult { Spec = spec };
            string startMenuDir = GetStartMenuProgramsDir();
            string desktopDir = GetDesktopDir();
            string startLnk = string.IsNullOrEmpty(startMenuDir) ? "" : Path.Combine(startMenuDir, spec.ShortcutName);
            string startBak = string.IsNullOrEmpty(startLnk) ? "" : startLnk + ".bak";
            string desktopLnk = string.IsNullOrEmpty(desktopDir) ? "" : Path.Combine(desktopDir, spec.ShortcutName);
            string vbsPath = VbsGenerator.GetVbsPath(spec);

            if (!string.IsNullOrEmpty(startBak) && File.Exists(startBak))
            {
                if (File.Exists(startLnk)) File.Delete(startLnk);
                File.Move(startBak, startLnk);
                res.Actions.Add(isZh
                    ? "已从备份还原开始菜单快捷方式：" + startLnk
                    : "Restored Start Menu shortcut from backup: " + startLnk);
            }
            else if (!string.IsNullOrEmpty(startLnk) && File.Exists(startLnk) && IsProxyShortcut(startLnk))
            {
                File.Delete(startLnk);
                res.Actions.Add(isZh
                    ? "已删除代理版开始菜单快捷方式（无 .bak 备份）：" + startLnk
                    : "Removed proxy Start Menu shortcut (no .bak found): " + startLnk);
            }

            if (!string.IsNullOrEmpty(desktopLnk) && File.Exists(desktopLnk) && IsProxyShortcut(desktopLnk))
            {
                File.Delete(desktopLnk);
                res.Actions.Add(isZh
                    ? "已删除代理版桌面快捷方式：" + desktopLnk
                    : "Removed proxy Desktop shortcut: " + desktopLnk);
            }

            if (!string.IsNullOrEmpty(vbsPath) && File.Exists(vbsPath))
            {
                File.Delete(vbsPath);
                res.Actions.Add(isZh
                    ? "已删除启动脚本：" + vbsPath
                    : "Removed launcher script: " + vbsPath);
            }

            if (spec.EnableGeminiNativeProxyResolver && ClearGeminiNativeProxyResolver())
            {
                res.Actions.Add(isZh
                    ? @"已清理 Gemini 原生代理解析器注册表项：HKCU\Software\Google\GeminiApp\EnableProxyResolver"
                    : @"Removed Gemini native proxy resolver registry value: HKCU\Software\Google\GeminiApp\EnableProxyResolver");
            }

            if (res.Actions.Count == 0)
            {
                res.Actions.Add(isZh
                    ? "未检测到需要还原的代理配置。"
                    : "No proxy launcher files or shortcuts found to restore.");
            }

            return res;
        }

        public static string StripProxyShortcutExtraArgs(string rawArguments, string fallbackVbsPath)
        {
            if (!string.IsNullOrWhiteSpace(rawArguments))
            {
                System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(
                    rawArguments,
                    @"^\s*(""[^""]*launch-with-sysproxy\.vbs""|[^\s""]*launch-with-sysproxy\.vbs)",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (m.Success)
                {
                    return m.Groups[1].Value;
                }
            }
            return string.IsNullOrWhiteSpace(fallbackVbsPath) ? "" : "\"" + fallbackVbsPath + "\"";
        }

        public static RestoreResult ResetLaunchArgsForApp(AppSpec spec, bool isZh)
        {
            var res = new RestoreResult { Spec = spec };
            string startMenuDir = GetStartMenuProgramsDir();
            string desktopDir = GetDesktopDir();
            string startLnk = string.IsNullOrEmpty(startMenuDir) ? "" : Path.Combine(startMenuDir, spec.ShortcutName);
            string desktopLnk = string.IsNullOrEmpty(desktopDir) ? "" : Path.Combine(desktopDir, spec.ShortcutName);
            string vbsPath = VbsGenerator.GetVbsPath(spec);

            foreach (string lnk in new[] { startLnk, desktopLnk })
            {
                if (string.IsNullOrEmpty(lnk) || !File.Exists(lnk)) continue;
                ShortcutInfo info = ReadShortcut(lnk);
                if (info == null) continue;

                string extracted = LaunchArgsHelper.ExtractCustomLaunchArgs(info.TargetPath, info.Arguments, spec.ExeName);
                if (string.IsNullOrEmpty(extracted)) continue;

                if (IsProxyShortcut(lnk))
                {
                    info.Arguments = StripProxyShortcutExtraArgs(info.Arguments, vbsPath);
                    WriteShortcut(lnk, info);
                    res.Actions.Add(isZh
                        ? "已清除代理快捷方式的附加启动参数（代理配置不变）：" + lnk
                        : "Cleared extra launch flags on proxy shortcut (proxy kept): " + lnk);
                }
                else if (!string.IsNullOrEmpty(info.TargetPath) &&
                         info.TargetPath.EndsWith(@"\" + spec.ExeName, StringComparison.OrdinalIgnoreCase))
                {
                    info.Arguments = "";
                    WriteShortcut(lnk, info);
                    res.Actions.Add(isZh
                        ? "已清除快捷方式的附加启动参数：" + lnk
                        : "Cleared extra launch flags on shortcut: " + lnk);
                }
            }

            if (res.Actions.Count == 0)
            {
                res.Actions.Add(isZh
                    ? "快捷方式上没有需要清除的附加启动参数。"
                    : "No extra launch flags found on shortcuts.");
            }

            return res;
        }

        public static bool IsProxyShortcut(string lnkPath)
        {
            ShortcutInfo info = ReadShortcut(lnkPath);
            if (info == null) return false;
            string leaf = string.IsNullOrEmpty(info.TargetPath) ? "" : Path.GetFileName(info.TargetPath.Trim().Trim('"'));
            return (string.Equals(leaf, "wscript.exe", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(leaf, "cscript.exe", StringComparison.OrdinalIgnoreCase)) &&
                   !string.IsNullOrEmpty(info.Arguments) &&
                   info.Arguments.IndexOf("launch-with-sysproxy.vbs", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void ReleaseCom(object obj)
        {
            if (obj != null && Marshal.IsComObject(obj))
            {
                try { Marshal.FinalReleaseComObject(obj); } catch { }
            }
        }
    }
}
