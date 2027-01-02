# A caster: a long robe in its race's own colour with a sash and mantle in the realm's colour, a tall hat, and a staff with
# a glowing stone; the flame of the Battlemage's school is in the robe's trim and the stone. Close up, a trimmed robe, a
# brimmed pointed hat, a beard, and a staff whose head curls round the stone.
from . import _figure as f
import math
ROBES = {   # each race's robe (the Godot casters' own where they have one, else the race's tunic)
    None: '#5a3f94', 'elves': '#3f8f6a', 'dwarves': '#6e4a3a', 'orcs': '#6a4a30', 'darkelves': '#8a1f3a', 'lizardfolk': '#c9a35a',
    'halflings': '#7a5a9a', 'drakkull': '#5a2a30', 'seaelves': '#2f6f9f', 'ashari': '#e6d2b0', 'rimeborn': '#4f7a96', 'barrowed': '#2e2e36',
}
FLAME = '#ffb347'
def draw(kit):
    robe = ROBES.get(f.RACE, ROBES[None]); hat = kit.shade(robe, -0.35)
    f.base(kit)
    T = 0.33
    if f.HI:
        top = f.person(kit, robe=True, tunic=robe, trim=FLAME, hat=hat, beard='#d8d4cc', hands=[(0.12, -0.035, T - 0.08), (-0.09, -0.06, T - 0.14)])
    else:
        top = f.person(kit, robe=True, tunic=robe, hood=hat)
    f.pole(kit, 'staff', (0.12, -0.03, 0.04), (0.12, -0.03, top + 0.2), 0.011, kit.mat('#5e3f2a'))
    if f.HI:
        for k in range(6):   # the staff head curling round the stone
            a0, a1 = k / 6 * 4.5, (k + 1) / 6 * 4.5
            p = lambda a: (0.12 + math.cos(a) * 0.03, -0.03, top + 0.23 + math.sin(a) * 0.03 - 0.02 + a * 0.005)
            f.pole(kit, f'curl{k}', p(a0), p(a1), 0.007, kit.mat('#5e3f2a'))
        kit.blob('orb', kit.mat(FLAME, glow=0.8), (0.024, 0.024, 0.024), at=(0.12, -0.03, top + 0.23), subdiv=2, seed=9)
        kit.blob('book', kit.mat('#7a2a2a'), (0.03, 0.012, 0.04), at=(-0.09, -0.07, T - 0.14), subdiv=1, jitter=0)
    else:
        kit.blob('orb', kit.mat(FLAME, glow=3.0), (0.03, 0.03, 0.03), at=(0.12, -0.03, top + 0.23), seed=9)
make, far = f.detailed(draw)
RACED = True
