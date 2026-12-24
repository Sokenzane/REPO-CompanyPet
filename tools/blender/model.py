"""K-9, the truck dog. Millimetres, Blender axes: +Z up, +Y forward, feet on z=0.
Every part is tagged with the rig node it moves with and a paint key (see bake.py)."""
from math import sin, cos, pi, radians, copysign
import bmesh
import bpy
from mathutils import Matrix, Vector

# node -> (parent, absolute rest pivot)
NODES = {
    'Body':   (None,    (0, 0, 205)),
    'Head':   ('Body',  (0, 128, 292)),
    'Skull':  ('Head',  (0, 104, 306)),
    'LidL':   ('Skull', (-50, 216, 398)),
    'LidR':   ('Skull', (50, 216, 398)),
    'PupilL': ('Skull', (-50, 216, 398)),
    'PupilR': ('Skull', (50, 216, 398)),
    'EarL':   ('Skull', (-84, 158, 408)),
    'EarR':   ('Skull', (84, 158, 408)),
    'Tongue': ('Head',  (0, 238, 303)),
    'Tail':   ('Body',  (0, -138, 252)),
    'Bulb':   ('Tail',  (0, -174, 348)),
    'Needle': ('Body',  (0, -64, 301)),
}
for s, x in (('L', -1), ('R', 1)):
    for e, y, k in (('F', 92, -12), ('B', -88, 14)):
        NODES[f'Leg{e}{s}'] = ('Body', (x * 88, y, 176))
        NODES[f'Shin{e}{s}'] = (f'Leg{e}{s}', (x * 96, y + k, 100))

parts = []


def finish(node, paint, bm, sub=0, bevel=0, seg=2, flat=False):
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.01)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(node)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(node + '.' + paint, me)
    bpy.context.scene.collection.objects.link(o)
    if bevel:
        m = o.modifiers.new('b', 'BEVEL')
        m.width, m.segments, m.limit_method, m.angle_limit = bevel, seg, 'ANGLE', radians(38)
    if sub:
        m = o.modifiers.new('s', 'SUBSURF')
        m.levels = m.render_levels = sub
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    bpy.data.objects.remove(o, do_unlink=True)
    me.shade_flat() if flat else me.shade_smooth()
    if not flat:
        me.set_sharp_from_angle(angle=radians(42))
    parts.append((node, paint, me))
    return me


def superring(cx, cy, cz, w, h, e=2.4, n=16, axis='y', tilt=0):
    out = []
    for i in range(n):
        a = 2 * pi * (i + .5) / n
        u = copysign(abs(cos(a)) ** (2 / e), cos(a)) * w
        v = copysign(abs(sin(a)) ** (2 / e), sin(a)) * h
        p = {'y': Vector((u, v * sin(tilt), v * cos(tilt))), 'z': Vector((u, v, 0)), 'x': Vector((0, u, v))}[axis]
        out.append(p + Vector((cx, cy, cz)))
    return out


def loft(rings, cap=True):
    bm = bmesh.new()
    vs = [[bm.verts.new(p) for p in r] for r in rings]
    n = len(rings[0])
    for a, b in zip(vs, vs[1:]):
        for i in range(n):
            bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    if cap:
        for r in (vs[0], vs[-1]):
            c = bm.verts.new(sum((v.co for v in r), Vector()) / n)
            for i in range(n):
                bm.faces.new((r[i], r[(i + 1) % n], c))
    return bm


def lathe(profile, origin, direction, n=20, cap=True):
    """profile: (radius, distance along direction)."""
    q = Vector((0, 0, 1)).rotation_difference(Vector(direction).normalized())
    o = Vector(origin)
    return loft([[o + q @ Vector((r * cos(2 * pi * i / n), r * sin(2 * pi * i / n), h)) for i in range(n)] for r, h in profile], cap)


