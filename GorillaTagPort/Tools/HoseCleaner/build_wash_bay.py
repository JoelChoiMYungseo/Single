"""Regenerate the Hose Cleaner wash hall and target from Blender 4.3."""

import math
import random
from pathlib import Path

import bpy
from mathutils import Vector


PROJECT = Path(__file__).resolve().parents[2]
SOURCE = Path(__file__).resolve().parent
OUTPUT = PROJECT / "Assets/Port/HoseCleaner"
PALETTE = {
    "Frame": (0.19, 0.33, 0.36),
    "Wall": (0.16, 0.49, 0.50),
    "Panel": (0.24, 0.59, 0.60),
    "Deck": (0.31, 0.45, 0.47),
    "Grate": (0.39, 0.56, 0.57),
    "Shadow": (0.075, 0.15, 0.18),
    "Pipe": (0.20, 0.70, 0.72),
    "Amber": (0.99, 0.65, 0.23),
    "Lamp": (1.0, 0.89, 0.63),
    "Glass": (0.50, 0.83, 0.87),
    "White": (0.84, 0.92, 0.90),
    "Jade": (0.32, 0.96, 0.51),
    "Face": (0.40, 0.22, 0.10),
}


class Parts:
    def __init__(self, depth_scale=1.0):
        self.depth_scale = depth_scale
        self.groups = {}

    def add(self, name, vertices, faces, shade=1.0):
        # Unity's FBX importer reflects X while converting Blender's handedness.
        vertices = [Vector((-x, -z * self.depth_scale, y)) for x, y, z in vertices]
        points, polygons, values = self.groups.setdefault(name, ([], [], []))
        for face in faces:
            polygon = [vertices[index] for index in face]
            polygon.reverse()
            normal = (polygon[1] - polygon[0]).cross(polygon[2] - polygon[0]).normalized()
            light = Vector((-0.45, 0.64, 0.8)).normalized()
            diffuse = 0.71 + 0.29 * max(0.0, normal.dot(light))
            first = len(points)
            points.extend(polygon)
            polygons.append(tuple(range(first, len(points))))
            values.append(shade * (1.0 if name in {"Face", "Lamp", "Jade"} else diffuse))

    def box(self, name, center, size, yaw=0, shade=1.0):
        x, y, z = center
        half_x, half_y, half_z = (value * 0.5 for value in size)
        c, s = math.cos(yaw), math.sin(yaw)
        vertices = [(x + a*c + b*s, y + h, z - a*s + b*c)
                    for h in (-half_y, half_y)
                    for a, b in [(-half_x, -half_z), (half_x, -half_z),
                                 (half_x, half_z), (-half_x, half_z)]]
        self.add(name, vertices, [(0, 1, 2, 3), (7, 6, 5, 4), (4, 5, 1, 0),
                                  (5, 6, 2, 1), (6, 7, 3, 2), (7, 4, 0, 3)], shade)

    def tube(self, name, path, radius, sides=10, caps=True):
        vertices = []
        for i, point in enumerate(path):
            tangent = (Vector(path[min(i + 1, len(path) - 1)]) -
                       Vector(path[max(0, i - 1)])).normalized()
            guide = Vector((0, 0, 1)) if abs(tangent.z) < 0.95 else Vector((0, 1, 0))
            u = tangent.cross(guide).normalized()
            v = tangent.cross(u)
            for j in range(sides):
                angle = math.tau * j / sides
                vertices.append(Vector(point) + radius * (math.cos(angle)*u + math.sin(angle)*v))
        faces = []
        for row in range(0, len(vertices) - sides, sides):
            for i in range(sides):
                j = (i + 1) % sides
                faces.append((row+i, row+j, row+j+sides, row+i+sides))
        if caps:
            faces.extend((tuple(reversed(range(sides))), tuple(range(len(vertices)-sides, len(vertices)))))
        self.add(name, vertices, faces)

    def lathe_z(self, name, rings, sides=28, shade=1.0):
        vertices = [(r*math.cos(math.tau*i/sides), r*math.sin(math.tau*i/sides), z)
                    for r, z in rings for i in range(sides)]
        faces = []
        for row in range(0, len(vertices)-sides, sides):
            for i in range(sides):
                j = (i+1) % sides
                faces.append((row+i, row+i+sides, row+j+sides, row+j))
        self.add(name, vertices, faces, shade)

    def export(self, label):
        collection = bpy.data.collections.new(label)
        bpy.context.scene.collection.children.link(collection)
        bpy.ops.object.select_all(action="DESELECT")
        for name, (vertices, faces, values) in self.groups.items():
            part_name = f"{label}_{name}"
            mesh = bpy.data.meshes.new(part_name)
            mesh.from_pydata(vertices, [], faces)
            mesh.update()
            tint = mesh.color_attributes.new(name="WashBayShade", type="BYTE_COLOR", domain="CORNER")
            for polygon, value in zip(mesh.polygons, values):
                for index in polygon.loop_indices:
                    tint.data[index].color_srgb = (value, value, value, 1)
            obj = bpy.data.objects.new(part_name, mesh)
            collection.objects.link(obj)
            obj.select_set(True)
            material = bpy.data.materials.get(name) or bpy.data.materials.new(name)
            material.diffuse_color = (*PALETTE[name], 1)
            material.use_nodes = True
            surface = next(node for node in material.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
            surface.inputs["Base Color"].default_value = material.diffuse_color
            mesh.materials.append(material)
        bpy.ops.export_scene.fbx(filepath=str(OUTPUT / f"{label}.fbx"), use_selection=True,
                                 axis_forward="-Z", axis_up="Y", apply_unit_scale=True,
                                 bake_space_transform=True, colors_type="SRGB", bake_anim=False)


def station(hall, side, z):
    x = side * 2.5
    hall.box("Frame", (x, 0.12, z+0.39), (2.36, 0.23, 0.93))
    hall.box("Grate", (x, 0.245, z+0.36), (2.23, 0.035, 0.83))
    for offset in (-0.68, 0.68):
        hall.box("Frame", (x+offset, 0.63, z+0.43), (0.17, 0.95, 0.18))
    hall.box("Shadow", (x, 0.90, z+0.47), (1.74, 0.21, 0.18))
    hall.box("Shadow", (x, 0.14, z-0.087), (2.32, 0.18, 0.017))
    for offset in (-0.92, -0.62, 0.62, 0.92):
        hall.box("Amber", (x+offset, 0.14, z-0.1), (0.17, 0.16, 0.018))
    pipe_x = side * 3.68
    hall.tube("Amber", [(pipe_x, 0.07, z+0.95), (pipe_x, 1.6, z+0.95),
                        (pipe_x, 1.79, z+1.03), (pipe_x, 1.91, z+1.25),
                        (pipe_x, 1.91, z+1.63)], 0.13)
    for y in (0.29, 0.68, 1.4):
        hall.tube("Frame", [(pipe_x, y-.055, z+0.95), (pipe_x, y+.055, z+0.95)], 0.18)
    hall.tube("Frame", [(pipe_x, 1.08, z+0.95), (pipe_x, 1.08, z+0.56)], 0.20)
    wheel_z = z + 0.52
    wheel = [(pipe_x + 0.29*math.cos(math.tau*i/12), 1.08 + 0.29*math.sin(math.tau*i/12), wheel_z)
             for i in range(12)]
    # The short straight segments give the handwheel its cast, faceted edge.
    for i, point in enumerate(wheel):
        hall.tube("Amber", [point, wheel[(i+1) % len(wheel)]], 0.048, sides=6)
    for i in (0, 4, 8):
        hall.tube("Amber", [(pipe_x, 1.08, wheel_z), wheel[i]], 0.04, sides=6)
    hall.tube("Grate", [(pipe_x, 1.08, wheel_z+0.03), (pipe_x, 1.08, wheel_z-0.065)], 0.092)


def make_hall():
    hall = Parts()
    for bay in range(13):
        z = 2.1 + bay*4
        for side in (-1, 1):
            x = side * 4.14
            hall.box("Wall", (x, 1.40, z+1.55), (0.23, 2.8, 3.97), shade=1-0.045*(bay % 3))
            hall.box("Panel", (x-side*.14, 1.46, z+1.55), (0.07, 1.95, 3.56))
            hall.box("Glass", (x, 3.26, z+1.55), (0.18, 0.83, 3.55), shade=0.87 + .045*(bay % 3))
            hall.box("Frame", (x-side*.09, 3.26, z+1.55), (.14, .09, 3.55))
            hall.box("Frame", (x, 1.96, z-.34), (.46, 3.92, .30))
            hall.box("Frame", (x, 0.30, z+1.55), (.34, .6, 3.99))
            hall.box("Shadow", (side*3.83, 0.012, z+1.55), (.26,.024,3.90))
            for slot in range(16):
                hall.box("Grate", (side*3.83, .027, z-.24 + slot*.24), (.24,.026,.095))
            if bay:
                hall.box("Grate", (side*1.46, .012, z+1.5), (.045,.019,3.65))
            hall.tube("Pipe", [(side*3.77, 2.71, z-.44), (side*3.77, 2.71, z+3.55)], .14)
            hall.tube("Frame", [(side*3.77, 2.71, z-.44), (side*3.77, 2.71, z-.29)], .20)
        hall.box("Frame", (0, 3.88, z-.34), (8.45,.25,.30))
        hall.box("Frame", (0, 3.73, z+.86), (2.95,.19,.50))
        hall.box("Lamp", (0, 3.621, z+.86), (2.75,.035,.33))
        for x in (-1.30, -0.86, -0.43, 0, 0.43, 0.86, 1.30):
            hall.box("Grate", (x, 3.598, z+.86), (.022,.018,.34))
        for side in (-1, 1):
            hall.box("Wall", (side*2.79, 4.05, z+1.55), (2.56, .18, 3.99), shade=.82)
        hall.box("Glass", (0,4.10,z+1.55), (3.06,.16,3.99), shade=.84)
    for index in range(5):
        station(hall, -1 if index % 2 == 0 else 1, 12+8*index)
    # Marker-aligned boards are assembled by HoseCleanerWashBay.Apply.
    hall.box("Frame", (0, 0.015, 3.68), (1.48,.026,3.12))
    for z in (2.63, 3.52, 4.41):
        for side in (-1, 1):
            hall.box("Jade", (side*.276, .04, z), (.68,.019,.15), side*.46)
    hall.box("Wall", (0, 1.87, 53.58), (8.42,3.74,.25))
    hall.box("Shadow", (0, 1.35, 53.42), (4.1,2.60,.14))
    hall.box("Panel", (0, 1.35, 53.31), (3.65,2.33,.10))
    for y in (0.47, 0.79, 1.11, 1.43, 1.75, 2.07):
        hall.box("Frame", (0, y, 53.23), (3.63,.018,.12))
    hall.box("Jade", (0,2.50,53.21), (3.68,.08,.07))
    return hall


def make_plate():
    plate = Parts(depth_scale=.4)
    plate.lathe_z("Grate", [(.09,.36), (.76,.36), (.91,.28), (.97,.05), (.985,-.25)])
    plate.lathe_z("White", [(.985,-.25), (.985,-.382), (.95,-.471), (.89,-.49), (.83,-.435)])
    plate.lathe_z("Frame", [(.83,-.435), (.81,-.415), (.78,-.36)])
    plate.lathe_z("Face", [(.78,-.36), (.65,-.33), (.40,-.31), (.0001,-.31)])
    rng = random.Random(83)
    for _ in range(35):
        theta = rng.uniform(0, math.tau)
        distance = rng.uniform(0.08, 0.66)
        x, y = distance * math.cos(theta), distance * math.sin(theta)
        radius = rng.uniform(.023,.094)
        z = -0.314 - max(0, distance+radius-.39) * .093
        points = [(x, y, z-.018)]
        for i in range(6):
            angle = i * math.tau / 6
            r = radius * rng.uniform(.62, 1)
            points.append((x+math.cos(angle)*r, y+math.sin(angle)*r, z))
        plate.add("Face", points, [(0, 1+(i+1)%6, 1+i) for i in range(6)], rng.uniform(.65,.94))
    return plate


if __name__ == "__main__":
    OUTPUT.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    make_hall().export("WashHall")
    make_plate().export("WashPlate")
    # Keep the reusable plate collection out of the hall's origin in the authoring file.
    for obj in bpy.data.collections["WashPlate"].objects:
        obj.location.x = 7
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                area.spaces.active.shading.color_type = "MATERIAL"
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "HoseCleaner.blend"))
