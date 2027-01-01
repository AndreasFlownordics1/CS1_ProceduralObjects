# Procedural Objects: one word of the name is chosen, and the mouse takes hold of it.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

# The name

turn = math.radians(-5)
wide = 7.5
at = Vector((-0.52, -0.75, 4.6))
lit('First', 'PROCEDURAL', 8.95, *CYAN, (0, -0.35, 6.62))
high = lit('Second', 'OBJECTS', wide, *PINK, at, turn)
# The same again for the water only. In truth it would show them much lower than the picture goes.
lit('First in water', 'PROCEDURAL', 8.95, *CYAN, (0, -0.9, 2.15), 0.0, 0.75, False)
lit('Second in water', 'OBJECTS', wide, *PINK, (-0.5, -0.9, 1.02), turn * 0.4, 0.6, False)

# What the mod shows around a thing that is chosen, and the mouse

x, z = wide / 2 + 0.25, high / 2 + 0.25
frame = [at + Matrix.Rotation(turn, 3, 'Y') @ Vector(p) for p in ((-x, -0.3, -z), (x, -0.3, -z), (x, -0.3, z), (-x, -0.3, z))]
tube('Frame', frame, 0.034, shine('gold', '#ffa200', 1.5, 3.0), True)
white = shine('white', '#ffffff', 1.0)
for p in frame:
    box('Corner edge', (0.42, 0.03, 0.42), p, steel, turn=turn, low=-0.21)
    box('Corner', (0.32, 0.05, 0.32), p + Vector((0, -0.05, 0)), white, turn=turn, low=-0.16)
mouse(frame[1])


# What stands along the wall

def sign(text, x, z, wide, high, color, power):
    box('Case', (wide + 0.14, 0.34, high + 0.14), (x, -0.47, z - 0.07), steel, 0.04)
    box('Board', (wide, 0.36, high), (x, -0.5, z), material('board ' + text, color, glow=power), 0.02)
    step = high / len(text)
    for i, letter in enumerate(text):
        o = words('Letter', letter, JAPANESE, shine('ink', '#ffffff', 1.1), 0.01, 0.012)
        o.data.size = 0.86
        x0, x1, y0, y1 = extent(o)
        o.rotation_euler = (math.pi / 2, 0, 0)
        o.location = (x - (x0 + x1) / 2, -0.7, z + high - step * (i + 0.5) - (y0 + y1) / 2)


# An airport, and a place for tea.
sign('\u7a7a\u6e2f', -1.95, 1.05, 0.92, 1.8, '#e0241f', 0.7)
sign('\u55ab\u8336', 2.1, 1.05, 0.92, 1.8, '#0a9a63', 0.62)

half = [(0, 1.0), (0.13, 0.78), (0.15, 0.32), (0.98, -0.22), (0.98, -0.42), (0.15, -0.16), (0.11, -0.66), (0.38, -0.86), (0.38, -1.0), (0, -0.9)]
c, s = math.cos(math.radians(-42)) * 0.92, math.sin(math.radians(-42)) * 0.92
tube('Plane', [(0.08 + x * c - y * s, -0.22, 2.02 + x * s + y * c) for x, y in half + [(-x, y) for x, y in reversed(half[1:-1])]], 0.035, shine('plane', '#ffc42a', 4.5), True)

box('Machine', (1.25, 0.9, 2.35), (3.75, -0.6, 0.14), material('machine', '#e9eef5', 0.7, spec=0.1), 0.05)
box('Machine light', (1.05, 0.05, 1.2), (3.75, -1.06, 1.1), shine('machine light', '#cfeaff', 0.95))
box('Machine slot', (0.9, 0.05, 0.28), (3.75, -1.06, 0.42), steel, 0.02)
cans = [material('can', c, 0.3, glow=0.5) for c in ('#e4272b', '#1d6fe0', '#19a05a', '#f5a80c', '#7a2bd0')]
for row in range(3):
    for i in range(6):
        x, z = 3.32 + i * 0.172, 1.17 + row * 0.38
        tube('Can', [(x, -1.12, z), (x, -1.12, z + 0.25)], 0.07, random.choice(cans))

door = shine('door', '#ff9a3c', 1.0)
fade(door, '#e8621a', '#ffd48a', 'Z', 0.1, 2.3)
box('Door frame', (1.6, 0.2, 2.6), (-3.55, -0.05, 0.14), steel, 0.02)
box('Door', (1.36, 0.2, 2.4), (-3.55, -0.1, 0.18), door)
box('Door bar', (0.06, 0.2, 2.4), (-3.55, -0.13, 0.18), steel)
for z in (0.95, 1.75): box('Door bar', (1.36, 0.2, 0.06), (-3.55, -0.13, z), steel)
cloth = material('cloth', '#1d3f8f', 0.8)
for i in range(4): box('Cloth', (0.32, 0.03, 0.6), (-4.06 + i * 0.34, -0.3, 2.06), cloth, 0.01)

pipe = material('pipe', '#5a5866')
for x, r in ((-2.35, 0.07), (2.55, 0.09), (2.8, 0.05)): tube('Pipe', [(x, -0.12, 0.1), (x, -0.12, 12)], r, pipe)

draw(('Plane', 'Case', 'Board', 'Letter'))
