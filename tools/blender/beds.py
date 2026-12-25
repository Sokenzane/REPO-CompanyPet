"""Where the older dogs sleep, and what makes the dog grow: kennel, basket woven from old cables, upgrade kit.
Same units and axes as model.py. The baby keeps the cage of props.py."""
from math import cos, pi, radians, sin
import bmesh
from mathutils import Matrix, Vector
import model as m
from model import box, finish, lathe, loft, sphere, superring, tube
from props import FRONT, bone, text

NODES = {'Kennel': (None, (0, 0, 0)), 'Basket': (None, (0, 0, 0)), 'Kit': (None, (0, 0, 0)), 'Arrow': (None, (0, 0, 0))}
ASIDE = {'Basket': (1500, 0, 0), 'Kit': (3000, 0, 0), 'Arrow': (4000, 0, 0)}  # they don't shade each other in the bake


def slab(outline, y0, y1):
    """An outline in x, z made as thick as y0 to y1."""
    bm = bmesh.new()
    a, b = ([bm.verts.new((x, y, z)) for x, z in outline] for y in (y0, y1))
    bm.faces.new(a)
    bm.faces.new(b[::-1])
    for i in range(len(a)):
        j = (i + 1) % len(a)
        bm.faces.new((a[i], b[i], b[j], a[j]))
    return bm


def cushion(node, w, d, z, paint='red'):
    finish(node, paint, loft([superring(0, 0, z + dz, w * k, d * k, 3.4, 24, 'z') for dz, k in ((0, .88), (8, .98), (26, 1), (40, .92), (38, .62), (32, .2))]), sub=1)


def kennel():
    W, D, H, T = 320, 340, 530, 800  # half width, half depth, walls, ridge
    A, SPRING, RISE = 245, 440, 210  # doorway: half width, where it rounds, how much. Tall enough for a dog that looks up
    for i in range(6):
        finish('Kennel', 'woodDark' if i == 2 else 'wood', box(((i - 2.5) * 110, 0, 30 + (i % 2) * 1.5), (106, 2 * D + 16, 16)), bevel=3)
    for x in (-220, 220):
        finish('Kennel', 'dark', box((x, 0, 11), (50, 2 * D - 30, 22)), bevel=6)
    # front with its round-topped doorway, plain back
    arch = [(A * cos(pi * i / 14), SPRING + RISE * sin(pi * i / 14)) for i in range(15)]
    house = [(-W, 38), (-W, H), (0, T), (W, H), (W, 38)]
    finish('Kennel', 'yellow', slab(house + [(A, 38)] + arch + [(-A, 38)], D - 22, D), bevel=2)
    finish('Kennel', 'amber', slab(house, -D, -D + 18), bevel=2)
    finish('Kennel', 'dark', tube([(A, D, 40)] + [(x, D, z) for x, z in arch] + [(-A, D, 40)], 14, 10))
    # sides: sheet metal in two colours, screwed on
    for s in (-1, 1):
        for k, (y0, y1, paint) in enumerate(((-D + 18, -60, 'yellow'), (-68, 130, 'steel' if s > 0 else 'yellow'), (122, D - 22, 'yellow'))):
            finish('Kennel', paint, box((s * (W - 8 + (k == 1) * 5), (y0 + y1) / 2, 284), (14, y1 - y0, 492)), bevel=3)
            for y in (y0 + 16, y1 - 16):
                for z in (70, 490):
                    finish('Kennel', 'dark', sphere((s * (W + 1 + (k == 1) * 5), y, z), 7, 8, 6, (.6, 1, 1)))
        # corrugated roof, two sheets a side, the last one salvaged from somewhere else
        run = Vector((s * (W + 46), 0, H - T - 40 * (T - H) / W))
        n = Vector((-run.z * s, 0, abs(run.x))).normalized()
        for y0, y1, paint, up in ((-D - 34, 40, 'teal', 6), (16, D + 40, 'amber' if s < 0 else 'teal', 14)):
            cols = 45
            rows = []
            for i in range(cols):
                y = y0 + (y1 - y0) * i / (cols - 1)
                lift = up + 9 * sin((y - y0) / 58 * 2 * pi)
                rows.append([Vector((0, y, T + 8)) + run * t + n * (lift + o) for t, o in ((-.02, 0), (.5, 0), (1, 0), (1, -6), (.5, -6), (-.02, -6))])
            finish('Kennel', paint, loft(rows))
        finish('Kennel', 'dark', tube([Vector((s * 6, D - 10, T + 4)), Vector((s * 6, D - 10, T + 4)) + run * .97], 13, 8))
    finish('Kennel', 'dark', tube([(0, -D - 40, T + 22), (0, D + 46, T + 22)], 24, 10))
    # name plate hung askew, a lantern, a dented exhaust as a chimney
    tilt = Matrix.Rotation(radians(-5), 4, 'Y')
    at = Matrix.Translation((0, D + 21, 702)) @ tilt
    finish('Kennel', 'paper', box((0, D + 18, 702), (168, 8, 58), tilt), bevel=2)
    text('Kennel', 'dark', 'K-9', 58, at @ Matrix.Translation((38, 2, -5)) @ FRONT, .4)
    bone('Kennel', 'red', at @ Matrix.Translation((-42, 2, 0)) @ FRONT, .78, 1)
    finish('Kennel', 'steel', lathe([(26, 0), (26, 150), (34, 154), (34, 172), (24, 172), (24, 140)], (-150, -170, 640), (0, 0, 1), 16, False))
    finish('Kennel', 'dark', lathe([(44, 0), (40, 12), (10, 28)], (-150, -170, 826), (0, 0, 1), 16))
    for x in (-16, 16):
        finish('Kennel', 'dark', tube([(-150 + x, -170, 806), (-150 + x, -170, 832)], 4, 6))
    cushion('Kennel', 262, 285, 38)


