"""The dog's things: travel cage, kibble bag, memory chip. Same units and axes as model.py."""
from math import sin, cos, pi, radians
import bmesh
import bpy
from mathutils import Matrix, Vector
import model as m
from model import finish, loft, lathe, tube, sphere, box, superring

NODES = {
    'Cage': (None, (0, 0, 0)),
    'Door': ('Cage', (-196, 300, 60)),
    'Bag':  (None, (0, 0, 0)),
    'Chip': (None, (0, 0, 0)),
}
W, D, H = 230, 300, 560  # half width, half depth, height


def text(node, paint, body, size, mat, depth=.8, weight=0):
    cu = bpy.data.curves.new('t', 'FONT')
    try:
        cu.font = bpy.data.fonts.load('/tmp/teko.ttf', check_existing=True)
    except RuntimeError:
        pass
    cu.body, cu.size, cu.align_x, cu.align_y, cu.extrude, cu.offset = body, size, 'CENTER', 'CENTER', depth, weight
    o = bpy.data.objects.new('t', cu)
    bpy.context.scene.collection.objects.link(o)
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(o, do_unlink=True)
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.transform(bm, matrix=mat, verts=bm.verts)
    finish(node, paint, bm)


def bone(node, paint, mat, s=1, t=2):
    bm = bmesh.new()
    pts = []
    for sx in (1, -1):
        for cy, a0 in ((9 * sx, -60 if sx > 0 else 120), ):
            for i in range(9):
                a = radians(a0 + 200 * i / 8 - 20)
                pts.append((sx * 26 + cos(a) * 11, cy + sin(a) * 11))
            for i in range(9):
                a = radians(a0 + 200 * i / 8 - 20 + (0))
        # second knuckle
            for i in range(9):
                a = radians((40 if sx > 0 else 220) + 200 * i / 8)
    pts = []
    for cx, cy, a0, a1 in ((26, -9, -140, 40), (26, 9, -40, 140), (-26, 9, 40, 220), (-26, -9, 140, 320)):
        for i in range(8):
            a = radians(a0 + (a1 - a0) * i / 7)
            pts.append((cx + cos(a) * 11, cy + sin(a) * 11))
    lo = [bm.verts.new((x * s, y * s, 0)) for x, y in pts]
    hi = [bm.verts.new((x * s, y * s, t)) for x, y in pts]
    n = len(pts)
    bm.faces.new(hi)
    for i in range(n):
        bm.faces.new((lo[i], lo[(i + 1) % n], hi[(i + 1) % n], hi[i]))
    bmesh.ops.transform(bm, matrix=mat, verts=bm.verts)
    finish(node, paint, bm)


FRONT = Matrix.Rotation(pi, 4, 'Z') @ Matrix.Rotation(pi / 2, 4, 'X')  # text facing +Y


