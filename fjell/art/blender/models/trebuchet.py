# Trebuchet: a tall A-frame on a wheeled bed, a long throwing arm with a box counterweight at the short end and a sling at
# the long end; a banner in the realm's colour.
from . import _figure as f, _arms as a
def draw(kit):
    f.base(kit, r=0.3)
    wood = kit.mat('#8a6240'); dark = kit.mat('#5e3f2a'); iron = kit.mat(f.DSTEEL, rough=0.4)
    a.wheels(kit, 'wh', (-0.13, 0.13), (-0.16, 0.16), r=0.045)
    for k, x in enumerate((-0.11, 0.11)):
        kit.box(f'bed{k}', wood, (0.03, 0.4, 0.03), at=(x, 0, 0.08))
        f.pole(kit, f'a{k}0', (x, -0.15, 0.09), (x, 0, 0.42), 0.014, wood)
        f.pole(kit, f'a{k}1', (x, 0.15, 0.09), (x, 0, 0.42), 0.014, wood)
    f.pole(kit, 'axle', (-0.12, 0, 0.42), (0.12, 0, 0.42), 0.014, dark)
    f.pole(kit, 'arm', (0, -0.1, 0.36), (0, 0.38, 0.64), 0.014, wood)
    kit.box('weight', kit.mat('#6e4a2c'), (0.1, 0.08, 0.1), at=(0, -0.13, 0.24))
    f.pole(kit, 'hang', (0, -0.1, 0.36), (0, -0.13, 0.33), 0.006, iron)
    f.pole(kit, 'sling', (0, 0.38, 0.64), (0, 0.33, 0.5), 0.003, kit.mat('#c8b080'))
    kit.blob('stone', kit.mat('#8f9096'), (0.03, 0.03, 0.03), at=(0, 0.33, 0.48), subdiv=2 if f.HI else 1, seed=2)
    kit.banner('flag', (0.12, 0.17, 0.1), pole_h=0.28, size=0.07)
    if f.HI:
        for k in range(3): kit.box(f'wband{k}', iron, (0.104, 0.084, 0.01), at=(0, -0.13, 0.26 + k * 0.035))
        for k, x in enumerate((-0.11, 0.11)): f.pole(kit, f'brace{k}', (x, -0.15, 0.2), (x, 0.15, 0.2), 0.009, wood)
        f.pole(kit, 'winch', (-0.11, 0.14, 0.12), (0.11, 0.14, 0.12), 0.015, dark)
        for k in range(4): kit.blob(f'ammo{k}', kit.mat('#7a7b82'), (0.026, 0.026, 0.024), at=(-0.18 + (k % 2) * 0.05, 0.2 + (k // 2) * 0.05, 0.055), subdiv=2, seed=10 + k)
make, far = f.detailed(draw)
RACED = True
