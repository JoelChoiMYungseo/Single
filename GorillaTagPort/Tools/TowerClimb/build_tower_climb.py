"""Build the Tower Climb Blender source and Unity meshes in Blender 4.3+."""

import json
from array import array
from collections import defaultdict
from math import cos, pi, sin, tau
from pathlib import Path
from random import Random

import bpy
from mathutils import Matrix, Vector


HERE = Path(__file__).resolve().parent
OUTPUT = HERE.parents[1] / "Assets/Port/TowerClimb"
PALETTE = {
    "Joint": "704137",
    "Ruin": "A85B3C",
    "Clay": "BF7449",
    "Sandstone": "DB9962",
    "Paving": "BA825B",
    "Ledge": "E9B577",
    "Edge": "FFD798",
    "Jade": "19755C",
    "Green": "68DE8C",
    "Mint": "C9FFD1",
    "CliffShade": "755365",
    "Cliff": "A06C72",
    "CliffLight": "B98076",
    "Distant": "A396B6",
    "Scrub": "898048",
    "Banner": "A53838",
    "Ochre": "EFB762",
}


class Geometry:
    def __init__(self):
        self.parts = defaultdict(lambda: ([], []))

    def poly(self, material, points, faces):
        vertices, polygons = self.parts[material]
        offset = len(vertices)
        vertices.extend((x, -z, y) for x, y, z in points)
        polygons.extend(tuple(offset + i for i in face) for face in faces)

    def skin(self, lower, upper, colors):
        sides = len(lower)
        for i, material in enumerate(colors):
            j = (i + 1) % sides
            self.poly(material, (lower[i], lower[j], upper[j], upper[i]), [(0, 1, 2, 3)])

    def cap(self, material, contour, up=True):
        order = tuple(range(len(contour)))
        self.poly(material, contour, [order if up else order[::-1]])

    def solid(self, lower, upper, sides, top, bottom=None):
        self.skin(lower, upper, sides)
        self.cap(top, upper)
        self.cap(bottom or sides[0], lower, up=False)

    def block(self, x, y, z, width, height, depth, side, top, rim=None):
        """The upper grip edge sits on the collision box. Cut facets underneath it."""
        low = rect(x, y - height / 2, z, width * .94, depth * .94, .08)
        lip = rect(x, y + height / 2 - min(.065, height * .32), z, width, depth, .035)
        high = rect(x, y + height / 2, z, width, depth, .035)
        self.cap(side, low, up=False)
        self.skin(low, lip, [side, side, side, side, "Joint", side, side, side])
        self.skin(lip, high, [rim or side] * 8)
        if rim:
            inset = rect(x, y + height / 2, z, width - .16, depth - .16, .035)
            self.skin(high, inset, [rim] * 8)
            self.cap(top, inset)
        else:
            self.cap(top, high)

    def export_objects(self, collection, materials):
        for material, (vertices, faces) in self.parts.items():
            mesh = bpy.data.meshes.new(material)
            mesh.from_pydata(vertices, [], faces)
            mesh.update()
            mesh.materials.append(materials[material])
            obj = bpy.data.objects.new(material, mesh)
            collection.objects.link(obj)
            obj.select_set(True)
        return list(collection.objects)


def rect(x, y, z, width, depth, cut):
    w, d = width / 2, depth / 2
    c = min(w * .4, d * .4, cut)
    return [(x + dx, y, z + dz) for dx, dz in (
        (-w + c, -d), (-w, -d + c), (-w, d - c), (-w + c, d),
        (w - c, d), (w, d - c), (w, -d + c), (w - c, -d))]


def circle(x, y, z, radius, count=12):
    return [(x + radius * sin(tau * i / count), y,
             z + radius * cos(tau * i / count)) for i in range(count)]


def shaft(geo, x, height, rng):
    """Coursed masonry with narrow dark joints and corbel bands below the steps."""
    y = -.2
    row = 0
    while y < height - .045:
        radius = .55 - .07 * max(y, 0) / height
        upper = min(y + rng.uniform(.47, .68), height - .035)
        lower_ring = circle(x, y + .014, 6, radius * .98)
        upper_ring = circle(x, upper - .012, 6, radius)
        stone = rng.choices(["Ruin", "Clay", "Sandstone"], weights=(3, 5, 2), k=12)
        geo.solid(lower_ring, upper_ring, stone, "Clay")
        joint = circle(x, upper + .015, 6, radius * .91)
        geo.skin(upper_ring, joint, ["Joint"] * 12)
        if row % 4 == 0:
            geo.solid(circle(x, y + .11, 6, radius * .98),
                      circle(x, y + .23, 6, radius + .055), ["Sandstone"] * 12, "Ledge")
        y = upper + .01
        row += 1


