"""The rest of the peoples' building materials, the landscape, and the trees. Same conventions as gen_buildings.py."""
import sys
sys.argv = ['x', sys.argv[1]]
exec(open('/home/user/texgen/gen_lib.py').read())
exec(open('/home/user/texgen/gen_buildings.py').read().split('# ---- Gorrakh')[0].split("exec(open('/home/user/texgen/gen_lib.py').read())")[1])

def rowsof(rows, cols, stagger=True):
    r = np.floor(yy * rows); v = (yy * rows) % 1
    u = (xx * cols + ((r % 2) * 0.5 if stagger else 0)) % 1; cid = np.floor(xx * cols + ((r % 2) * 0.5 if stagger else 0))
    return r, v, u, cid

# ---- Sylvan elves: pale veined limestone with ivy; leaf-shaped wooden shingles; mossy flags ----
def whitestone():
    edge, bid, fv, fu = blocks(5, 2, 401, wjit=0.3, warp_amt=4)
    bevel = ss(0.002, 0.02, edge)
    vein = 1 - ss(0.0, 0.012, np.abs(warp(fbm(2.6, seed=402), 60, seed=403) - 0.5))
    ivy = ss(0.62, 0.72, warp(fbm(2.0, seed=404) * 0.7 + (1 - yy) * 0.0 + fbm(1.0, seed=405, lo=30) * 0.3, 30, seed=406))
    h = bevel * 0.5 + fbm(1.6, seed=407) * 0.1 + ivy * 0.35
    st = lerp(lin('#b9b3a4'), lin('#9c9686'), bid); st = lerp(st, lin('#8a8678'), vein * 0.6)
    st *= (0.85 + 0.2 * fbm(1.4, seed=408))[..., None]
    alb = lerp(lin('#3a362e'), st, bevel)
    leaf = lerp(lin('#2c3a1e'), lin('#46542a'), fbm(0.8, seed=409, lo=40))
    alb = lerp(alb, leaf, ivy)
    alb = lerp(alb, lin('#4a4636'), ss(0.4, 1.0, fbm(2.0, seed=410, aniso=(0.1, 1))) * 0.35)  # rain streaks
    save('whitestone', alb, h, 0.8 - 0.1 * (1 - ivy) * bevel, 6)

def leafroof():
    r, v, u, cid = rowsof(11, 9)
    d = np.abs(u - 0.5) * 2; shape = np.sqrt(np.clip(1 - v, 0, 1)) * 1.05
    inside = ss(0.06, 0.0, d - shape)
    rib = 1 - ss(0.0, 0.03, np.abs(u - 0.5))
    h = inside * (0.35 + 0.45 * v) + rib * inside * 0.08 + fbm(1.0, seed=411) * 0.06
    var = ((r * 41 + cid * 23) % 11) / 11.0
    wood = lerp(lin('#4a3a22'), lin('#6a5630'), var + 0 * xx)
    wood = lerp(wood, lin('#3c4a22'), ss(0.5, 0.8, fbm(2.0, seed=412)) * 0.7)  # moss
    wood *= (0.5 + 0.6 * v * inside)[..., None]
    alb = lerp(lin('#14120c'), wood, np.clip(inside + 0.15, 0, 1))
    alb = lerp(alb, lin('#5a4a28'), rib * inside * 0.4)
    save('leafroof', alb, h, 0.78, 7)

def mossflag():
    F1, F2, ID = worley(6, seed=421, jitter=0.8)
    edge = F2 - F1; slab = ss(0.03, 0.07, edge)
    moss = 1 - slab + ss(0.6, 0.8, fbm(2.0, seed=422)) * slab * 0.8
    h = slab * 0.5 + fbm(2.0, seed=423) * 0.1 + moss * 0.1
    st = lerp(lin('#7a766a'), lin('#5c584e'), ID); st *= (0.85 + 0.25 * fbm(1.4, seed=424))[..., None]
    m_ = lerp(lin('#2e3a1c'), lin('#4a5a2a'), fbm(1.0, seed=425, lo=20))
    alb = lerp(st, m_, np.clip(moss, 0, 1))
    save('mossflag', alb, h, 0.85, 6)

