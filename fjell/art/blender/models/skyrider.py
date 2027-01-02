# Skyrider: each race's flier with a rider, hovering over its base on a thin stand. Humans: griffon; Elves: eagle;
# Sea elves: storm albatross; Ashari: roc; Rimeborn: frost owl; Barrowed: bone vulture; Orcs: wyvern; Dark elves:
# nightwing bat; Lizardfolk: skyfang pterosaur; Drakkull: elder drake; Dwarves: steam gyrocopter; Halflings: war balloon.
import math
from . import _figure as f, _beast as b

BIRDS = {   # body, wing, head, beak
    None: ('#c8a060', '#f0ece0', '#f4f0e8', '#e8b030'), 'elves': ('#6a4a2a', '#5a3a22', '#f0ece0', '#e8b030'),
    'seaelves': ('#f0f2f4', '#5a6068', '#f4f6f8', '#e8c060'), 'ashari': ('#5a3a2a', '#4a2e22', '#8a5a3a', '#c8a050'),
    'rimeborn': ('#e8eef4', '#c8d6e4', '#f4f8fa', '#3a3a40'), 'barrowed': ('#4a4648', '#2e2a2c', '#d8c8c0', '#c8c0a8'),
}
WYRMS = {   # body, membrane
    'orcs': ('#5a7a3a', '#8a9a5a'), 'darkelves': ('#2a2430', '#4a3a50'), 'lizardfolk': ('#d8783a', '#e8a860'), 'drakkull': ('#a83222', '#e06040'),
}

def rider(kit, seat, s=0.62, lance=True):
    top = f.person(kit, tag='r', at=(0, 0.03, seat - 0.11 * s), scale=s, helm=f.STEEL, armour=f.LEATHER, hands=[(0.07, -0.02, seat + 0.05), (-0.04, -0.07, seat + 0.03)])
    if lance: f.pole(kit, 'lance', (0.07, 0.04, seat), (0.09, -0.12, top + 0.14), 0.007, kit.mat(f.WOOD))
    return top

def bird(kit, race, z):
    bc, wc, hc, beak = BIRDS.get(race, BIRDS[None])
    body = kit.mat(bc); wing = kit.mat(wc); head = kit.mat(hc)
    b.body(kit, 'body', (0, 0.02, z), (0.07, 0.15, 0.065), body, seed=3)
    for k, s in enumerate((-1, 1)): b.wing(kit, f'w{k}', (s * 0.05, 0.0, z + 0.02), 0.26 if race != 'ashari' else 0.32, wing, s, lift=0.3, feather=True)
    b.head(kit, 'h', (0, -0.15, z + 0.06), (0.04, 0.045, 0.04), head, eyes='#f0c020' if race == 'rimeborn' else '#1a1410', glow=1.0 if race == 'rimeborn' else 0, seed=5)
    kit.cone('beak', kit.mat(beak, rough=0.5), 0.018, 0, 0.05, seg=b.seg(4), at=(0, -0.185, z + 0.05)).rotation_euler = (1.9, 0, 0)
    for k in range(3 if f.HI else 1): kit.cone(f'tailf{k}', wing, 0.025, 0, 0.1, seg=3, at=((k - 1) * 0.025 if f.HI else 0, 0.14, z)).rotation_euler = (-1.3, (k - 1) * 0.3, 0)
    if race is None:   # the griffon's lion hind legs
        for k, s in enumerate((-1, 1)): f.pole(kit, f'hind{k}', (s * 0.04, 0.1, z - 0.03), (s * 0.05, 0.12, z - 0.12), 0.018, body, 0.012)
    for k, s in enumerate((-1, 1)): f.pole(kit, f'talon{k}', (s * 0.03, -0.05, z - 0.04), (s * 0.035, -0.08, z - 0.11), 0.01, kit.mat(beak))
    if race == 'barrowed' and f.HI:
        for k in range(4): f.pole(kit, f'rib{k}', (-0.06, -0.04 + k * 0.03, z), (0.06, -0.04 + k * 0.03, z), 0.006, kit.mat('#e0d8c0'))