def cage():
    # tray of planks on two skids
    for i in range(5):
        finish('Cage', 'wood' if i != 3 else 'woodDark', box(((i - 2) * 91, 0, 34 + (i % 2) * 1.5), (87, 2 * D, 16)), bevel=3)
    for x in (-165, 165):
        finish('Cage', 'dark', box((x, 0, 13), (46, 2 * D - 20, 26)), bevel=6)
    # painted steel frame with rounded rails
    r = 11
    for x in (-W + 10, W - 10):
        for y in (-D + 10, D - 10):
            finish('Cage', 'yellow', tube([(x, y, 30), (x, y, H - 40)], 13, 10))
            finish('Cage', 'dark', lathe([(19, 0), (21, 4), (21, 26), (17, 32)], (x, y, 40), (0, 0, 1), 14))
        # side rails and arched roof bars
        for z in (62, H - 48):
            finish('Cage', 'yellow', tube([(x, -D + 10, z), (x, D - 10, z)], r, 10))
        for i in range(1, 8):
            y = -D + 10 + (2 * D - 20) * i / 8
            finish('Cage', 'steel', tube([(x, y, 62), (x, y, H - 48)], 6, 8))
    # solid back panel, slightly dented
    bm = box((0, -D + 10, 290), (2 * W - 34, 6, 440))
    finish('Cage', 'yellow', bm, bevel=2)
    for z in (150, 290, 430):
        finish('Cage', 'amber', box((0, -D + 4, z), (2 * W - 60, 8, 16)), bevel=3)
    # roof: a shallow tin lid with a carrying handle
    rings = []
    for y, k in ((-D - 6, .985), (-D + 6, 1), (D - 6, 1), (D + 6, .985)):
        pts = []
        for i in range(13):
            a = -1 + 2 * i / 12
            pts.append(Vector((a * (W + 12) * k, y, H - 34 + 40 * (1 - a * a) * k)))
        rings.append(pts + [p - Vector((0, 0, 9)) for p in pts[::-1]])
    finish('Cage', 'yellow', loft(rings), bevel=2)
    for y in (-150, 150):
        pts = [Vector(((-1 + 2 * i / 12) * (W + 13), y, H - 33 + 41 * (1 - (-1 + 2 * i / 12) ** 2))) for i in range(13)]
        finish('Cage', 'dark', loft([[p + Vector((0, dy, dz)) for dy, dz in ((-13, -2), (-13, 3), (13, 3), (13, -2))] for p in pts]))
    finish('Cage', 'dark', tube([(0, -92, H + 2), (0, -88, H + 34), (0, -60, H + 48), (0, 60, H + 48), (0, 88, H + 34), (0, 92, H + 2)], 11, 10))
    finish('Cage', 'red', tube([(0, -52, H + 48), (0, 52, H + 48)], 16, 12), bevel=2)
    # door posts, sill, name plate
    finish('Cage', 'yellow', tube([(-W + 10, D - 10, H - 48), (W - 10, D - 10, H - 48)], r, 10))
    finish('Cage', 'yellow', tube([(-W + 10, D - 10, 50), (W - 10, D - 10, 50)], r, 10))
    plate = Matrix.Translation((0, D + 8, H - 48))
    finish('Cage', 'paper', box((0, D + 4, H - 48), (190, 7, 62), Matrix.Rotation(radians(2.5), 4, 'Y')), bevel=2)
    text('Cage', 'dark', 'K-9', 62, plate @ Matrix.Rotation(radians(2.5), 4, 'Y') @ Matrix.Translation((44, 0, -5)) @ FRONT, .4)
    bone('Cage', 'red', plate @ Matrix.Rotation(radians(2.5), 4, 'Y') @ Matrix.Translation((-48, 0, 0)) @ FRONT, .85, 1)
    for x in (-86, 86):
        finish('Cage', 'steel', sphere((x, D + 8, H - 48 - x * .044), 4.5, 8, 6))
    # cushion
    rings = [superring(0, 0, z, w, d, 4, 24, 'z') for z, w, d in ((44, 170, 232), (50, 192, 254), (68, 196, 258), (82, 178, 240), (80, 120, 180), (74, 40, 60))]
    finish('Cage', 'red', loft(rings), sub=1)
    # door: barred, with a latch; hinged on the left post
    x0, x1, y, z0, z1 = -196, 196, D - 10, 74, H - 74
    finish('Door', 'teal', tube([(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)], 9, 10, True))
    for i in range(1, 6):
        x = x0 + (x1 - x0) * i / 6
        finish('Door', 'steel', tube([(x, y, z0), (x, y, z1)], 6, 8))
    finish('Door', 'teal', tube([(x0, y, 270), (x1, y, 270)], 7, 8))
    for z in (130, 410):
        finish('Door', 'dark', lathe([(15, 0), (15, 44)], (x0 - 8, y, z), (0, 0, 1), 12))
    finish('Door', 'dark', box((x1 - 8, y + 8, 270), (52, 22, 58)), bevel=5)
    finish('Door', 'red', box((x1 - 8, y + 24, 282), (16, 14, 34)), bevel=4)