# ---- Dark elves: polished violet-black stone with glowing seams; black iron plates; dark hex tiles ----
def obsidian():
    edge, bid, fv, fu = blocks(3, 1, 431, wjit=0.0, warp_amt=1)
    bevel = ss(0.002, 0.01, edge)
    vein = 1 - ss(0.0, 0.008, np.abs(warp(fbm(2.4, seed=432), 80, seed=433) - 0.5))
    h = bevel * 0.4 + fbm(2.6, seed=434) * 0.04
    st = lerp(lin('#1c1822'), lin('#100e14'), bid); st = lerp(st, lin('#2a2236'), fbm(2.0, seed=435) * 0.6)
    alb = lerp(lin('#060508'), st, bevel)
    alb = lerp(alb, lin('#6a3a9a'), vein * 0.7)
    alb = lerp(alb, lin('#8a5ac0'), (1 - ss(0.0, 0.004, edge)) * 0.5)
    save('obsidian', alb, h, 0.25 + 0.3 * (1 - bevel) + 0.15 * fbm(2.0, seed=436), 5)

def blackiron():
    edge, bid, fv, fu = blocks(5, 4, 441, stagger=0.5, warp_amt=1)
    plate = ss(0.002, 0.01, edge)
    rx = (fu * 4) % 1; rv = fv
    rivet = (1 - ss(0.0, 0.08, np.sqrt((np.minimum(fu, 1 - fu) * 6 - 0.25) ** 2 + (np.minimum(fv, 1 - fv) * 6 - 0.25) ** 2))) if False else 0
    F1, _, _ = worley(40, seed=442, jitter=0.0); rivet = (1 - ss(0.1, 0.22, F1)) * (1 - ss(0.02, 0.05, edge))
    rust = ss(0.62, 0.82, fbm(2.2, seed=443))
    h = plate * 0.4 + rivet * 0.4 + fbm(1.6, seed=444) * 0.05
    met = lerp(lin('#2a2a30'), lin('#1a1a1e'), bid); met = lerp(met, lin('#3a2418'), rust * 0.8)
    alb = lerp(lin('#08080a'), met, plate); alb = lerp(alb, lin('#4a4a52'), rivet * 0.6)
    save('blackiron', alb, h, 0.45 + 0.4 * rust, 6)
    np.save('/tmp/metal_blackiron.npy', (0.85 * (1 - rust) * plate).astype(np.float32))

def duskpave():
    # hexagonal tiles
    s = 8; X = xx * s; Y = yy * s / 0.8660254 * 0.5 * 2
    q = X * 2 / 3; r = (-X / 3 + np.sqrt(3) / 3 * yy * s)
    # simpler: hex distance via worley on a hex lattice of points
    F1, F2, ID = worley(10, seed=451, jitter=0.15)
    edge = F2 - F1; tile = ss(0.03, 0.08, edge)
    h = tile * 0.5 + fbm(1.6, seed=452) * 0.08
    st = lerp(lin('#2e2a36'), lin('#1e1a24'), ID); st *= (0.8 + 0.3 * fbm(1.2, seed=453))[..., None]
    alb = lerp(lin('#0a080c'), st, tile)
    alb = lerp(alb, lin('#4a2a6a'), (1 - tile) * ss(0.6, 0.8, fbm(2.0, seed=454)) * 0.6)
    save('duskpave', alb, h, 0.5 + 0.3 * (1 - tile), 6)

# ---- Lizardfolk: carved sandstone with glyph bands and moss; palm-frond thatch; jungle litter (also the jungle floor) ----
def sandstone():
    edge, bid, fv, fu = blocks(4, 2, 461, wjit=0.2, warp_amt=5)
    bevel = ss(0.003, 0.025, edge)
    strata = np.sin(yy * np.pi * 60 + fbm(2.0, seed=462) * 6) * 0.5 + 0.5
    band = (np.floor(yy * 4) % 2 == 0)
    glyph = band * ss(0.55, 0.6, fbm(1.0, seed=463, lo=24)) * ss(0.15, 0.3, fv) * ss(0.85, 0.7, fv)
    moss = ss(0.6, 0.8, fbm(2.2, seed=464) * 0.7 + (1 - bevel) * 0.4)
    h = bevel * 0.5 + strata * 0.06 - glyph * 0.25 + fbm(1.8, seed=465) * 0.1
    st = lerp(lin('#8a7450'), lin('#6e5a3c'), bid); st = lerp(st, lin('#9a8660'), strata * 0.3)
    alb = lerp(lin('#2a2216'), st, bevel); alb = lerp(alb, lin('#4a3a26'), glyph * 0.8)
    alb = lerp(alb, lin('#34421e'), moss * 0.85)
    save('sandstone', alb, h, 0.88, 7)

