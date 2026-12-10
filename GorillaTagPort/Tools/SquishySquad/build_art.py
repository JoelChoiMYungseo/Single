"""Build the Squishy Squad art kit with Blender 4.3 in background mode."""
from array import array
from collections import defaultdict
from math import cos, pi, sin
from pathlib import Path
import random

import bpy
from mathutils import Vector


PROJECT = Path(__file__).resolve().parents[2]
SOURCE = Path(__file__).resolve().parent
MODELS = PROJECT / "Assets/Port/SquishySquad/Models"
MODELS.mkdir(parents=True, exist_ok=True)

PALETTE = {
    "licorice": "422645", "plum": "8150A5", "lilac": "B894E3",
    "blueberry": "788CC8", "sherbet": "FF9DB7", "berry": "CB507F",
    "cream": "FFF0D4", "white": "FFF9ED", "toffee": "C48165",
    "apricot": "F8BEA0", "sky": "9FDBED", "lemon": "FFD471",
    "mint": "D9FFA0", "lime": "B7EF64", "leaf": "66B946", "fern": "277647",
    "pickup": "219EAA",
}
groups = defaultdict(list)


def linear(value):
    return value / 12.92 if value <= .04045 else ((value + .055) / 1.055) ** 2.4


def point(x, y, z):
    """Map port metres to the axis convention used by the Unity FBX importer."""
    return (x, z, y)


def place(group, name, color):
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(bpy.data.materials[color])
    obj.select_set(False)
    groups[group].append(obj)
    return obj


def orb(group, name, p, radii, color, tilt=0, steps=12, rings=7, faceted=False):
    if faceted:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, location=point(*p))
    else:
        bpy.ops.mesh.primitive_uv_sphere_add(segments=steps, ring_count=rings, location=point(*p))
    obj = place(group, name, color)
    obj.scale = point(*radii)
    obj.rotation_euler.y = tilt


def tile(group, name, p, size, radius, color, angle=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=point(*p))
    obj = bpy.context.object
    obj.dimensions = point(*size)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    bevel = obj.modifiers.new("Rounded mould", "BEVEL")
    bevel.width = radius
    bevel.segments = 3
    bpy.ops.object.modifier_apply(modifier=bevel.name)
    obj.rotation_euler.z = angle
    place(group, name, color)


def tube(group, name, a, b, radius, color, sides=12):
    start, end = Vector(point(*a)), Vector(point(*b))
    axis = end - start
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=sides, radius=radius, depth=axis.length, location=(start + end) * .5
    )
    obj = place(group, name, color)
    obj.rotation_euler = axis.to_track_quat("Z", "Y").to_euler()


def ribbon(group, name, edges, color, normal_hint=None):
    vertices = [point(*p) for edge in edges for p in edge]
    faces = [(i, i + 1, i + 3, i + 2) for i in range(0, len(vertices) - 2, 2)]
    if normal_hint:
        a, b, c = (Vector(vertices[i]) for i in faces[0][:3])
        if (b - a).cross(c - a).dot(Vector(point(*normal_hint))) < 0:
            faces = [tuple(reversed(face)) for face in faces]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    mesh.materials.append(bpy.data.materials[color])
    groups[group].append(obj)


def ring(group, name, z, y, outer, inner, color):
    edges = []
    for i in range(49):
        angle = i * 2 * pi / 48
        edges.append([(cos(angle) * r, y, z + sin(angle) * r) for r in (outer, inner)])
    ribbon(group, name, edges, color, normal_hint=(0, 1, 0))


def lollipop(group, x, height, z, radius, candy):
    tube(group, "Paper stick", (x, 0, z), (x, height, z), radius * .09, "cream")
    orb(group, "Swirled candy", (x, height, z), (radius, radius, radius * .30), candy,
        steps=24, rings=12)
    edges = []
    for i in range(60):
        t = i / 59
        angle = t * pi * 4.8
        r = (.04 + t * .88) * radius
        edges.append([
            (x + cos(angle) * (r + d), height + sin(angle) * (r + d),
             z - radius * .30 * (1 - ((r + d) / radius) ** 2) ** .5 - .04)
            for d in (-.05 * radius, .05 * radius)
        ])
    ribbon(group, "Cream spiral front", edges, "cream", normal_hint=(0, 0, -1))
    ribbon(group, "Cream spiral back",
           [[(px, py, 2 * z - pz) for px, py, pz in edge] for edge in edges],
           "cream", normal_hint=(0, 0, 1))


