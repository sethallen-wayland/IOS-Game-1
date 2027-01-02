# Garrison quarter: a walled yard with a barracks roofed in the realm's colour, a watchtower, training posts and weapon racks.
import math, random
from . import _works as w
from . import _quarter as q
from . import _city
def draw(kit):
    q.yard(kit)
    q.hall(kit, 'barracks', (-0.1, 0.55), 0.0, 0.62, 0.24, 0.2, wall='#b9b4a8')
    from . import _figure as f
    human = f.RACE not in q.RACE_HALLS
    if human:
        kit.cone('tower', kit.mat(q.STONE), 0.1, 0.09, 0.55, seg=8, at=(0.55, 0.35, 0))
        kit.cone('troof', kit.team(), 0.13, 0.0, 0.18, seg=8, at=(0.55, 0.35, 0.55))
    else: q.tower(kit, 'tower', 0.55, 0.35, 0.1, 0.55)
    for k in range(10):
        a = math.pi * 0.95 + k / 9 * math.pi * 1.1
        kit.box(f'wall{k}', kit.mat(q.DSTONE), (0.18, 0.05, 0.12), at=(math.cos(a) * 0.78, math.sin(a) * 0.7, 0)).rotation_euler = (0, 0, a + math.pi / 2)
    for k, (x, y) in enumerate(((-0.3, -0.15), (0.0, -0.3), (0.3, -0.15))):
        kit.rod(f'post{k}', kit.mat(w.WOOD), (x, y, 0), (x, y, 0.2), 0.018, seg=6)
        kit.rod(f'arm{k}', kit.mat(w.WOOD), (x - 0.07, y, 0.15), (x + 0.07, y, 0.15), 0.01, seg=5)
    q.banner(kit, 'fl', (0.55, 0.35), 0.0)
    if w.HI:
        for k in range(10):   # battlements, straw dummies on the posts, racks of spears, shields on the barracks wall
            a = math.pi * 0.95 + k / 9 * math.pi * 1.1
            for j in (-1, 1):
                kit.box(f'wc{k}{j}', kit.mat('#8f8a80'), (0.045, 0.055, 0.035), at=(math.cos(a) * 0.78 + j * 0.045 * -math.sin(a), math.sin(a) * 0.7 + j * 0.045 * math.cos(a), 0.12)).rotation_euler = (0, 0, a + math.pi / 2)
        for k, (x, y) in enumerate(((-0.3, -0.15), (0.0, -0.3), (0.3, -0.15))):
            kit.blob(f'dummy{k}', kit.mat('#d8b850'), (0.04, 0.035, 0.06), at=(x, y, 0.16), subdiv=2, jitter=0.15)
            kit.blob(f'dhead{k}', kit.mat('#d8b850'), (0.025, 0.025, 0.028), at=(x, y, 0.24), subdiv=1, jitter=0.1)
        for k in range(5):
            kit.rod(f'spear{k}', kit.mat(w.WOOD), (-0.55 + k * 0.03, 0.15, 0.0), (-0.55 + k * 0.03, 0.2, 0.32), 0.004, seg=4)
            kit.cone(f'tip{k}', kit.mat('#b4bcc8', rough=0.3), 0.008, 0.0, 0.025, seg=4, at=(-0.55 + k * 0.03, 0.2, 0.32))
        kit.box('rack', kit.mat(w.DWOOD), (0.18, 0.02, 0.02), at=(-0.49, 0.17, 0.18))
        for k in range(4):
            s = kit.cone(f'shield{k}', kit.team(), 0.035, 0.035, 0.008, seg=14, at=(-0.35 + k * 0.1, 0.425, 0.12))
            s.rotation_euler = (math.pi / 2, 0, 0)
            kit.blob(f'boss{k}', kit.mat('#b4bcc8', rough=0.3), (0.01, 0.006, 0.01), at=(-0.35 + k * 0.1, 0.417, 0.12))
        for k in range(8 if human else 0):
            a = k / 8 * math.tau
            kit.box(f'tc{k}', kit.mat('#8f8a80'), (0.03, 0.03, 0.03), at=(0.55 + math.cos(a) * 0.1, 0.35 + math.sin(a) * 0.1, 0.5))
        kit.box('tw', kit.mat(q.GLASS), (0.03, 0.01, 0.06), at=(0.55, 0.26, 0.35))
        kit.bbox('target', kit.mat('#d8b850'), (0.12, 0.03, 0.12), at=(0.5, -0.45, 0.03), width=0.01)
        kit.cone('bull', kit.mat('#c03030'), 0.025, 0.025, 0.004, seg=12, at=(0.5, -0.466, 0.09)).rotation_euler = (math.pi / 2, 0, 0)
make, far = w.detailed(draw, clutter=True)
RACED = True
