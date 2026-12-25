"""The ages as the game puts them together (exported files, poses of Animator.cs):
python ages_board.py out.png WxH samples Age:Mode:Mood:speed:food[:cage] ..."""
import json
import subprocess
import sys
from render import *

SHAPES = {'Baby': (.6, .8, 1.34, 1.2, .8), 'Young': (1, 1, 1, 1, 1), 'Adult': (1.42, 1.13, .9, .92, 1)}  # Rules.cs, Shape
WEAR = {'Baby': (('BabyWheels', None), ('BabyPatch', 'Skull')), 'Young': (), 'Adult': (('AdultBody', 'Body'), ('AdultHead', 'Head'), ('AdultSkull', 'Skull'))}
KEYS = ['starving', 'hungry', 'ok', 'happy']


def unity(x, y, z):
    return Matrix.Rotation(radians(-y), 4, 'Z') @ Matrix.Rotation(radians(-x), 4, 'X') @ Matrix.Rotation(radians(-z), 4, 'Y')


def dog(age, at, yaw, frame):
    size, legs, head, ears, tail = SHAPES[age]
    obs = rig('pet', at, yaw, mats=pet_mats(KEYS[frame['mood']]), hide=() if frame['tongue'] else ('Tongue',), scale=size)
    root = obs['Body'].parent
    obs['Body'].location.z += .176 * (legs - 1)
    for k, s in (('Head', head), ('EarL', ears), ('EarR', ears), ('Tail', tail), *((f'Leg{e}{s}', legs) for e in 'FB' for s in 'LR')):
        obs[k].scale = (s,) * 3
    for k, (x, y, z, up) in frame['j'].items():
        obs[k].rotation_euler = unity(x, y, z).to_euler()
        obs[k].location.z += up
    paint = {'*': material('ages', load('ages')[0], .42, .1), 'AdultLens': flat('lens', (1, .85, .5), .3)}
    bs = paint['AdultLens'].node_tree.nodes['Principled BSDF']
    bs.inputs['Emission Color'].default_value, bs.inputs['Emission Strength'].default_value = (1, .8, .4, 1), 4
    worn = rig('ages', mats=paint)
    keep = set()
    for piece, on in WEAR[age]:
        worn[piece].parent = obs[on] if on else root
        worn[piece].location = (0, 0, 0)
        keep |= {piece} | {k for k, o in worn.items() if o.parent == worn[piece]}
    for k, o in worn.items():
        o.hide_render = k not in keep


if __name__ == '__main__':
    out, wh, n = sys.argv[1], sys.argv[2], int(sys.argv[3])
    w, h = map(int, wh.split('x'))
    start(w, h, n)
    specs = [s.split(':') for s in sys.argv[4:]]
    cols = min(4, len(specs))
    for i, (age, mode, mood, speed, food, *cage) in enumerate(specs):
        subprocess.run(['dotnet', 'run', '--no-build', '--project', str(ROOT / 'tests'), '--', 'film', '/tmp/pose.json', '10', f'legs={age}', f'{mode}:{mood}:{speed}:{food}:1'], check=True)
        frame = json.loads(Path('/tmp/pose.json').read_text())[7]
        at = ((i % cols - (cols - 1) / 2) * -.95, (i // cols) * -1.3, 0)
        dog(age, (at[0], at[1], .066 * 1.4 if cage else 0), -35, frame)
        if cage:
            rig('props', at, -35, {'Door': (0, 0, 112)}, {'*': material('props', load('props')[0], .45, .05)}, ('Bag', 'Chip'), 1.4 if age == 'Adult' else 1)
    bpy.ops.mesh.primitive_plane_add(size=200)
    bpy.context.object.data.materials.append(flat('floor', (.06, .075, .09)))
    light((1.5, 2.6, 2.6), 170, (1, .88, .72), .9, (0, 0, .3))
    light((-2.4, 1.8, 1.8), 80, (.6, .76, 1), .9, (0, 0, .3))
    light((.2, -3, 2.6), 60, (.85, .92, 1), .7, (0, -.4, .3))
    rows = (len(specs) + cols - 1) // cols
    camera((0, 4.4, 1.7 if rows > 1 else 1.05), (0, -.35 * (rows - 1), .27), 42)
    shoot(Path(out).resolve())
