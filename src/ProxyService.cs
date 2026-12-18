using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace AntigravityProxySetup
{
    public static class ProxyService
    {
        private const string InternetSettingsSubKey = @"Software\Microsoft\Windows\CurrentVersion\Internet Settings";
        private const int INTERNET_OPTION_SETTINGS_CHANGED = 39;
        private const int INTERNET_OPTION_REFRESH = 37;

        public static readonly int[] CommonPorts = new[]
        {
            7890, 7897, 7891, 10809, 10808, 1080, 1081, 8080, 8888, 20171, 2080
        };

        [DllImport("wininet.dll", SetLastError = true)]
        private static extern bool InternetSetOption(IntPtr hInternet, int dwOption, IntPtr lpBuffer, int dwBufferLength);

        public static ProxyEndpoint ParseProxyEndpoint(string proxyServer)
        {
            var result = new ProxyEndpoint
            {
                Host = "",
                Port = 0,
                Normalized = "",
                Raw = proxyServer ?? ""
            };
            if (string.IsNullOrWhiteSpace(proxyServer)) return result;

            string target = proxyServer.Trim();
            if (target.IndexOf('=') >= 0)
            {
                string chosen = "";
                string[] parts = target.Split(';');
                foreach (string part in parts)
                {
                    Match m = Regex.Match(part, @"^\s*(http|https)\s*=\s*(.+)$", RegexOptions.IgnoreCase);
                    if (m.Success)
                    {
                        chosen = m.Groups[2].Value.Trim();
                        if (string.Equals(m.Groups[1].Value, "http", StringComparison.OrdinalIgnoreCase))
                        {
                            break;
                        }
                    }
                }
                if (!string.IsNullOrEmpty(chosen))
                {
                    target = chosen;
                }
            }

            target = Regex.Replace(target, @"^(https?|socks5?)://", "", RegexOptions.IgnoreCase);
            target = target.TrimEnd('/');

            Match hostPort = Regex.Match(target, @"^(\[[^\]]+\]|[^:\s]+):(\d+)$");
            if (hostPort.Success)
            {
                int port;
                if (int.TryParse(hostPort.Groups[2].Value, out port) && port >= 1 && port <= 65535)
                {
                    result.Host = hostPort.Groups[1].Value;
                    result.Port = port;
                    result.Normalized = result.Host + ":" + port;
                }
            }
            return result;
        }

        public static ProxyEndpoint ResolveProxyInput(string rawInput)
        {
            if (string.IsNullOrWhiteSpace(rawInput)) return null;

            string s = Regex.Replace(rawInput.Trim(), @"^(https?|socks5?)://", "", RegexOptions.IgnoreCase);
            s = s.TrimEnd('/');

            if (Regex.IsMatch(s, @"^\d+$"))
            {
                int port;
                if (int.TryParse(s, out port) && port >= 1 && port <= 65535)
                {
                    return new ProxyEndpoint
                    {
                        Host = "127.0.0.1",
                        Port = port,
                        Normalized = "127.0.0.1:" + port,
                        Raw = rawInput
                    };
                }
                return null;
            }

            Match hostPort = Regex.Match(s, @"^(\[[^\]]+\]|[^:\s]+):(\d+)$");
            if (hostPort.Success)
            {
                int port;
                if (int.TryParse(hostPort.Groups[2].Value, out port) && port >= 1 && port <= 65535)
                {
                    string host = hostPort.Groups[1].Value;
                    return new ProxyEndpoint
                    {
                        Host = host,
                        Port = port,
                        Normalized = host + ":" + port,
                        Raw = rawInput
                    };
                }
            }

            return null;
        }

        public static async Task<TcpProbeResult> TestTcpPortAsync(string hostName, int portNum, int timeoutMs)
        {
            var probe = new TcpProbeResult { Reachable = false, ElapsedMs = 0 };
            if (string.IsNullOrWhiteSpace(hostName) || portNum < 1 || portNum > 65535)
            {
                return probe;
            }

            string probeHost = hostName.Trim('[', ']');
            var sw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                using (var client = new TcpClient())
                {
                    Task connectTask = client.ConnectAsync(probeHost, portNum);
                    Task completed = await Task.WhenAny(connectTask, Task.Delay(timeoutMs)).ConfigureAwait(false);
                    if (completed == connectTask && !connectTask.IsFaulted && client.Connected)
                    {
                        sw.Stop();
                        probe.Reachable = true;
                        probe.ElapsedMs = sw.ElapsedMilliseconds;
                    }
                }
            }
            catch
            {
                probe.Reachable = false;
            }
            return probe;
        }

        public static async Task<SystemProxyStatus> GetSystemProxyStatusAsync()
        {
            var status = new SystemProxyStatus
            {
                Enabled = false,
                RawProxyServer = "",
                AutoConfigUrl = "",
                ParsedEndpoint = new ProxyEndpoint { Host = "", Port = 0, Normalized = "", Raw = "" },
                Probe = new TcpProbeResult { Reachable = false, ElapsedMs = 0 }
            };

            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(InternetSettingsSubKey, false))
                {
                    if (key != null)
                    {
                        object enObj = key.GetValue("ProxyEnable");
                        if (enObj != null)
                        {
                            int enVal;
                            if (int.TryParse(enObj.ToString(), out enVal))
                            {
                                status.Enabled = (enVal == 1);
                            }
                        }
                        status.RawProxyServer = Convert.ToString(key.GetValue("ProxyServer")) ?? "";
                        status.AutoConfigUrl = Convert.ToString(key.GetValue("AutoConfigURL")) ?? "";
                    }
                }
            }
            catch
            {
            }

            status.ParsedEndpoint = ParseProxyEndpoint(status.RawProxyServer);
            if (status.Enabled && status.ParsedEndpoint.IsValid)
            {
                status.Probe = await TestTcpPortAsync(status.ParsedEndpoint.Host, status.ParsedEndpoint.Port, 500).ConfigureAwait(false);
            }

            return status;
        }

        public static async Task<List<int>> ScanCommonPortsAsync()
        {
            var tasks = new List<Task<KeyValuePair<int, bool>>>();
            foreach (int port in CommonPorts)
            {
                int p = port;
                tasks.Add(Task.Run(async delegate
                {
                    TcpProbeResult r = await TestTcpPortAsync("127.0.0.1", p, 250).ConfigureAwait(false);
                    return new KeyValuePair<int, bool>(p, r.Reachable);
                }));
            }

            KeyValuePair<int, bool>[] results = await Task.WhenAll(tasks).ConfigureAwait(false);
            var listening = new List<int>();
            foreach (KeyValuePair<int, bool> kv in results)
            {
                if (kv.Value) listening.Add(kv.Key);
            }
            return listening;
        }

        public static void SetSystemProxy(ProxyEndpoint endpoint)
        {
            if (endpoint == null || !endpoint.IsValid)
            {
                throw new ArgumentException("Invalid proxy endpoint.");
            }

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(InternetSettingsSubKey))
            {
                if (key == null)
                {
                    throw new InvalidOperationException("Unable to open Internet Settings registry key.");
                }
                key.SetValue("ProxyEnable", 1, RegistryValueKind.DWord);
                key.SetValue("ProxyServer", endpoint.Normalized, RegistryValueKind.String);
            }

            try
            {
                InternetSetOption(IntPtr.Zero, INTERNET_OPTION_SETTINGS_CHANGED, IntPtr.Zero, 0);
                InternetSetOption(IntPtr.Zero, INTERNET_OPTION_REFRESH, IntPtr.Zero, 0);
            }
            catch
            {
            }
        }
    }
}