def tube(points, r, n=8, closed=False):
    pts = [Vector(p) for p in points]
    rings, up = [], None
    for i, p in enumerate(pts):
        if closed:
            t = pts[(i + 1) % len(pts)] - pts[i - 1]
        else:
            t = pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]
        t.normalize()
        up = t.orthogonal() if up is None else up - t * up.dot(t)
        up.normalize()
        w = t.cross(up)
        rr = r[i] if isinstance(r, (list, tuple)) else r
        rings.append([p + (up * cos(2 * pi * j / n) + w * sin(2 * pi * j / n)) * rr for j in range(n)])
    if closed:
        rings.append(rings[0])
    return loft(rings, not closed)


def sphere(c, r, seg=20, rings=12, scale=(1, 1, 1)):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=1)
    bmesh.ops.transform(bm, matrix=Matrix.Translation(c) @ Matrix.Diagonal((*[r * s for s in scale], 1)), verts=bm.verts)
    return bm


def box(c, d, rot=None):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    m = Matrix.Translation(c) @ (rot or Matrix()) @ Matrix.Diagonal((*d, 1))
    bmesh.ops.transform(bm, matrix=m, verts=bm.verts)
    return bm


def cut(bm, co, no, keep_above=True, fill=False):
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    r = bmesh.ops.bisect_plane(bm, geom=geom, plane_co=co, plane_no=no, clear_inner=keep_above, clear_outer=not keep_above)
    edges = [g for g in r['geom_cut'] if isinstance(g, bmesh.types.BMEdge)]
    if fill:
        return bmesh.ops.holes_fill(bm, edges=edges)['faces'] or bmesh.ops.contextual_create(bm, geom=edges)['faces']
    return edges


def applied(bm, sub):
    """Freeze a subdivided cage so that it can be cut cleanly."""
    me = finish('tmp', 'tmp', bm, sub=sub)
    parts.pop()
    out = bmesh.new()
    out.from_mesh(me)
    return out


