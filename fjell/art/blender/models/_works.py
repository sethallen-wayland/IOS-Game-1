# Pieces shared by the tile improvements (farm, mine, lumber camp, pasture, camp, quarry, plantation, fishing boats,
# crystal well). Each improvement fills its whole tile, about 2 across (corners 1.15 from the middle), leaving the middle
# clear for the units that stand there. Blender axes: z up, +y is the map's north.
import math, random

WOOD = '#8a6a3f'; DWOOD = '#5e4127'; LWOOD = '#c9a16a'; STONE = '#b9b4a8'; DSTONE = '#8f8a80'; WALL = '#efe2c4'
ROCK = '#868790'; DROCK = '#6c6b74'; GOLD = '#e8b94a'; CREAM = '#f1ead8'; DARK = '#2a2420'

def field(kit, tag, at, rot, w, d, soil, crop, rows, ridge):
    """A ploughed field: soil with raised rows of a crop."""
    x, y = at
    parts = [kit.box(tag + 's', kit.mat(soil), (w, d, 0.02))]
    for r in range(rows):
        t = (r + 0.5) / rows - 0.5
        parts.append(kit.box(f'{tag}r{r}', kit.mat(crop), (w * 0.94, d / rows * 0.55, 0.02 + ridge), at=(0, t * d, 0)))
    kit.parent(parts, (x, y, 0), math.radians(rot))

def fence(kit, tag, a, b, posts=3):
    """Posts and two rails between a and b."""
    ax, ay = a; bx, by = b
    for k in range(posts + 1):
        t = k / posts
        kit.rod(f'{tag}p{k}', kit.mat(DWOOD), (ax + (bx - ax) * t, ay + (by - ay) * t, 0), (ax + (bx - ax) * t, ay + (by - ay) * t, 0.12), 0.012, seg=4)
    for h in (0.05, 0.1):
        kit.rod(f'{tag}r{h}', kit.mat(WOOD), (ax, ay, h), (bx, by, h), 0.008, seg=4)

def hut(kit, tag, at, rot, w=0.3, d=0.22, h=0.16, wall=WALL, roof='#c9a35a', chimney=True):
    kit.house(tag, (at[0], at[1], 0), math.radians(rot), 1.0, wall=wall, roof=roof, w=w, d=d, h=h, chimney=chimney)

def log(kit, tag, a, b, r=0.045, col=WOOD):
    kit.rod(tag, kit.mat(col), a, b, r, seg=6)
    # pale cut ends
    kit.rod(tag + 'e', kit.mat(LWOOD), b, tuple(b[i] + (b[i] - a[i]) * 0.02 for i in range(3)), r * 0.96, seg=6)

def sheep(kit, tag, at, yaw, wool=CREAM):
    x, y = at; c, s = math.cos(yaw), math.sin(yaw)
    kit.blob(tag + 'b', kit.mat(wool), (0.1, 0.065, 0.065), at=(x, y, 0.1), subdiv=1, jitter=0.15, seed=len(tag))
    kit.blob(tag + 'h', kit.mat(DARK), (0.035, 0.03, 0.035), at=(x + c * 0.1, y + s * 0.1, 0.13), subdiv=1, jitter=0.05)
    for k, (dx, dy) in enumerate(((0.05, 0.03), (0.05, -0.03), (-0.05, 0.03), (-0.05, -0.03))):
        px, py = x + c * dx - s * dy, y + s * dx + c * dy
        kit.rod(f'{tag}l{k}', kit.mat(DARK), (px, py, 0), (px, py, 0.07), 0.01, seg=4)

def boat(kit, tag, at, yaw, scale=1.0):
    """A small fishing boat with a sail in the realm's colour."""
    parts = [kit.cone(tag + 'h', kit.mat(WOOD), 0.12, 0.16, 0.07, seg=6)]
    parts[0].scale = (1.9, 0.75, 1)
    parts.append(kit.cone(tag + 'i', kit.mat(LWOOD), 0.1, 0.13, 0.072, seg=6)); parts[-1].scale = (1.7, 0.6, 1)
    parts.append(kit.rod(tag + 'm', kit.mat(DWOOD), (0, 0, 0.05), (0, 0, 0.42), 0.01, seg=4))
    import bmesh
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in ((0.01, 0, 0.42), (0.01, 0, 0.1), (0.2, 0, 0.1))]
    bm.faces.new(vs); bm.faces.new(list(reversed([bm.verts.new(v.co.copy()) for v in vs])))
    parts.append(kit.obj(tag + 's', bm, kit.team()))
    kit.parent(parts, (at[0], at[1], 0), yaw, scale)

def crate(kit, tag, at, size=0.1, top=None):
    kit.box(tag, kit.mat(LWOOD), (size, size, size), at=(at[0], at[1], 0))
    if top: kit.blob(tag + 't', kit.mat(top), (size * 0.4, size * 0.4, size * 0.25), at=(at[0], at[1], size), subdiv=1, jitter=0.2)
