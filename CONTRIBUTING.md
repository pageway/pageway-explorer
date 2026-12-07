# Contributing to Pageway Explorer

This document contains maintainer and developer instructions. For installation and day-to-day use, see [README.md](README.md) or [README.zh-CN.md](README.zh-CN.md).

## Repository layout

```text
frontend/             Web interface (Svelte and TypeScript) and first-trust page
gateway/              ASP.NET Core gateway: sessions, TLS, and the Windows and Linux file adapters
tests/                 Unit tests for the gateway
packaging/             Build scripts, the NSIS installer, the Debian package, and license texts
assets/                Application logos and installer images
docs/                  Implementation plan
.github/workflows/     Automated packaging and releases
```

## Prerequisites

Build the Windows installers on Windows with:

- .NET SDK 10
- Node.js 24 or later
- NSIS (`choco install nsis`)

Build the Debian package on Debian 12 or Ubuntu 24.04 (amd64) with:

- .NET SDK 10
- Node.js 24 or later
- `dpkg-deb`

Both packages are self-contained. Target computers do not need these tools.

## Clone and build

```powershell
git clone https://github.com/pageway/pageway-explorer.git
cd pageway-explorer
```

Build the Windows installers:

```powershell
# Build both architectures; the frontend is built once
.\packaging\build.ps1 -FrontendOnly
.\packaging\build.ps1 -SkipFrontend -Arch x64
.\packaging\build.ps1 -SkipFrontend -Arch arm64
```

Or build a single installer, including the frontend:

```powershell
.\packaging\build.ps1 -Arch x64
```

Installers are written to `dist/`. They install for all users and require administrator approval.

Build the Debian package:

```bash
npm ci --prefix frontend
npm run build --prefix frontend
dotnet publish gateway/Pageway.Explorer.csproj -c Release -r linux-x64 --self-contained true \
  -p:DebugType=None -p:DebugSymbols=false -o build/publish-linux
mkdir -p dist
python3 packaging/build_deb.py --publish-dir build/publish-linux --frontend-dist frontend/dist \
  --maintainer "Name <email>" --output dist/pageway-explorer_0.1.0_amd64.deb
```

Use the version from `VERSION` in the output file name.

## Development

Run the gateway with a separate data directory and the port that the development server proxies to:

```powershell
dotnet run --project gateway/Pageway.Explorer.csproj -- --listen 127.0.0.1:17174 --data-dir .dev-data
```

Then start the web interface:

```powershell
npm ci --prefix frontend
npm run dev --prefix frontend
```

Open `http://127.0.0.1:5174`. The development server forwards `/api` and `/pageway` to the gateway. Sign in with an account of this computer.

## Checks

Run these checks before submitting changes:

```powershell
dotnet test tests/Pageway.Explorer.Tests/Pageway.Explorer.Tests.csproj
npm run build --prefix frontend
git diff --check
```

`npm run build` also runs the Svelte and TypeScript checks.

For UI changes, also open the actual page in a browser and exercise the golden path and relevant edge cases. Build success and static checks do not replace a sign-in, folder browsing, and shared-folder test on a real Windows or Linux computer when those paths are affected.

Test only with dedicated folders and accounts that you are authorized to use. Never put real Windows or Linux passwords, private keys, certificates with private keys, or other credentials in source files, screenshots, test scripts, logs, issues, or commit messages. Clean up temporary test accounts, browser profiles, processes, and installations after testing.

## Documentation

- `README.md` is the default English GitHub landing page and is written for users.
- `README.zh-CN.md` is the Simplified Chinese counterpart. Keep both files synchronized and use relative paths so GitHub renders images directly.
- `CHANGELOG.md` (English) and `CHANGELOG.zh-CN.md` (Simplified Chinese) contain user-facing changes. Keep the same version sections in both; together they become the GitHub Release description.
- Developer and release instructions belong here rather than expanding the user README.
- `docs/implementation-plan.md` records the implementation phases and the evidence behind them.

## Automated packaging and release

The [`release`](.github/workflows/release.yml) workflow supports manual runs and version tags.

### 1. Build and inspect packages without publishing

1. Push the intended commit to GitHub.
2. Open **Actions → release → Run workflow** and run it from the intended branch.
3. Wait for `check`, `installers`, and `deb` to succeed. `installers` runs the unit tests and builds the web frontend once and then both architectures. `deb` builds the Debian package. Both jobs fail unless `dist` holds exactly the expected files.
4. Download the packages from the workflow run's **Artifacts** section. Each artifact is a single uncompressed file:
   - `Pageway-Explorer-Setup-x.y.z-windows-x64.exe`
   - `Pageway-Explorer-Setup-x.y.z-windows-arm64.exe`
   - `pageway-explorer_x.y.z_amd64.deb`
5. Install and test the downloaded packages.
6. Open the `check` job summary on the run page to preview the description the tag run will put on the GitHub Release page.

A manual run uploads artifacts only; it does not create a GitHub Release.

The Debian package records a maintainer. Set the repository variable `DEB_MAINTAINER` to a `Name <email>` value to replace the default CI signature.

### 2. Prepare version metadata

Before tagging, update the same version in:

- `VERSION`
- `gateway/Pageway.Explorer.csproj`
- `frontend/package.json`
- `frontend/package-lock.json`

Add a matching `## [x.y.z] - YYYY-MM-DD` section to both `CHANGELOG.md` and `CHANGELOG.zh-CN.md`. The `check` job rejects a tag that does not match `VERSION`, and `packaging/release_notes.py` fails if either section is missing.

The script builds the Release description from the English section, followed by the Chinese section inside a collapsed `<details>` block. Preview it locally with:

```bash
python3 packaging/release_notes.py release-notes.md
```

### 3. Publish a release

After the packages and metadata have been verified, create and push a matching tag:

```powershell
git tag v0.1.0
git push origin v0.1.0
```

The tag run rebuilds the three packages and creates a GitHub Release with only those files attached. Its description shows English by default, with Simplified Chinese collapsed below it.

> Pushing a version tag creates a public Release immediately in the current workflow. Do not tag a commit until the manual packages have passed verification. To change an already tagged release, create a new corrective version instead of silently replacing what users downloaded.
