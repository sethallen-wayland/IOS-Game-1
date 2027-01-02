# Cataphract: heavy cavalry, rider and mount both in scale armour of the race's metal, a long kontos lance levelled and a
# mace at the belt; a plume in the realm's colour.
from . import _figure as f, _arms as a
def draw(kit):
    def rider(seat):
        z0 = seat - 0.13
        top = f.person(kit, tag='r', at=(0, 0.01, z0), scale=0.9, armour=f.DSTEEL, legs=f.DSTEEL, helm=f.STEEL, pauldrons=f.STEEL, hands=[(0.08, -0.08, seat + 0.1), (-0.04, 0.05, seat + 0.08)])
        f.pole(kit, 'kontos', (0.08, 0.25, seat + 0.06), (0.08, -0.45, seat + 0.14), 0.01, kit.mat(f.WOOD))
        kit.cone('tip', kit.mat(f.STEEL), 0.014, 0.0, 0.06, seg=4, at=(0.08, -0.45, seat + 0.14)).rotation_euler = (1.45, 0, 0)
        a.plume(kit, 'p', (0, 0.0, top + 0.12))
        a.legs_astride(kit, seat, f.DSTEEL)
    a.mounted(kit, rider, barding='scale')
make, far = f.detailed(draw)
RACED = True
