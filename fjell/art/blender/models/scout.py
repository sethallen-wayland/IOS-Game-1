# Scout: light and quick, a cloak and a walking staff; close up, a bedroll on the pack, a horn at the hip and a waterskin.
from . import _figure as f
def draw(kit):
    f.base(kit)
    T = 0.34
    top = f.person(kit, armour={'elves': '#4a7a4a', 'darkelves': '#2a2433'}.get(f.RACE, '#7a6a52'), tabard=False, cloak='team', hood='#6b5a3a', legs='#5a4530', hands=[(0.12, -0.03, T - 0.1), (-0.11, 0.0, T - 0.2)])
    f.pole(kit, 'staff', (0.12, -0.03, 0.04), (0.12, -0.03, top + 0.15), 0.011, kit.mat(f.WOOD))
    kit.cone('pack', kit.mat('#8a6a48'), 0.05, 0.045, 0.12, seg=6 if not f.HI else 10, at=(0, 0.08, top - 0.15))
    if f.HI:
        roll = f.pole(kit, 'bedroll', (-0.06, 0.09, top - 0.02), (0.06, 0.09, top - 0.02), 0.022, kit.mat('#a0503a'))
        kit.blob('skin', kit.mat('#7a5a38'), (0.025, 0.02, 0.035), at=(-0.09, -0.02, 0.17), subdiv=1, jitter=0.05)
        f.pole(kit, 'horn', (0.085, -0.03, 0.2), (0.1, -0.06, 0.15), 0.013, kit.mat('#e8dcc0'), 0.005)
        kit.blob('knot', kit.mat('#5e3f2a'), (0.016, 0.016, 0.02), at=(0.12, -0.03, top + 0.15), subdiv=1)
make, far = f.detailed(draw)
RACED = True
