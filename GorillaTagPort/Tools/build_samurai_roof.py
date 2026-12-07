"""Export the low-poly Samurai scenery with Blender 4.3 in background mode."""

from array import array
from collections import defaultdict
from math import cos, sin, tau
from pathlib import Path
from random import Random

import bpy
from mathutils import Vector


OUTPUT = Path(__file__).resolve().parents[1] / "Assets/Port/ArtModels"


class Model:
    def __init__(self):
        self.parts = defaultdict(lambda: ([], []))

    def mesh(self, material, points, faces):
        vertices, polygons = self.parts[material]
        offset = len(vertices)
        # Work in map coordinates and let Blender's OBJ exporter convert the axes.
        vertices.extend((x, -z, y) for x, y, z in points)
        polygons.extend(tuple(offset + index for index in face) for face in faces)

    def box(self, material, x, y, z, width, height, depth):
        self.post(material, x, z, y-height/2, y+height/2, width, width, depth, depth)

    def post(self, material, x, z, low, high, width, top, depth, top_depth):
        ring = [(-1,-1), (-1,1), (1,1), (1,-1)]
        points = [(x+a*w/2, y, z+b*d/2)
                  for y, w, d in ((low,width,depth), (high,top,top_depth))
                  for a, b in ring]
        self.mesh(material, points, [(3,2,1,0), (4,5,6,7)] +
                  [(i,(i+1)%4,(i+1)%4+4,i+4) for i in range(4)])

    def export(self, name):
        bpy.ops.object.select_all(action="DESELECT")
        objects = []
        for material, (vertices, faces) in self.parts.items():
            mesh = bpy.data.meshes.new(material)
            mesh.from_pydata(vertices, [], faces)
            mesh.update()
            obj = bpy.data.objects.new(material, mesh)
            bpy.context.collection.objects.link(obj)
            obj.select_set(True)
            objects.append(obj)
        path = OUTPUT / f"{name}.obj"
        bpy.ops.wm.obj_export(
            filepath=str(path),
            export_selected_objects=True,
            export_materials=False,
            export_object_groups=True,
            export_uv=False,
            export_triangulated_mesh=True,
            forward_axis="NEGATIVE_Z",
            up_axis="Y",
        )
        # Give each OBJ group the palette name expected by the Unity builder.
        lines = path.read_text(encoding="utf-8").splitlines(keepends=True)
        with path.open("w", encoding="utf-8", newline="\n") as output:
            output.writelines(line.removesuffix("_Mesh\n")+"\n" if line.startswith("g ") else line
                              for line in lines)
        for obj in objects:
            mesh = obj.data
            bpy.data.objects.remove(obj, do_unlink=True)
            bpy.data.meshes.remove(mesh)


PROFILE = ((0, .94), (.25, .73), (.50, .43), (.75, .20), (1, .12))


def roof_point(x, t, height, lift=0):
    end = abs(x) / 4.28
    return (x * (.92 + .08*abs(t)), height + (.13 + .47*abs(t))*end**6 + lift, t*1.36)


def roof_strip(model, material, left, right, side, lift=0, underside=False):
    points = [roof_point(x, side*depth, rise, lift) for depth, rise in PROFILE for x in (left, right)]
    faces = [(i, i+1, i+3, i+2) for i in range(0, len(points)-2, 2)]
    model.mesh(material, points, faces if (side < 0) != underside else [face[::-1] for face in faces])


