"""Renders the joint values written by tests ("film") with the exported model.
python film.py joints.json outdir size samples first last step [yaw]"""
import json
import sys
from math import radians
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'blender'))
from render import *

frames = json.loads(Path(sys.argv[1]).read_text())
out, size, n = Path(sys.argv[2]), int(sys.argv[3]), int(sys.argv[4])
a, b, step = map(int, sys.argv[5:8])
yaw = float(sys.argv[8]) if len(sys.argv) > 8 else -28
out.mkdir(parents=True, exist_ok=True)
sc = start(size, size, n, (.05, .06, .075))
sc.render.use_persistent_data = True
sc.cycles.max_bounces = 2
mats = pet_mats('ok')
obs = rig('pet', yaw=yaw, mats=mats)
root = obs['Body'].parent
rest = {k: o.location.copy() for k, o in obs.items()}
bpy.ops.mesh.primitive_plane_add(size=200)
bpy.context.object.data.materials.append(flat('floor', (.05, .065, .08)))
light((.9, 1.3, 1.5), 42, (1, .88, .72), .7, (0, 0, .25))
light((-1.2, .8, .9), 16, (.6, .75, 1), .8, (0, 0, .25))
light((.2, -.9, 1.5), 16, (.85, .92, 1), .6, (0, 0, .3))
camera((.15, 1.75, .62), (0, .02, .215), 60)
bulb = mats['Bulb'].node_tree.nodes['Principled BSDF']
KEYS = ['starving', 'hungry', 'ok', 'happy']


def unity(x, y, z):
    return Matrix.Rotation(radians(-y), 4, 'Z') @ Matrix.Rotation(radians(-x), 4, 'X') @ Matrix.Rotation(radians(-z), 4, 'Y')


for i in range(a, min(b, len(frames)), step):
    f = frames[i]
    for k, (x, y, z, up) in f['j'].items():
        obs[k].rotation_euler = unity(x, y, z).to_euler()
        obs[k].location = rest[k] + Vector((0, 0, up))
    obs['Tongue'].hide_render = not f['tongue']
    r = f['roll'] / 94
    root.rotation_euler = (Matrix.Rotation(radians(yaw), 4, 'Z') @ unity(0, 0, f['roll'])).to_euler()
    root.location = (0, 0, .125 * r)
    c = MOOD[KEYS[f['mood']]]
    bulb.inputs['Base Color'].default_value = bulb.inputs['Emission Color'].default_value = (*c, 1)
    bulb.inputs['Emission Strength'].default_value = 1.6 * f['glow']
    shoot((out / f'{i:04d}.png').resolve())
