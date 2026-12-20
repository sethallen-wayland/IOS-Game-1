"""Procedural, tileable, grim-realistic PBR texture set for the Gorrakh (orcs).
Outputs <mat>_albedo.png, <mat>_normal.png (OpenGL/Godot +Y), <mat>_rough.png, <mat>_height.png
"""
import numpy as np, os, sys
from PIL import Image

N = 1024
OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
R = np.random.default_rng(7)
yy, xx = np.mgrid[0:N, 0:N].astype(np.float32) / N  # 0..1


def fbm(beta=2.0, lo=1, hi=None, seed=None, aniso=(1.0, 1.0)):
    """Tileable fractal noise by spectral synthesis, normalised to 0..1."""
    rng = np.random.default_rng(seed) if seed is not None else R
    fx = np.fft.fftfreq(N)[None, :] * N * aniso[0]
    fy = np.fft.fftfreq(N)[:, None] * N * aniso[1]
    f = np.sqrt(fx * fx + fy * fy)
    f[0, 0] = 1
    amp = f ** (-beta / 2 - 0.5)
    if lo: amp[f < lo] = 0
    if hi: amp[f > hi] = 0
    ph = rng.normal(size=(N, N)) + 1j * rng.normal(size=(N, N))
    n = np.real(np.fft.ifft2(amp * ph))
    return norm(n)


def norm(a):
    a = a - a.min(); return a / (a.max() + 1e-9)


def sample(img, u, v):
    """Bilinear wrap sampling; u,v in pixels."""
    x0 = np.floor(u).astype(int); y0 = np.floor(v).astype(int)
    fx = u - x0; fy = v - y0
    x0 %= N; y0 %= N; x1 = (x0 + 1) % N; y1 = (y0 + 1) % N
    return (img[y0, x0] * (1 - fx) * (1 - fy) + img[y0, x1] * fx * (1 - fy)
            + img[y1, x0] * (1 - fx) * fy + img[y1, x1] * fx * fy)


def warp(img, s=40, seed=None, beta=2.5):
    wx = (fbm(beta, seed=seed) - 0.5) * s; wy = (fbm(beta, seed=None if seed is None else seed + 1) - 0.5) * s
    X, Y = np.meshgrid(np.arange(N), np.arange(N))
    return sample(img, X + wx, Y + wy)


def worley(cells, seed=0, jitter=1.0):
    """Tileable Worley: returns F1, F2, cell id (float 0..1)."""
    rng = np.random.default_rng(seed)
    pts = (rng.random((cells, cells, 2)) - 0.5) * jitter + 0.5
    ids = rng.random((cells, cells))
    p = np.stack([xx, yy], -1) * cells
    ci = np.floor(p).astype(int)
    F1 = np.full((N, N), 9.0); F2 = np.full((N, N), 9.0); ID = np.zeros((N, N))
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            cx = ci[..., 0] + dx; cy = ci[..., 1] + dy
            wx = cx % cells; wy = cy % cells
            q = np.stack([cx + pts[wy, wx, 0], cy + pts[wy, wx, 1]], -1)
            d = np.sqrt(((p - q) ** 2).sum(-1))
            closer = d < F1
            F2 = np.where(closer, F1, np.minimum(F2, d))
            ID = np.where(closer, ids[wy, wx], ID)
            F1 = np.where(closer, d, F1)
    return F1, F2, ID


def blur(a, r):
    """Wrap box blur x3 ~ gaussian, via FFT."""
    k = np.zeros((N, N));
    g = np.exp(-(np.arange(-3 * r, 3 * r + 1) ** 2) / (2 * r * r)); g /= g.sum()
    idx = np.arange(-3 * r, 3 * r + 1) % N
    k1 = np.zeros(N); np.add.at(k1, idx, g)
    K = np.fft.fft(k1)
    a = np.real(np.fft.ifft(np.fft.fft(a, axis=1) * K[None, :], axis=1))
    return np.real(np.fft.ifft(np.fft.fft(a, axis=0) * K[:, None], axis=0))


