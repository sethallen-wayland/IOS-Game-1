import sys
sys.argv = ['x', sys.argv[1]]
exec(open('/home/user/texgen/gen_lib.py').read())

_save = save
def save(n, a, h, r, s): _save(n, a, h, np.broadcast_to(np.asarray(r, np.float32), (N, N)).copy(), s)

def blocks(rows, per_row, seed, stagger=0.5, wjit=0.0, gap=0.012, warp_amt=6):
    """Tileable running-bond blocks: returns edge distance (0 at joint), block id, local v (0 top..1 bottom)."""
    rng = np.random.default_rng(seed)
    X, Y = np.meshgrid(np.arange(N), np.arange(N))
    wx = (fbm(2.2, seed=seed + 1) - 0.5) * warp_amt; wy = (fbm(2.2, seed=seed + 2) - 0.5) * warp_amt
    u = ((X + wx) / N) % 1; v = ((Y + wy) / N) % 1
    r = np.floor(v * rows).astype(int); fv = v * rows - r
    off = (r * stagger + rng.random(rows)[r % rows] * wjit) % 1
    uu = (u + off / per_row * 1.0) % 1
    c = np.floor(uu * per_row).astype(int); fu = uu * per_row - c
    edge = np.minimum(np.minimum(fu, 1 - fu) / per_row, np.minimum(fv, 1 - fv) / rows)
    bid = ((r * 131 + c * 71) % 997) / 997.0
    return edge, bid, fv, fu

# ---- Gorrakh: wattle-and-daub with bones ----
def daub():
    base = fbm(2.4, seed=201); straw = ss(0.6, 0.8, fbm(1.4, seed=202, aniso=(1, 0.2)))
    # woven wattle showing through where the daub fell away
    wat = np.abs(np.sin(xx * np.pi * 24 + fbm(2, seed=203) * 3)) * np.abs(np.sin(yy * np.pi * 12))
    bare = ss(0.62, 0.7, warp(fbm(2.2, seed=204), 40, seed=205))
    F1, F2, ID = worley(9, seed=206); bones = (1 - ss(0.05, 0.09, F1)) * (ID > 0.8)
    cr = (1 - ss(0.0, 0.015, worley(14, seed=207)[1] - worley(14, seed=207)[0])) * (1 - bare)
    h = base * 0.4 + straw * 0.1 + bare * (wat * 0.3 - 0.2) + bones * 0.5 - cr * 0.2
    alb = lerp(lin('#6a5640'), lin('#4a3c2c'), base)
    alb = lerp(alb, lin('#7a6a48'), straw * 0.5)
    alb = lerp(alb, lerp(lin('#3a2a1c'), lin('#5a4630'), wat), bare)
    alb = lerp(alb, lin('#b8aa88'), bones)
    alb = lerp(alb, lin('#221a12'), cr)
    alb = lerp(alb, lin('#1e1812'), dirt_layer() * 0.4)
    save('daub', alb, h, 0.9 - 0.2 * bones, 7)

# ---- Humans: whitewashed plaster in a timber frame; terracotta tiles; cobbles ----
def plaster():
    beamsV = np.minimum(np.abs(xx - 0.0), np.minimum(np.abs(xx - 0.5), np.abs(xx - 1.0)))
    beamsH = np.minimum(np.abs(yy - 0.0), np.minimum(np.abs(yy - 0.5), np.abs(yy - 1.0)))
    diag = np.abs(((xx % 0.5) - (yy % 0.5)))  # brace in each panel
    diag = np.where((np.floor(xx * 2) + np.floor(yy * 2)) % 2 == 0, diag, np.abs((xx % 0.5) + (yy % 0.5) - 0.5))
    beam = np.maximum.reduce([1 - ss(0.025, 0.032, beamsV), 1 - ss(0.022, 0.029, beamsH), 1 - ss(0.016, 0.022, diag)])
    grain = fbm(1.8, seed=211, aniso=(0.05, 1))
    pl = fbm(2.6, seed=212); flake = ss(0.66, 0.72, warp(fbm(2.0, seed=213), 30, seed=214))
    stain = ss(0.4, 1.0, fbm(2.0, seed=215, aniso=(0.1, 1))) * ss(0.4, 0.0, yy % 0.5)  # damp streaks under the beams
    h = beam * 0.6 + (1 - beam) * (pl * 0.2 - flake * 0.15) + beam * grain * 0.15
    plas = lerp(lin('#cfc6b2'), lin('#a89c84'), pl); plas = lerp(plas, lin('#7a6a54'), flake * 0.8)
    plas = lerp(plas, lin('#6a6450'), stain * 0.5)
    wood = lerp(lin('#3a2a1e'), lin('#24190f'), grain)
    alb = lerp(plas, wood, beam)
    alb = lerp(alb, lin('#2a2418'), dirt_layer() * 0.35)
    save('plaster', alb, h, 0.88 - 0.1 * beam, 6)

