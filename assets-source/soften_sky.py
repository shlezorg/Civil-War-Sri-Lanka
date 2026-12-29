"""Turn a sky picture (Radiance .hdr) and take the glare out of its sun.

Usage: python soften_sky.py <original.hdr> <output.hdr> <degrees to turn> [brightest value]
The game has its own sunlight. Without this, the sun would also be reflected by things in the shade.
Needs numpy.
"""
import sys

import numpy as np


def read(path):
    data = open(path, "rb").read()
    head = data.index(b"\n\n") + 2
    end = data.index(b"\n", head)
    _, height, _, width = data[head:end].split()
    height, width = int(height), int(width)
    at = end + 1
    out = np.zeros((height, 4, width), np.uint8)
    for y in range(height):
        assert data[at:at + 2] == b"\x02\x02", "Only the usual packed kind of .hdr is supported."
        at += 4
        for channel in range(4):
            x = 0
            while x < width:
                n = data[at]
                if n > 128:
                    out[y, channel, x:x + n - 128] = data[at + 1]
                    x += n - 128
                    at += 2
                else:
                    out[y, channel, x:x + n] = np.frombuffer(data, np.uint8, n, at + 1)
                    x += n
                    at += n + 1
    rgbe = out.transpose(0, 2, 1).astype(np.float32)
    return rgbe[..., :3] * np.exp2(rgbe[..., 3:] - 136)


def write(path, a):
    height, width, _ = a.shape
    top = np.maximum(a.max(2), 1e-9)
    exponent = np.floor(np.log2(top)) + 1
    rgbe = np.concatenate([a * np.exp2(8 - exponent)[..., None], (exponent + 128)[..., None]], 2)
    rgbe = np.clip(rgbe, 0, 255).astype(np.uint8)
    with open(path, "wb") as f:
        f.write(b"#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y %d +X %d\n" % (height, width))
        for row in rgbe:
            f.write(bytes([2, 2, width >> 8, width & 255]))
            for channel in range(4):
                line = row[:, channel].tobytes()
                x = 0
                while x < width:
                    same = 1
                    while x + same < width and same < 127 and line[x + same] == line[x]:
                        same += 1
                    if same > 3:
                        f.write(bytes([128 + same, line[x]]))
                        x += same
                        continue
                    n = 1
                    while x + n < width and n < 128 and not line[x + n:x + n + 4] == line[x + n:x + n + 1] * 4:
                        n += 1
                    f.write(bytes([n]) + line[x:x + n])
                    x += n


if __name__ == "__main__":
    sky = read(sys.argv[1])
    y, x = np.unravel_index(sky.sum(2).argmax(), sky.shape[:2])
    print(f"Sun: {x / sky.shape[1] * 360:.1f} degrees across, {90 - y / sky.shape[0] * 180:.1f} degrees high")
    sky = np.roll(sky, round(float(sys.argv[3]) / 360 * sky.shape[1]), 1)
    limit = float(sys.argv[4]) if len(sys.argv) > 4 else 2.5
    sky *= np.minimum(1, limit / np.maximum(sky.max(2, keepdims=True), 1e-9))
    write(sys.argv[2], sky)
