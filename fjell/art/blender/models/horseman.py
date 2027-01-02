# Horseman: a rider in the realm's colour on a bay horse, a lance held up. The horse stands side-on to the map's camera
# (its head to the west), so its shape reads. Close up, a jointed horse with tack and a pennant on the lance.
import bpy, math
from . import _figure as f
def draw(kit):
    f.base(kit, r=0.26)
    before = set(bpy.data.objects)
    seat = f.horse(kit)
    s = 0.9; z0 = seat - 0.13
    top = f.person(kit, tag='r', at=(0, 0.01, z0), helm=f.STEEL, scale=s, hands=[(0.1, -0.02, seat + 0.05), (-0.03, -0.1, seat + 0.03)], armour=f.SKIN if f.RACE == 'orcs' else f.LEATHER, cloak='team' if f.HI else None)
    f.pole(kit, 'lance', (0.1, 0.02, seat), (0.12, -0.12, top + 0.28), 0.01, kit.mat(f.WOOD))
    if f.HI:
        kit.spiky('tip', kit.mat(f.STEEL, rough=0.3), 0.02, 0.0, 0.06, seg=2, at=(0.12, -0.12, top + 0.28), inner=0.35)
        import bmesh
        bm = bmesh.new()
        a = (0.118, -0.106, top + 0.24); b = (0.115, -0.08, top + 0.18)
        vs = [bm.verts.new(a), bm.verts.new(b), bm.verts.new((0.13, -0.0, top + 0.2))]
        bm.faces.new(vs)
        bm.faces.new([bm.verts.new(v.co + __import__('mathutils').Vector((0.002, 0, 0))) for v in reversed(vs)])
        kit.obj('pennant', bm, kit.team())
        for k, dx in enumerate((-0.06, 0.06)):   # the rider's legs astride
            f.pole(kit, f'rleg{k}', (dx * 0.8, 0.01, seat + 0.01), (dx * 1.6, -0.02, seat - 0.1), 0.026, kit.mat(f.LEATHER), 0.022)
            kit.cone(f'rboot{k}', kit.mat('#3a2a1c'), 0.024, 0.022, 0.06, seg=8, at=(dx * 1.6, -0.02, seat - 0.15))
    else:
        kit.cone('tip', kit.mat(f.STEEL), 0.018, 0.0, 0.05, seg=4, at=(0.12, -0.12, top + 0.28))
    kit.parent([o for o in bpy.data.objects if o not in before], rot=-math.pi / 2)
make, far = f.detailed(draw)
RACED = True
