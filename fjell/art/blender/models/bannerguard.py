# Banner Guard (Humans): a heavy soldier in plate with a kite shield, holding the realm's great banner high.
from . import _figure as f
def draw(kit):
    f.base(kit)
    top = f.person(kit, helm=f.STEEL, pauldrons=f.STEEL if f.HI else None, cloak='#8a3030' if f.HI else None, hands=[(0.1, -0.03, 0.2), (-0.1, -0.08, 0.2)])
    f.pole(kit, 'pole', (0.1, -0.03, 0.04), (0.1, -0.03, top + 0.32), 0.009, kit.mat(f.WOOD))
    kit.box('flag', kit.team(), (0.005, 0.16, 0.13), at=(0.1, 0.05, top + 0.22))
    kit.box('bar', kit.mat(f.WOOD), (0.01, 0.18, 0.01), at=(0.1, 0.05, top + 0.29))
    if f.HI:
        kit.box('flagtrim', kit.mat('#e0c060', rough=0.4), (0.006, 0.16, 0.012), at=(0.1, 0.05, top + 0.155))
        kit.blob('emblem', kit.mat('#f0e0a0'), (0.004, 0.035, 0.035), at=(0.103, 0.05, top + 0.22), subdiv=1, jitter=0)
        kit.cone('finial', kit.mat('#e0c060', rough=0.3), 0.015, 0, 0.04, seg=6, at=(0.1, -0.03, top + 0.32))
    f.shield(kit, (-0.11, -0.1, 0.22), r=0.075, round_=False)
make, far = f.detailed(draw)
