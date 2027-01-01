# Pearls: an open shell with a shining pearl.
from . import _works as w
import math
def draw(kit):
    kit.blob('low', kit.mat('#d8cfc0'), (0.14, 0.12, 0.04), at=(0, 0, 0.01), jitter=0.1, seed=1)
    top = kit.blob('top', kit.mat('#e8a8b8'), (0.14, 0.12, 0.035), at=(0, 0.1, 0.08), jitter=0.1, seed=2)
    top.rotation_euler = (math.radians(55), 0, 0)
    kit.blob('pearl', kit.mat('#fffaf0', rough=0.2, glow=0.2), (0.04, 0.04, 0.04), at=(0, -0.01, 0.07), jitter=0)
make, far = w.detailed(draw, clutter=None)