def palmthatch():
    r, v, u, cid = rowsof(7, 1, False)
    frond = np.abs(np.sin((xx * 90 + fbm(2.0, seed=471) * 6) * np.pi))
    h = v * 0.5 + frond * 0.25 + fbm(1.2, seed=472, aniso=(0.05, 1)) * 0.2
    dry = lerp(lin('#6a5a30'), lin('#4a3e20'), fbm(1.4, seed=473, aniso=(0.08, 1)))
    dry = lerp(dry, lin('#3a4420'), ss(0.6, 0.8, fbm(2.0, seed=474)) * 0.5)
    dry *= (0.45 + 0.6 * v * (0.6 + 0.4 * frond))[..., None]
    save('palmthatch', dry, h, 0.9, 6)

def jungleearth():
    F1, F2, ID = worley(30, seed=481, jitter=1.0)
    leaf = ss(0.08, 0.02, F1) * (ID > 0.35)
    base = fbm(2.3, seed=482)
    h = base * 0.4 + leaf * 0.3 + fbm(1.0, seed=483, lo=40) * 0.15
    soil = lerp(lin('#2a1e14'), lin('#1a140e'), base)
    lc = lerp(lin('#4a3a1c'), lin('#2e3a18'), ID[..., None][..., 0])
    alb = lerp(soil, lc, leaf)
    alb = lerp(alb, lin('#24341a'), ss(0.55, 0.8, fbm(2.0, seed=484)) * 0.7)
    save('jungleearth', alb, h, 0.8, 6)

# ---- Halflings: fieldstone cottage walls; straw thatch; gravel path ----
def fieldstone():
    F1, F2, ID = worley(10, seed=491, jitter=0.9)
    stone = ss(0.05, 0.14, F2 - F1); dome = np.clip(1 - F1 * 1.4, 0, 1) ** 0.6
    h = stone * (0.4 + 0.4 * dome) + fbm(1.4, seed=492) * 0.06
    st = lerp(lerp(lin('#7a6a56'), lin('#6a6a62'), ID), lin('#8a7a5e'), ss(0.6, 1.0, ID) * 0.5)
    st *= (0.75 + 0.35 * fbm(1.4, seed=493))[..., None]
    mortar = lerp(lin('#8a8070'), lin('#5a5246'), fbm(2.0, seed=494))
    alb = lerp(mortar, st, stone); alb = lerp(alb, lin('#3e4a26'), ss(0.7, 0.85, fbm(2.0, seed=495)) * (1 - stone) * 0.8)
    save('fieldstone', alb, h, 0.85, 7)

def thatch():
    r, v, u, cid = rowsof(5, 1, False)
    straw = fbm(0.8, seed=501, aniso=(0.04, 1), lo=8)
    h = v * 0.45 + straw * 0.35 + fbm(2.0, seed=502) * 0.1
    s_ = lerp(lin('#7a6438'), lin('#5a4626'), straw); s_ = lerp(s_, lin('#3a2e1a'), ss(0.5, 0.8, fbm(2.0, seed=503)) * 0.6)
    s_ = lerp(s_, lin('#3c4422'), ss(0.65, 0.85, fbm(1.8, seed=504)) * 0.5)
    s_ *= (0.5 + 0.55 * v)[..., None]
    save('thatch', s_, h, 0.95, 6)

