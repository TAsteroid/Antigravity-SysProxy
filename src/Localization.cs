using System;
using System.Collections.Generic;
using System.Globalization;

namespace AntigravityProxySetup
{
    public static class Localization
    {
        public static bool IsZh { get; set; }

        static Localization()
        {
            IsZh = CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        }

        private static readonly Dictionary<string, string> Zh = new Dictionary<string, string>
        {
            { "WindowTitle", "Antigravity & Gemini 代理配置工具" },
            { "HeaderTitle", "Antigravity & Gemini 桌面端代理配置" },
            { "HeaderSubtitle", "自动检测应用与代理端口，无损生成启动器与快捷方式" },
            { "LangSwitch", "EN" },
            { "Rescan", "重新检测" },
            { "Scanning", "检测中..." },

            { "SectionApps", "1. 应用设置与独立还原" },
            { "Browse", "浏览..." },
            { "AppRestoreBtn", "还原此应用" },
            { "PathPlaceholder", "未检测到，可点击浏览手动选择主程序..." },
            { "BadgeDetected", "已检测到" },
            { "BadgeNotFound", "未检测到" },
            { "BadgeProxySys", "已配置: 系统代理" },
            { "BadgeProxyDed", "已配置: 独立代理" },
            { "BadgeOriginal", "原版快捷方式" },
            { "BadgeNoShortcut", "无快捷方式" },
            { "PreserveArgsAg", "保留已有快捷方式与插件参数（如 --remote-debugging-port=0）" },
            { "PreserveArgsGeneric", "保留已有快捷方式启动参数" },
            { "ExtraArgsInlineLabel", "额外参数（可选）：" },
            { "ResetArgsBtn", "还原参数" },
            { "CurrentArgsHint", "当前快捷方式参数：{0}" },
            { "ConfirmResetArgsMsg", "确定要清除「{0}」快捷方式上已写入的启动参数吗？\n\n当前参数：{1}\n\n（仅清除附加启动参数，保留代理启动配置不变）" },
            { "ResetArgsSuccessTitle", "参数已还原" },
            { "StatusArgsReset", "已还原 {0} 的启动参数设置。" },

            { "SectionProxy", "2. 代理模式与地址" },
            { "SysProxyChecking", "正在检测 Windows 系统代理与本地监听端口..." },
            { "SysProxyEnabledReachable", "当前系统代理已启用：{0}（可达，{1} ms）" },
            { "SysProxyEnabledUnreachable", "当前系统代理已启用：{0}（当前不可达）" },
            { "SysProxyPac", "检测到 PAC 自动配置脚本：{0}（建议使用明确主机与端口）" },
            { "SysProxyDisabled", "当前 Windows 系统代理未开启（ProxyEnable = 0）" },
            { "LocalPortsLabel", "发现本地代理端口（点击填入）：" },
            { "LocalPortsNone", "未扫描到常见本地代理端口（仍可手动输入端口或局域网 IP:端口）" },

            { "ModeSystemTitle", "跟随 Windows 系统代理（推荐）" },
            { "ModeSystemDesc", "每次启动时动态读取 Windows 系统代理，以后改端口或开关代理无需重配。" },
            { "UpdateSysProxyCheck", "同时将 Windows 系统代理设为下方地址" },
            { "ModeDedicatedTitle", "仅所选应用单独走代理（不动系统代理）" },
            { "ModeDedicatedDesc", "完全不改 Windows 系统代理，仅让所选应用走指定本机端口或局域网/宿主机 IP:端口。（注：Gemini 桌面端的原生 OAuth 登录只读取 Windows 系统代理，若需登录建议选模式 1）" },

            { "AddressLabel", "代理地址（纯端口如 7890，或 IP:端口 如 192.168.1.10:7890）：" },
            { "TestConn", "测试连通性" },
            { "Testing", "测试中..." },
            { "ProbeReachable", "可达（{0} ms）" },
            { "ProbeUnreachable", "不可达（请确认代理软件已启动）" },
            { "ProbeInvalid", "格式无效，请输入端口或 IP:端口" },

            { "SectionAdvanced", "3. 启动参数与高级选项" },
            { "PreserveArgsCheck", "自动保留已有快捷方式与插件启动参数（如 Antigravity 的 --remote-debugging-port=0）" },
            { "ExtraArgsLabel", "额外启动参数（可选）：" },

            { "BtnRestore", "一键还原" },
            { "BtnApply", "一键应用配置" },
            { "Applying", "正在应用..." },
            { "Restoring", "正在还原..." },

            { "ErrSelectApp", "请至少勾选一个要配置或还原的应用。" },
            { "ErrInvalidExe", "找不到 {0} 的有效可执行文件路径，请点击「浏览...」重新选择。" },
            { "ErrInvalidProxy", "请输入有效的代理端口（如 7890）或 IP:端口（如 192.168.1.10:7890）。" },
            { "WarnUnreachableConfirm", "代理地址 {0} 当前无法连通，仍要继续应用配置吗？" },
            { "ConfirmTitle", "请确认" },
            { "ConfirmRestoreSingleMsg", "确定要还原「{0}」的原始快捷方式并删除其代理启动脚本吗？\n\n（不会影响另一个应用的配置）" },
            { "StatusRestoredSingle", "已还原 {0} 的原始快捷方式与配置。" },

            { "ApplySuccessTitle", "配置完成" },
            { "ApplySuccessHeader", "已完成以下应用的代理配置：" },
            { "ApplyTrayTip", "提示：如果对应应用当前正在运行，请先在系统托盘右键图标彻底退出（Quit / Exit），再通过新的桌面或开始菜单快捷方式启动。" },
            { "ApplyGeminiNativeProxyLabel", @"原生 OAuth 代理：已启用 HKCU\Software\Google\GeminiApp\EnableProxyResolver = 1" },
            { "ApplyGeminiDedicatedNote", "注：Gemini 桌面端的原生 OAuth 登录与 Token 刷新仅读取 Windows 系统代理（EnableProxyResolver），不会走独立代理参数；登录或刷新账号时请确保 Windows 系统代理已开启（或改用模式 1）。" },
            { "ApplyGeminiAutostartTip", "注：若 Gemini 桌面端开启了开机自启，登录自动拉起的实例不经过快捷方式，独立代理模式下建议从托盘退出后用快捷方式重开。" },
            { "RestoreSuccessTitle", "还原完成" },
            { "ErrorTitle", "操作失败" },
            { "FileDialogFilter", "{0} ({1})|{1}|可执行文件 (*.exe)|*.exe" },
            { "StatusReady", "就绪" },
            { "StatusSysUpdated", "已更新 Windows 系统代理为 {0}" },
            { "StatusDone", "配置已生效，请从托盘彻底退出应用后通过新快捷方式重启。" },
            { "StatusRestored", "已完成所选应用的还原操作。" }
        };

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "WindowTitle", "Antigravity & Gemini Proxy Setup" },
            { "HeaderTitle", "Antigravity & Gemini Desktop Proxy Setup" },
            { "HeaderSubtitle", "Auto-detect apps & proxy ports, non-destructively configure launchers & shortcuts" },
            { "LangSwitch", "中文" },
            { "Rescan", "Re-scan" },
            { "Scanning", "Scanning..." },

