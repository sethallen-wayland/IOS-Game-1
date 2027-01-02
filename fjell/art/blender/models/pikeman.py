# Pikeman: a pike twice his height held upright in both hands, a brimmed morion helmet, a breastplate over a quilted coat
# in the realm's colour, no shield.
from . import _figure as f
def draw(kit):
    f.base(kit)
    T = 0.34
    top = f.person(kit, armour='#c9b48a', helm=f.STEEL, pauldrons=f.STEEL if f.HI else None, hands=[(0.09, -0.05, T - 0.06), (0.07, -0.05, T - 0.18)])
    f.pole(kit, 'pike', (0.08, -0.05, 0.03), (0.08, -0.05, top + 0.6), 0.009, kit.mat(f.WOOD))
    kit.spiky('tip', kit.mat(f.STEEL, rough=0.3), 0.016, 0.0, 0.07, seg=2 if f.HI else 4, at=(0.08, -0.05, top + 0.6), inner=0.35)
    kit.cone('brim', kit.mat(f.STEEL, rough=0.35), 0.09, 0.085, 0.01, seg=14 if f.HI else 8, at=(0, 0, top + 0.08))
    kit.cone('crest', kit.mat(f.STEEL, rough=0.35), 0.01, 0.01, 0.05, seg=4, at=(0, 0, top + 0.1)).scale = (0.4, 5, 1)
    if f.HI:
        kit.cone('breast', kit.mat(f.STEEL, rough=0.3), 0.084, 0.09, 0.1, seg=12, at=(0, 0, 0.22))
        for k in range(3): kit.cone(f'lang{k}', kit.mat(f.DSTEEL), 0.011, 0.011, 0.03, seg=6, at=(0.08, -0.05, top + 0.52 - k * 0.03))
        kit.cone('tassel', kit.team(), 0.016, 0.008, 0.03, seg=8, at=(0.08, -0.05, top + 0.55))
make, far = f.detailed(draw)
RACED = True
