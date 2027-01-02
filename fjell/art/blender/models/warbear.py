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
make, far = b.detailed(draw)
