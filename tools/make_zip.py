#!/usr/bin/env python3
"""Build dist/ResolutionUnlock-<version>.zip from the files in this repository.

The plugin DLL comes from dist/ResolutionUnlock.dll when present, or from a
Release build in src/ResolutionUnlock/bin/Release/netstandard2.0/.
"""

import os
import sys
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
VERSION = "1.3.0"
OUT = os.path.join(ROOT, "dist", f"ResolutionUnlock-{VERSION}.zip")

DLL_CANDIDATES = [
    os.path.join(ROOT, "dist", "ResolutionUnlock.dll"),
    os.path.join(ROOT, "src", "ResolutionUnlock", "bin", "Release", "netstandard2.0", "ResolutionUnlock.dll"),
]

FILES = [
    ("README.md", "README.md"),
    ("INSTALL.txt", "INSTALL.txt"),
    ("LICENSE", "LICENSE"),
    ("THIRD-PARTY-NOTICES.md", "THIRD-PARTY-NOTICES.md"),
]


def main():
    dll = next((p for p in DLL_CANDIDATES if os.path.isfile(p)), None)
    if dll is None:
        sys.exit("missing DLL: build the plugin first, or put it in dist/ResolutionUnlock.dll")

    for src, _ in FILES:
        path = os.path.join(ROOT, src)
        if not os.path.isfile(path):
            sys.exit(f"missing: {path}")

    entries = [(os.path.join(ROOT, src), name) for src, name in FILES]
    entries.append((dll, "BepInEx/plugins/ResolutionUnlock.dll"))

    tmp = OUT + ".tmp"
    with zipfile.ZipFile(tmp, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for path, name in entries:
            z.write(path, name)

    os.replace(tmp, OUT)
    print(f"{OUT} ({os.path.getsize(OUT)} bytes)")
    with zipfile.ZipFile(OUT) as z:
        for info in z.infolist():
            print(f"  {info.filename} {info.file_size} -> {info.compress_size}")


if __name__ == "__main__":
    main()
