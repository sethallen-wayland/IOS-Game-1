# Each race's own town: its houses and its keep, built in its own way (the humans keep the timber-framed cottages and the
# stone keep of _city). The flags, roofs or trim in the realm's colour stay, so a town still shows whose it is.
import math
from . import _figure as f

# walls, roofs (a few to pick from), house kind, keep kind, stone
STYLES = {
    'elves':      dict(wall=('#d8c8a0', '#cdbb8a'), roof=('#5a8a4a', '#4f7a40', '#6a9a52'), house='treehouse', keep='spire', stone='#e3e8cf'),
    'dwarves':    dict(wall=('#8a847a', '#7a746a'), roof=('#5a5a62', '#4a4a52'), house='stonehall', keep='mountain', stone='#8a847a'),
    'orcs':       dict(wall=('#8a6a48', '#7a5a3a'), roof=('#6e5038', '#5a4030'), house='tent', keep='palisade', stone='#6e5a44'),
    'darkelves':  dict(wall=('#3a3448', '#2e2838'), roof=('#54486a', '#463a5a'), house='needle', keep='thorn', stone='#3a3448'),
    'lizardfolk': dict(wall=('#b8a070', '#a89060'), roof=('#c9a35a', '#b8924a'), house='hut', keep='ziggurat', stone='#a89a70'),
    'halflings':  dict(wall=('#e8dcc0', '#d8ccb0'), roof=('#6aa040', '#5a9038'), house='burrow', keep='bighill', stone='#c8b898'),
    'drakkull':   dict(wall=('#3a3030', '#2e2626'), roof=('#8a2a1a', '#7a2216'), house='forgehouse', keep='volcano', stone='#3a3030'),
    'seaelves':   dict(wall=('#f0f0ea', '#e6eef2'), roof=('#2f6f9f', '#3f8fbf'), house='domed', keep='lighthouse', stone='#e6eef2'),
    'ashari':     dict(wall=('#e0c898', '#d8b880'), roof=('#e6d2b0', '#c9a070'), house='cube', keep='palace', stone='#d8b880'),
    'rimeborn':   dict(wall=('#7a6a58', '#6a5a4a'), roof=('#eef2f4', '#dfe6ea'), house='longhouse', keep='greathall', stone='#9aa4aa'),
    'barrowed':   dict(wall=('#8a8a80', '#7a7a70'), roof=('#4a4a48', '#3e3e3c'), house='crypt', keep='barrow', stone='#7a7a70'),
}

def style():
    return STYLES.get(f.RACE)

