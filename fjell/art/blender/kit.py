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
def mat(hex_, rough=0.85, glow=0.0, name=None):
    """A flat colour (sRGB hex, as the art is written). `glow` makes it shine by its own light."""
    key = (hex_, rough, glow)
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
    bmesh.ops.translate(bm, verts=bm.verts, vec=Vector(at))
    return obj(name, bm, material)

def blob(name, material, size, at=(0, 0, 0), subdiv=1, jitter=0.12, seed=1):
    """A lumpy ball: an icosphere pushed about a little, for crowns, rocks and bushes."""
    rnd = random.Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    for v in bm.verts:
        k = 1 + rnd.uniform(-jitter, jitter)
        v.co = Vector((v.co.x * size[0] * k, v.co.y * size[1] * k, v.co.z * size[2] * k))
    bmesh.ops.translate(bm, verts=bm.verts, vec=Vector(at))
    return obj(name, bm, material)

def box(name, material, size, at=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2] + size[2] / 2))
    bmesh.ops.translate(bm, verts=bm.verts, vec=Vector(at))
    return obj(name, bm, material)

def export(path):
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_apply=True,
                              export_yup=True, export_normals=True, export_materials='EXPORT', export_texcoords=False)
