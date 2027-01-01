# A tuft of grass: five blades, white so the map can tint each tuft to its land.
import math
def make(kit):
    w = kit.mat('#ffffff')
    for k in range(5):
        a = k * 2.4
        b = kit.cone(f'blade{k}', w, 0.02, 0.0, 0.08 + 0.02 * (k % 3), seg=3, at=(math.cos(a) * 0.03, math.sin(a) * 0.03, 0), rot=a)
        b.rotation_euler = (math.sin(a) * 0.35, -math.cos(a) * 0.35, a)
