# Bombard: a fat iron barrel bound with hoops on a heavy timber bed, its mouth raised; powder kegs and stone shot beside
# it, and a banner in the realm's colour.
from . import _figure as f, _arms as a
import math
def draw(kit):
    f.base(kit, r=0.28)
    wood = kit.mat('#6e4a2c'); iron = kit.mat('#4a4a50', rough=0.4)
    kit.box('bed', wood, (0.18, 0.36, 0.06), at=(0, 0, 0.04))
    b = kit.cone('barrel', iron, 0.07, 0.085, 0.34, seg=16 if f.HI else 8, at=(0, 0.14, 0.14)); b.rotation_euler = (math.pi / 2 - 0.35 + math.pi, 0, 0)
    kit.cone('mouth', kit.mat('#1a1a1a'), 0.06, 0.06, 0.01, seg=16 if f.HI else 8, at=(0, -0.18, 0.26)).rotation_euler = (math.pi / 2 - 0.35, 0, 0)
    kit.box('wedge', wood, (0.12, 0.08, 0.08), at=(0, -0.08, 0.1))
    kit.banner('flag', (0.12, 0.15, 0.1), pole_h=0.26, size=0.07)
    if f.HI:
        for k in range(5):
            t = -0.13 + k * 0.07
            kit.cone(f'hoop{k}', kit.mat('#5a5a62', rough=0.35), 0.086 + k * 0.003, 0.086 + k * 0.003, 0.018, seg=16, at=(0, t * math.cos(0.35) * -1 + 0.0, 0.2 + t * math.sin(0.35) * -1)).rotation_euler = (math.pi / 2 - 0.35, 0, 0)
        for k in range(2):
            kit.cone(f'keg{k}', kit.mat('#8a6240'), 0.035, 0.035, 0.07, seg=12, at=(-0.16, -0.06 + k * 0.08, 0.04))
        for k in range(3): kit.blob(f'shot{k}', kit.mat('#8f9096'), (0.025, 0.025, 0.025), at=(0.15, -0.1 + k * 0.05, 0.06), subdiv=2, seed=20 + k)
        f.pole(kit, 'rammer', (-0.1, 0.2, 0.04), (-0.13, -0.2, 0.06), 0.006, kit.mat(f.WOOD))
make, far = f.detailed(draw)
RACED = True