def lerp(a, b, t):
    t = np.clip(t, 0, 1)[..., None] if np.ndim(t) else t
    return np.asarray(a) * (1 - t) + np.asarray(b) * t


def hexc(h):
    h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)


def ss(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t)


def normal_map(h, strength):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5 * strength
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5 * strength
    n = np.stack([-dx, dy, np.ones_like(h)], -1)  # OpenGL convention (+Y up)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return n


def save(name, alb, h, rough, nstr):
    def img(a, mode):
        return Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8), mode)
    img(alb ** (1 / 2.2), 'RGB').save(f'{OUT}/{name}_albedo.png')  # albedo built linear, stored sRGB
    n = normal_map(h, nstr)
    img(n * 0.5 + 0.5, 'RGB').save(f'{OUT}/{name}_normal.png')
    img(rough, 'L').save(f'{OUT}/{name}_rough.png')
    img(norm(h), 'L').save(f'{OUT}/{name}_height.png')
    np.save(f'/tmp/tex_{name}.npy', {'alb': alb.astype(np.float32), 'n': n.astype(np.float32), 'r': rough.astype(np.float32)}, allow_pickle=True)
    print('wrote', name, flush=True)


def lin(c): return hexc(c) ** 2.2


def dirt_layer():
    return ss(0.45, 0.85, fbm(2.2) * 0.7 + fbm(1.4) * 0.3)


# ---------- 1. Hide: orc skin ----------
def skin():
    base = fbm(2.6, seed=1)
    F1, F2, _ = worley(90, seed=2)
    pores = ss(0.0, 0.18, F1)  # 0 at pore
    cells = ss(0.0, 0.08, F2 - F1)  # fine crease net
    big = fbm(3.0, seed=3)
    # scars: warped ridged lines
    sc = np.abs(fbm(2.0, seed=4, aniso=(0.25, 1.0)) - 0.5)
    scars = 1 - ss(0.0, 0.012, sc); scars *= ss(0.55, 0.7, fbm(3, seed=5))
    warts = ss(0.82, 0.95, 1 - worley(28, seed=6)[0] * 1.0) * ss(0.5, 0.7, fbm(3, seed=8))
    h = big * 0.5 + pores * 0.12 + cells * 0.15 + warts * 0.45 + scars * 0.35
    c1, c2, c3 = lin('#5f6a3e'), lin('#3f4a2a'), lin('#6e5a3f')  # sallow olive, deep olive, bruise-brown
    alb = lerp(c1, c2, base); alb = lerp(alb, c3, ss(0.55, 0.8, fbm(2.8, seed=9)) * 0.6)
    alb = lerp(alb, lin('#7a4a3c'), scars * 0.8)  # pink-brown scar tissue
    alb *= (0.85 + 0.15 * pores)[..., None] * (0.9 + 0.1 * cells)[..., None]
    grime = dirt_layer(); alb = lerp(alb, lin('#2a241b'), grime * 0.55)
    rough = 0.55 + 0.2 * (1 - pores) + 0.15 * grime - 0.15 * ss(0.6, 0.9, base) - 0.15 * scars
    save('hide', alb, h, rough, 9)