def chevron(geo, x, z):
    points = [(-.48, -.20), (0, .06), (.48, -.20),
              (.48, -.02), (0, .24), (-.48, -.02)]
    geo.cap("Green", [(x + dx, .018, z + dz) for dx, dz in reversed(points)])


def summit(geo, x, y):
    geo.block(x, y, 6, 3.5, .4, 3.5, "Jade", "Green", "Mint")
    # A flat compass inlay is visible against solid jade from the summit.
    for angle in range(4):
        a = angle * pi / 2
        points = [(0, .13), (-.18, .4), (0, .79), (.18, .4)]
        rotated = [(x + dx * cos(a) + dz * sin(a), y + .2015,
                    6 - dx * sin(a) + dz * cos(a)) for dx, dz in points]
        geo.cap("Jade", rotated)


def route(stage, rng, layout):
    x = 12 * stage
    count = 20 + stage * 4
    width = (1.8, 1.6, 1.4)[stage]
    zone = Geometry()

    def collider(name, center, size):
        def vector(values):
            return dict(zip("xyz", (round(value, 4) for value in values)))
        layout.append(dict(name=name, center=vector(center), size=vector(size)))

    suffix = "" if stage == 0 else f"_L{stage + 1}"
    ground_depth = 5 if stage == 0 else 8
    collider("StartGround" + suffix, (x, -.25, 6), (7, .5, ground_depth))
    zone.block(x, -.25, 6, 7, .5, ground_depth, "Ruin", "Paving")
    if stage == 0:
        collider("EntryBridge", (0, -.25, 2.5), (2.8, .5, 5))
        # StartGround occupies the end of the bridge at z=3.5–5.
        zone.block(0, -.25, 1.75, 2.8, .5, 3.5, "Clay", "Sandstone")
        for z in (.72, 1.23):
            for side in (-1, 1):
                zone.cap("Ledge", rect(side * 1.03, .002, z, .22, .045, .004))
    for z in (2.45, 3.03, 3.64):
        chevron(zone, x, z)
    for side in (-1, 1):
        for z in (4.2, 5.05, 5.9, 6.75, 7.6):
            zone.cap("Sandstone", rect(x + side * 3.12, .002, z, .27, .77, .035))
    # The existing status text sits on a marker at the side of the start deck.
    zone.block(x + 1.90, .39, 4.04, .40, .78, .25, "Ruin", "Clay")
    zone.block(x + 1.90, .99, 4.04, 1.72, .52, .24, "Joint", "Sandstone")

    y_goal = .65 * count + .3
    shaft(zone, x, y_goal, rng)
    corners = ((-.85, 5.25), (.85, 5.25), (.85, 6.75), (-.85, 6.75))
    for i in range(count):
        dx, z = corners[i % 4]
        y = .65 * (i + 1) - .16
        name = f"Step_{i + 1:02d}" if stage == 0 else f"L{stage + 1}_Step_{i}"
        collider(name, (x + dx, y, z), (width, .32, width))
        zone.block(x + dx, y, z, width, .32, width,
                   "Clay" if i % 4 != 3 else "Ruin", "Ledge", "Edge")
    collider("GoalPlatform" + suffix, (x, y_goal, 6), (3.5, .4, 3.5))
    summit(zone, x, y_goal)
    return zone


def mesa(geo, rng, x, z, w, d, top, distant=False):
    count = 7
    angles = [tau * (i + rng.uniform(-.16, .16)) / count for i in range(count)]
    outline = [(sin(a) * rng.uniform(.83, 1.12), cos(a) * rng.uniform(.82, 1.1)) for a in angles]

    def stratum(y, scale, drift):
        return [(x + dx * w * scale + drift, y + rng.uniform(-.45, .45),
                 z + dz * d * scale) for dx, dz in outline]

    rings = [stratum(-16, 1.21, -.35), stratum(top - 7, 1.11, -.4),
             stratum(top - 4.5, .89, .12), stratum(top - 3.8, .94, .13),
             stratum(top - .55, .81, .19), stratum(top, .68, .2)]
    face_colors = rng.choices(["CliffShade", "Cliff", "CliffLight"], k=count)
    for i, (lower, upper) in enumerate(zip(rings, rings[1:])):
        colors = ["Distant"] * count if distant else face_colors
        if i == 2 and not distant:
            colors = ["CliffLight"] * count
        if i == 4 and not distant:
            colors = ["Scrub" if rng.random() < .48 else c for c in face_colors]
        for j, color in enumerate(colors):
            k = (j + 1) % count
            geo.poly(color, [lower[j], lower[k], upper[k], upper[j]], [(0, 1, 2), (0, 2, 3)])
    geo.cap("Distant" if distant else "Scrub", rings[-1])


