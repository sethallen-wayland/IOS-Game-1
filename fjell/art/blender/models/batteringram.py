# Battering Ram: a log with an iron ram's head hung on chains under a peaked roof of hides on six wheels; a banner in the
# realm's colour on the roof.
from . import _figure as f, _arms as a
def draw(kit):
    f.base(kit, r=0.28)
    wood = kit.mat('#8a6240'); hide = kit.mat('#8a6a48', rough=0.95); iron = kit.mat(f.DSTEEL, rough=0.4)
    a.wheels(kit, 'wh', (-0.12, 0.12), (-0.15, 0.0, 0.15), r=0.045)
    for k, x in enumerate((-0.11, 0.11)):
        kit.box(f'rail{k}', wood, (0.03, 0.38, 0.03), at=(x, 0, 0.08))
        for j, y in enumerate((-0.16, 0.16)): f.pole(kit, f'post{k}{j}', (x, y, 0.08), (x * 0.7, y, 0.3), 0.012, wood)
    kit.gable('roof', hide, 0.42, 0.3, 0.14, at=(0, 0, 0.27), rot=1.5708, overhang=0.02)
    f.pole(kit, 'log', (0, 0.2, 0.16), (0, -0.24, 0.16), 0.03, kit.mat('#6e4a2c'))
    kit.blob('ramhead', iron, (0.04, 0.05, 0.04), at=(0, -0.26, 0.16), subdiv=2 if f.HI else 1, jitter=0.05)
    kit.banner('flag', (0, 0.12, 0.38), pole_h=0.2, size=0.07)
    if f.HI:
        for k, y in enumerate((-0.1, 0.1)): f.pole(kit, f'chain{k}', (0, y, 0.16), (0, y, 0.3), 0.004, iron)
        for k in range(2): kit.cone(f'horn{k}', kit.mat('#e8dcc0'), 0.014, 0.0, 0.06, seg=6, at=((k * 2 - 1) * 0.03, -0.26, 0.19)).rotation_euler = (0.9, (k * 2 - 1) * 0.6, 0)
        for k in range(4): kit.box(f'band{k}', iron, (0.066, 0.012, 0.066), at=(0, -0.15 + k * 0.1, 0.16))
        for k in range(5): kit.box(f'hide{k}', kit.mat(['#7a5a3a', '#9a7a56'][k % 2], rough=0.95), (0.012, 0.05, 0.1), at=(-0.16, -0.17 + k * 0.085, 0.3))
make, far = f.detailed(draw)
RACED = True