# ---------- 2. Rusted, hammered iron ----------
def iron():
    F1, F2, _ = worley(22, seed=11)
    dents = F1 ** 0.8  # hammer facets
    pits = ss(0.7, 0.95, fbm(1.2, seed=12, lo=40))
    rust_m = ss(0.58, 0.78, warp(fbm(2.2, seed=13), 60, seed=14) * 0.55 + fbm(1.0, seed=15) * 0.45)
    # vertical streaks running down from rust
    streak = norm(fbm(2.0, seed=16, aniso=(0.06, 1.0)))
    streaks = ss(0.5, 0.8, streak) * ss(0.3, 0.6, blur(rust_m, 12))
    scratch = 1 - ss(0.0, 0.004, np.abs(fbm(2.0, seed=17, aniso=(0.05, 1.0), lo=4) - 0.5))
    rust_m = np.clip(rust_m + pits * 0.4, 0, 1)
    flake = fbm(1.0, seed=18)
    h = dents * 0.5 - pits * 0.4 + rust_m * (0.25 + 0.2 * flake) - scratch * 0.15
    metal = lerp(lin('#55524e'), lin('#383532'), fbm(2.5, seed=19)); metal = lerp(metal, lin('#3a2a20'), ss(0.4,0.7,fbm(1.4, seed=20))*0.35)
    metal = lerp(metal, lin('#7c7872'), scratch * 0.7)
    rust = lerp(lin('#4a2a18'), lin('#6e3e20'), flake); rust = lerp(rust, lin('#2e1a10'), pits)
    alb = lerp(metal, rust, rust_m)
    alb = lerp(alb, lin('#4a2412'), streaks * 0.6)
    alb = lerp(alb, lin('#1c1814'), dirt_layer() * 0.4)
    rough = 0.5 + 0.12*fbm(1.2, seed=10) + 0.4 * rust_m + 0.1 * streaks - 0.2 * scratch
    # metallic mask stored in albedo alpha is non-standard: write separately
    Image.fromarray(((1 - rust_m) * 255).astype(np.uint8), 'L').save(f'{OUT}/iron_metal.png')
    save('iron', alb, h, rough, 5)


# ---------- 3. Battered leather ----------
def leather():
    F1, F2, _ = worley(70, seed=21, jitter=1.0)
    grain = ss(0.0, 0.1, F2 - F1)
    wear = ss(0.55, 0.85, fbm(2.0, seed=22))
    cracks = 1 - ss(0.0, 0.03, worley(16, seed=23)[1] - worley(16, seed=23)[0])
    cracks *= ss(0.45, 0.7, fbm(2.4, seed=24))
    folds = fbm(3.2, seed=25, aniso=(1.0, 0.4))
    h = folds * 0.6 + grain * 0.15 - cracks * 0.35
    alb = lerp(lin('#3d2617'), lin('#5a3a22'), fbm(2.6, seed=26))
    alb = lerp(alb, lin('#7a5a3e'), wear * 0.7)  # scuffed pale
    alb = lerp(alb, lin('#1a120b'), cracks)
    alb *= (0.88 + 0.12 * grain)[..., None]
    alb = lerp(alb, lin('#2a1d12'), dirt_layer() * 0.5)
    rough = 0.6 - 0.25 * wear * (1 - cracks) + 0.25 * cracks + 0.1 * (1 - grain)
    save('leather', alb, h, rough, 5)


# ---------- 4. Stained sackcloth ----------
def sackcloth():
    t = 40  # threads per tile
    wx = np.sin(xx * np.pi * 2 * t); wy = np.sin(yy * np.pi * 2 * t)
    jit = (fbm(2.0, seed=31) - 0.5) * 0.6
    over = np.sin((xx + yy) * 0) + np.sign(np.sin(xx * np.pi * t) * np.sin(yy * np.pi * t))
    warp_t = np.abs(np.sin((yy + jit * 0.01) * np.pi * t))  # horizontal threads
    weft_t = np.abs(np.sin((xx + jit * 0.01) * np.pi * t))  # vertical threads
    h = np.where(over > 0, warp_t ** 0.6, weft_t ** 0.6) * 0.6 + fbm(1.0, seed=32) * 0.25
    fuzz = fbm(0.8, seed=33)
    holes = ss(0.88, 0.93, fbm(2.2, seed=34)) * ss(0.5, 0.8, fbm(2, seed=35))
    h = h * (1 - holes)
    bl = warp(fbm(1.9, seed=36), 30, seed=37) * 0.6 + fbm(2.6, seed=38) * 0.4
    blood = ss(0.66, 0.72, bl)
    blood_edge = ss(0.64, 0.67, bl) - ss(0.67, 0.72, bl)
    alb = lerp(lin('#6b5a40'), lin('#8a7552'), fuzz)
    alb *= (0.6 + 0.4 * h)[..., None]
    alb = lerp(alb, lin('#2a0c08'), blood * 0.85)
    alb = lerp(alb, lin('#24100c'), np.clip(blood_edge, 0, 1) * 0.5)
    alb = lerp(alb, lin('#2e271c'), dirt_layer() * 0.6)
    alb = lerp(alb, lin('#050404'), holes)
    rough = 0.88 + 0.08 * fuzz - 0.2 * blood
    save('sackcloth', alb, h, rough, 7)


