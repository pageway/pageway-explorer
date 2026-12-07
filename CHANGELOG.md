# Changelog

**English** | [简体中文](CHANGELOG.zh-CN.md)

## [0.1.0] - 2026-12-07

First preview release. This version browses folders; file operations are not included yet.

### Added

- Sign in with a Windows or Linux account of this computer. Every request runs with that account's own permissions, and no separate account system is needed.
- Browse local folders with listings that stream in while the folder is still being read. The sidebar lists the home folder and drives on Windows, and the home folder and root directory on Linux.
- Navigate with the address bar and with back, forward, up, and refresh.
- Open shared folders on other computers with their own credentials, entered in the page and kept only for the current sign-in.
- Serve HTTP and HTTPS on one web port. The first visit guides through trusting this computer's certificate, continuing once, or staying on HTTP.
- Provide English and Simplified Chinese interfaces and light, dark, and system themes.
- Ship a Windows installer for x64 and ARM64 that installs an automatic service and a firewall rule, and a Debian package for Debian 12 and Ubuntu 24.04 that runs under a dedicated system account.

### Known limitations

- This release is read-only. Upload, download, rename, deletion, and other file operations are not included yet.
