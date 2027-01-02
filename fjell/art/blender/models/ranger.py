# Ranger: a long hooded cloak in the race's green, a crossbow slung on the back and a long knife drawn; close up, a fur
# mantle, a quiver of bolts, a horn and a spyglass.
from . import _figure as f, _arms as a
def draw(kit):
    f.base(kit)
    T = 0.34
    top = f.person(kit, armour=f.LEATHER, tabard=False, hood='#4f6b3a', cloak='team', legs='#5a4530', hands=[(0.12, -0.06, T - 0.15), (-0.11, -0.04, T - 0.16)])
    f.pole(kit, 'knife', (0.12, -0.06, T - 0.15), (0.16, -0.12, T - 0.05), 0.009, kit.mat('#d0d6e0', rough=0.25), 0.002)
    f.pole(kit, 'knife2', (-0.11, -0.04, T - 0.16), (-0.13, -0.1, T - 0.08), 0.007, kit.mat('#d0d6e0', rough=0.25), 0.002)
    a.crossbow(kit, 'x', (0.0, 0.1, top - 0.1))
    if f.HI:
        kit.cone('fur', kit.mat('#8a7050', rough=0.95), 0.1, 0.06, 0.04, seg=12, at=(0, 0, top - 0.02))
        kit.cone('quiver', kit.mat(f.LEATHER), 0.025, 0.025, 0.1, seg=8, at=(0.09, 0.02, 0.12))
        f.pole(kit, 'glass', (-0.085, -0.04, 0.17), (-0.085, -0.04, 0.24), 0.01, kit.mat('#c9a35a', rough=0.3))
make, far = f.detailed(draw)
RACED = True
