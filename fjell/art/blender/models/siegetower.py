# Siege Tower: a tall wooden tower on wheels, faced with hides, a drawbridge at the top and a crenellated fighting deck
# with a banner in the realm's colour.
from . import _figure as f, _arms as a
def draw(kit):
    f.base(kit, r=0.28)
    wood = kit.mat('#8a6240'); hide = kit.mat('#8a6a48', rough=0.95)
    a.wheels(kit, 'wh', (-0.13, 0.13), (-0.1, 0.1), r=0.05)
    kit.box('tower', wood, (0.22, 0.2, 0.55), at=(0, 0, 0.08))
    kit.box('front', hide, (0.225, 0.01, 0.5), at=(0, -0.102, 0.1))
    kit.box('deck', kit.mat('#6e4a2c'), (0.26, 0.24, 0.03), at=(0, 0, 0.63))
    kit.crenels('cren', wood, 0.13, 0.66, n=8, size=0.04, square=0.13)
    kit.banner('flag', (0.08, 0.08, 0.66), pole_h=0.2, size=0.07)
    br = kit.box('bridge', kit.mat('#6e4a2c'), (0.16, 0.012, 0.18), at=(0, -0.11, 0.42)); br.rotation_euler = (0.35, 0, 0)
    if f.HI:
        for k in range(5): kit.box(f'beam{k}', kit.mat('#5e3f2a'), (0.228, 0.205, 0.012), at=(0, 0, 0.12 + k * 0.11))
        for k in range(4): kit.box(f'hidest{k}', kit.mat(['#7a5a3a', '#9a7a56'][k % 2], rough=0.95), (0.227, 0.012, 0.1), at=(0, -0.104, 0.12 + k * 0.12))
        for k, x in enumerate((-0.07, 0.07)): f.pole(kit, f'rope{k}', (x, -0.1, 0.6), (x, -0.17, 0.57), 0.003, kit.mat('#c8b080'))
        for k in range(3): kit.box(f'slit{k}', kit.mat('#1a1410'), (0.02, 0.012, 0.05), at=(0.115, -0.03 + k * 0.03, 0.3))
make, far = f.detailed(draw)
RACED = True
