"""Presentation renders. python board.py scene|moods out.png samples [scale%]"""
import sys
from render import *
what, out, n = sys.argv[1], sys.argv[2], int(sys.argv[3])
pc = float(sys.argv[4]) / 100 if len(sys.argv) > 4 else 1


def room(back=-1.5):
    f = flat('floor', (.055, .07, .085), .7)
    wl = flat('wall', (.085, .115, .135), .85)
    tr = flat('trim', (.03, .036, .045), .5)
    oc = flat('ochre', (.42, .2, .03), .7)
    def cube(p, d, mat):
        bpy.ops.mesh.primitive_cube_add(size=1, location=p)
        o = bpy.context.object
        o.scale = d
        o.data.materials.append(mat)
    cube((0, 0, -.05), (14, 14, .1), f)
    cube((0, back - .1, 1.5), (14, .2, 3), wl)
    cube((0, back + .02, .09), (14, .06, .18), tr)
    cube((0, back + .01, .82), (14, .025, .05), oc)
    for i in range(-5, 6):
        cube((i * 1.15 + .4, back + .02, 1.5), (.1, .07, 3), tr)


if what == 'scene':
    start(int(1800 * pc), int(1050 * pc), n, (.03, .04, .055))
    room()
    rig('pet', (.12, .35, 0), -16, POSES['happy'], pet_mats('happy'))
    pr = load('props')[0]
    pm = {'*': material('props', pr, .45, .05)}
    rig('props', (-.72, -.35, 0), -22, {'Door': (0, 0, 104)}, pm, ('Bag', 'Chip'))
    rig('props', (.62, .02, 0), 14, {}, pm, ('Cage', 'Door', 'Chip'))
    rig('props', (.60, .47, 0), -28, {}, pm, ('Cage', 'Door', 'Bag'))
    light((1.3, 1.9, 1.9), 85, (1, .88, .72), .8, (0, .1, .25))
    light((-1.7, 1.2, 1.4), 34, (.6, .76, 1), .9, (-.2, 0, .3))
    light((.3, -1.2, 1.9), 34, (.85, .92, 1), .7, (0, .1, .3))
    camera((.10, 2.5, .92), (-.06, -.05, .27), 56)
else:
    pose, mood, x = {'happy': ('happy', 'happy', 0), 'ok': ('stand', 'ok', 0), 'starving': ('starving', 'starving', 0), 'top': ('stand', 'ok', 0)}[what]
    start(int(600 * pc), int(600 * pc), n, (.03, .04, .055))
    room(-1.1)
    rig('pet', pose=POSES[pose], yaw=0 if what == 'top' else -24, mats=pet_mats(mood), hide=() if pose == 'happy' else ('Tongue',))
    light((.9, 1.3, 1.5), 42, (1, .88, .72), .7, (0, 0, .25))
    light((-1.2, .8, .9), 16, (.6, .75, 1), .8, (0, 0, .25))
    light((.2, -.9, 1.5), 16, (.85, .92, 1), .6, (0, 0, .3))
    if what == 'top':
        camera((-.45, -.95, 1.35), (0, .0, .2), 62)
    else:
        camera((.1, 1.62, .62), (0, .02, .235), 62)
shoot(Path(out).resolve())
