# Builder: a worker in an apron, a hammer on the shoulder and a basket of stones.
from . import _figure as f
def make(kit):
    f.base(kit)
    top = f.person(kit, tunic='#a88a5a', legs='#5a4530')
    kit.cone('apron', kit.team(), 0.088, 0.06, 0.16, seg=7, at=(0, -0.01, 0.15))
    f.pole(kit, 'handle', (0.11, -0.02, top - 0.1), (0.14, 0.04, top + 0.1), 0.012, kit.mat(f.WOOD))
    kit.box('head', kit.mat(f.DSTEEL), (0.07, 0.035, 0.035), at=(0.14, 0.04, top + 0.09))
    kit.cone('basket', kit.mat('#a07a4a'), 0.06, 0.07, 0.07, seg=8, at=(-0.13, -0.02, 0.03))
