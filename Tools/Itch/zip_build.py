"""Zips a web build for itch.io, with index.html at the top and forward slashes in every path.

    python -I -X utf8 Tools/Itch/zip_build.py Builds/WebGL Builds/Itch/LuckyRoll-WebGL.zip
"""
import os
import sys
import zipfile


def game_files(source):
    """The page and the files of the latest build, leaving out anything else left in the folder."""
    yield os.path.join(source, "index.html")

    build = os.path.join(source, "Build")
    for name in sorted(os.listdir(build)):
        if os.path.isfile(os.path.join(build, name)):
            yield os.path.join(build, name)

    assets = os.path.join(source, "StreamingAssets")
    for folder, _, names in os.walk(assets):
        for name in names:
            yield os.path.join(folder, name)


def main():
    source, target = sys.argv[1], sys.argv[2]
    with zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
        for path in game_files(source):
            archive.write(path, os.path.relpath(path, source).replace(os.sep, "/"))

    with zipfile.ZipFile(target) as archive:
        for entry in archive.infolist():
            print(f"{entry.filename}  {entry.file_size // 1024} KB")
    print(f"{os.path.getsize(target) // 1048576} MB in all")


if __name__ == "__main__":
    main()
