"""Run with Blender 4.3: blender -b --factory-startup -t 4 -P build_echo_cave.py."""

import json
import math
import random
from pathlib import Path

import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parents[2]
TOOLS = Path(__file__).resolve().parent
UNITY = ROOT / "Assets/Port/EchoEscape"
RNG = random.Random(641209)

ROCK = ("1e1436", "30204b", "39245b", "452965", "523177", "271944", "35234f")
FLOOR = ("2e2245", "39264e", "432e5b", "362b52", "503363", "392444", "30233f")
AMETHYST = ("35216c", "612e92", "7e42b4", "a254cb", "b975e0", "ce98f2", "864bbd")
PULSE = ("4b246d", "7b2fac", "b449df", "d36df0", "e990fb", "ffd0ff", "a746d0")
TIMBER = ("3a2242", "573048", "854c5b", "a45c6a", "6a3a54")
OBSIDIAN = ("140f24", "221532", "2c1941", "3b2351", "4e2b66")


def blender_point(point):
    x, height, depth = point
    return (x, -depth, height)


def linear(channel):
    return channel / 12.92 if channel <= .04045 else ((channel + .055) / 1.055) ** 2.4


def color(hex_rgb):
    return tuple(linear(int(hex_rgb[i:i+2], 16) / 255) for i in (0, 2, 4))


class Model:
    def __init__(self, name):
        self.name = name
        self.points = []
        self.faces = []
        self.colors = []

    def add(self, points, faces, colors):
        first = len(self.points)
        self.points.extend(points)
        self.faces.extend(tuple(first + index for index in face) for face in faces)
        self.colors.extend(colors)

    def make(self, collection):
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata([blender_point(p) for p in self.points], [], self.faces)
        mesh.update()
        paint = mesh.color_attributes.new(name="Facet color", type="FLOAT_COLOR", domain="CORNER")
        for face, shade in zip(mesh.polygons, self.colors, strict=True):
            for index in face.loop_indices:
                paint.data[index].color = (*color(shade), 1)
        mesh.materials.append(facet_material)
        obj = bpy.data.objects.new(self.name, mesh)
        collection.objects.link(obj)
        return obj


def crystal(model, base, height, radius, lean, palette, angle):
    x, y, z = base
    dx, dz = lean
    radial = [angle + i * math.tau / 6 for i in range(6)]
    points = []
    for ratio, width in ((0, .76), (.18, 1), (.73, .88)):
        for phase in radial:
            points.append((x + dx * ratio + radius * width * math.cos(phase),
                           y + height * ratio,
                           z + dz * ratio + radius * width * math.sin(phase)))
    points.append((x + dx + radius * .12, y + height, z + dz))
    faces, shades = [(0, 1, 2, 3, 4, 5)], [palette[0]]
    for i in range(6):
        j = (i + 1) % 6
        faces.extend(((i, i+6, j+6, j), (i+6, i+12, j+12, j+6), (i+12, 18, j+12)))
        shades.extend((palette[i % 3], palette[i], palette[min(len(palette)-1, i+1)]))
    if height < 0:
        faces = [face[::-1] for face in faces]
    model.add(points, faces, shades)


def lump(model, center, radii, palette, detail=1, angle=0):
    """Make a low-poly closed volume with Blender's icosphere topology."""
    import bmesh

    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=detail, radius=1)
    bm.verts.index_update()
    cos, sin = math.cos(angle), math.sin(angle)
    points = [tuple(Vector(center) + Vector((v.co.x*radii[0]*cos - v.co.z*radii[1]*sin,
                                            v.co.x*radii[0]*sin + v.co.z*radii[1]*cos,
                                            -v.co.y*radii[2]))) for v in bm.verts]
    faces, shades = [], []
    for face in bm.faces:
        normal = face.normal
        light = max(0, normal.dot(Vector((.25, -.64, .73))))
        shade = min(len(palette)-1, int(light * len(palette) + RNG.random() * 1.7))
        faces.append(tuple(v.index for v in face.verts))
        shades.append(palette[shade])
    model.add(points, faces, shades)
    bm.free()


