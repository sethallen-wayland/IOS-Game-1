# Warrior: a tunic in the realm's colour, a club over the shoulder and a round wooden shield; close up, a fur mantle,
# a beard, and a studded club.
from . import _figure as f
def draw(kit):
    f.base(kit)
    T = 0.34
    top = f.person(kit, armour=f.LEATHER, legs=f.LEATHER, hands=[(0.11, -0.03, T - 0.12), (-0.1, -0.04, T - 0.13)], beard='#5a3a22', hair='#5a3a22')
    f.shield(kit, (-0.11, -0.05, 0.2), face='#8a6240')
    f.pole(kit, 'club', (0.11, -0.02, top - 0.12), (0.16, 0.05, top + 0.12), 0.018, kit.mat(f.WOOD), 0.022 if f.HI else None)
    kit.blob('clubhead', kit.mat('#6b4630'), (0.035, 0.035, 0.05), at=(0.16, 0.05, top + 0.13), seed=4, subdiv=2 if f.HI else 1)
    if f.HI:
        for k in range(5):   # iron studs in the club head
            import math
            a = k * 1.3
            kit.cone(f'stud{k}', kit.mat(f.DSTEEL), 0.008, 0.0, 0.018, seg=4, at=(0.16 + math.cos(a) * 0.03, 0.05 + math.sin(a) * 0.03, top + 0.12 + (k % 2) * 0.03)).rotation_euler = (math.sin(a) * -1.5, math.cos(a) * 1.5, 0)
        kit.leaves('fur', kit.mat('#8a7050'), (0.1, 0.075, 0.03), at=(0, 0.005, top - 0.005), seed=3, subdiv=2, jitter=0.3, lumps=6)
make, far = f.detailed(draw)
RACED = True
