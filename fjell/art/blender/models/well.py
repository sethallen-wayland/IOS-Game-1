# A crystal well: a round stone well whose water glows, a ring of standing crystals that shine with mana, and a little shrine.
import math
from . import _works as w
def draw(kit):
    kit.cone('well', kit.mat(w.STONE), 0.26, 0.24, 0.12, seg=10, at=(0, 0.5, 0))
    kit.cone('water', kit.mat('#5fd0f0', glow=0.15), 0.2, 0.2, 0.125, seg=10, at=(0, 0.5, 0))
    for k in (-1, 1): kit.rod(f'post{k}', kit.mat(w.WOOD), (k * 0.2, 0.5, 0.1), (k * 0.2, 0.5, 0.38), 0.018, seg=4)
    from . import _figure as f, _quarter as q
    if f.RACE in q.RACE_HALLS:   # the race's own roof over the well
        kit.parent(q.roof_for(kit, 'roof', kit.mat('#5f6fa8'), 0.44, 0.24, 0.38), (0, 0.5, 0))
    else: kit.gable('roof', kit.mat('#5f6fa8'), 0.5, 0.26, 0.12, at=(0, 0.5, 0.38))
    for q in range(5):
        a = q / 5 * math.tau + 0.4; r = 0.62 + (q % 2) * 0.08
        c = kit.cone(f'crystal{q}', kit.mat('#5fb8f0', rough=0.2, glow=0.12), 0.06, 0.0, 0.22 + (q % 3) * 0.06, seg=5, at=(math.cos(a) * r, math.sin(a) * r - 0.1, 0))
        c.rotation_euler = (0.2 * math.cos(a), -0.2 * math.sin(a), a)
    kit.cone('plinth', kit.mat(w.DSTONE), 0.1, 0.09, 0.06, seg=6, at=(-0.55, -0.45, 0))
    kit.blob('orb', kit.mat('#a67cf0', glow=0.3), (0.05, 0.05, 0.05), at=(-0.55, -0.45, 0.12), jitter=0)
    if w.HI:
        for q in range(10):   # stones round the well head, a bucket on its rope, the winch, runes on the plinth
            a = q / 10 * math.tau
            kit.bbox(f'wst{q}', kit.mat(w.DSTONE if q % 2 else w.STONE), (0.1, 0.06, 0.04), at=(math.cos(a) * 0.25, 0.5 + math.sin(a) * 0.25, 0.1), width=0.006).rotation_euler = (0, 0, a + math.pi / 2)
        kit.rod('winch', kit.mat(w.DWOOD), (-0.2, 0.5, 0.33), (0.2, 0.5, 0.33), 0.015, seg=8)
        kit.rod('wrope', kit.mat(w.CREAM), (0.0, 0.5, 0.33), (0.0, 0.5, 0.22), 0.004, seg=3)
        kit.cone('bucket', kit.mat(w.WOOD), 0.03, 0.035, 0.05, seg=10, at=(0.0, 0.5, 0.17))
        kit.rod('handle', kit.mat(w.DWOOD), (0.2, 0.5, 0.33), (0.26, 0.5, 0.28), 0.008, seg=4)
        for k in range(4):
            a = k / 4 * math.tau
            kit.box(f'rune{k}', kit.mat('#a67cf0', glow=0.25), (0.02, 0.004, 0.03), at=(-0.55 + math.cos(a) * 0.093, -0.45 + math.sin(a) * 0.093, 0.015)).rotation_euler = (0, 0, a + math.pi / 2)
        for q in range(6):
            a = q / 6 * math.tau + 0.2
            c = kit.cone(f'shard{q}', kit.mat('#5fb8f0', rough=0.2, glow=0.1), 0.025, 0.0, 0.08, seg=5, at=(math.cos(a) * 0.35 + 0.05, math.sin(a) * 0.2 - 0.4, 0))
            c.rotation_euler = (0.4 * math.cos(a), -0.4 * math.sin(a), a)
make, far = w.detailed(draw, clutter=True)
RACED = True
