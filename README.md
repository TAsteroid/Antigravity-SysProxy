# Antigravity Proxy Launcher (Windows)

**English** | **[简体中文](./README.zh-CN.md)**

---

A **self-contained, non-destructive** one-click setup tool for Antigravity on Windows. It automatically detects where Antigravity is installed, checks active Windows system proxy settings and listening local proxy ports, supports **both "Follow Windows System Proxy" and "Dedicated Antigravity-Only Proxy" modes** (with custom `Port` or `IP:Port` such as LAN/VM host proxies), and merges proxy fields into `settings.json` without overwriting your existing preferences.

## Files Included

| File | Description |
| :--- | :--- |
| `install.ps1` | **Self-contained one-click installer** (embeds the VBS launcher internally, so copying `install.ps1` alone to another PC is enough):<br>1. Auto-detects `Antigravity.exe` (checks `-ExePath`, existing shortcuts, running processes, Uninstall registry keys, default/common directories, and `PATH`, with manual input fallback);<br>2. Inspects Windows system proxy status (`ProxyEnable` / `ProxyServer` / `AutoConfigURL`), tests TCP reachability, and scans common local proxy ports (`7890`, `7897`, `7891`, `10809`, `10808`, `1080`, `1081`, `8080`, `8888`, `20171`, `2080`);<br>3. Lets you choose between **Mode 1: Follow Windows System Proxy** and **Mode 2: Dedicated Proxy for Antigravity Only**, supporting either a port number (e.g. `7890`) or a custom `IP:Port` (e.g. `192.168.1.10:7890`);<br>4. Generates `%APPDATA%\Antigravity\launch-with-sysproxy.vbs`;<br>5. Backs up the existing Start Menu shortcut (`.bak`) and creates updated `Antigravity.lnk` shortcuts on both Desktop and Start Menu while preserving existing launch flags (such as `--remote-debugging-port=0` from `antigravity-usage-monitor`). |
| `launch-with-sysproxy.vbs` | Dynamic proxy launcher script (automatically written to `%APPDATA%\Antigravity\` by `install.ps1`; a standalone copy is included here for reference). Sets `HTTP_PROXY` / `HTTPS_PROXY` / `ALL_PROXY` / `NO_PROXY`, **non-destructively merges** the proxy keys into `settings.json`, passes `--proxy-server` in Dedicated mode, and starts `Antigravity.exe`. |
| `README.md` | English documentation (this file). |
| `README.zh-CN.md` | Simplified Chinese documentation. |

## Proxy Modes Explained

1. **Mode 1: Follow Windows System Proxy (Default)**
   - Reads the Windows system proxy registry on every Antigravity launch.
   - Changing your proxy port or toggling the system proxy later requires **no script edits**—just quit Antigravity from the tray and relaunch.
   - During setup, you can optionally set/update the Windows system proxy to any local port or custom `IP:Port`.
2. **Mode 2: Dedicated Proxy for Antigravity Only**
   - **Leaves Windows system proxy untouched** (other apps on your PC stay direct or keep using whatever system proxy you already have).
   - Forces Antigravity (including `language_server.exe`, MCP tools, and Electron/Chromium) to use the specific port or `IP:Port` you enter (useful when you keep Windows system proxy turned off, use browser extensions for routing, or use a LAN/VM host proxy).

## Setup on Another Windows PC

### 1. One-Click Interactive Setup (Recommended — `install.ps1` alone is enough)
1. Copy `install.ps1` (or the whole folder) to the target Windows machine, right-click inside the folder, and select **Open in Terminal** (or type `powershell` in the File Explorer address bar and press Enter).
2. Run:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\install.ps1
   ```
3. Choose Mode `1` (Follow System Proxy) or `2` (Dedicated Proxy for Antigravity Only), then press **Enter** to accept the detected proxy or enter a custom port (`7890`) / `IP:Port` (`192.168.1.10:7890`).

### 2. CLI Flags / Non-Interactive Usage (Optional)
```powershell
# Follow Windows system proxy and set system proxy to 127.0.0.1:7890
powershell -ExecutionPolicy Bypass -File .\install.ps1 -Mode System -Port 7890

# Dedicated Antigravity-only proxy (does NOT modify Windows system proxy), e.g. LAN/VM host IP
powershell -ExecutionPolicy Bypass -File .\install.ps1 -Mode Dedicated -ProxyAddress "192.168.1.10:7890"

# Specify a custom Antigravity.exe path
powershell -ExecutionPolicy Bypass -File .\install.ps1 -ExePath "D:\Apps\Antigravity\Antigravity.exe"

# Skip proxy prompts and follow existing Windows system proxy
powershell -ExecutionPolicy Bypass -File .\install.ps1 -SkipProxyCheck -NonInteractive

# Explicitly append/keep extra Antigravity launch flags (or pass -NoPreserveArgs to ignore old shortcut flags)
powershell -ExecutionPolicy Bypass -File .\install.ps1 -ExtraArgs "--remote-debugging-port=0"
```

### 3. Launch & Verify
- If Antigravity is currently running, **right-click the Antigravity icon in the Windows system tray and choose Quit / Exit** first (clicking the window's `×` button only minimizes it to the tray and keeps the old background process alive).
- Launch Antigravity from the newly updated Desktop or Start Menu shortcut.

## Key Highlights

1. **Non-destructive `settings.json` sync**:
   When syncing `%APPDATA%\Antigravity\User\settings.json` and `%APPDATA%\Antigravity IDE\User\settings.json`, existing themes, fonts, extension settings, and `//` comments are preserved; only `http.proxy`, `http.proxySupport`, and `http.proxyStrictSSL` are updated or inserted (created fresh if missing).
2. **Portable across usernames and install paths**:
   No hardcoded usernames, with automatic detection for custom `Antigravity.exe` locations.
3. **Preserves plugin and custom launch arguments**:
   Automatically preserves flags from existing shortcuts/plugins (such as `--remote-debugging-port=0` used by `antigravity-usage-monitor`) during setup/reinstall, and cleanly forwards CLI flags through `launch-with-sysproxy.vbs` without unnecessary quoting.

## Notes & Uninstall / Restore

- **Pinned taskbar icon**: If an older `Antigravity` icon is already pinned to the Windows taskbar, unpin it first and re-pin the updated shortcut from the Start Menu.
- **Switching modes later**: Simply re-run `install.ps1` and pick the other mode or port.
- **To restore original state**:
  1. Delete `Antigravity.lnk` from your Desktop;
  2. Open `%APPDATA%\Microsoft\Windows\Start Menu\Programs\`, delete `Antigravity.lnk`, and rename `Antigravity.lnk.bak` back to `Antigravity.lnk`;
  3. Delete `%APPDATA%\Antigravity\launch-with-sysproxy.vbs`.
