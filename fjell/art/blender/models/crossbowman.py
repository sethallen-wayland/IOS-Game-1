# Crossbowman: a crossbow levelled at the chest, a kettle hat, a padded jack, a bolt case at the hip and a big pavise
# shield in the realm's colour standing behind.
from . import _figure as f, _arms as a
def draw(kit):
    f.base(kit)
    T = 0.34
    top = f.person(kit, armour='#8a7a5a', helm=f.STEEL, hands=[(0.04, -0.12, T - 0.1), (-0.02, -0.2, T - 0.08)])
    a.crossbow(kit, 'x', (0.01, -0.15, T - 0.08))
    kit.cone('brim', kit.mat(f.STEEL, rough=0.35), 0.085, 0.08, 0.01, seg=14 if f.HI else 8, at=(0, 0, top + 0.08))
    p = kit.box('pavise', kit.team('#e0e0e0'), (0.2, 0.02, 0.3), at=(0, 0.14, 0.18)); p.rotation_euler = (-0.15, 0, 0)
    if f.HI:
        kit.box('pavband', kit.team('#ffffff'), (0.05, 0.022, 0.3), at=(0, 0.138, 0.18)).rotation_euler = (-0.15, 0, 0)
        kit.box('boltcase', kit.mat(f.LEATHER), (0.04, 0.03, 0.09), at=(-0.1, -0.02, 0.14))
        for k in range(4): f.pole(kit, f'boltf{k}', (-0.11 + k * 0.007, -0.02, 0.18), (-0.11 + k * 0.007, -0.02, 0.205), 0.003, kit.mat('#e8e0d0'))
make, far = f.detailed(draw)
RACED = True
