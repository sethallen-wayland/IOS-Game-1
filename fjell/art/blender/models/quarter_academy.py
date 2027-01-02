# Academy quarter: a round stone tower of learning under a dome in the realm's colour, a gold spire with a shining stone,
# a lecture hall with columns, and a reading stone. Close up: tall windows, a telescope, benches, scroll racks and trees.
import math, random
from . import _works as w
from . import _quarter as q
from . import _city
def draw(kit):
    q.yard(kit)
    tx, ty = -0.15, 0.4
    from . import _figure as f
    human = f.RACE not in q.RACE_HALLS
    if human:
        kit.cone('tower', kit.mat(q.STONE), 0.28, 0.25, 0.6, seg=10, at=(tx, ty, 0))
        kit.cone('ring', kit.mat(q.DSTONE), 0.3, 0.3, 0.04, seg=10, at=(tx, ty, 0.6))
        kit.blob('dome', kit.team(), (0.25, 0.25, 0.22), at=(tx, ty, 0.62), subdiv=2 if w.HI else 1, jitter=0)
        kit.rod('spire', kit.mat(w.GOLD, rough=0.35), (tx, ty, 0.82), (tx, ty, 1.05), 0.014, seg=5)
        kit.blob('stone', kit.mat('#9ed4f5', glow=0.4), (0.04, 0.04, 0.04), at=(tx, ty, 1.08), jitter=0)
    else:   # the race's own tower, a star-stone glowing on top
        top = q.tower(kit, 'tower', tx, ty, 0.26, 0.62)
        kit.blob('stone', kit.mat('#9ed4f5', glow=0.4), (0.045, 0.045, 0.045), at=(tx, ty, top + 0.05), jitter=0)
    kit.box('door', kit.mat('#5e3f2a'), (0.1, 0.02, 0.22), at=(tx, ty - 0.265, 0))
    q.hall(kit, 'hall', (0.45, 0.12), -1.35, 0.42, 0.26, 0.2, columns=5)
    q.box(kit, 'plinth', kit.mat(q.DSTONE), (0.18, 0.12, 0.08), at=(-0.5, -0.45, 0))
    kit.blob('orb', kit.mat('#9ed4f5', glow=0.3), (0.05, 0.05, 0.05), at=(-0.5, -0.45, 0.13), jitter=0)
    if w.HI and human:
        for k in range(8):   # tall windows round the tower, and a band of dark stone under the dome
            a = k / 8 * math.tau + 0.2
            kit.box(f'tw{k}', kit.mat(q.GLASS), (0.05, 0.02, 0.14), at=(tx + math.cos(a) * 0.262, ty + math.sin(a) * 0.262, 0.3)).rotation_euler = (0, 0, a + math.pi / 2)
            kit.box(f'tw2{k}', kit.mat(q.GLASS), (0.04, 0.02, 0.08), at=(tx + math.cos(a) * 0.255, ty + math.sin(a) * 0.255, 0.48)).rotation_euler = (0, 0, a + math.pi / 2)
        kit.cone('band', kit.mat(q.DSTONE), 0.285, 0.285, 0.02, seg=20, at=(tx, ty, 0.2))
        for k in range(3): kit.bbox(f'step{k}', kit.mat(q.DSTONE), (0.18 - k * 0.03, 0.04, 0.02), at=(tx, ty - 0.29 + k * 0.015, k * 0.02), width=0.004)
    if w.HI:
        kit.rod('scope', kit.mat('#b08040', rough=0.35), (tx + 0.1, ty - 0.1, 0.78), (tx + 0.25, ty - 0.2, 0.9), 0.018, seg=8, r1=0.01)
        kit.rod('scopeleg', kit.mat(w.DWOOD), (tx + 0.12, ty - 0.1, 0.62), (tx + 0.15, ty - 0.13, 0.82), 0.006, seg=4)
        for k, (x, y, r) in enumerate(((0.1, -0.4, 0.3), (-0.1, -0.15, -0.2))):   # benches
            kit.bbox(f'bench{k}', kit.mat(w.WOOD), (0.16, 0.04, 0.012), at=(x, y, 0.04), width=0.003).rotation_euler = (0, 0, r)
            for j in (-1, 1): kit.box(f'bl{k}{j}', kit.mat(w.DWOOD), (0.012, 0.035, 0.04), at=(x + j * 0.06 * math.cos(r), y + j * 0.06 * math.sin(r), 0)).rotation_euler = (0, 0, r)
        for k in range(4):   # a rack of scrolls by the hall door
            kit.rod(f'scroll{k}', kit.mat('#f0e6c8'), (0.2, -0.18 + k * 0.025, 0.03 + (k % 2) * 0.025), (0.28, -0.18 + k * 0.025, 0.03 + (k % 2) * 0.025), 0.01, seg=8)
        kit.bbox('rack', kit.mat(w.DWOOD), (0.1, 0.11, 0.07), at=(0.24, -0.14, 0.0), width=0.004)
        for k in range(4):
            a = k / 4 * math.tau
            kit.box(f'rune{k}', kit.mat('#9ed4f5', glow=0.2), (0.02, 0.004, 0.03), at=(-0.5 + math.cos(a) * 0.092, -0.45 + math.sin(a) * 0.062, 0.025)).rotation_euler = (0, 0, a + math.pi / 2)
    q.tree(kit, 'tA', (-0.62, 0.05)); q.tree(kit, 'tB', (0.55, -0.45), 0.9)
make, far = w.detailed(draw, clutter=True)
RACED = True
