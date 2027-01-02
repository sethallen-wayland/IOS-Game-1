# Forge quarter: a smithy with a tall stone chimney and a glowing furnace, an anvil, a quench trough, coal and ore heaps.
import math, random
from . import _works as w
from . import _quarter as q
from . import _city
def draw(kit):
    q.yard(kit)
    q.hall(kit, 'smithy', (-0.1, 0.5), 0.05, 0.5, 0.3, 0.2, wall='#a8a296', roof='team')
    q.box(kit, 'stack', kit.mat(q.DSTONE), (0.14, 0.14, 0.62), at=(0.22, 0.58, 0))
    q.box(kit, 'stacktop', kit.mat('#6a6660'), (0.17, 0.17, 0.04), at=(0.22, 0.58, 0.62))
    q.box(kit, 'furnace', kit.mat('#8a8278'), (0.2, 0.16, 0.16), at=(0.22, 0.32, 0))
    kit.box('mouth', kit.mat('#ff8a2e', glow=0.5), (0.08, 0.01, 0.06), at=(0.22, 0.238, 0.04))
    kit.bbox('anvilbase', kit.mat(w.DWOOD), (0.07, 0.07, 0.06), at=(-0.05, -0.05, 0)) if w.HI else kit.box('anvilbase', kit.mat(w.DWOOD), (0.07, 0.07, 0.06), at=(-0.05, -0.05, 0))
    q.box(kit, 'anvil', kit.mat('#4a4e58', rough=0.35), (0.12, 0.05, 0.04), at=(-0.05, -0.05, 0.06))
    kit.blob('coal', kit.mat('#2a2628'), (0.14, 0.12, 0.07), at=(-0.55, 0.05, 0.0), jitter=0.3, seed=3)
    kit.blob('ore', kit.mat('#b5552f'), (0.12, 0.1, 0.06), at=(0.55, -0.15, 0.0), jitter=0.3, seed=4)
    q.box(kit, 'trough', kit.mat(w.DWOOD), (0.22, 0.08, 0.06), at=(-0.35, -0.42, 0))
    kit.box('water', kit.mat('#5a7a8a', rough=0.2), (0.19, 0.06, 0.062), at=(-0.35, -0.42, 0.001))
    if w.HI:
        kit.cone('horn', kit.mat('#4a4e58', rough=0.35), 0.022, 0.0, 0.06, seg=8, at=(0.01, -0.05, 0.08)).rotation_euler = (0, math.pi / 2, 0)
        kit.rod('hammer', kit.mat(w.WOOD), (-0.08, -0.08, 0.1), (-0.15, -0.14, 0.11), 0.006, seg=6)
        kit.bbox('hhead', kit.mat('#4a4e58'), (0.03, 0.02, 0.02), at=(-0.08, -0.08, 0.095), width=0.003)
        kit.bbox('bellows', kit.mat('#6e4527'), (0.1, 0.08, 0.03), at=(0.38, 0.3, 0.04), width=0.006)
        kit.rod('bnozzle', kit.mat('#4a4e58'), (0.34, 0.3, 0.055), (0.32, 0.3, 0.055), 0.008, seg=6)
        for k in range(5):   # ingots stacked, a rack of tools, sparks over the anvil, smoke from the stack
            kit.bbox(f'ing{k}', kit.mat('#8a929e', rough=0.3), (0.07, 0.03, 0.02), at=(0.5, 0.05 + (k % 3) * 0.034, (k // 3) * 0.02), width=0.003)
        kit.box('toolrack', kit.mat(w.DWOOD), (0.2, 0.02, 0.02), at=(-0.35, 0.33, 0.2))
        for k in range(4):
            kit.rod(f'tool{k}', kit.mat('#4a4e58'), (-0.43 + k * 0.05, 0.33, 0.2), (-0.43 + k * 0.05, 0.33, 0.08), 0.004, seg=4)
        for k in range(5):
            a = k * 1.3
            kit.blob(f'spark{k}', kit.mat('#ffd36b', glow=0.6), (0.005, 0.005, 0.005), at=(-0.05 + math.cos(a) * 0.04, -0.05 + math.sin(a) * 0.04, 0.14 + k * 0.012))
        for k, (dz, s) in enumerate(((0.72, 0.05), (0.82, 0.07), (0.94, 0.09))):
            kit.blob(f'smoke{k}', kit.mat('#8a8480'), (s, s, s * 0.8), at=(0.22 + k * 0.03, 0.58, dz), jitter=0.2, seed=k)
        for k in range(6):
            a = k * 1.05
            kit.blob(f'lump{k}', kit.mat('#2a2628'), (0.02, 0.018, 0.014), at=(-0.55 + math.cos(a) * 0.15, 0.05 + math.sin(a) * 0.12, 0.005), jitter=0.3, seed=k)
make, far = w.detailed(draw, clutter=True)
RACED = True
