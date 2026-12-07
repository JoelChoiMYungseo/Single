"""Regenerate the Survivor Arena Blender source and Unity FBX imports in Blender 4.3."""
from math import cos, exp, pi, sin, tau
from pathlib import Path
from random import Random
import struct
import zlib

import bpy
from mathutils import Vector


SOURCE = Path(__file__).resolve().parent
OUTPUT = SOURCE.parents[1] / "Assets/Port/SurvivorArena"
RANDOM = Random(1711)
SUN = Vector((-.57, .70, -.43)).normalized()


def blend(a, b, factor):
    return tuple(x + (y - x) * factor for x, y in zip(a, b))


def linear(value):
    return value / 12.92 if value < .04045 else ((value + .055) / 1.055) ** 2.4


def varied(color, low=.91, high=1.08):
    power = RANDOM.uniform(low, high)
    return tuple(min(1, c * power) for c in color)


class Mesh:
    def __init__(self):
        self.vertices = []
        self.faces = []
        self.colors = []

    def shape(self, points, faces, color, shade=.27, variation=True):
        start = len(self.vertices)
        # Convert map Y-up coordinates to Blender Z-up and keep outward winding.
        self.vertices.extend((x, z, y) for x, y, z in points)
        for face in faces:
            self.faces.append(tuple(start + i for i in reversed(face)))
            a, b, c = (Vector(points[i]) for i in face[:3])
            facing = max(0, (b - a).cross(c - a).normalized().dot(SUN))
            base = varied(color) if variation else color
            self.colors.append(tuple(linear(v * (1 - shade + shade * facing)) for v in base) + (1,))

    def rings(self, x, z, profile, color, count=7, angle=0, shade=.29):
        points = []
        for y, rx, rz, offset in profile:
            for i in range(count):
                a = angle - i * tau / count
                points.append((x + offset + rx * cos(a), y, z + rz * sin(a)))
        faces = [tuple(reversed(range(count)))]
        for row in range(len(profile) - 1):
            low = row * count
            high = low + count
            for i in range(count):
                j = (i + 1) % count
                faces.append((low + i, low + j, high + j, high + i))
        faces.append(tuple(range(len(points) - count, len(points))))
        self.shape(points, faces, color, shade)

    def box(self, x, y, z, w, h, d, color, angle=0, shade=.29):
        local = [(-w/2, -d/2), (-w/2, d/2), (w/2, d/2), (w/2, -d/2)]
        points = [(x + a*cos(angle) + b*sin(angle), y + dy, z - a*sin(angle) + b*cos(angle))
                  for dy in (-h/2, h/2) for a, b in local]
        self.shape(points, [(3, 2, 1, 0), (4, 5, 6, 7)] +
                   [(i, (i+1)%4, (i+1)%4+4, i+4) for i in range(4)], color, shade)

    def beam(self, start, end, radius, taper, color, sides=6):
        start, end = Vector(start), Vector(end)
        axis = (end - start).normalized()
        right = axis.cross(Vector((0, 0, 1))).normalized()
        if right.length < .01:
            right = axis.cross(Vector((0, 1, 0))).normalized()
        forward = axis.cross(right)
        points = [center + r * (right*cos(i*tau/sides) + forward*sin(i*tau/sides))
                  for center, r in ((start, radius), (end, taper)) for i in range(sides)]
        faces = [tuple(reversed(range(sides))), tuple(range(sides, 2*sides))]
        faces.extend((i, (i+1)%sides, (i+1)%sides+sides, i+sides) for i in range(sides))
        self.shape(points, faces, color)

    def build(self, name, collection, material):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.vertices, [], self.faces)
        mesh.update()
        colors = mesh.color_attributes.new(name="ArenaColor", type="BYTE_COLOR", domain="CORNER")
        for polygon, color in zip(mesh.polygons, self.colors):
            for index in polygon.loop_indices:
                colors.data[index].color = color
        obj = bpy.data.objects.new(name, mesh)
        collection.objects.link(obj)
        mesh.materials.append(material)
        return obj


def rock(mesh, x, y, z, width, height, depth, color, angle):
    mesh.rings(x, z, [(y-height*.10, width*.62, depth*.71, 0),
                      (y+height*.33, width, depth, 0),
                      (y+height*.81, width*.68, depth*.70, width*.15),
                      (y+height, width*.36, depth*.44, width*.24)],
               color, 6, angle, .42)


