# Settler: a villager leading a laden handcart.
from . import _figure as f
def make(kit):
    f.base(kit, r=0.24)
    f.person(kit, at=(-0.08, -0.04, 0.03), tunic=f.CLOTH, hood='#8a6a48', scale=0.95)
    wood = kit.mat('#8a6240')
    kit.box('cart', wood, (0.16, 0.2, 0.06), at=(0.1, 0.05, 0.1))
    for k, dx in enumerate((-0.09, 0.09)):
        w = kit.cone(f'wheel{k}', kit.mat('#5e3f2a'), 0.06, 0.06, 0.02, seg=10, at=(0.1 + dx, 0.05, 0.09)); w.rotation_euler = (0, 1.5708, 0)
    kit.blob('load', kit.mat('#d9c89a'), (0.08, 0.09, 0.06), at=(0.1, 0.05, 0.19), seed=3)
    kit.blob('load2', kit.team('#d0d0d0'), (0.05, 0.06, 0.04), at=(0.12, 0.1, 0.25), seed=4)
