# Antigravity & Gemini Desktop Proxy Launcher (Windows)

**English** | **[简体中文](./README.zh-CN.md)**

---

A **self-contained, non-destructive** one-click setup tool for **Antigravity** and **Gemini Desktop** on Windows. It automatically detects whether Antigravity and Gemini Desktop are installed, lets you choose which app(s) to configure, checks active Windows system proxy settings and listening local proxy ports, supports **both "Follow Windows System Proxy" and "Dedicated App-Only Proxy" modes** (with custom `Port` or `IP:Port` such as LAN/VM host proxies), and non-destructively merges proxy fields into Antigravity's `settings.json` (while leaving Gemini Desktop's preferences untouched).

## Files Included

| File | Description |
| :--- | :--- |
| `AntigravityProxySetup.exe` *(Release / `build.ps1`)* | **Standalone Windows GUI configurator** (~100 KB, zero external dependencies on Windows 10/11; built from `src/` via `build.ps1` with `launch-with-sysproxy.vbs` embedded). Auto-detects Antigravity & Gemini Desktop, scans local proxy ports as clickable chips, tests proxy connectivity live, switches Chinese/English UI, applies configuration, and provides **One-Click Restore**. |
| `build.ps1` & `src/` | Zero-dependency build script (uses Windows' built-in `.NET Framework 4.x` `csc.exe`) and C# WPF source files for `AntigravityProxySetup.exe`. |
| `install.ps1` | **Self-contained CLI / script installer** (embeds the VBS launcher internally, so copying `install.ps1` alone to another PC is enough):<br>1. Auto-detects both `Antigravity.exe` and `Gemini.exe` (checks `-ExePath` / `-GeminiExePath`, existing shortcuts, running processes, Uninstall registry keys, default/common directories, and `PATH`, normalizing versioned `app-*` paths to the top-level launcher stub, with manual input fallback), then lets you select **Antigravity**, **Gemini Desktop**, or **Both**;<br>2. Inspects Windows system proxy status (`ProxyEnable` / `ProxyServer` / `AutoConfigURL`), tests TCP reachability, and scans common local proxy ports (`7890`, `7897`, `7891`, `10809`, `10808`, `1080`, `1081`, `8080`, `8888`, `20171`, `2080`);<br>3. Lets you choose between **Mode 1: Follow Windows System Proxy** and **Mode 2: Dedicated Proxy for Selected App(s) Only**, supporting either a port number (e.g. `7890`) or a custom `IP:Port` (e.g. `192.168.1.10:7890`);<br>4. Generates `%APPDATA%\Antigravity\launch-with-sysproxy.vbs` and/or `%APPDATA%\gemini\launch-with-sysproxy.vbs`, and enables Gemini Desktop's native proxy resolver (`HKCU\Software\Google\GeminiApp\EnableProxyResolver = 1`) so native OAuth sign-in / token refresh uses the Windows system proxy instead of timing out;<br>5. Backs up each existing Start Menu shortcut (`.bak`) and creates updated `Antigravity.lnk` / `Gemini.lnk` shortcuts on both Desktop and Start Menu while preserving existing launch flags (such as `--remote-debugging-port=0` from `antigravity-usage-monitor` for Antigravity). |
| `launch-with-sysproxy.vbs` | Dynamic proxy launcher script (automatically written to `%APPDATA%\Antigravity\` and/or `%APPDATA%\gemini\` by `AntigravityProxySetup.exe` / `install.ps1`; also embedded directly into the `.exe` at build time). Sets `HTTP_PROXY` / `HTTPS_PROXY` / `ALL_PROXY` / `NO_PROXY`, **non-destructively merges** the proxy keys into Antigravity's `settings.json` (when `SYNC_VSCODE_SETTINGS = True`; skipped for Gemini Desktop), passes `--proxy-server` in Dedicated mode, and starts the target executable. |
| `README.md` | English documentation (this file). |
| `README.zh-CN.md` | Simplified Chinese documentation. |

## Proxy Modes Explained

1. **Mode 1: Follow Windows System Proxy (Default)**
   - Reads the Windows system proxy registry on every app launch.
   - Changing your proxy port or toggling the system proxy later requires **no script edits**—just quit the app from the tray and relaunch.
   - During setup, you can optionally set/update the Windows system proxy to any local port or custom `IP:Port`.
2. **Mode 2: Dedicated Proxy for Selected App(s) Only**
   - **Leaves Windows system proxy untouched** (other apps on your PC stay direct or keep using whatever system proxy you already have).
   - Forces Antigravity (including `language_server.exe`, MCP tools, and Electron/Chromium) and/or Gemini Desktop (Electron/Chromium & `GeminiConnector.exe`) to use the specific port or `IP:Port` you enter (useful when you keep Windows system proxy turned off, use browser extensions for routing, or use a LAN/VM host proxy).
   - **Gemini Desktop note**: Gemini Desktop's native OAuth sign-in and token refresh (`gemini_native.node` / `ArgoLib`) read the Windows system proxy via `EnableProxyResolver = 1` rather than `--proxy-server` or `HTTP_PROXY` / `HTTPS_PROXY` environment variables. If you need Gemini sign-in without TUN mode, use **Mode 1 (Follow Windows System Proxy)** or keep Windows system proxy enabled during sign-in.

## Setup on Another Windows PC

### 1. GUI Executable (Recommended — No Terminal Needed)
1. Download `AntigravityProxySetup.exe` from **GitHub Releases** (or build it locally with `powershell -ExecutionPolicy Bypass -File .\build.ps1`).
2. Double-click `AntigravityProxySetup.exe`:
   - Check **Antigravity** and/or **Gemini Desktop** (auto-detected on startup, or click **Browse...**), and optionally configure each app's own launch argument preservation / extra flags (or click that app's **Restore** button independently).
   - Pick **Mode 1 (Follow System Proxy)** or **Mode 2 (Dedicated Proxy)**, click a detected port chip or enter a custom `Port` / `IP:Port`, and optionally click **Test**.
   - Click **Apply Configuration**.
3. After setup finishes, you may move or delete `AntigravityProxySetup.exe`—launching Antigravity / Gemini uses the generated `%APPDATA%\...\launch-with-sysproxy.vbs`.

### 2. PowerShell Script Setup (Interactive or CLI / Silent)
1. Copy `install.ps1` (or the whole folder) to the target Windows machine, right-click inside the folder, and select **Open in Terminal** (or type `powershell` in the File Explorer address bar and press Enter).
2. Run:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\install.ps1
   ```
3. Select which detected app(s) to configure (**Antigravity**, **Gemini Desktop**, or **Both**), then choose Mode `1` (Follow System Proxy) or `2` (Dedicated Proxy), and press **Enter** to accept the detected proxy or enter a custom port (`7890`) / `IP:Port` (`192.168.1.10:7890`).

#### CLI Flags / Non-Interactive Usage (Optional)
```powershell
# Configure Gemini Desktop only, following Windows system proxy on 127.0.0.1:7890
powershell -ExecutionPolicy Bypass -File .\install.ps1 -App Gemini -Mode System -Port 7890

# Configure both Antigravity and Gemini Desktop with a dedicated proxy (does NOT modify Windows system proxy)
powershell -ExecutionPolicy Bypass -File .\install.ps1 -App All -Mode Dedicated -ProxyAddress "192.168.1.10:7890"

# Specify a custom Antigravity.exe or Gemini.exe path
powershell -ExecutionPolicy Bypass -File .\install.ps1 -ExePath "D:\Apps\Antigravity\Antigravity.exe"
powershell -ExecutionPolicy Bypass -File .\install.ps1 -App Gemini -GeminiExePath "D:\Apps\Gemini\Gemini.exe"

# Skip proxy prompts and configure all detected apps using existing Windows system proxy
powershell -ExecutionPolicy Bypass -File .\install.ps1 -SkipProxyCheck -NonInteractive

# Explicitly append/keep extra launch flags (or pass -NoPreserveArgs to ignore old shortcut flags)
powershell -ExecutionPolicy Bypass -File .\install.ps1 -App Antigravity -ExtraArgs "--remote-debugging-port=0"
```

### 3. Launch & Verify
- If Antigravity or Gemini Desktop is currently running, **right-click its icon in the Windows system tray and choose Quit / Exit** first (clicking the window's `×` button only minimizes it to the tray and keeps the old background process alive).
- Launch Antigravity / Gemini Desktop from the newly updated Desktop or Start Menu shortcut.

## Key Highlights

1. **Non-destructive `settings.json` sync (Antigravity only)**:
   When syncing `%APPDATA%\Antigravity\User\settings.json` and `%APPDATA%\Antigravity IDE\User\settings.json`, existing themes, fonts, extension settings, and `//` comments are preserved; only `http.proxy`, `http.proxySupport`, and `http.proxyStrictSSL` are updated or inserted (created fresh if missing). Gemini Desktop's `%APPDATA%\gemini\settings.json` is left completely untouched.
2. **Portable across usernames and install paths**:
   No hardcoded usernames, with automatic detection for custom `Antigravity.exe` and `Gemini.exe` locations (including Squirrel/versioned `app-*` layouts so auto-updates do not break shortcuts).
3. **Preserves plugin and custom launch arguments**:
   Automatically preserves flags from existing shortcuts/plugins (such as `--remote-debugging-port=0` used by `antigravity-usage-monitor`) during setup/reinstall, and cleanly forwards CLI flags through `launch-with-sysproxy.vbs` without unnecessary quoting.
4. **Fixes Gemini Desktop OAuth sign-in loop**:
   Gemini Desktop's native `libcurl` OAuth module disables proxy env vars (`CURLOPT_NOPROXY = "*"`) unless its built-in WinHTTP proxy resolver is enabled. Configuring Gemini automatically sets `HKCU\Software\Google\GeminiApp\EnableProxyResolver = 1` (`REG_DWORD`, no admin rights needed) and cleanly removes it when you restore Gemini.

## Notes & Uninstall / Restore

- **Pinned taskbar icon**: If an older `Antigravity` or `Gemini` icon is already pinned to the Windows taskbar, unpin it first and re-pin the updated shortcut from the Start Menu.
- **Gemini Desktop "Open at login"**: If Gemini Desktop starts automatically at Windows sign-in, that auto-started instance bypasses the desktop/Start Menu shortcut. In Dedicated mode, quit Gemini from the tray and relaunch via the updated shortcut (or disable open-at-login).
- **Switching modes or apps later**: Simply re-run `install.ps1` and pick the target app(s), mode, or port.
- **To restore original state**:
  - **Using GUI**: Open `AntigravityProxySetup.exe` and click the **Restore** button on the specific app card you want to revert (does not affect the other app).
  - **Manually**:
    1. Delete `Antigravity.lnk` and/or `Gemini.lnk` from your Desktop;
    2. Open `%APPDATA%\Microsoft\Windows\Start Menu\Programs\`, delete the updated `.lnk` file(s), and rename `Antigravity.lnk.bak` / `Gemini.lnk.bak` back to `.lnk`;
    3. Delete `%APPDATA%\Antigravity\launch-with-sysproxy.vbs` and/or `%APPDATA%\gemini\launch-with-sysproxy.vbs`;
    4. *(Gemini only)* Delete the `EnableProxyResolver` value under `HKCU\Software\Google\GeminiApp` in Registry Editor (done automatically by the GUI **Restore** button).

## Build From Source
No Visual Studio or .NET SDK install is required—`build.ps1` compiles directly with Windows' built-in `.NET Framework 4.x` `csc.exe`:
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```
Output: `dist\AntigravityProxySetup.exe`.
