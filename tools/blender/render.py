"""Previews made from the exported files only (what the game loads).
python render.py out.png WxH samples pose view [pose ...]"""
import gzip
import struct
import sys
from math import radians, sin, cos, pi
from pathlib import Path
import bpy
import numpy as np
from mathutils import Matrix, Vector, Euler

ROOT = Path(__file__).resolve().parents[2]


def load(name):
    b = gzip.decompress((ROOT / f'assets/{name}_mesh.bin.gz').read_bytes())
    a = gzip.decompress((ROOT / f'assets/{name}_atlas.bin.gz').read_bytes())
    size = struct.unpack_from('<i', a, 4)[0]
    rgb = np.frombuffer(a, 'u1', offset=8).reshape(size, size, 3)
    p = 4
    def i32():
        nonlocal p
        p += 4
        return struct.unpack_from('<i', b, p - 4)[0]
    def s():
        nonlocal p
        n = i32()
        p += n
        return b[p - n:p].decode()
    nodes = {}
    for _ in range(i32()):
        n, par = s(), s()
        piv = struct.unpack_from('<3f', b, p); p += 12
        nv, ni = i32(), i32()
        v = np.frombuffer(b, '<f4', nv * 8, p).reshape(-1, 8); p += nv * 32
        t = np.frombuffer(b, '<i4', ni, p).reshape(-1, 3); p += ni * 4
        nodes[n] = (par, piv, v, t)
    return rgb, nodes


def swap(v):  # Unity -> Blender
    return Vector((v[0], v[2], v[1]))


def material(name, rgb, rough=.45, metal=0., emit=None):
    im = bpy.data.images.get(name + 'im')
    if not im:
        im = bpy.data.images.new(name + 'im', rgb.shape[1], rgb.shape[0], alpha=False)
        px = np.ones((*rgb.shape[:2], 4), 'f4')
        px[..., :3] = rgb / 255
        im.pixels.foreach_set(px.ravel())
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bs = m.node_tree.nodes['Principled BSDF']
    t = m.node_tree.nodes.new('ShaderNodeTexImage')
    t.image = im
    m.node_tree.links.new(t.outputs[0], bs.inputs['Base Color'])
    bs.inputs['Roughness'].default_value = rough
    bs.inputs['Metallic'].default_value = metal
    if emit:
        bs.inputs['Emission Color'].default_value = (*emit[:3], 1)
        bs.inputs['Emission Strength'].default_value = emit[3]
    return m


def rig(name, at=(0, 0, 0), yaw=0, pose=None, mats=None, hide=(), scale=1):
    """pose: node -> Euler degrees (Blender axes) or (euler, offset)."""
    pose = pose or {}
    rgb, nodes = load(name)
    obs = {}
    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    root.location = at
    root.rotation_euler = (0, 0, radians(yaw))
    root.scale = (scale,) * 3
    for n, (par, piv, v, t) in nodes.items():
        me = bpy.data.meshes.new(n)
        me.from_pydata(v[:, [0, 2, 1]].tolist(), [], t[:, [0, 2, 1]].tolist())
        uv = me.uv_layers.new()
        uv.data.foreach_set('uv', np.ascontiguousarray(v[t[:, [0, 2, 1]].ravel(), 6:8]).ravel())
        me.update()
        me.normals_split_custom_set([tuple(map(float, x)) for x in v[t[:, [0, 2, 1]].ravel()][:, [3, 5, 4]]])
        me.materials.append((mats or {}).get(n) or (mats or {}).get('*') or material(name + n, rgb))
        o = bpy.data.objects.new(n, me)
        bpy.context.scene.collection.objects.link(o)
        o.parent = obs.get(par, root)
        o.location = swap(piv)
        e = pose.get(n)
        if e:
            if len(e) == 2:
                o.location += Vector(e[1])
                e = e[0]
            o.rotation_euler = Euler([radians(a) for a in e])
        if n in hide:
            o.hide_render = True
        obs[n] = o
    return obs


def aim(o, target):
    o.rotation_euler = (Vector(target) - o.location).to_track_quat('-Z', 'Y').to_euler()


def light(p, w, col, size, target, spot=0):
    d = bpy.data.lights.new('l', 'SPOT' if spot else 'AREA')
    d.energy, d.color = w, col
    if spot:
        d.spot_size, d.spot_blend, d.shadow_soft_size = radians(spot), .8, size
    else:
        d.size = size
    o = bpy.data.objects.new('l', d)
    bpy.context.scene.collection.objects.link(o)
    o.location = p
    aim(o, target)