def arch(geo, x, y, z, radius):
    segment_count = 9
    for side in (-1, 1):
        for row in range(12):
            height = y + 6.5 - row * 1.35
            geo.block(x + side * (radius + .39), height, z,
                      .99, 1.35, 1.25, "Ruin" if row % 2 else "Clay", "Clay")

    def voussoir(a, b, inner, outer):
        return [(x + cos(t) * r, y + 7.1 + sin(t) * r)
                for t, r in [(a, inner), (b, inner), (b, outer), (a, outer)]]

    for i in range(segment_count):
        profile = voussoir(pi * i / segment_count + .008,
                           pi * (i + 1) / segment_count - .008, radius, radius + .89)
        points = [(px, py, z + dz) for dz in (-.65, .65) for px, py in profile]
        geo.poly("Sandstone" if i % 3 == 1 else "Clay", points,
                 [(0, 1, 2, 3), (7, 6, 5, 4)] +
                 [(j, j + 4, (j + 1) % 4 + 4, (j + 1) % 4) for j in range(4)])
    geo.block(x, y + 7.1 + radius + .69, z, 2 * radius + 1.86, .33, 1.55, "Clay", "Ledge")
    start = y + 7.1 + radius + .77
    profile = [(x - .43, start), (x + .43, start), (x + .39, start - 2.03),
               (x + .06, start - 1.81), (x - .27, start - 2.26)]
    banner = [(px, py, z - .86 - (i % 2) * .045) for i, (px, py) in enumerate(profile)]
    geo.poly("Banner", banner, [(0, 2, 1), (0, 3, 2), (0, 4, 3),
                                (0, 1, 2), (0, 2, 3), (0, 3, 4)])
    geo.poly("Ochre", [(x - .34, start - .26, z - .909), (x + .34, start - .26, z - .909),
                       (x + .34, start - .33, z - .909), (x - .34, start - .33, z - .909)],
             [(0, 1, 2, 3)])


def canyon(rng):
    near, far = Geometry(), Geometry()
    for x, z, w, d, top in (
        (-5.5, 13.5, 2.8, 2.1, 13.4), (-8.6, 10, 2.6, 3.5, 7.6),
        (-11, 2.6, 3.2, 3.3, 9.2), (5, 17.1, 2.9, 3, 9.4),
        (12.6, 20, 3.2, 3.3, 13.7), (19.3, 16.8, 2.7, 3.0, 8.4),
        (29.5, 16.3, 3.3, 3.4, 13.7), (34, 7, 3.5, 3.2, 10.4),
    ):
        mesa(near, rng, x, z, w, d, top)
    for i in range(15):
        mesa(far, rng, -36 + i * 5.7, 29 + rng.uniform(-2, 10),
             rng.uniform(3.2, 5), rng.uniform(3.5, 7), rng.uniform(9, 29), distant=True)
    for x, y, z, radius in ((.7, -.9, 14.8, 2.5), (8.0, -.2, 15.0, 2.35),
                            (15.4, .5, 15.3, 2.55), (24.5, 1.2, 16.1, 2.7)):
        arch(near, x, y, z, radius)
    # Rock beneath each freestanding course, clear of all playable upper surfaces.
    for x in (0, 12, 24):
        mesa(near, rng, x, 6.4, 3.6, 3.8, -1)
    return {"CanyonRim": near, "DistantMesas": far}


