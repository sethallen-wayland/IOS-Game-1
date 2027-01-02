# Warrior: a tunic in the realm's colour, the race's own rough weapon over the shoulder (a club, a spear, a hammer, a sickle...) and a round wooden shield; close up, a fur mantle,
# a beard.
from . import _figure as f
def draw(kit):
    f.base(kit)
    T = 0.34
    top = f.person(kit, armour=f.LEATHER, legs=f.LEATHER, hands=[(0.11, -0.03, T - 0.12), (-0.1, -0.04, T - 0.13)], beard='#5a3a22', hair='#5a3a22')
    f.shield(kit, (-0.11, -0.05, 0.2), face='#8a6240')
    f.weapon(kit, 'w', (0.11, -0.02, top - 0.12), (0.16, 0.05, top + 0.12), f.CLUBS.get(f.RACE, 'club'))
    if f.HI:
        kit.leaves('fur', kit.mat('#8a7050'), (0.1, 0.075, 0.03), at=(0, 0.005, top - 0.005), seed=3, subdiv=2, jitter=0.3, lumps=6)
make, far = f.detailed(draw)
RACED = True
