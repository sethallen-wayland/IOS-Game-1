# A quarry: stepped cuts of pale stone, cut blocks ready to haul, and a wooden crane lifting one.
from . import _works as w
def make(kit):
    kit.box('cut1', kit.mat(w.STONE), (0.95, 0.4, 0.14), at=(-0.1, 0.56, 0))
    kit.box('cut2', kit.mat(w.DSTONE), (0.5, 0.26, 0.13), at=(-0.3, 0.64, 0.14))
    kit.box('cut3', kit.mat(w.DSTONE), (0.3, 0.4, 0.1), at=(-0.62, 0.12, 0))
    for k, (x, y, z, s) in enumerate(((0.5, -0.42, 0, 0.16), (0.66, -0.3, 0, 0.13), (0.52, -0.4, 0.13, 0.12), (-0.4, -0.52, 0, 0.14))):
        kit.box(f'block{k}', kit.mat('#dedbd2'), (s * 1.3, s, s * 0.8), at=(x, y, z))
    b = (0.48, 0.42)
    for k, (dx, dy) in enumerate(((-0.1, -0.08), (0.1, -0.08), (0, 0.12))):
        kit.rod(f'leg{k}', kit.mat(w.WOOD), (b[0] + dx, b[1] + dy, 0), (b[0], b[1], 0.5), 0.018, seg=4)
    kit.rod('rope', kit.mat(w.CREAM), (b[0], b[1], 0.5), (b[0], b[1] - 0.02, 0.19), 0.005, seg=3)
    kit.box('load', kit.mat('#dedbd2'), (0.1, 0.1, 0.09), at=(b[0], b[1] - 0.02, 0.1))
