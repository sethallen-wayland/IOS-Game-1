# Starfall Observatory: a domed observatory with a great brass telescope aimed at the sky, an armillary sphere in its court.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    kit.cone('drum', kit.mat(o.MARBLE), 0.32, 0.3, 0.38, seg=o.seg(12), at=(0, 0.2, 0))
    kit.blob('dome', kit.mat('#4a5a8a', rough=0.4), (0.31, 0.31, 0.26), at=(0, 0.2, 0.38), jitter=0)
    kit.box('slit', kit.mat('#1a1a2a'), (0.08, 0.34, 0.04), at=(0, 0.15, 0.5)).rotation_euler = (0.5, 0, 0)
    kit.rod('scope', kit.mat('#b08040', rough=0.3), (0, 0.15, 0.55), (0, -0.15, 0.85), 0.045, seg=10, r1=0.03)
    for k in range(3):
        r = kit.cone(f'arm{k}', kit.mat(o.GOLD, rough=0.3), 0.13, 0.13, 0.008, seg=o.seg(14), at=(-0.45, -0.35, 0.2))
        r.rotation_euler = (math.pi / 2 * (k == 0), math.pi / 2 * (k == 1), 0)
    kit.rod('armpost', kit.mat(o.MARBLED), (-0.45, -0.35, 0), (-0.45, -0.35, 0.08), 0.02, seg=8)
    o.glowstone(kit, 'star', (-0.45, -0.35, 0.2), 0.03, '#ffe08a', 0.5)
    if w.HI:
        for k in range(12):
            a = k * 2.4
            kit.blob(f'star{k}', kit.mat('#ffe08a', glow=0.5), (0.008, 0.008, 0.008), at=(math.cos(a) * 0.25, 0.2 + math.sin(a) * 0.25, 0.5 + (k % 3) * 0.04))
        for k in range(8):
            a = k / 8 * math.tau
            kit.box(f'win{k}', kit.mat(q.GLASS), (0.04, 0.01, 0.1), at=(math.cos(a) * 0.31, 0.2 + math.sin(a) * 0.31, 0.15)).rotation_euler = (0, 0, a + math.pi / 2)
        for k in range(12):
            a = k / 12 * math.tau
            kit.box(f'zod{k}', kit.mat('#4a5a8a'), (0.04, 0.02, 0.004), at=(0.3 + math.cos(a) * 0.2, -0.35 + math.sin(a) * 0.16, 0.012)).rotation_euler = (0, 0, a)
        r2 = kit.cone('arm3', kit.mat(o.GOLD, rough=0.3), 0.1, 0.1, 0.006, seg=18, at=(-0.45, -0.35, 0.2)); r2.rotation_euler = (math.pi / 4, 0, math.pi / 4)
make, far = w.detailed(draw, clutter=True)
