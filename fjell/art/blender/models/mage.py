# A caster: a long robe in the realm's colour, a tall hat, and a staff with a glowing stone.
from . import _figure as f
def make(kit):
    f.base(kit)
    top = f.person(kit, robe=True, hood='#3a2f5a')
    f.pole(kit, 'staff', (0.12, -0.03, 0.04), (0.12, -0.03, top + 0.2), 0.011, kit.mat('#5e3f2a'))
    kit.blob('orb', kit.mat('#9ad8ff', glow=3.0), (0.03, 0.03, 0.03), at=(0.12, -0.03, top + 0.23), seed=9)