def entry():
    group = "Entry"
    for z in (2.65, 3.45, 4.25):
        tile(group, "Start tile", (0, .012, z), (1.56, .021, .62), .014, "fern")
        for side in (-1, 1):
            tile(group, "Forward chevron", (.205 * side, .04, z), (.51, .042, .16),
                 .035, "lime", -side * .56)
    for x in (-3.8, 3.8):
        tube(group, "Gate column", (x, 0, 7.45), (x, 3.78, 7.45), .22, "berry")
        for y in (.18, .82, 1.46, 2.1, 2.74, 3.38):
            tube(group, "Stripe", (x, y, 7.45), (x, y + .28, 7.45), .232, "sherbet")
        orb(group, "Gate finial", (x, 3.82, 7.45), (.29, .29, .29), "lemon")
    tile(group, "Scalloped warm frame", (0, 3.2, 7.45), (6.9, 1.31, .48), .22, "berry")
    tile(group, "Cream sign face", (0, 3.23, 7.20), (6.61, 1.08, .26), .124, "cream")
    for x in (-2.9, 2.9):
        orb(group, "Sign button", (x, 3.22, 7.06), (.15, .15, .065), "sherbet")
    tile(group, "Status frame", (-2.5, 1.48, 6.50), (2.65, 1.82, .34), .16, "cream")
    tile(group, "Status face", (-2.5, 1.48, 6.30), (2.45, 1.62, .18), .087, "plum")
    tube(group, "Status stand", (-2.5, 0, 6.54), (-2.5, .9, 6.54), .13, "berry")
    tile(group, "Live help frame", (2.60, 1.50, 6.50), (3.75, 1.40, .34), .14, "cream")
    tile(group, "Live help face", (2.60, 1.50, 6.30), (3.55, 1.20, .18), .075, "plum")
    tube(group, "Live help stand", (2.60, 0, 6.54), (2.60, 1.05, 6.54), .13, "berry")


def field():
    group = "Landing"
    tile(group, "Rule-matched lime edge", (0, .009, 18), (18, .018, 18), .008, "lime")
    tile(group, "Green landing surface", (0, .024, 18), (17.30, .014, 17.30), .005, "leaf")
    for x in (-8.1, -4.05, 0, 4.05, 8.1):
        for z in (9.6, 26.4):
            tile(group, "Range ticks", (x, .036, z), (.12, .006, .27), .002, "mint")
    ring(group, "Aim circle", 15, .042, 2.35, 2.18, "mint")
    ring(group, "Aim center", 15, .042, .72, .60, "mint")
    for x in (-9.65, 9.65):
        tube(group, "Landing pennant post", (x, 0, 9.23), (x, 2.38, 9.23), .076, "fern")
        orb(group, "Lime finial", (x, 2.41, 9.23), (.13, .13, .13), "lime")
        side = 1 if x < 0 else -1
        for reverse in (False, True):
            edges = [[(x + side * t, low, 9.23 + d), (x + side * t, high, 9.23 + d)]
                     for t, low, high, d in ((0, 1.63, 2.27, 0), (.52, 1.74, 2.19, .08),
                                             (1.19, 1.98, 2.01, 0))]
            ribbon(group, "Lime pennant", [edge[::-1] for edge in edges] if reverse else edges, "lime")


