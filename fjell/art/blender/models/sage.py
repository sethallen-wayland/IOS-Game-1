# Sage (hero): the race's robe with a grey scholar's stole with a mantle in the realm's colour, a great open book held in both hands, spectacles,
# scrolls in a case on the back and a little lamp-light floating beside.
from . import _figure as f, _arms as a, _caster as c
def draw(kit):
    T = 0.33
    top, T = c.caster(kit, '#8a8a90', '#d8c890', '#ffe9a0', beard='#d8d4cc', hands=[(0.05, -0.1, T - 0.12), (-0.05, -0.1, T - 0.12)])
    for k, side in enumerate((-1, 1)):
        b = kit.box(f'page{k}', kit.mat('#f0e8d0'), (0.07, 0.05, 0.006), at=(side * 0.035, -0.12, T - 0.1)); b.rotation_euler = (0.3, side * -0.2, 0)
    kit.box('cover', kit.mat('#5a2a2a'), (0.15, 0.056, 0.004), at=(0, -0.118, T - 0.106)).rotation_euler = (0.3, 0, 0)
    kit.cone('case', kit.mat(f.LEATHER), 0.03, 0.03, 0.18, seg=10 if f.HI else 6, at=(0.04, 0.08, top - 0.22)).rotation_euler = (0.2, 0.3, 0)
    kit.blob('light', kit.mat('#ffe9a0', glow=1.5), (0.02, 0.02, 0.02), at=(-0.14, -0.04, top + 0.06), subdiv=1, jitter=0)
    if f.HI:
        for k, side in enumerate((-1, 1)): kit.cone(f'lens{k}', kit.mat('#d8e4f0', rough=0.1), 0.012, 0.012, 0.003, seg=10, at=(side * 0.02, -0.056, top + 0.085)).rotation_euler = (1.5708, 0, 0)
        for k in range(3): f.pole(kit, f'scroll{k}', (0.04 + k * 0.012, 0.11, top - 0.04), (0.06 + k * 0.012, 0.12, top + 0.02), 0.008, kit.mat('#e8dcb8'))
make, far = f.detailed(draw)
RACED = True
