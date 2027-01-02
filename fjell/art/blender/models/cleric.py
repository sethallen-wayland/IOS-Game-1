# Cleric (Life): the race's robe with a green stole and a mantle in the realm's colour, a wooden staff topped with a glowing
# leaf-green sun disc, and a satchel of herbs.
from . import _figure as f, _arms as a, _caster as c
def draw(kit):
    top, T = c.caster(kit, '#4f9a4f', '#ece6d8', '#9ae07a')
    f.pole(kit, 'staff', (0.12, -0.035, 0.04), (0.12, -0.035, top + 0.16), 0.011, kit.mat(f.WOOD))
    d = kit.cone('disc', kit.mat('#9ae07a', glow=1.0), 0.045, 0.045, 0.01, seg=16 if f.HI else 8, at=(0.12, -0.035, top + 0.2)); d.rotation_euler = (1.5708, 0, 0)
    if f.HI:
        for k in range(8):
            import math
            an = k / 8 * math.tau
            kit.cone(f'ray{k}', kit.mat('#e0c040', glow=0.5), 0.008, 0.0, 0.03, seg=4, at=(0.12 + math.cos(an) * 0.05, -0.04, top + 0.205 + math.sin(an) * 0.05)).rotation_euler = (0, -an + 1.5708, 0)
        kit.box('satchel', kit.mat(f.LEATHER), (0.045, 0.025, 0.045), at=(-0.1, -0.02, 0.14))
        for k in range(3): kit.blob(f'herb{k}', kit.mat('#5aa85a'), (0.01, 0.01, 0.02), at=(-0.115 + k * 0.012, -0.02, 0.17), subdiv=1)
make, far = f.detailed(draw)
RACED = True