def fir(mesh, x, z, height, width, distant):
    bark = blend((.31, .22, .18), (.24, .27, .32), distant)
    needles = blend((.24, .38, .29), (.28, .35, .43), distant)
    lean = RANDOM.uniform(-width*.19, width*.19)
    rotation = RANDOM.uniform(0, tau)
    mesh.rings(x, z, [(-.12, width*.20, width*.18, 0),
                      (height*.17, width*.11, width*.12, lean*.18),
                      (height*.79, width*.068, width*.066, lean)], bark, 6, rotation)
    for i in range(4):
        bottom = height * (.24 + i*.163)
        radius = width * (1-i*.17)
        color = blend(needles, (.43, .48, .34), i*.105 * (1-distant))
        mesh.rings(x, z, [(bottom-radius*.17, radius*.49, radius*.48, lean*i/4),
                          (bottom, radius, radius*.90, lean*i/4),
                          (bottom+height*.13, radius*.51, radius*.43, lean*(i+1)/4),
                          (bottom+height*(.35 if i == 3 else .31), radius*.025, radius*.025, lean)],
                   varied(color, .89, 1.15), 7, rotation + .31*i, .37)


def fern(mesh, x, z, size):
    for i in range(5):
        angle = i*tau/5 + RANDOM.uniform(-.24, .24)
        dx, dz = cos(angle), sin(angle)
        length = size * RANDOM.uniform(.7, 1.35)
        top = length * RANDOM.uniform(.44, .80)
        a = (x, -.015, z)
        b = (x+dx*length*.50-dz*size*.20, top*.84, z+dz*length*.50+dx*size*.20)
        c = (x+dx*length, top*.64, z+dz*length)
        d = (x+dx*length*.50+dz*size*.20, top*.78, z+dz*length*.50-dx*size*.20)
        e = (x+dx*length*.52, top, z+dz*length*.52)
        color = varied((.34, .45, .26))
        mesh.shape((a, b, c, d, e), [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4),
                                    (0, 4, 1), (1, 4, 2), (2, 4, 3), (3, 4, 0)], color)


def boundary_positions():
    for side in (-1, 1):
        for z in (3, 8.3, 13.5, 18.7, 23.8, 29):
            corner = z in (3, 29)
            x = side*(13 if corner else 13.80)
            yield x, z, -side, 0, corner
    for x in (-7.8, -2.6, 2.6, 7.8):
        yield x, 29.85, 0, -1, False


def make_lanterns():
    mesh = Mesh()
    timber, metal, brass = (.42, .27, .19), (.23, .17, .17), (.65, .40, .25)
    for x, z, dx, dz, corner in boundary_positions():
        height = 4 if corner else 2.70
        width = .60 if corner else .37
        arm_y = height - .17
        lx = x + dx*.49
        lz = z + dz*.49
        glass_y = arm_y - .45
        mesh.box(x, height/2, z, width, height, width, timber)
        mesh.box(x, .13, z, width+.04, .26, width+.04, metal)
        mesh.box(x, height-.07, z, width+.055, .13, width+.055, brass)
        for offset in (.20, .28):
            mesh.box(x, height-offset, z, width+.035, .036, width+.035, brass)
        mesh.box(x+dx*.28, arm_y, z+dz*.28, .69 if dx else .13, .125, .69 if dz else .13, timber)
        mesh.beam((lx, arm_y, lz), (lx, arm_y-.20, lz), .034, .034, metal)
        mesh.rings(lx, lz, [(glass_y-.24, .148, .148, 0), (glass_y+.21, .157, .157, 0)],
                   (1, .73, .32), 6, pi/6, .09)
        for y in (glass_y-.255, glass_y+.225):
            mesh.rings(lx, lz, [(y-.029, .20, .20, 0), (y+.029, .20, .20, 0)], metal, 6, pi/6)
        mesh.rings(lx, lz, [(glass_y+.25, .22, .22, 0), (glass_y+.34, .10, .10, 0)],
                   brass, 6, pi/6)
        for index in range(6):
            angle = pi/6 - index*tau/6
            x_bar, z_bar = lx + .158*cos(angle), lz + .158*sin(angle)
            mesh.box(x_bar, glass_y, z_bar, .025, .48, .025, metal)
    rope = (.67, .49, .29)
    side_marks = [(z, 13.3 if corner else x+.16) for x, z, dx, _, corner in boundary_positions() if dx == -1]
    for side in (-1, 1):
        for (z0, x0), (z1, x1) in zip(side_marks, side_marks[1:]):
            hang_rope(mesh, (side*x0, z0), (side*x1, z1), rope)
    rear_marks = [(-13, 29.30), *((x, z+.16) for x, z, _, dz, _ in boundary_positions() if dz == -1), (13, 29.30)]
    for start, end in zip(rear_marks, rear_marks[1:]):
        hang_rope(mesh, start, end, rope)
    return mesh


