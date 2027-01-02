# Warlord (hero): a big figure in the race's metal with a crowned helm, a long cape and a fur mantle, a great two-headed
# axe raised, and a war banner in the realm's colour on the back.
from . import _figure as f, _arms as a
def draw(kit):
    f.base(kit, r=0.22)
    T = 0.36
    top = f.person(kit, scale=1.08, armour=f.DSTEEL, legs=f.DSTEEL, helm=f.STEEL, pauldrons=f.STEEL, hands=[(0.13, -0.04, T - 0.02), (-0.1, -0.06, T - 0.14)])
    a.cape(kit, 'c', (0, 0, 0.21), w=0.18, h=0.3)
    a.axe(kit, 'x', (0.13, -0.04, T - 0.2), (0.14, -0.05, top + 0.22), head=0.07, double=True)
    kit.banner('flag', (0.0, 0.1, top - 0.06), pole_h=0.3, size=0.08)
    for k in range(5 if f.HI else 3):
        import math
        an = k / (5 if f.HI else 3) * math.tau
        kit.cone(f'crown{k}', kit.mat('#e0b840', rough=0.3), 0.012, 0.0, 0.035, seg=4, at=(math.cos(an) * 0.05, math.sin(an) * 0.05, top + 0.12))
    if f.HI:
        kit.cone('fur', kit.mat('#5a4a3a', rough=0.95), 0.11, 0.06, 0.045, seg=14, at=(0, 0, top - 0.03))
        kit.cone('crownband', kit.mat('#e0b840', rough=0.3), 0.062, 0.062, 0.012, seg=14, at=(0, 0, top + 0.115))
make, far = f.detailed(draw)
RACED = True
