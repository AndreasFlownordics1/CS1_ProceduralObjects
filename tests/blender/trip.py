# Runs in Blender. Opens each file, does with the shape what the folder is named after, and writes the file again with Blender's usual choices.
import bpy, bmesh, math, os, sys
from mathutils import Vector

folder = sys.argv[sys.argv.index('--') + 1]


def change(o, how):
    b = bmesh.new()
    b.from_mesh(o.data)
    b.verts.ensure_lookup_table()
    how(b)
    b.to_mesh(o.data)
    b.free()
    o.data.update()


def move_first(o):
    # Blender has Z up, and the file has right and left the other way around than the game.
    by = o.matrix_world.inverted().to_3x3() @ Vector((-1, 0.25, 0.5))
    change(o, lambda b: setattr(b.verts[0], 'co', b.verts[0].co + by))


def fewer(o):
    # The player takes one of the sides away, so that there is a hole.
    if len(o.data.polygons) > 2:
        change(o, lambda b: bmesh.ops.delete(b, geom=[b.faces[:][0]], context='FACES_ONLY'))


ways = {
    'same': lambda o: None,
    'triangles': lambda o: None,
    'moved': move_first,
    'merged': lambda o: change(o, lambda b: bmesh.ops.remove_doubles(b, verts=b.verts, dist=0.0001)),
    'squares': lambda o: change(o, lambda b: bmesh.ops.join_triangles(b, faces=b.faces, angle_face_threshold=0.7, angle_shape_threshold=0.7)),
    'apart': lambda o: change(o, lambda b: bmesh.ops.split_edges(b, edges=b.edges)),
    'larger': lambda o: setattr(o, 'scale', o.scale * 2),
    'fewer': fewer,
}

told = False
for way in sorted(os.listdir(folder)):
    for name in sorted(os.listdir(os.path.join(folder, way))):
        if not name.endswith('.obj'):
            continue
        path = os.path.join(folder, way, name)
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.wm.obj_import(filepath=path)
        shapes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
        if not told:
            m = shapes[0].data.materials[0]
            node = m.node_tree.nodes.get('Principled BSDF')
            print('TRIP picture linked:', node.inputs['Base Color'].is_linked, 'holes linked:', node.inputs['Alpha'].is_linked, 'turned:', tuple(round(math.degrees(a)) for a in shapes[0].rotation_euler))
            told = True
        for o in shapes:
            ways[way](o)
        bpy.context.view_layer.update()
        bpy.ops.wm.obj_export(filepath=path, export_triangulated_mesh=way == 'triangles')
print('TRIP done')