def scenery():
    rng = random.Random(908)
    for side in (-1, 1):
        group = "LeftCandy" if side == -1 else "RightCandy"
        for i in range(8):
            z = 4.5 + i * 3.53
            x = side * (15.5 + rng.uniform(-.5, 1.4))
            height = rng.uniform(2, 5.8)
            orb(group, "Candy ridge", (x, height * .44, z), (2.7, height * .64, 2.8),
                ("lilac", "sherbet", "blueberry")[i % 3], tilt=rng.uniform(-.3, .3), faceted=True)
            if i in (0, 2, 4, 6):
                front = side * 13.85
                layer_height = .65 + .24 * i
                tile(group, "Shortbread block", (front, layer_height * .5, z),
                     (1.72, layer_height, 2.12), .19, "toffee", side * .16)
                tile(group, "Whipped glaze", (front, layer_height, z),
                     (1.77, .31, 2.17), .14, ("cream", "sherbet")[side < 0], side * .16)
                for j in range(5):
                    tile(group, "Sugar sprinkle",
                         (front + rng.uniform(-.55, .55), layer_height + .17,
                          z + rng.uniform(-.75, .75)),
                         (.10, .10, .26), .04, ("berry", "lemon", "sky")[j % 3], rng.random() * pi)
        for i, (z, height, radius) in enumerate(((8, 3.6, 1.15), (17, 4.0, .92), (26, 5.1, 1.24))):
            lollipop(group, side * (13.8 + i * .65), height, z, radius,
                     ("sherbet", "sky", "lilac")[(i + (side > 0)) % 3])
    for i in range(9):
        x = (i - 4) * 4.28
        height = 3.4 + 3.4 * abs(x) / 17 + rng.uniform(0, 1.5)
        orb("RearCandy", "Candy canyon", (x, height * .39, 33 + rng.random() * 3),
            (3.5, height * .65, 4.1), ("blueberry", "lilac", "sherbet")[i % 3], faceted=True)
        if i % 2 == 0:
            orb("RearCandy", "Frosting peak", (x, height * .91, 33.5),
                (1.6, .65, 1.3), "cream", faceted=True)
    for x, y, z in ((-21, 10, 33), (-8, 11, 40), (10, 10, 40), (19, 12, 30)):
        for j, (dx, dy) in enumerate(((-1.75, 0), (0, .62), (1.7, -.22))):
            orb("RearCandy", "Marshmallow cloud", (x + dx, y + dy, z),
                (2, .80 + .2 * (j == 1), .75), "white", steps=10, rings=6)


def characters():
    group = "Ally"
    orb(group, "Squashed peach body", (0, -.1, 0), (.49, .52, .41), "sherbet")
    orb(group, "Cream bib", (0, -.22, -.29), (.31, .28, .17), "cream")
    for side in (-1, 1):
        orb(group, "Floppy ear", (.31 * side, .52, .05), (.18, .47, .15),
            "sherbet", -side * .5)
        orb(group, "Soft ear insert", (.34 * side, .53, -.079), (.113, .34, .06),
            "berry", -side * .5)
        orb(group, "Cheek", (.25 * side, .015, -.33), (.25, .19, .16), "apricot")
        orb(group, "Partner cheek pad", (.31 * side, .015, -.49), (.094, .052, .014), "lemon")
        orb(group, "Eye", (.162 * side, .223, -.346), (.078, .105, .055), "licorice", steps=10)
        orb(group, "Eye catchlight", (.162 * side - .022, .252, -.397),
            (.023, .029, .014), "white", steps=8, rings=5)
        orb(group, "Paw", (.285 * side, -.47, -.18), (.168, .122, .204), "cream")
    orb(group, "Smile", (0, -.043, -.442), (.11, .112, .055), "licorice")
    orb(group, "Tongue", (0, -.094, -.482), (.066, .039, .023), "berry")
    orb(group, "Nose", (0, .061, -.462), (.069, .043, .039), "berry")
    orb(group, "Puff tail", (0, -.29, .39), (.19, .19, .16), "cream")
    # The carrier's body pickup cue stays inside the 35cm root radius at scale .5.
    orb(group, "Pickup palm", (0, -.27, -.47), (.098, .085, .018), "pickup",
        steps=10, rings=5)
    for x, y in ((-.087, -.16), (-.03, -.13), (.03, -.13), (.087, -.16)):
        orb(group, "Pickup finger", (x, y, -.477), (.023, .071, .016), "pickup",
            steps=8, rings=5)
    orb(group, "Pickup thumb", (-.12, -.26, -.476), (.052, .026, .015), "pickup",
        steps=8, rings=5)

    group = "Enemy"
    orb(group, "Blueberry blob", (0, -.26, 0), (.57, .67, .46), "plum", faceted=True)
    orb(group, "Lavender face", (0, -.21, -.34), (.4, .32, .17), "lilac")
    for side in (-1, 1):
        orb(group, "Candy cone ear", (.36 * side, .34, .015), (.15, .28, .13),
            "lemon", -side * .35, faceted=True)
        orb(group, "Flat foot", (.35 * side, -.78, -.13), (.235, .17, .27), "blueberry")
        orb(group, "Eye", (.15 * side, -.14, -.484), (.081, .061, .043),
            "licorice", side * .23, steps=10)
    orb(group, "Mouth", (0, -.35, -.499), (.122, .041, .028), "licorice", steps=10)


