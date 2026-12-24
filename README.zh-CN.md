# Antigravity & Gemini 桌面端代理启动包（Windows）

**[English](./README.md)** | **简体中文**

---

这是一个**自包含、非覆盖式**的 Windows 一键配置工具，同时支持 **Antigravity** 与 **Gemini 桌面应用**：自动检测两款应用的安装状态并询问要处理的程序，再检测当前可用的系统代理端口，支持**「跟随 Windows 系统代理」和「仅所选应用单独走代理（不动系统代理）」两种模式**，支持填写本机端口或局域网/自定义 `IP:端口`，并以非覆盖方式同步 Antigravity 的 `settings.json`（不改动 Gemini 桌面端的自身偏好设置）。

## 目录文件说明

| 文件 | 作用 |
| :--- | :--- |
| `AntigravityProxySetup.exe` *(Release / `build.ps1`)* | **单文件 Windows 图形界面配置工具**（约 100 KB，Windows 10/11 零依赖开箱即用；由 `build.ps1` 编译 `src/` 并内嵌 `launch-with-sysproxy.vbs` 生成）：自动检测 Antigravity 与 Gemini 桌面端、并行扫描本地代理端口（点击填入）、在线测试代理连通性、支持中/英文切换、**一键应用配置** 与 **一键还原**。 |
| `build.ps1` 与 `src/` | 零依赖本地构建脚本（直接调用 Windows 系统自带的 `.NET Framework 4.x` `csc.exe`）及 C# WPF 源码。 |
| `install.ps1` | **自包含命令行/脚本一键安装程序**（已内嵌启动脚本逻辑，单独拷贝这一份 `.ps1` 文件到别的电脑也能运行）：<br>1. 自动检测 `Antigravity.exe` 和 `Gemini.exe` 安装位置（依次检查 `-ExePath` / `-GeminiExePath`、已有快捷方式、运行进程、卸载注册表、默认/常见目录与 `PATH`，并自动将 Gemini 的版本子目录 `app-*` 归一到顶层入口程序，未找到时支持手动输入），随后询问用户配置 **Antigravity**、**Gemini 桌面端** 还是 **两者同时配置**；<br>2. 自动检测当前 Windows 系统代理状态与端口连通性，并扫描本地常见代理端口（`7890`、`7897`、`7891`、`10809`、`10808`、`1080`、`1081`、`8080`、`8888`、`20171`、`2080`）；<br>3. 让用户自由选择 **模式 1（跟随系统代理）** 或 **模式 2（仅所选应用单独走代理）**，并支持填写纯端口号（如 `7890`）或自定义 `IP:端口`（如 `192.168.1.10:7890`）；<br>4. 分别生成 `%APPDATA%\Antigravity\launch-with-sysproxy.vbs` 和/或 `%APPDATA%\gemini\launch-with-sysproxy.vbs`，并在配置 Gemini 时自动启用官方原生代理解析器（`HKCU\Software\Google\GeminiApp\EnableProxyResolver = 1`），解决登录完跳回登录选项的问题；<br>5. 备份原开始菜单快捷方式（`.bak`），并在桌面与开始菜单生成新的 `Antigravity.lnk` / `Gemini.lnk`（自动保留已有插件或自定义启动参数，例如 Antigravity 下 `antigravity-usage-monitor` 所需的 `--remote-debugging-port=0`）。 |
| `launch-with-sysproxy.vbs` | 代理启动脚本（由 `AntigravityProxySetup.exe` / `install.ps1` 自动生成到 `%APPDATA%\Antigravity\` 和/或 `%APPDATA%\gemini\`，同时在编译 `.exe` 时作为内嵌资源打包）：注入 `HTTP_PROXY` / `HTTPS_PROXY` / `ALL_PROXY` / `NO_PROXY`，在 `SYNC_VSCODE_SETTINGS = True` 时以**非覆盖合并方式**同步 Antigravity 的 `settings.json`（Gemini 桌面端跳过此步），在独立模式下还会附加 `--proxy-server` 启动目标程序。 |
| `README.md` | 英文使用指南。 |
| `README.zh-CN.md` | 简体中文使用指南（本文件）。 |

## 两种模式如何选择？

1. **模式 1：跟随 Windows 系统代理（默认）**
   - 每次启动 Antigravity 或 Gemini 桌面端时读取 Windows 注册表里的系统代理开关和端口。
   - 以后在代理软件里改端口或开关系统代理，**不用改任何脚本**，从托盘退出重开应用即可自动生效。
   - 安装时也可顺便一键把 Windows 系统代理设为指定的本机端口或 `IP:端口`。
2. **模式 2：仅所选应用单独走代理（不改系统代理）**
   - **完全不动 Windows 系统代理**（电脑上其他软件保持直连或保留原有设置）。
   - 让 Antigravity（包括后台 `language_server.exe`、MCP 插件和内置浏览器）和/或 Gemini 桌面端（Electron/Chromium 与 `GeminiConnector.exe`）固定走你指定的本机端口或局域网/宿主机 `IP:端口`——适合平时不开系统代理、靠浏览器插件分流或虚拟机连宿主机的场景。
   - **Gemini 桌面端提示**：Gemini 桌面端的原生 OAuth 登录与 Token 刷新（`gemini_native.node` / `ArgoLib`）通过 `EnableProxyResolver = 1` 直接读取 Windows 系统代理，不读取 `--proxy-server` 或 `HTTP_PROXY` / `HTTPS_PROXY` 环境变量。若不开 TUN 模式且需要登录/刷新账号，建议给 Gemini 选用 **模式 1（跟随系统代理）**，或在登录时开启 Windows 系统代理。

## 新电脑使用步骤

### 1. 图形界面 EXE（推荐，双击即可，无需打开终端）
1. 从 **GitHub Releases** 下载 `AntigravityProxySetup.exe`（或在源码目录执行 `powershell -ExecutionPolicy Bypass -File .\build.ps1` 本地构建）。
2. 双击运行 `AntigravityProxySetup.exe`：
   - 勾选要配置的 **Antigravity** 和/或 **Gemini 桌面端**（启动时自动检测，也可点「浏览...」手动选择），并可按应用分别设置「保留已有启动参数」与「额外参数」（或点击对应应用右上角的 **还原此应用** 单独恢复）。
   - 选择 **跟随 Windows 系统代理** 或 **仅所选应用单独走代理**，点击扫描到的本地端口标签快速填入或手动输入端口 / `IP:端口`，可随时点「测试连通性」。
   - 点击 **一键应用配置** 即可生效。
3. 配置完成后，下载的 `AntigravityProxySetup.exe` 可随时移动或删除，日常通过桌面/开始菜单快捷方式启动不会再运行该配置程序。

### 2. PowerShell 脚本方式（交互式 / 命令行静默）
1. 在目标 Windows 电脑的脚本所在文件夹空白处右键 **在终端中打开**（或在地址栏输入 `powershell` 回车）。
2. 执行：
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\install.ps1
   ```
