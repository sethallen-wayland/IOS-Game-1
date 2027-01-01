# Horseman: a rider in the realm's colour on a bay horse, a lance held up. The horse stands side-on to the map's camera
# (its head to the west), so its shape reads.
import bpy, math
from . import _figure as f
def make(kit):
    f.base(kit, r=0.26)
    before = set(bpy.data.objects)
    seat = f.horse(kit)
    top = f.person(kit, tag='r', at=(0, 0.01, seat - 0.13), helm=f.STEEL, scale=0.9)
    f.pole(kit, 'lance', (0.1, 0.02, seat), (0.12, -0.12, top + 0.28), 0.01, kit.mat(f.WOOD))
    kit.cone('tip', kit.mat(f.STEEL), 0.018, 0.0, 0.05, seg=4, at=(0.12, -0.12, top + 0.28))
    kit.parent([o for o in bpy.data.objects if o not in before], rot=-math.pi / 2)
