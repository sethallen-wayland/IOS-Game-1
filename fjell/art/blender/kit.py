# Shared tools for the Blender scripts that make Meridian's models: low-poly, flat-shaded, coloured by material
# (no textures), exported as glTF binaries that the game loads (Meridian.Fjell/Model.cs).
# A model is about as big as it stands on the map: a tile is 2 units across; y is up, and -z is north (glTF's axes:
# Blender's z up becomes y up on export).
import bpy, bmesh, math, random
from mathutils import Vector, Matrix

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for c in (bpy.data.meshes, bpy.data.materials, bpy.data.objects):
        for x in list(c): c.remove(x)

_mats = {}
REMAP = {}   # colours swapped as models are made (a race's skin, hair, metal and leather for the units)
def mat(hex_, rough=0.85, glow=0.0, name=None):
    """A flat colour (sRGB hex, as the art is written). `glow` makes it shine by its own light."""
    hex_ = REMAP.get(hex_.lower(), hex_)
    key = (hex_, rough, glow, name)
    if key in _mats: return _mats[key]
    h = hex_.lstrip('#')
    srgb = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    lin = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in srgb]
    m = bpy.data.materials.new(name or ('c' + h))
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*lin, 1)
    b.inputs['Roughness'].default_value = rough
    if glow > 0:
        b.inputs['Emission Color'].default_value = (*lin, 1)
        b.inputs['Emission Strength'].default_value = glow
    _mats[key] = m
    return m

def team(shade='#ffffff', rough=0.7):
    """The realm's colour: the game tints these parts for each realm (white is the colour itself, a grey a darker shade)."""
    return mat(shade, rough=rough, name='team' + shade.lstrip('#'))

def obj(name, bm, material):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = False
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    o.data.materials.append(material)
    return o

def cone(name, material, r0, r1, h, seg=6, at=(0, 0, 0), rot=0.0, jitter=0.0, seed=1):
    """A cone or a cut cone standing on `at` (Blender axes: z up)."""
    rnd = random.Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r0, radius2=r1, depth=h)
    bmesh.ops.translate(bm, verts=bm.verts, vec=Vector((0, 0, h / 2)))
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(rot, 3, 'Z'))
    if jitter:
        for v in bm.verts:
            if v.co.z > 0.001 and (v.co.x or v.co.y): v.co.x += rnd.uniform(-jitter, jitter); v.co.y += rnd.uniform(-jitter, jitter); v.co.z += rnd.uniform(-jitter, jitter) * 0.5
    o = obj(name, bm, material); o.location = at   # placed by the object, so a turn of it pivots on its foot
    return o

def blob(name, material, size, at=(0, 0, 0), subdiv=1, jitter=0.12, seed=1):
    """A lumpy ball: an icosphere pushed about a little, for crowns, rocks and bushes."""
    rnd = random.Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    for v in bm.verts:
        k = 1 + rnd.uniform(-jitter, jitter)
        v.co = Vector((v.co.x * size[0] * k, v.co.y * size[1] * k, v.co.z * size[2] * k))
    o = obj(name, bm, material); o.location = at
    return o

def box(name, material, size, at=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2] + size[2] / 2))
    o = obj(name, bm, material); o.location = at
    return o

def export(path):
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_apply=True,
                              export_yup=True, export_normals=True, export_materials='EXPORT', export_texcoords=False)

def gable(name, material, w, d, h, at=(0, 0, 0), rot=0.0, overhang=0.08):
    """A pitched roof: a prism with its ridge along x, standing on `at`."""
    bm = bmesh.new()
    x, y = w / 2 * (1 + overhang), d / 2 * (1 + overhang)
    vs = [bm.verts.new(p) for p in ((-x, -y, 0), (x, -y, 0), (x, y, 0), (-x, y, 0), (-x, 0, h), (x, 0, h))]
    for f in ((0, 1, 5, 4), (2, 3, 4, 5), (0, 4, 3), (1, 2, 5), (0, 3, 2, 1)):
        bm.faces.new([vs[i] for i in f])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = obj(name, bm, material); o.location = at; o.rotation_euler = (0, 0, rot)
    return o

def parent(children, at=(0, 0, 0), rot=0.0, scale=1.0):
    """Moves, turns and scales a group of parts together about `at` (their own origins taken as laid out about 0)."""
    import mathutils
    bpy.context.view_layer.update()
    m = mathutils.Matrix.Translation(at) @ mathutils.Matrix.Rotation(rot, 4, 'Z') @ mathutils.Matrix.Scale(scale, 4)
    for o in children: o.matrix_world = m @ o.matrix_world
    return children

def house(tag, at, rot=0.0, scale=1.0, wall='#efe2c4', roof='#c8643c', w=0.22, d=0.16, h=0.13, chimney=True):
    """A cottage: walls, a pitched roof, a door and a chimney."""
    parts = [box(tag + 'w', mat(wall), (w, d, h)),
             gable(tag + 'r', paint(roof), w, d, h * 0.75, at=(0, 0, h)),
             box(tag + 'd', mat('#5e3f2a'), (w * 0.22, 0.01, h * 0.6), at=(0, -d / 2 - 0.004, 0))]
    if chimney: parts.append(box(tag + 'c', mat('#a19d94'), (w * 0.14, w * 0.14, h * 0.9), at=(w * 0.28, d * 0.15, h * 0.6)))
    return parent(parts, at, rot, scale)

