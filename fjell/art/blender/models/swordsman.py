# Swordsman: mail and a steel helmet, the race's own blade raised (a sword, an axe, a cleaver, a scimitar, a trident...), a shield in the realm's colour; close up, pauldrons, a mail skirt,
# and the blade's fine parts.
from . import _figure as f
def draw(kit):
    f.base(kit)
    T = 0.34
    top = f.person(kit, armour=f.DSTEEL, legs=f.DSTEEL, helm=f.STEEL, hands=[(0.12, -0.035, T - 0.08), (-0.1, -0.04, T - 0.12)], pauldrons=f.STEEL, boots='#3a3a40')
    f.shield(kit, (-0.115, -0.05, 0.21))
    f.weapon(kit, 's', (0.12, -0.035, T - 0.08), (0.14, -0.056, top + 0.2), f.SWORDS.get(f.RACE, 'straight'))
    if f.HI:
        kit.cone('mail', kit.mat(f.DSTEEL, rough=0.5), 0.092, 0.086, 0.05, seg=14, at=(0, 0, 0.13))
make, far = f.detailed(draw)
RACED = True
