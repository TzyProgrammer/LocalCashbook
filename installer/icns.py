"""Puts the pictures of an icon for Windows (.ico) in an icon for macOS (.icns). Both hold ordinary PNG pictures."""

import struct
import sys

# What macOS calls a picture of this many pixels wide.
NAMES = {16: b"icp4", 32: b"icp5", 64: b"icp6", 128: b"ic07", 256: b"ic08"}

source, target = sys.argv[1:]
with open(source, "rb") as file:
    ico = file.read()

pictures = b""
_, _, count = struct.unpack_from("<HHH", ico)
for index in range(count):
    width, size, start = struct.unpack_from("<B7xII", ico, 6 + 16 * index)
    name = NAMES.get(width or 256)
    if name:
        pictures += name + struct.pack(">I", 8 + size) + ico[start : start + size]

with open(target, "wb") as file:
    file.write(b"icns" + struct.pack(">I", 8 + len(pictures)) + pictures)
