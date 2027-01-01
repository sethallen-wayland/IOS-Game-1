# Swordsman: mail and a steel helmet, a sword raised, a shield in the realm's colour.
from . import _figure as f
def make(kit):
    f.base(kit)
    top = f.person(kit, legs=f.DSTEEL, helm=f.STEEL)
    f.shield(kit, (-0.115, -0.05, 0.21))
    f.pole(kit, 'blade', (0.12, -0.03, top - 0.08), (0.14, -0.05, top + 0.2), 0.012, kit.mat(f.STEEL))
    f.pole(kit, 'guard', (0.09, -0.04, top - 0.08), (0.15, -0.02, top - 0.08), 0.01, kit.mat(f.DSTEEL))
