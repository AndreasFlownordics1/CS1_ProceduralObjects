# Build Assist: a word is turned by five degrees, the toolbar is two rows of lit signs, and the ruler lies on the street.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

gold = shine('gold', '#ffa200', 1.5, 3.0)
white = shine('ink', '#ffffff', 1.1)

# The name

turn = math.radians(-5)
wide = 7.35
at = Vector((-0.72, -0.75, 4.52))
lit('First', 'BUILD', 7.35, *CYAN, (-0.72, -0.35, 6.72), thick=0.06)
high = lit('Second', 'ASSIST', wide, *PINK, at, turn, thick=0.058)
# The same again for the water only. In truth it would show them much lower than the picture goes.
lit('First in water', 'BUILD', 7.35, *CYAN, (0.2, -0.9, 2.3), 0.0, 0.55, False)
lit('Second in water', 'ASSIST', wide, *PINK, (-0.5, -0.9, 1.02), turn * 0.4, 0.5, False)

# How far the word is turned

r = Matrix.Rotation(turn, 3, 'Y')
low = -high / 2 - 0.3
start, end = at + r @ Vector((-wide / 2 - 0.1, -0.3, low)), at + r @ Vector((wide / 2 + 0.35, -0.3, low))
far = (end - start).length
tube('Turned', [start, end], 0.04, gold)
tube('Level', [start, start + Vector((far, 0, 0))], 0.022, gold)
arc = far * 0.86
tube('Arc', [start + Vector((arc * math.cos(a), -0.02, arc * math.sin(a))) for a in (i / 12 * -turn for i in range(13))], 0.034, gold)
me = bpy.data.meshes.new('Between')
me.from_pydata([start + Vector((0, 0.05, 0)), start + Vector((far, 0.05, 0)), end + Vector((0, 0.05, 0))], [], [(0, 1, 2)])
link('Between', me, shine('between', '#5c3200', 1.0))
bpy.ops.mesh.primitive_uv_sphere_add(radius=0.1, location=start)
bpy.context.object.data.materials.append(gold)
lit('Turned by', '5', 0.88, *GOLD, (3.9, -0.75, 5.06), thick=0.048)
for mat, w, y in ((gold, 0.1, -1.0), (shine('degree', GOLD[1], 0.95), 0.05, -1.08)):
    tube('Degree', [(4.66 + 0.165 * math.cos(i / 32 * math.tau), y, 5.45 + 0.165 * math.sin(i / 32 * math.tau)) for i in range(32)], w, mat, True)
mouse(end)


# The toolbar: roads above, and what helps to build them below

def place(x, z, k):
    return lambda u, v: Vector((x + u * k, -0.72, z + v * k))


def stroke(at, points, w=0.2, closed=False):
    tube('Icon', [at(*p) for p in points], w / 2 * K, white, closed)


def shape(at, *lines):
    plate('Icon', lines, at(0, 0), white, K)


def road(p):
    shape(p, [(-0.95, -0.9), (0.95, -0.9), (0.36, 0.9), (-0.36, 0.9)], [(-0.12, -0.72), (0.12, -0.72), (0.09, -0.22), (-0.09, -0.22)],
          [(-0.08, 0.02), (0.08, 0.02), (0.06, 0.36), (-0.06, 0.36)], [(-0.05, 0.54), (0.05, 0.54), (0.04, 0.76), (-0.04, 0.76)])


def bike(p):
    for u in (-0.56, 0.56): stroke(p, round_(u, -0.32, 0.38), 0.15, True)
    stroke(p, [(-0.56, -0.32), (-0.2, 0.32), (0.34, 0.32), (0.0, -0.32), (-0.56, -0.32)], 0.13)
    stroke(p, [(0.0, -0.32), (-0.27, 0.52)], 0.13)
    stroke(p, [(-0.45, 0.55), (-0.1, 0.55)], 0.15)
    stroke(p, [(0.56, -0.32), (0.28, 0.62), (0.52, 0.7)], 0.13)


