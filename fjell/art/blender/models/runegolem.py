# Rune Golem (Dwarves): a blocky stone giant, glowing runes cut into its chest and fists, a banner-coloured sash.
from . import _figure as f, _beast as b
def draw(kit):
    f.base(kit, r=0.25)
    st = kit.mat('#8a8680'); st2 = kit.mat('#6a6662'); rune = kit.mat('#60d0ff', glow=2.5)
    for k, s in enumerate((-1, 1)):
        kit.bbox(f'leg{k}', st2, (0.08, 0.09, 0.2), at=(s * 0.065, 0, 0.13))
        kit.bbox(f'foot{k}', st2, (0.09, 0.12, 0.04), at=(s * 0.065, -0.015, 0.05))
    kit.bbox('hips', st, (0.2, 0.13, 0.07), at=(0, 0, 0.26))
    kit.bbox('chest', st, (0.27, 0.17, 0.2), at=(0, 0, 0.4))
    kit.bbox('head', st, (0.09, 0.09, 0.08), at=(0, -0.03, 0.55))
    for k, s in enumerate((-1, 1)):
        kit.bbox(f'shoulder{k}', st2, (0.1, 0.12, 0.09), at=(s * 0.18, 0, 0.47))
        kit.bbox(f'arm{k}', st, (0.07, 0.08, 0.16), at=(s * 0.19, -0.01, 0.35))
        kit.bbox(f'fist{k}', st2, (0.1, 0.1, 0.09), at=(s * 0.19, -0.02, 0.23))
        kit.box(f'fistrune{k}', rune, (0.03, 0.005, 0.03), at=(s * 0.19, -0.072, 0.23))
        kit.blob(f'eye{k}', rune, (0.012, 0.006, 0.008), at=(s * 0.022, -0.078, 0.56), subdiv=1, jitter=0)
    kit.box('rune', rune, (0.07, 0.005, 0.02), at=(0, -0.087, 0.44))
    kit.box('rune2', rune, (0.015, 0.005, 0.09), at=(0, -0.087, 0.4))
    kit.box('sash', kit.team(), (0.21, 0.14, 0.03), at=(0, 0, 0.29))
    if f.HI:
        for k, (x, z) in enumerate(((-0.07, 0.36), (0.07, 0.36), (-0.06, 0.47), (0.06, 0.47))):
            kit.box(f'runedot{k}', rune, (0.015, 0.005, 0.015), at=(x, -0.087, z))
        kit.bbox('brow', st2, (0.1, 0.03, 0.02), at=(0, -0.07, 0.585))
        for k in range(4): kit.blob(f'moss{k}', kit.mat('#5a7a3a'), (0.03, 0.02, 0.012), at=((k - 1.5) * 0.06, 0.06, 0.505), subdiv=1, jitter=0.2, seed=k)
def _detail(kit):
    """Close up: cracks, chipped stone edges, rune bands on the arms and legs, a crystal in the brow, pebbles at its feet."""
    if not f.HI: return
    crack = kit.mat('#4a4642'); rune = kit.mat('#60d0ff', glow=2.5); st = kit.mat('#9a968e'); crys = kit.mat('#a0e8ff', glow=1.5)
    for k, (x, z, l) in enumerate(((-0.1, 0.42, 0.06), (0.09, 0.37, 0.05), (-0.04, 0.33, 0.04), (0.11, 0.46, 0.04))):
        kit.box(f'crack{k}', crack, (0.004, 0.005, l), at=(x, -0.087, z)).rotation_euler = (0, 0.4 if k % 2 else -0.3, 0)
    for k, s in enumerate((-1, 1)):
        kit.box(f'armband{k}', rune, (0.075, 0.085, 0.01), at=(s * 0.19, -0.01, 0.38))
        kit.box(f'legband{k}', rune, (0.085, 0.095, 0.01), at=(s * 0.065, 0, 0.15))
        for j in range(3): kit.bbox(f'chip{k}{j}', st, (0.03, 0.03, 0.025), at=(s * (0.13 - j * 0.02), 0.07, 0.47 + j * 0.02))
    kit.blob('browcrystal', crys, (0.012, 0.01, 0.016), at=(0, -0.078, 0.6), subdiv=1, jitter=0)
    for k in range(5): kit.blob(f'pebble{k}', kit.mat('#7a7670'), (0.014, 0.012, 0.008), at=(-0.12 + k * 0.06, -0.12 + (k % 2) * 0.03, 0.04), subdiv=1, jitter=0.2, seed=k)
_draw0 = draw
def draw(kit): _draw0(kit); _detail(kit)
make, far = b.detailed(draw)