def hang_rope(mesh, start, end, color):
    points = [(start[0] + (end[0]-start[0])*t, 1.37 - .34*4*t*(1-t), start[1] + (end[1]-start[1])*t)
              for t in (0, .2, .4, .6, .8, 1)]
    for a, b in zip(points, points[1:]):
        mesh.beam(a, b, .034, .034, color, 5)


def ground_color(x, z):
    inside = abs(x) < 13.4 and 2 < z < 29.55
    rolling = .50 + .27*sin(x*.33+z*.31) + .21*cos(z*.64-x*.47)
    color = blend((.27, .30, .23), (.42, .41, .30), rolling)
    if not inside:
        color = blend(color, (.23, .27, .25), .56)
    if abs(x) < 2.6 and z < 8:
        color = blend(color, (.46, .42, .29), .59*(1-min(abs(x)/3, 1)))
    for lx, lz, dx, dz, _ in boundary_positions():
        distance = (x-lx-dx*.6)**2 + (z-lz-dz*.6)**2
        color = blend(color, (.62, .44, .24), .54*exp(-distance/6.7))
    return color


def make_ground():
    mesh = Mesh()
    rows = []
    for iz in range(41):
        row = []
        for ix in range(43):
            x = -31.5 + ix*1.5 + RANDOM.uniform(-.49, .49)
            z = 0 + iz*1.35 + RANDOM.uniform(-.42, .42)
            if iz == 0:
                z = .012
            y = .008 if abs(x) <= 14.4 and z < 30.25 else -.028
            row.append((x, y, z))
        rows.append(row)
    for a, b in zip(rows, rows[1:]):
        for i in range(len(a)-1):
            for points in ((a[i], b[i], a[i+1]), (a[i+1], b[i], b[i+1])):
                x, _, z = map(lambda coords: sum(coords)/3, zip(*points))
                mesh.shape(points, [(0, 1, 2)], varied(ground_color(x, z), .94, 1.07), 0, False)

    # Inlaid marks trace the actual rule perimeter. Leave the approach open.
    amber = (.71, .53, .31)
    for side in (-1, 1):
        for i in range(15):
            mesh.box(side*12.75, .014, 2.8+i*1.77, .10, .012, 1.12, amber)
    for i in range(-7, 8):
        mesh.box(i*1.69, .014, 28.75, 1.15, .012, .10, amber)
    return mesh


def make_approach():
    mesh = Mesh()
    for z in (1.90, 2.78, 3.66):
        mesh.box(0, .015, z, 1.75, .014, .72, (.19, .26, .21), shade=.14)
        for side in (-1, 1):
            mesh.box(side*.30, .030, z, .69, .013, .16, (.29, .96, .57), side*pi/6, shade=.04)
    return mesh


