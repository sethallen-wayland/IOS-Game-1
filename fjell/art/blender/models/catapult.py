# Catapult: a wooden frame on wheels, its arm cocked with a stone; a banner in the realm's colour.
from . import _figure as f
def make(kit):
    f.base(kit, r=0.28)
    wood = kit.mat('#8a6240'); dark = kit.mat('#5e3f2a')
    for k, dx in enumerate((-0.1, 0.1)):
        kit.box(f'rail{k}', wood, (0.035, 0.36, 0.04), at=(dx, 0, 0.07))
        for j, dy in enumerate((-0.13, 0.13)):
            w = kit.cone(f'wheel{k}{j}', dark, 0.055, 0.055, 0.025, seg=10, at=(dx * 1.25, dy, 0.08)); w.rotation_euler = (0, 1.5708, 0)
        f.pole(kit, f'post{k}', (dx, 0.02, 0.1), (dx, -0.02, 0.28), 0.018, wood)
    f.pole(kit, 'axle', (-0.11, 0.0, 0.26), (0.11, 0.0, 0.26), 0.015, dark)
    f.pole(kit, 'arm', (0, 0.16, 0.12), (0, -0.14, 0.42), 0.018, wood)
    kit.cone('cup', dark, 0.045, 0.05, 0.03, seg=8, at=(0, -0.15, 0.42))
    kit.blob('stone', kit.mat('#8f9096'), (0.035, 0.035, 0.035), at=(0, -0.15, 0.47), seed=2)
    kit.banner('flag', (0.1, 0.16, 0.1), pole_h=0.3, size=0.08)
