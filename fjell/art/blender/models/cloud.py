# Cloud over the unknown: three soft, pale masses. About 2 across before the map scales it.
def make(kit):
    c = kit.mat('#dde6eb', rough=0.95); t = kit.mat('#f1f5f8', rough=0.95)
    kit.blob('main', t, (1.0, 0.9, 0.5), at=(0, 0, 0.22), subdiv=2, jitter=0.1, seed=21)
    kit.blob('side', c, (0.6, 0.55, 0.34), at=(0.6, 0.3, 0.12), subdiv=1, jitter=0.12, seed=22)
    kit.blob('side2', c, (0.55, 0.5, 0.3), at=(-0.55, -0.2, 0.1), subdiv=1, jitter=0.12, seed=23)