def terracotta():
    rows, cols = 10, 8
    v = (yy * rows) % 1; r = np.floor(yy * rows)
    u = (xx * cols + (r % 2) * 0.5) % 1; cid = np.floor(xx * cols + (r % 2) * 0.5)
    prof = np.sin(u * np.pi) ** 0.7  # rounded barrel tiles
    lip = ss(0.0, 0.85, v)  # each row rises toward its lower edge, overlapping the next
    h = prof * 0.5 + lip * 0.35 + fbm(1.2, seed=221) * 0.1
    var = ((r * 37 + cid * 91) % 17) / 17.0
    alb = lerp(lin('#8a3a22'), lin('#5e2a1a'), var)[...] if False else lerp(lin('#8a3a22'), lin('#5e2a1a'), var + 0 * xx)
    alb *= (0.55 + 0.45 * prof * (0.4 + 0.6 * lip))[..., None]
    moss = ss(0.6, 0.8, fbm(2.0, seed=222)) * (1 - prof) ; alb = lerp(alb, lin('#3e4426'), moss * 0.7)
    alb = lerp(alb, lin('#1e1712'), dirt_layer() * 0.35)
    save('terracotta', alb, h, 0.78, 8)

def cobbles():
    F1, F2, ID = worley(18, seed=231, jitter=0.8)
    stone = ss(0.04, 0.15, F2 - F1); dome = np.clip(1 - F1 * 1.6, 0, 1) ** 0.5
    h = stone * (0.4 + 0.4 * dome) + fbm(1.0, seed=232) * 0.06
    st = lerp(lin('#5e5a54'), lin('#3e3b38'), ID); st *= (0.8 + 0.3 * fbm(1.2, seed=233))[..., None]
    alb = lerp(lin('#2a2219'), st, stone)
    alb = lerp(alb, lin('#2e261c'), dirt_layer() * 0.5)
    save('cobbles', alb, h, 0.6 + 0.3 * (1 - stone) - 0.2 * dome * stone, 8)

# ---- Durn: dressed granite ashlar; slate; flagstone ----
def ashlar():
    edge, bid, fv, fu = blocks(6, 3, 241, wjit=0.0, warp_amt=2)
    joint = 1 - ss(0.002, 0.006, edge)
    bevel = ss(0.004, 0.02, edge)
    speck = fbm(0.6, seed=242)  # granite grain
    chip = ss(0.82, 0.9, fbm(1.6, seed=243)) * (1 - ss(0.0, 0.03, edge))
    h = bevel * 0.6 + speck * 0.08 - chip * 0.3 + fbm(2.0, seed=244) * 0.1
    g = lerp(lin('#6e6c6e'), lin('#545256'), bid[..., None][..., 0])
    g = lerp(g, lin('#8a8684'), ss(0.6, 0.9, speck) * 0.6); g = lerp(g, lin('#2e2c30'), ss(0.0, 0.25, speck) * 0.5)
    rune = 0
    alb = lerp(g, lin('#1c1a1c'), np.clip(joint + chip * 0.5, 0, 1))
    alb = lerp(alb, lin('#2a2824'), dirt_layer() * 0.3)
    save('ashlar', alb, h, 0.7 + 0.15 * joint, 7)

def slate():
    rows, cols = 9, 6
    edge, bid, fv, fu = blocks(rows, cols, 251, stagger=0.5, warp_amt=3)
    lip = ss(0.0, 0.9, fv)
    h = lip * 0.5 + fbm(1.0, seed=252, aniso=(1, 0.3)) * 0.15 - (1 - ss(0.0, 0.004, edge)) * 0.3
    s_ = lerp(lin('#3a3c44'), lin('#2a2a30'), bid); s_ *= (0.75 + 0.35 * lip)[..., None]
    s_ = lerp(s_, lin('#5a5a52'), ss(0.65, 0.85, fbm(1.8, seed=253)) * 0.5)  # lichen
    alb = lerp(s_, lin('#121214'), 1 - ss(0.0, 0.005, edge))
    save('slate', alb, h, 0.55 + 0.2 * fbm(1.5, seed=254), 7)

def flagstone():
    F1, F2, ID = worley(5, seed=261, jitter=0.7)
    edge = F2 - F1; slab = ss(0.02, 0.05, edge)
    h = slab * 0.5 + fbm(2.2, seed=262) * 0.15 * slab
    st = lerp(lin('#6a665e'), lin('#4c4a46'), ID); st *= (0.85 + 0.25 * fbm(1.4, seed=263))[..., None]
    alb = lerp(lin('#24201a'), st, slab); alb = lerp(alb, lin('#2a261e'), dirt_layer() * 0.35)
    save('flagstone', alb, h, 0.75, 6)