# ---------- 5. Weathered bone (tusks, trophies) ----------
def bone():
    fib = fbm(2.0, seed=41, aniso=(0.08, 1.0))  # long grain
    porosity = ss(0.6, 0.85, fbm(1.0, seed=42, lo=30))
    cr = worley(10, seed=43); cracks = (1 - ss(0.0, 0.012, cr[1] - cr[0])) * ss(0.5, 0.75, fbm(2.2, seed=44))
    h = fib * 0.4 + fbm(3.0, seed=45) * 0.5 - porosity * 0.15 - cracks * 0.4
    alb = lerp(lin('#cfc2a0'), lin('#a8946a'), fbm(2.4, seed=46))
    alb = lerp(alb, lin('#6e5a3a'), ss(0.4, 0.9, fib) * 0.35)
    alb = lerp(alb, lin('#4a3a24'), porosity * 0.5)
    alb = lerp(alb, lin('#2a2016'), cracks)
    alb = lerp(alb, lin('#3a2e20'), dirt_layer() * 0.6)
    rough = 0.55 + 0.2 * porosity + 0.15 * dirt_layer() - 0.1 * fbm(2.0, seed=47)
    save('bone', alb, h, rough, 4)


# ---------- 6. Split, charred timber (palisades) ----------
def timber():
    planks = 4
    px = xx * planks
    pid = np.floor(px); pu = px - pid
    rng = np.random.default_rng(51); off = rng.random(planks)
    g = fbm(3.2, seed=52, aniso=(0.04, 1.0))
    fine = fbm(1.6, seed=50, aniso=(0.02, 1.0), lo=20)
    rings = np.sin((pu * 9 + g * 7 + off[pid.astype(int) % planks] * 10) * np.pi * 2)
    grain = np.clip((rings * 0.5 + 0.5) ** 3 * 0.7 + fine * 0.5, 0, 1)
    gap = ss(0.0, 0.03, np.minimum(pu, 1 - pu))
    splits = (1 - ss(0.0, 0.006, np.abs(fbm(2.0, seed=53, aniso=(0.05, 1.0), lo=3) - 0.5))) * ss(0.5, 0.7, fbm(2, seed=54))
    char = ss(0.62, 0.85, warp(fbm(2.2, seed=55), 40, seed=56) * 0.6 + (1 - yy) * 0.0 + fbm(1.5, seed=57) * 0.4)
    h = grain * 0.25 + g * 0.3 - splits * 0.4 + gap * 0.5 - (1 - gap) * 0.3 + char * fbm(0.6, seed=58) * 0.15
    wood = lerp(lin('#5a4630'), lin('#2a2016'), ss(0.2,0.8,grain))
    wood = lerp(wood, lin('#6a6052'), ss(0.5, 0.9, fbm(2.0, seed=59)) * 0.5)  # silvered weathering
    alb = lerp(wood, lin('#0e0c0b'), char * 0.9)
    alb = lerp(alb, lin('#22180f'), splits)
    alb *= (0.3 + 0.7 * gap)[..., None]
    alb = lerp(alb, lin('#26332a'), ss(0.65, 0.85, fbm(2.4, seed=60)) * 0.35 * (1 - char)[..., None][..., 0])  # damp moss stain
    rough = 0.82 + 0.1 * char - 0.1 * grain * 0.3
    save('timber', alb, h, rough, 5)


