import numpy as np, sys
from PIL import Image
out='/home/user/IOS-Game-1/godot/game/art/grim'
for n in sys.argv[1:]:
    a=Image.open(f'out/{n}_albedo.png').convert('RGB').resize((512,512),Image.LANCZOS)
    r=Image.open(f'out/{n}_rough.png').convert('L').resize((512,512),Image.LANCZOS)
    nm=Image.open(f'out/{n}_normal.png').convert('RGB').resize((512,512),Image.LANCZOS)
    try: m=Image.fromarray((np.load(f'/tmp/metal_{n}.npy')*255).astype(np.uint8),'L').resize((512,512))
    except FileNotFoundError: m=Image.new('L',(512,512),0)
    Image.merge('RGBA',(*a.split(),r)).save(f'{out}/{n}_ar.png',optimize=True)
    Image.merge('RGBA',(*nm.split(),m)).save(f'{out}/{n}_nm.png',optimize=True)
    print('packed',n)