def gravel():
    F1, F2, ID = worley(48, seed=511, jitter=1.0)
    peb = ss(0.04, 0.2, F2 - F1)
    h = peb * 0.5 + fbm(2.0, seed=512) * 0.2
    st = lerp(lin('#6a645a'), lin('#4a4640'), ID); st = lerp(st, lin('#7a6a50'), ss(0.7, 1, ID) * 0.6)
    alb = lerp(lin('#2a2418'), st, peb); alb = lerp(alb, lin('#3a3020'), dirt_layer() * 0.4)
    save('gravel', alb, h, 0.85, 6)

# ---- Sea elves: salt-streaked pale limestone with barnacles; glazed blue tiles; sand (also deserts and beaches) ----
def seastone():
    edge, bid, fv, fu = blocks(6, 3, 521, wjit=0.0, warp_amt=3)
    bevel = ss(0.002, 0.016, edge)
    salt = ss(0.3, 0.9, fbm(2.0, seed=522, aniso=(0.08, 1))) * 0.6
    F1, _, _ = worley(36, seed=523); barn = (1 - ss(0.05, 0.14, F1)) * ss(0.5, 0.7, fbm(2.0, seed=524) + (yy % (1 / 6)) * 2)
    h = bevel * 0.5 + barn * 0.3 + fbm(1.6, seed=525) * 0.08
    st = lerp(lin('#a8a8a0'), lin('#8a8c86'), bid); st = lerp(st, lin('#c8c6bc'), salt)
    alb = lerp(lin('#2a3030'), st, bevel); alb = lerp(alb, lin('#5a5a50'), barn * 0.8)
    alb = lerp(alb, lin('#2e4440'), ss(0.65, 0.85, fbm(1.8, seed=526)) * 0.4)  # sea wrack
    save('seastone', alb, h, 0.8, 6)

def bluetile():
    r, v, u, cid = rowsof(10, 8)
    prof = np.sin(u * np.pi) ** 0.6; lip = ss(0.0, 0.85, v)
    h = prof * 0.45 + lip * 0.35 + fbm(1.2, seed=531) * 0.06
    var = ((r * 31 + cid * 17) % 13) / 13.0
    t = lerp(lin('#1e3a5a'), lin('#2a4a6e'), var + 0 * xx); t *= (0.45 + 0.6 * prof * (0.4 + 0.6 * lip))[..., None]
    t = lerp(t, lin('#c8ccc4'), ss(0.65, 0.85, fbm(2.0, seed=532)) * 0.3)  # salt crust
    save('bluetile', t, h, 0.35 + 0.3 * (1 - prof), 7)

def sand():
    dunes = np.sin((yy * 22 + fbm(2.6, seed=541) * 4) * np.pi * 2) * 0.5 + 0.5
    grain = fbm(0.5, seed=542, lo=100)
    h = dunes * 0.35 + grain * 0.2 + fbm(2.6, seed=543) * 0.3
    alb = lerp(lin('#8a7450'), lin('#6e5a3c'), fbm(2.2, seed=544)); alb *= (0.85 + 0.25 * dunes + 0.1 * grain)[..., None]
    alb = lerp(alb, lin('#4a3c28'), ss(0.7, 0.9, fbm(1.2, seed=545, lo=30)) * 0.5)
    save('sand', alb, h, 0.92, 4)

# ---- Ashari: sun-baked adobe; striped canvas awnings; herringbone brick paving ----
def adobe():
    base = fbm(2.4, seed=551)
    crack = 1 - ss(0.0, 0.01, worley(12, seed=552)[1] - worley(12, seed=552)[0])
    bare = ss(0.66, 0.72, warp(fbm(2.0, seed=553), 30, seed=554))
    edge, bid, fv, fu = blocks(12, 6, 555, warp_amt=3)
    brick = ss(0.002, 0.008, edge)
    h = base * 0.3 - crack * 0.2 + bare * (brick * 0.3 - 0.2)
    pl = lerp(lin('#9a7a54'), lin('#7a5e40'), base)
    br = lerp(lin('#6a4a30'), lin('#5a3e28'), bid)
    alb = lerp(pl, lerp(lin('#2a1c12'), br, brick), bare); alb = lerp(alb, lin('#3a2a1a'), crack * 0.6)
    alb = lerp(alb, lin('#3a2a1e'), ss(0.4, 1.0, fbm(2.0, seed=556, aniso=(0.1, 1))) * 0.3)
    save('adobe', alb, h, 0.92, 6)

