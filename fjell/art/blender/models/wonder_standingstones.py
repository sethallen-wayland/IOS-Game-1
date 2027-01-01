# Standing Stones: a great ring of tall stones with lintels, a heel stone and an altar at the heart, glowing runes.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    n = 10
    for k in range(n):
        a = k / n * math.tau; x, y = math.cos(a) * 0.5, math.sin(a) * 0.46
        kit.cone(f'st{k}', kit.mat('#9a968c' if k % 2 else '#8a867c'), 0.07, 0.055, 0.5, seg=4, at=(x, y, 0), rot=a)
        if k % 2 == 0:
            b = (k + 1) / n * math.tau
            kit.rod(f'lin{k}', kit.mat('#8a867c'), (x, y, 0.52), (math.cos(b) * 0.5, math.sin(b) * 0.46, 0.52), 0.045, seg=4)
    kit.cone('heel', kit.mat('#8a867c'), 0.08, 0.05, 0.62, seg=4, at=(0.0, -0.72, 0), rot=0.3)
    q.box(kit, 'altar', kit.mat('#7a766c'), (0.22, 0.12, 0.07), at=(0, 0, 0))
    o.glowstone(kit, 'spirit', (0, 0, 0.16), 0.05, '#9ad8ff', 0.5)
    if w.HI:
        for k in range(n):
            a = k / n * math.tau; x, y = math.cos(a) * 0.5, math.sin(a) * 0.46
            kit.box(f'rune{k}', kit.mat('#9ad8ff', glow=0.3), (0.025, 0.006, 0.05), at=(x - math.cos(a) * 0.055, y - math.sin(a) * 0.05, 0.22)).rotation_euler = (0, 0, a + math.pi / 2)
            kit.blob(f'moss{k}', kit.mat('#7a9a5a'), (0.06, 0.05, 0.014), at=(x, y, 0.005), subdiv=1, jitter=0.3)
        for k in range(12):
            a = k / 12 * math.tau
            kit.blob(f'peb{k}', kit.mat('#b8b4aa'), (0.018, 0.018, 0.01), at=(math.cos(a) * 0.2, math.sin(a) * 0.18, 0.008))
make, far = w.detailed(draw, clutter=True)
