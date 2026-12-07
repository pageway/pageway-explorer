# Pageway Explorer

[English](README.md) | **简体中文**

自托管的网页文件管理器，可运行在 Windows 或 Linux 电脑上。用这台电脑的账户登录，就能在另一台设备的浏览器里浏览它的文件夹。网关运行在存放文件的电脑上，不需要中心服务，也不需要另外的账号体系。

**Everything is a page away.**

[![Release](https://img.shields.io/github/v/release/pageway/pageway-explorer)](https://github.com/pageway/pageway-explorer/releases)
[![Release workflow](https://img.shields.io/github/actions/workflow/status/pageway/pageway-explorer/release.yml)](https://github.com/pageway/pageway-explorer/actions/workflows/release.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE)

> **预览版本。** 0.1.0 支持浏览文件夹和打开共享文件夹，上传、下载、重命名等文件操作尚未包含，详见[路线图](#路线图)。

## 功能

- 运行在存放文件的电脑上，只访问这台电脑能够访问的本地磁盘和共享文件夹。
- 使用这台电脑的 Windows 或 Linux 账户登录。每次请求都以该账户自身的权限执行，不会获得账户原本没有的访问权限。
- 目录列表边枚举边显示，不必等整个文件夹读取完毕。
- 列出这台电脑的位置：Windows 上的主文件夹和磁盘，Linux 上的主文件夹和根目录。
- 在页面里输入另一组凭据，即可打开其他电脑上的共享文件夹。
- 同一个网页端口同时提供 HTTP 和 HTTPS，首次访问时引导信任这台电脑的证书。
- 提供简体中文和英文界面，以及浅色、深色和跟随系统三种外观。
- 提供 Windows x64 和 ARM64 安装包，以及 Linux 的 Debian 软件包。

## 系统要求

Pageway Explorer 支持 Windows 10 及更高版本和 Windows Server 2016 及更高版本，架构为 x64 或 ARM64；Linux 支持 amd64 架构的 Debian 12 和 Ubuntu 24.04。电脑上需要安装 OpenSSH，并允许本地账户使用密码登录；Debian 软件包会通过 apt 安装 OpenSSH。

电脑上不需要 .NET、Node.js、Python 或其他额外的运行环境。

连接设备上请使用较新版本的 Chromium 内核浏览器或 Firefox。

## 安装

从 [Releases](https://github.com/pageway/pageway-explorer/releases/latest) 下载这台电脑对应的软件包：

| 系统 | 文件 |
| --- | --- |
| Windows x64（AMD64） | `Pageway-Explorer-Setup-0.1.0-windows-x64.exe` |
| Windows ARM64 | `Pageway-Explorer-Setup-0.1.0-windows-arm64.exe` |
| Debian 12 / Ubuntu 24.04 | `pageway-explorer_0.1.0_amd64.deb` |

### Windows

双语安装包需要管理员权限，只需配置网页端口，默认是 `7174`。安装程序会注册一个自动启动的 Windows 服务，以本地服务账户运行，因此注销或重启后即使没有人登录，Pageway Explorer 也会继续运行。安装程序还会为 Pageway Explorer 添加防火墙规则。

### Linux

用 apt 安装软件包，依赖会自动处理：

```bash
sudo apt install ./pageway-explorer_0.1.0_amd64.deb
```

安装时会创建系统账户 `pageway-explorer` 并启动服务，端口为 `7174`。要改用其他端口，为服务覆盖这项设置后重启：

```bash
sudo systemctl edit pageway-explorer
```

```ini
[Service]
Environment=Explorer__Listen=*:8443
```

```bash
sudo systemctl restart pageway-explorer
```

### 打开页面

Windows 安装程序的最后一页会列出这台电脑的地址。Linux 上请用这台电脑的 IP 地址加端口。在同一局域网或私有组网内的另一台设备的浏览器中打开：

```text
http://192.168.1.20:7174/
```

电脑的 IP 地址变化后，请改用新地址加原端口。

## 连接

用这台电脑上某个账户的用户名和密码登录。

### 首次连接与证书信任

设备首次通过 HTTP 访问时，Pageway Explorer 会询问如何信任这台电脑的本地证书。

<img src="docs/images/first-trust.zh-CN.png" alt="Pageway Explorer 证书身份确认弹窗" width="720">

- **永久信任并连接**：下载对应平台的信任文件，按页面步骤操作。
- **仅本次继续**：在浏览器的证书警告中继续访问。Chrome 和 Edge 通常在约七天后再次询问。
- **受限模式**：不信任证书，继续使用 HTTP。此时账户、密码和文件信息都未加密传输。

本地证书颁发机构的适用范围限定为这台电脑的名称和私有网络地址。电脑的 IP 地址变化后，Pageway Explorer 会重新签发网站证书，不需要重新导入根证书。

> **安全提示：** 不要把 Pageway Explorer 的端口直接开放到公网，请使用可信的局域网或私有组网。

## 浏览

侧栏列出了这台电脑的位置。可以在地址栏里直接输入文件夹路径，也可以双击列表中的文件夹。工具栏提供后退、前进、上级和刷新。

<img src="docs/images/browse.zh-CN.png" alt="Pageway Explorer 文件夹列表" width="920">

- **Windows 路径**：`C:\Users` 这样的本地路径，以及 `\\server\share` 这样的共享文件夹。
- **Linux 路径**：`/home` 这样的绝对路径。

每个文件夹的访问都由操作系统按登录账户的权限检查，账户无权打开的文件夹会显示为拒绝访问。

### 需要其他凭据的共享文件夹

共享文件夹拒绝访问时，在页面里选择**输入共享凭据**，输入该共享专用的用户名和密码。Pageway Explorer 只在本次登录期间保留这组凭据，注销时断开连接。Windows 的每次登录会话对同一台电脑只接受一组凭据，如果与现有连接冲突，会给出提示而不会应用。

### 登录会话

登录后 30 分钟无操作，或登录满 12 小时，会话即结束。密码只在登录时发送，不会保存。

## 设置与卸载

在登录页或工具栏的**设置**里选择语言和外观。

### Windows

重新运行安装程序可以修改网页端口。日志和本地证书保存在 `%ProgramData%\Pageway Explorer`：

```text
gateway.log
tls\
```

在 Windows 的**已安装的应用**中卸载 Pageway Explorer。卸载程序会询问是否同时删除日志和证书。静默卸载会将它们一并删除：

```powershell
& "$env:ProgramFiles\Pageway Explorer\uninstall.exe" /S
```

### Linux

卸载软件包会停止服务：

```bash
sudo apt remove pageway-explorer
```

卸载和清除都会保留 `/var/lib/pageway-explorer` 和 `pageway-explorer` 账户，这样重新安装后证书仍然受信任。不再需要时可以手动删除：

```bash
sudo rm -rf /var/lib/pageway-explorer
sudo deluser --system pageway-explorer
```

## 路线图

Pageway Explorer 的目标是让浏览器里的日常文件操作尽量接近系统自带的文件管理器。基础部分已在 0.1.0 完成。除标注已完成的内容外，以下都是后续目标，不是当前已有的功能。

### 阶段一：基础（0.1.0 已完成）

- 用这台电脑的 Windows 或 Linux 账户登录，每次请求都以该账户的权限执行。
- 浏览本地文件夹和共享文件夹，目录列表边枚举边显示，共享文件夹可以使用单独的凭据。
- 同一个端口提供 HTTP 和 HTTPS，首次访问时引导信任证书。
- Windows x64 和 ARM64 安装包、Debian 软件包、简体中文和英文界面、三种外观。

### 阶段二：文件界面

导航、排序、列表和网格视图、选择、键盘操作、右键菜单、框选，以及长目录的平滑滚动。

### 阶段三：Windows 文件操作

完整的文件信息和属性、多文件上传、下载、重名冲突、取消，以及登录会话结束后的恢复。

### 阶段四：Linux 文件操作

通过 OpenSSH 上传和下载，包括只读文件夹、中断的传输和大文件。

### 不打算支持

- 中心服务、独立的账号体系，或经由其他服务器中转。
- 获得登录账户原本没有的访问权限。

## 架构

```text
浏览器 ── HTTPS ──> Pageway Explorer 网关 ── Windows 登录与逐请求身份 ──> 本地磁盘和共享文件夹（SMB）
                                           └── Linux 登录与 SFTP ──> 这台电脑的 OpenSSH 服务
```

网关负责网页、会话和 TLS。在 Windows 上，每次登录建立一个 Windows 会话，每个请求都以该身份读取文件。在 Linux 上，每次登录向这台电脑的 OpenSSH 服务打开一条 SFTP 连接，并在启动时校验其主机密钥。

## 开发

构建步骤、仓库结构、检查项和发布流程见 [CONTRIBUTING.md](CONTRIBUTING.md)。面向用户的变更记录在 [CHANGELOG.zh-CN.md](CHANGELOG.zh-CN.md)。

## 许可证

Pageway Explorer 基于 [MIT 许可证](LICENSE) 发布。

感谢 [SSH.NET](https://github.com/sshnet/SSH.NET) 提供 Linux 上使用的 SSH 和 SFTP 客户端。
