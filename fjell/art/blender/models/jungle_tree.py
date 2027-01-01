# A jungle tree: a tall, thin, slightly bent trunk with buttress roots, and a broad, flat, dark crown over a lower one.
# About 1.1 tall.
def make(kit):
    bark = kit.mat('#7a6048')
    for k in range(4):
        import math
        a = k * math.pi / 2 + 0.4
        r = kit.cone(f'root{k}', bark, 0.05, 0.0, 0.16, seg=4, at=(math.cos(a) * 0.05, math.sin(a) * 0.05, 0))
        r.rotation_euler = (math.sin(a) * 0.5, -math.cos(a) * 0.5, 0)
    kit.cone('trunk', bark, 0.05, 0.035, 0.8, seg=6)
    kit.blob('crown', kit.mat('#2f6e34'), (0.42, 0.38, 0.16), at=(0.02, 0, 0.9), subdiv=1, jitter=0.12, seed=11)
    kit.blob('crown2', kit.mat('#3b7d3c'), (0.28, 0.26, 0.11), at=(-0.04, 0.03, 1.02), subdiv=1, jitter=0.12, seed=12)
    kit.blob('under', kit.mat('#275f2d'), (0.24, 0.22, 0.1), at=(0.12, -0.06, 0.66), subdiv=1, jitter=0.12, seed=13)
