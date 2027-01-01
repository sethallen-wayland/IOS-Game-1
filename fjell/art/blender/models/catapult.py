# Catapult: a wooden frame on wheels, its arm cocked with a stone; a banner in the realm's colour. Close up, spoked wheels,
# cross braces, a rope winch, iron bands and a sling of stones waiting beside it.
from . import _figure as f
import math
def draw(kit):
    f.base(kit, r=0.28)
    wood = kit.mat('#8a6240'); dark = kit.mat('#5e3f2a'); iron = kit.mat(f.DSTEEL, rough=0.4); rope = kit.mat('#c8b080')
    bx = kit.bbox if f.HI else kit.box
    for k, dx in enumerate((-0.1, 0.1)):
        bx(f'rail{k}', wood, (0.035, 0.36, 0.04), at=(dx, 0, 0.07))
        for j, dy in enumerate((-0.13, 0.13)):
            x = dx * 1.25
            if f.HI:
                w = kit.cone(f'wheel{k}{j}', dark, 0.056, 0.056, 0.02, seg=16, at=(x - 0.01 * (1 if dx > 0 else -1) * 0, dy, 0.08)); w.rotation_euler = (0, 1.5708, 0)
                kit.cone(f'tyre{k}{j}', iron, 0.058, 0.058, 0.012, seg=16, at=(x, dy, 0.08)).rotation_euler = (0, 1.5708, 0)
                kit.cone(f'hub{k}{j}', iron, 0.014, 0.01, 0.035, seg=8, at=(x - 0.005, dy, 0.08)).rotation_euler = (0, 1.5708, 0)
            else:
                w = kit.cone(f'wheel{k}{j}', dark, 0.055, 0.055, 0.025, seg=10, at=(x, dy, 0.08)); w.rotation_euler = (0, 1.5708, 0)
        f.pole(kit, f'post{k}', (dx, 0.02, 0.1), (dx, -0.02, 0.28), 0.018, wood)
        if f.HI:
            f.pole(kit, f'brace{k}', (dx, -0.14, 0.1), (dx, -0.02, 0.25), 0.011, wood)
            f.pole(kit, f'brace2{k}', (dx, 0.14, 0.1), (dx, 0.02, 0.25), 0.011, wood)
            for j, dy in enumerate((-0.16, 0.0, 0.16)):
                kit.box(f'band{k}{j}', iron, (0.04, 0.012, 0.045), at=(dx, dy, 0.068))
    f.pole(kit, 'axle', (-0.11, 0.0, 0.26), (0.11, 0.0, 0.26), 0.015, dark)
    f.pole(kit, 'arm', (0, 0.16, 0.12), (0, -0.14, 0.42), 0.018, wood)
    kit.cone('cup', dark, 0.045, 0.05, 0.03, seg=8 if not f.HI else 14, at=(0, -0.15, 0.42))
    kit.blob('stone', kit.mat('#8f9096'), (0.035, 0.035, 0.035), at=(0, -0.15, 0.47), seed=2, subdiv=2 if f.HI else 1)
    kit.banner('flag', (0.1, 0.16, 0.1), pole_h=0.3, size=0.08)
    if f.HI:
        f.pole(kit, 'crossbar', (-0.1, 0.12, 0.1), (0.1, 0.12, 0.1), 0.012, wood)
        f.pole(kit, 'winch', (-0.1, 0.15, 0.13), (0.1, 0.15, 0.13), 0.016, dark)
        for k in range(4):
            kit.cone(f'coil{k}', rope, 0.02, 0.02, 0.008, seg=10, at=(-0.03 + k * 0.02, 0.15, 0.13)).rotation_euler = (0, 1.5708, 0)
        f.pole(kit, 'rope', (0, 0.15, 0.13), (0, 0.13, 0.15), 0.005, rope)
        for k in range(4):
            a = k * 1.6
            kit.blob(f'ammo{k}', kit.mat(['#8f9096', '#7a7b82'][k % 2]), (0.03, 0.03, 0.028), at=(-0.17 + math.cos(a) * 0.03, -0.14 + math.sin(a) * 0.03, 0.055 + (k == 3) * 0.03), subdiv=2, jitter=0.1, seed=10 + k)
make, far = f.detailed(draw)
RACED = True