3. 按提示先选择要配置的程序（**Antigravity**、**Gemini 桌面端** 或 **两者都配置**），再选择模式 `1`（跟随系统代理）或 `2`（单独走代理），直接回车沿用检测到的端口，或输入自定义端口号（如 `7890`）/ `IP:端口`（如 `192.168.1.10:7890`）。

#### 命令行静默 / 指定参数用法（可选）
```powershell
# 仅配置 Gemini 桌面端，跟随系统代理并把系统代理设为 127.0.0.1:7890
powershell -ExecutionPolicy Bypass -File .\install.ps1 -App Gemini -Mode System -Port 7890

# 同时配置 Antigravity 和 Gemini 桌面端，不动系统代理，仅走指定局域网/自定义 IP:端口
powershell -ExecutionPolicy Bypass -File .\install.ps1 -App All -Mode Dedicated -ProxyAddress "192.168.1.10:7890"

# 指定自定义 Antigravity.exe 或 Gemini.exe 路径
powershell -ExecutionPolicy Bypass -File .\install.ps1 -ExePath "D:\Apps\Antigravity\Antigravity.exe"
powershell -ExecutionPolicy Bypass -File .\install.ps1 -App Gemini -GeminiExePath "D:\Apps\Gemini\Gemini.exe"

# 跳过代理设置检查，自动为所有已检测到的应用按跟随系统代理模式配置
powershell -ExecutionPolicy Bypass -File .\install.ps1 -SkipProxyCheck -NonInteractive

# 显式追加自定义启动参数（如不需要保留旧快捷方式里的参数，可附加 -NoPreserveArgs）
powershell -ExecutionPolicy Bypass -File .\install.ps1 -App Antigravity -ExtraArgs "--remote-debugging-port=0"
```

