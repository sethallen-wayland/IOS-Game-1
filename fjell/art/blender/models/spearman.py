# Spearman: a long spear held upright and a tall shield.
from . import _figure as f
def make(kit):
    f.base(kit)
    top = f.person(kit, helm='#a08050')
    f.shield(kit, (-0.115, -0.05, 0.2), r=0.085, round_=False)
    f.pole(kit, 'shaft', (0.11, -0.02, 0.05), (0.11, -0.02, top + 0.3), 0.01, kit.mat(f.WOOD))
    kit.cone('tip', kit.mat(f.STEEL), 0.02, 0.0, 0.06, seg=4, at=(0.11, -0.02, top + 0.3))
