#!/usr/bin/env python3
"""Build dist/ResolutionUnlock-<version>.zip from the files in this repository."""

import os
import sys
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
VERSION = "1.3.0"
OUT = os.path.join(ROOT, "dist", f"ResolutionUnlock-{VERSION}.zip")

ENTRIES = [
    ("README.md", "README.md"),
    ("INSTALL.txt", "INSTALL.txt"),
    ("LICENSE", "LICENSE"),
    ("THIRD-PARTY-NOTICES.md", "THIRD-PARTY-NOTICES.md"),
    ("dist/ResolutionUnlock.dll", "BepInEx/plugins/ResolutionUnlock.dll"),
]


def main():
    for src, _ in ENTRIES:
        path = os.path.join(ROOT, src)
        if not os.path.isfile(path):
            sys.exit(f"missing: {path}")

    tmp = OUT + ".tmp"
    with zipfile.ZipFile(tmp, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for src, name in ENTRIES:
            z.write(os.path.join(ROOT, src), name)

    os.replace(tmp, OUT)
    print(f"{OUT} ({os.path.getsize(OUT)} bytes)")
    with zipfile.ZipFile(OUT) as z:
        for info in z.infolist():
            print(f"  {info.filename} {info.file_size} -> {info.compress_size}")


if __name__ == "__main__":
    main()