def flat(name, col, rough=.8):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bs = m.node_tree.nodes['Principled BSDF']
    bs.inputs['Base Color'].default_value = (*col, 1)
    bs.inputs['Roughness'].default_value = rough
    return m


def start(w, h, samples, world=(.05, .06, .075)):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = samples
    sc.cycles.use_denoising = True
    sc.cycles.max_bounces = 4
    sc.render.resolution_x, sc.render.resolution_y = w, h
    sc.render.image_settings.color_mode = 'RGB'
    sc.view_settings.view_transform = 'AgX'
    sc.view_settings.look = 'AgX - Medium High Contrast'
    sc.world = bpy.data.worlds.new('w')
    sc.world.use_nodes = True
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (*world, 1)
    return sc


def camera(p, target, lens):
    c = bpy.data.cameras.new('c')
    c.lens, c.clip_start = lens, .01
    o = bpy.data.objects.new('c', c)
    bpy.context.scene.collection.objects.link(o)
    o.location = p
    aim(o, target)
    bpy.context.scene.camera = o


def shoot(path):
    bpy.context.scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


MOOD = {'happy': (.05, .8, .12), 'ok': (1, .6, .04), 'hungry': (1, .22, .01), 'starving': (1, .015, .01)}


def pet_mats(mood):
    rgb = load('pet')[0]
    m = {'*': material('pet', rgb, .42, .1)}
    eye = material('petEye', rgb, .12)
    m['PupilL'] = m['PupilR'] = eye
    m['Bulb'] = flat('petBulb', MOOD[mood], .2)
    bs = m['Bulb'].node_tree.nodes['Principled BSDF']
    bs.inputs['Emission Color'].default_value = (*MOOD[mood], 1)
    bs.inputs['Emission Strength'].default_value = 1.6
    return m


# Blender +X rotation tips the front (+Y) up
POSES = {
    'stand': {'Skull': (3, 0, 0), 'LidL': (24, 0, 0), 'LidR': (18, 0, 0), 'Needle': (0, 0, -40)},
    'happy': {'Skull': (20, 0, 0), 'Head': (4, 9, 8), 'EarR': (0, -22, 0), 'EarL': (0, 10, 0), 'Tail': (0, 22, 0), 'Needle': (0, 0, -100),
              'LidL': (48, 0, 0), 'LidR': (48, 0, 0)},
    'starving': {'Head': (-16, 0, -6), 'Skull': (2, 0, 0), 'LidL': (-14, 0, 0), 'LidR': (-14, 0, 0), 'EarL': (0, -28, 0), 'EarR': (0, 6, 0),
                 'Tail': (48, 0, 0), 'Needle': (0, 0, 112)},
    'walk': {'Skull': (17, 0, 0), 'LidL': (24, 0, 0), 'LidR': (24, 0, 0), 'LegFL': (24, 0, 0), 'ShinFL': (-14, 0, 0), 'LegBR': (24, 0, 0), 'ShinBR': (-10, 0, 0), 'LegFR': (-22, 0, 0),
             'LegBL': (-22, 0, 0), 'ShinBL': (-12, 0, 0), 'EarR': (0, -14, 0), 'Tail': (0, -14, 0), 'Needle': (0, 0, -30)},
}

if __name__ == '__main__':
    out, wh, n = sys.argv[1], sys.argv[2], int(sys.argv[3])
    pose, mood, cam = sys.argv[4], sys.argv[5], [float(x) for x in sys.argv[6].split(',')]
    w, h = map(int, wh.split('x'))
    start(w, h, n)
    rig('pet', pose=POSES[pose], mats=pet_mats(mood), hide=() if pose == 'happy' else ('Tongue',))
    bpy.ops.mesh.primitive_plane_add(size=200)
    bpy.context.object.data.materials.append(flat('floor', (.05, .065, .08)))
    light((.9, 1.1, 1.4), 34, (1, .9, .76), .7, (0, 0, .25))
    light((-1.2, .5, .9), 14, (.6, .75, 1), .8, (0, 0, .25))
    light((-.2, -1.2, 1.1), 22, (.8, .9, 1), .6, (0, 0, .3))
    camera(cam[:3], (0, .03, .24), cam[3])
    shoot(Path(out).resolve())