def canvas():
    weave = (np.sin(xx * np.pi * 400) * np.sin(yy * np.pi * 400)) * 0.5 + 0.5
    stripe = (np.floor(xx * 8) % 2)
    fold = np.sin(xx * np.pi * 8) ** 2
    h = weave * 0.15 + fold * 0.4 + fbm(2.0, seed=561) * 0.1
    c1 = lerp(lin('#7a6a50'), lin('#5e2a3a'), stripe[..., None][..., 0] + 0 * xx)
    c1 *= (0.6 + 0.4 * fold)[..., None]; c1 = lerp(c1, lin('#2a2018'), dirt_layer() * 0.45)
    save('canvas', c1, h, 0.92, 4)

def brickpave():
    # herringbone: alternate the direction of the bricks in a checker of squares
    s = 16; cx = np.floor(xx * s); cy = np.floor(yy * s); fx = (xx * s) % 1; fy = (yy * s) % 1
    flip = (cx + cy) % 2 == 0
    a = np.where(flip, fx, fy); b = np.where(flip, fy, fx)
    e = np.minimum(np.minimum(a, 1 - a), np.minimum((b * 2) % 1, 1 - (b * 2) % 1) * 0.5)
    brick = ss(0.02, 0.06, e); bid = ((cx * 13 + cy * 7 + np.floor(b * 2)) % 9) / 9
    h = brick * 0.5 + fbm(1.6, seed=571) * 0.1
    br = lerp(lin('#7a4a30'), lin('#5a3422'), bid + 0 * xx); br *= (0.8 + 0.3 * fbm(1.4, seed=572))[..., None]
    alb = lerp(lin('#3a3024'), br, brick); alb = lerp(alb, lin('#6a5a40'), dirt_layer() * 0.4)
    save('brickpave', alb, h, 0.85, 6)

# ---- the Barrowed: lichened crypt stone; lead roofing; grave earth (also the blightmoor) ----
def cryptstone():
    edge, bid, fv, fu = blocks(5, 2, 581, wjit=0.5, warp_amt=10)
    bevel = ss(0.003, 0.03, edge)
    lichen = ss(0.6, 0.75, fbm(1.2, seed=582, lo=10)) * bevel
    chip = ss(0.75, 0.85, fbm(1.8, seed=583))
    h = bevel * (0.5 + 0.2 * fbm(2.2, seed=584)) - chip * 0.25
    st = lerp(lin('#3e3e3a'), lin('#2c2c2a'), bid); st *= (0.8 + 0.3 * fbm(1.5, seed=585))[..., None]
    alb = lerp(lin('#0e0e0c'), st, bevel); alb = lerp(alb, lin('#5a6248'), lichen * 0.8)
    alb = lerp(alb, lin('#1a1c16'), chip * 0.5); alb = lerp(alb, lin('#1a2016'), ss(0.4, 1, fbm(2.0, seed=586, aniso=(0.1, 1))) * 0.4)
    save('cryptstone', alb, h, 0.88, 8)

def lead():
    seam = (xx * 5) % 1; seamd = np.minimum(seam, 1 - seam)
    roll = 1 - ss(0.0, 0.04, seamd)
    h = roll * 0.6 + fbm(2.4, seed=591) * 0.1 + ss(0.7, 0.9, fbm(1.6, seed=592)) * 0.05
    m_ = lerp(lin('#4a4e50'), lin('#34383a'), fbm(2.0, seed=593)); m_ = lerp(m_, lin('#8a9690'), ss(0.6, 0.85, fbm(1.6, seed=594)) * 0.5)  # white oxide
    m_ = lerp(m_, lin('#1a1c1c'), ss(0.4, 1, fbm(2.0, seed=595, aniso=(1, 0.1))) * 0.3)
    m_ *= (0.75 + 0.35 * roll)[..., None]
    save('lead', m_, h, 0.6, 5)
    np.save('/tmp/metal_lead.npy', np.full((N, N), 0.45, np.float32))

