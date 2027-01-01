# Settler: a villager leading a laden handcart; close up, spoked wheels, sacks, a pot, a chicken crate and cart handles.
from . import _figure as f
import math
def wheel(kit, tag, at):
    x, y, z = at
    if not f.HI:
        w = kit.cone(tag, kit.mat('#5e3f2a'), 0.06, 0.06, 0.02, seg=10, at=(x - 0.01, y, z)); w.rotation_euler = (0, 1.5708, 0); return
    dark = kit.mat('#5e3f2a')
    w = kit.cone(tag + 'rim', dark, 0.062, 0.062, 0.016, seg=16, at=(x - 0.008, y, z)); w.rotation_euler = (0, 1.5708, 0)
    h = kit.cone(tag + 'hub', kit.mat('#4a3020'), 0.016, 0.012, 0.03, seg=8, at=(x - 0.015, y, z)); h.rotation_euler = (0, 1.5708, 0)
    for k in range(6):
        a = k / 6 * math.tau
        f.pole(kit, f'{tag}sp{k}', (x, y, z), (x, y + math.cos(a) * 0.056, z + math.sin(a) * 0.056), 0.004, kit.mat('#8a6240'))
def draw(kit):
    f.base(kit, r=0.24)
    T = 0.03 + 0.31 * 0.95
    f.person(kit, at=(-0.08, -0.04, 0.03), tunic=f.CLOTH, hood='#8a6a48', scale=0.95, hands=[(0.0, 0.0, 0.2), (-0.17, -0.06, T - 0.15)])
    wood = kit.mat('#8a6240')
    (kit.bbox if f.HI else kit.box)('cart', wood, (0.16, 0.2, 0.06), at=(0.1, 0.05, 0.1))
    for k, dx in enumerate((-0.09, 0.09)):
        wheel(kit, f'wheel{k}', (0.1 + dx, 0.05, 0.09))
    if not f.HI:
        kit.blob('load', kit.mat('#d9c89a'), (0.08, 0.09, 0.06), at=(0.1, 0.05, 0.19), seed=3)
        kit.blob('load2', kit.team('#d0d0d0'), (0.05, 0.06, 0.04), at=(0.12, 0.1, 0.25), seed=4)
        return
    for k, dx in enumerate((-0.07, 0.07)):   # side boards and the handles the villager pulls by
        kit.box(f'side{k}', kit.mat('#7a5232'), (0.008, 0.2, 0.04), at=(0.1 + dx, 0.05, 0.16))
    f.pole(kit, 'handle0', (0.04, -0.05, 0.15), (0.0, -0.13, 0.2), 0.007, wood)
    f.pole(kit, 'handle1', (0.16, -0.05, 0.15), (0.03, -0.13, 0.2), 0.007, wood)
    sack = kit.mat('#d9c89a')
    for k, (dx, dy, s) in enumerate(((-0.03, 0.08, 1.0), (0.03, 0.1, 0.9), (0.0, 0.01, 0.85))):
        kit.blob(f'sack{k}', sack, (0.035 * s, 0.04 * s, 0.045 * s), at=(0.1 + dx, 0.05 + dy - 0.05, 0.21), subdiv=2, jitter=0.06, seed=3 + k)
        kit.cone(f'tie{k}', kit.mat('#8a6a48'), 0.012, 0.01, 0.012, seg=6, at=(0.1 + dx, 0.05 + dy - 0.05, 0.25 * s + 0.02))
    kit.blob('bundle', kit.team('#d0d0d0'), (0.05, 0.035, 0.03), at=(0.11, 0.12, 0.25), subdiv=2, jitter=0.05, seed=4)
    kit.cone('pot', kit.mat('#b0603a'), 0.025, 0.03, 0.04, seg=10, at=(0.05, 0.11, 0.16))
    kit.bbox('crate', kit.mat('#a07a4a'), (0.05, 0.05, 0.04), at=(0.145, 0.0, 0.16))
make, far = f.detailed(draw)
RACED = True
