# Visuals: the same street two times, as the game shows it and as the mod does. before_after.py puts them together with a line that the mouse pulls.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

# The name. Its light goes over from one color of the other pictures into the other.

WIDE = 9.0
at = (0, -0.35, 6.66)
lit('First', 'VISUALS', WIDE, *CYAN, at, thick=0.058, spacing=1.13)
lit('First in water', 'VISUALS', WIDE, *CYAN, (0, -0.9, 1.5), 0.0, 0.6, False)
for m in bpy.data.materials:
    if m.name.endswith((' tube', ' face')): fade(m, CYAN[0], PINK[0], 'X', -0.9, 3.9, 0 if m.name.endswith('tube') else 1)

# A city of light: the houses, the lamps in their windows, and a sun behind them

LOW = 0.6
colors = {'c': shine('cyan', '#00a2ff', 1.7, 5.0), 'p': shine('pink', '#ff0a6c', 1.7, 5.0), 'g': shine('gold', '#ffa200', 1.5, 4.0), 'v': shine('violet', '#8a3cff', 1.9, 5.0)}
dark = material('dark', '#0b0c14', 0.6)
lamps = [shine('window ' + c, c, 1.0) for c in ('#ffd48a', '#fff1d0', '#9fe0ff')]
HOUSES = (
    ('g', [(-4.3, 2.1), (-3.42, 2.1)], None),
    ('c', [(-3.25, 2.95), (-3.03, 2.95), (-3.03, 3.4), (-2.52, 3.4), (-2.52, 2.95), (-2.3, 2.95)], None),
    ('p', [(-2.13, 2.45), (-1.3, 2.45)], None),
    ('v', [(-1.13, 4.3), (-0.2, 4.3)], 4.95),
    ('g', [(-0.03, 2.8), (0.72, 2.8)], None),
    ('p', [(0.89, 3.7), (1.06, 3.7), (1.06, 4.2), (1.22, 4.2), (1.22, 4.6), (1.5, 4.6), (1.5, 4.2), (1.66, 4.2), (1.66, 3.7), (1.83, 3.7)], 5.25),
    ('c', [(2.0, 2.35), (2.8, 2.35)], None),
    ('v', [(2.97, 3.2), (3.77, 3.85)], None),
    ('p', [(3.94, 2.0), (4.6, 2.0)], None))
for color, top, mast in HOUSES:
    a, b, high = top[0][0], top[-1][0], min(p[1] for p in top)
    line = [(a, LOW)] + top + [(b, LOW)]
    plate('House', [line], (0, -0.2, 0), dark)
    tube('Edge', [(x, -0.26, z) for x, z in line], 0.043, colors[color])
    if mast: tube('Edge', [((a + b) / 2, -0.26, max(p[1] for p in top)), ((a + b) / 2, -0.26, mast)], 0.03, colors[color])
    n = max(2, round((b - a - 0.2) / 0.22))
    for i in range(n):
        for j in range(int((high - LOW - 0.35) / 0.34)):
            if random.random() < 0.42: continue
            x, z = a + (b - a) * (i + 0.5) / n, LOW + 0.28 + j * 0.34
            plate('Window', [rect(x - 0.055, z - 0.08, x + 0.055, z + 0.08)], (0, -0.23, 0), random.choice(lamps))
tube('Ground', [(-4.6, -0.3, LOW), (4.8, -0.3, LOW)], 0.05, colors['c'])
sun = shine('sun', '#ff8a2a', 1.0, 2.4)
fade(sun, '#ff1470', '#ffc22e', 'Z', 2.1, 4.6)
u, v, r = 2.27, 3.3, 1.5
bands = [(-1.0, -0.86), (-0.74, -0.56), (-0.45, -0.22), (-0.13, 0.12), (0.19, 1.0)]
for a, b in bands:
    a, b = math.asin(a), math.asin(b)
    side = [(math.cos(t) * r, math.sin(t) * r) for t in (a + (b - a) * i / 24 for i in range(25))]
    plate('Sun', [[(u + x, v + z) for x, z in side] + [(u - x, v + z) for x, z in reversed(side)]], (0, -0.12, 0), sun)

draw()

# The same street as the game shows it without the mod: flat light, nothing that shines, and a dry road.

for o in bpy.data.objects:
    if o.name.startswith('First in water') or o.type == 'LIGHT': o.hide_render = True
GREYS = ('window', '#6f7680'), ('sun', '#a8a49c'), ('First face', '#ffffff'), ('First tube', '#77787a')
for m in bpy.data.materials:
    t = m.node_tree
    if any(n.type == 'EMISSION' for n in t.nodes):
        b = t.nodes.new('ShaderNodeBsdfPrincipled')
        b.inputs['Base Color'].default_value = srgb(next((c for k, c in GREYS if k in m.name), '#d6d4ce'))
        b.inputs['Roughness'].default_value = 0.8
        t.links.new(b.outputs[0], next(n for n in t.nodes if n.type == 'OUTPUT_MATERIAL').inputs[0])
        continue
    b = t.nodes['Principled BSDF']
    b.inputs['Emission Strength'].default_value = 0
    b.inputs['Specular IOR Level'].default_value = 0.1
    b.inputs['Metallic'].default_value = 0
    if m.name == 'street':
        for l in list(b.inputs['Roughness'].links): t.links.remove(l)
        b.inputs['Roughness'].default_value, b.inputs['Base Color'].default_value = 0.95, srgb('#5d5d5c')
    if m.name in ('dark', 'steel'): b.inputs['Base Color'].default_value = srgb('#4c4e54')
sky = scene.world.node_tree.nodes['Background'].inputs
sky[0].default_value, sky[1].default_value = srgb('#dfe3e6'), 0.85
day = bpy.data.lights.new('Day', 'SUN')
day.energy, day.angle = 1.2, 0.3
o = bpy.data.objects.new('Day', day)
scene.collection.objects.link(o)
o.rotation_euler = (math.radians(48), 0, math.radians(-28))
take(out + '_before')
