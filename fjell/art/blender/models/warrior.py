# Warrior: a tunic in the realm's colour, a club over the shoulder and a round wooden shield.
from . import _figure as f
def make(kit):
    f.base(kit)
    top = f.person(kit, legs=f.LEATHER)
    f.shield(kit, (-0.11, -0.05, 0.2), face='#8a6240')
    f.pole(kit, 'club', (0.11, -0.02, top - 0.12), (0.16, 0.05, top + 0.12), 0.018, kit.mat(f.WOOD))
    kit.blob('clubhead', kit.mat('#6b4630'), (0.035, 0.035, 0.05), at=(0.16, 0.05, top + 0.13), seed=4)
