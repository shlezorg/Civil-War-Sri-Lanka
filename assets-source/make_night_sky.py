"""Paint the two skies of Mission 1: a moonless hour before dawn, and first light.

Usage: python make_night_sky.py <night.hdr> <dawn.hdr>
The stars are placed at random. They are not a map of the real sky. Needs numpy.
"""
import sys

import numpy as np

from soften_sky import write

W, H = 2048, 1024
rng = np.random.default_rng(24)


def smooth_noise(across, down):
    """Soft cloud shapes that join at the left and right edges."""
    grid = rng.random((down + 1, across))
    grid = np.concatenate([grid, grid[:, :1]], 1)
    y, x = np.linspace(0, down, H, endpoint=False), np.linspace(0, across, W, endpoint=False)
    iy, ix = y.astype(int), x.astype(int)
    fy, fx = y - iy, x - ix
    fy, fx = (fy * fy * (3 - 2 * fy))[:, None], (fx * fx * (3 - 2 * fx))[None]
    a = grid[iy][:, ix] * (1 - fx) + grid[iy][:, ix + 1] * fx
    b = grid[iy + 1][:, ix] * (1 - fx) + grid[iy + 1][:, ix + 1] * fx
    return a * (1 - fy) + b * fy


high = np.linspace(90, -90, H)[:, None]
turn = np.linspace(-180, 180, W, endpoint=False)[None]
up = np.clip(high / 90, 0, 1)
sky = np.array([0.012, 0.022, 0.055]) * (1 - 0.55 * up[..., None] ** 0.6)
# The pale band low in the east, warm at the bottom and blue above.
# Measured around the circle, so that the left and right edges of the picture meet.
near = np.exp(-(((turn - 72 + 180) % 360 - 180) / 62) ** 2)
sky = sky + near[..., None] * (np.exp(-np.clip(high, 0, 90) / 7)[..., None] * np.array([0.16, 0.085, 0.05])
                               + np.exp(-np.clip(high, 0, 90) / 20)[..., None] * np.array([0.035, 0.055, 0.10]))
sky = np.broadcast_to(sky, (H, W, 3)).copy()
cloud = sum(smooth_noise(8 * 2 ** k, 6 * 2 ** k) / 2 ** k for k in range(6))
cloud = np.clip((cloud - 1.02) * 2.2, 0, 1) * np.exp(-((high - 16) / 16) ** 2)
sky = sky * (1 - 0.55 * cloud[..., None])
for _ in range(2600):
    # Evenly over the dome, not over the picture.
    h = np.degrees(np.arcsin(rng.random()))
    y, x = int((90 - h) / 180 * H), rng.integers(0, W)
    bright = min(rng.pareto(1.6) * 0.05 + 0.03, 1.1) * np.clip(h / 25, 0, 1) * (1 - 0.8 * near[0, x])
    colour = np.array([1, 1, 1]) + rng.uniform(-0.22, 0.22) * np.array([1, 0.1, -1])
    sky[y, x] += bright * colour * (1 - cloud[y, x])
# Under the horizon the sky goes on and slowly gets darker, so that far land never ends at a hard line.
under = high[:, 0] < 0
fade = (0.5 + 0.5 * np.exp(high[under] / 25))[..., None]
sky[under] = sky[H // 2 - 1] * fade
write(sys.argv[1], np.maximum(sky, 0).astype(np.float32))

above = np.clip(high, 0, 90)
dawn = np.array([0.055, 0.095, 0.20]) + np.exp(-above / 24)[..., None] * np.array([0.15, 0.15, 0.17])
glow = np.exp(-above / 6)[..., None] * np.array([0.62, 0.27, 0.10]) + np.exp(-above / 20)[..., None] * np.array([0.20, 0.10, 0.07])
dawn = np.broadcast_to(dawn + near[..., None] * glow, (H, W, 3)).copy()
# Clouds are lit from below on the side of the sun, and are grey on the other side.
lit = near[..., None] * np.array([0.62, 0.32, 0.22]) + (1 - near[..., None]) * np.array([0.17, 0.17, 0.21])
dawn += (lit - dawn) * (0.75 * cloud[..., None])
# Haze low over the land. It has the colour of the fog in CampWorld.cs, so that land and sky run into each other.
haze = np.exp(-above / 2.6)[..., None]
dawn += (np.array([0.234, 0.214, 0.268]) - dawn) * haze
dawn[under] = dawn[H // 2 - 1]
write(sys.argv[2], np.maximum(dawn, 0).astype(np.float32))