# ---------- 7. Fieldstone with mud mortar ----------
def stonewall():
    F1, F2, ID = worley(7, seed=61, jitter=0.9)
    wx = (fbm(2.2, seed=90) - 0.5) * 50; wy = (fbm(2.2, seed=91) - 0.5) * 50
    X, Y = np.meshgrid(np.arange(N), np.arange(N))
    F1, F2 = sample(F1, X + wx, Y + wy), sample(F2, X + wx, Y + wy)
    ID = ID[(Y + wy).astype(int) % N, (X + wx).astype(int) % N]
    edge = F2 - F1
    stone = ss(0.06, 0.22, edge + (fbm(1.4, seed=92) - 0.5) * 0.06)
    dome = np.clip(1 - F1 * 1.3, 0, 1) ** 0.6
    bump = fbm(2.2, seed=62)
    h = stone ** 0.5 * 0.4 + dome * stone * 0.4 + bump * 0.25 * stone + fbm(1.0, seed=63) * 0.08
    chips = ss(0.75, 0.9, fbm(1.6, seed=64)) * stone
    h -= chips * 0.1
    st = lerp(lin('#575049'), lin('#3d3a36'), ID)
    st = lerp(st, lin('#5a4a3a'), ss(0.5, 0.9, fbm(2.0, seed=65)) * 0.4)
    st *= (0.75 + 0.35 * bump)[..., None]
    lichen = ss(0.68, 0.8, fbm(1.6, seed=66)) * stone
    st = lerp(st, lin('#4a4a2c'), lichen * 0.6)
    mortar = lerp(lin('#2e261c'), lin('#3e3224'), fbm(1.2, seed=67))
    alb = lerp(mortar, st, stone)
    soot = ss(0.5, 1.0, (1 - yy) * 0 + fbm(2.6, seed=68)) * 0.0
    alb = lerp(alb, lin('#1a1612'), dirt_layer() * 0.45)
    rough = 0.78 + 0.18 * (1 - stone) - 0.08 * bump
    save('stonewall', alb, h, rough, 9)


# ---------- 8. Trampled mud with bones and puddles ----------
def mud():
    base = fbm(2.4, seed=71)
    ruts = fbm(2.2, seed=72, aniso=(1.0, 0.15))
    pebF1, pebF2, pebID = worley(16, seed=73)
    rad = 0.08 + 0.22 * ((pebID * 7.31) % 1)
    pebbles = (1 - ss(rad * 0.6, rad, warp(pebF1, 25, seed=78, beta=1.8))) * (pebID > 0.82)
    puddle = ss(0.62, 0.66, blur(base, 6) * 0.7 + ruts * 0.3)
    clods = ss(0.5, 0.8, fbm(1.6, seed=80, lo=8))
    h = base * 0.5 + ruts * 0.5 + fbm(1.0, seed=74) * 0.2 + clods * 0.25 + pebbles * 0.4
    h = np.where(puddle > 0, np.minimum(h, np.percentile(h, 30)) * puddle + h * (1 - puddle), h)
    alb = lerp(lin('#3a2e22'), lin('#241c15'), base)
    alb = lerp(alb, lin('#4a3e30'), ss(0.6, 0.9, fbm(1.2, seed=75)) * 0.5)
    alb = lerp(alb, lin('#46403a') * (0.7 + 0.5 * fbm(1.0, seed=79))[..., None], pebbles)
    alb = lerp(alb, lin('#3c2a1c') * 0.5, ss(0.6, 0.8, warp(fbm(2.6, seed=76), 30, seed=77)) * 0.4)
    alb = lerp(alb, lin('#1a1612'), puddle * 0.7)
    rough = 0.9 - 0.85 * puddle - 0.1 * pebbles
    save('mud', alb, h, rough, 10)


for f in [skin, iron, leather, sackcloth, bone, timber, stonewall, mud]:
    f()
