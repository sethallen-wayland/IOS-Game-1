# Necromancer (Shadow): the race's robe with a black stole and bone trim, a skull-topped bone staff with a sickly green glow, a collar of bone
# spikes and skulls at its feet.
from . import _figure as f, _arms as a, _caster as c
def draw(kit):
    top, T = c.caster(kit, '#18161a', '#d8d0b8', '#7aff8a', head='hood', scale=1.04)
    bone = kit.mat('#e0d8c0', rough=0.6)
    f.pole(kit, 'staff', (0.13, -0.035, 0.04), (0.13, -0.035, top + 0.18), 0.01, bone)
    kit.blob('skull', bone, (0.03, 0.03, 0.032), at=(0.13, -0.035, top + 0.22), subdiv=1, jitter=0.02)
    kit.blob('glow', kit.mat('#7aff8a', glow=1.5), (0.04, 0.04, 0.04), at=(0.13, -0.035, top + 0.22), subdiv=1, jitter=0.2) if not f.HI else None
    for k in range(6 if f.HI else 3):
        import math
        an = k / (6 if f.HI else 3) * math.pi + 0.0
        kit.cone(f'spike{k}', bone, 0.01, 0.0, 0.05, seg=4, at=(math.cos(an) * 0.08, math.sin(an) * 0.05 + 0.02, top + 0.0)).rotation_euler = (-0.3, math.cos(an) * 0.6, 0)
    if f.HI:
        for k in range(2): kit.blob(f'eye{k}', kit.mat('#7aff8a', glow=1.5), (0.006, 0.004, 0.006), at=(0.13 + (k * 2 - 1) * 0.011, -0.063, top + 0.225), subdiv=1, jitter=0)
        for k, (x, y) in enumerate(((-0.13, -0.06), (0.15, 0.05), (-0.08, 0.13))): kit.blob(f'fskull{k}', bone, (0.02, 0.02, 0.02), at=(x, y, 0.05), subdiv=1, jitter=0.02)
make, far = f.detailed(draw)
RACED = True
