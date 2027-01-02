# Weapons and gear the soldiers, heroes and casters hold, so each unit type carries its own.
import math
from . import _figure as f

def blade(kit, tag, grip, tip, w=0.011, guard=0.03, gold='#d8b860'):
    """A sword from the grip (hand) to the tip, with a crossguard and pommel."""
    s = kit.mat('#d0d6e0', rough=0.25)
    f.pole(kit, tag + 'blade', grip, tip, w, s, w * 0.35)
    gx, gy, gz = grip
    f.pole(kit, tag + 'guard', (gx - guard, gy, gz + 0.012), (gx + guard, gy, gz + 0.012), 0.008, kit.mat(gold, rough=0.35))
    if f.HI:
        kit.blob(tag + 'pommel', kit.mat(gold, rough=0.35), (0.012, 0.012, 0.012), at=(gx, gy, gz - 0.035), subdiv=1, jitter=0)

def axe(kit, tag, lo, hi, head=0.06, double=False):
    f.pole(kit, tag + 'haft', lo, hi, 0.01, kit.mat(f.WOOD))
    x, y, z = hi
    st = kit.mat(f.STEEL, rough=0.3)
    for side in ((1, -1) if double else (1,)):
        b = kit.cone(tag + f'head{side}', st, head, head * 0.2, 0.012, seg=3 if not f.HI else 6, at=(x + side * head * 0.6, y, z - 0.02))
        b.rotation_euler = (math.pi / 2, 0, side * math.pi / 2)
    if f.HI: kit.cone(tag + 'spike', st, 0.01, 0.0, 0.04, seg=6, at=(x, y, z))

def mace(kit, tag, lo, hi, r=0.03, flanged=True):
    f.pole(kit, tag + 'haft', lo, hi, 0.009, kit.mat(f.WOOD))
    kit.spiky(tag + 'head', kit.mat(f.STEEL, rough=0.3), r, r, r * 1.6, seg=8 if f.HI else 5, at=(hi[0], hi[1], hi[2] - r * 0.4), inner=0.6 if flanged else 1.0)

def hammer(kit, tag, lo, hi, w=0.07):
    f.pole(kit, tag + 'haft', lo, hi, 0.01, kit.mat(f.WOOD))
    kit.box(tag + 'head', kit.mat(f.STEEL, rough=0.3), (w, 0.04, 0.04), at=(hi[0], hi[1], hi[2]))

def staff(kit, tag, lo, hi, orb, r=0.024, wood='#5e3f2a'):
    f.pole(kit, tag + 'staff', lo, hi, 0.011, kit.mat(wood))
    kit.blob(tag + 'orb', kit.mat(orb, glow=0.8 if f.HI else 2.5), (r, r, r), at=(hi[0], hi[1], hi[2] + r), subdiv=2 if f.HI else 1, seed=9)

def crossbow(kit, tag, at, yaw=0.0):
    x, y, z = at
    w = kit.mat(f.WOOD); st = kit.mat(f.DSTEEL)
    kit.box(tag + 'stock', w, (0.02, 0.16, 0.025), at=(x, y, z)).rotation_euler = (0, 0, yaw)
    f.pole(kit, tag + 'prod', (x - 0.08, y - 0.07, z + 0.01), (x + 0.08, y - 0.07, z + 0.01), 0.007, st)
    f.pole(kit, tag + 'string', (x - 0.075, y - 0.065, z + 0.012), (x, y - 0.0, z + 0.012), 0.002, kit.mat('#e8e0d0'))
    f.pole(kit, tag + 'string2', (x + 0.075, y - 0.065, z + 0.012), (x, y - 0.0, z + 0.012), 0.002, kit.mat('#e8e0d0'))
    if f.HI:
        f.pole(kit, tag + 'bolt', (x, y + 0.0, z + 0.02), (x, y - 0.1, z + 0.02), 0.003, kit.mat(f.WOOD))
        kit.box(tag + 'lock', st, (0.024, 0.02, 0.02), at=(x, y + 0.03, z - 0.012))

def bow(kit, tag, grip_x, y, zlo, zhi, bend=0.045, wood='#8a6240'):
    n = 10 if f.HI else 6; wm = kit.mat(wood)
    pts = [(grip_x, y + bend * math.sin(k / n * math.pi), zlo + (zhi - zlo) * k / n) for k in range(n + 1)]
    for k in range(n): f.pole(kit, f'{tag}bow{k}', pts[k], pts[k + 1], 0.008, wm)
    f.pole(kit, tag + 'string', pts[0], pts[-1], 0.003, kit.mat('#e8e0d0'))

