# A boulder with a smaller stone leaning on it: faceted, grey. About 0.6 across before the map scales it (to about a tenth).
def make(kit):
    kit.blob('rock', kit.mat('#868790'), (1.0, 0.8, 0.62), at=(0, 0, 0.42), subdiv=1, jitter=0.2, seed=77)
    kit.blob('stone', kit.mat('#71707a'), (0.45, 0.4, 0.32), at=(0.75, 0.35, 0.2), subdiv=1, jitter=0.22, seed=78)