# ---- Rimeborn: frost-rimed megalith stone; ice-crusted roof; packed snow is the ground's ----
def froststone():
    edge, bid, fv, fu = blocks(4, 2, 271, wjit=0.6, warp_amt=18)
    stone = ss(0.003, 0.018, edge)
    frost = ss(0.55, 0.75, fbm(1.2, seed=272) * 0.6 + (1 - fv) * 0.4) * stone
    crys = ss(0.75, 0.9, fbm(0.6, seed=273, lo=60))
    h = stone * (0.5 + 0.2 * fbm(2.4, seed=274)) + frost * 0.15 + crys * frost * 0.1
    st = lerp(lin('#4a525a'), lin('#353a42'), bid); st *= (0.8 + 0.3 * fbm(1.5, seed=275))[..., None]
    alb = lerp(lin('#1a1e24'), st, stone)
    alb = lerp(alb, lin('#b4c4cc'), frost * 0.75); alb = lerp(alb, lin('#dfe8ee'), crys * frost)
    save('froststone', alb, h, 0.8 - 0.35 * frost, 8)

def iceroof():
    rows = 6
    v = (yy * rows) % 1; r = np.floor(yy * rows)
    planks = (xx * 14 + (r % 2) * 0.5) % 1
    board = ss(0.0, 0.08, np.minimum(planks, 1 - planks))
    snow = ss(0.4, 0.7, fbm(2.6, seed=281) * 0.6 + (1 - v) * 0.5)
    icicle = ss(0.85, 1.0, v) * ss(0.4, 0.7, np.abs(np.sin(xx * np.pi * 70 + fbm(2, seed=282) * 4)))
    h = board * 0.3 + v * 0.3 + snow * 0.35 - icicle * 0.1
    wood = lerp(lin('#3a3028'), lin('#26201a'), fbm(1.6, seed=283, aniso=(0.05, 1)))
    wood *= (0.5 + 0.5 * board)[..., None]
    alb = lerp(wood, lin('#c8d2d8'), snow); alb = lerp(alb, lin('#8fb0c0'), icicle * 0.8)
    save('iceroof', alb, h, 0.75 - 0.5 * icicle - 0.15 * snow, 6)

# ---- Drakkull: black basalt with ember seams; dragon-scale clay tiles; ash ----
def basalt():
    F1, F2, ID = worley(8, seed=291, jitter=0.5)  # columnar joints
    col = ss(0.02, 0.06, F2 - F1)
    seams = 1 - ss(0.0, 0.02, F2 - F1)
    vesic = ss(0.78, 0.9, fbm(0.8, seed=292, lo=40))
    h = col * (0.5 + 0.3 * fbm(2.2, seed=293)) - vesic * 0.12
    st = lerp(lin('#26242a'), lin('#1a181c'), ID); st *= (0.85 + 0.3 * fbm(1.2, seed=294))[..., None]
    alb = lerp(st, lin('#0c0a0a'), vesic * 0.6)
    ember = seams * ss(0.45, 0.65, fbm(2.0, seed=295))
    alb = lerp(alb, lin('#b8461a'), ember)  # cooling lava in the joints
    alb = lerp(alb, lin('#0a0808'), seams * (1 - ember) * 0.8)
    save('basalt', alb, h, 0.7 - 0.2 * col * 0.5, 8)

def scaletile():
    rows, cols = 12, 9
    r = np.floor(yy * rows); v = (yy * rows) % 1
    u = (xx * cols + (r % 2) * 0.5) % 1; cid = np.floor(xx * cols + (r % 2) * 0.5)
    # pointed scale: inside where |u-0.5| < (1-v)*0.55 shaped to a point at the bottom
    d = np.abs(u - 0.5) * 2; shape = (1 - v) ** 0.6
    inside = ss(0.05, 0.0, d - shape)
    h = inside * (0.4 + 0.4 * v) + fbm(1.0, seed=301) * 0.08
    var = ((r * 53 + cid * 29) % 13) / 13.0
    tile = lerp(lin('#6a1e14'), lin('#3e120c'), var + 0 * xx)
    tile *= (0.5 + 0.6 * v * inside)[..., None]
    alb = lerp(lin('#140c0a'), tile, np.clip(inside + 0.2, 0, 1))
    alb = lerp(alb, lin('#1a1412'), ss(0.55, 0.8, fbm(2.2, seed=302)) * 0.5)  # soot
    save('scaletile', alb, h, 0.55 + 0.25 * (1 - inside), 8)

def ash():
    base = fbm(2.4, seed=311); cinder = ss(0.6, 0.75, fbm(1.2, seed=312, lo=12))
    ember = ss(0.8, 0.88, fbm(1.2, seed=313, lo=12))
    h = base * 0.5 + cinder * 0.3 + fbm(1.2, seed=314) * 0.2
    alb = lerp(lin('#4a4644'), lin('#2a2826'), base); alb = lerp(alb, lin('#141210'), cinder)
    alb = lerp(alb, lin('#8a3a14'), ember)
    save('ash', alb, h, 0.92, 5)

import os
for f in [daub, plaster, terracotta, cobbles, ashlar, slate, flagstone, froststone, iceroof, basalt, scaletile, ash]:
    if not os.environ.get('ONLY') or f.__name__ in os.environ['ONLY'].split(','): f()