def make_forest():
    regions = {key: Mesh() for key in ("WestGrove", "EastGrove", "NorthGrove")}
    for name, side in (("WestGrove", -1), ("EastGrove", 1)):
        mesh = regions[name]
        for depth, offset, count in ((0, 16.1, 10), (.57, 20.35, 12), (.88, 25.9, 13)):
            for i in range(count):
                z = 2.7 + i*3.08 + RANDOM.uniform(-1.1, 1.1)
                x = side * (offset + RANDOM.uniform(0, 2.8))
                height = RANDOM.uniform(6.8, 12.2) + depth*3.1
                fir(mesh, x, z, height, RANDOM.uniform(1.5, 2.95), depth)
        for i in range(26):
            x = side * RANDOM.uniform(14.35, 18.3)
            z = RANDOM.uniform(2.5, 32.4)
            rock(mesh, x, -.08, z, RANDOM.uniform(.48, 1.2), RANDOM.uniform(.36, 1.2),
                 RANDOM.uniform(.50, 1.2), varied((.36, .37, .34)), RANDOM.random()*tau)
            fern(mesh, x-side*.31, z+1, RANDOM.uniform(.43, 1.1))
    north = regions["NorthGrove"]
    for depth, z, count in ((0, 32.4, 13), (.60, 37.5, 13), (.92, 43.7, 15)):
        for i in range(count):
            x = -(count-1)*1.5 + i*3 + RANDOM.uniform(-1.11, 1.11)
            fir(north, x, z+RANDOM.uniform(0, 2.4), RANDOM.uniform(7.7, 13) + depth*2.8,
                RANDOM.uniform(1.6, 2.95), depth)
    for i in range(13):
        rock(north, -24+i*4, -.3, RANDOM.uniform(35, 41), RANDOM.uniform(2.8, 5.5),
             RANDOM.uniform(2.6, 5.3), RANDOM.uniform(1.4, 2.8), varied((.32, .34, .41)), RANDOM.random()*tau)
    for i in range(28):
        x = RANDOM.uniform(-16, 16)
        z = RANDOM.uniform(30.1, 34.7)
        rock(north, x, -.1, z, RANDOM.uniform(.4, 1.4), RANDOM.uniform(.38, 1.1),
             RANDOM.uniform(.37, 1.05), varied((.34, .36, .34)), RANDOM.random()*tau)
        fern(north, x+.5, z+.9, RANDOM.uniform(.5, 1.1))
    return regions


def make_enemy():
    mesh = Mesh()
    hide = (.84, .22, .17)
    arms = (.73, .18, .13)
    muzzle = (.53, .11, .096)
    horns = (.95, .76, .49)
    slate = (.14, .067, .066)
    # The rules keep the enemy origin at y=1. Ground the silhouette with a baked contact patch.
    shadow = [(0, -.977, -.12)]
    shadow += [(.78*cos(i*tau/9), -.977, -.12-.56*sin(i*tau/9)) for i in range(9)]
    mesh.shape(shadow, [(0, i+1, (i+1)%9+1) for i in range(9)], (.245, .255, .19), 0)
    mesh.rings(0, .10, [(-.63, .35, .26, 0), (-.21, .56, .39, 0),
                        (.19, .56, .40, 0), (.36, .38, .27, 0)], hide, 8, pi/8)
    mesh.rings(0, -.32, [(-.28, .30, .24, 0), (-.10, .43, .36, 0),
                         (.23, .42, .34, 0), (.42, .32, .25, 0)], hide, 8, pi/8)
    mesh.rings(0, -.61, [(-.26, .24, .095, 0), (-.13, .28, .141, 0),
                         (-.02, .22, .118, 0)], muzzle, 8, pi/8)
    for side in (-1, 1):
        mesh.beam((side*.40, .08, -.02), (side*.63, -.29, -.21), .26, .20, arms, 7)
        mesh.beam((side*.63, -.29, -.21), (side*.71, -.80, -.43), .20, .133, hide, 7)
        mesh.rings(side*.68, -.43, [(-.90, .127, .15, 0), (-.75, .162, .17, 0),
                                    (-.62, .135, .13, 0)], arms, 7, pi/8)
        mesh.beam((side*.24, -.29, .27), (side*.36, -.82, .42), .20, .127, arms)
        mesh.beam((side*.27, .33, -.36), (side*.39, .51, -.38), .104, .067, horns)
        mesh.beam((side*.39, .51, -.38), (side*.39, .68, -.35), .067, .005, horns)
        # Each eye sits on the front plane with a dark brow and a recessed silhouette.
        outline = [(.051, .115), (.278, .201), (.281, .068), (.187, .015), (.080, .040)]
        iris = [(.087, .101), (.251, .164), (.248, .079), (.181, .046), (.105, .060)]
        for points, color, z in ((outline, slate, -.668), (iris, (1, .82, .29), -.677)):
            coords = [(side*x, y, z+abs(x)*.13) for x, y in points]
            winding = tuple(range(len(points)))
            mesh.shape(coords, [winding if side > 0 else winding[::-1]], color, .03, False)
    teeth = [(-.188, -.133), (-.105, -.159), (-.048, -.138), (0, -.174), (.057, -.142),
             (.114, -.162), (.186, -.129), (.147, -.203), (.084, -.187), (.021, -.221),
             (-.038, -.185), (-.101, -.207), (-.157, -.176)]
    mesh.shape([(x, y, -.756+abs(x)*.19) for x, y in teeth], [tuple(range(len(teeth)))], slate, 0, False)
    return mesh


