# Archmage (any school): the race's robe sewn with gold stars, a white stole, a very tall starry hat, a long beard, a staff with four
# coloured stones for the four schools, and rings of light turning round it.
from . import _figure as f, _arms as a, _caster as c
import math
def draw(kit):
    top, T = c.caster(kit, '#f4f0e4', '#e0b840', '#ffffff', head='hat', beard='#f0f0f0', scale=1.06)
    f.pole(kit, 'staff', (0.13, -0.035, 0.04), (0.13, -0.035, top + 0.22), 0.012, kit.mat('#e0d8c0'))
    for k, col in enumerate(('#9ae07a', '#ffb347', '#b8e0ff', '#b070ff')):
        an = k / 4 * math.tau
        kit.blob(f'stone{k}', kit.mat(col, glow=1.0), (0.014, 0.014, 0.014), at=(0.13 + math.cos(an) * 0.022, -0.035 + math.sin(an) * 0.022, top + 0.24), subdiv=1, jitter=0)
    a.float_ring(kit, 'ring', (0, 0, 0.2), 0.17, '#ffe9a0', n=8)
    if f.HI:
        for k in range(8):
            an = k * 2.4
            kit.cone(f'star{k}', kit.mat('#e0b840', glow=0.3), 0.01, 0.01, 0.004, seg=5, at=(math.cos(an) * 0.1, math.sin(an) * 0.1 - 0.0, 0.06 + k * 0.025)).rotation_euler = (1.5708, 0, an)
make, far = f.detailed(draw)
RACED = True
