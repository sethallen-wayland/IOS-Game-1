# A broadleaf tree (oak-like): a stout trunk that forks, under a crown of three lumpy masses, the lower ones darker.
# About 1.0 tall.
def make(kit):
    bark = kit.mat('#6e4a31')
    kit.cone('trunk', bark, 0.07, 0.045, 0.42, seg=6)
    kit.cone('limb1', bark, 0.035, 0.018, 0.22, seg=5, at=(0.03, 0, 0.36))
    o = kit.cone('limb2', bark, 0.03, 0.015, 0.2, seg=5, at=(-0.03, 0.01, 0.36))
    import math
    o.rotation_euler = (0.0, -0.5, 0.3)
    kit.blob('crown', kit.mat('#5aa843'), (0.32, 0.3, 0.27), at=(0, 0, 0.7), subdiv=1, jitter=0.14, seed=5)
    kit.blob('crown2', kit.mat('#4d9a3b'), (0.22, 0.2, 0.18), at=(0.17, 0.06, 0.56), subdiv=1, jitter=0.14, seed=6)
    kit.blob('crown3', kit.mat('#438d35'), (0.2, 0.19, 0.17), at=(-0.16, -0.05, 0.55), subdiv=1, jitter=0.14, seed=7)
    kit.blob('crown4', kit.mat('#69b64f'), (0.17, 0.16, 0.14), at=(0.02, -0.04, 0.9), subdiv=1, jitter=0.12, seed=8)
