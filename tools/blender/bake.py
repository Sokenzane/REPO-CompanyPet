"""Joins the parts, unwraps them, bakes paint + contact shading + edge wear into one atlas,
then writes assets/<name>_mesh.bin.gz (TPM1) and assets/<name>_atlas.bin.gz (TPA1)."""
import gzip
import importlib
import struct
import sys
from math import radians
from pathlib import Path
import bpy
import numpy as np
from mathutils import Matrix, Vector

ROOT = Path(__file__).resolve().parents[2]
# paint: sRGB hex, edge-wear amount, grime amount
PAINT = {
    'yellow': ('f2ae1c', .9, .8), 'amber': ('d9851a', .9, .8), 'cream': ('efe2c4', .6, .9), 'teal': ('2f9c95', 1, .8),
    'dark': ('2c2b33', .35, .3), 'rubber': ('18171c', .15, .3), 'steel': ('a9abae', .3, .7), 'brass': ('e0a63c', .4, .6),
    'red': ('d3352a', .5, .5), 'mouth': ('5a1a22', 0, .2), 'pink': ('ee7f8c', 0, .1), 'eye': ('fbf7ec', 0, 0),
    'pupil': ('0d0c10', 0, 0), 'bulb': ('ffffff', 0, 0), 'ivory': ('f6ecd2', 0, .4),
    'gRed': ('d3352a', 0, 0), 'gOrange': ('ee8a2b', 0, 0), 'gYellow': ('f2c94a', 0, 0), 'gGreen': ('4fae5a', 0, 0),
    'wood': ('a9713f', .5, .9), 'woodDark': ('7c4e2c', .5, .9), 'bag': ('d8452f', .15, .5), 'bagDark': ('7f2119', .1, .5),
    'paper': ('f7ead0', .1, .4), 'kibble': ('9a5f2e', .2, .6), 'green': ('3e9b63', .4, .5), 'gold': ('f0c04a', .3, .3),
    'lamp': ('ffe2a0', 0, 0), 'holo': ('45f0d2', 0, 0),
}


