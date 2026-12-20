"""The wonders' own materials: weathered marble ashlar, tarnished gilt, verdigris bronze and lichen-crusted megalith stone.
Same conventions as gen_buildings.py (1024 px maps to argv[1]; metalness to /tmp/metal_<name>.npy for pack.py)."""
import sys
sys.argv = ['x', sys.argv[1]]
exec(open('/home/user/texgen/gen_lib.py').read())
exec(open('/home/user/texgen/gen_buildings.py').read().split('# ---- Gorrakh')[0].split("exec(open('/home/user/texgen/gen_lib.py').read())")[1])


# ---- marble: big dressed blocks of veined white stone, grey with age, rain-streaked and grimed in the joints ----
def marble():
    edge, bid, fv, fu = blocks(4, 2, 901, wjit=0.35, warp_amt=3)
    bevel = ss(0.0005, 0.02, edge)
    v1 = warp(fbm(2.4, seed=902), 90, seed=903)
    vein = (1 - ss(0.0, 0.010, np.abs(v1 - 0.5))) * 0.9 + (1 - ss(0.0, 0.004, np.abs(warp(fbm(2.8, seed=904), 50, seed=905) - 0.45))) * 0.5
    chips = ss(0.72, 0.8, fbm(1.2, seed=906, lo=30)) * (1 - bevel * 0.6)
    streak = ss(0.45, 0.85, fbm(2.0, seed=907, aniso=(0.06, 1.0)))
    grime = ss(0.35, 0.9, fbm(2.2, seed=908)) * 0.5 + streak * 0.5
    h = bevel * 0.55 + fbm(1.8, seed=909) * 0.06 - chips * 0.25 - vein * 0.03
    st = lerp(lin('#c6beac'), lin('#a8a08c'), bid); st = lerp(st, lin('#6e6a62'), np.clip(vein, 0, 1) * 0.75)
    st *= (0.9 + 0.12 * fbm(1.6, seed=910))[..., None]
    st = lerp(st, lin('#5a5446'), grime * 0.75)
    st = lerp(st, lin('#9a927e'), chips * 0.6)
    alb = lerp(lin('#2a2620'), st, bevel)
    alb = lerp(alb, lin('#3a3a26'), (1 - bevel) * ss(0.55, 0.8, fbm(2.0, seed=911)) * 0.6)  # moss in the joints
    save('marble', alb, h, 0.62 + 0.18 * grime + 0.15 * (1 - bevel) - 0.1 * bevel * (1 - grime), 6)


# ---- gilt: gold leaf over beaten metal, rubbed through to dark bronze and blackened where it is never cleaned ----
def gilt():
    F1, F2, _ = worley(26, seed=921, jitter=1.0)
    facets = F1 ** 0.7
    rub = ss(0.5, 0.72, warp(fbm(2.2, seed=922), 50, seed=923))          # leaf worn away to the bronze beneath
    soot = ss(0.4, 0.85, fbm(2.0, seed=924) * 0.6 + fbm(1.0, seed=925, aniso=(0.08, 1.0)) * 0.4)
    scratch = 1 - ss(0.0, 0.004, np.abs(fbm(2.0, seed=926, aniso=(0.05, 1.0), lo=4) - 0.5))
    h = facets * 0.4 + rub * 0.05 - scratch * 0.1 + fbm(2.2, seed=927) * 0.08
    gold = lerp(lin('#b08a3a'), lin('#8a6424'), fbm(2.4, seed=928)); gold = lerp(gold, lin('#d4ae5a'), (1 - facets) * 0.35)
    bronze = lerp(lin('#5a3c1e'), lin('#3e2a16'), fbm(1.6, seed=929))
    alb = lerp(gold, bronze, rub * 0.8)
    alb = lerp(alb, lin('#1e160c'), soot * 0.55)
    alb = lerp(alb, lin('#e0c070'), scratch * 0.5)
    save('gilt', alb, h, 0.32 + 0.3 * soot + 0.15 * rub - 0.1 * scratch, 4)
    np.save('/tmp/metal_gilt.npy', np.clip(0.95 - 0.55 * soot - 0.2 * rub, 0, 1).astype(np.float32))


# ---- verdigris: cast bronze gone green, the patina running in streaks, bright metal where hands and weather rub it ----
def verdigris():
    cast = fbm(2.6, seed=941)
    pat = ss(0.35, 0.65, warp(fbm(2.0, seed=942), 60, seed=943) * 0.6 + fbm(1.2, seed=944) * 0.4)
    streak = ss(0.5, 0.85, fbm(2.0, seed=945, aniso=(0.05, 1.0)))
    crust = ss(0.6, 0.8, fbm(1.0, seed=946, lo=30))
    worn = ss(0.75, 0.9, fbm(2.0, seed=947)) * (1 - crust)
    p = np.clip(pat + streak * 0.5 + crust * 0.3 - worn, 0, 1)
    h = cast * 0.25 + crust * 0.35 + p * 0.1
    bronze = lerp(lin('#7a5428'), lin('#4e3418'), cast); bronze = lerp(bronze, lin('#b08040'), worn * 0.6)
    green = lerp(lin('#4f8a72'), lin('#2e5a4a'), fbm(1.6, seed=948)); green = lerp(green, lin('#7ab09a'), crust * 0.5)
    alb = lerp(bronze, green, p)
    alb = lerp(alb, lin('#1a1a14'), dirt_layer() * 0.3)
    save('verdigris', alb, h, 0.45 + 0.4 * p, 5)
    np.save('/tmp/metal_verdigris.npy', np.clip(0.9 * (1 - p), 0, 1).astype(np.float32))


# ---- megalith: rough-split grey stone, pitted and banded, crusted with pale and orange lichen and green moss ----
def megalith():
    F1, F2, ID = worley(5, seed=961, jitter=1.0)
    split = fbm(2.0, seed=962) * 0.6 + (F1 ** 0.5) * 0.4                      # broad facets where it was split
    band = np.sin((yy * 9 + fbm(2.0, seed=963) * 2.5) * np.pi * 2) * 0.5 + 0.5  # bedding planes
    pits = ss(0.7, 0.92, fbm(1.0, seed=964, lo=50))
    lich = ss(0.7, 0.74, warp(fbm(1.4, seed=965) * 0.6 + fbm(2.2, seed=970) * 0.4, 20, seed=966))
    lich2 = ss(0.76, 0.8, warp(fbm(1.4, seed=967) * 0.6 + fbm(2.2, seed=971) * 0.4, 20, seed=968))
    moss = ss(0.6, 0.8, fbm(2.2, seed=969)) * (1 - lich)
    h = split * 0.6 + band * 0.08 - pits * 0.2 + lich * 0.06 + moss * 0.08
    st = lerp(lin('#8c8b84'), lin('#6a6966'), split); st = lerp(st, lin('#5a564e'), band * 0.3)
    st = lerp(st, lin('#2a2a28'), pits * 0.6)
    alb = lerp(st, lin('#a8a898'), lich * 0.8)
    alb = lerp(alb, lin('#9a6a3a'), lich2 * 0.4)
    alb = lerp(alb, lin('#34421e'), moss * 0.75)
    save('megalith', alb, h, 0.88 - 0.05 * lich, 7)


for f in (marble, gilt, verdigris, megalith):
    f()