def timber(model, start, end, width, depth):
    start, end = Vector(start), Vector(end)
    axis = (end - start).normalized()
    across = Vector((axis.y, -axis.x, 0)) * width / 2
    deep = Vector((0, 0, depth / 2))
    corners = (across+deep, across-deep, -across-deep, -across+deep)
    points = [tuple(at + v) for at in (start, end) for v in corners]
    faces = [(3, 2, 1, 0), (4, 5, 6, 7)] + [
        (i, (i+1) % 4, (i+1) % 4+4, i+4) for i in range(4)]
    model.add(points, faces, [TIMBER[i] for i in (0, 1, 3, 1, 2, 0)])


def floor_patch(model, coordinates, shade, y=.012):
    area = sum(x1*z2-x2*z1 for (x1,z1),(x2,z2) in zip(coordinates, coordinates[1:]+coordinates[:1]))
    indices = tuple(range(len(coordinates)))
    model.add([(x, y, z) for x, z in coordinates], [indices[::-1] if area > 0 else indices], [shade])


def ribbons(model, rings):
    for near, far in zip(rings, rings[1:]):
        for i in range(len(near)-1):
            points = [near[i], far[i], far[i+1], near[i+1]]
            # The inner winding looks into the playable corridor.
            faces = [(0, 2, 1), (0, 3, 2)] if RNG.random() < .5 else [(0, 3, 1), (3, 2, 1)]
            shade = RNG.randrange(len(ROCK))
            model.add(points, faces, [ROCK[shade], ROCK[(shade+RNG.choice((1, 2, 6))) % len(ROCK)]])


def floor(model, near, far):
    for z in range(near, far):
        half = 3 if z < 2 else 4
        cols = (-half, -2.18, -.78, .67, 2.21, half)
        for left, right in zip(cols, cols[1:]):
            tip = (RNG.uniform(left+.13, right-.13), z+RNG.uniform(.23,.77))
            points = [(left,z), (right,z), (right,z+1), (left,z+1)]
            main = RNG.randrange(len(FLOOR))
            for n in range(4):
                shade = FLOOR[(main + RNG.choice((0, 0, 1))) % len(FLOOR)]
                floor_patch(model, [points[n], points[(n+1)%4], tip], shade,
                            .005 if z < 48 else .004)


def markings(model, near, far):
    if near == 0:
        for z in (2.62, 3.42, 4.22):
            floor_patch(model, [(-.64,z-.28),(0,z+.2),(.64,z-.28),(.47,z-.33),
                                (0,z-.01),(-.47,z-.33)], "55ef9b", .019)
    for i in range(5):
        x, z = (-2.5 if i % 2 == 0 else 2.5), 12 + i * 8
        if near <= z < far:
            for side in (-1, 1):
                floor_patch(model, [(x-.97,z+side*1.00),(x+.97,z+side*1.00),
                                    (x+.82,z+side*1.08),(x-.82,z+side*1.08)], "775284", .021)
                floor_patch(model, [(x+side*1.00,z-.95),(x+side*1.00,z+.95),
                                    (x+side*1.08,z+.80),(x+side*1.08,z-.80)], "694473", .021)
    if far == 52:
        for side in (-1, 1):
            floor_patch(model, [(side*3.1,48.4),(side*3.25,48.4),
                                (side*3.25,53.8),(side*3.1,53.8)], "58e7e6", .057)
        for z in (48.4, 53.65):
            floor_patch(model, [(-3.1,z),(3.1,z),(3.1,z+.13),(-3.1,z+.13)], "58e7e6", .057)


bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
scene = bpy.context.scene
scene.name = "Echo Escape | Crystal Mine"
facet_material = bpy.data.materials.new("Echo facet colors")
facet_material.use_nodes = True
nodes = facet_material.node_tree.nodes
paint = nodes.new("ShaderNodeVertexColor")
paint.layer_name = "Facet color"
emission = nodes.new("ShaderNodeEmission")
links = facet_material.node_tree.links
links.new(paint.outputs["Color"], emission.inputs["Color"])
links.new(emission.outputs["Emission"], next(n for n in nodes if n.type == "OUTPUT_MATERIAL").inputs["Surface"])

