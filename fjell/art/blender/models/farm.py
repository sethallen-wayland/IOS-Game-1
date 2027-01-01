# A farm: wheat, a green crop and a fallow strip, a farmhouse with a thatched roof, a hay bale and a fence.
from . import _works as w
def make(kit):
    w.field(kit, 'wheat', (-0.45, -0.45), 12, 0.62, 0.5, '#7a5a3c', '#f0cf63', 6, 0.06)
    w.field(kit, 'greens', (0.45, -0.47), -8, 0.6, 0.48, '#7a5a3c', '#6fae48', 5, 0.045)
    w.field(kit, 'fallow', (-0.66, 0.2), 78, 0.5, 0.34, '#7a5a3c', '#94683f', 5, 0.02)
    w.hut(kit, 'house', (0.05, 0.62), 8, 0.3, 0.22, 0.17, roof='#c9a35a')
    bale = kit.cone('bale', kit.mat('#e3c35c'), 0.06, 0.06, 0.12, seg=8, at=(-0.3, 0.5, 0.06)); bale.rotation_euler = (1.5708, 0, 0.5)
    w.fence(kit, 'fence', (-0.72, -0.12), (-0.14, -0.14), 4)