### 3. 启动与验证
- 如果目标电脑此时正在运行 Antigravity 或 Gemini 桌面端，请先**在桌面右下角系统托盘右键对应图标 → 选择 Quit / Exit 彻底退出**（仅点右上角 `×` 只会最小化到托盘，不会重启后台进程）。
- 双击桌面或开始菜单中新的 `Antigravity` / `Gemini` 快捷方式启动即可。

## 核心特性说明

1. **不覆盖 `settings.json` 原有配置（仅 Antigravity）**：
   每次启动同步 `%APPDATA%\Antigravity\User\settings.json` 和 `%APPDATA%\Antigravity IDE\User\settings.json` 时，会保留原有的主题、字体、插件设置和 `//` 注释，仅更新或插入 `http.proxy`、`http.proxySupport`、`http.proxyStrictSSL` 三个字段（若原文件不存在则新建）。Gemini 桌面端的 `%APPDATA%\gemini\settings.json` 不会被修改。
2. **支持自定义 `IP:端口` 与纯端口**：
   输入纯数字（如 `7890`）自动按 `127.0.0.1:7890` 处理；输入 `192.168.1.10:7890` 可直接连接局域网设备或虚拟机宿主机代理。
3. **自动适配不同电脑的用户名、安装路径与版本更新**：
   不写死用户名，支持自动探测非默认安装位置的 `Antigravity.exe` 和 `Gemini.exe`（对 Gemini 的 `app-*` 版本子目录会自动指向顶层入口 `Gemini.exe`，避免应用自动更新后快捷方式失效）。
4. **兼容插件与自定义启动参数**：
   安装或重跑配置时会自动继承并去重保留已有启动参数（如 `antigravity-usage-monitor` 依赖的 `--remote-debugging-port=0`），`launch-with-sysproxy.vbs` 也会原样转发常规启动开关给 `Antigravity.exe`。
5. **根治 Gemini 桌面端登录完跳回登录页**：
   Gemini 桌面端原生 `libcurl` OAuth 模块默认会设置 `CURLOPT_NOPROXY = "*"` 忽略代理环境变量。配置 Gemini 时会自动写入官方支持的用户级注册表开关 `HKCU\Software\Google\GeminiApp\EnableProxyResolver = 1`（`REG_DWORD`，无需管理员权限），让原生 OAuth 走 Windows 系统代理；点击「还原此应用」时会一并清理该键值。

## 注意事项与还原方法

- **任务栏固定图标**：若目标电脑之前已将旧版 `Antigravity` 或 `Gemini` 固定到任务栏，需先右键取消固定，再从开始菜单将新图标重新固定到任务栏。
- **Gemini 桌面端开机自启**：若开启了 Gemini 桌面端的开机自启，系统登录时自动拉起的实例不会经过桌面/开始菜单快捷方式；在独立代理模式下，建议从托盘退出后通过更新后的快捷方式启动（或关闭开机自启）。
- **以后想切换应用、模式或改独立端口**：重新运行一次 `install.ps1` 重新选择即可。
- **如何还原**：
  - **界面按应用一键还原**：打开 `AntigravityProxySetup.exe`，点击对应应用卡片右上角的 **还原此应用** 即可（不会影响另一个应用）。
  - **手动还原**：
    1. 删除桌面的 `Antigravity.lnk` 和/或 `Gemini.lnk`；
    2. 打开 `%APPDATA%\Microsoft\Windows\Start Menu\Programs\`，删除更新后的 `.lnk` 文件，把 `Antigravity.lnk.bak` / `Gemini.lnk.bak` 重命名回对应的 `.lnk`；
    3. 删除 `%APPDATA%\Antigravity\launch-with-sysproxy.vbs` 和/或 `%APPDATA%\gemini\launch-with-sysproxy.vbs`；
    4. *（仅 Gemini）* 在注册表编辑器中删除 `HKCU\Software\Google\GeminiApp` 下的 `EnableProxyResolver` 值（使用界面「还原此应用」时会自动清理）。

## 本地从源码构建
无需安装 Visual Studio 或额外的 .NET SDK，`build.ps1` 直接调用 Windows 内置 `.NET Framework 4.x` 的 `csc.exe` 编译：
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```
输出文件：`dist\AntigravityProxySetup.exe`。
