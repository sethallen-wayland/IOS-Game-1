# Scorpion: a lighter bolt-thrower on a two-wheeled cart, with a wicker shield facing forward and a rack of bolts; a
# banner in the realm's colour.
from . import _figure as f, _arms as a
def draw(kit):
    f.base(kit, r=0.26)
    wood = kit.mat('#8a6240'); dark = kit.mat('#5e3f2a'); iron = kit.mat(f.DSTEEL, rough=0.4)
    a.wheels(kit, 'wh', (-0.13, 0.13), (0.05,), r=0.06)
    kit.box('cart', wood, (0.22, 0.26, 0.03), at=(0, 0.02, 0.1))
    f.pole(kit, 'tongue', (0, 0.15, 0.1), (0, 0.3, 0.04), 0.012, wood)
    f.pole(kit, 'post', (0, 0, 0.12), (0, 0, 0.24), 0.02, dark)
    kit.box('stock', wood, (0.04, 0.26, 0.035), at=(0, -0.01, 0.25)).rotation_euler = (0.12, 0, 0)
    for k, side in enumerate((-1, 1)):
        f.pole(kit, f'arm{k}', (side * 0.04, -0.09, 0.27), (side * 0.14, -0.05, 0.28), 0.009, wood)
        f.pole(kit, f'str{k}', (side * 0.14, -0.05, 0.28), (0, 0.08, 0.26), 0.0025, kit.mat('#e8e0d0'))
    kit.box('screen', kit.team('#d8d0c0'), (0.2, 0.015, 0.11), at=(0, -0.12, 0.12))
    kit.banner('flag', (0.11, 0.12, 0.11), pole_h=0.22, size=0.06)
    if f.HI:
        for k in range(6): f.pole(kit, f'wick{k}', (-0.095 + k * 0.038, -0.128, 0.12), (-0.095 + k * 0.038, -0.128, 0.23), 0.004, kit.mat('#b09a6a'))
        for k in range(5): f.pole(kit, f'rack{k}', (-0.09 + k * 0.012, 0.1, 0.13), (-0.09 + k * 0.012, -0.05, 0.13), 0.004, kit.mat(f.WOOD))
        f.pole(kit, 'bolt', (0, 0.08, 0.27), (0, -0.16, 0.24), 0.005, kit.mat(f.WOOD))
make, far = f.detailed(draw)
RACED = True