def paint_sky():
    width, height = 512, 256
    image = bpy.data.images.new("CanyonSky", width=width, height=height, alpha=False)
    bands = (
        (0., (.28, .22, .35)),
        (.37, (.48, .37, .49)),
        (.49, (.92, .69, .56)),
        (.55, (.85, .64, .64)),
        (.67, (.51, .51, .72)),
        (1., (.32, .41, .66)),
    )
    pixels = array("f")
    for row in range(height):
        v = row / (height - 1)
        for (low, a), (high, b) in zip(bands, bands[1:]):
            if v <= high:
                t = (v - low) / (high - low)
                base_color = tuple(first + (last - first) * t for first, last in zip(a, b))
                break
        for column in range(width):
            longitude = tau * column / width
            # Sparse bands of illuminated wisps in the lower sky.
            cloud_y = .593 + .015 * sin(3 * longitude) + .007 * sin(11 * longitude)
            opening = max(0., .38 + .38 * sin(5 * longitude) + .24 * cos(17 * longitude))
            cloud = max(0., 1. - abs(v - cloud_y) * 116) * opening * .29
            pixels.extend((*[c + (w - c) * cloud for c, w in zip(base_color, (1., .83, .76))], 1.))
    image.pixels.foreach_set(pixels)
    image.file_format = "PNG"
    image.filepath_raw = str(OUTPUT / "CanyonSky.png")
    image.save()
    bpy.data.images.remove(image)


def export_unity_obj(path, objects):
    # Unity's OBJ importer reflects X. Pre-reflect the export and keep the .blend in map coordinates.
    mirror = Matrix.Diagonal((-1., 1., 1., 1.))
    for obj in objects:
        obj.data.transform(mirror)
        obj.data.flip_normals()
    try:
        bpy.ops.wm.obj_export(filepath=str(path), export_selected_objects=True,
                              export_materials=False, export_object_groups=True, export_uv=False,
                              export_triangulated_mesh=True, forward_axis="NEGATIVE_Z", up_axis="Y")
    finally:
        for obj in objects:
            obj.data.transform(mirror)
            obj.data.flip_normals()
    lines = path.read_text(encoding="utf-8").splitlines()
    # Use the material name even when Blender disambiguates duplicate object names.
    groups = {f"{obj.name}_Mesh": obj.data.materials[0].name for obj in objects}
    path.write_text("\n".join(f"g {groups[line[2:]]}" if line.startswith("g ") else line
                              for line in lines) + "\n", encoding="utf-8")


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.name = "Tower Climb"
    bpy.context.preferences.filepaths.save_version = 0
    OUTPUT.mkdir(parents=True, exist_ok=True)
    materials = {}
    for name, value in PALETTE.items():
        def linear(value):
            srgb = int(value, 16) / 255
            return srgb / 12.92 if srgb < .04045 else ((srgb + .055) / 1.055) ** 2.4
        rgba = tuple(linear(value[i:i + 2]) for i in (0, 2, 4)) + (1,)
        material = bpy.data.materials.new(name)
        material.diffuse_color = rgba
        material.use_nodes = True
        shader = next(node for node in material.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
        shader.inputs["Base Color"].default_value = rgba
        shader.inputs["Roughness"].default_value = .9
        materials[name] = material

    rng = Random(8327)
    boxes = []
    names = ("Tower01", "Tower02", "Tower03")
    models = {name: route(stage, rng, boxes) for stage, name in enumerate(names)}
    models.update(canyon(rng))
    for name, geometry in models.items():
        bpy.ops.object.select_all(action="DESELECT")
        collection = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(collection)
        objects = geometry.export_objects(collection, materials)
        export_unity_obj(OUTPUT / f"{name}.obj", objects)
        print(f"{name}: {sum(len(obj.data.polygons) for obj in objects)} source polygons")
    layout = dict(models=list(models), boxes=boxes,
                  palette=[dict(name=name, rgb=value) for name, value in PALETTE.items()])
    (OUTPUT / "TowerClimbLayout.json").write_text(json.dumps(layout, indent=2) + "\n",
                                                encoding="utf-8")
    paint_sky()
    bpy.ops.object.select_all(action="DESELECT")
    view = Vector((11.8, -6, 8.9)) - Vector((9.2, 15.5, 1.6))
    rotation = view.to_track_quat("-Z", "Y")
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                area.spaces.active.shading.color_type = "MATERIAL"
                area.spaces.active.region_3d.view_rotation = rotation
                area.spaces.active.region_3d.view_distance = 36
                area.spaces.active.region_3d.view_location = (11.8, -6, 8.9)
    bpy.ops.wm.save_as_mainfile(filepath=str(HERE / "TowerClimb.blend"), compress=True)


if __name__ == "__main__":
    build()