def roof():
    model = Model()
    for side in (-1, 1):
        for i in range(28):
            left = -4.28 + i*8.56/28
            right = left + 8.56/28
            bead = left + (right-left)*.22
            roof_strip(model, "RoofRib", left, bead, side, .022)
            roof_strip(model, "RoofSlate" if i % 5 else "RoofRib", left, right, side)
            roof_strip(model, "RoofShadow", left, right, side, -.105, underside=True)
            # Seal the tile lip, with a narrow band that follows the corner sweep.
            points = [roof_point(x, side, .12, lift)
                      for x, lift in ((left,-.105),(right,-.105),(right,.014),(left,.014))]
            model.mesh("RoofEdge", points, [(0,1,2,3), (3,2,1,0)])
        for x in (-4.28, 4.28):
            points = [roof_point(x, side*depth, rise, lift)
                      for depth, rise in PROFILE for lift in (.025,-.105)]
            for i in range(0, len(points)-2, 2):
                model.mesh("RoofEdge", points[i:i+4], [(0,2,3,1),(1,3,2,0)])
    model.box("RoofShadow", 0,.26,0,7.80,.69,.72)
    for i in range(24):
        left = -4.36 + 8.72*i/24
        right = left + 8.72/24
        points = [roof_point(x, depth, rise) for x in (left,right)
                  for depth, rise in ((-.085,.86),(0,1.02),(.085,.86))]
        model.mesh("RoofEdge", points, [(0,1,4,3),(1,2,5,4),(3,4,1,0),(4,5,2,1)])
    return model


def lantern(model, x, y, z):
    model.box("Paper", x,y,z,.31,.46,.31)
    for dx in (-.172,.172):
        for dz in (-.172,.172):
            model.box("RoofEdge", x+dx,y,z+dz,.042,.53,.042)
    for dy in (-.255,.255):
        model.box("RoofEdge", x,y+dy,z,.39,.064,.39)
    model.post("RoofRib", x,z,y+.288,y+.39,.44,.16,.44,.16)
    model.box("RoofEdge", x,y+.53,z,.065,.29,.065)
    model.box("Brass", x,y-.318,z,.19,.08,.19)
    for dz in (-.158,.158):
        model.box("Brass", x,y-.059,z+dz,.32,.023,.02)


def columns():
    model = Model()
    for side in (-1, 1):
        x = side*3.15
        model.post("Vermilion", x,0,.26,4.62,.64,.47,.64,.47)
        model.box("Timber", x,.15,0,.78,.3,.79)
        model.box("Timber", x,.39,0,.68,.12,.69)
        model.box("VermilionLight", x,2.37,-.316,.10,3.75,.03)
        for y, width in ((3.59,.67),(4.19,.60),(4.49,.75)):
            model.box("Timber", x,y,0,width,.14,width+.1)
        model.box("Brass", x,3.94,-.354,.37,.31,.07)
        model.box("VermilionLight", x,3.94,-.40,.15,.15,.06)
        model.box("Timber", side*3.76,3.90,-.41,.22,.16,.85)
        lantern(model, side*3.76,3.24,-.65)
        for i in range(5):
            model.box("Timber", side*(.35+i*.79),4.55,0,.18,.24,1.47)
    model.box("Vermilion", 0,3.94,0,7.78,.27,.62)
    model.box("VermilionLight", 0,4.39,0,7.37,.20,.52)
    model.box("Timber", 0,4.68,0,7.91,.21,.91)
    return model


