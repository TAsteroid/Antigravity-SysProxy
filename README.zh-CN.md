# Antigravity 代理启动包（Windows）

**[English](./README.md)** | **简体中文**

---

这是一个**自包含、非覆盖式**的 Windows 一键配置工具：自动检测 Antigravity 安装位置与当前可用的系统代理端口，支持**「跟随 Windows 系统代理」和「仅 Antigravity 单独走代理（不动系统代理）」两种模式**，支持填写本机端口或局域网/自定义 `IP:端口`，并以非覆盖方式同步 `settings.json`。

## 目录文件说明

| 文件 | 作用 |
| :--- | :--- |
| `install.ps1` | **自包含一键安装脚本**（已内嵌启动脚本逻辑，单独拷贝这一份 `.ps1` 文件到别的电脑也能运行）：<br>1. 自动检测 `Antigravity.exe` 安装位置（依次检查 `-ExePath`、已有快捷方式、运行进程、卸载注册表、默认/常见目录与 `PATH`，未找到时支持手动输入）；<br>2. 自动检测当前 Windows 系统代理状态与端口连通性，并扫描本地常见代理端口（`7890`、`7897`、`7891`、`10809`、`10808`、`1080`、`1081`、`8080`、`8888`、`20171`、`2080`）；<br>3. 让用户自由选择 **模式 1（跟随系统代理）** 或 **模式 2（仅 Antigravity 单独走代理）**，并支持填写纯端口号（如 `7890`）或自定义 `IP:端口`（如 `192.168.1.10:7890`）；<br>4. 生成 `%APPDATA%\Antigravity\launch-with-sysproxy.vbs`；<br>5. 备份原开始菜单快捷方式（`.bak`），并在桌面与开始菜单生成新的 `Antigravity.lnk`（自动保留已有插件或自定义启动参数，例如 `antigravity-usage-monitor` 所需的 `--remote-debugging-port=0`）。 |
| `launch-with-sysproxy.vbs` | 代理启动脚本（由 `install.ps1` 自动生成到 `%APPDATA%\Antigravity\`，此处保留一份独立副本便于查看）：注入 `HTTP_PROXY` / `HTTPS_PROXY` / `ALL_PROXY` / `NO_PROXY`，以**非覆盖合并方式**同步 `settings.json`，在独立模式下还会附加 `--proxy-server` 启动 `Antigravity.exe`。 |
| `README.md` | 英文使用指南。 |
| `README.zh-CN.md` | 简体中文使用指南（本文件）。 |

## 两种模式如何选择？

1. **模式 1：跟随 Windows 系统代理（默认）**
   - 每次启动 Antigravity 时读取 Windows 注册表里的系统代理开关和端口。
   - 以后在代理软件里改端口或开关系统代理，**不用改任何脚本**，从托盘退出重开 Antigravity 即可自动生效。
   - 安装时也可顺便一键把 Windows 系统代理设为指定的本机端口或 `IP:端口`。
2. **模式 2：仅 Antigravity 单独走代理（不改系统代理）**
   - **完全不动 Windows 系统代理**（电脑上其他软件保持直连或保留原有设置）。
   - 让 Antigravity（包括后台 `language_server.exe`、MCP 插件和内置浏览器）固定走你指定的本机端口或局域网/宿主机 `IP:端口`——适合平时不开系统代理、靠浏览器插件分流或虚拟机连宿主机的场景。

## 新电脑使用步骤

### 1. 一键运行（推荐，仅拷 `install.ps1` 即可）
1. 在目标 Windows 电脑的脚本所在文件夹空白处右键 **在终端中打开**（或在地址栏输入 `powershell` 回车）。
2. 执行：
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\install.ps1
   ```
3. 按提示选择模式 `1`（跟随系统代理）或 `2`（仅 Antigravity 单独走代理），再直接回车沿用检测到的端口，或输入自定义端口号（如 `7890`）/ `IP:端口`（如 `192.168.1.10:7890`）。

### 2. 命令行静默 / 指定参数用法（可选）
```powershell
# 模式 1：跟随系统代理，并把系统代理设为 127.0.0.1:7890
powershell -ExecutionPolicy Bypass -File .\install.ps1 -Mode System -Port 7890

# 模式 2：不动系统代理，仅让 Antigravity 走指定局域网/自定义 IP:端口
powershell -ExecutionPolicy Bypass -File .\install.ps1 -Mode Dedicated -ProxyAddress "192.168.1.10:7890"

# 指定自定义 Antigravity.exe 路径
powershell -ExecutionPolicy Bypass -File .\install.ps1 -ExePath "D:\Apps\Antigravity\Antigravity.exe"

# 跳过代理设置检查，仅按跟随系统代理模式安装启动器与快捷方式
powershell -ExecutionPolicy Bypass -File .\install.ps1 -SkipProxyCheck -NonInteractive

# 显式追加自定义启动参数（如不需要保留旧快捷方式里的参数，可附加 -NoPreserveArgs）
powershell -ExecutionPolicy Bypass -File .\install.ps1 -ExtraArgs "--remote-debugging-port=0"
```

### 3. 启动与验证
- 如果目标电脑此时正在运行 Antigravity，请先**在桌面右下角系统托盘右键 Antigravity 图标 → 选择 Quit / Exit 彻底退出**（仅点右上角 `×` 只会最小化到托盘，不会重启后台进程）。
- 双击桌面或开始菜单中新的 `Antigravity` 快捷方式启动即可。

## 核心特性说明

1. **不覆盖 `settings.json` 原有配置**：
   每次启动同步 `%APPDATA%\Antigravity\User\settings.json` 和 `%APPDATA%\Antigravity IDE\User\settings.json` 时，会保留原有的主题、字体、插件设置和 `//` 注释，仅更新或插入 `http.proxy`、`http.proxySupport`、`http.proxyStrictSSL` 三个字段（若原文件不存在则新建）。
2. **支持自定义 `IP:端口` 与纯端口**：
   输入纯数字（如 `7890`）自动按 `127.0.0.1:7890` 处理；输入 `192.168.1.10:7890` 可直接连接局域网设备或虚拟机宿主机代理。
3. **自动适配不同电脑的用户名和安装路径**：
   不写死用户名，且支持自动探测非默认安装位置的 `Antigravity.exe`。
4. **兼容插件与自定义启动参数**：
   安装或重跑配置时会自动继承并去重保留已有启动参数（如 `antigravity-usage-monitor` 依赖的 `--remote-debugging-port=0`），`launch-with-sysproxy.vbs` 也会原样转发常规启动开关给 `Antigravity.exe`。

## 注意事项与还原方法

- **任务栏固定图标**：若目标电脑之前已将旧版 `Antigravity` 固定到任务栏，需先右键取消固定，再从开始菜单将新图标重新固定到任务栏。
- **以后想切换模式或改独立端口**：重新运行一次 `install.ps1` 选择对应模式即可。
- **如何还原**：
  1. 删除桌面的 `Antigravity.lnk`；
  2. 打开 `%APPDATA%\Microsoft\Windows\Start Menu\Programs\`，删除 `Antigravity.lnk`，把 `Antigravity.lnk.bak` 重命名回 `Antigravity.lnk`；
  3. 删除 `%APPDATA%\Antigravity\launch-with-sysproxy.vbs`。
