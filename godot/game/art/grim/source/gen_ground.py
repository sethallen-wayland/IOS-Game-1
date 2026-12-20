import sys
sys.argv = ['x', sys.argv[1]]
exec(open('/home/user/texgen/gen_lib.py').read())

def turf():
    base = fbm(2.4, seed=101)
    blades = fbm(1.0, seed=102, lo=60)
    straw = ss(0.55, 0.8, fbm(2.0, seed=103))
    bare = ss(0.6, 0.75, warp(fbm(2.3, seed=104), 40, seed=105))
    clump = ss(0.4, 0.9, fbm(1.6, seed=106, lo=10))
    h = clump * 0.5 + blades * 0.35 * (1 - bare) + base * 0.3
    grass = lerp(lin('#4a5236'), lin('#2f3824'), base)
    grass = lerp(grass, lin('#6e6640'), straw * 0.7)
    grass *= (0.75 + 0.45 * blades)[..., None]
    soil = lerp(lin('#3a2e22'), lin('#2a2219'), fbm(1.5, seed=107))
    alb = lerp(grass, soil, bare)
    alb = lerp(alb, lin('#1e1a14'), dirt_layer() * 0.35)
    rough = 0.85 + 0.1 * bare - 0.05 * blades
    save('turf', alb, h, rough, 6)

def rock():
    strata = fbm(2.0, seed=111, aniso=(1.0, 0.12))
    F1, F2, ID = worley(6, seed=112, jitter=1.0)
    cracks = 1 - ss(0.0, 0.025, F2 - F1)
    big = fbm(2.8, seed=113)
    h = big * 0.6 + strata * 0.3 + fbm(1.2, seed=114) * 0.15 - cracks * 0.35
    alb = lerp(lin('#5a5852'), lin('#38363a'), big)
    alb = lerp(alb, lin('#4e463c'), strata * 0.5)
    alb *= (0.8 + 0.3 * fbm(1.2, seed=115))[..., None]
    alb = lerp(alb, lin('#4a4c34'), ss(0.65, 0.8, fbm(1.8, seed=116)) * 0.5)  # lichen
    alb = lerp(alb, lin('#1a1816'), cracks * 0.8)
    alb = lerp(alb, lin('#2a2520'), dirt_layer() * 0.3)
    rough = 0.8 + 0.1 * cracks - 0.1 * big * 0.5
    save('rock', alb, h, rough, 8)

def dirt():
    F1, F2, _ = worley(12, seed=121)
    cr = 1 - ss(0.0, 0.03, warp(F2 - F1, 10, seed=122))
    grit = fbm(0.8, seed=123)
    base = fbm(2.4, seed=124)
    h = base * 0.4 + grit * 0.2 - cr * 0.3 + ss(0.04, 0.2, F2 - F1) * 0.2
    alb = lerp(lin('#7a6a52'), lin('#5a4a38'), base)
    alb *= (0.85 + 0.25 * grit)[..., None]
    alb = lerp(alb, lin('#2e261c'), cr * 0.8)
    alb = lerp(alb, lin('#3a3024'), dirt_layer() * 0.4)
    rough = 0.9 + 0.08 * grit
    save('dirt', alb, h, rough, 6)

def snow():
    base = fbm(2.8, seed=131)
    drift = fbm(2.0, seed=132, aniso=(1.0, 0.3))
    sparkle = ss(0.8, 0.95, fbm(0.5, seed=133, lo=100))
    slush = ss(0.6, 0.8, warp(fbm(2.2, seed=134), 40, seed=135))
    h = base * 0.5 + drift * 0.4 - slush * 0.2
    alb = lerp(lin('#c8ccd0'), lin('#a8aeb4'), base)
    alb = lerp(alb, lin('#6a6458'), slush * 0.7)
    alb = lerp(alb, lin('#4a4238'), dirt_layer() * 0.3)
    rough = 0.7 - 0.2 * sparkle + 0.2 * slush
    save('snow', alb, h, rough, 4)

for f in [turf, rock, dirt, snow]: f()