def body():
    # (y, z, half width, half height)
    prof = [(-146, 222, 30, 32), (-139, 220, 62, 60), (-114, 214, 86, 80), (-76, 210, 92, 85), (-34, 208, 88, 81),
            (10, 208, 88, 82), (62, 212, 97, 90), (112, 218, 97, 90), (142, 224, 76, 70), (152, 226, 38, 36)]
    hull = lambda: applied(loft([superring(0, y, z, w, h, 2.7, 20) for y, z, w, h in prof]), 1)
    # painted back, cream belly, a dark gap between them
    top = hull()
    cut(top, (0, 0, 196), (0, 0, 1), True)
    bmesh.ops.solidify(top, geom=top.faces[:], thickness=-5)
    finish('Body', 'yellow', top, bevel=1.4)
    low = hull()
    cut(low, (0, 0, 189), (0, 0, 1), False)
    bmesh.ops.solidify(low, geom=low.faces[:], thickness=-5)
    finish('Body', 'cream', low, bevel=1.4)
    core = loft([superring(0, y, z, w - 7, h - 7, 2.7, 20) for y, z, w, h in prof[1:-1]])
    finish('Body', 'dark', core, sub=1)
    # waist band
    for y in (-10, 6):
        ring = superring(0, y, 208, 89.5, 82.5, 2.7, 40)
        finish('Body', 'dark', tube(ring, 5.2, 8, True))
    # neck bellows and collar
    a, b = Vector((0, 104, 262)), Vector((0, 134, 312))
    bell = []
    for i in range(9):
        t = i / 8
        bell.append((54 - 6 * t + (5 if i % 2 else 0), (b - a).length * t))
    finish('Body', 'dark', lathe(bell, a, b - a, 24), sub=0)
    ax = (b - a).normalized()
    finish('Body', 'red', lathe([(57, 10), (63, 10), (64.5, 14), (64.5, 25), (63, 29), (57, 29)], a, ax, 32), bevel=0)
    tagc = a + ax * 14 + Vector((0, 62, -20))
    finish('Body', 'brass', lathe([(20, -2.5), (21, 0), (20, 2.5)], tagc, (0, 1, .1), 20))
    finish('Body', 'brass', tube([tagc + Vector((cos(t) * 7, 0, 22 + sin(t) * 7)) for t in [2 * pi * i / 12 for i in range(12)]], 1.8, 6, True))
    # food gauge on the back, readable from above
    c = Vector((0, -64, 285))
    up = Vector((0, -.10, 1)).normalized()
    finish('Body', 'steel', lathe([(47, 0), (47, 12), (45, 15), (41, 15), (40, 11)], c, up, 32, False))
    finish('Body', 'ivory', lathe([(41, 10.5), (.5, 10.5)], c, up, 32))
    q = Vector((0, 0, 1)).rotation_difference(up)
    # needle at 0 = straight ahead (+Y); empty on the left, full on the right
    for col, a0, a1 in (('gRed', -120, -84), ('gOrange', -84, -24), ('gYellow', -24, 72), ('gGreen', 72, 120)):
        bm = bmesh.new()
        k = 10
        rows = [[bm.verts.new(c + q @ Vector((sin(radians(a0 + (a1 - a0) * i / k)) * r, cos(radians(a0 + (a1 - a0) * i / k)) * r, 11.2))) for i in range(k + 1)] for r in (24, 36)]
        for i in range(k):
            bm.faces.new((rows[0][i], rows[0][i + 1], rows[1][i + 1], rows[1][i]))
        finish('Body', col, bm, flat=True)
    # bone pictogram under the needle
    for x in (-8, 8):
        for y in (-3.4, 3.4):
            finish('Body', 'dark', lathe([(4.2, 0), (4.2, .8)], c + q @ Vector((x, -23 + y, 10.6)), up, 10))
    finish('Body', 'dark', box(c + q @ Vector((0, -23, 11)), (16, 5, .8), q.to_matrix().to_4x4()))
    finish('Needle', 'red', box(c + q @ Vector((0, 14, 14)), (3.6, 40, 2), q.to_matrix().to_4x4()), bevel=.6)
    finish('Needle', 'dark', lathe([(6.5, 11), (6.5, 16), (4, 18)], c, up, 14))
    # hip sockets
    for x in (-1, 1):
        for y in (92, -88):
            finish('Body', 'dark', lathe([(38, 0), (38, 12), (34, 16)], (x * 74, y, 176), (x, 0, 0), 22))
    # shoulder rivets
    for x in (-1, 1):
        for y in (-120, -50, 34, 122):
            w = 84 if abs(y) > 110 else 90
            finish('Body', 'steel', sphere((x * (w - (4 if abs(y) > 110 else 1) + (6 if y == 34 else 0)), y, 205), 4.2, 8, 6))
    # tail socket
    finish('Body', 'dark', lathe([(22, -8), (20, 6), (15, 10)], (0, -138, 252), (0, -.6, .6), 18))
    # patch plate, riveted on slightly crooked
    r = Matrix.Rotation(radians(8), 4, 'Y')
    label()


def label():
    cu = bpy.data.curves.new('t', 'FONT')
    try:
        cu.font = bpy.data.fonts.load('/tmp/teko.ttf')
    except RuntimeError:
        pass
    cu.body, cu.size, cu.align_x, cu.align_y = 'K-9', 74, 'CENTER', 'CENTER'
    o = bpy.data.objects.new('t', cu)
    bpy.context.scene.collection.objects.link(o)
    dg = bpy.context.evaluated_depsgraph_get()
    src = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    bpy.data.objects.remove(o, do_unlink=True)
    from mathutils.bvhtree import BVHTree
    shell = next(m for n, p, m in parts if n == 'Body' and p == 'yellow')
    tree = BVHTree.FromPolygons([v.co for v in shell.vertices], [tuple(p.vertices) for p in shell.polygons])
    for s in (-1, 1):
        bm = bmesh.new()
        bm.from_mesh(src)
        bmesh.ops.triangulate(bm, faces=bm.faces[:])
        bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if e.calc_length() > 16], cuts=1)
        for v in bm.verts:
            # reading direction: seen from the right side, forward is on the right of the viewer's left
            y, z = 52 + v.co.x * s, 234 + v.co.y
            hit = tree.ray_cast(Vector((s * 200, y, z)), Vector((-s, 0, 0)))
            v.co = hit[0] + Vector((s * .7, 0, 0)) if hit[0] else Vector((s * 96, y, z))
        finish('Body', 'dark', bm)


