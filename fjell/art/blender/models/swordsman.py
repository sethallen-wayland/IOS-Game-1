# Swordsman: mail and a steel helmet, a sword raised, a shield in the realm's colour; close up, pauldrons, a mail skirt,
# and a sword with a crossguard and pommel.
from . import _figure as f
def draw(kit):
    f.base(kit)
    T = 0.34
    top = f.person(kit, armour=f.DSTEEL, legs=f.DSTEEL, helm=f.STEEL, hands=[(0.12, -0.035, T - 0.08), (-0.1, -0.04, T - 0.12)], pauldrons=f.STEEL, boots='#3a3a40')
    f.shield(kit, (-0.115, -0.05, 0.21))
    if f.HI:
        s = kit.mat('#d0d6e0', rough=0.25)
        f.pole(kit, 'blade', (0.122, -0.036, top - 0.06), (0.142, -0.056, top + 0.2), 0.011, s, 0.004)
        f.pole(kit, 'fuller', (0.121, -0.046, top - 0.05), (0.14, -0.063, top + 0.16), 0.003, kit.mat(f.DSTEEL))
        f.pole(kit, 'guard', (0.09, -0.04, top - 0.075), (0.155, -0.03, top - 0.075), 0.009, kit.mat('#d8b860', rough=0.35))
        f.pole(kit, 'grip', (0.12, -0.035, top - 0.075), (0.118, -0.033, top - 0.12), 0.009, kit.mat(f.LEATHER))
        kit.blob('pommel', kit.mat('#d8b860', rough=0.35), (0.013, 0.013, 0.013), at=(0.118, -0.033, top - 0.125), subdiv=1, jitter=0)
        kit.cone('mail', kit.mat(f.DSTEEL, rough=0.5), 0.092, 0.086, 0.05, seg=14, at=(0, 0, 0.13))
    else:
        f.pole(kit, 'blade', (0.12, -0.03, top - 0.08), (0.14, -0.05, top + 0.2), 0.012, kit.mat(f.STEEL))
        f.pole(kit, 'guard', (0.09, -0.04, top - 0.08), (0.15, -0.02, top - 0.08), 0.01, kit.mat(f.DSTEEL))
make, far = f.detailed(draw)
RACED = True
