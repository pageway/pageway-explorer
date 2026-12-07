#!/usr/bin/env python3
"""Stage a self-contained .NET amd64 package, then invoke dpkg-deb."""
import argparse
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[1]
DEPENDENCIES = "openssh-server, adduser, init-system-helpers, systemd"
NOTICE = re.compile(r"^(?:(?:third[._ -]?party[._ -]?)?(?:licen[cs]es?|notices?)|copying|copyright|authors)(?:$|[._-])", re.I)


class BuildError(Exception):
    pass


def copy_file(source, target, mode=0o644):
    source, target = Path(source), Path(target)
    if source.is_symlink() or not source.is_file():
        raise BuildError(f"Missing or symlinked package input: {source}")
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(source, target)
    target.chmod(mode)


def copy_tree(source, target):
    source = Path(source)
    if source.is_symlink() or not source.is_dir():
        raise BuildError(f"Missing or symlinked asset directory: {source}")
    for item in sorted(source.rglob("*")):
        if item.is_symlink():
            raise BuildError(f"Symlinked package asset is not allowed: {item}")
        relative = item.relative_to(source)
        if item.is_dir():
            (target / relative).mkdir(parents=True, exist_ok=True)
        elif item.is_file():
            copy_file(item, target / relative)
        else:
            raise BuildError(f"Nonregular package asset: {item}")


