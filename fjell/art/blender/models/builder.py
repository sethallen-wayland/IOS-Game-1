# Builder: a worker in an apron, a hammer on the shoulder and a basket of stones; close up, rolled sleeves, a cap,
# a trowel in the belt and stones heaped in the basket.
from . import _figure as f
def draw(kit):
    f.base(kit)
    T = 0.34
    top = f.person(kit, tunic='#c9b48a', legs='#5a4530', hands=[(0.11, -0.03, T - 0.1), (-0.12, -0.02, T - 0.2)], beard='#6a4a2a' if f.HI else None)
    kit.cone('apron', kit.mat(f.LEATHER), 0.088, 0.06, 0.16, seg=7 if not f.HI else 12, at=(0, -0.01, 0.15))
    f.pole(kit, 'handle', (0.11, -0.02, top - 0.1), (0.14, 0.04, top + 0.1), 0.012, kit.mat(f.WOOD))
    kit.box('head', kit.mat(f.DSTEEL), (0.07, 0.035, 0.035), at=(0.14, 0.04, top + 0.09)) if not f.HI else kit.bbox('head', kit.mat(f.DSTEEL), (0.07, 0.035, 0.035), at=(0.14, 0.04, top + 0.09))
    kit.cone('basket', kit.mat('#a07a4a'), 0.06, 0.07, 0.07, seg=8 if not f.HI else 14, at=(-0.13, -0.02, 0.03))
    if f.HI:
        for k in range(4):   # wicker bands
            kit.cone(f'band{k}', kit.mat('#8a6238'), 0.062 + k * 0.0025, 0.063 + k * 0.0025, 0.006, seg=14, at=(-0.13, -0.02, 0.04 + k * 0.016))
        for k, (dx, dy) in enumerate(((0, 0), (0.025, 0.02), (-0.025, 0.015), (0.01, -0.025), (-0.02, -0.02))):
            kit.blob(f'stone{k}', kit.mat(['#a8a49a', '#8e8a82'][k % 2]), (0.022, 0.02, 0.016), at=(-0.13 + dx, -0.02 + dy, 0.105 + (k == 0) * 0.015), subdiv=1, jitter=0.15, seed=k)
        kit.blob('cap', kit.mat('#c04a3a'), (0.056, 0.058, 0.03), at=(0, 0.004, top + 0.1), subdiv=2, jitter=0)
        kit.box('trowel', kit.mat(f.STEEL), (0.03, 0.004, 0.04), at=(0.07, -0.08, 0.12))
make, far = f.detailed(draw)
RACED = True