def blight():
    base = fbm(2.4, seed=601); F1, F2, ID = worley(22, seed=602)
    bone = (1 - ss(0.03, 0.06, F1)) * (ID > 0.88)
    rot = ss(0.55, 0.8, fbm(1.6, seed=603, lo=8))
    h = base * 0.4 + bone * 0.4 + rot * 0.15
    s_ = lerp(lin('#2a2620'), lin('#1a1814'), base); s_ = lerp(s_, lin('#3a3e24'), rot * 0.6)
    s_ = lerp(s_, lin('#5a4a5a'), ss(0.75, 0.9, fbm(1.0, seed=604, lo=30)) * 0.4)  # sickly fungus
    alb = lerp(s_, lin('#9a9078'), bone)
    save('blight', alb, h, 0.88 - 0.3 * rot, 6)

# ---- the land: dry steppe grass; tundra; glacier ice; forest needles ----
def steppe():
    base = fbm(2.4, seed=611); blades = fbm(0.8, seed=612, lo=60, aniso=(0.3, 1))
    bare = ss(0.62, 0.75, warp(fbm(2.3, seed=613), 40, seed=614))
    h = blades * 0.4 * (1 - bare) + base * 0.3
    g = lerp(lin('#6a6236'), lin('#4a4a2a'), base); g = lerp(g, lin('#7a6a3a'), ss(0.5, 0.8, fbm(2.0, seed=615)) * 0.6)
    g *= (0.7 + 0.45 * blades)[..., None]
    alb = lerp(g, lin('#4a3a28'), bare)
    save('steppe', alb, h, 0.9, 6)

def tundra():
    base = fbm(2.3, seed=621); F1, F2, ID = worley(16, seed=622)
    lich = ss(0.5, 0.7, fbm(1.0, seed=623, lo=20))
    snow = ss(0.6, 0.72, warp(fbm(2.2, seed=624), 40, seed=625))
    stones = ss(0.08, 0.02, F1) * (ID > 0.7)
    h = base * 0.3 + lich * 0.15 + snow * 0.25 + stones * 0.3
    g = lerp(lin('#3e4232'), lin('#2e2e26'), base); g = lerp(g, lin('#6a6a4a'), lich * 0.5)
    g = lerp(g, lin('#4a3a2e'), ss(0.6, 0.8, fbm(2.0, seed=626)) * 0.5)
    g = lerp(g, lin('#56565a'), stones)
    alb = lerp(g, lin('#b8c0c4'), snow)
    save('tundra', alb, h, 0.88 - 0.3 * snow, 6)

def ice():
    F1, F2, ID = worley(7, seed=631, jitter=0.9)
    crack = 1 - ss(0.0, 0.012, F2 - F1)
    depth = fbm(2.0, seed=632); frost = ss(0.5, 0.75, fbm(2.4, seed=633))
    h = (1 - crack) * 0.3 + frost * 0.2 + depth * 0.1
    c1 = lerp(lin('#6a8a9a'), lin('#3a5a6e'), depth); c1 = lerp(c1, lin('#c8d6dc'), frost * 0.7)
    alb = lerp(c1, lin('#1e3240'), crack * 0.7); alb = lerp(alb, lin('#e0eaee'), crack * ss(0.6, 0.8, fbm(2.0, seed=634)) * 0.5)
    save('ice', alb, h, 0.25 + 0.5 * frost, 5)

def needles():
    base = fbm(2.3, seed=641); nd = fbm(0.6, seed=642, lo=90, aniso=(0.2, 1)); nd2 = fbm(0.6, seed=643, lo=90, aniso=(1, 0.2))
    F1, F2, ID = worley(20, seed=644); cone = (1 - ss(0.04, 0.07, F1)) * (ID > 0.9)
    h = base * 0.3 + np.maximum(nd, nd2) * 0.3 + cone * 0.4
    alb = lerp(lin('#4a2e1a'), lin('#2a1a10'), base); alb = lerp(alb, lin('#6a4426'), ss(0.6, 0.9, np.maximum(nd, nd2)) * 0.6)
    alb = lerp(alb, lin('#2e3a1c'), ss(0.6, 0.8, fbm(1.8, seed=645)) * 0.6); alb = lerp(alb, lin('#3a2616'), cone)
    save('needles', alb, h, 0.9, 6)

