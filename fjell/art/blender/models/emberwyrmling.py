# Ember Wyrmling (Drakkull): a young red dragon crouched on its hind legs, wings half spread, fire glowing in its jaws.
from . import _figure as f, _beast as b
def draw(kit):
    f.base(kit, r=0.27)
    sc = kit.mat('#b83a22'); sc2 = kit.mat('#7a2416'); belly = kit.mat('#e8a040'); mem = kit.mat('#d8603a'); fire = kit.mat('#ffb040', glow=4.0)
    b.legs(kit, 'l', (0, 0.02, 0.03), 0.07, 0.08, 0.15, 0.03, sc2, claws=True)
    b.body(kit, 'body', (0, 0.03, 0.2), (0.09, 0.14, 0.09), sc, seed=3)
    kit.blob('belly', belly, (0.06, 0.1, 0.05), at=(0, -0.01, 0.16), subdiv=1, jitter=0.02)
    f.pole(kit, 'neck', (0, -0.08, 0.24), (0, -0.15, 0.36), 0.035, sc, 0.026)
    b.head(kit, 'h', (0, -0.17, 0.39), (0.04, 0.05, 0.035), sc, snout=(0.025, 0.04, 0.02), eyes='#ffe060', glow=1.5, horns='#e8dcc0', seed=6)
    kit.blob('flame', fire, (0.02, 0.03, 0.015), at=(0, -0.26, 0.37), subdiv=1, jitter=0.2)
    for k, s in enumerate((-1, 1)): b.wing(kit, f'w{k}', (s * 0.05, 0.0, 0.27), 0.24, mem, s, lift=0.45, bone=sc2)
    b.tail(kit, 'tail', [(0, 0.16, 0.19), (0.04, 0.26, 0.12), (0.1, 0.32, 0.06), (0.16, 0.33, 0.045)], 0.035, sc)
    if f.HI:
        for j in range(5): kit.cone(f'spine{j}', belly, 0.012, 0, 0.03, seg=3, at=(0, -0.12 + j * 0.06, 0.3 - j * 0.015))
        kit.blob('flame2', kit.mat('#ff6020', glow=3.0), (0.03, 0.05, 0.02), at=(0, -0.3, 0.36), subdiv=2, jitter=0.25, seed=4)
        kit.box('collar', kit.team(), (0.08, 0.03, 0.02), at=(0, -0.11, 0.3))
    else:
        kit.box('collar', kit.team(), (0.08, 0.04, 0.03), at=(0, -0.11, 0.3))
make, far = b.detailed(draw)
