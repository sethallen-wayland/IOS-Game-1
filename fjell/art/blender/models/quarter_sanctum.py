# Sanctum quarter: a ring of standing stones round a glowing altar, and a shrine under a roof in the realm's colour.
import math, random
from . import _works as w
from . import _quarter as q
from . import _city
def draw(kit):
    q.yard(kit)
    q.hall(kit, 'shrine', (0.0, 0.58), 0.0, 0.36, 0.22, 0.2, wall=q.STONE, columns=4)
    for k in range(7):
        a = k / 7 * math.tau + 0.2; x, y = math.cos(a) * 0.42, math.sin(a) * 0.32 - 0.12
        s = kit.cone(f'stone{k}', kit.mat('#9a968c' if k % 2 else '#8a867c'), 0.05, 0.035, 0.26 + (k % 3) * 0.05, seg=4, at=(x, y, 0), rot=a)
    q.box(kit, 'altar', kit.mat(q.DSTONE), (0.16, 0.1, 0.08), at=(0, -0.12, 0))
    kit.blob('flame', kit.mat('#b48cff', glow=0.5), (0.04, 0.04, 0.06), at=(0, -0.12, 0.13), jitter=0)
    if w.HI:
        for k in range(7):   # glowing runes on the stones, lintels on pairs of them, candles round the altar, braziers
            a = k / 7 * math.tau + 0.2; x, y = math.cos(a) * 0.42, math.sin(a) * 0.32 - 0.12
            kit.box(f'rune{k}', kit.mat('#b48cff', glow=0.3), (0.018, 0.006, 0.03), at=(x - math.cos(a) * 0.04, y - math.sin(a) * 0.03, 0.12)).rotation_euler = (0, 0, a + math.pi / 2)
            kit.blob(f'moss{k}', kit.mat('#7a9a5a'), (0.04, 0.04, 0.012), at=(x, y, 0.005), subdiv=1, jitter=0.3)
        for k in range(6):
            a = k / 6 * math.tau
            cx, cy = math.cos(a) * 0.11, -0.12 + math.sin(a) * 0.08
            kit.cone(f'candle{k}', kit.mat('#f4efe4'), 0.007, 0.007, 0.03 + (k % 2) * 0.01, seg=6, at=(cx, cy, 0))
            kit.blob(f'cf{k}', kit.mat('#ffd36b', glow=0.5), (0.004, 0.004, 0.007), at=(cx, cy, 0.036 + (k % 2) * 0.01))
        for k, x in enumerate((-0.3, 0.3)):
            kit.rod(f'brz{k}', kit.mat('#4a4e58'), (x, 0.38, 0), (x, 0.38, 0.16), 0.01, seg=6)
            kit.cone(f'bowl{k}', kit.mat('#4a4e58'), 0.02, 0.045, 0.04, seg=12, at=(x, 0.38, 0.16))
            kit.cone(f'bfire{k}', kit.mat('#b48cff', glow=0.5), 0.03, 0.0, 0.07, seg=6, at=(x, 0.38, 0.19))
        kit.box('cloth', kit.team(), (0.17, 0.11, 0.004), at=(0, -0.12, 0.08))
        kit.box('clothdrop', kit.team(), (0.1, 0.004, 0.06), at=(0, -0.172, 0.025))
        for k in range(3): kit.bbox(f'step{k}', kit.mat(q.DSTONE), (0.2 - k * 0.03, 0.04, 0.02), at=(0, 0.42 + k * 0.012, k * 0.02), width=0.004)
    q.tree(kit, 'tA', (-0.62, 0.35), 0.9); q.tree(kit, 'tB', (0.62, 0.3), 1.0)
make, far = w.detailed(draw, clutter=True)
RACED = True