def banner(tag, at, pole_h=0.35, size=0.12, shade='#ffffff'):
    """A pole with a flag in the realm's colour."""
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in ((0, 0, 0), (size * 1.2, 0.01, -size * 0.35), (0, 0, -size * 0.7))]
    bm.faces.new(vs); bm.faces.new(list(reversed([bm.verts.new(v.co.copy()) for v in vs])))
    flag = obj(tag + 'f', bm, team(shade)); flag.location = (at[0], at[1], at[2] + pole_h)
    return [cone(tag + 'p', mat('#5e3f2a'), 0.012, 0.01, pole_h + 0.02, seg=4, at=at), flag]

def crenels(tag, material, r, z, n=8, size=0.05, square=None):
    """Battlements along the top of a round wall of radius r (or a square one of half-size `square`)."""
    out = []
    if square:
        for k in range(n):
            t = (k + 0.5) / n * 2 - 1
            for (x, y) in ((t * square, -square), (t * square, square), (-square, t * square), (square, t * square)):
                out.append(box(f'{tag}{k}{x:.2f}{y:.2f}', material, (size, size, size), at=(x, y, z)))
    else:
        for k in range(n):
            a = k / n * math.tau
            out.append(box(f'{tag}{k}', material, (size, size, size), at=(math.cos(a) * r, math.sin(a) * r, z)))
    return out

def rod(name, material, a, b, r, seg=5, r1=None):
    """A thin cylinder from point a to point b (posts, logs, rails)."""
    a, b = Vector(a), Vector(b)
    d = b - a; h = d.length
    o = cone(name, material, r, r if r1 is None else r1, h, seg=seg, at=tuple(a))
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
    return o

def spiky(name, material, r0, r1, h, seg=14, at=(0, 0, 0), rot=0.0, inner=0.72, droop=0.0, seed=1, jitter=0.0):
    """A cone whose rim is a star: every other rim point pulled in (by `inner`) and the points left hanging down by `droop`,
    so a tier of needles or a skirt of leaves reads as separate boughs against the sky. Open underneath, with a dark
    underside drawn by the caller where it shows."""
    rnd = random.Random(seed)
    bm = bmesh.new()
    rim = []
    for k in range(seg * 2):
        a = k / (seg * 2) * math.tau + rot
        tip = k % 2 == 0
        r = r0 * (1 if tip else inner) * (1 + rnd.uniform(-jitter, jitter))
        rim.append(bm.verts.new((math.cos(a) * r, math.sin(a) * r, -droop if tip else 0)))
    if r1 > 0:
        top = [bm.verts.new((math.cos(k / seg * math.tau + rot) * r1, math.sin(k / seg * math.tau + rot) * r1, h)) for k in range(seg)]
        for k in range(seg):
            a, b, c = rim[2 * k], rim[2 * k + 1], rim[(2 * k + 2) % (2 * seg)]
            t0, t1 = top[k], top[(k + 1) % seg]
            bm.faces.new((a, b, t0)); bm.faces.new((b, c, t1, t0))
        bm.faces.new(top)
    else:
        apex = bm.verts.new((0, 0, h))
        for k in range(seg * 2): bm.faces.new((rim[k], rim[(k + 1) % (2 * seg)], apex))
    under = bm.verts.new((0, 0, h * 0.12))
    for k in range(seg * 2): bm.faces.new((rim[(k + 1) % (2 * seg)], rim[k], under))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = obj(name, bm, material); o.location = at
    return o

def bevel(o, width=0.01, segments=1):
    """Chamfers an object's edges (applied on export), so boxes catch a highlight along each edge instead of ending hard."""
    m = o.modifiers.new('bevel', 'BEVEL'); m.width = width; m.segments = segments; m.limit_method = 'ANGLE'
    return o

def bbox(name, material, size, at=(0, 0, 0), width=None):
    """A box with chamfered edges."""
    return bevel(box(name, material, size, at), width if width is not None else min(size) * 0.12)

def leaves(name, material, size, at=(0, 0, 0), seed=1, subdiv=2, jitter=0.18, lumps=5):
    """A crown of leaves: an icosphere pushed out in a few broad lumps and roughened, so it reads as clumps of foliage."""
    rnd = random.Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    bumps = [Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-0.3, 1))).normalized() for _ in range(lumps)]
    for v in bm.verts:
        n = v.co.normalized()
        k = 1 + sum(max(0.0, n.dot(b)) ** 6 for b in bumps) * 0.28 + rnd.uniform(-jitter, jitter) * 0.5
        if n.z < -0.2: k *= 0.85 + 0.15 * (1 + n.z)   # flatter underneath, as a crown hangs
        v.co = Vector((n.x * size[0] * k, n.y * size[1] * k, n.z * size[2] * k))
    o = obj(name, bm, material); o.location = at
    return o

def shade(hex_, f):
    """The colour made lighter (f > 0) or darker (f < 0)."""
    h = hex_.lstrip('#'); c = [int(h[i:i + 2], 16) for i in (0, 2, 4)]
    c = [round(x + (255 - x) * f) if f > 0 else round(x * (1 + f)) for x in c]
    return '#' + ''.join(f'{max(0, min(255, x)):02x}' for x in c)

def paint(spec, f=0.0, rough=0.85):
    """A material from a colour, or the realm's colour for 'team'; f lightens (> 0) or darkens (< 0) it."""
    if spec == 'team': return team(shade('#d8d8d8', f) if f else '#d8d8d8')
    return mat(shade(spec, f) if f else spec, rough=rough)
