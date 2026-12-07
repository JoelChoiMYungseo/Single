"""Regenerate Cart Downhill's editable Blender scene, FBX and sky in background Blender 4.3."""
import math
import random
import struct
import zlib
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
SOURCE = Path(__file__).resolve().parent
OUTPUT = ROOT / "Assets/Port/CartDownhill/Models"
rng = random.Random(81437)

STEEL = "303b4a"
PALE_STEEL = "648090"
DARK = "22252f"
RUST = "ae5337"
CREAM = "f8d7a1"
CYAN = "69eff3"
GOLD = "ffbd51"
ROCK = ["63506b", "875e72", "a46c76", "b58180", "795970", "96717d"]
STONE = ["937282", "b68785", "745f74", "855f73"]
SLOPE = math.tan(math.radians(7.5))


def road(z):
    return 4 - (z - 35) * SLOPE + .175 / math.cos(math.radians(7.5))


def rgb(color):
    return tuple(int(color[i:i + 2], 16) / 255 for i in (0, 2, 4))


def blender_point(p):
    # World positions in Unity map metres. Unity's FBX import mirrors FBX X.
    x, height, depth = p
    return (-x, -depth, height)


class Section:
    def __init__(self, name):
        self.name = name
        self.points, self.faces, self.swatches = [], [], []

    def mesh(self, points, faces, color, shade=True):
        offset = len(self.points)
        self.points.extend(blender_point(p) for p in points)
        for face in faces:
            self.faces.append(tuple(offset + i for i in reversed(face)))
            self.swatches.append((color, shade))

    def prism(self, outline, front, back, color, shade=True):
        count = len(outline)
        points = [(x, y, z) for z in (front, back) for x, y in outline]
        faces = [tuple(reversed(range(count))), tuple(range(count, count * 2))]
        faces += [(i, (i + 1) % count, (i + 1) % count + count, i + count)
                  for i in range(count)]
        self.mesh(points, faces, color, shade)

    def box(self, x, y, z, width, height, depth, color, shade=True):
        lx, rx, by, ty = x-width/2, x+width/2, y-height/2, y+height/2
        self.prism([(lx, by), (rx, by), (rx, ty), (lx, ty)], z-depth/2, z+depth/2, color, shade)

    def beam(self, a, b, width, depth, color, shade=True):
        start, end = Vector(a), Vector(b)
        along = (end - start).normalized()
        across = Vector((0, 0, 1)).cross(along)
        if across.length < .001:
            across = Vector((1, 0, 0))
        across.normalize()
        up = along.cross(across).normalized()
        points = [point + sw * width / 2 * across + sd * depth / 2 * up
                  for point in (start, end) for sw, sd in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        self.mesh(points, [(3, 2, 1, 0), (4, 5, 6, 7)] +
                  [(i, (i+1)%4, (i+1)%4+4, i+4) for i in range(4)], color, shade)

    def terrain(self, x, z, base, width, depth, height, palette, drift=0, layers=None):
        count = 7
        angles = [math.tau*i/count + rng.uniform(-.12, .12) for i in range(count)]
        ribs = [rng.uniform(.80, 1.09) for _ in angles]
        rings = []
        for rise, radius in (layers or [(0, .89), (.37, 1), (.78, .83), (1, .50)]):
            rings.extend((x+drift*rise+math.cos(a)*width*radius*r,
                          base+height*(rise + rng.uniform(-.045, .045)),
                          z+math.sin(a)*depth*radius*r) for a, r in zip(angles, ribs))
        ring_count = len(rings)//count
        self.mesh(rings[:count], [tuple(range(count))], palette[0])
        for row in range(ring_count-1):
            for i in range(count):
                j = (i+1)%count
                a,b,c,d = [rings[k] for k in (row*count+i, row*count+j, (row+1)*count+j, (row+1)*count+i)]
                tone = rng.choice(palette)
                self.mesh((a,b,c,d), [(0,2,1), (0,3,2)], tone)
        crown = rings[-count:]
        center = (x+drift, base+height*1.012, z)
        for i in range(count):
            self.mesh((crown[i], crown[(i+1)%count], center), [(0,2,1)], rng.choice(palette))

    def label(self, text, x, height, depth, size, color):
        curve = bpy.data.curves.new("Sign Lettering", "FONT")
        curve.body = text
        curve.size = size
        curve.align_x = "CENTER"
        curve.align_y = "CENTER"
        obj = bpy.data.objects.new("Sign Lettering", curve)
        bpy.context.collection.objects.link(obj)
        depsgraph = bpy.context.evaluated_depsgraph_get()
        evaluated = obj.evaluated_get(depsgraph)
        mesh = evaluated.to_mesh()
        center_y = (min(v.co.y for v in mesh.vertices) + max(v.co.y for v in mesh.vertices)) * .5
        self.mesh([(x + v.co.x, height + v.co.y - center_y, depth - v.co.z) for v in mesh.vertices],
                  [tuple(reversed(p.vertices)) for p in mesh.polygons], color, False)
        evaluated.to_mesh_clear()
        bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.curves.remove(curve)

    def create(self):
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata(self.points, [], self.faces)
        mesh.update()
        colors = mesh.color_attributes.new(name="CartColor", type="BYTE_COLOR", domain="CORNER")
        sun = Vector(blender_point((-.65, .82, -.43))).normalized()
        for poly, (swatch, shade) in zip(mesh.polygons, self.swatches):
            base = rgb(swatch)
            diffuse = max(0, poly.normal.dot(sun))
            # Face lighting keeps the cliffs legible with the SDK unlit material on Quest.
            light = .69 + .31 * diffuse if shade else 1
            tint = (base[0]*light, base[1]*(.83+.17*light)*light, base[2]*(.92+.08*light))
            for index in poly.loop_indices:
                colors.data[index].color_srgb = (*tint, 1)
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.collection.objects.link(obj)
        mesh.materials.append(vertex_material)
        return obj


def pine(section, x, y, z, height):
    section.beam((x,y,z), (x,y+height*.82,z), height*.065, height*.060, "644447")
    for step in range(3):
        bottom = y + height * (.23 + .20 * step)
        radius = height * (.255 - .048 * step)
        start = .5 * step + x
        ring = [(x + math.cos(start + i*math.tau/6)*radius, bottom,
                 z + math.sin(start + i*math.tau/6)*radius) for i in range(6)]
        peak = (x+.08*step, bottom+height*.38, z+.09*step)
        section.mesh(ring+[peak], [(i,6,(i+1)%6) for i in range(6)],
                     ["425b53", "51664c", "6d7951"][step])
        section.mesh(ring, [tuple(range(6))], "314e4d")


def cliffs():
    section = Section("Cliffs")
    for side in (-1, 1):
        for row, z in enumerate((-2, 6, 16, 26, 37, 49, 60, 72, 83)):
            y = road(max(5, z))
            w = rng.uniform(4.2, 6.0)
            x = side * (w + rng.uniform(5.5, 8.4))
            top = y + rng.uniform(3.2, 8.1) + (2 if side == -1 else 0)
            section.terrain(x, z, y-18, w, rng.uniform(6, 9), 18+top-y, ROCK, side*1.2)
            for _ in range(2):
                pine(section, x+rng.uniform(-.8,.8), top-.65, z+rng.uniform(-1.6,1.6), rng.uniform(1.5,3.7))
            if row > 1:
                section.terrain(side*5.4, z+1.8, y-11, 2, 4.6, 9.4, STONE)
    # Frame the back of the board bay without crossing the access door offset.
    section.terrain(0, -17, -8.0, 15, 7.0, 22, ROCK, 1.5)
    # Rock below the elevated starting ledge, recessed from the entry marker and drop.
    for z in (11, 17, 25, 33, 46, 59):
        section.terrain(0, z, -8.5, 3.55, 4.8, road(z)+6.86, STONE,
                        layers=[(0,1),(.55,1),(.83,.89),(1,.95)])
    return section


def skyline():
    section = Section("DistantRidges")
    for row, z in enumerate((110, 165, 228)):
        palette = [
            ["8b6c81", "a97c89", "bc8f93"], ["a6849d", "b58ba1", "cb9ea8"],
            ["b391b4", "c5a0bd", "d2a4b8"],
        ][row]
        for x in range(-125,126,16+row*5):
            peak = 11 + abs(x) * .125 + rng.uniform(-6, 13) + row * 2
            section.terrain(x, z+rng.uniform(-10, 10), -19, rng.uniform(14,23), 24, 19+peak,
                            palette, rng.uniform(-8,8), [(0,1),(.45,.81),(.83,.35),(1,.07)])
    return section


def cascade():
    section = Section("Cascade")
    centers = [(10.4,12.0,46), (10.2,10.6,45.4), (9.4,4.8,44.8),
               (8.9,-2,44.2), (8.7,-6,42.8), (8.65,-7.4,39.2)]
    for index, (a, b) in enumerate(zip(centers, centers[1:])):
        for band, color in enumerate(("80b4c7", "a2d6df", "d4ece8", "74b2c7", "a4d9df")):
            left = (band-2.5)*.59
            right = left+.60
            spreads = 1 + index*.12
            section.mesh([(a[0]+left,a[1],a[2]), (a[0]+right,a[1],a[2]),
                          (b[0]+right*spreads,b[1],b[2]), (b[0]+left*spreads,b[1],b[2])],
                         [(0,3,2,1),(0,1,2,3)], color, False)
    return section


def maintenance():
    section = Section("MaintenanceBay")
    # Keep the machine's center bay and all of the board launch lane open.
    for x in (-3.30, 3.30):
        for z in (5.35, 10.62):
            section.box(x, 10.08, z, .34, 3.8, .38, STEEL)
            section.box(x, 8.66, z, .48, .30, .52, RUST)
            section.box(x, 11.72, z, .42, .44, .49, PALE_STEEL)
        section.beam((x,11.83,5.12), (x,11.83,10.9), .36,.35, STEEL)
        section.beam((x,11.07,5.38), (x,11.82,6.40), .17,.20, RUST)
    for i in range(13):
        x = (i-6)*.581
        y = 12.62 - abs(x)*.141
        section.box(x, y, 8.0, .588, .16, 6.15, RUST if i%3 else "c16b45")
        section.box(x-.27, y+.10, 8.0, .035, .053, 6.14, "e68c56")
    section.box(0, 11.84, 5.22, 6.98, .62, .37, STEEL)
    section.box(0, 11.86, 10.73, 6.80, .49, .37, STEEL)
    section.box(0, 12.10, 10.516, 6.85, .055, .08, GOLD, False)
    section.box(0, 12.18, 5.04, 7.06, .085, .12, GOLD, False)
    section.box(0, 11.52, 5.04, 7.06, .055, .12, PALE_STEEL)
    section.label("HOVERBOARD SERVICE", 0, 11.85, 5.025, .48, "ffebcf")
    section.label("TAKE BOARD   /   GATES 1 - 2 - 3", 0, 11.85, 10.526, .38, "ffebcf")
    for side in (-1,1):
        x = side*3.9
        section.box(x, 8.91, 8, 1.02, 1.17, 2.35, STEEL)
        section.box(x, 9.53, 8, 1.16, .14, 2.51, PALE_STEEL)
        for row in range(3):
            y = 8.60 + row*.27
            section.box(x, y, 6.80, .89, .21, .07, RUST)
            section.box(x, y, 6.755, .38, .055, .04, CREAM)
        section.box(x,10.1,10.3, .85,2.05, .75, STEEL)
        section.box(x,10.8,9.90, .59,.39,.08, CYAN, False)
        section.beam((x,9.61,7.7),(x,10.08,7.95),.53,.08,DARK)
        section.beam((x,9.66,7.68),(x,10.05,7.89),.43,.04,CYAN, False)
    section.box(-2.07, 8.45, 5.9, 1.02, .30, .88, STEEL)
    section.box( 2.07, 8.45, 5.9, 1.02, .30, .88, STEEL)
    return section


def gate(number, z, target, accent):
    section = Section(f"RaceGate{number:02}")
    ground = road(z)
    # Distinct silhouettes and an offset marker over the true scoring lane.
    frames = [
        [(-3.74,-.65),(-3.74,2.35),(-2.73,3.60),(2.73,3.60),(3.74,2.35),(3.74,-.65)],
        [(-3.78,-.65),(-3.78,2.85),(-2.93,3.25),(2.93,3.25),(3.78,2.85),(3.78,-.65)],
        [(-3.80,-.65),(-3.80,2.56),(-2.61,3.29),(0,4.11),(2.61,3.29),(3.80,2.56),(3.80,-.65)],
    ]
    chain = frames[number-1]
    for a,b in zip(chain,chain[1:]):
        start, end = (a[0],ground+a[1],z), (b[0],ground+b[1],z)
        section.beam(start,end,.56,.65,STEEL)
        section.beam((start[0],start[1],z-.36),(end[0],end[1],z-.36),.29,.16,accent,False)
    for side in (-1, 1):
        section.box(side*3.79, ground+.06,z,.76,1.08,.93,STEEL)
        for i in range(number):
            section.box(side*3.79,ground+1.01+i*.28,z-.44,.40,.11,.10,CREAM,False)
    height = ground + (3.53, 3.19, 3.60)[number-1]
    for side in (-1,1):
        x = target + side*.50
        section.box(x, height-.02,z-.45,.035,.56,.13,accent,False)
    section.box(target, height,z-.46,.97,.54,.16,DARK)
    section.label(f"{number:02}", target, height-.015, z-.548, .53, "ffebcf")
    outline = [(target-.20,height-.30),(target+.20,height-.30),(target,height-.54)]
    section.prism(outline,z-.54,z-.39,accent,False)
    return section


def surface(section, polygon, color, elevation=road):
    section.mesh([(x,elevation(z),z) for x,z in polygon], [tuple(reversed(range(len(polygon))))], color, False)


def road_marks():
    section = Section("RoadMarkings")
    surface_height = lambda z: road(z)+.014
    for side in (-1,1):
        x = side * .72
        surface(section, [(x-.038,5.26),(x+.038,5.26),(x+.038,6.76),(x-.038,6.76)],
                CYAN,surface_height)
        for z in (5.26,6.68):
            center = side*.56
            surface(section, [(center-.20,z),(center+.20,z),(center+.20,z+.08),(center-.20,z+.08)],
                    CYAN,surface_height)
    for side in (-1,1):
        x = side*2.81
        surface(section,[(x-.035,5.0),(x+.035,5.0),(x+.035,65.63),(x-.035,65.63)],
                "eab574",surface_height)
        for i in range(14):
            z = 7 + i*4.3
            for offset in (0,.42):
                surface(section,[(x-.115,z+offset),(x+.115,z+offset),
                                 (x+.115,z+offset+.15),(x-.115,z+offset+.15)],
                        CREAM,surface_height)
    for number,z,x,accent in ((1,20,-1.4,GOLD),(2,40,1.4,CYAN),(3,60,-1.4,"ff8e83")):
        for distance in (9,6.5,4,1.8):
            span = .24 + .021 * (9-distance)
            at = z-distance
            surface(section,[(x-span,at),(x,at+.22),(x+span,at),(x+span,at+.14),
                             (x,at+.47),(x-span,at+.14)],accent,surface_height)
        for i in range(10):
            a = x-1.25 + i*.25
            surface(section,[(a,z-.035),(a+.19,z-.035),(a+.19,z+.035),(a,z+.035)],
                    accent,surface_height)
    for row in range(2):
        for column in range(14):
            x, z = -2.8+column*.4, 67.3+row*.40
            color = CREAM if (row+column)%2 else DARK
            surface(section,[(x,z),(x+.4,z),(x+.4,z+.4),(x,z+.4)],color,lambda _:.016)
    for side in (-1,1):
        section.box(side*4.36,1.42,68.08,.36,2.88,.56,STEEL)
        section.box(side*4.36,2.87,68.08,.65,.32,.63,RUST)
    section.box(0,3.09,68.08,9.10,.34,.45,STEEL)
    section.box(0,2.99,67.80,3.05,.73,.34,DARK)
    section.label("FINISH", 0, 2.99, 67.616, .53, "ffebcf")
    for side in (-1,1):
        for check in range(3):
            x = side * (1.12 + check*.27)
            section.box(x,3.16-(check%2)*.31,67.597,.25,.27,.06,CREAM,False)
        for i in range(12):
            z = 9 + i*4.56
            x = side*3.33
            y = road(z)
            section.box(x,y+.72,z,.16,.15,.37,STEEL)
            section.box(x,y+.81,z,.13,.038,.29,CREAM,False)
    return section


def entry():
    section = Section("EntrySigns")
    # Side-mounted pylons leave the start trigger and green floor chevrons exposed.
    for side in (-1,1):
        x = side*2.57
        section.box(x,.70,3.77,.39,1.40,.54,STEEL)
        section.box(x,1.41,3.77,.49,.18,.60,PALE_STEEL)
        section.box(x,1.40,3.446,.31,.083,.05,"72ff9c",False)
    section.box(0,2.20,5.18,4.64,.62,.23,STEEL)
    for side in (-1,1):
        section.box(side*2.13,1.00,5.17,.19,2,.24,STEEL)
    section.box(0,2.49,5.11,4.72,.06,.13,GOLD,False)
    section.box(0,1.66,4.14,3.78,.39,.17,DARK)
    return section


def sky():
    width, height = 1024, 512
    rng = random.Random(812)
    horizon = (250,169,126)
    upper = (104,116,175)
    zenith = (66,77,132)
    lower = (109,85,105)
    clouds = [(rng.randrange(width),rng.uniform(.034,.25),rng.uniform(27,155),rng.uniform(.009,.036))
              for _ in range(30)]
    rows = bytearray()
    for j in range(height):
        altitude = .5 - j/(height-1)
        if altitude >= 0:
            first = tuple(horizon[k]+(upper[k]-horizon[k])*min(1,altitude*4.7)**.68 for k in range(3))
            t = max(0, (altitude-.21)/.29)
            color = tuple(first[k]+(zenith[k]-first[k])*t for k in range(3))
        else:
            t = min(1, -altitude*4)
            color = tuple(horizon[k]+(lower[k]-horizon[k])*t for k in range(3))
        candidates = [(x,y,w,h) for x,y,w,h in clouds if abs(y-altitude) < h*1.7]
        rows.append(0)
        for i in range(width):
            cloud = 0
            for x,y,w,h in candidates:
                dx = (i-x+width/2)%width-width/2
                edge = (dx/w)**2 + ((altitude-y-.007*math.sin(dx*.072))/h)**2
                cloud = max(cloud, max(0, min(1,(1-edge)*3))*.71)
            dx = ((i-784+width/2)%width-width/2) * 2
            dy = j-height*.44
            r = math.hypot(dx,dy)
            sun = max(0,min(1,(9-r)*1.8))
            glow = .53*math.exp(-r*r/4200)
            pink = (251,167,153)
            radiance = (255,239,178)
            for k in range(3):
                base = color[k]+(pink[k]-color[k])*cloud
                value = base+(radiance[k]-base)*max(sun,glow)
                rows.append(round(value))
    def chunk(kind, data):
        return struct.pack(">I",len(data))+kind+data+struct.pack(">I",zlib.crc32(kind+data))
    header = struct.pack(">IIBBBBB",width,height,8,2,0,0,0)
    (OUTPUT/"CanyonEvening.png").write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",header)
        +chunk(b"IDAT",zlib.compress(rows,9))+chunk(b"IEND",b""))


