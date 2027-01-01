# The Great Working: the last wonder, a vast golden ring on edge over a stepped dais, a star blazing at its centre.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    o.steps(kit, 'dais', 0.62, 5, 0.05, sides=8, rot=0)
    r = kit.cone('ring', kit.mat(o.GOLD, rough=0.25), 0.55, 0.55, 0.06, seg=o.seg(24), at=(0, 0.0, 0.85)); r.rotation_euler = (math.pi / 2, 0, 0)
    ri = kit.cone('ringin', kit.team(), 0.48, 0.48, 0.065, seg=o.seg(24), at=(0, 0.0, 0.85)); ri.rotation_euler = (math.pi / 2, 0, 0)
    rh = kit.cone('ringhole', kit.mat('#1a1a2a'), 0.42, 0.42, 0.07, seg=o.seg(24), at=(0, 0.0, 0.85)); rh.rotation_euler = (math.pi / 2, 0, 0)
    o.glowstone(kit, 'star', (0, -0.04, 0.85), 0.12, '#fff0c0', 0.6)
    for s in (-1, 1): kit.cone(f'sup{s}', kit.mat(o.MARBLE), 0.06, 0.04, 0.38, seg=o.seg(8), at=(s * 0.4, 0, 0.25))
    if w.HI:
        for k in range(8):
            a = k / 8 * math.tau
            c = kit.cone(f'ray{k}', kit.mat('#fff0c0', glow=0.5), 0.02, 0.0, 0.2, seg=4, at=(math.cos(a) * 0.12, -0.05, 0.85 + math.sin(a) * 0.12))
            c.rotation_euler = (0, -a + math.pi / 2, 0)
        for k in range(16):
            a = k / 16 * math.tau
            kit.box(f'rune{k}', kit.mat('#fff0c0', glow=0.4), (0.03, 0.004, 0.03), at=(math.cos(a) * 0.515, -0.04, 0.85 + math.sin(a) * 0.515)).rotation_euler = (0, -a, 0)
        for k in range(4):
            a = k / 4 * math.tau + math.pi / 4
            x, y = math.cos(a) * 0.55, math.sin(a) * 0.55
            kit.cone(f'brz{k}', kit.mat('#4a4e58'), 0.03, 0.05, 0.16, seg=10, at=(x, y, 0.05))
            o.flames(kit, f'bf{k}', (x, y, 0.21), 0.8, col='#ffd45a')
        for k in range(8):
            a = k * 0.8
            kit.cone(f'shard{k}', kit.mat('#fff0c0', glow=0.3, rough=0.1), 0.02, 0.0, 0.07, seg=5, at=(math.cos(a) * 0.7, math.sin(a) * 0.5, 0.5 + (k % 3) * 0.3))
make, far = w.detailed(draw, clutter=True)
