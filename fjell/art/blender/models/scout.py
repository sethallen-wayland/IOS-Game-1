# Scout: light and quick, a cloak and a walking staff.
from . import _figure as f
def make(kit):
    f.base(kit)
    top = f.person(kit, hood='#6b5a3a', legs='#5a4530')
    f.pole(kit, 'staff', (0.12, -0.03, 0.04), (0.12, -0.03, top + 0.15), 0.011, kit.mat(f.WOOD))
    kit.cone('pack', kit.mat('#8a6a48'), 0.05, 0.045, 0.12, seg=6, at=(0, 0.08, top - 0.15))