def basket():
    A, B, ROWS, UP = 385, 440, 8, 36

    def edge(a, r=0):
        return Vector(((A + r) * cos(a), (B + r) * sin(a), 0))

    def high(a):  # low at the front (+y), where it steps in
        k = (1 + sin(a)) / 2
        return 285 - 175 * k ** 2.2

    # woven cables: each row goes in front of one post and behind the next
    paints = ['dark', 'yellow', 'yellow', 'teal', 'yellow', 'yellow', 'red', 'yellow']
    for row in range(ROWS):
        n, pts = UP * 3, []
        for i in range(n):
            a = 2 * pi * i / n
            z = 24 + (high(a) - 24) * (row + .35) / ROWS
            pts.append(edge(a, 12 * cos(UP / 2 * a + pi * row) + 26 * row / ROWS) + Vector((0, 0, z)))
        finish('Basket', paints[row], tube(pts, [16 if row != 3 else 13] * n, 6, True))
    for i in range(UP):
        a = 2 * pi * (i + .5) / UP
        finish('Basket', 'steel', tube([edge(a) + Vector((0, 0, 12)), edge(a, 13) + Vector((0, 0, high(a) * .55)), edge(a, 26) + Vector((0, 0, high(a)))], 6, 6))
    rim = []
    for i in range(96):
        a = 2 * pi * i / 96
        rim.append(edge(a, 28) + Vector((0, 0, high(a) + 8)))
    finish('Basket', 'dark', tube(rim, 27, 12, True))
    for a in (.5, 1.1, 2.04, 2.64, 3.7, 4.71, 5.7):  # tape around the rim
        p = [edge(a + d, 28) + Vector((0, 0, high(a + d) + 8)) for d in (-.05, 0, .05)]
        finish('Basket', 'red' if a > 4 and a < 5 else 'steel', tube(p, 30, 12))
    finish('Basket', 'woodDark', loft([[edge(2 * pi * i / 40, -8) + Vector((0, 0, z)) for i in range(40)] for z in (4, 22)]))
    # a thick quilt, a patch on it
    rings = [[Vector((edge(2 * pi * i / 40).x * k, edge(2 * pi * i / 40).y * k, z)) for i in range(40)] for z, k in ((24, .93), (70, .97), (98, .9), (104, .72), (96, .4), (90, .12))]
    finish('Basket', 'red', loft(rings), sub=1)
    for i in range(6):
        a = 2 * pi * i / 6 + .3
        finish('Basket', 'dark', sphere((A * .5 * cos(a), B * .5 * sin(a), 101), 13, 12, 8, (1, 1, .4)))
    # its tag, on the low side
    plate = Matrix.Translation((0, B + 58, 96)) @ Matrix.Rotation(radians(4), 4, 'Y')
    finish('Basket', 'paper', box((0, B + 55, 96), (190, 8, 66), Matrix.Rotation(radians(4), 4, 'Y')), bevel=2)
    text('Basket', 'dark', 'K-9', 64, plate @ Matrix.Translation((44, 2, -5)) @ FRONT, .4)
    bone('Basket', 'red', plate @ Matrix.Translation((-48, 2, 0)) @ FRONT, .85, 1)


def kit():
    # an open toolbox: a new spring, a bigger bolt, a spanner
    finish('Kit', 'dark', box((0, 0, 12), (330, 200, 24)), bevel=5)
    for x, y, w, d in ((0, 92, 330, 16), (0, -92, 330, 16), (-157, 0, 16, 170), (157, 0, 16, 170)):
        finish('Kit', 'teal', box((x, y, 80), (w, d, 124)), bevel=5)
    finish('Kit', 'dark', box((0, 0, 60), (304, 170, 60)))
    finish('Kit', 'teal', box((0, -128, 166), (330, 14, 150), Matrix.Rotation(radians(16), 4, 'X')), bevel=5)
    for s in (-1, 1):
        finish('Kit', 'brass', box((s * 100, 102, 122), (34, 10, 44)), bevel=3)
        finish('Kit', 'steel', sphere((s * 142, 102, 34), 7, 10, 8))
    finish('Kit', 'paper', box((0, 102, 74), (120, 5, 74)), bevel=2)
    for z in (52, 78):
        finish('Kit', 'red', slab([(-34, z), (0, z + 28), (34, z), (34, z - 13), (0, z + 15), (-34, z - 13)], 104, 107))
    coil = [(-86 + 27 * cos(i * .6), 10 + 27 * sin(i * .6), 86 + i * 1.75) for i in range(62)]
    finish('Kit', 'red', tube(coil, 7, 7))
    finish('Kit', 'steel', lathe([(38, 0), (38, 26), (20, 26), (20, 92), (17, 96)], (14, 8, 92), (.1, .05, 1), 6), bevel=1.5)
    finish('Kit', 'brass', tube([(72, -40, 96), (106, 34, 176)], 13, 8))
    finish('Kit', 'steel', tube([(84, 34, 200), (88, 26, 172), (106, 34, 164), (126, 44, 176), (124, 50, 204)], 11, 8))


def arrow():
    for z in (0, 92):
        finish('Arrow', 'holo', slab([(-92, z), (0, z + 82), (92, z), (92, z - 40), (0, z + 40), (-92, z - 40)], -13, 13), bevel=5)


def build():
    m.parts.clear()
    kennel()
    basket()
    kit()
    arrow()
    return m.parts
