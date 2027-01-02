# Champion: full plate in the race's metal, a closed great helm with a plume in the realm's colour, a cape, and a great
# sword held point-up in both hands.
from . import _figure as f, _arms as a
def draw(kit):
    f.base(kit)
    T = 0.34
    top = f.person(kit, armour=f.STEEL, legs=f.STEEL, helm=f.STEEL, pauldrons=f.STEEL, boots=f.DSTEEL, hands=[(0.05, -0.08, T - 0.12), (-0.02, -0.085, T - 0.13)])
    a.cape(kit, 'c', (0, 0, 0.2))
    f.weapon(kit, 'g', (0.02, -0.09, T - 0.1), (0.02, -0.1, top + 0.3), 'great' if f.SWORDS.get(f.RACE) in ('straight', None) else f.SWORDS[f.RACE])
    a.plume(kit, 'p', (0, 0.0, top + 0.13))
    if f.HI:
        kit.box('visor', kit.mat(f.DSTEEL), (0.07, 0.01, 0.012), at=(0, -0.058, top + 0.085))
        for k, dx in enumerate((-0.042, 0.042)):
            kit.blob(f'knee{k}', kit.mat(f.STEEL, rough=0.3), (0.028, 0.02, 0.022), at=(dx, -0.025, 0.12), subdiv=1, jitter=0)
        kit.cone('gorget', kit.mat(f.STEEL, rough=0.3), 0.05, 0.035, 0.03, seg=12, at=(0, 0, top - 0.01))
make, far = f.detailed(draw)
RACED = True