def bus(p):
    shape(p, rect(-0.66, -0.72, 0.66, 0.86, 0.18), rect(-0.5, 0.02, 0.5, 0.62, 0.08), round_(-0.4, -0.38, 0.12), round_(0.4, -0.38, 0.12))
    for u in (-0.42, 0.42): shape(p, rect(u - 0.14, -0.95, u + 0.14, -0.7))


def tram(p):
    shape(p, rect(-0.52, -0.62, 0.52, 0.52, 0.16), rect(-0.36, -0.02, 0.36, 0.34, 0.06), round_(0, -0.34, 0.11))
    stroke(p, [(0, 0.5), (0, 0.78)], 0.1)
    stroke(p, [(-0.6, 0.84), (0.6, 0.84)], 0.12)
    for u in (-1, 1): stroke(p, [(0.3 * u, -0.72), (0.62 * u, -0.95)], 0.13)


def walker(p):
    shape(p, round_(0.08, 0.76, 0.19))
    stroke(p, [(0.04, 0.42), (-0.02, -0.08)], 0.32)
    stroke(p, [(0.0, -0.1), (0.26, -0.46), (0.36, -0.9)], 0.19)
    stroke(p, [(-0.04, -0.1), (-0.18, -0.5), (-0.46, -0.86)], 0.19)
    stroke(p, [(0.1, 0.42), (0.36, 0.1), (0.6, 0.14)], 0.15)
    stroke(p, [(0.0, 0.42), (-0.34, 0.16), (-0.4, -0.12)], 0.15)


def roundabout(p):
    ring = []
    for i in range(4): ring += turned([(0.95, -0.21), (0.95, 0.21)] + round_(0, 0, 0.64, 22, 68, 8), i * 90)
    shape(p, ring, round_(0, 0, 0.36))
    shape(p, round_(0, 0, 0.17))


def bridge(p):
    stroke(p, [(-0.95, -0.22), (0.95, -0.22)], 0.2)
    for u in (-0.5, 0.5): stroke(p, [(u, -0.72), (u, 0.72)], 0.17)
    rope = lambda a, b, dip: [(a + (b - a) * i / 10, -0.08 + (0.74 if dip else 0) * (abs(i / 5 - 1) ** 2)) for i in range(11)]
    stroke(p, rope(-0.5, 0.5, True), 0.1)
    for u in (-1, 1): stroke(p, [(0.5 * u, 0.66), (0.93 * u, -0.12)], 0.1)


def ruler(p):
    top = [(-0.98, 0.3)]
    for i in range(6):
        u, d = -0.72 + i * 0.28, 0.36 if i % 2 else 0.24
        top += [(u, 0.3), (u, 0.3 - d), (u + 0.1, 0.3 - d), (u + 0.1, 0.3)]
    shape(p, turned([(-0.98, -0.32)] + top + [(0.98, 0.3), (0.98, -0.32)], 40))


def angle(p):
    stroke(p, [(0.62, 0.78), (-0.78, -0.62), (0.9, -0.62)], 0.19)
    stroke(p, round_(-0.78, -0.62, 1.05, 0, 45, 12), 0.15)


def magnet(p):
    legs = [rect(a, -0.36, b, -0.24) for a, b in ((-0.7, -0.33), (0.33, 0.7))]
    shape(p, [(0.76, -0.82)] + round_(0, 0.08, 0.76, 0, 180, 20) + [(-0.76, -0.82), (-0.27, -0.82)] + round_(0, 0.08, 0.27, 180, 0, 14) + [(0.27, -0.82)], *legs)