# ---- the trees: bark; pine needles; broad leaves; cactus skin ----
def bark():
    ridges = fbm(1.4, seed=651, aniso=(1, 0.06), lo=10)
    cracks = 1 - ss(0.0, 0.25, ridges)
    lich = ss(0.65, 0.8, fbm(1.6, seed=652))
    h = ridges * 0.6 + fbm(2.0, seed=653) * 0.2
    b = lerp(lin('#3a2c20'), lin('#241a12'), fbm(2.0, seed=654)); b *= (0.55 + 0.6 * ridges)[..., None]
    b = lerp(b, lin('#0e0a08'), cracks * 0.6); b = lerp(b, lin('#5a6248'), lich * 0.6)
    save('bark', b, h, 0.92, 9)

def pinefoliage():
    n1 = fbm(0.7, seed=661, lo=70, aniso=(0.25, 1)); n2 = fbm(0.7, seed=662, lo=70, aniso=(1, 0.25))
    clump = fbm(2.0, seed=663, lo=4)
    h = np.maximum(n1, n2) * 0.5 + clump * 0.5
    g = lerp(lin('#1a2a1a'), lin('#0e1a12'), clump); g *= (0.6 + 0.7 * np.maximum(n1, n2))[..., None]
    g = lerp(g, lin('#2e3e22'), ss(0.65, 0.9, clump) * 0.6)
    save('pinefoliage', g, h, 0.85, 7)

def leaves():
    F1, F2, ID = worley(26, seed=671, jitter=1.0)
    leaf = ss(0.0, 0.12, F2 - F1); vein = 1 - ss(0.0, 0.03, np.abs((xx * 26 + yy * 26) % 1 - 0.5) * 0.2 + F1 * 0.0)
    h = leaf * 0.5 + (1 - F1) * 0.3 + fbm(2.0, seed=672) * 0.1
    g = lerp(lin('#2e3e1c'), lin('#1a2612'), ID); g = lerp(g, lin('#4a4a22'), ss(0.8, 1, ID) * 0.6)
    g *= (0.45 + 0.7 * leaf * (1.2 - F1))[..., None]
    save('leaves', g, h, 0.75, 7)

def cactusskin():
    rib = np.abs(np.sin(xx * np.pi * 10)); spine = (1 - ss(0.02, 0.06, worley(30, seed=681)[0])) * ss(0.7, 0.9, rib)
    h = rib * 0.6 + spine * 0.3
    g = lerp(lin('#3a4a2a'), lin('#2a3420'), fbm(2.0, seed=682)); g *= (0.6 + 0.5 * rib)[..., None]
    g = lerp(g, lin('#b8aa88'), spine)
    save('cactusskin', g, h, 0.7, 7)

import os
ALL = [whitestone, leafroof, mossflag, obsidian, blackiron, duskpave, sandstone, palmthatch, jungleearth, fieldstone, thatch, gravel,
       seastone, bluetile, sand, adobe, canvas, brickpave, cryptstone, lead, blight, steppe, tundra, ice, needles, bark, pinefoliage, leaves, cactusskin]
for f in ALL:
    if not os.environ.get('ONLY') or f.__name__ in os.environ['ONLY'].split(','): f()

# ---- the Ardeni castle: dressed, coursed limestone, weathered and stained, moss at the joints low down ----
def keepstone():
    edge, bid, fv, fu = blocks(7, 3, 701, wjit=0.25, warp_amt=2)
    bevel = ss(0.0015, 0.012, edge)
    tool = fbm(0.7, seed=702, lo=50, aniso=(1, 0.15))   # tooling marks across each face
    chip = ss(0.8, 0.88, fbm(1.8, seed=703)) * (1 - ss(0.0, 0.02, edge))
    stain = ss(0.35, 1.0, fbm(2.0, seed=704, aniso=(0.08, 1)))
    moss = ss(0.62, 0.8, fbm(1.6, seed=705)) * (1 - bevel)
    h = bevel * 0.55 + tool * 0.06 - chip * 0.25 + fbm(2.0, seed=706) * 0.08
    st = lerp(lin('#8a8476'), lin('#726c60'), bid); st = lerp(st, lin('#9a9484'), ss(0.7, 1.0, bid) * 0.5)
    st *= (0.88 + 0.16 * tool)[..., None]
    alb = lerp(lin('#2a2620'), st, bevel)
    alb = lerp(alb, lin('#3e3a30'), chip * 0.6)
    alb = lerp(alb, lin('#4a4636'), stain * 0.35)
    alb = lerp(alb, lin('#34401e'), moss * 0.7)
    save('keepstone', alb, h, 0.82 + 0.1 * (1 - bevel), 7)
