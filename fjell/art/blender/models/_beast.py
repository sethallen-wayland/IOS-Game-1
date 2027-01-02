# Shared parts for the great creatures and fliers: a four-legged body, a wing, a head with a snout, a tail of rods.
# Blender axes as for the figures: z up, -y toward the viewer (the front). Close up (f.HI) the parts get more segments.
import math, bmesh
from . import _figure as f

def seg(n): return n * 2 if f.HI else n

def body(kit, tag, at, size, m, seed=1):
    """A body blob with a chest and rump close up."""
    x, y, z = at; sx, sy, sz = size
    kit.blob(tag, m, size, at=at, subdiv=2 if f.HI else 1, jitter=0.03, seed=seed)
    if f.HI:
        kit.blob(tag + 'chest', m, (sx * 0.9, sy * 0.45, sz * 0.95), at=(x, y - sy * 0.6, z + sz * 0.05), subdiv=2, jitter=0.02, seed=seed + 1)
        kit.blob(tag + 'rump', m, (sx * 0.92, sy * 0.45, sz * 0.9), at=(x, y + sy * 0.6, z), subdiv=2, jitter=0.02, seed=seed + 2)

def legs(kit, tag, at, half_w, half_l, top_z, r, m, foot=None, claws=False):
    """Four legs from the body down to the ground, jointed close up, with feet (and claws)."""
    x, y, z = at
    fm = foot or m
    for k, (sx, sy) in enumerate(((-1, -1), (1, -1), (-1, 1), (1, 1))):
        top = (x + sx * half_w, y + sy * half_l, top_z)
        foot_at = (x + sx * half_w * 1.05, y + sy * half_l, z + 0.02)
        if f.HI:
            knee = (top[0], top[1] + 0.01 * sy, (top_z + z) * 0.5)
            f.pole(kit, f'{tag}th{k}', top, knee, r, m, r * 0.8)
            f.pole(kit, f'{tag}sh{k}', knee, foot_at, r * 0.8, m, r * 0.7)
            kit.blob(f'{tag}ft{k}', fm, (r * 1.2, r * 1.6, r * 0.7), at=(foot_at[0], foot_at[1] - r * 0.5, z + r * 0.5), subdiv=1, jitter=0)
            if claws:
                for c in (-1, 0, 1):
                    kit.cone(f'{tag}cl{k}{c}', kit.mat('#e8e0d0'), r * 0.25, 0, r * 0.9, seg=4, at=(foot_at[0] + c * r * 0.5, foot_at[1] - r * 1.8, z + 0.01)).rotation_euler = (-1.4, 0, 0)
        else:
            f.pole(kit, f'{tag}leg{k}', top, foot_at, r, m, r * 0.8)

def head(kit, tag, at, size, m, snout=None, eyes='#1a1410', glow=0.0, ears=None, horns=None, seed=3):
    """A head blob, a snout forward (-y), eyes, and ears or horns."""
    x, y, z = at; sx, sy, sz = size
    kit.blob(tag, m, size, at=at, subdiv=2 if f.HI else 1, jitter=0.02, seed=seed)
    if snout:
        kit.blob(tag + 'snout', m, snout, at=(x, y - sy * 0.9, z - sz * 0.2), subdiv=2 if f.HI else 1, jitter=0.02, seed=seed + 1)
    em = kit.mat(eyes, glow=glow)
    for k, s in enumerate((-1, 1)):
        kit.blob(f'{tag}eye{k}', em, (sx * 0.16, sx * 0.1, sx * 0.16), at=(x + s * sx * 0.55, y - sy * 0.7, z + sz * 0.3), subdiv=1, jitter=0)
        if ears: kit.cone(f'{tag}ear{k}', m, sx * 0.3, 0, ears, seg=4, at=(x + s * sx * 0.55, y + sy * 0.2, z + sz * 0.7)).rotation_euler = (0.2, s * 0.35, 0)
        if horns: kit.cone(f'{tag}horn{k}', kit.mat(horns, rough=0.5), sx * 0.22, 0, sz * 1.6, seg=seg(5), at=(x + s * sx * 0.5, y + sy * 0.3, z + sz * 0.6)).rotation_euler = (0.9, s * 0.4, 0)

def tail(kit, tag, pts, r0, m, r1=0.003):
    n = len(pts) - 1
    for k in range(n):
        a, b = r0 + (r1 - r0) * k / n, r0 + (r1 - r0) * (k + 1) / n
        f.pole(kit, f'{tag}{k}', pts[k], pts[k + 1], a, m, b)

def wing(kit, tag, root, span, m, side, lift=0.35, feather=False, bone=None):
    """A wing from `root` out to the side `side` (-1 left, 1 right): a membrane or a fan of feathers."""
    x, y, z = root
    tip = (x + side * span, y + span * 0.15, z + span * lift)
    elbow = (x + side * span * 0.45, y - span * 0.05, z + span * (lift + 0.15))
    back = (x + side * span * 0.8, y + span * 0.45, z + span * (lift - 0.25))
    inner = (x + side * span * 0.2, y + span * 0.35, z - span * 0.05)
    bm = bmesh.new()
    pts = [root, elbow, tip, back, inner]
    v = [bm.verts.new(p) for p in pts]
    bm.faces.new(v)
    w = [bm.verts.new((p[0], p[1], p[2] - 0.004)) for p in reversed(pts)]
    bm.faces.new(w)
    kit.obj(tag, bm, m)
    bn = bone or m
    f.pole(kit, tag + 'b0', root, elbow, 0.012, bn, 0.009)
    f.pole(kit, tag + 'b1', elbow, tip, 0.009, bn, 0.004)
    if f.HI and not feather:
        for k, p in enumerate((back, inner)):
            f.pole(kit, f'{tag}f{k}', elbow, p, 0.004, bn, 0.002)
    if f.HI and feather:
        for k in range(6):
            t = k / 5
            p = (elbow[0] + (tip[0] - elbow[0]) * t, elbow[1] + (tip[1] - elbow[1]) * t, elbow[2] + (tip[2] - elbow[2]) * t)
            kit.cone(f'{tag}fe{k}', m, 0.018, 0.0, 0.1 + 0.03 * k, seg=3, at=p).rotation_euler = (2.3, side * 0.3, 0)

def hover_pole(kit, z):
    """The thin stand a flier hovers on above its base."""
    f.pole(kit, 'stand', (0, 0, 0.03), (0, 0, z), 0.008, kit.mat('#3a3630'))

def detailed(draw):
    """As _figure.detailed, but a creature keeps its own build (no race stretching)."""
    def make(kit):
        f.HI = True
        try: draw(kit)
        finally: f.HI = False
    def far(kit):
        f.HI = False; draw(kit)
    return make, far
