# Anvil of Ages: a colossal anvil on a stone dais, a hammer leaning on it, braziers burning and a river of molten metal.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    o.steps(kit, 'dais', 0.5, 2, 0.06, col='#8a8278')
    q.box(kit, 'foot', kit.mat('#4a4e58', rough=0.35), (0.34, 0.24, 0.12), at=(0, 0.05, 0.12))
    q.box(kit, 'waist', kit.mat('#4a4e58', rough=0.35), (0.2, 0.16, 0.16), at=(0, 0.05, 0.24))
    q.box(kit, 'face', kit.mat('#5a5e68', rough=0.3), (0.52, 0.24, 0.12), at=(-0.04, 0.05, 0.4))
    kit.cone('horn', kit.mat('#5a5e68', rough=0.3), 0.08, 0.0, 0.24, seg=o.seg(8), at=(0.22, 0.05, 0.46)).rotation_euler = (0, math.pi / 2, 0)
    kit.rod('haft', kit.mat(w.WOOD), (-0.42, -0.2, 0.12), (-0.28, -0.05, 0.62), 0.025, seg=8)
    q.box(kit, 'hhead', kit.mat('#4a4e58', rough=0.35), (0.18, 0.1, 0.1), at=(-0.28, -0.05, 0.6))
    kit.box('glowline', kit.mat('#ff8a2e', glow=0.5), (0.5, 0.02, 0.005), at=(0, -0.42, 0.012))
    for x in (-0.5, 0.5):
        kit.cone(f'brz{x}', kit.mat('#4a4e58'), 0.04, 0.07, 0.24, seg=o.seg(8), at=(x, 0.4, 0))
        o.flames(kit, f'bf{x}', (x, 0.4, 0.24), 1.0)
    if w.HI:
        for k in range(6):
            kit.box(f'rune{k}', kit.mat('#ff8a2e', glow=0.4), (0.03, 0.004, 0.04), at=(-0.25 + k * 0.08, 0.05 - 0.122, 0.42))
        for k in range(8):
            a = k * 0.8
            kit.blob(f'spark{k}', kit.mat('#ffd36b', glow=0.6), (0.008, 0.008, 0.008), at=(-0.1 + math.cos(a) * 0.1, 0.05 + math.sin(a) * 0.06, 0.55 + (k % 3) * 0.04))
        for k in range(6): kit.bbox(f'ing{k}', kit.mat(o.GOLD if k % 3 == 0 else '#8a929e', rough=0.3), (0.08, 0.035, 0.025), at=(0.42, -0.3 + (k % 3) * 0.04, (k // 3) * 0.025), width=0.004)
        kit.box('glowline2', kit.mat('#ff8a2e', glow=0.5), (0.02, 0.4, 0.005), at=(-0.5, -0.2, 0.012))
make, far = w.detailed(draw, clutter=True)
