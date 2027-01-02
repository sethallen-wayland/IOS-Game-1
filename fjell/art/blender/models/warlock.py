# Warlock (Shadow): the race's robe with a purple stole and a pointed dark hood hiding the face, a twisted black staff with a violet flame,
# and a shadow pooling at the feet.
from . import _figure as f, _arms as a, _caster as c
import math
def draw(kit):
    top, T = c.caster(kit, '#6a2f8a', '#9a5ad8', '#b070ff', head='hood_dark')
    for k in range(6 if f.HI else 3):
        n = 6 if f.HI else 3
        p = lambda t: (0.12 + 0.012 * math.sin(t * 9), -0.035 + 0.012 * math.cos(t * 9), 0.04 + t * (top + 0.16))
        f.pole(kit, f'staff{k}', p(k / n), p((k + 1) / n), 0.011, kit.mat('#1a1418'))
    kit.spiky('vflame', kit.mat('#b070ff', glow=1.5), 0.028, 0.0, 0.08, seg=6, at=(0.12, -0.035, top + 0.2), inner=0.5)
    kit.cone('shadow', kit.mat('#140c1c'), 0.16, 0.15, 0.006, seg=14 if f.HI else 8, at=(0, 0, 0.035))
    if f.HI:
        for k in range(2): kit.blob(f'eyeglow{k}', kit.mat('#b070ff', glow=1.2), (0.008, 0.005, 0.006), at=((k * 2 - 1) * 0.018, -0.05, top + 0.08), subdiv=1, jitter=0)
make, far = f.detailed(draw)
RACED = True