def save_sky():
    # A 2:1 equirectangular sky imported as the SDK's map cubemap.
    width, height = 1024, 512
    rows = bytearray()
    for y in range(height):
        altitude = pi/2 - pi*y/(height-1)
        horizon = exp(-abs(altitude)*3.2)
        rows.append(0)
        for x in range(width):
            azimuth = x*tau/width
            sunset = (.5 + .5*cos(azimuth-3.6))**3 * exp(-abs(altitude-.05)*2.9)
            base = blend((.18, .24, .35), (.48, .52, .54), horizon)
            rgb = blend(base, (.81, .53, .38), sunset*.64)
            rows.extend(round(v*255) for v in rgb)

    def chunk(tag, payload):
        return struct.pack(">I", len(payload)) + tag + payload + struct.pack(">I", zlib.crc32(tag+payload))

    png = b"\x89PNG\r\n\x1a\n"
    png += chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(rows))
    png += chunk(b"IEND", b"")
    (OUTPUT / "Dusk.png").write_bytes(png)


def set_source_view():
    scene = bpy.context.scene
    cameras = bpy.data.collections.new("Player eye previews")
    scene.collection.children.link(cameras)
    for name, z, focus in (("Entry Eye", .75, (0, 8, .24)), ("Arena Eye", 7, (0, 20, 1.30))):
        lens = bpy.data.cameras.new(name)
        lens.lens = 35
        preview = bpy.data.objects.new(name, lens)
        cameras.objects.link(preview)
        preview.location = (0, z, 1.62)
        preview.rotation_euler = (Vector(focus) - preview.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cameras.objects["Arena Eye"]
    scene.view_settings.view_transform = "Standard"
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                view = area.spaces.active
                view.region_3d.view_perspective = "CAMERA"
                view.shading.color_type = "VERTEX"


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    material = bpy.data.materials.new("Survivor painted facets")
    material.use_nodes = True
    nodes = material.node_tree.nodes
    vertex_color = nodes.new("ShaderNodeVertexColor")
    vertex_color.layer_name = "ArenaColor"
    emission = nodes.new("ShaderNodeEmission")
    material.node_tree.links.new(vertex_color.outputs["Color"], emission.inputs["Color"])
    output = next(node for node in nodes if node.type == "OUTPUT_MATERIAL")
    material.node_tree.links.new(emission.outputs[0], output.inputs["Surface"])

    forest = make_forest()
    models = {"Grove": forest, "Clearing": {"Ground": make_ground(), "StartChevrons": make_approach()},
              "Lanterns": {"BoundaryLanterns": make_lanterns()}, "Enemy": {"HornedEnemy": make_enemy()}}
    for name, meshes in models.items():
        collection = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(collection)
        bpy.ops.object.select_all(action="DESELECT")
        for mesh_name, mesh in meshes.items():
            mesh.build(mesh_name, collection, material).select_set(True)
        bpy.ops.export_scene.fbx(filepath=str(OUTPUT / (name + ".fbx")), use_selection=True,
                                 object_types={"MESH"}, colors_type="LINEAR", use_triangles=True,
                                 axis_forward="-Z", axis_up="Y", bake_anim=False,
                                 bake_space_transform=True, apply_scale_options="FBX_SCALE_UNITS")
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.scene.collection.children["Enemy"].objects["HornedEnemy"].location = (0, 11.5, 1)
    set_source_view()
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "SurvivorArena.blend"))
    save_sky()


if __name__ == "__main__":
    main()