def head():
    prof = [(78, 338, 40, 36), (84, 338, 74, 64), (104, 338, 98, 83), (150, 338, 107, 90), (196, 336, 103, 85),
            (226, 324, 88, 70), (246, 314, 74, 58), (280, 309, 70, 54), (312, 308, 64, 50), (327, 309, 47, 37), (331, 310, 20, 16)]
    hull = lambda: applied(loft([superring(0, y, z, w, h, 2.5, 20) for y, z, w, h in prof]), 1)
    for node, paint, z, above, sgn in (('Skull', 'yellow', 306, True, 1), ('Head', 'cream', 303, False, -1)):
        bm = hull()
        faces = cut(bm, (0, 0, z), (0, 0, 1), above, True)
        bm.normal_update()
        # lip, then a cavity: something can be held in the mouth
        r = bmesh.ops.inset_region(bm, faces=faces, thickness=9, use_even_offset=False)
        for v in {v for f in faces for v in f.verts}:
            v.co.z += sgn * (24 if sgn > 0 else 13)
        inner = [f.index for f in faces]
        finish(node, paint, bm, bevel=2)
    # mouth lining
    lin = [(112, 80), (150, 88), (196, 84), (226, 70), (250, 58), (285, 54), (309, 44)]
    for node, z, s in (('Skull', 306, 1), ('Head', 303, -1)):
        bm = bmesh.new()
        rows = []
        for h, k in ((0, 1.0), (20 if s > 0 else 10, .95)):
            pts = [(-w * k, y, z + s * h) for y, w in lin] + [(w * k, y, z + s * h) for y, w in lin[::-1]]
            rows.append([bm.verts.new(p) for p in pts])
        bm.faces.new(rows[1])
        finish(node, 'mouth', bm, flat=True)
    # blunt steel teeth, one missing
    for i, (x, y) in enumerate([(-43, 288), (-24, 311), (24, 311), (43, 288), (-52, 262), (52, 262)]):
        if i != 2:
            finish('Skull', 'steel', lathe([(6.5, 6), (6, -5), (2.5, -12)], (x, y, 306), (0, 0, 1), 8))
        if i != 0:
            finish('Head', 'steel', lathe([(5.5, -6), (5, 4), (2, 9)], (x * .84, y - 5, 303), (0, 0, 1), 8))
    # nose
    finish('Skull', 'rubber', sphere((0, 325, 346), 1, 20, 12, (27, 17, 18)))
    finish('Skull', 'dark', box((0, 329, 326), (3.5, 5, 26)), bevel=1)
    # eyes: big bulging bulbs in dark sockets
    for s, side in ((-1, 'L'), (1, 'R')):
        c = Vector((s * 50, 216, 398))
        finish('Skull', 'eye', sphere(c, 42, 24, 16))
        finish('Skull', 'dark', lathe([(43, -14), (46, -10), (45, -4), (41, -4)], c, (0, .55, .83), 28, False))
        # pupil cap, a hair above the eye
        cap = sphere(c, 42.9, 24, 24)
        d = Vector((-s * .10, .985, .12)).normalized()
        bmesh.ops.rotate(cap, cent=c, matrix=Vector((0, 0, 1)).rotation_difference(d).to_matrix(), verts=cap.verts)
        bmesh.ops.delete(cap, geom=[v for v in cap.verts if (v.co - c).normalized().dot(d) < cos(radians(27))], context='VERTS')
        finish('Pupil' + side, 'pupil', cap)
        gl = sphere(c, 43.6, 24, 32)
        g = (d + Vector((.17, 0, .24))).normalized()
        bmesh.ops.rotate(gl, cent=c, matrix=Vector((0, 0, 1)).rotation_difference(g).to_matrix(), verts=gl.verts)
        bmesh.ops.delete(gl, geom=[v for v in gl.verts if (v.co - c).normalized().dot(g) < cos(radians(7.5))], context='VERTS')
        finish('Pupil' + side, 'eye', gl)
        # lid: a half shell, parked behind the eye; +X rotation brings it down
        lid = sphere(c, 45.5, 24, 16)
        cut(lid, c, Vector((0, -.42, .91)), True)
        bmesh.ops.solidify(lid, geom=lid.faces[:], thickness=2.6)
        finish('Lid' + side, 'yellow' if s > 0 else 'amber', lid, bevel=.8)
        ear(s, side)
    # antenna-less crown: a small screwed plate, slightly off centre
    finish('Skull', 'amber', box((14, 128, 427.5), (54, 44, 5), Matrix.Rotation(radians(9), 4, 'Z')), bevel=3)
    for x, y in ((-6, 113), (34, 119), (-10, 137), (31, 143)):
        finish('Skull', 'steel', sphere((x + 2, y, 430), 3, 8, 6))


