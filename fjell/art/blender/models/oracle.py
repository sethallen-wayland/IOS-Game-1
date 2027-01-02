# Oracle (Sight): the race's robe under a deep blue stole and veil, a silver circlet with a third eye, four glowing eyes of light
# circling it and a mirror held up.
from . import _figure as f, _arms as a, _caster as c
def draw(kit):
    T = 0.33
    top, T = c.caster(kit, '#2f4f8f', '#d8e4f0', '#b8e0ff', head='hood', scale=1.04, hands=[(0.11, -0.06, T - 0.02), (-0.1, -0.05, T - 0.16)])
    kit.cone('mirror', kit.mat('#e6eef4', rough=0.05, glow=0.4), 0.04, 0.04, 0.006, seg=14 if f.HI else 8, at=(0.11, -0.07, T + 0.02)).rotation_euler = (1.3, 0, 0)
    kit.cone('circlet', kit.mat('#d8e4f0', rough=0.2), 0.058, 0.058, 0.01, seg=14 if f.HI else 6, at=(0, 0, top + 0.09))
    kit.blob('eye3', kit.mat('#b8e0ff', glow=1.5), (0.01, 0.006, 0.01), at=(0, -0.06, top + 0.095), subdiv=1, jitter=0)
    a.float_ring(kit, 'eyes', (0, 0, top - 0.02), 0.16, '#b8e0ff', n=4)
    if f.HI:
        kit.cone('veil', kit.mat('#9ac0e0'), 0.12, 0.13, 0.1, seg=14, at=(0, 0, 0.03))
make, far = f.detailed(draw)
RACED = True
