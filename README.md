# Pageway Explorer

**English** | [简体中文](README.zh-CN.md)

Self-hosted file explorer for a Windows or Linux computer, delivered through its own web page. Sign in with an account of that computer and browse its folders from a browser on another device. The gateway runs on the computer that holds the files; no central service or separate account system is required.

**Everything is a page away.**

[![Release](https://img.shields.io/github/v/release/pageway/pageway-explorer)](https://github.com/pageway/pageway-explorer/releases)
[![Release workflow](https://img.shields.io/github/actions/workflow/status/pageway/pageway-explorer/release.yml)](https://github.com/pageway/pageway-explorer/actions/workflows/release.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE)

> **Preview release.** Version 0.1.0 browses folders and opens shared folders. Upload, download, rename, and other file operations are not included yet. See the [Roadmap](#roadmap).

## Features

- Runs on the computer that holds the files and reaches only local drives and shared folders that this computer can access.
- Signs in with a Windows or Linux account of that computer. Every request runs with that account's own permissions, and nothing is granted beyond what the account can already open.
- Streams folder listings, so entries appear while enumeration continues.
- Lists this computer's locations: the home folder and drives on Windows, the home folder and the root directory on Linux.
- Opens shared folders on other computers with their own credentials, entered in the page.
- Serves HTTP and HTTPS on one web port and guides the first visit through trusting this computer's certificate.
- Provides English and Simplified Chinese interfaces and light, dark, and system themes.
- Ships x64 and ARM64 installers for Windows and a Debian package for Linux.

## Requirements

Pageway Explorer supports Windows 10 or later and Windows Server 2016 or later, on x64 or ARM64. On Linux, it supports Debian 12 and Ubuntu 24.04 on amd64. The computer needs OpenSSH installed and must allow local accounts to sign in with a password; the Debian package installs OpenSSH through apt.

The computer needs no .NET, Node.js, Python, or other additional runtime.

Use a current Chromium-based browser or Firefox on the connecting device.

## Install

Download the package for this computer from [Releases](https://github.com/pageway/pageway-explorer/releases/latest):

| System | File |
| --- | --- |
| Windows x64 (AMD64) | `Pageway-Explorer-Setup-0.1.0-windows-x64.exe` |
| Windows ARM64 | `Pageway-Explorer-Setup-0.1.0-windows-arm64.exe` |
| Debian 12 / Ubuntu 24.04 | `pageway-explorer_0.1.0_amd64.deb` |

### Windows

The bilingual installer requires administrator approval. Only the web port needs to be configured; the default is `7174`. Setup installs an automatic Windows service that runs under the local service account, so Pageway Explorer keeps running after sign-out or a restart with nobody signed in. It also adds a firewall rule for Pageway Explorer.

### Linux

Install the package with apt, which resolves the dependencies:

```bash
sudo apt install ./pageway-explorer_0.1.0_amd64.deb
```

Setup creates the system account `pageway-explorer` and starts the service on port `7174`. To use another port, override the setting for the service and restart it:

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

### Open the page

The last page of the Windows installer lists this computer's addresses. On Linux, combine this computer's IP address with the port. Open one of them in a browser on another device on the same LAN or private overlay network:

```text
http://192.168.1.20:7174/
```

If the computer's IP address changes, use the new address with the same port.

## Connect

Sign in with the user name and password of an account on this computer.

### First connection and certificate trust

When a device first connects over HTTP, Pageway Explorer asks how to trust this computer's local certificate.

<img src="docs/images/first-trust.png" alt="Pageway Explorer certificate identity confirmation" width="720">

- **Trust permanently and connect**: download the trust file for your platform and follow the on-screen steps.
- **Continue this time only**: continue through the browser's certificate warning. Chrome and Edge normally ask again after about seven days.
- **Limited mode**: stay on HTTP without trusting the certificate. Account names, passwords, and file information then travel unencrypted.

The local certificate authority is restricted to this computer's name and private-network addresses. Pageway Explorer replaces the website certificate when local IP addresses change, without requiring the root certificate to be imported again.

> **Security:** do not expose the Pageway Explorer port directly to the public internet. Use a trusted LAN or a private overlay network.

## Browse

The sidebar lists this computer's locations. Use the address bar to open a folder directly, or double-click a folder in the list. The toolbar provides back, forward, up, and refresh.

<img src="docs/images/browse.png" alt="Pageway Explorer folder listing" width="920">

- **Windows paths**: local paths such as `C:\Users`, and shared folders such as `\\server\share`.
- **Linux paths**: absolute paths such as `/home`.

Access to every folder is checked by the operating system with the permissions of the signed-in account. A folder that the account cannot open is reported as access denied.

### Shared folders that need other credentials

When a shared folder denies access, choose **Enter share credentials** in the page and enter the user name and password for that share. Pageway Explorer remembers the credentials for the current sign-in only and drops the connection at sign-out. Windows accepts one set of credentials per computer for each sign-in session; a conflicting set is reported instead of being applied.

### Sign-in sessions

A sign-in ends after 30 minutes without activity or 12 hours after it began. The password is sent only at sign-in and is not stored.

## Settings and uninstall

Choose the language and appearance in **Settings** on the sign-in page or in the toolbar.

### Windows

Run the installer again to change the web port. Logs and local certificates are stored in `%ProgramData%\Pageway Explorer`:

```text
gateway.log
tls\
```

Uninstall Pageway Explorer from Windows **Installed apps**. The uninstaller asks whether to also remove logs and certificates. Silent uninstall removes them:

```powershell
& "$env:ProgramFiles\Pageway Explorer\uninstall.exe" /S
```

### Linux

Removing the package stops the service:

```bash
sudo apt remove pageway-explorer
```

Removal and purge keep `/var/lib/pageway-explorer` and the `pageway-explorer` account, so that the certificate stays trusted after reinstalling. Delete them manually when they are no longer needed:

```bash
sudo rm -rf /var/lib/pageway-explorer
sudo deluser --system pageway-explorer
```

## Roadmap

Pageway Explorer aims to handle everyday file tasks in the browser as closely as possible to the file manager built into each system. The foundation was completed in 0.1.0. Except for items marked as done, these are future goals rather than current features.

### Phase 1 — Foundation (done in 0.1.0)

- Sign in with a Windows or Linux account of this computer, with every request running under that account's permissions.
- Browsing local folders and shared folders, with streamed listings and separate credentials for shared folders.
- HTTP and HTTPS on one web port, with the first-visit trust prompt.
- Windows installers for x64 and ARM64, a Debian package, English and Simplified Chinese, and light, dark, and system themes.

### Phase 2 — File interface

Navigation, sorting, list and grid views, selection, keyboard operation, context menus, drag selection, and smooth scrolling of long folders.

### Phase 3 — Windows file operations

Complete file details and properties, upload of multiple files, download, name conflicts, cancellation, and recovery when a sign-in ends.

### Phase 4 — Linux file operations

Upload and download through OpenSSH, including read-only folders, interrupted transfers, and large files.

### Not planned

- A central service, a separate account system, or relaying through another server.
- Granting access beyond what the signed-in account can already open.

## Architecture

```text
Browser ── HTTPS ──> Pageway Explorer gateway ── Windows sign-in and per-request identity ──> Local drives and shared folders (SMB)
                                             └── Linux sign-in and SFTP ──> This computer's OpenSSH service
```

The gateway handles the web page, sessions, and TLS. On Windows, each sign-in starts a Windows session and each request reads files with that identity. On Linux, each sign-in opens an SFTP connection to this computer's OpenSSH service and verifies its host key at startup.

## Development

Build instructions, repository layout, checks, and the release process are in [CONTRIBUTING.md](CONTRIBUTING.md). User-facing changes are recorded in [CHANGELOG.md](CHANGELOG.md).

## License

Pageway Explorer is available under the [MIT License](LICENSE).

Thanks to [SSH.NET](https://github.com/sshnet/SSH.NET) for the SSH and SFTP client used on Linux.