def stem(model, rng, x, z, height, lean_x, lean_z, radius, far=False):
    sides = 5 if far else 6
    material = "BambooDark" if far else rng.choice(("Bamboo","Bamboo","BambooLight"))
    joints = max(4, int(height/.98))
    origin = Vector((x,-.4,z))
    axis = Vector((lean_x,height,lean_z))

    def ring(t, thickness):
        center = origin + axis*t
        return [tuple(center + Vector((cos(a*tau/sides)*thickness,0,sin(a*tau/sides)*thickness)))
                for a in range(sides)]

    rings = [ring(i/joints, radius*(1-.53*i/joints)) for i in range(joints+1)]
    faces = [(i,i+sides,(i+1)%sides+sides,(i+1)%sides) for i in range(sides)]
    for i in range(joints):
        model.mesh(material, rings[i]+rings[i+1], faces)
        t = (i+1)/joints
        if not far or i % 2 == 0:
            r = radius*(1-.53*t)*1.22
            model.mesh("BambooJoint" if not far else "Bamboo", ring(t-.006,r)+ring(t,r), faces)
    for t in ((.73,.94) if far else (.61,.79,.94)):
        start = origin + axis*t
        heading = rng.uniform(0,tau)
        direction = Vector((cos(heading), .16, sin(heading)))
        twig = rng.uniform(.75,1.43) * (1.15 if far else 1)
        tip = start + direction*twig
        across = Vector((-direction.z,0,direction.x))
        branch = (start-across*.022, start+across*.022, tip, start+Vector((0,.043,0)))
        model.mesh(material, branch, [(0,1,2),(1,3,2),(3,0,2)])
        for i, spread in enumerate((-.95,-.50,-.18,.38,.84)):
            root = start.lerp(tip, .25+i*.17)
            heading_leaf = heading + spread*1.9
            leaf = Vector((cos(heading_leaf), rng.uniform(-.38,.24), sin(heading_leaf)))
            length = rng.uniform(.52,1.06)
            wing = Vector((-leaf.z,0,leaf.x)) * length*.16
            middle = root+leaf*length*.41
            ridge = middle+Vector((0,length*.12,0))
            end = root+leaf*length
            model.mesh(rng.choice(("Leaves","Leaves","LeafLight")) if not far else "Leaves",
                       (root,middle-wing,ridge,middle+wing,end),
                       [(0,2,1),(0,3,2),(1,2,4),(2,3,4),(1,2,0),(2,3,0),(4,2,1),(4,3,2)])


def grove():
    rng = Random(4813)
    model = Model()
    for side in (-1,1):
        # Entrance clusters sit beside the six-metre approach.
        for i in range(9):
            stem(model,rng,side*rng.uniform(3.5,6.85),rng.uniform(-.1,5.55),rng.uniform(5.8,10),
                 side*rng.uniform(-.8,1.5),rng.uniform(-.8,1.3),rng.uniform(.15,.23))
        for row in range(2):
            for i in range(17):
                stem(model,rng,side*(13.2+row*2.4+rng.uniform(0,1.35)),5.8+i*1.43+rng.uniform(-.72,.72),
                     rng.uniform(5.8,11.5),side*rng.uniform(-1.4,1.8),rng.uniform(-1.2,1.2),
                     rng.uniform(.12,.23),far=row == 1)
        for i in range(13):
            stem(model,rng,side*(5.8+i*.82),rng.uniform(30.6,35.5),rng.uniform(6.5,12.2),
                 rng.uniform(-1.1,1.1),rng.uniform(-1.2,1.2),rng.uniform(.14,.25),far=i%2 == 0)
    return model


def dusk_sky():
    width, height = 512, 256
    sky = bpy.data.images.new("DojoDusk", width=width, height=height, alpha=False)
    # Blender stores rows from the south pole to the north pole.
    steps = (
        (0, (.28,.19,.23)),
        (.43, (.54,.30,.29)),
        (.50, (.81,.48,.34)),
        (.59, (.59,.33,.35)),
        (.77, (.36,.24,.35)),
        (1, (.23,.20,.32)),
    )
    pixels = array("f")
    for row in range(height):
        latitude = row/(height-1)
        for (low, a), (high, b) in zip(steps, steps[1:]):
            if latitude <= high:
                t = (latitude-low)/(high-low)
                color = [first + t*(second-first) for first, second in zip(a,b)]
                break
        pixels.extend(array("f", (*color, 1)) * width)
    sky.pixels.foreach_set(pixels)
    sky.file_format = "PNG"
    sky.filepath_raw = str(OUTPUT / "DojoDusk.png")
    sky.save()
    bpy.data.images.remove(sky)

if __name__ == "__main__":
    OUTPUT.mkdir(parents=True, exist_ok=True)
    roof().export("DojoRoof")
    columns().export("DojoPavilion")
    grove().export("DojoBamboo")
    dusk_sky()