if __name__ == "__main__":
    OUTPUT.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    vertex_material = bpy.data.materials.new("Cart Face Colors")
    vertex_material.use_nodes = True
    tree = vertex_material.node_tree
    attribute = tree.nodes.new("ShaderNodeVertexColor")
    attribute.layer_name = "CartColor"
    surface_node = next(node for node in tree.nodes if node.type == "BSDF_PRINCIPLED")
    tree.links.new(attribute.outputs["Color"], surface_node.inputs["Base Color"])
    tree.links.new(attribute.outputs["Color"], surface_node.inputs["Emission Color"])
    surface_node.inputs["Emission Strength"].default_value = .8
    sections = [cliffs(), skyline(), cascade(), maintenance(), entry(), road_marks(),
                gate(1,20,-1.4,GOLD), gate(2,40,1.4,CYAN), gate(3,60,-1.4,"ff8e83")]
    for section in sections:
        section.create()
    bpy.context.scene.view_settings.view_transform = "Standard"
    eye = Vector(blender_point((-1.9, 10.08, 5.5)))
    target = Vector(blender_point((0, 9.60, 16.5)))
    bpy.ops.object.camera_add(location=eye)
    camera = bpy.context.object
    camera.name = "Workshop Eye Height"
    camera.rotation_euler = (target-eye).to_track_quat("-Z", "Y").to_euler()
    camera.data.lens = 24
    bpy.context.scene.camera = camera
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                area.spaces.active.region_3d.view_perspective = "CAMERA"
                area.spaces.active.shading.color_type = "VERTEX"
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/"CartDownhill.blend"))
    bpy.ops.export_scene.fbx(filepath=str(OUTPUT/"CartDownhill.fbx"), object_types={"MESH"},
                             axis_forward="-Z", axis_up="Y", mesh_smooth_type="OFF",
                             use_triangles=True, colors_type="LINEAR", add_leaf_bones=False)
    sky()




