# High Priest (Life): a taller figure in the race's robe with a gold stole with a high mitre, a crook-headed gold staff and a smoking
# censer on a chain; a soft halo of green light.
from . import _figure as f, _arms as a, _caster as c
import math
def draw(kit):
    top, T = c.caster(kit, '#e0b840', '#f4f0e4', '#9ae07a', scale=1.06)
    gold = kit.mat('#e0b840', rough=0.3)
    kit.cone('mitre', kit.mat('#e0b840'), 0.05, 0.02, 0.14, seg=4 if not f.HI else 8, at=(0, 0, top + 0.1)).scale = (1, 0.6, 1)
    f.pole(kit, 'staff', (0.13, -0.035, 0.04), (0.13, -0.035, top + 0.2), 0.011, gold)
    for k in range(5 if f.HI else 3):
        a0, a1 = k / 5 * 3.6, (k + 1) / 5 * 3.6
        p = lambda t: (0.13 + 0.035 * (1 - math.cos(t)), -0.035, top + 0.2 + 0.035 * math.sin(t))
        f.pole(kit, f'crook{k}', p(a0), p(a1), 0.008, gold)
    kit.blob('censer', gold, (0.02, 0.02, 0.024), at=(-0.1, -0.08, T - 0.24), subdiv=1, jitter=0)
    f.pole(kit, 'chain', (-0.09, -0.06, T - 0.14), (-0.1, -0.08, T - 0.22), 0.003, gold)
    a.float_ring(kit, 'halo', (0, 0.02, top + 0.2), 0.07, '#9ae07a')
    if f.HI:
        kit.cone('mitreband', gold, 0.051, 0.048, 0.02, seg=8, at=(0, 0, top + 0.1)).scale = (1, 0.6, 1)
        for k in range(3): kit.blob(f'smoke{k}', kit.mat('#d8d8d0', rough=1), (0.015 + k * 0.004,) * 3, at=(-0.1 + k * 0.01, -0.08, T - 0.19 + k * 0.04), subdiv=1)
make, far = f.detailed(draw)
RACED = True
