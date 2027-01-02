# Pearls: an open shell with a shining pearl.
from . import _works as w
import math
def draw(kit):
    kit.blob('low', kit.mat('#d8cfc0'), (0.14, 0.12, 0.04), at=(0, 0, 0.01), jitter=0.1, seed=1)
    top = kit.blob('top', kit.mat('#e8a8b8'), (0.14, 0.12, 0.035), at=(0, 0.1, 0.08), jitter=0.1, seed=2)
    top.rotation_euler = (math.radians(55), 0, 0)
    kit.blob('pearl', kit.mat('#fffaf0', rough=0.2, glow=0.2), (0.04, 0.04, 0.04), at=(0, -0.01, 0.07), jitter=0)
    if w.HI:   # close up: ridges on the shells, a bed of sand, a second closed shell, a starfish, weed and small pearls
        for k in range(7):
            a = -0.9 + k * 0.3
            kit.rod(f'ridge{k}', kit.mat('#c8bca8'), (0, -0.01, 0.045), (math.sin(a) * 0.13, -math.cos(a) * 0.11, 0.03), 0.004, seg=3)
        kit.blob('sand', kit.mat('#e6d8b0'), (0.22, 0.2, 0.012), at=(0, 0, 0.0), jitter=0.15, seed=4)
        kit.blob('shell2', kit.mat('#d8a0b0'), (0.06, 0.05, 0.025), at=(0.16, -0.08, 0.015), jitter=0.1, seed=5)
        for k in range(5):
            a = k / 5 * math.tau
            kit.rod(f'star{k}', kit.mat('#e0703a'), (-0.15, -0.1, 0.012), (-0.15 + math.cos(a) * 0.045, -0.1 + math.sin(a) * 0.045, 0.01), 0.008, seg=4, r1=0.003)
        for k in range(3): kit.rod(f'weed{k}', kit.mat('#3e8a5a'), (0.12 + k * 0.02, 0.1, 0.0), (0.1 + k * 0.03, 0.12, 0.12 - k * 0.02), 0.005, seg=4, r1=0.002)
        for k, (x, y) in enumerate(((0.05, -0.05), (-0.04, -0.06))): kit.blob(f'seed{k}', kit.mat('#fffaf0', rough=0.2, glow=0.15), (0.014, 0.014, 0.014), at=(x, y, 0.05), jitter=0)
make, far = w.detailed(draw, clutter=None)