if os.environ.get('ONLY') == 'keepstone': keepstone()

# ---- the Rimeborn, second try: rough-hewn blue granite with hoarfrost in the cracks; snow-laden timber shakes; flags in packed snow ----
def froststone2():
    edge, bid, fv, fu = blocks(3, 2, 711, wjit=0.6, warp_amt=26)
    bevel = ss(0.003, 0.03, edge)
    face = fbm(2.2, seed=712); rough = fbm(1.2, seed=713, lo=20)
    frost = (1 - ss(0.0, 0.025, edge)) * 0.8 + ss(0.72, 0.88, rough) * 0.5
    frost *= ss(0.3, 0.7, fbm(1.6, seed=714))
    h = bevel * (0.45 + 0.3 * face) + rough * 0.12
    st = lerp(lin('#3a4048'), lin('#2a3038'), bid); st = lerp(st, lin('#4e565e'), ss(0.55, 0.9, face) * 0.6)
    st *= (0.8 + 0.3 * rough)[..., None]
    alb = lerp(lin('#14181c'), st, bevel)
    alb = lerp(alb, lin('#a8b8c2'), np.clip(frost, 0, 1) * 0.75)
    alb = lerp(alb, lin('#2a2e2c'), ss(0.4, 1, fbm(2.0, seed=715, aniso=(0.1, 1))) * 0.25)
    save('froststone', alb, h, 0.85 - 0.25 * np.clip(frost, 0, 1), 8)

def iceroof2():
    edge, bid, fv, fu = blocks(9, 7, 721, stagger=0.5, wjit=0.3, warp_amt=3)
    lip = ss(0.0, 0.9, fv); gap = 1 - ss(0.0, 0.006, edge)
    grain = fbm(1.0, seed=722, aniso=(0.06, 1), lo=10)
    snow = ss(0.62, 0.8, fbm(2.2, seed=723) * 0.6 + (1 - fv) * 0.4) * ss(0.45, 0.75, fbm(1.8, seed=724))
    h = lip * 0.45 + grain * 0.12 - gap * 0.3 + snow * 0.25
    wood = lerp(lin('#2e2620'), lin('#3e342a'), bid + 0 * xx); wood *= (0.55 + 0.5 * lip * (0.7 + 0.3 * grain))[..., None]
    wood = lerp(wood, lin('#4a4a42'), ss(0.6, 0.85, fbm(1.6, seed=725)) * 0.4)   # weathered grey
    alb = lerp(wood, lin('#0e0c0a'), gap)
    alb = lerp(alb, lin('#aab4ba'), snow * 0.7)
    save('iceroof', alb, h, 0.85 - 0.2 * snow, 7)

def frostflag():
    F1, F2, ID = worley(6, seed=731, jitter=0.75)
    edge = F2 - F1; slab = ss(0.03, 0.08, edge)
    drift = ss(0.55, 0.75, fbm(2.2, seed=732))
    h = slab * 0.45 + fbm(2.0, seed=733) * 0.1 + (1 - slab) * 0.2
    st = lerp(lin('#4a5056'), lin('#363c42'), ID); st *= (0.85 + 0.25 * fbm(1.4, seed=734))[..., None]
    snow = lerp(lin('#7a848a'), lin('#5e686e'), fbm(1.6, seed=735))
    alb = lerp(snow, st, slab * (1 - drift * 0.85))
    save('frostflag', alb, h, 0.8, 6)
if os.environ.get('ONLY') == 'rime2': froststone2(); iceroof2(); frostflag()
