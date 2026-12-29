"""Draw our own cloth patterns and the water ripples. Usage: python make_cloth.py <output folder>"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

N = 1024
y, x = np.mgrid[:N, :N].astype(np.float32) / N
rng = np.random.default_rng(4)


def save(a, path):
    thread = 1 + 0.05 * np.sin(x * N * np.pi / 2)[..., None] + 0.05 * np.sin(y * N * np.pi / 2)[..., None]
    Image.fromarray(np.clip(a * thread + rng.normal(0, 3, a.shape), 0, 255).astype(np.uint8)).save(path, quality=92)


def saree(ground, border, dot):
    """The border is along the bottom edge. Small woven dots cover the rest."""
    a = np.ones((N, N, 3), np.float32) * ground
    gx, gy = x * 16, y * 16
    shift = (np.floor(gy) % 2) * 0.5
    d = ((gx + shift) % 1 - 0.5) ** 2 + (gy % 1 - 0.5) ** 2
    a[d < 0.012] = dot
    edge = y > 0.88
    a[edge] = border
    a[(y > 0.895) & (y < 0.905)] = dot
    a[(y > 0.975) & (y < 0.985)] = dot
    zig = np.abs((x * 32) % 1 - 0.5) * 0.05 + 0.925
    a[(np.abs(y - zig) < 0.006)] = dot
    return a


def sarong(ground, dark, thin):
    a = np.ones((N, N, 3), np.float32) * ground
    for c in (x, y):
        p = (c * 6) % 1
        a[p < 0.22] = a[p < 0.22] * 0.5 + np.array(dark) * 0.5
        a[np.abs(p - 0.6) < 0.025] = thin
    return a


def ripples(path):
    """A tiling normal map from a sum of waves."""
    h = np.zeros((N, N), np.float32)
    for _ in range(70):
        kx, ky = rng.integers(-22, 23, 2)
        k = np.hypot(kx, ky)
        if k < 3:
            continue
        h += np.sin(2 * np.pi * (kx * x + ky * y) + rng.uniform(0, 6.3)) / k ** 1.1
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 14
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 14
    n = np.dstack([-dx, dy, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8)).save(path)


out = Path(sys.argv[1])
save(saree((158, 74, 98), (92, 24, 44), (226, 190, 120)), out / "saree_rose.jpg")
save(saree((196, 150, 62), (34, 74, 66), (240, 226, 190)), out / "saree_gold.jpg")
save(sarong((176, 184, 196), (50, 66, 104), (120, 48, 44)), out / "sarong_blue.jpg")
ripples(out / "water_normal.png")