def lin(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [((x + .055) / 1.055) ** 2.4 if x > .04045 else x / 12.92 for x in c]


def paint(key, image):
    hexa, wear, grime = PAINT[key]
    m = bpy.data.materials.new(key)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    N, L = nt.nodes.new, nt.links.new
    base = lin(hexa)

    def mix(fac, a, b, mode='MIX'):
        n = N('ShaderNodeMix')
        n.data_type, n.blend_type = 'RGBA', mode
        n.clamp_factor = True
        for sock, v in ((0, fac), (6, a), (7, b)):
            if hasattr(v, 'links'):
                L(v, n.inputs[sock])
            else:
                n.inputs[sock].default_value = (*v, 1) if sock else v
        return n.outputs[2]

    def math(op, a, b=0., c=0.):
        n = N('ShaderNodeMath')
        n.operation = op
        n.use_clamp = op == 'MULTIPLY_ADD'
        for i, v in enumerate((a, b, c)):
            if hasattr(v, 'links'):
                L(v, n.inputs[i])
            else:
                n.inputs[i].default_value = v
        return n.outputs[0]

    geo = N('ShaderNodeNewGeometry')
    noise = N('ShaderNodeTexNoise')
    noise.inputs['Scale'].default_value = .035
    noise.inputs['Detail'].default_value = 7
    L(geo.outputs['Position'], noise.inputs['Vector'])
    fine = N('ShaderNodeTexNoise')
    fine.inputs['Scale'].default_value = .16
    fine.inputs['Detail'].default_value = 5
    L(geo.outputs['Position'], fine.inputs['Vector'])
    col = mix(math('MULTIPLY_ADD', noise.outputs[0], 1.6, -.4), [c * .86 for c in base], [min(1, c * 1.1) for c in base])
    if wear:
        bev = N('ShaderNodeBevel')
        bev.samples = 6
        bev.inputs['Radius'].default_value = 3.2
        dot = N('ShaderNodeVectorMath')
        dot.operation = 'DOT_PRODUCT'
        L(bev.outputs[0], dot.inputs[0])
        L(geo.outputs['Normal'], dot.inputs[1])
        edge = math('MULTIPLY_ADD', math('SUBTRACT', 1., dot.outputs['Value']), 9.)
        chips = math('MULTIPLY_ADD', fine.outputs[0], 7., -3.4)
        hi = [min(1, c * 1.35 + .05) for c in base]
        col = mix(math('MULTIPLY', edge, .55 * wear), col, hi)
        col = mix(math('MULTIPLY', math('MULTIPLY', edge, chips), wear), col, lin('6b625c'))
        spots = math('MULTIPLY_ADD', fine.outputs[0], 16., -11.2)
        col = mix(math('MULTIPLY', spots, .55 * wear), col, lin('5d4a3c'))
    if grime:
        sep = N('ShaderNodeSeparateXYZ')
        L(geo.outputs['Position'], sep.inputs[0])
        low = math('MULTIPLY_ADD', sep.outputs[2], -.0085, .85)
        dirt = math('MULTIPLY', low, math('MULTIPLY_ADD', noise.outputs[0], 2.4, -.7))
        col = mix(math('MULTIPLY', dirt, .62 * grime), col, lin('4a3a2c'))
    if key not in ('eye', 'pupil', 'bulb', 'lamp', 'holo') and not key.startswith('g') or key in ('green', 'gold'):
        ao = N('ShaderNodeAmbientOcclusion')
        ao.samples = 8
        ao.inputs['Distance'].default_value = 60
        ramp = math('MULTIPLY_ADD', ao.outputs['AO'], 1.05, .02)
        shade = mix(ramp, (.10, .085, .12), (1, 1, 1))
        col = mix(1., col, shade, 'MULTIPLY')
    em = N('ShaderNodeEmission')
    L(col, em.inputs[0])
    out = N('ShaderNodeOutputMaterial')
    L(em.outputs[0], out.inputs[0])
    t = N('ShaderNodeTexImage')
    t.image = image
    nt.nodes.active = t
    return m


def main(name, size, samples):
    mod = importlib.import_module('model' if name == 'pet' else name)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    parts = mod.build()
    image = bpy.data.images.new('atlas', size, size, alpha=False)
    mats, names = {}, list(mod.NODES)
    objs, aside = [], getattr(mod, 'ASIDE', {})
    for node, key, me in parts:
        if key not in mats:
            mats[key] = paint(key, image)
        me.transform(Matrix.Translation(aside.get(node, (0, 0, 0))))
        me.materials.clear()
        me.materials.append(mats[key])
        me.polygons.foreach_set('material_index', [0] * len(me.polygons))
        for l in list(me.uv_layers):
            me.uv_layers.remove(l)
        at = me.attributes.new('node', 'INT', 'FACE')
        at.data.foreach_set('value', [names.index(node)] * len(me.polygons))
        o = bpy.data.objects.new(node, me)
        sc.collection.objects.link(o)
        objs.append(o)
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.object
    m = o.modifiers.new('t', 'TRIANGULATE')
    m.keep_custom_normals = True
    bpy.ops.object.modifier_apply(modifier='t')
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=radians(62), island_margin=.0035, area_weight=.2)
    bpy.ops.object.mode_set(mode='OBJECT')
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = samples
    sc.cycles.use_denoising = False
    sc.render.bake.margin = 6
    bpy.ops.object.bake(type='EMIT')
    px = np.empty(size * size * 4, dtype='f4')
    image.pixels.foreach_get(px)
    rgb = (px.reshape(size, size, 4)[:, :, :3].clip(0, 1) * 255 + .5).astype('u1')
    me = o.data
    node = np.empty(len(me.polygons), dtype='i4')
    me.attributes['node'].data.foreach_get('value', node)
    uv = np.empty(len(me.loops) * 2, dtype='f4')
    me.uv_layers.active.data.foreach_get('uv', uv)
    uv = uv.reshape(-1, 2)
    blob = bytearray(b'TPM1' + struct.pack('<i', len(names)))
    total = 0
    for i, n in enumerate(names):
        parent, pivot = mod.NODES[n]
        pp = Vector(mod.NODES[parent][1]) if parent else Vector()
        rel = (Vector(pivot) - pp) * .001
        idx, verts, look = [], [], {}
        for p in me.polygons:
            if node[p.index] != i:
                continue
            ids = []
            for l in p.loop_indices:
                v = (me.vertices[me.loops[l].vertex_index].co - Vector(aside.get(n, (0, 0, 0))) - Vector(pivot)) * .001
                nn = me.corner_normals[l].vector
                d = struct.pack('<8f', v.x, v.z, v.y, nn.x, nn.z, nn.y, uv[l, 0], uv[l, 1])
                if d not in look:
                    look[d] = len(verts)
                    verts.append(d)
                ids.append(look[d])
            if len(set(ids)) < 3:
                continue
            idx += [ids[0], ids[2], ids[1]]
        total += len(idx) // 3
        for s in (n, parent or ''):
            blob += struct.pack('<i', len(s)) + s.encode()
        blob += struct.pack('<3f', rel.x, rel.z, rel.y) + struct.pack('<ii', len(verts), len(idx)) + b''.join(verts) + np.asarray(idx, '<i4').tobytes()
        print(n, len(idx) // 3)
    print('TOTAL', total)
    out = ROOT / 'assets'
    (out / f'{name}_mesh.bin.gz').write_bytes(gzip.compress(bytes(blob), mtime=0))
    (out / f'{name}_atlas.bin.gz').write_bytes(gzip.compress(b'TPA1' + struct.pack('<i', size) + rgb.tobytes(), mtime=0))


if __name__ == '__main__':
    main(sys.argv[1], int(sys.argv[2]), int(sys.argv[3]))
