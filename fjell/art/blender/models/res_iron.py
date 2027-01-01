# Iron: a dark rock veined with rust-red ore, and two ingots beside it.
def make(kit):
    kit.blob('rock', kit.mat('#5a5560'), (0.18, 0.15, 0.13), at=(0, 0, 0.04), jitter=0.25, seed=7)
    kit.blob('oreA', kit.mat('#b5552f'), (0.06, 0.05, 0.05), at=(0.07, -0.06, 0.12), jitter=0.3, seed=8)
    kit.blob('oreB', kit.mat('#c8643c'), (0.05, 0.05, 0.045), at=(-0.08, -0.02, 0.1), jitter=0.3, seed=9)
    kit.box('ingA', kit.mat('#737b88', rough=0.35), (0.12, 0.06, 0.04), at=(0.2, -0.14, 0))
    kit.box('ingB', kit.mat('#737b88', rough=0.35), (0.12, 0.06, 0.04), at=(0.16, -0.22, 0.04))