            { "SectionApps", "1. Applications & Per-App Options" },
            { "Browse", "Browse..." },
            { "AppRestoreBtn", "Restore" },
            { "PathPlaceholder", "Not detected — click Browse to select executable..." },
            { "BadgeDetected", "Detected" },
            { "BadgeNotFound", "Not Found" },
            { "BadgeProxySys", "Proxy: System" },
            { "BadgeProxyDed", "Proxy: Dedicated" },
            { "BadgeOriginal", "Original Shortcut" },
            { "BadgeNoShortcut", "No Shortcut" },
            { "PreserveArgsAg", "Preserve existing shortcut & plugin flags (e.g. --remote-debugging-port=0)" },
            { "PreserveArgsGeneric", "Preserve existing shortcut launch flags" },
            { "ExtraArgsInlineLabel", "Extra flags (optional):" },
            { "ResetArgsBtn", "Reset Flags" },
            { "CurrentArgsHint", "Current shortcut flags: {0}" },
            { "ConfirmResetArgsMsg", "Clear extra launch flags from shortcuts for {0}?\n\nCurrent flags: {1}\n\n(Only removes extra flags; proxy launcher configuration stays intact.)" },
            { "ResetArgsSuccessTitle", "Flags Reset" },
            { "StatusArgsReset", "Reset launch flags for {0}." },