def house(kit, tag, at, rot, s, rnd, HI):
    st = STYLES[f.RACE]; kind = st['house']
    wall = kit.mat(rnd.choice(st['wall'])); roof = kit.paint(rnd.choice(st['roof'])); door = kit.mat('#3a2a1c'); glass = kit.mat('#3a3440')
    seg = 12 if HI else 6
    P = []
    if kind == 'treehouse':   # a round wooden house raised on a trunk, under a leafy cone
        P.append(kit.cone(tag + 'trunk', kit.mat('#8a6a48'), 0.03, 0.025, 0.08, seg=seg))
        P.append(kit.cone(tag + 'w', wall, 0.08, 0.075, 0.09, seg=seg, at=(0, 0, 0.07)))
        P.append(kit.cone(tag + 'r', roof, 0.11, 0.0, 0.14, seg=seg, at=(0, 0, 0.16)))
        if HI:
            P.append(kit.box(tag + 'd', door, (0.03, 0.01, 0.05), at=(0, -0.078, 0.07)))
            P.append(kit.rod(tag + 'stair', kit.mat('#8a6a48'), (0.06, -0.12, 0.0), (0.0, -0.08, 0.07), 0.008, seg=4))
            P.append(kit.cone(tag + 'rim', kit.mat('#a9b88c'), 0.085, 0.085, 0.01, seg=seg, at=(0, 0, 0.155)))
    elif kind == 'stonehall':   # a squat stone house, a flat slate roof, a big stone chimney
        P.append((kit.bbox if HI else kit.box)(tag + 'w', wall, (0.22, 0.17, 0.1)))
        P.append(kit.box(tag + 'r', roof, (0.25, 0.2, 0.025), at=(0, 0, 0.1)))
        P.append(kit.box(tag + 'c', wall, (0.05, 0.05, 0.1), at=(0.07, 0.04, 0.1)))
        P.append(kit.box(tag + 'd', door, (0.05, 0.01, 0.07), at=(0, -0.089, 0)))
        if HI:
            P.append(kit.box(tag + 'lintel', kit.mat('#5a5a62'), (0.07, 0.014, 0.014), at=(0, -0.09, 0.07)))
            for k in (-1, 1): P.append(kit.box(f'{tag}win{k}', kit.mat('#ffb050', glow=0.3), (0.025, 0.01, 0.025), at=(k * 0.07, -0.089, 0.045)))
    elif kind == 'tent':   # a hide tent on poles, the pole-tops sticking out
        P.append(kit.cone(tag + 'w', wall, 0.11, 0.0, 0.18, seg=seg))
        for k in range(3 if HI else 2):
            a = k / 3 * math.tau
            P.append(kit.rod(f'{tag}pole{k}', kit.mat('#5a4030'), (math.cos(a) * 0.08, math.sin(a) * 0.08, 0.02), (-math.cos(a) * 0.03, -math.sin(a) * 0.03, 0.24), 0.006, seg=4))
        P.append(kit.box(tag + 'd', door, (0.04, 0.01, 0.06), at=(0, -0.07, 0)))
        if HI:
            for k in range(2): P.append(kit.cone(f'{tag}skull{k}', kit.mat('#e0d8c0'), 0.012, 0.012, 0.012, seg=6, at=(-0.03 + k * 0.06, -0.08, 0.07)))
            P.append(kit.cone(tag + 'band', roof, 0.085, 0.07, 0.02, seg=seg, at=(0, 0, 0.05)))
    elif kind == 'needle':   # a tall narrow house under a needle spire
        P.append((kit.bbox if HI else kit.box)(tag + 'w', wall, (0.13, 0.13, 0.2)))
        P.append(kit.cone(tag + 'r', roof, 0.11, 0.0, 0.2, seg=4, at=(0, 0, 0.2), rot=math.pi / 4))
        P.append(kit.box(tag + 'd', door, (0.035, 0.01, 0.07), at=(0, -0.069, 0)))
        if HI:
            for k in range(2): P.append(kit.box(f'{tag}win{k}', kit.mat('#b070ff', glow=0.6), (0.02, 0.01, 0.04), at=(0, -0.069, 0.1 + k * 0.05)))
            for k, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))): P.append(kit.cone(f'{tag}thorn{k}', roof, 0.012, 0.0, 0.06, seg=4, at=(sx * 0.065, sy * 0.065, 0.2)))
    elif kind == 'hut':   # a round mud hut on a stone step, with a thatched cone
        P.append(kit.cone(tag + 'step', kit.mat('#a89a70'), 0.1, 0.095, 0.025, seg=seg))
        P.append(kit.cone(tag + 'w', wall, 0.085, 0.08, 0.08, seg=seg, at=(0, 0, 0.025)))
        P.append(kit.cone(tag + 'r', roof, 0.12, 0.0, 0.11, seg=seg, at=(0, 0, 0.1)))
        P.append(kit.box(tag + 'd', door, (0.035, 0.01, 0.055), at=(0, -0.082, 0.025)))
        if HI: P.append(kit.cone(tag + 'fringe', kit.paint(st['roof'][1], -0.15), 0.122, 0.118, 0.015, seg=seg, at=(0, 0, 0.095)))
    elif kind == 'burrow':   # a grassy mound with a round door and a round window
        P.append(kit.blob(tag + 'r', roof, (0.13, 0.11, 0.09), subdiv=2 if HI else 1, jitter=0.03))
        d = kit.cone(tag + 'd', kit.mat(rnd.choice(('#3a6a3a', '#a0402a', '#e0b040'))), 0.035, 0.035, 0.012, seg=seg, at=(0, -0.1, 0.035)); d.rotation_euler = (math.pi / 2, 0, 0); P.append(d)
        if HI:
            P.append(kit.cone(tag + 'frame', wall, 0.042, 0.042, 0.008, seg=seg, at=(0, -0.097, 0.035))); P[-1].rotation_euler = (math.pi / 2, 0, 0)
            w_ = kit.cone(tag + 'win', glass, 0.018, 0.018, 0.01, seg=seg, at=(0.07, -0.085, 0.045)); w_.rotation_euler = (math.pi / 2, 0, 0.5); P.append(w_)
            P.append(kit.box(tag + 'c', kit.mat('#a8a296'), (0.025, 0.025, 0.05), at=(0.04, 0.03, 0.07)))
    elif kind == 'forgehouse':   # a block of basalt, a flat roof, a glowing forge-mouth and a smoke stack
        P.append((kit.bbox if HI else kit.box)(tag + 'w', wall, (0.2, 0.16, 0.12)))
        P.append(kit.box(tag + 'r', roof, (0.21, 0.17, 0.02), at=(0, 0, 0.12)))
        P.append(kit.box(tag + 'glow', kit.mat('#ff7a2a', glow=1.2), (0.06, 0.01, 0.05), at=(0, -0.081, 0)))
        P.append(kit.cone(tag + 'c', wall, 0.02, 0.016, 0.1, seg=6, at=(0.06, 0.03, 0.12)))
        if HI:
            for k in (-1, 1): P.append(kit.cone(f'{tag}horn{k}', kit.mat('#2a2020'), 0.012, 0.0, 0.05, seg=5, at=(k * 0.09, -0.07, 0.14)))
    elif kind == 'domed':   # a white round house under a blue dome
        P.append(kit.cone(tag + 'w', wall, 0.085, 0.085, 0.1, seg=seg))
        P.append(kit.blob(tag + 'r', roof, (0.088, 0.088, 0.07), at=(0, 0, 0.1), subdiv=2 if HI else 1, jitter=0))
        P.append(kit.box(tag + 'd', door, (0.035, 0.01, 0.06), at=(0, -0.084, 0)))
        if HI:
            P.append(kit.cone(tag + 'tip', kit.mat('#e6eef2'), 0.01, 0.0, 0.05, seg=6, at=(0, 0, 0.165)))
            for k in range(3): P.append(kit.cone(f'{tag}shell{k}', kit.mat('#f0d8c8'), 0.01, 0.01, 0.004, seg=6, at=(-0.03 + k * 0.03, -0.086, 0.08)))
    elif kind == 'cube':   # a flat-roofed sandstone cube with a small dome and an awning in the realm's colour
        P.append((kit.bbox if HI else kit.box)(tag + 'w', wall, (0.18, 0.15, 0.12)))
        P.append(kit.blob(tag + 'r', roof, (0.045, 0.045, 0.04), at=(0.03, 0.02, 0.12), subdiv=2 if HI else 1, jitter=0))
        P.append(kit.box(tag + 'd', door, (0.04, 0.01, 0.07), at=(0, -0.076, 0)))
        if HI:
            a = kit.box(tag + 'awn', kit.team(), (0.08, 0.05, 0.006), at=(0, -0.095, 0.075)); a.rotation_euler = (-0.35, 0, 0); P.append(a)
            P.append(kit.box(tag + 'parapet', kit.mat(st['wall'][1]), (0.19, 0.16, 0.015), at=(0, 0, 0.12)))
    elif kind == 'longhouse':   # a long log house under a steep snow-covered roof
        P.append((kit.bbox if HI else kit.box)(tag + 'w', wall, (0.26, 0.14, 0.08)))
        P.append(kit.gable(tag + 'r', roof, 0.26, 0.15, 0.12, at=(0, 0, 0.08), overhang=0.15))
        P.append(kit.box(tag + 'd', door, (0.04, 0.01, 0.06), at=(0.0, -0.074, 0)))
        if HI:
            for k in (-1, 1): P.append(kit.rod(f'{tag}horn{k}', kit.mat('#8a6a48'), (k * 0.14, 0, 0.19), (k * 0.17, 0, 0.23), 0.008, seg=4))
            for k in range(3): P.append(kit.box(f'{tag}log{k}', kit.mat('#5a4a3a'), (0.262, 0.142, 0.006), at=(0, 0, 0.02 + k * 0.025)))
    elif kind == 'crypt':   # a grey stone crypt with a heavy slab roof and a pale-lit door
        P.append((kit.bbox if HI else kit.box)(tag + 'w', wall, (0.16, 0.18, 0.1)))
        P.append(kit.gable(tag + 'r', roof, 0.18, 0.2, 0.05, at=(0, 0, 0.1), rot=math.pi / 2, overhang=0.1))
        P.append(kit.box(tag + 'd', kit.mat('#9ad8ff', glow=0.5), (0.04, 0.01, 0.06), at=(0, -0.091, 0)))
        if HI:
            for k in (-1, 1): P.append(kit.cone(f'{tag}urn{k}', kit.mat('#5a5a58'), 0.014, 0.01, 0.03, seg=6, at=(k * 0.06, -0.11, 0)))
    return kit.parent(P, at, rot, s)

