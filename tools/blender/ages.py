"""What the baby and the adult wear on top of model.py, in its millimetres and rest pose. The baby's parts stand one
metre to the side, so that the two sets don't shade each other in the bake. PetView hangs them on the dog's parts."""
from math import cos, pi, radians, sin
import bmesh
from mathutils import Matrix, Vector
import model
from model import box, cut, finish as F, lathe, sphere, tube

ASIDE = Vector((1000, 0, 0))
SKULL, HEAD, BODY = (model.NODES[k][1] for k in ('Skull', 'Head', 'Body'))
NODES = {
    'BabyWheels': (None, tuple(ASIDE)),
    'WheelL':     ('BabyWheels', tuple(ASIDE + Vector((-178, -112, 47)))),
    'WheelR':     ('BabyWheels', tuple(ASIDE + Vector((178, -112, 47)))),
    'BabyPatch':  (None, tuple(ASIDE + Vector(SKULL))),
    'AdultBody':  (None, BODY),
    'AdultHead':  (None, HEAD),
    'AdultSkull': (None, SKULL),
    'AdultLens':  ('AdultSkull', (0, 190, 436)),
}


def baby():
    # training wheels, standing on the floor whatever the body does, and a sticking plaster
    for s, wheel in ((-1, 'WheelL'), (1, 'WheelR')):
        hub = Vector(NODES[wheel][1])
        F('BabyWheels', 'steel', tube([ASIDE + Vector(p) for p in ((s * 70, -92, 172), (s * 104, -96, 166), (s * 140, -104, 153), (s * 164, -112, 93), (s * 164, -112, 47))], 6.5, 8))
        F('BabyWheels', 'steel', lathe([(8, -18), (8, 18)], hub, (1, 0, 0), 12))
        F(wheel, 'rubber', lathe([(30, -13), (43, -13), (47, -8), (47, 8), (43, 13), (30, 13)], hub, (1, 0, 0), 28, False))
        F(wheel, 'red', lathe([(32, -10), (32, 10), (12, 13), (4, 14)], hub, (1, 0, 0), 28))
        for k in range(3):
            a = 2 * pi * k / 3
            F(wheel, 'cream', sphere(hub + Vector((s * 11, 21 * cos(a), 21 * sin(a))), 5, 10, 8))
    r = Matrix.Rotation(radians(-24), 4, 'Z') @ Matrix.Rotation(radians(-10), 4, 'X')
    F('BabyPatch', 'paper', box(ASIDE + Vector((-26, 160, 429)), (62, 22, 5), r), bevel=2.4)
    F('BabyPatch', 'pink', box(ASIDE + Vector((-26, 160, 431)), (22, 22, 4), r), bevel=1.5)


def adult():
    # shoulder plates, studded collar, saddlebags, a miner's lamp, an underbite
    for s in (-1, 1):
        for y, w in ((94, 62), (-88, 56)):
            bm = sphere((s * 104, y, 206), 1, 24, 16, (30, w, 52))
            cut(bm, (0, 0, 196), (0, 0, 1), True)
            bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=6)
            F('AdultBody', 'steel', bm, bevel=1.5)
            for a in (-34, 0, 34):
                F('AdultBody', 'brass', sphere((s * 131 - s * abs(a) * .12, y + a, 214 - abs(a) * .05), 5, 10, 8))
        F('AdultBody', 'teal', box((s * 116, 2, 226), (46, 92, 86)), bevel=11, seg=3)
        F('AdultBody', 'dark', box((s * 119, 2, 258), (52, 98, 34)), bevel=9, seg=3)
        F('AdultBody', 'brass', box((s * 146, 2, 243), (6, 20, 22)), bevel=2)
        F('AdultHead', 'ivory', lathe([(11, -4), (10, 14), (6, 30), (1.5, 40)], (s * 40, 300, 303), (s * .12, .1, 1), 12))
    F('AdultBody', 'dark', tube([(-104, 2, 262), (-84, 2, 288), (-40, 2, 300), (0, 2, 303), (40, 2, 300), (84, 2, 288), (104, 2, 262)], 7, 8))
    a, b = Vector((0, 104, 262)), Vector((0, 134, 312))
    ax = (b - a).normalized()
    u = Vector((1, 0, 0))
    w = ax.cross(u)
    F('AdultBody', 'dark', lathe([(64, 8), (71, 10), (71, 30), (64, 32)], a, ax, 32, False))
    for i in range(12):
        d = u * cos(2 * pi * i / 12) + w * sin(2 * pi * i / 12)
        F('AdultBody', 'steel', lathe([(9, 0), (6, 9), (1, 20)], a + ax * 20 + d * 69, d, 10))
    lamp = Vector(NODES['AdultLens'][1])
    F('AdultSkull', 'dark', lathe([(20, -20), (27, -14), (30, 10), (33, 14), (30, 18)], lamp, (0, 1, .05), 24))
    F('AdultLens', 'lamp', lathe([(28, 18), (20, 23), (4, 25)], lamp, (0, 1, .05), 24))
    F('AdultSkull', 'steel', box((0, 178, 420), (18, 30, 26)), bevel=3)


def build():
    model.parts.clear()
    baby()
    adult()
    return model.parts
