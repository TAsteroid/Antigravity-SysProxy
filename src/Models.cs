using System;
using System.Collections.Generic;
using System.IO;

namespace AntigravityProxySetup
{
    public enum AppId
    {
        Antigravity,
        Gemini
    }

    public enum ProxyMode
    {
        System,
        Dedicated
    }

    public enum ShortcutConfigState
    {
        Missing,
        Original,
        ProxySystem,
        ProxyDedicated
    }

    public sealed class AppSpec
    {
        public AppId Id { get; private set; }
        public string DisplayNameEn { get; private set; }
        public string DisplayNameZh { get; private set; }
        public string ExeName { get; private set; }
        public string ProcessName { get; private set; }
        public string ShortcutName { get; private set; }
        public string ShortcutDescription { get; private set; }
        public string VbsSubDir { get; private set; }
        public string DefaultExeRel { get; private set; }
        public bool SyncVscodeSettings { get; private set; }
        public bool CheckAntigravityExtras { get; private set; }
        public bool PreferParentStub { get; private set; }
        public bool EnableGeminiNativeProxyResolver { get; private set; }
        public Func<string, bool> UninstallNameMatcher { get; private set; }
        public string[] CommonPaths { get; private set; }

        public string GetDisplayName(bool isZh)
        {
            return isZh ? DisplayNameZh : DisplayNameEn;
        }

        public static AppSpec CreateAntigravity()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) ?? "";
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) ?? "";
            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) ?? "";

            return new AppSpec
            {
                Id = AppId.Antigravity,
                DisplayNameEn = "Antigravity",
                DisplayNameZh = "Antigravity",
                ExeName = "Antigravity.exe",
                ProcessName = "Antigravity",
                ShortcutName = "Antigravity.lnk",
                ShortcutDescription = "Antigravity",
                VbsSubDir = "Antigravity",
                DefaultExeRel = @"Programs\antigravity\Antigravity.exe",
                SyncVscodeSettings = true,
                CheckAntigravityExtras = true,
                PreferParentStub = false,
                EnableGeminiNativeProxyResolver = false,
                UninstallNameMatcher = delegate(string displayName)
                {
                    return !string.IsNullOrEmpty(displayName) &&
                           displayName.IndexOf("Antigravity", StringComparison.OrdinalIgnoreCase) >= 0;
                },
                CommonPaths = new[]
                {
                    SafeCombine(localAppData, @"Programs\antigravity\Antigravity.exe"),
                    SafeCombine(programFiles, @"Antigravity\Antigravity.exe"),
                    SafeCombine(programFilesX86, @"Antigravity\Antigravity.exe"),
                    SafeCombine(localAppData, @"Antigravity\Antigravity.exe")
                }
            };
        }

        public static AppSpec CreateGemini()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) ?? "";
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) ?? "";
            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) ?? "";

            return new AppSpec
            {
                Id = AppId.Gemini,
                DisplayNameEn = "Gemini Desktop",
                DisplayNameZh = "Gemini 桌面端",
                ExeName = "Gemini.exe",
                ProcessName = "Gemini",
                ShortcutName = "Gemini.lnk",
                ShortcutDescription = "Gemini",
                VbsSubDir = "gemini",
                DefaultExeRel = @"Google\Gemini\Gemini.exe",
                SyncVscodeSettings = false,
                CheckAntigravityExtras = false,
                PreferParentStub = true,
                EnableGeminiNativeProxyResolver = true,
                UninstallNameMatcher = delegate(string displayName)
                {
                    if (string.IsNullOrEmpty(displayName)) return false;
                    return string.Equals(displayName, "Gemini", StringComparison.OrdinalIgnoreCase) ||
                           displayName.StartsWith("Gemini ", StringComparison.OrdinalIgnoreCase) ||
                           displayName.IndexOf("Google Gemini", StringComparison.OrdinalIgnoreCase) >= 0;
                },
                CommonPaths = new[]
                {
                    SafeCombine(localAppData, @"Google\Gemini\Gemini.exe"),
                    SafeCombine(localAppData, @"Programs\Gemini\Gemini.exe"),
                    SafeCombine(programFiles, @"Google\Gemini\Gemini.exe"),
                    SafeCombine(programFiles, @"Gemini\Gemini.exe"),
                    SafeCombine(programFilesX86, @"Google\Gemini\Gemini.exe"),
                    SafeCombine(localAppData, @"Gemini\Gemini.exe")
                }
            };
        }

        private static string SafeCombine(string root, string rel)
        {
            if (string.IsNullOrWhiteSpace(root)) return "";
            return Path.Combine(root, rel);
        }
    }

    public sealed class ProxyEndpoint
    {
        public string Host { get; set; }
        public int Port { get; set; }
        public string Normalized { get; set; }
        public string Raw { get; set; }

        public bool IsValid
        {
            get { return !string.IsNullOrWhiteSpace(Host) && Port >= 1 && Port <= 65535; }
        }
    }

    public sealed class TcpProbeResult
    {
        public bool Reachable { get; set; }
        public long ElapsedMs { get; set; }
    }

    public sealed class SystemProxyStatus
    {
        public bool Enabled { get; set; }
        public string RawProxyServer { get; set; }
        public string AutoConfigUrl { get; set; }
        public ProxyEndpoint ParsedEndpoint { get; set; }
        public TcpProbeResult Probe { get; set; }
    }

    public sealed class AppDetectionResult
    {
        public AppSpec Spec { get; set; }
        public string ExePath { get; set; }
        public ShortcutConfigState ShortcutState { get; set; }
        public string ExistingDedicatedProxy { get; set; }
        public string ExistingLaunchArgs { get; set; }
        public bool HasBackupShortcut { get; set; }
        public bool HasVbsLauncher { get; set; }
        public bool HasNativeProxyResolverEnabled { get; set; }
        public bool CanRestore
        {
            get
            {
                return HasBackupShortcut ||
                       HasVbsLauncher ||
                       HasNativeProxyResolverEnabled ||
                       ShortcutState == ShortcutConfigState.ProxySystem ||
                       ShortcutState == ShortcutConfigState.ProxyDedicated;
            }
        }
    }

    public sealed class ApplyRequest
    {
        public AppSpec Spec { get; set; }
        public string ExePath { get; set; }
        public ProxyMode Mode { get; set; }
        public string DedicatedProxy { get; set; }
        public bool PreserveArgs { get; set; }
        public string ExtraArgs { get; set; }
    }

    public sealed class ApplyResult
    {
        public AppSpec Spec { get; set; }
        public string ExePath { get; set; }
        public string VbsPath { get; set; }
        public string ExtraArgs { get; set; }
        public string StartMenuLnk { get; set; }
        public string DesktopLnk { get; set; }
        public bool CreatedBackup { get; set; }
        public bool EnabledNativeProxyResolver { get; set; }
    }

    public sealed class RestoreResult
    {
        public AppSpec Spec { get; set; }
        public List<string> Actions { get; private set; }

        public RestoreResult()
        {
            Actions = new List<string>();
        }
    }
}