def plume(kit, tag, at, col=None, n=4):
    m = kit.team() if col is None else kit.mat(col)
    x, y, z = at
    for k in range(n if f.HI else 2):
        kit.blob(f'{tag}plume{k}', m, (0.014, 0.03, 0.022), at=(x, y + 0.01 + k * 0.018, z + 0.01 - k * 0.012), subdiv=1, jitter=0.1, seed=30 + k)

def cape(kit, tag, at, w=0.16, h=0.26):
    x, y, z = at
    kit.box(tag + 'cape', kit.team(), (w, 0.012, h), at=(x, y + 0.085, z)).rotation_euler = (-0.12, 0, 0)
    if f.HI: kit.box(tag + 'capetrim', kit.mat('#d8b860'), (w + 0.004, 0.013, 0.012), at=(x, y + 0.098, z - 0.01))

def float_ring(kit, tag, at, r, col, n=6):
    x, y, z = at
    for k in range(n if f.HI else 3):
        a = k / (n if f.HI else 3) * math.tau
        kit.blob(f'{tag}{k}', kit.mat(col, glow=0.9), (0.012, 0.012, 0.012), at=(x + math.cos(a) * r, y + math.sin(a) * r, z + 0.01 * math.sin(a * 2)), subdiv=1, jitter=0)

def mounted(kit, rider, barding=None, r=0.26):
    """A rider on the race's mount, side-on to the camera as the Horseman is. `rider(seat)` draws the rider and what it
    holds; `barding` dresses the mount: 'scale' (armour plates), 'cloth' (a caparison in the realm's colour) or
    'white' (a pale caparison with gold)."""
    import bpy
    f.base(kit, r=r)
    before = set(bpy.data.objects)
    seat = f.horse(kit)
    if barding:
        cm = {'scale': kit.mat(f.DSTEEL, rough=0.4), 'cloth': kit.team(), 'white': kit.mat('#ece6d8')}[barding]
        kit.blob('bard', cm, (0.096, 0.205, 0.096), at=(0, 0, 0.3), subdiv=2 if f.HI else 1, jitter=0)
        kit.cone('bardskirt', cm, 0.1, 0.094, 0.16, seg=12 if f.HI else 6, at=(0, 0, 0.14)).scale = (1, 2.05, 1)
        f.pole(kit, 'crinet', (0, -0.15, 0.33), (0, -0.24, 0.45), 0.054, cm, 0.04)
        pole_ = f.pole(kit, 'chanfron', (0, -0.24, 0.45), (0, -0.33, 0.43), 0.03, kit.mat(f.STEEL, rough=0.35) if barding != 'cloth' else cm)
        if f.HI and barding == 'scale':
            for k in range(8):
                kit.box(f'plate{k}', kit.mat(f.STEEL, rough=0.35), (0.2, 0.03, 0.012), at=(0, -0.15 + k * 0.042, 0.33 - abs(k - 3.5) * 0.006))
        if f.HI and barding == 'white':
            kit.cone('bardgold', kit.mat('#e0b840', rough=0.3), 0.103, 0.103, 0.014, seg=12, at=(0, 0, 0.14)).scale = (1, 2.07, 1)
        if f.HI and barding == 'cloth':
            kit.cone('bardtrim', kit.mat('#d8b860'), 0.103, 0.103, 0.014, seg=12, at=(0, 0, 0.14)).scale = (1, 2.07, 1)
    rider(seat)
    kit.parent([o for o in bpy.data.objects if o not in before], rot=-math.pi / 2)

def legs_astride(kit, seat, m):
    if not f.HI: return
    for k, dx in enumerate((-0.06, 0.06)):
        f.pole(kit, f'rleg{k}', (dx * 0.8, 0.01, seat + 0.01), (dx * 1.6, -0.02, seat - 0.1), 0.026, kit.mat(m), 0.022)
        kit.cone(f'rboot{k}', kit.mat('#3a2a1c'), 0.024, 0.022, 0.06, seg=8, at=(dx * 1.6, -0.02, seat - 0.15))

def wheels(kit, tag, xs, ys, z=0.08, r=0.055):
    dark = kit.mat('#5e3f2a'); iron = kit.mat(f.DSTEEL, rough=0.4)
    for i, x in enumerate(xs):
        for j, y in enumerate(ys):
            kit.cone(f'{tag}w{i}{j}', dark, r, r, 0.022, seg=16 if f.HI else 10, at=(x, y, z)).rotation_euler = (0, math.pi / 2, 0)
            if f.HI:
                kit.cone(f'{tag}t{i}{j}', iron, r * 1.04, r * 1.04, 0.012, seg=16, at=(x, y, z)).rotation_euler = (0, math.pi / 2, 0)
                kit.cone(f'{tag}h{i}{j}', iron, 0.013, 0.01, 0.034, seg=8, at=(x, y, z)).rotation_euler = (0, math.pi / 2, 0)