def wyrm(kit, race, z):
    bc, mc = WYRMS[race]
    body = kit.mat(bc); mem = kit.mat(mc); dark = kit.mat(kit.shade(bc, -0.3))
    bat = race == 'darkelves'; ptero = race == 'lizardfolk'
    b.body(kit, 'body', (0, 0.02, z), (0.07, 0.14 if not bat else 0.1, 0.065), body, seed=3)
    span = 0.34 if race == 'drakkull' else 0.28
    for k, s in enumerate((-1, 1)): b.wing(kit, f'w{k}', (s * 0.05, 0.0, z + 0.02), span, mem, s, lift=0.3, bone=dark)
    if bat:
        b.head(kit, 'h', (0, -0.11, z + 0.04), (0.045, 0.04, 0.04), body, snout=(0.02, 0.02, 0.015), ears=0.06, eyes='#e04040', glow=1.5, seed=5)
    else:
        f.pole(kit, 'neck', (0, -0.1, z + 0.02), (0, -0.17, z + 0.09), 0.025, body, 0.02)
        b.head(kit, 'h', (0, -0.19, z + 0.11), (0.03, 0.045, 0.03), body, snout=(0.018, 0.045 if ptero else 0.03, 0.014),
               eyes='#f0d040', glow=1.0, horns='#e8dcc0' if race in ('drakkull', 'orcs') else None, seed=5)
        if ptero: kit.cone('crest', mem, 0.02, 0, 0.08, seg=3, at=(0, -0.17, z + 0.13)).rotation_euler = (-1.0, 0, 0)
        b.tail(kit, 'tail', [(0, 0.14, z), (0.02, 0.24, z - 0.02), (0.05, 0.32, z - 0.03)], 0.025, body)
        if race == 'orcs': kit.cone('sting', dark, 0.015, 0, 0.04, seg=4, at=(0.05, 0.32, z - 0.03)).rotation_euler = (-1.5, 0, 0)
    for k, s in enumerate((-1, 1)): f.pole(kit, f'claw{k}', (s * 0.035, 0.05, z - 0.04), (s * 0.04, 0.07, z - 0.12), 0.012, dark, 0.007)

def gyro(kit, z):
    brass = kit.mat('#c08a3a', rough=0.35); iron = kit.mat(f.DSTEEL, rough=0.4); wood = kit.mat('#6e4a2c')
    kit.blob('hull', brass, (0.08, 0.15, 0.06), at=(0, 0.02, z), subdiv=2 if f.HI else 1, jitter=0)
    kit.box('band', kit.team(), (0.165, 0.03, 0.125), at=(0, -0.03, z))
    f.pole(kit, 'mast', (0, 0.02, z + 0.04), (0, 0.02, z + 0.28), 0.012, iron)
    for k in range(4 if f.HI else 2):
        a = k / (4 if f.HI else 2) * math.pi
        kit.box(f'blade{k}', wood, (0.44, 0.03, 0.006), at=(0, 0.02, z + 0.28)).rotation_euler = (0, 0, a)
    f.pole(kit, 'boom', (0, 0.15, z), (0, 0.32, z + 0.02), 0.012, iron)
    kit.box('tailrotor', wood, (0.006, 0.02, 0.12), at=(0.02, 0.32, z + 0.02))
    kit.cone('stack', iron, 0.018, 0.014, 0.08, seg=b.seg(6), at=(0, 0.1, z + 0.03))
    if f.HI:
        kit.blob('smoke', kit.mat('#b8b8b8'), (0.03, 0.03, 0.025), at=(0, 0.11, z + 0.14), subdiv=1, jitter=0.3)
        for k, s in enumerate((-1, 1)): f.pole(kit, f'skid{k}', (s * 0.06, -0.1, z - 0.07), (s * 0.06, 0.12, z - 0.07), 0.007, iron)
    return z + 0.05

def balloon(kit, z):
    wicker = kit.mat('#a8804a'); rope = kit.mat('#8a7050')
    kit.bbox('basket', wicker, (0.14, 0.14, 0.08), at=(0, 0, z))
    kit.blob('envelope', kit.team(), (0.17, 0.17, 0.2), at=(0, 0, z + 0.38), subdiv=2 if f.HI else 1, jitter=0)
    kit.cone('skirt', kit.team('#a0a0a0'), 0.08, 0.13, 0.08, seg=b.seg(8), at=(0, 0, z + 0.16))
    for k, (x, y) in enumerate(((-1, -1), (1, -1), (-1, 1), (1, 1))): f.pole(kit, f'rope{k}', (x * 0.06, y * 0.06, z + 0.04), (x * 0.09, y * 0.09, z + 0.18), 0.004, rope)
    if f.HI:
        kit.cone('bandring', kit.mat('#f0e0a0'), 0.172, 0.172, 0.02, seg=16, at=(0, 0, z + 0.37))
        kit.cone('crown', kit.team('#c0c0c0'), 0.06, 0.0, 0.05, seg=10, at=(0, 0, z + 0.56))
        kit.blob('stones', kit.mat('#8a8680'), (0.04, 0.03, 0.02), at=(0.04, 0.03, z + 0.05), subdiv=1, jitter=0.3)
        kit.blob('flame', kit.mat('#ffb040', glow=3.0), (0.02, 0.02, 0.03), at=(0, 0, z + 0.14), subdiv=1, jitter=0.2)
    return z

def draw(kit):
    race = f.RACE
    f.base(kit, r=0.24)
    if race == 'halflings':
        z = balloon(kit, 0.12)
        top = f.person(kit, tag='r', at=(0, 0.0, z - 0.02), scale=0.5, armour=f.LEATHER, hands=None)
        return
    z = 0.3
    b.hover_pole(kit, z - 0.06)
    if race == 'dwarves':
        seat = gyro(kit, z); rider(kit, seat, s=0.55, lance=False); return
    if race in WYRMS: wyrm(kit, race, z)
    else: bird(kit, race, z)
    kit.box('saddle', kit.team('#d0d0d0'), (0.08, 0.09, 0.02), at=(0, 0.03, z + 0.065))
    rider(kit, z + 0.075)
make, far = b.detailed(draw)
RACED = True
