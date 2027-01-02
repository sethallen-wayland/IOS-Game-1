# Ballista: a giant crossbow on a timber tripod, twisted-rope arms drawn back and a long bolt ready; a banner in the
# realm's colour.
from . import _figure as f, _arms as a
def draw(kit):
    f.base(kit, r=0.26)
    wood = kit.mat('#8a6240'); dark = kit.mat('#5e3f2a'); iron = kit.mat(f.DSTEEL, rough=0.4)
    for k, (x, y) in enumerate(((-0.12, 0.12), (0.12, 0.12), (0, -0.12))): f.pole(kit, f'leg{k}', (x, y, 0.04), (0, 0, 0.26), 0.014, wood)
    kit.box('stock', wood, (0.05, 0.36, 0.04), at=(0, 0.0, 0.27))
    kit.box('frame', dark, (0.14, 0.05, 0.09), at=(0, -0.1, 0.27))
    for k, side in enumerate((-1, 1)):
        f.pole(kit, f'arm{k}', (side * 0.06, -0.1, 0.31), (side * 0.2, -0.04, 0.32), 0.011, wood)
        f.pole(kit, f'str{k}', (side * 0.2, -0.04, 0.32), (0, 0.14, 0.31), 0.003, kit.mat('#e8e0d0'))
    f.pole(kit, 'bolt', (0, 0.14, 0.31), (0, -0.26, 0.31), 0.006, kit.mat(f.WOOD))
    kit.cone('bolttip', iron, 0.012, 0.0, 0.04, seg=4, at=(0, -0.26, 0.31)).rotation_euler = (1.5708, 0, 0)
    kit.banner('flag', (0.13, 0.14, 0.04), pole_h=0.26, size=0.07)
    if f.HI:
        for k, side in enumerate((-1, 1)): kit.cone(f'skein{k}', kit.mat('#c8b080'), 0.018, 0.018, 0.09, seg=10, at=(side * 0.06, -0.1, 0.225))
        kit.cone('winch', dark, 0.02, 0.02, 0.1, seg=10, at=(-0.05, 0.16, 0.27)).rotation_euler = (0, 1.5708, 0)
        for k in range(3): f.pole(kit, f'spare{k}', (-0.16 + k * 0.012, 0.0, 0.05), (-0.16 + k * 0.012, -0.2, 0.05), 0.005, kit.mat(f.WOOD))
make, far = f.detailed(draw)
RACED = True
