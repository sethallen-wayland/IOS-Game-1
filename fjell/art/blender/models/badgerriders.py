# Badger Riders (Halflings): a small rider with a short spear on a broad striped badger.
from . import _figure as f, _beast as b
def draw(kit):
    f.look('halflings')   # only this race trains it, so it is always in their look
    f.base(kit, r=0.25)
    fur = kit.mat('#4a4440'); white = kit.mat('#ece8e0'); black = kit.mat('#1e1c1a')
    b.legs(kit, 'l', (0, 0, 0.03), 0.08, 0.1, 0.12, 0.028, black, claws=True)
    b.body(kit, 'body', (0, 0.02, 0.15), (0.11, 0.19, 0.08), fur, seed=2)
    b.head(kit, 'h', (0, -0.18, 0.15), (0.05, 0.06, 0.045), white, snout=(0.025, 0.04, 0.022), ears=0.015, seed=4)
    for k, s in enumerate((-1, 1)):
        kit.box(f'stripe{k}', black, (0.016, 0.1, 0.03), at=(s * 0.025, -0.19, 0.18))
    kit.blob('nose', black, (0.012, 0.01, 0.01), at=(0, -0.265, 0.14), subdiv=1, jitter=0)
    b.tail(kit, 'tail', [(0, 0.2, 0.16), (0, 0.24, 0.14)], 0.02, fur)
    kit.box('saddle', kit.team('#d0d0d0'), (0.13, 0.11, 0.025), at=(0, 0.02, 0.225))
    seat = 0.235; s = 0.7
    top = f.person(kit, tag='r', at=(0, 0.02, seat - 0.11 * s), scale=s, armour=f.LEATHER, hair='#8a5a34', hands=[(0.07, -0.04, seat + 0.05), (-0.04, -0.06, seat + 0.03)])
    f.pole(kit, 'spear', (0.07, 0.05, seat), (0.09, -0.15, top + 0.16), 0.007, kit.mat(f.WOOD))
    kit.cone('tip', kit.mat(f.STEEL, rough=0.3), 0.012, 0, 0.04, seg=4, at=(0.09, -0.15, top + 0.16)).rotation_euler = (-0.7, 0, 0)
make, far = b.detailed(draw)
