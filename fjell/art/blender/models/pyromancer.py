# Pyromancer (Flame): the race's robe with an ember stole, a horned hood, no staff: fire held in both open hands and three flames
# circling overhead.
from . import _figure as f, _arms as a, _caster as c
def draw(kit):
    T = 0.33
    top, T = c.caster(kit, '#c0401a', '#ffb347', '#ffb347', head='hood', hands=[(0.12, -0.08, T - 0.08), (-0.12, -0.08, T - 0.08)])
    for k, x in enumerate((0.12, -0.12)):
        kit.spiky(f'fire{k}', kit.mat('#ff8a2a', glow=1.5), 0.03, 0.0, 0.08, seg=6, at=(x, -0.08, T - 0.07), inner=0.5)
    a.float_ring(kit, 'ring', (0, 0, top + 0.2), 0.08, '#ffb347', n=3)
    for k, side in enumerate((-1, 1)):
        kit.cone(f'horn{k}', kit.mat('#1a1010'), 0.014, 0.0, 0.07, seg=6, at=(side * 0.04, 0.02, top + 0.11)).rotation_euler = (0.4, side * 0.6, 0)
    if f.HI:
        for k in range(6): kit.cone(f'ember{k}', kit.mat('#ff6a2a', glow=1.0), 0.012, 0.0, 0.04, seg=4, at=((k - 2.5) * 0.035, -0.09, 0.03))
make, far = f.detailed(draw)
RACED = True