def keep(kit, tier, HI):
    """The race's keep (tier 0 a lookout, rising with each tier), topped with the realm's colour and a flag."""
    st = STYLES[f.RACE]; kind = st['keep']
    stone = kit.mat(st['stone']); dstone = kit.mat(kit.shade(st['stone'], -0.15)); roof = kit.paint(st['roof'][0])
    h = 0.3 + 0.14 * tier; w = 0.2 + 0.05 * tier; seg = 16 if HI else 8
    P = []
    top = h
    if kind in ('spire', 'thorn', 'lighthouse'):   # a slender round tower with a tall spire
        r = w * 0.45
        P.append(kit.cone('k', stone, r, r * 0.8, h, seg=seg))
        cap = {'spire': kit.team(), 'thorn': kit.team(), 'lighthouse': roof}[kind]
        P.append(kit.cone('kr', cap, r * 1.2, 0.0, 0.2 + 0.06 * tier, seg=seg if kind != 'thorn' else 4, at=(0, 0, h)))
        top = h + 0.2 + 0.06 * tier
        if kind == 'lighthouse': P.append(kit.cone('lamp', kit.mat('#ffe9a0', glow=1.0), r * 0.7, r * 0.7, 0.06, seg=seg, at=(0, 0, h - 0.06)))
        if kind == 'thorn':
            for k in range(4 + tier * 2 if HI else 4):
                a = k / (4 + tier * 2 if HI else 4) * math.tau
                P.append(kit.cone(f'thorn{k}', dstone, 0.02, 0.0, 0.15, seg=4, at=(math.cos(a) * r, math.sin(a) * r, h * 0.5)))
                P[-1].rotation_euler = (-math.sin(a) * 0.5, math.cos(a) * 0.5, 0)
        if kind == 'spire' and tier >= 1:
            for k in range(tier + 1):
                a = k / (tier + 1) * math.tau + 0.5
                P.append(kit.cone(f'sub{k}', stone, r * 0.4, r * 0.3, h * 0.6, seg=seg, at=(math.cos(a) * w * 0.55, math.sin(a) * w * 0.55, 0)))
                P.append(kit.cone(f'subr{k}', kit.team(), r * 0.5, 0.0, 0.12, seg=seg, at=(math.cos(a) * w * 0.55, math.sin(a) * w * 0.55, h * 0.6)))
    elif kind in ('mountain', 'volcano', 'barrow', 'bighill'):   # a hill or peak with the hall cut into it
        col = {'mountain': stone, 'volcano': stone, 'barrow': kit.mat('#6a7a4a'), 'bighill': roof}[kind]
        if kind in ('barrow', 'bighill'):
            P.append(kit.blob('k', col, (w * 0.95, w * 0.85, h * 0.45), subdiv=2 if HI else 1, jitter=0.03)); top = h * 0.5
        else:
            P.append(kit.cone('k', col, w * 0.9, w * 0.15, h, seg=7 if not HI else 9, jitter=0.1 if HI else 0.0)); top = h
        d = kit.box('gate', kit.mat('#3a2a1c') if kind != 'volcano' else kit.mat('#ff7a2a', glow=1.2), (w * 0.35, 0.02, h * 0.3 if kind in ('mountain', 'volcano') else h * 0.2), at=(0, -w * 0.75, 0)); P.append(d)
        if kind == 'volcano': P.append(kit.blob('lava', kit.mat('#ff7a2a', glow=1.5), (w * 0.15, w * 0.15, 0.03), at=(0, 0, h), subdiv=1, jitter=0.1))
        if kind == 'mountain':
            for k in range(2): P.append(kit.box(f'post{k}', dstone, (0.03, 0.03, h * 0.35), at=((k * 2 - 1) * w * 0.22, -w * 0.76, 0)))
        if kind == 'barrow':
            for k in range(5 + tier):
                a = k / (5 + tier) * math.pi + math.pi
                P.append(kit.box(f'stone{k}', stone, (0.04, 0.03, 0.14 + 0.02 * tier), at=(math.cos(a) * w * 1.15, math.sin(a) * w * 1.0 - 0.02, 0)))
        if kind == 'bighill':
            P.append(kit.cone('door', kit.team(), w * 0.2, w * 0.2, 0.015, seg=seg, at=(0, -w * 0.8, w * 0.2))); P[-1].rotation_euler = (math.pi / 2, 0, 0)
    elif kind == 'palisade':   # a timber hall ringed by a stake wall, skulls on the gate
        P.append(kit.box('k', kit.mat(st['wall'][0]), (w, w * 0.8, h * 0.55)))
        P.append(kit.gable('kr', kit.team(), w, w * 0.8, h * 0.4, at=(0, 0, h * 0.55), overhang=0.1))
        top = h * 0.95
        n = 10 + 4 * tier if HI else 8
        for k in range(n):
            a = k / n * math.tau
            if -1.9 < a - math.pi * 1.5 < -1.1: continue
            P.append(kit.cone(f'stake{k}', kit.mat('#6e5038'), 0.018, 0.0, 0.16 + 0.03 * tier, seg=5, at=(math.cos(a) * w * 0.9, math.sin(a) * w * 0.8, 0)))
    elif kind == 'ziggurat':   # stepped stone tiers with a shrine on top
        steps = 3 + tier
        for k in range(steps):
            s = w * (1.1 - k * 0.8 / steps)
            P.append((kit.bbox if HI else kit.box)(f'step{k}', stone, (s, s, h / steps), at=(0, 0, k * h / steps)))
        P.append(kit.box('shrine', kit.team(), (w * 0.25, w * 0.25, 0.06), at=(0, 0, h))); top = h + 0.06
        if HI: P.append(kit.box('stair', dstone, (w * 0.18, w * 0.6, h * 0.9), at=(0, -w * 0.35, 0)))
    elif kind == 'palace':   # a square palace under a great onion dome, minarets at the corners
        P.append((kit.bbox if HI else kit.box)('k', stone, (w, w, h * 0.55)))
        P.append(kit.blob('dome', kit.team(), (w * 0.42, w * 0.42, h * 0.32), at=(0, 0, h * 0.55), subdiv=2 if HI else 1, jitter=0))
        P.append(kit.cone('tip', kit.mat('#e0b840'), 0.015, 0.0, 0.08, seg=6, at=(0, 0, h * 0.55 + h * 0.3))); top = h * 0.95
        for k, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))[:2 + min(2, tier)]):
            P.append(kit.cone(f'min{k}', stone, 0.025, 0.02, h * 0.9, seg=8, at=(sx * w * 0.55, sy * w * 0.55, 0)))
            P.append(kit.blob(f'mind{k}', kit.team(), (0.03, 0.03, 0.03), at=(sx * w * 0.55, sy * w * 0.55, h * 0.9), subdiv=1, jitter=0))
    elif kind == 'greathall':   # a long timber great hall with a steep roof, carved gable horns and a high door
        P.append((kit.bbox if HI else kit.box)('k', kit.mat(st['wall'][0]), (w * 1.6, w * 0.8, h * 0.45)))
        P.append(kit.gable('kr', kit.team(), w * 1.6, w * 0.8, h * 0.55, at=(0, 0, h * 0.45), overhang=0.12)); top = h
        for k in (-1, 1): P.append(kit.rod(f'ghorn{k}', kit.mat('#8a6a48'), (k * w * 0.88, 0, h), (k * w * 1.02, 0, h * 1.15), 0.012, seg=5))
        P.append(kit.box('door', kit.mat('#3a2a1c'), (w * 0.25, 0.01, h * 0.3), at=(0, -w * 0.41, 0)))
    P += kit.banner('flag', (0, 0, top), pole_h=0.16, size=0.09 + 0.02 * tier)
    return P
