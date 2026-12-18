using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace AntigravityProxySetup
{
    public static class LaunchArgsHelper
    {
        private static readonly Regex TokenRegex = new Regex("(?:\"(?:\\\\.|[^\"\\\\])*\"|'[^']*'|\\S)+", RegexOptions.Compiled);
        private static readonly Regex VbsArgsRegex = new Regex(@"^\s*(?:""[^""]*launch-with-sysproxy\.vbs""|[^\s""]*launch-with-sysproxy\.vbs)\s*(.*)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex RemoteDebugFlagRegex = new Regex(@"^--remote-debugging-port(?:=|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex PurePortRegex = new Regex(@"^[""']?\d+[""']?$", RegexOptions.Compiled);
        private static readonly Regex UriRemoteDebugRegex = new Regex(@"(?:^|\s)(--remote-debugging-port(?:=\S+|\s+\d+)?)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string ExtractCustomLaunchArgs(string targetPath, string rawArguments, string exeName)
        {
            string leaf = "";
            if (!string.IsNullOrWhiteSpace(targetPath))
            {
                try
                {
                    leaf = Path.GetFileName(targetPath.Trim().Trim('"')) ?? "";
                }
                catch
                {
                    leaf = "";
                }
            }

            string argsText = rawArguments ?? "";
            if (!string.IsNullOrEmpty(exeName) && string.Equals(leaf, exeName, StringComparison.OrdinalIgnoreCase))
            {
                return argsText.Trim();
            }

            if (string.Equals(leaf, "wscript.exe", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(leaf, "cscript.exe", StringComparison.OrdinalIgnoreCase))
            {
                Match m = VbsArgsRegex.Match(argsText);
                if (m.Success)
                {
                    return m.Groups[1].Value.Trim();
                }
            }

            return "";
        }

        public static string MergeLaunchArgs(IEnumerable<string> argChunks)
        {
            var tokens = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool hasRemoteDebugPort = false;

            if (argChunks == null) return "";

            foreach (string chunk in argChunks)
            {
                if (string.IsNullOrWhiteSpace(chunk)) continue;
                MatchCollection matches = TokenRegex.Matches(chunk);
                for (int idx = 0; idx < matches.Count; idx++)
                {
                    string tok = matches[idx].Value;
                    if (string.IsNullOrEmpty(tok)) continue;

                    if (RemoteDebugFlagRegex.IsMatch(tok))
                    {
                        string normalized = tok;
                        if (string.Equals(tok, "--remote-debugging-port", StringComparison.OrdinalIgnoreCase) &&
                            idx + 1 < matches.Count)
                        {
                            string nextTok = matches[idx + 1].Value;
                            if (PurePortRegex.IsMatch(nextTok))
                            {
                                string portVal = nextTok.Trim('"', '\'');
                                normalized = "--remote-debugging-port=" + portVal;
                                idx++;
                            }
                        }

                        if (hasRemoteDebugPort) continue;
                        hasRemoteDebugPort = true;
                        if (seen.Add(normalized))
                        {
                            tokens.Add(normalized);
                        }
                        continue;
                    }

                    if (seen.Add(tok))
                    {
                        tokens.Add(tok);
                    }
                }
            }

            return string.Join(" ", tokens.ToArray());
        }

        public static List<string> CollectAntigravityExtraChunks()
        {
            var chunks = new List<string>();
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Classes\antigravity\shell\open\command", false))
                {
                    if (key != null)
                    {
                        string uriCmd = Convert.ToString(key.GetValue("")) ?? "";
                        Match m = UriRemoteDebugRegex.Match(uriCmd);
                        if (m.Success)
                        {
                            chunks.Add(m.Groups[1].Value);
                        }
                    }
                }
            }
            catch
            {
            }

            try
            {
                string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (!string.IsNullOrWhiteSpace(userProfile))
                {
                    string pluginDir = Path.Combine(userProfile, @".gemini\config\plugins\usage-monitor");
                    if (Directory.Exists(pluginDir))
                    {
                        chunks.Add("--remote-debugging-port=0");
                    }
                }
            }
            catch
            {
            }

            return chunks;
        }
    }
}
