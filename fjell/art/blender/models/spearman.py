# Spearman: a long spear held upright and a tall shield; close up, a bronze helmet, a padded coat and a leaf-bladed spear.
from . import _figure as f
def draw(kit):
    f.base(kit)
    T = 0.34
    top = f.person(kit, armour=f.LEATHER, helm='#a08050', hands=[(0.11, -0.03, T - 0.1), (-0.1, -0.05, T - 0.13)])
    f.shield(kit, (-0.115, -0.05, 0.2), r=0.085, round_=False)
    f.pole(kit, 'shaft', (0.11, -0.02, 0.05), (0.11, -0.02, top + 0.3), 0.01, kit.mat(f.WOOD))
    if f.HI:
        s = kit.mat(f.STEEL, rough=0.3)
        kit.cone('socket', kit.mat(f.DSTEEL), 0.013, 0.011, 0.03, seg=8, at=(0.11, -0.02, top + 0.29))
        kit.spiky('tip', s, 0.022, 0.0, 0.08, seg=2, at=(0.11, -0.02, top + 0.32), inner=0.35)
        kit.cone('butt', kit.mat(f.DSTEEL), 0.011, 0.006, 0.02, seg=8, at=(0.11, -0.02, 0.03))
        kit.cone('tassel', kit.team(), 0.018, 0.01, 0.03, seg=8, at=(0.11, -0.02, top + 0.26))
    else:
        kit.cone('tip', kit.mat(f.STEEL), 0.02, 0.0, 0.06, seg=4, at=(0.11, -0.02, top + 0.3))
make, far = f.detailed(draw)
RACED = True
