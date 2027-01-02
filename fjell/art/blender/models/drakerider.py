# Drake Rider (Drakkull): a rider on a red drake in flight, hovering over its base.
from . import _figure as f, _beast as b, skyrider as sk
def draw(kit):
    f.look('drakkull')   # only this race trains it, so it is always in their look
    f.base(kit, r=0.24)
    z = 0.28
    b.hover_pole(kit, z - 0.06)
    sk.wyrm(kit, 'drakkull', z)
    kit.box('saddle', kit.team('#d0d0d0'), (0.08, 0.09, 0.02), at=(0, 0.03, z + 0.065))
    sk.rider(kit, z + 0.075)
make, far = b.detailed(draw)
