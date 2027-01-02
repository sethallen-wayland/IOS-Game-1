# Warbear (Rimeborn): a great white bear in a barding of the realm's colour, a rider's saddle and a spiked brow plate.
from . import _figure as f, _beast as b
def draw(kit):
    f.base(kit, r=0.28)
    fur = kit.mat('#e8e6e0'); dark = kit.mat('#b8b4aa'); steel = kit.mat(f.STEEL, rough=0.35)
    b.legs(kit, 'l', (0, 0, 0.03), 0.09, 0.13, 0.24, 0.045, fur, foot=dark, claws=True)
    b.body(kit, 'body', (0, 0.01, 0.27), (0.13, 0.22, 0.12), fur, seed=4)
    kit.blob('hump', fur, (0.11, 0.1, 0.08), at=(0, -0.07, 0.35), subdiv=2 if f.HI else 1, jitter=0.03, seed=7)
    b.head(kit, 'h', (0, -0.24, 0.32), (0.075, 0.08, 0.07), fur, snout=(0.045, 0.05, 0.035), ears=0.03, seed=9)
    kit.blob('nose', kit.mat('#1a1614'), (0.018, 0.014, 0.014), at=(0, -0.365, 0.31), subdiv=1, jitter=0)
    kit.box('barding', kit.team('#d0d0d0'), (0.25, 0.26, 0.04), at=(0, 0.02, 0.37))
    if f.HI:
        kit.box('bardtrim', kit.team('#909090'), (0.26, 0.27, 0.012), at=(0, 0.02, 0.35))
        kit.box('brow', steel, (0.1, 0.03, 0.05), at=(0, -0.3, 0.37))
        for k in (-1, 0, 1): kit.cone(f'spike{k}', steel, 0.01, 0, 0.05, seg=4, at=(k * 0.03, -0.3, 0.39))
        kit.box('saddle', kit.mat(f.LEATHER), (0.09, 0.1, 0.03), at=(0, 0.03, 0.4))
    b.tail(kit, 'tail', [(0, 0.22, 0.28), (0, 0.26, 0.24)], 0.025, fur)
def _detail(kit):
    """Close up: fur tufts along the back and cheeks, claws' knuckles, teeth, barding studs and straps, a bedroll."""
    if not f.HI: return
    import math
    fur = kit.mat('#f4f2ec'); shade = kit.mat('#c8c4ba'); tooth = kit.mat('#f0ead8'); steel = kit.mat(f.STEEL, rough=0.35); leather = kit.mat(f.LEATHER)
    for k in range(8):
        y = -0.15 + k * 0.045
        kit.cone(f'tuft{k}', fur, 0.02, 0.0, 0.035, seg=4, at=(0, y, 0.4 - abs(k - 3) * 0.006)).rotation_euler = (0.5, 0, 0)
    for k, s in enumerate((-1, 1)):
        kit.cone(f'cheek{k}', fur, 0.018, 0.0, 0.03, seg=4, at=(s * 0.07, -0.25, 0.3)).rotation_euler = (0, s * 1.2, 0)
        for j in range(2): kit.cone(f'tooth{k}{j}', tooth, 0.005, 0.0, 0.016, seg=4, at=(s * (0.012 + j * 0.012), -0.36, 0.295)).rotation_euler = (math.pi, 0, 0)
        f.pole(kit, f'strap{k}', (s * 0.13, -0.08, 0.38), (s * 0.13, -0.08, 0.18), 0.008, leather)
        f.pole(kit, f'strapb{k}', (s * 0.13, 0.12, 0.38), (s * 0.13, 0.12, 0.2), 0.008, leather)
    for k in range(6):
        x = -0.1 + k * 0.04
        for y in (-0.11, 0.15): kit.blob(f'stud{k}{y}', steel, (0.008, 0.008, 0.006), at=(x, y, 0.41), subdiv=1, jitter=0)
    kit.cone('bedroll', kit.mat('#8a7a5a'), 0.025, 0.025, 0.14, seg=10, at=(-0.07, 0.13, 0.42)).rotation_euler = (0, math.pi / 2, 0)
    for k in range(3): kit.blob(f'shade{k}', shade, (0.05, 0.08, 0.03), at=(0, -0.02 + k * 0.08, 0.17), subdiv=1, jitter=0.1, seed=k)
_draw0 = draw
def draw(kit): _draw0(kit); _detail(kit)
make, far = b.detailed(draw)