def cells(p):
    for i in range(9): shape(p, rect(-0.82 + i % 3 * 0.58, -0.82 + i // 3 * 0.58, -0.82 + i % 3 * 0.58 + 0.46, -0.82 + i // 3 * 0.58 + 0.46))


def eye(p):
    shape(p, round_(0, -0.62, 1.15, 33, 147, 18) + round_(0, 0.62, 1.15, 213, 327, 18), round_(0, 0, 0.37))
    shape(p, round_(0, 0, 0.2))


def warning(p):
    shape(p, [(-0.92, -0.72), (0.92, -0.72), (0, 0.88)], [(-0.1, 0.32), (0.1, 0.32), (0.07, -0.24), (-0.07, -0.24)], round_(0, -0.44, 0.11))


def gear(p):
    teeth = []
    for i in range(8):
        for d, q in ((-14, 0.66), (-9, 0.92), (9, 0.92), (14, 0.66)):
            a = math.radians(i * 45 + d)
            teeth.append((q * math.cos(a), q * math.sin(a)))
    shape(p, teeth, round_(0, 0, 0.3))


RED, GREEN, BLUE, AMBER, VIOLET = ('#e0241f', 0.7), ('#0a9a63', 0.62), ('#0a5fe8', 0.8), ('#ee8a08', 0.75), ('#7a2bd6', 0.8)
ROWS = (((road, BLUE), (walker, GREEN), (bike, AMBER), (bus, RED), (tram, VIOLET), (bridge, BLUE), (roundabout, GREEN)),
        ((ruler, AMBER), (angle, VIOLET), (magnet, RED), (cells, GREEN), (eye, BLUE), (warning, AMBER), (gear, VIOLET)))
TILE, GAP = 0.98, 0.15
K = TILE * 0.37
left, bottom = -(7 * TILE + 6 * GAP) / 2, 0.56
box('Case', (7 * TILE + 6 * GAP + 0.36, 0.3, 2 * TILE + GAP + 0.36), (0, -0.35, bottom - 0.18), steel, 0.05)
tube('Around', [(x, -0.52, z) for x, z in rect(left - 0.18, bottom - 0.18, -left + 0.18, bottom + 2 * TILE + GAP + 0.18, 0.1)], 0.026, shine('around', CYAN[0], 1.5, 3.0), True)
for i, row in enumerate(ROWS):
    for j, (draws, (color, power)) in enumerate(row):
        x, z = left + TILE / 2 + j * (TILE + GAP), bottom + (1 - i) * (TILE + GAP)
        box('Board', (TILE, 0.36, TILE), (x, -0.5, z), material('board', color, glow=power), 0.05)
        draws(place(x, z + TILE / 2, K))


# The ruler on the street, from one cone to the other

def cone(at, high=1.15):
    steps = ((0.0, 0.3, 'o'), (0.3, 0.222, 'w'), (0.48, 0.176, 'o'), (0.66, 0.13, 'w'), (0.8, 0.094, 'o'), (1.0, 0.045, 'o'))
    for (a, ra, c), (b, rb, _) in zip(steps, steps[1:]):
        n = 40
        v = [(q * math.cos(i / n * math.tau), q * math.sin(i / n * math.tau), h * high) for h, q in ((a, ra * high), (b, rb * high)) for i in range(n)]
        me = bpy.data.meshes.new('Cone')
        me.from_pydata(v, [], [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)])
        for p in me.polygons: p.use_smooth = True
        link('Cone', me, orange if c == 'o' else stripe, at)
    box('Cone foot', (0.78 * high, 0.78 * high, 0.07), at, orange, 0.02)


orange, stripe = material('orange', '#ff4a08', 0.45, glow=0.35), material('stripe', '#ffffff', 0.5, glow=0.55)
y, high = -4.2, 0.4
for x in (-3.28, 3.28): cone((x, y + 0.1, 0))
for s in (-1, 1):
    tube('Ruler', [(s * 1.0, y, high), (s * 2.7, y, high)], 0.036, gold)
    tube('Ruler', [(s * 2.7, y, high - 0.24), (s * 2.7, y, high + 0.24)], 0.036, gold)
lit('Length', '8 m', 1.5, *GOLD, (0, y, high - 0.02), thick=0.036, deep=0)

draw()
