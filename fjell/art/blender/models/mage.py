# A caster: a long robe in the realm's colour, a tall hat, and a staff with a glowing stone; close up, a trimmed robe,
# a brimmed pointed hat, a beard, and a staff whose head curls round the stone.
from . import _figure as f
import math
def draw(kit):
    f.base(kit)
    T = 0.33
    if f.HI:
        top = f.person(kit, robe=True, tunic='#c0442a', hat='#6a1a14', beard='#d8d4cc', hands=[(0.12, -0.035, T - 0.08), (-0.09, -0.06, T - 0.14)])
    else:
        top = f.person(kit, robe=True, tunic='#c0442a', hood='#6a1a14')
    f.pole(kit, 'staff', (0.12, -0.03, 0.04), (0.12, -0.03, top + 0.2), 0.011, kit.mat('#5e3f2a'))
    if f.HI:
        for k in range(6):   # the staff head curling round the stone
            a0, a1 = k / 6 * 4.5, (k + 1) / 6 * 4.5
            p = lambda a: (0.12 + math.cos(a) * 0.03, -0.03, top + 0.23 + math.sin(a) * 0.03 - 0.02 + a * 0.005)
            f.pole(kit, f'curl{k}', p(a0), p(a1), 0.007, kit.mat('#5e3f2a'))
        kit.blob('orb', kit.mat('#9ad8ff', glow=0.5), (0.024, 0.024, 0.024), at=(0.12, -0.03, top + 0.23), subdiv=2, seed=9)
        kit.blob('book', kit.mat('#7a2a2a'), (0.03, 0.012, 0.04), at=(-0.09, -0.07, T - 0.14), subdiv=1, jitter=0)
    else:
        kit.blob('orb', kit.mat('#9ad8ff', glow=3.0), (0.03, 0.03, 0.03), at=(0.12, -0.03, top + 0.23), seed=9)
make, far = f.detailed(draw)
RACED = True
