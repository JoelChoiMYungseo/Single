"""Generate the editable Blender scene and the Unity model from the same meshes."""

import json
from math import cos, pi, sin, tau
from pathlib import Path

import bpy
from mathutils import Vector


SOURCE = Path(__file__).resolve().parent
MODELS = SOURCE.parents[1] / "Assets/Port/MagneticRun/Models"
PALETTE = json.loads((MODELS / "LabPalette.json").read_text())["entries"]

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.name = "Magnetic Run - Induction Laboratory"


def linear(channel):
    return channel / 12.92 if channel <= .04045 else ((channel + .055) / 1.055) ** 2.4


materials = {}
for entry in PALETTE:
    color = tuple(linear(bytes.fromhex(entry["hex"][1:])[i] / 255) for i in range(3)) + (1,)
    material = bpy.data.materials.new(entry["name"])
    material.diffuse_color = color
    material.use_nodes = True
    shader = next(node for node in material.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = color
    shader.inputs["Roughness"].default_value = .68
    shader.inputs["Emission Color"].default_value = color
    shader.inputs["Emission Strength"].default_value = entry.get("emission", 0)
    materials[material.name] = material


class Assembly:
    """Accumulate a section by material. Coordinates in this class use Unity meters."""

    def __init__(self, name):
        self.name = name
        self.buckets = {}

    def faces(self, material, vertices, faces):
        points, polygons = self.buckets.setdefault(material, ([], []))
        offset = len(points)
        # Unity flips the FBX X axis on import. Reverse winding for the reflection.
        points.extend((-x, -z, y) for x, y, z in vertices)
        polygons.extend(tuple(offset + index for index in reversed(face)) for face in faces)

    def box(self, material, position, size, bevel=0, angle=0):
        x, y, z = position
        hx, hy, hz = (side / 2 for side in size)
        cross = [(-hx, -hy), (hx, -hy), (hx, hy), (-hx, hy)]
        if bevel:
            b = min(bevel, hx * .9, hy * .9)
            cross = [(-hx+b, -hy), (hx-b, -hy), (hx, -hy+b), (hx, hy-b),
                     (hx-b, hy), (-hx+b, hy), (-hx, hy-b), (-hx, -hy+b)]
        vertices = [(x + dx*cos(angle) - dy*sin(angle), y + dx*sin(angle) + dy*cos(angle), z + dz)
                    for dz in (-hz, hz) for dx, dy in cross]
        n = len(cross)
        faces = [tuple(reversed(range(n))), tuple(range(n, 2*n))]
        for i in range(n):
            j = (i + 1) % n
            faces.append((i, j, j+n, i+n))
        self.faces(material, vertices, faces)

    def tube(self, material, points, radius, sides=8):
        path = [Vector(point) for point in points]
        vertices = []
        faces = [tuple(reversed(range(sides)))]
        for i, p in enumerate(path):
            tangent = (path[min(i+1, len(path)-1)] - path[max(i-1, 0)]).normalized()
            guide = Vector((0, 1, 0)) if abs(tangent.y) < .94 else Vector((0, 0, 1))
            right = guide.cross(tangent).normalized()
            up = tangent.cross(right)
            for j in range(sides):
                a = tau * j / sides
                vertices.append(p + radius * (cos(a)*right + sin(a)*up))
            if i > 0:
                start = (i-1)*sides
                for j in range(sides):
                    k = (j+1) % sides
                    faces.append((start+j, start+k, start+k+sides, start+j+sides))
        faces.append(tuple(range(len(vertices)-sides, len(vertices))))
        self.faces(material, vertices, faces)

    def ring(self, material, center, outer, inner, depth, begin=0, end=tau, sides=16):
        x, y, z = center
        vertices = []
        faces = []
        for i in range(sides + 1):
            a = begin + (end - begin)*i/sides
            vertices.extend((x+r*cos(a), y+r*sin(a), z+d)
                            for r, d in ((outer, -depth/2), (inner, -depth/2),
                                         (inner, depth/2), (outer, depth/2)))
        for i in range(sides):
            n = 4*i
            for j in range(4):
                k = (j+1) % 4
                faces.append((n+j, n+4+j, n+4+k, n+k))
        if end - begin < tau - .001:
            faces.extend(((3, 2, 1, 0), tuple(range(sides*4, sides*4+4))))
        self.faces(material, vertices, [tuple(reversed(face)) for face in faces])

    def build(self):
        collection = bpy.data.collections.new(self.name)
        scene.collection.children.link(collection)
        for material, (vertices, faces) in sorted(self.buckets.items()):
            name = f"{self.name}__{material}"
            mesh = bpy.data.meshes.new(name)
            mesh.from_pydata(vertices, [], faces)
            mesh.materials.append(materials[material])
            mesh.update()
            # The SDK exports these materials without baked scene lighting.
            # Store flat directional shading per face corner so the steel retains its facets.
            shading = mesh.color_attributes.new(name="BakedShade", type="FLOAT_COLOR", domain="CORNER")
            light = Vector((-.56, .65, .76)).normalized()
            for face in mesh.polygons:
                shade = .54 + .46 * max(0.0, face.normal.dot(light))
                for loop in face.loop_indices:
                    shading.data[loop].color = (shade, shade, shade, 1)
            obj = bpy.data.objects.new(name, mesh)
            collection.objects.link(obj)


def polarity_unit(assembly, x, z, light):
    body = light + "Body"
    side = 1 if x > 0 else -1
    assembly.box("Graphite", (x, .19, z), (1.14, .38, 1.34), .1)
    assembly.box("Rib", (x, 1.38, z), (1.10, 2.10, 1.04), .15)
    assembly.box(body, (x, 1.37, z-.54), (.88, 1.84, .13), .12)
    for y in (.55, 2.17):
        assembly.box("Steel", (x, y, z-.6), (.95, .21, .13), .045)
    for i in range(7):
        y = .78 + i*.18
        assembly.box(light, (x, y, z-.625), (.70, .072, .10), .026)
        assembly.box(body, (x-side*.51, y, z), (.16, .075, .82), .03)
    assembly.ring(light, (x, 2.1, z-.69), .24, .17, .035, 0, pi, 12)
    for dx in (-.205, .205):
        assembly.box(light, (x+dx, 2.01, z-.69), (.07, .18, .035))
    assembly.tube("Graphite", [(x,2.43,z),(x,2.70,z),(x+side*.18,2.91,z+.18),
                               (x+side*.75,3.31,z+.28),(x+side*1.12,3.72,z+.47)], .12)
    assembly.tube(light, [(x+side*.12,2.43,z),(x+side*.12,2.70,z),
                           (x+side*.28,2.94,z+.18),(x+side*.82,3.33,z+.28),
                           (x+side*1.18,3.72,z+.47)], .047)


def laboratory_section(name, near, far):
    a = Assembly(name)
    for z in range(near, far, 2):
        for index, x in enumerate((-2.97, -.99, .99, 2.97)):
            a.box("Deck" if (z//2 + index) % 2 else "DeckAlt", (x, .001, z+1),
                  (1.96, .009, 1.98))
        for x in (-3.86, 3.86):
            a.box("Graphite", (x,.012,z+1), (.23,.022,1.99))
            a.box("Amber", (x,.026,z+.56), (.18,.010,.74))
    for z in range(near, far, 4):
        for side in (-1, 1):
            a.box("Hull", (side*4.68, 2.47, z+2), (.25, 5.8, 4))
            a.box("Panel", (side*4.50, 2.51, z+2), (.14, 3.49, 3.73))
            a.box("Graphite", (side*4.41, 2.95, z+2), (.13, .32, 3.48))
            a.box("Rib", (side*4.37, .29, z+2), (.18, .37, 3.88))
            a.box("Rib", (side*4.37, 4.32, z+2), (.16, .22, 3.86))
            for fin in range(5):
                a.box("Rib", (side*4.42, 2.95, z+1+fin*.46), (.19, .25, .09))
            a.tube("BlueBody" if side < 0 else "RedBody",
                   [(side*4.37, 3.73, z), (side*4.37, 3.73, min(z+4, far))], .09)
        a.box("Hull", (0, 5.40, z+2), (9.3, .14, 4))
        a.box("Graphite", (0, 5.24, z+2), (2.0, .16, 3.86))
        a.box("Ivory", (0, 5.13, z+1.74), (.39, .08, 1.64))
    return a


def portal(a, z):
    for side in (-1, 1):
        a.box("Graphite", (side*4.05, 2.05, z), (.50, 4.10, .56), .05)
        a.box("Rib", (side*3.71, 4.13, z), (1.14, .37, .56), .10, side*pi/4)
        for i in range(3):
            a.box("Amber", (side*4.05, .52+i*.33, z-.295), (.30, .13, .035), .01, -side*.45)
    for y in (4.32, 4.89):
        a.box("Rib", (0, y, z), (7.36, .18, .36))
    for i in range(8):
        x = -3.15 + i*.90
        a.box("Amber", (x, 4.60, z-.16), (.94, .12, .12), .02, (-1)**i*.53)
    for x in (-2.8, 2.8):
        a.box("Ivory", (x, 4.17, z-.145), (.65, .08, .26))
    a.tube("Graphite", [(-4.2,4.85,z-.3),(-2.8,4.50,z-.52),(-1.4,4.24,z-.68),
                         (0,4.19,z-.70),(1.4,4.28,z-.68),(2.8,4.50,z-.52),(4.2,4.85,z-.3)], .063)


entry = laboratory_section("Entrance", 0, 12)
portal(entry, 6.65)
polarity_unit(entry, -3.35, 7.25, "Red")
polarity_unit(entry, 3.35, 7.25, "Blue")
entry.box("Rib", (0,3.34,6.54), (3.30,.53,.24), .08)
entry.box("Graphite", (0,3.34,6.403), (3.20,.43,.06), .06)
for x in (-1.49, 1.49):
    entry.box("Green", (x,3.34,6.362), (.055,.26,.035), .015)
for z in (2.65, 3.52, 4.39):
    shape = [(-.62,-.08),(0,.24),(.62,-.08),(.62,-.26),(0,.06),(-.62,-.26)]
    entry.faces("Green", [(x,.018,z+dz) for x,dz in shape], [(0,1,4,5), (1,2,3,4)])
entry.build()

for i, (near, far, z) in enumerate(((12, 24, 18), (24, 36, 31), (36, 48, 44))):
    a = laboratory_section(f"Bay{i+1}", near, far)
    portal(a, z+2.9)
    live_color = "Blue" if i % 2 == 0 else "Red"
    x = -2.5 if i % 2 == 0 else 2.5
    polarity_unit(a, -3.65 if x < 0 else 3.65, z+.90, live_color)
    a.build()

    # Coplanar with the collision box faces used by the Luau raycast. No new colliders.
    target = Assembly(f"Target{i}")
    target.box("Graphite", (x,1.20,z), (.976,2.38,4.976))
    target.box("Steel", (x,1.17,z-2.488), (.86,2.12,.023), .13)
    target.box(live_color+"Body", (x,1.17,z-2.5), (.69,1.66,.010), .11)
    target.ring(live_color, (x,1.28,z-2.511), .29, .22, .013)
    target.ring("Steel", (x,1.28,z-2.518), .11, .065, .010, sides=10)
    for y in (.45, 1.91):
        target.box("Graphite", (x,y,z-2.505), (.41,.11,.017), .026)
    for y in (.23, 2.15):
        target.box("Steel", (x,y,z), (.993,.28,4.94))
    for fin in range(6):
        target.box(live_color, (x, 1.27, z-1.8+fin*.70), (.998,.085,.27), .025)
    target.build()

exit_bay = laboratory_section("Exit", 48, 60)
portal(exit_bay, 57.85)
exit_bay.box("Hull", (0, 2.59, 59.97), (9.3, 5.5, .24))
exit_bay.box("Graphite", (0, 4.07, 57.76), (1.95,.46,.20), .08)
for x in (-.84, .84):
    exit_bay.box("Blue", (x,4.07,57.64), (.045,.27,.06), .018)
for side in (-1, 1):
    exit_bay.box("Rib", (side*2.70,2.5,59.68), (1.65, 3.9, .27), .20)
exit_bay.ring("Graphite", (0,2.22,58.4), 1.67, 1.17, .55, sides=12)
for section in range(8):
    start = section*tau/8
    exit_bay.ring("Steel" if section % 2 else "Amber", (0,2.22,58.13),
                  1.60,1.26,.12,start+.025,start+tau/8-.025, 3)
exit_bay.ring("Blue", (0,2.22,58.05), 1.27,1.18,.06, sides=24)
exit_bay.build()

camera = bpy.data.cameras.new("Entry eye")
camera_obj = bpy.data.objects.new("Entry eye", camera)
scene.collection.objects.link(camera_obj)
camera_obj.location = (0, -1.25, 1.47)
camera_obj.rotation_euler = (Vector((0, -18, 1.50)) - camera_obj.location).to_track_quat("-Z", "Y").to_euler()
camera.lens = 24
scene.camera = camera_obj
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == "VIEW_3D":
            area.spaces.active.region_3d.view_perspective = "CAMERA"
            area.spaces.active.shading.color_type = "MATERIAL"

bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "MagneticLab.blend"))
bpy.ops.export_scene.fbx(filepath=str(MODELS / "MagneticLab.fbx"), object_types={"MESH"},
                         axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                         add_leaf_bones=False, bake_anim=False, colors_type="LINEAR")
mesh_objects = [obj for obj in scene.objects if obj.type == "MESH"]
for obj in mesh_objects:
    obj.data.calc_loop_triangles()
print(f"Magnetic Lab: {len(mesh_objects)} meshes, {sum(len(obj.data.loop_triangles) for obj in mesh_objects)} triangles")
