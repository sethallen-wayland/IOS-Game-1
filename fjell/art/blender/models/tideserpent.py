# Tide Serpent (Sea elves): a sea serpent rising from the waves in coils, a finned head and a crest in the realm's colour.
import math
from . import _figure as f, _beast as b
def draw(kit):
    sc = kit.mat('#2e7a8a'); sc2 = kit.mat('#1e5060'); belly = kit.mat('#b8e0d0'); foam = kit.mat('#e8f4f4')
    kit.cone('wake', foam, 0.24, 0.2, 0.015, seg=b.seg(12), at=(0, 0, 0.0))
    kit.cone('wakeband', kit.team(), 0.25, 0.24, 0.01, seg=b.seg(12), at=(0, 0, 0.0))
    n = 16 if f.HI else 8
    pts = []
    for k in range(n + 1):   # two humps out of the water behind, then the neck rising to the head
        t = k / n
        hump = max(0.0, math.sin(t * math.pi * 2.6)) * 0.1 if t < 0.72 else 0.0
        neck = max(0.0, (t - 0.68) / 0.32) ** 1.3 * 0.42
        pts.append((math.sin(t * 5.0) * 0.05, 0.24 - t * 0.42, 0.01 + hump + neck))
    for k in range(n):
        r = 0.045 - 0.012 * k / n
        f.pole(kit, f'coil{k}', pts[k], pts[k + 1], r, sc, r * 0.95)
    top = pts[-1]
    b.head(kit, 'h', (top[0], top[1] - 0.03, top[2] + 0.02), (0.045, 0.06, 0.04), sc2, snout=(0.03, 0.045, 0.02), eyes='#f0f060', glow=1.2, seed=5)
    for k, s in enumerate((-1, 1)):
        kit.cone(f'fin{k}', kit.team(), 0.03, 0, 0.07, seg=3, at=(top[0] + s * 0.04, top[1] + 0.01, top[2] + 0.03)).rotation_euler = (0.6, s * 0.9, 0)
    for k in range(2, n, 2 if f.HI else 3):
        kit.cone(f'crest{k}', kit.team(), 0.018, 0, 0.04, seg=3, at=(pts[k][0], pts[k][1], pts[k][2] + 0.035))
    for k in range(0, n, 4):
        if pts[k][2] < 0.06: kit.blob(f'splash{k}', foam, (0.05, 0.05, 0.015), at=(pts[k][0], pts[k][1], 0.025), subdiv=1, jitter=0.2, seed=k)
def _detail(kit):
    """Close up: whiskers, a belly stripe of pale plates on the neck, barnacles on the coils and drops of spray."""
    if not f.HI: return
    import math
    belly = kit.mat('#b8e0d0'); barn = kit.mat('#d8d0c0'); foam = kit.mat('#f4fafa')
    n = 16
    pts = []
    for k in range(n + 1):
        t = k / n
        hump = max(0.0, math.sin(t * math.pi * 2.6)) * 0.1 if t < 0.72 else 0.0
        neck = max(0.0, (t - 0.68) / 0.32) ** 1.3 * 0.42
        pts.append((math.sin(t * 5.0) * 0.05, 0.24 - t * 0.42, 0.01 + hump + neck))
    for k in range(11, n): kit.blob(f'plate{k}', belly, (0.025, 0.012, 0.018), at=(pts[k][0], pts[k][1] - 0.035, pts[k][2]), subdiv=1, jitter=0)
    for k in (2, 5, 8): kit.blob(f'barn{k}', barn, (0.012, 0.012, 0.008), at=(pts[k][0] + 0.02, pts[k][1], pts[k][2] + 0.03), subdiv=1, jitter=0.2, seed=k)
    top = pts[-1]
    for k, s in enumerate((-1, 1)): f.pole(kit, f'whisker{k}', (top[0] + s * 0.02, top[1] - 0.09, top[2]), (top[0] + s * 0.08, top[1] - 0.12, top[2] - 0.05), 0.003, kit.mat('#1e5060'), 0.001)
    for k in range(6): kit.blob(f'spray{k}', foam, (0.008, 0.008, 0.008), at=(math.cos(k) * 0.12, math.sin(k) * 0.12 - 0.05, 0.05 + (k % 3) * 0.03), subdiv=1, jitter=0)
_draw0 = draw
def draw(kit): _draw0(kit); _detail(kit)
make, far = b.detailed(draw)
