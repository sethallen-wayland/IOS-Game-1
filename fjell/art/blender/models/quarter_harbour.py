# Harbour quarter (on the water): a wooden quay on piles, a warehouse roofed in the realm's colour, a crane, a moored boat,
# and crates waiting to be loaded.
import math, random
from . import _works as w
from . import _quarter as q
from . import _city
def draw(kit):
    Z = 0.13   # the quay's deck stands this far above the water (the model sits at the water's level)
    q.box(kit, 'deck', kit.mat(w.LWOOD), (1.2, 0.7, 0.03), at=(0, 0.2, Z - 0.03))
    q.box(kit, 'pier', kit.mat(w.LWOOD), (0.24, 0.6, 0.03), at=(0.3, -0.45, Z - 0.03))
    for k in range(12):
        x = -0.55 + (k % 6) * 0.22; y = -0.1 if k < 6 else 0.5
        kit.rod(f'pile{k}', kit.mat(w.DWOOD), (x, y, -0.1), (x, y, Z), 0.022, seg=6)
    for k in range(4): kit.rod(f'ppile{k}', kit.mat(w.DWOOD), (0.2 + (k % 2) * 0.2, -0.25 - (k // 2) * 0.35, -0.1), (0.2 + (k % 2) * 0.2, -0.25 - (k // 2) * 0.35, Z), 0.02, seg=6)
    parts = q.hall(kit, 'store', (-0.25, 0.32), 0.0, 0.5, 0.28, 0.22, wall='#c8a878')
    for o in parts: o.location.z += Z
    kit.rod('crane', kit.mat(w.WOOD), (0.45, 0.0, Z), (0.45, 0.0, Z + 0.5), 0.02, seg=6)
    kit.rod('jib', kit.mat(w.WOOD), (0.45, 0.0, Z + 0.48), (0.45, -0.3, Z + 0.42), 0.014, seg=5)
    kit.rod('rope', kit.mat(w.CREAM), (0.45, -0.3, Z + 0.42), (0.45, -0.3, Z + 0.15), 0.004, seg=3)
    w.crate(kit, 'load', (0.45, -0.3), 0.08); [setattr(o, 'location', (o.location.x, o.location.y, o.location.z + Z + 0.07)) for o in kit_objs(kit, 'load')]
    w.boat(kit, 'boat', (-0.35, -0.45), 0.0, 1.2)
    for k, (x, y, s) in enumerate(((0.05, 0.0, 0.09), (0.14, 0.02, 0.08), (0.08, 0.08, 0.07))):
        w.crate(kit, f'c{k}', (x, y), s)
        for o in kit_objs(kit, f'c{k}'): o.location.z += Z
    if w.HI:
        for k in range(14):   # planks across the deck, bollards with ropes, lanterns, barrels, a net drying
            kit.box(f'plank{k}', kit.mat(w.kit_shade(w.LWOOD, -0.12 if k % 2 else 0.0)), (1.2, 0.005, 0.002), at=(0, -0.14 + k * 0.05, Z))
        for k, (x, y) in enumerate(((-0.55, -0.14), (0.0, -0.14), (0.38, -0.7))):
            kit.cone(f'bollard{k}', kit.mat('#4a4a4e'), 0.018, 0.015, 0.04, seg=10, at=(x, y, Z))
        kit.rod('mooring', kit.mat(w.CREAM), (-0.55, -0.14, Z + 0.03), (-0.45, -0.4, 0.03), 0.003, seg=3)
        kit.rod('mooring2', kit.mat(w.CREAM), (0.0, -0.14, Z + 0.03), (-0.2, -0.42, 0.03), 0.003, seg=3)
        for k, x in enumerate((-0.05, 0.55)):
            kit.rod(f'lp{k}', kit.mat(w.DWOOD), (x, 0.55 if k == 0 else -0.7, Z), (x, 0.55 if k == 0 else -0.7, Z + 0.22), 0.006, seg=4)
            kit.blob(f'lamp{k}', kit.mat('#ffd36b', glow=0.5), (0.014, 0.014, 0.02), at=(x, 0.55 if k == 0 else -0.7, Z + 0.23))
        for k in range(3): _city.barrel(kit, f'brl{k}', (0.3 + k * 0.045, 0.32, Z))
        kit.box('net', kit.mat('#8a7a5a'), (0.16, 0.003, 0.1), at=(0.25, 0.4, Z + 0.06))
        for k in range(3): kit.rod(f'netpole{k}', kit.mat(w.DWOOD), (0.17 + k * 0.08, 0.4, Z), (0.17 + k * 0.08, 0.4, Z + 0.17), 0.004, seg=3)
        kit.rod('cranebrace', kit.mat(w.WOOD), (0.45, 0.08, Z), (0.45, 0.0, Z + 0.3), 0.01, seg=5)

def kit_objs(kit, prefix):
    import bpy
    return [o for o in bpy.data.objects if o.name.startswith(prefix) and not o.get('_moved')]
make, far = w.detailed(draw, clutter=None, mark=None)
RACED = True
