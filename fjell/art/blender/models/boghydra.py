# Bog Hydra (Lizardfolk): a squat green swamp beast on four short legs, three necks rising to snapping heads, a long tail.
import math
from . import _figure as f, _beast as b
def draw(kit):
    f.base(kit, r=0.28)
    sc = kit.mat('#3e7a5a'); sc2 = kit.mat('#2a5a40'); belly = kit.mat('#a8b870')
    b.legs(kit, 'l', (0, 0, 0.03), 0.1, 0.1, 0.16, 0.035, sc2, claws=True)
    b.body(kit, 'body', (0, 0.03, 0.18), (0.13, 0.18, 0.09), sc, seed=3)
    kit.blob('belly', belly, (0.1, 0.14, 0.05), at=(0, 0.02, 0.13), subdiv=1, jitter=0.02)
    b.tail(kit, 'tail', [(0, 0.19, 0.17), (0.03, 0.28, 0.12), (0.08, 0.34, 0.06), (0.13, 0.35, 0.04)], 0.045, sc)
    for k, a in enumerate((-0.55, 0, 0.55)):
        base_ = (math.sin(a) * 0.06, -0.1, 0.22)
        mid = (math.sin(a) * 0.12, -0.16 - 0.02 * (k == 1), 0.36 + 0.03 * (k == 1))
        top = (math.sin(a) * 0.15, -0.2, 0.46 + 0.05 * (k == 1))
        f.pole(kit, f'neck{k}a', base_, mid, 0.035, sc, 0.028)
        f.pole(kit, f'neck{k}b', mid, top, 0.028, sc, 0.024)
        b.head(kit, f'h{k}', top, (0.035, 0.045, 0.03), sc2, snout=(0.025, 0.035, 0.018), eyes='#f0c020', glow=0.8, seed=7 + k)
        if f.HI:
            for j in range(3): kit.cone(f'fin{k}{j}', kit.team(), 0.012, 0, 0.03, seg=3, at=(mid[0] * (0.4 + 0.3 * j), -0.1 - 0.05 * j, 0.25 + 0.1 * j))
    if f.HI:
        for j in range(5): kit.cone(f'spine{j}', kit.team(), 0.018, 0, 0.04, seg=3, at=(0, -0.08 + j * 0.06, 0.26 - abs(j - 2) * 0.01))
    else:
        kit.box('crest', kit.team(), (0.03, 0.24, 0.03), at=(0, 0.02, 0.27))
make, far = b.detailed(draw)