def bag():
    prof = [(4, 74, 40), (10, 84, 50), (60, 92, 58), (130, 93, 60), (200, 88, 50), (244, 84, 30), (262, 84, 9), (300, 86, 7), (304, 86, 6)]
    rings = [superring(sin(z * .021) * 2.5, 0, z, w, d, 3.6 if z < 240 else 6, 24, 'z') for z, w, d in prof]
    bm = loft(rings)
    finish('Bag', 'bag', bm, sub=1)
    # folded, clipped top
    finish('Bag', 'bagDark', box((1, 0, 283), (180, 16, 12)), bevel=2)
    finish('Bag', 'steel', box((46, 0, 285), (26, 24, 26)), bevel=4)
    # label wrapped on the front and back
    from mathutils.bvhtree import BVHTree
    shell = m.parts[0][2] if m.parts[0][0] == 'Bag' else next(q for n, p, q in m.parts if n == 'Bag' and p == 'bag')
    tree = BVHTree.FromPolygons([v.co for v in shell.vertices], [tuple(p.vertices) for p in shell.polygons])

    def wrap(paint, bm, side, off):
        bmesh.ops.triangulate(bm, faces=bm.faces[:])
        for _ in range(2):
            bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if e.calc_length() > 15], cuts=1)
            bmesh.ops.triangulate(bm, faces=bm.faces[:])
        for v in bm.verts:
            hit = tree.ray_cast(Vector((-side * v.co.x, side * 200, v.co.y)), Vector((0, -side, 0)))
            v.co = hit[0] + Vector((0, side * off, 0)) if hit[0] else Vector((-side * v.co.x, side * 40, v.co.y))
        finish('Bag', paint, bm)

    def flat_text(t, size, y, weight=0):
        cu = bpy.data.curves.new('t', 'FONT')
        cu.font = bpy.data.fonts.load('/tmp/teko.ttf', check_existing=True)
        cu.body, cu.size, cu.align_x, cu.align_y, cu.offset = t, size, 'CENTER', 'CENTER', weight
        o = bpy.data.objects.new('t', cu)
        bpy.context.scene.collection.objects.link(o)
        me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        bpy.data.objects.remove(o, do_unlink=True)
        b = bmesh.new()
        b.from_mesh(me)
        for v in b.verts:
            v.co.y += y
        return b

    def disc(cx, cy, rx, ry, n=36, wob=0):
        b = bmesh.new()
        k = 4
        c = b.verts.new((cx, cy, 0))
        prev = None
        for j in range(1, k + 1):
            row = [b.verts.new((cx + cos(2 * pi * i / n) * rx * j / k * (1 + wob * (i % 2) * (j == k)), cy + sin(2 * pi * i / n) * ry * j / k * (1 + wob * (i % 2) * (j == k)), 0)) for i in range(n)]
            for i in range(n):
                if prev:
                    b.faces.new((prev[i], prev[(i + 1) % n], row[(i + 1) % n], row[i]))
                else:
                    b.faces.new((c, row[i], row[(i + 1) % n]))
            prev = row
        return b

    def boneflat(cy, s):
        b = bmesh.new()
        pts = []
        for cx, y, a0, a1 in ((26, -9, -140, 40), (26, 9, -40, 140), (-26, 9, 40, 220), (-26, -9, 140, 320)):
            for i in range(8):
                a = radians(a0 + (a1 - a0) * i / 7)
                pts.append(b.verts.new(((cx + cos(a) * 11) * s, cy + (y + sin(a) * 11) * s, 0)))
        b.faces.new(pts)
        return b

    for side in (1, -1):
        wrap('paper', disc(0, 128, 70, 74, 36, .05), side, .8)
        wrap('bagDark', flat_text('SCRAP', 50, 160, .6), side, 1.8)
        wrap('bagDark', flat_text('BITS', 50, 122, .6), side, 1.8)
        wrap('bag', boneflat(84, .85), side, 1.8)
        wrap('paper', flat_text('100% METAL', 24, 34, .2), side, 1.2)
        wrap('gold', flat_text('ROBO-DOG FOOD', 21, 222, .2), side, 1.2)


def chip():
    finish('Chip', 'green', box((0, 0, 7), (96, 72, 7)), bevel=1.5)
    for i in range(7):
        finish('Chip', 'gold', box((-36 + i * 12, 38, 7), (7, 14, 5)), bevel=1)
    finish('Chip', 'dark', box((-10, 2, 14), (44, 40, 9)), bevel=2)
    bone('Chip', 'paper', Matrix.Translation((-10, 2, 18.5)), .55, .8)
    for i in range(5):
        for sx in (-1, 1):
            finish('Chip', 'steel', box((-10 + sx * 25, -13 + i * 7.5, 12), (8, 3, 3)))
    finish('Chip', 'red', lathe([(7, 0), (7, 8), (5, 12), (1, 13)], (32, 14, 10), (0, 0, 1), 14))
    finish('Chip', 'steel', lathe([(6, 0), (6, 13), (5, 14)], (30, -16, 10), (0, 0, 1), 12))
    finish('Chip', 'gold', box((8, -28, 11), (60, 3, 1.5)))


def build():
    m.parts.clear()
    cage()
    bag()
    chip()
    return m.parts
