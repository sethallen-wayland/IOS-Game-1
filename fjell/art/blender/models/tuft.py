# A tuft of grass: a dozen curving blades, white so the map can tint each tuft to its land. Far off, far(). 
import math
def make(kit):
    w = kit.mat('#ffffff'); w2 = kit.mat('#e4e4e4')
    for k in range(12):
        a = k * 2.4; r = 0.01 + (k % 3) * 0.012; h = 0.06 + 0.025 * (k % 4)
        b = (math.cos(a) * r, math.sin(a) * r, 0)
        m = (b[0] + math.cos(a) * 0.012, b[1] + math.sin(a) * 0.012, h * 0.55)
        t = (b[0] + math.cos(a) * 0.035, b[1] + math.sin(a) * 0.035, h)
        kit.rod(f'blade{k}a', w if k % 2 else w2, b, m, 0.008, seg=3, r1=0.005)
        kit.rod(f'blade{k}b', w if k % 2 else w2, m, t, 0.005, seg=3, r1=0)

def far(kit):
    w = kit.mat('#ffffff')
    for k in range(5):
        a = k * 2.4
        b = kit.cone(f'blade{k}', w, 0.02, 0.0, 0.08 + 0.02 * (k % 3), seg=3, at=(math.cos(a) * 0.03, math.sin(a) * 0.03, 0), rot=a)
        b.rotation_euler = (math.sin(a) * 0.35, -math.cos(a) * 0.35, a)