            { "SectionProxy", "2. Proxy Mode & Endpoint" },
            { "SysProxyChecking", "Inspecting Windows system proxy & scanning local ports..." },
            { "SysProxyEnabledReachable", "Windows system proxy enabled: {0} (reachable, {1} ms)" },
            { "SysProxyEnabledUnreachable", "Windows system proxy enabled: {0} (not reachable right now)" },
            { "SysProxyPac", "PAC AutoConfigURL detected: {0} (explicit host:port is recommended)" },
            { "SysProxyDisabled", "Windows system proxy is currently disabled (ProxyEnable = 0)" },
            { "LocalPortsLabel", "Listening local ports (click to fill):" },
            { "LocalPortsNone", "No common local proxy ports detected (you can still enter a port or LAN IP:Port)" },

            { "ModeSystemTitle", "Follow Windows System Proxy (Recommended)" },
            { "ModeSystemDesc", "Reads Windows system proxy dynamically on every launch—no reconfigure needed when ports change." },
            { "UpdateSysProxyCheck", "Also set/update Windows system proxy to the address below" },
            { "ModeDedicatedTitle", "Dedicated Proxy for Selected App(s) Only" },
            { "ModeDedicatedDesc", "Leaves Windows system proxy untouched; routes only selected app(s) through the entered Port or IP:Port. (Note: Gemini Desktop's native OAuth sign-in only reads Windows system proxy—use Mode 1 if you need sign-in.)" },

            { "AddressLabel", "Proxy address (port e.g. 7890, or IP:Port e.g. 192.168.1.10:7890):" },
            { "TestConn", "Test" },
            { "Testing", "Testing..." },
            { "ProbeReachable", "Reachable ({0} ms)" },
            { "ProbeUnreachable", "Unreachable (check your proxy client)" },
            { "ProbeInvalid", "Invalid format — use Port or IP:Port" },

            { "SectionAdvanced", "3. Launch Arguments & Options" },
            { "PreserveArgsCheck", "Preserve existing shortcut & plugin flags (e.g. --remote-debugging-port=0 for Antigravity)" },
            { "ExtraArgsLabel", "Extra launch arguments (optional):" },

            { "BtnRestore", "Restore Original" },
            { "BtnApply", "Apply Configuration" },
            { "Applying", "Applying..." },
            { "Restoring", "Restoring..." },

            { "ErrSelectApp", "Please select at least one application." },
            { "ErrInvalidExe", "Executable not found for {0}. Click Browse to pick the file." },
            { "ErrInvalidProxy", "Please enter a valid port (e.g. 7890) or Host:Port (e.g. 192.168.1.10:7890)." },
            { "WarnUnreachableConfirm", "Proxy endpoint {0} is currently unreachable. Apply configuration anyway?" },
            { "ConfirmTitle", "Confirm" },
            { "ConfirmRestoreSingleMsg", "Restore original shortcuts and remove the generated proxy launcher for {0}?\n\n(The other app will not be affected.)" },
            { "StatusRestoredSingle", "Restored original shortcuts for {0}." },

            { "ApplySuccessTitle", "Setup Complete" },
            { "ApplySuccessHeader", "Proxy setup completed for:" },
            { "ApplyTrayTip", "Tip: If the app is currently running, right-click its icon in the Windows system tray and choose Quit / Exit first, then relaunch via the updated shortcut." },
            { "ApplyGeminiNativeProxyLabel", @"Native OAuth Proxy: Enabled HKCU\Software\Google\GeminiApp\EnableProxyResolver = 1" },
            { "ApplyGeminiDedicatedNote", "Note: Gemini Desktop's native OAuth sign-in and token refresh read Windows system proxy via EnableProxyResolver rather than dedicated proxy flags. Keep Windows system proxy enabled when signing in (or use Mode 1)." },
            { "ApplyGeminiAutostartTip", "Note: If Gemini Desktop has 'Open at login' enabled, auto-started instances bypass shortcuts. In Dedicated mode, quit from the tray and relaunch via the shortcut." },
            { "RestoreSuccessTitle", "Restore Complete" },
            { "ErrorTitle", "Error" },
            { "FileDialogFilter", "{0} ({1})|{1}|Executable (*.exe)|*.exe" },
            { "StatusReady", "Ready" },
            { "StatusSysUpdated", "Updated Windows system proxy to {0}" },
            { "StatusDone", "Configuration applied. Quit the app from the tray and relaunch via shortcut." },
            { "StatusRestored", "Selected application(s) restored." }
        };

        public static string T(string key)
        {
            var dict = IsZh ? Zh : En;
            string val;
            if (dict.TryGetValue(key, out val)) return val;
            return key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }
    }
}