names = ("CavernEntry", "CavernMiddle", "CavernExit")
cave = bpy.data.collections.new("Cavern | Unity coordinates")
trial = bpy.data.collections.new("Pulse cover and hunter | placement preview")
scene.collection.children.link(cave)
scene.collection.children.link(trial)
profile = ((-5.35,-.5),(-4.32,.28),(-4.46,1.68),(-4.06,3.08),(-3.6,4.53),
           (-1.94,5.64),(.17,6.2),(2.18,5.32),(3.7,4.48),(4.26,3.32),
           (4.1,1.71),(4.55,.35),(5.7,-.5))
rings = [[(x+RNG.uniform(-.24,.24), y+RNG.uniform(-.25,.25), z+RNG.uniform(-.4,.4))
          for x,y in profile] for z in range(-2,57,3)]
models = []
for index, (name, near, far) in enumerate(zip(names, (0,17,35), (17,35,52))):
    model = Model(name)
    ribbons(model, rings[(0,6,12)[index]:(7,13,len(rings))[index]])
    floor(model, near, far)
    markings(model, near, far)
    for side in (-1, 1):
        for z in range(near+5, far, 5):
            x = side * RNG.uniform(3.98,4.35)
            lump(model, (x,.36,z), (.7,.87,1.1), ROCK, 2, side*.31)
            for j in range(5):
                crystal(model, (x+side*RNG.uniform(-.06,.35),.12+j*.075,z+(j-2)*.43),
                        RNG.uniform(.55,1.35) if j != 2 else RNG.uniform(1.8,2.9),
                        RNG.uniform(.16,.49), (side*.27,(j-2)*.15), AMETHYST, RNG.random())
        for z in (near+9, far-2):
            for j in range(3):
                crystal(model, (side*(2.25+j*.34),5.38-abs(j)*.16,z+j*.36),
                        -RNG.uniform(.72,1.84), RNG.uniform(.24,.46), (side*.19,.25),
                        AMETHYST, RNG.random())
    for z in (near+6, far-3):
        for side in (-1,1):
            timber(model, (side*4.42,-.05,z), (side*3.84,4.35,z),.35,.45)
            timber(model, (side*4.03,3.28,z), (side*2.38,4.45,z),.18,.3)
        timber(model, (-4.17,4.46,z), (4.17,4.46,z),.46,.56)
    if index == 0:
        timber(model, (-1.48,3.2,5.77), (1.48,3.2,5.77), .72, .34)
        for x in (-1.18,1.18):
            timber(model, (x,3.45,5.91), (x,4.28,5.91), .09, .13)
    if index == 2:
        for j in range(11):
            lump(model, (j*.87-4.35, RNG.uniform(1.9,3), RNG.uniform(55.1,56.5)),
                 (RNG.uniform(.98,1.48), RNG.uniform(2.7,3.9), 1.45), ROCK, 2, RNG.uniform(-.34,.34))
        for side in (-1,1):
            for j in range(3):
                crystal(model, (side*(3.42+j*.19),.08,52+j*.91), 1.48-j*.24,
                        .19+j*.07, (side*.21,.12),
                        ("1e5a79","27789a","319fb7","56cbd3","82eade","b0fff0"), .35)
    model.make(cave)
    models.append(model)

cover = Model("SoundCover")
lump(cover, (0,-.34,.015), (.51,.18,.51), ("372242","544064","80558f"), 2)
for point, height, radius, lean in (
    ((.05,-.41,.10),.91,.28,(.09,.09)), ((-.2,-.43,-.081),.74,.22,(-.11,-.04)),
    ((.25,-.39,-.24),.59,.19,(.09,-.08)), ((-.23,-.4,.26),.5,.16,(-.08,.1)),
    ((-.013,-.44,-.32),.42,.13,(-.08,-.06)),
):
    crystal(cover, point, height, radius, lean, PULSE, RNG.random())
