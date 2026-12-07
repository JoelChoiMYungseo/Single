"""Rebuild the editable tunnel and its two vertex-colored Unity models in Blender 4.3."""

import math
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector


SOURCE = Path(__file__).resolve().parent
MODELS = SOURCE.parents[1] / "Assets" / "Port" / "ArtModels" / "PlungerLaunch"
PALETTE = {
    "wall": "334559", "seam": "273648", "roof": "27364b", "rib": "52708a",
    "ribEdge": "7795ae", "steel": "435c70", "deck": "465666", "deckAlt": "404e61",
    "dark": "222c39", "pipe": "456e85", "clamp": "627b8a", "chrome": "9db9c8",
    "fixture": "457e9c", "cyan": "86dff4", "safety": "98afba", "green": "73f7a5",
    "greenBase": "216747", "orange": "f98b25", "amber": "ffc658",
    "oxide": "ba4f15", "gasket": "252933",
}
MATERIALS = {}


def position(point):
    """Read points as (cross-tunnel, height, along-tunnel), in metres."""
    x, height, depth = point
    return Vector((x, -depth, height))


def group(name, parent):
    collection = bpy.data.collections.new(name)
    parent.children.link(collection)
    return collection


def finish(obj, collection, color):
    for old in list(obj.users_collection):
        old.objects.unlink(obj)
    collection.objects.link(obj)
    obj.data.materials.append(MATERIALS[color])
    return obj


def mesh(collection, name, points, faces, color):
    data = bpy.data.meshes.new(name)
    data.from_pydata(points, [], faces)
    editable = bmesh.new()
    editable.from_mesh(data)
    bmesh.ops.recalc_face_normals(editable, faces=list(editable.faces))
    editable.to_mesh(data)
    editable.free()
    obj = bpy.data.objects.new(name, data)
    return finish(obj, collection, color)


def box(collection, name, center, size, color, bevel=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=position(center))
    obj = bpy.context.object
    obj.name = name
    width, height, depth = size
    obj.scale = width, depth, height
    if bevel:
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        modifier = obj.modifiers.new("Single chamfer", 'BEVEL')
        modifier.width = bevel
        modifier.segments = 1
        bpy.ops.object.modifier_apply(modifier=modifier.name)
    return finish(obj, collection, color)


def shaft(collection, name, a, b, radius, color, sides=10):
    start, end = position(a), position(b)
    axis = end - start
    bpy.ops.mesh.primitive_cylinder_add(vertices=sides, radius=radius, depth=axis.length,
                                      location=(start + end) / 2)
    obj = bpy.context.object
    obj.name = name
    obj.rotation_euler = axis.to_track_quat('Z', 'Y').to_euler()
    return finish(obj, collection, color)


def extrude(collection, name, outline, back, front, color):
    points = [position((x, y, z)) for z in (back, front) for x, y in outline]
    count = len(outline)
    faces = [tuple(range(count)), tuple(range(count, 2 * count))]
    faces += [(i, (i + 1) % count, (i + 1) % count + count, i + count)
              for i in range(count)]
    return mesh(collection, name, points, faces, color)


