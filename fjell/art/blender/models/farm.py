# A farm: wheat, a green crop and a fallow strip, a farmhouse with a thatched roof, a hay bale and a fence.
import math, random
from . import _works as w
def draw(kit):
    w.field(kit, 'wheat', (-0.45, -0.45), 12, 0.62, 0.5, '#7a5a3c', '#f0cf63', 6, 0.06)
    w.field(kit, 'greens', (0.45, -0.47), -8, 0.6, 0.48, '#7a5a3c', '#6fae48', 5, 0.045)
    w.field(kit, 'fallow', (-0.66, 0.2), 78, 0.5, 0.34, '#7a5a3c', '#94683f', 5, 0.02)
    w.hut(kit, 'house', (0.05, 0.62), 8, 0.3, 0.22, 0.17, roof='#c9a35a')
    bale = kit.cone('bale', kit.mat('#e3c35c'), 0.06, 0.06, 0.12, seg=8, at=(-0.3, 0.5, 0.06)); bale.rotation_euler = (1.5708, 0, 0.5)
    w.fence(kit, 'fence', (-0.72, -0.12), (-0.14, -0.14), 4)
    if w.HI:
        # a scarecrow in the wheat, a cart by the house, a water butt and chickens
        kit.rod('scpost', kit.mat(w.DWOOD), (-0.45, -0.4, 0), (-0.45, -0.4, 0.3), 0.008, seg=4)
        kit.rod('scarm', kit.mat(w.DWOOD), (-0.53, -0.4, 0.24), (-0.37, -0.4, 0.24), 0.006, seg=4)
        kit.cone('scbody', kit.team(), 0.035, 0.025, 0.09, seg=8, at=(-0.45, -0.4, 0.16))
        kit.blob('schead', kit.mat('#e3c35c'), (0.025, 0.025, 0.028), at=(-0.45, -0.4, 0.29))
        kit.cone('schat', kit.mat('#6a5030'), 0.04, 0.0, 0.04, seg=8, at=(-0.45, -0.4, 0.305))
        kit.bbox('cart', kit.mat(w.WOOD), (0.16, 0.1, 0.05), at=(0.32, 0.55, 0.05))
        for k in (-1, 1):
            kit.cone(f'cw{k}', kit.mat(w.DWOOD), 0.045, 0.045, 0.012, seg=12, at=(0.32, 0.55 + k * 0.056, 0.045)).rotation_euler = (math.pi / 2, 0, 0)
        kit.rod('shaft', kit.mat(w.WOOD), (0.4, 0.55, 0.07), (0.52, 0.55, 0.02), 0.006, seg=4)
        kit.blob('load', kit.mat('#e3c35c'), (0.07, 0.045, 0.03), at=(0.32, 0.55, 0.1))
        kit.cone('butt', kit.mat(w.WOOD), 0.035, 0.035, 0.07, seg=10, at=(-0.12, 0.56, 0))
        for k, (x, y) in enumerate(((0.12, 0.35), (0.2, 0.3), (0.05, 0.28))):
            kit.blob(f'hen{k}', kit.mat('#f4efe4' if k else '#a0603a'), (0.025, 0.018, 0.02), at=(x, y, 0.03), subdiv=1, jitter=0.05)
            kit.cone(f'comb{k}', kit.mat('#d03030'), 0.006, 0.0, 0.012, seg=3, at=(x + 0.018, y, 0.045))
make, far = w.detailed(draw, clutter=True)
RACED = True