cover_obj = cover.make(trial)
for i in range(5):
    sample = cover_obj if i == 0 else bpy.data.objects.new("SoundCover", cover_obj.data)
    if i != 0:
        trial.objects.link(sample)
    sample.name = f"SoundCover_{i}"
    sample.location = blender_point((-2.5 if i % 2 == 0 else 2.5, 1.1, 12+i*8))
    sample.scale = (2,2,2.2)
models.append(cover)

hunter = Model("Hunter")
lump(hunter, (0,-.04,.06), (.78,.43,.55), OBSIDIAN, 2)
lump(hunter, (0,.34,-.29), (.51,.27,.4), OBSIDIAN, 2)
lump(hunter, (0,.25,-.53), (.43,.133,.215), OBSIDIAN[:3], 2)
for side in (-1,1):
    lump(hunter, (side*.66,.062,.12), (.44,.31,.47), OBSIDIAN, 2, -side*.47)
    lump(hunter, (side*.93,-.26,-.17), (.28,.33,.35), OBSIDIAN, 2, side*.28)
    lump(hunter, (side*.95,-.49,-.39), (.30,.13,.30), OBSIDIAN, 2)
    lump(hunter, (side*.35,-.44,.35), (.37,.19,.43), OBSIDIAN, 2)
    # Broad amber slits face the approach, on the silhouette that stays visible.
    lump(hunter, (side*.21,.385,-.642), (.145,.037,.07),
         ("9f261d","ef4527","ff682e","ffad55"), 2, side*.32)
actor = hunter.make(trial)
actor.name = "Opponent"
actor.location = blender_point((0,1,30))
actor.scale = (.7,.7,1.6)
models.append(hunter)

scene.view_settings.view_transform = "Standard"
scene.render.engine = 'BLENDER_EEVEE_NEXT'
scene.render.resolution_x = 1440
scene.render.resolution_y = 900
shots = bpy.data.collections.new("Player eye views")
scene.collection.children.link(shots)
for name, eye, target in (
    ("Entry", (0,1.62,.55), (0,1.25,12)),
    ("Pulse", (.16,1.62,8.1), (-.54,1.28,16)),
    ("Exit", (.25,1.62,41.2), (0,.85,52)),
):
    camera_data = bpy.data.cameras.new(name)
    camera_data.sensor_fit = "VERTICAL"
    camera_data.lens = camera_data.sensor_height / (2 * math.tan(math.radians(59) / 2))
    camera = bpy.data.objects.new(name, camera_data)
    shots.objects.link(camera)
    camera.location = blender_point(eye)
    camera.rotation_euler = (Vector(blender_point(target)) - camera.location).to_track_quat('-Z', 'Y').to_euler()
    if name == "Pulse":
        scene.camera = camera
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == "VIEW_3D":
            area.spaces.active.shading.color_type = "VERTEX"
            area.spaces.active.region_3d.view_perspective = "CAMERA"
            area.spaces.active.region_3d.view_location = blender_point((0,2,14))
            area.spaces.active.region_3d.view_distance = 21

# Unity data comes from the same Blender vertices, loop triangles and facet colors.
# Undo the Blender axis rotation, retaining the face order.
def serialize(model):
    mesh = bpy.data.meshes[model.name]
    mesh.calc_loop_triangles()
    return {
        "name": model.name,
        "points": [{"x": round(v.co.x, 5), "y": round(v.co.z, 5), "z": round(-v.co.y, 5)}
                   for v in mesh.vertices],
        "triangles": [index for tri in mesh.loop_triangles for index in tri.vertices],
        "colors": [model.colors[tri.polygon_index] for tri in mesh.loop_triangles],
    }

UNITY.mkdir(parents=True, exist_ok=True)
(UNITY / "EchoCave.meshes.json").write_text(json.dumps({"models": list(map(serialize, models))},
                                                      separators=(",", ":")) + "\n", encoding="utf-8")
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(TOOLS / "EchoEscape.blend"))
print("Echo triangle counts:", {m.name: len(bpy.data.meshes[m.name].loop_triangles) for m in models})