def collect_npm_notices(frontend, destination, extra):
    lock = json.loads((frontend.parent / "package-lock.json").read_text(encoding="utf-8"))
    if lock.get("lockfileVersion") not in (2, 3):
        raise BuildError("Frontend package-lock v2/v3 is required for license collection.")
    index = []
    for relative, metadata in sorted(lock["packages"].items()):
        if not relative:
            continue
        if not relative.startswith("node_modules/") or ".." in Path(relative).parts:
            raise BuildError(f"Unsupported frontend dependency location: {relative}")
        source = frontend.parent / relative
        if not source.is_dir():
            if metadata.get("optional"):
                continue
            raise BuildError(f"Missing frontend dependency source: {source}")
        installed = json.loads((source / "package.json").read_text(encoding="utf-8"))
        if installed.get("version") != metadata.get("version"):
            raise BuildError(f"Frontend dependency version differs from lock: {source}")
        package_name = relative.removeprefix("node_modules/")
        found = [name for name in sorted(os.listdir(source))
                 if NOTICE.match(name) and (source / name).is_file() and (source / name).stat().st_size]
        target = destination / "npm" / package_name
        fallback = extra / "npm" / package_name / metadata["version"] if extra is not None else None
        if found:
            for name in found:
                copy_file(source / name, target / name)
        elif fallback is not None and fallback.is_dir() and any(fallback.rglob("*")):
            # Upstream ships no license text; keep the package metadata that declares its license.
            copy_tree(fallback, target)
        else:
            raise BuildError(f"No license text found in {source}; add it to packaging/licenses/npm/{package_name}/{metadata['version']}.")
        index.append({"kind": "npm", "name": installed.get("name", relative), "version": metadata.get("version"),
                      "license": installed.get("license"), "author": installed.get("author"), "repository": installed.get("repository")})
    (destination / "index.json").write_text(json.dumps(index, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def stage_package(stage, project, publish_dir, frontend, version, licenses, *, maintainer):
    if not re.fullmatch(r"[^<>\r\n]+ <[^\s<>@]+@[^\s<>@]+>", maintainer):
        raise BuildError("Maintainer must be a name and email address, without control characters.")
    if not re.fullmatch(r"[0-9][A-Za-z0-9.+~:-]*", version):
        raise BuildError("Invalid Debian version.")
    if not (publish_dir / "pageway-explorer").is_file():
        raise BuildError("Publish directory must contain the pageway-explorer apphost.")
    if not (publish_dir / "pageway-explorer.dll").is_file():
        raise BuildError("Publish directory must contain pageway-explorer.dll.")
    if not (frontend / "index.html").is_file() or not (frontend / "trust.html").is_file():
        raise BuildError("Frontend dist must include index.html and trust.html.")
    if any(stage.iterdir()):
        raise BuildError("Package staging directory must be empty.")
    copy_tree(publish_dir, stage / "usr/lib/pageway-explorer")
    (stage / "usr/lib/pageway-explorer/pageway-explorer").chmod(0o755)
    # The apphost resolves its directory through /proc/self/exe, so a symlink entry point works.
    (stage / "usr/bin").mkdir(parents=True)
    (stage / "usr/bin/pageway-explorer").symlink_to("../lib/pageway-explorer/pageway-explorer")
    copy_tree(frontend, stage / "usr/share/pageway-explorer/web")
    copy_file(project / "packaging/pageway-explorer.service", stage / "lib/systemd/system/pageway-explorer.service")
    copy_file(project / "LICENSE", stage / "usr/share/doc/pageway-explorer/copyright")
    copy_file(licenses / "dotnet" / "LICENSE.txt", stage / "usr/share/doc/pageway-explorer/licenses/dotnet/LICENSE.txt")
    copy_file(licenses / "sshnet" / "LICENSE", stage / "usr/share/doc/pageway-explorer/licenses/sshnet/LICENSE")
    collect_npm_notices(frontend, stage / "usr/share/doc/pageway-explorer/licenses", licenses)
    control = stage / "DEBIAN"
    control.mkdir()
    installed_size = sum(item.stat().st_size for item in stage.rglob("*") if item.is_file() and not item.is_symlink()) // 1024 + 1
    (control / "control").write_text(
        f"Package: pageway-explorer\nVersion: {version}\nArchitecture: amd64\n"
        f"Section: net\nPriority: optional\nMaintainer: {maintainer}\n"
        f"Depends: {DEPENDENCIES}\nInstalled-Size: {installed_size}\n"
        "Description: Browser file explorer gateway for the local machine\n"
        " Self-contained .NET gateway that signs in local system accounts over the\n"
        " machine's own loopback OpenSSH and serves a browser file explorer. Host\n"
        " SSH keys are pinned at startup; the dedicated service account is\n"
        " unprivileged.\n", encoding="utf-8")
    for name in ("preinst", "postinst", "prerm", "postrm"):
        copy_file(project / "packaging" / name, control / name, 0o755)
    for directory in (stage, *[item for item in stage.rglob("*") if item.is_dir()]):
        directory.chmod(0o755)
    for file in stage.rglob("*"):
        if file.is_file() and not file.is_symlink() and not file.stat().st_mode & 0o111:
            file.chmod(0o644)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--publish-dir", type=Path, required=True, help="Self-contained linux-x64 publish output")
    parser.add_argument("--frontend-dist", type=Path, required=True, help="Frontend dist, with package-lock/node_modules in its parent")
    parser.add_argument("--version", help="Debian package version (defaults to VERSION)")
    parser.add_argument("--maintainer", required=True, help="Release maintainer in Debian Name <email> format")
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--licenses", type=Path, default=ROOT / "packaging/licenses", help="dotnet/LICENSE.txt and sshnet/LICENSE inputs")
    args = parser.parse_args()
    try:
        output = args.output.absolute()
        if output.exists() or not output.parent.is_dir():
            raise BuildError("Output must be a new file in an existing directory.")
        tool = shutil.which("dpkg-deb")
        if tool is None:
            raise BuildError("dpkg-deb is required; run packaging on a Debian build host (no installation is performed).")
        version = args.version if args.version is not None else (ROOT / "VERSION").read_text(encoding="utf-8").strip()
        with tempfile.TemporaryDirectory(prefix="pageway-explorer-deb-") as temporary:
            stage = Path(temporary)
            stage_package(stage, ROOT, args.publish_dir.resolve(), args.frontend_dist.resolve(), version,
                          args.licenses.resolve(), maintainer=args.maintainer)
            subprocess.run([tool, "--root-owner-group", "--build", str(stage), str(output)], check=True)
        print(output)
    except (BuildError, OSError, ValueError, subprocess.CalledProcessError) as error:
        print(str(error), file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