def ring(collection, name, center, profile, side_face):
    # Radii and offsets from the collision-plane center form a closed metal lip.
    cx, cy, cz = center
    points = []
    for radius, depth in profile:
        for index in range(12):
            angle = (index + .5) * math.tau / 12
            u, v = radius * math.cos(angle), radius * math.sin(angle)
            world = (cx - depth, cy + v, cz + u) if side_face else (cx + u, cy + v, cz + depth)
            points.append(position(world))
    faces = []
    for loop in range(len(profile)):
        for index in range(12):
            a = loop * 12 + index
            b = loop * 12 + (index + 1) % 12
            offset = 12 if loop < len(profile) - 1 else -12 * loop
            faces.append((a, b, b + offset, a + offset))
    obj = mesh(collection, name, points, faces, "orange")
    obj.data.materials.append(MATERIALS["amber"])
    obj.data.materials.append(MATERIALS["oxide"])
    for polygon in obj.data.polygons:
        polygon.material_index = (2, 1, 0, 2)[polygon.index // 12]


def socket(collection):
    box(collection, "Pedestal", (0, 0, 0), (1.39, 3, 1.39), "steel", .065)
    box(collection, "Base shoe", (0, -1.31, 0), (1.5, .37, 1.50), "dark", .065)
    box(collection, "Top cover", (0, 1.31, 0), (1.49, .36, 1.49), "steel", .09)
    for side in (False, True):
        center = (.75, .19, 0) if side else (0, .19, -.75)
        x, y, z = center
        # The gasket and plate sit just outside the base bevel, and the rim's
        # foremost vertices are 2 mm behind the existing BoxCollider face.
        plate_pos = (.714, y, z) if side else (x, y, -.714)
        size = (.029, 1.43, 1.38) if side else (1.38, 1.43, .029)
        box(collection, "Socket mounting plate", plate_pos, size, "oxide", .013)
        inset = (.739, y, z) if side else (x, y, -.739)
        offset = (.706, y, z) if side else (x, y, -.706)
        shaft(collection, "Recessed seat", offset, inset, .318, "gasket", 12)
        ring(collection, "Machined socket rim", center,
             [(0.60, .02), (.575, .002), (.326, .002), (.293, .02)], side)
        for u in (-.532, .532):
            for v in (-.563, .563):
                a = (.726, y + v, u) if side else (u, y + v, -.726)
                b = (.749, y + v, u) if side else (u, y + v, -.749)
                shaft(collection, "Hex fastener", a, b, .069, "chrome", 6)
        for slot in range(3):
            vent = (.749, -1.02 + slot * .115, 0) if side else (0, -1.02 + slot * .115, -.749)
            vent_size = (.002, .038, .76) if side else (.76, .038, .002)
            box(collection, "Cooling slot", vent, vent_size, "dark")


def rib(collection, depth):
    outer = [(-4.60, -.52), (-4.60, 3.03), (-3.30, 5.06), (-1.32, 5.83),
             (1.32, 5.83), (3.30, 5.06), (4.60, 3.03), (4.60, -.52)]
    inner = [(-4.22, -.52), (-4.22, 2.91), (-3.03, 4.72), (-1.24, 5.43),
             (1.24, 5.43), (3.03, 4.72), (4.22, 2.91), (4.22, -.52)]
    for index in range(len(inner) - 1):
        outline = [outer[index], outer[index + 1], inner[index + 1], inner[index]]
        extrude(collection, "Structural rib", outline, depth - .19, depth + .19, "rib")
        extrude(collection, "Rib trim", outline, depth - .216, depth - .19, "ribEdge")


def lining(collection, start, end, index, deck=True):
    profile = [(-4.62, -.59), (-4.62, 3.1), (-3.34, 5.13), (-1.36, 5.88),
               (1.36, 5.88), (3.34, 5.13), (4.62, 3.1), (4.62, -.59)]
    for a, b in zip(profile, profile[1:]):
        outline = [a, b, (b[0] * 1.02, b[1] + .16), (a[0] * 1.02, a[1] + .16)]
        extrude(collection, "Tunnel lining", outline, start, end, "wall" if a[1] < 0 or b[1] < 0 else "roof")
    if not deck:
        return
    width = 6 if end <= 2 else 8
    thickness = end - start
    mid = (start + end) / 2
    box(collection, "Deck plate", (0, -.025, mid), (width, .050, thickness - .034),
        "deckAlt" if index % 2 else "deck")
    for sign in (-1, 1):
        x = sign * (width / 2 - .25)
        box(collection, "Deck edge", (x, .005, mid), (.27, .01, thickness - .04), "dark")
        for offset in (-.26, .26):
            box(collection, "Deck edge marking", (x, .012, mid + offset), (.12, .008, .26), "safety")
        box(collection, "Service wall skirting", (sign * 4.48, .25, mid),
            (.18, 1.45, thickness - .07), "seam")


def bay_fittings(collection, depth, side):
    x = 3.47 * side
    # Piston body, exposed rod and lugs sit above the highest reachable sightline.
    def at(height, z):
        return (x, height, depth + z)

    shaft(collection, "Piston barrel", at(3.45, 1.32), at(4.32, -.46), .265, "steel")
    shaft(collection, "Piston ram", at(4.24, -.31), at(4.74, -1.43), .138, "chrome")
    shaft(collection, "Gland collar", at(4.26, -.33), at(4.37, -.56), .292, "clamp")
    shaft(collection, "Base collar", at(3.49, 1.25), at(3.63, .99), .288, "clamp")
    for height, z in ((3.46, 1.24), (4.73, -1.4)):
        box(collection, "Piston clevis", at(height, z), (.72, .46, .48), "rib", .06)
        shaft(collection, "Piston pin", (x - .38, height, depth + z),
              (x + .38, height, depth + z), .107, "chrome", 8)
    for sign in (-1, 1):
        shaft(collection, "Main supply pipe", (sign * 4.15, 3.37, depth - 4),
              (sign * 4.15, 3.37, depth + 4), .225, "pipe")
        shaft(collection, "Return line", (sign * 4.39, 2.94, depth - 4),
              (sign * 4.39, 2.94, depth + 4), .11, "steel", 8)
        for clamp in (-2, 2):
            shaft(collection, "Pipe coupling", (sign * 4.15, 3.37, depth + clamp - .15),
                  (sign * 4.15, 3.37, depth + clamp + .15), .27, "clamp")
        box(collection, "Side inspection light", (sign * 4.392, 2.15, depth),
            (.05, .17, 1.4), "fixture", .02)
        box(collection, "Light lens", (sign * 4.362, 2.15, depth),
            (.013, .067, 1.17), "cyan")
    box(collection, "Ceiling luminaire housing", (0, 5.35, depth), (2.36, .25, .57), "fixture", .075)
    for x in (-.58, .58):
        box(collection, "Luminaire lens", (x, 5.209, depth), (1.04, .035, .30), "cyan", .015)


def chevron(collection, depth):
    points = [(-.71, depth), (0, depth + .46), (.71, depth), (.71, depth + .21),
              (0, depth + .67), (-.71, depth + .21)]
    vertices = [position((x, y, z)) for y in (.012, .025) for x, z in points]
    faces = [(0, 1, 4, 5), (1, 2, 3, 4), (6, 7, 10, 11), (7, 8, 9, 10)]
    faces += [(i, (i + 1) % 6, (i + 1) % 6 + 6, i + 6) for i in range(6)]
    mesh(collection, "Forward chevron", vertices, faces, "green")


def tunnel(root):
    entry = group("Entry", root)
    lining(entry, 0, 2, 0)
    lining(entry, 2, 6, 1)
    rib(entry, 4.18)
    for depth in (2.33, 3.02, 3.71):
        chevron(entry, depth)
    box(entry, "Entry header", (0, 3.12, 4.10), (5.25, .93, .31), "dark", .08)
    box(entry, "Header stripe", (0, 3.55, 3.933), (4.99, .057, .012), "green")
    for sign in (-1, 1):
        box(entry, "Header lamp", (sign * 2.40, 2.78, 3.932), (.18, .13, .012), "cyan")
    for i, depth in enumerate((10, 18, 26, 34, 42, 50)):
        bay = group(f"Service bay {i + 1:02}", root)
        lining(bay, depth - 4, depth, i)
        lining(bay, depth, min(depth + 4, 52), i + 1)
        rib(bay, depth - 2.5)
        bay_fittings(bay, depth, -1 if i % 2 == 0 else 1)
    end = group("Exit", root)
    lining(end, 52, 55.2, 0, deck=False)
    rib(end, 54)
    box(end, "Rear bulkhead", (0, 2.95, 55.2), (9.34, 5.92, .44), "seam")
    box(end, "Exit recess", (0, 1.66, 54.85), (4.32, 3.39, .42), "dark", .16)
    box(end, "Exit header", (0, 3.46, 54.58), (3.44, .43, .07), "greenBase", .04)
    for x in (-2.11, 2.11):
        box(end, "Exit jamb marker", (x, 1.68, 54.59), (.12, 3.36, .03), "green")


def color_and_join(collection, target):
    copies = []
    light = Vector((-.44, .55, .76)).normalized()
    for original in collection.objects:
        obj = original.copy()
        obj.data = original.data.copy()
        target.objects.link(obj)
        copies.append(obj)
        data = obj.data
        colors = data.color_attributes.new(name="Color", type='FLOAT_COLOR', domain='CORNER')
        for face in data.polygons:
            material = data.materials[face.material_index]
            normal = obj.rotation_euler.to_matrix() @ face.normal
            shade = 1 if material.name in {"green", "cyan"} else .62 + .38 * max(0, normal.dot(light))
            for loop in face.loop_indices:
                colors.data[loop].color = tuple(rgb * shade for rgb in material.diffuse_color[:3]) + (1,)
        data.materials.clear()
    bpy.ops.object.select_all(action='DESELECT')
    for obj in copies:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = copies[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.join()
    copies[0].name = collection.name
    return copies[0]


def export(filename, collections):
    exports = group("Temporary FBX meshes", bpy.context.scene.collection)
    objects = [color_and_join(collection, exports) for collection in collections]
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:
        # Unity's FBX import maps Blender Y to Unity +Z. The editable scene
        # faces Blender -Y, so reflect only the export copies across Y.
        obj.data.transform(Matrix.Diagonal((1, -1, 1, 1)))
        obj.data.flip_normals()
        obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(MODELS / filename), use_selection=True,
                             object_types={'MESH'}, axis_forward='-Z', axis_up='Y',
                             apply_unit_scale=True, bake_anim=False, use_triangles=True,
                             colors_type='LINEAR')
    for obj in objects:
        bpy.data.objects.remove(obj, do_unlink=True)
    bpy.data.collections.remove(exports)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MODELS.mkdir(parents=True, exist_ok=True)
    for name, value in PALETTE.items():
        srgb = [int(value[i:i + 2], 16) / 255 for i in (0, 2, 4)]
        linear = [v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in srgb]
        material = bpy.data.materials.new(name)
        material.diffuse_color = (*linear, 1)
        MATERIALS[name] = material
    scene = bpy.context.scene
    scene.name = "Plunger Launch | Maintenance tunnel"
    root = group("Maintenance tunnel", scene.collection)
    tunnel(root)
    prototype = group("Socket", scene.collection)
    socket(prototype)
    export("MaintenanceTunnel.fbx", list(root.children))
    export("FixedSocket.fbx", [prototype])
    scene.collection.children.unlink(prototype)
    sockets = group("Fixed socket placements", root)
    for i in range(5):
        instance = bpy.data.objects.new(f"Anchor_{i}", None)
        instance.instance_type = 'COLLECTION'
        instance.instance_collection = prototype
        instance.location = position((-2.5 if i % 2 == 0 else 2.5, 1.5, 12 + 8 * i))
        instance.rotation_euler.z = math.pi / 2 if i % 2 else 0
        sockets.objects.link(instance)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type != 'VIEW_3D':
                continue
            space = area.spaces.active
            space.shading.color_type = 'MATERIAL'
            space.overlay.show_overlays = False
            space.region_3d.view_location = position((-.3, 1.9, 13))
            space.region_3d.view_rotation = Vector((-.12, -1, .025)).to_track_quat('-Z', 'Y')
            space.region_3d.view_distance = 5.6
            space.region_3d.view_perspective = 'PERSP'
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "PlungerLaunch.blend"))


if __name__ == "__main__":
    main()
