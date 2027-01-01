# Makes one of Meridian's models, or all of them:
#   blender -b --factory-startup --python fjell/art/blender/build.py -- <name|all> <out folder>
import sys, os, importlib
here = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, here)
import kit
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
name, out = (args + ['all', 'build/art/models'])[:2]
os.makedirs(out, exist_ok=True)
names = sorted(f[:-3] for f in os.listdir(os.path.join(here, 'models')) if f.endswith('.py') and not f.startswith('_')) if name == 'all' else [name]
# A model may also have far(kit): a plainer version the game shows when the model is too far off for fine detail to show.
for n in names:
    mod = importlib.import_module('models.' + n)
    for fn, file in (('make', n), ('far', n + '_far')):
        if not hasattr(mod, fn): continue
        kit.reset(); kit._mats.clear()
        getattr(mod, fn)(kit)
        kit.export(os.path.join(out, file + '.glb'))
        print('made', file)