def arena_post():
    group = "ArenaPost"
    tile(group, "Candy post core", (0, 0, 0), (.97, 1, .97), .025, "berry")
    for y in (-.39, -.22, -.05, .12, .29, .46):
        tile(group, "Cream band", (0, y, 0), (1, .067, 1), .023, "cream")


def coop_shield():
    # Normalized mesh. The code-owned marker supplies world width/height/depth.
    group = "CoopShield"
    for x in (-.48, -.36, -.24, -.12, 0, .12, .24, .36, .48):
        tile(group, "Shield vertical rail", (x, 0, 0), (.006, .96, .75), .002, "sky")
    for y in (-.48, .48):
        tile(group, "Shield edge", (0, y, 0), (.99, .022, .86), .004, "sky")
    for x in (-.33, .33):
        orb(group, "Partner lock light", (x, .30, -.48), (.028, .07, .06),
            "lemon", steps=8, rings=5)


def coop_touch_panel():
    # Open hand target avoids covering the tutorial behind it. Gameplay keeps the same marker/size.
    group = "CoopTouchPanel"
    for x in (-.47, .47):
        tile(group, "Panel side", (x, 0, 0), (.035, .975, .8), .009, "white")
    for y in (-.47, .47):
        tile(group, "Panel edge", (0, y, 0), (.975, .035, .8), .009, "white")


def export_group(group, objects):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.duplicate()
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = group
    mesh = obj.data
    colors = mesh.color_attributes.new(name="CandyColor", type="FLOAT_COLOR", domain="CORNER")
    light = Vector((-.42, -.55, .72)).normalized()
    for face in mesh.polygons:
        base = mesh.materials[face.material_index].diffuse_color
        diffuse = max(0, light.dot(face.normal))
        shade = .70 + .30 * diffuse
        for corner in face.loop_indices:
            colors.data[corner].color = tuple(shade * channel for channel in base[:3]) + (1,)
    mesh.materials.clear()
    bpy.ops.export_scene.fbx(filepath=str(MODELS / (group + ".fbx")), use_selection=True,
                             object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                             use_mesh_modifiers=True, colors_type="LINEAR", use_triangles=True)
    bpy.data.objects.remove(obj, do_unlink=True)


def sky():
    width, height = 512, 256
    pixels = array("f")
    horizon = tuple(linear(v) for v in (.76, .90, .98))
    top = tuple(linear(v) for v in (.33, .62, .92))
    for y in range(height):
        factor = min(1, max(0, (y / (height - 1) - .47) * 2.55)) ** .73
        rgb = tuple(a + (b - a) * factor for a, b in zip(horizon, top))
        pixels.extend(array("f", (*rgb, 1)) * width)
    image = bpy.data.images.new("Blue raspberry sky", width, height, alpha=False, float_buffer=True)
    image.pixels.foreach_set(pixels)
    image.filepath_raw = str(MODELS / "CandySky.png")
    image.file_format = "PNG"
    image.save()


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for name, hex_rgb in PALETTE.items():
        material = bpy.data.materials.new(name)
        material.diffuse_color = (*[linear(int(hex_rgb[i:i+2], 16) / 255) for i in (0, 2, 4)], 1)
    entry()
    field()
    scenery()
    characters()
    arena_post()
    coop_shield()
    coop_touch_panel()
    source = bpy.context.collection
    for group, objects in groups.items():
        collection = bpy.data.collections.new(group)
        bpy.context.scene.collection.children.link(collection)
        for obj in objects:
            collection.objects.link(obj)
            source.objects.unlink(obj)
        export_group(group, objects)
    sky()
    bpy.ops.object.select_all(action="DESELECT")
    # Put the source characters on a separate staging area, after exporting their centred meshes.
    for group, offset in (("Ally", -4), ("Enemy", 4), ("ArenaPost", 7)):
        for obj in groups[group]:
            obj.location.x += offset
            obj.location.y -= 5
            obj.location.z += 1
    bpy.context.scene.view_settings.view_transform = "Standard"
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                view = area.spaces.active
                view.shading.color_type = "MATERIAL"
                view.region_3d.view_location = Vector(point(0, 0, 15))
                view.region_3d.view_distance = 45
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "SquishySquad.blend"), compress=True)


if __name__ == "__main__":
    main()