def ear(s, side):
    """Sheet-metal ears. Left: a borrowed teal one, half up with a folded tip. Right: floppy."""
    b = Vector((s * 84, 158, 408))
    if s < 0:
        spine = [(0, 0, -6), (-10, -4, 26), (-22, -4, 60), (-38, 6, 86), (-52, 28, 86), (-58, 46, 66)]
        wid = [20, 34, 41, 38, 28, 9]
        paint = 'teal'
    else:
        spine = [(0, 0, -4), (22, 0, 10), (44, 2, -4), (54, 5, -40), (55, 9, -80), (51, 13, -108)]
        wid = [20, 28, 34, 37, 32, 14]
        paint = 'amber'
    rings = []
    P = [Vector(p) for p in spine]
    for i, p in enumerate(P):
        t = (P[min(i + 1, 5)] - P[max(i - 1, 0)]).normalized()
        w = Vector((.72, .69, 0)) if s < 0 else Vector((0, 1, 0))
        w = (w - t * w.dot(t)).normalized()
        n = t.cross(w)
        rings.append([b + p + w * u * wid[i] + n * v * 5.5 for u, v in ((-1, 0), (-.8, 1), (0, 1.5), (.8, 1), (1, 0), (.8, -1), (0, -.4), (-.8, -1))])
    finish('Ear' + side, paint, loft(rings), sub=1)
    finish('Ear' + side, 'steel', lathe([(10, -21), (11, -19), (11, 19), (10, 21)], b, (0, 1, 0), 14))
    finish('Skull', 'dark', box(b + Vector((-s * 8, 0, -6)), (20, 30, 18)), bevel=4)


def tongue():
    P = [(0, 238, 303), (0, 282, 307), (0, 320, 307), (0, 341, 296), (0, 349, 270), (0, 347, 250)]
    W = [22, 26, 27, 27, 25, 13]
    P = [Vector(p) for p in P]
    rings = []
    for i, p in enumerate(P):
        t = (P[min(i + 1, 5)] - P[max(i - 1, 0)]).normalized()
        n = Vector((1, 0, 0)).cross(t)
        rings.append([p + Vector((u * W[i], 0, 0)) + n * v * 5 for u, v in ((-1, 0), (-.7, 1), (0, .35), (.7, 1), (1, 0), (.7, -1), (0, -1), (-.7, -1))])
    finish('Tongue', 'pink', loft(rings), sub=1)


