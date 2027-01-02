# Seer (Sight): the race's robe with a pale blue stole, a blindfold across the eyes, a crystal ball held before it and a tall
# staff hung with little mirrors.
from . import _figure as f, _arms as a, _caster as c
def draw(kit):
    T = 0.33
    top, T = c.caster(kit, '#9ac0e0', '#d8e4f0', '#b8e0ff', hands=[(0.12, -0.035, T - 0.08), (-0.02, -0.11, T - 0.14)])
    f.pole(kit, 'staff', (0.12, -0.035, 0.04), (0.12, -0.035, top + 0.2), 0.009, kit.mat('#d8d4cc'))
    kit.blob('ball', kit.mat('#b8e0ff', glow=0.9, rough=0.1), (0.035, 0.035, 0.035), at=(-0.02, -0.12, T - 0.1), subdiv=2 if f.HI else 1)
    kit.cone('blind', kit.mat('#2a3a5a'), 0.056, 0.056, 0.018, seg=12 if f.HI else 6, at=(0, 0, top + 0.072))
    if f.HI:
        for k in range(4):
            kit.cone(f'mirror{k}', kit.mat('#e6eef4', rough=0.1, glow=0.3), 0.012, 0.012, 0.003, seg=8, at=(0.12 + (k % 2 * 2 - 1) * 0.02, -0.04, top + 0.12 + k * 0.02)).rotation_euler = (1.5708, 0, 0)
        kit.cone('stand', kit.mat('#c9a35a'), 0.02, 0.015, 0.015, seg=8, at=(-0.02, -0.12, T - 0.145))
make, far = f.detailed(draw)
RACED = True