def tail():
    a, b = Vector((0, -138, 252)), Vector((0, -174, 348))
    ax = (b - a).normalized()
    u = ax.orthogonal().normalized()
    w = ax.cross(u)
    turns, n = 5.5, 78
    pts = []
    for i in range(n):
        t = i / (n - 1)
        r = 13 - 3 * t
        ang = 2 * pi * turns * t
        pts.append(a + ax * (4 + t * 92) + (u * cos(ang) + w * sin(ang)) * r)
    finish('Tail', 'steel', tube(pts, 3.1, 6))
    finish('Tail', 'dark', tube([a, a.lerp(b, .5), b], 3.2, 6))
    finish('Tail', 'brass', lathe([(15, -14), (16, -10), (16, -2), (14, 2)], b, ax, 18))
    finish('Bulb', 'bulb', lathe([(12, 0), (15, 5), (21, 16), (22.5, 26), (19, 37), (11, 44), (3, 46.5)], b, ax, 18))


def legs():
    for s, side in ((-1, 'L'), (1, 'R')):
        for e in 'FB':
            h = Vector(NODES[f'Leg{e}{side}'][1])
            k = Vector(NODES[f'Shin{e}{side}'][1])
            node, shin = f'Leg{e}{side}', f'Shin{e}{side}'
            paint = 'teal' if (e, side) == ('B', 'R') else 'yellow'
            # thigh: a chunky drop, wide at the hip
            fat = 1.0 if e == 'F' else 1.16
            rings = []
            for t, wx, wy in ((-.44, 12, 26), (-.36, 19, 40), (0, 23, 48), (.45, 22, 41), (.85, 19, 30), (1.12, 15, 22), (1.2, 8, 12)):
                p = h.lerp(k, t)
                rings.append(superring(p.x + s * 4, p.y, p.z, wx, wy * fat, 2.5, 14, 'z'))
            finish(node, paint, loft(rings), sub=1)
            finish(node, 'steel', lathe([(15, 20), (15, 27), (12, 30), (4, 30.5)], h + Vector((s * 3, 0, 0)), (s, 0, 0), 18))
            finish(node, 'dark', box(h + Vector((s * 33.5, 0, 0)), (1.6, 20, 4), Matrix.Rotation(radians(35 * s), 4, 'X')))
            # knee, piston, spring
            f = Vector((k.x, h.y + (6 if e == 'F' else -4), 34))
            finish(shin, 'dark', lathe([(17, -17), (19, -14), (19, 14), (17, 17)], k, (1, 0, 0), 18))
            finish(shin, 'steel', lathe([(9.5, 0), (9.5, (f - k).length)], k, f - k, 12))
            ax = (f - k).normalized()
            u = ax.orthogonal().normalized()
            w = ax.cross(u)
            L = (f - k).length
            pts = [k + ax * (12 + (L - 16) * i / 44) + (u * cos(2 * pi * 3.5 * i / 44) + w * sin(2 * pi * 3.5 * i / 44)) * 16 for i in range(45)]
            finish(shin, 'red', tube(pts, 3.4, 6))
            # paw
            c = f + Vector((0, 12, 0))
            rings = [superring(c.x, c.y + dy, z, wx, wy, 2.8, 16, 'z') for z, wx, wy, dy in
                     ((3, 33, 43, 0), (8, 39, 50, 0), (22, 39, 49, 0), (36, 31, 37, -5), (44, 18, 20, -10), (46, 8, 9, -10))]
            finish(shin, 'cream' if paint == 'yellow' else 'cream', loft(rings), sub=1)
            sole = [superring(c.x, c.y, z, wx, wy, 2.8, 16, 'z') for z, wx, wy in ((0, 34, 44), (2, 37, 48), (9, 39.6, 50.6), (11, 36, 47))]
            finish(shin, 'rubber', loft(sole))
            for dx in (-13, 13):
                finish(shin, 'dark', tube([(c.x + dx, c.y + 30, 33), (c.x + dx, c.y + 43, 27), (c.x + dx, c.y + 49.5, 15)], 2.2, 6))


def build():
    parts.clear()
    body()
    head()
    tongue()
    tail()
    legs()
    return parts
