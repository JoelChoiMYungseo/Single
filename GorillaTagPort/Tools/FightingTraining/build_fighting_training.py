"""Build the editable Fighting Training scene and Unity mesh exchange files."""
import json
import math
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
SOURCE = Path(__file__).resolve().parent
MODELS = ROOT / "Assets/Port/FightingTraining"
GROUPS = ("Architecture", "Bleachers", "Ring", "Fixtures", "Opponent")
PALETTE = {
    "wall": "252037", "bay": "322742", "beam": "43324c", "steel": "443a55",
    "vents": "1c192a", "ceiling": "201b2c", "mat": "514562",
    "seam": "30263b", "mark": "947b82", "border": "7a414b",
    "rope": "a15d64", "brass": "ae7765", "seat": "524164", "seat_alt": "654a68",
    "riser": "362e48", "cloth": "763e52", "lamp": "ffcc88", "violet": "a284e3",
    "amber": "ee985f", "green": "6dffb7", "type": "ffc692", "type_dim": "be929d",
    "heavy": "353c47", "rubber": "575757", "rim": "9d9d9d",
    "foam": "efefef", "panel": "b9b9b9", "eye": "252525", "coil": "c7c7c7",
}
EMISSIVE = {"lamp", "amber", "violet", "green", "type", "type_dim"}
materials = {}
collections = {}


def linear(srgb):
    return srgb / 12.92 if srgb <= .04045 else ((srgb + .055) / 1.055) ** 2.4


def material(key):
    if key not in materials:
        value = PALETTE[key]
        rgb = tuple(linear(int(value[i:i+2], 16) / 255) for i in (0, 2, 4))
        mat = bpy.data.materials.new(key)
        mat.diffuse_color = (*rgb, 1)
        materials[key] = mat
    return materials[key]


def xyz(x, height, z):
    return Vector((x, z, height))


def tag(obj, name, group, color):
    obj.name = name
    for collection in list(obj.users_collection):
        collection.objects.unlink(obj)
    collections[group].objects.link(obj)
    obj.data.materials.append(material(color))
    return obj


def box(group, name, color, pos, size, yaw=0, bevel=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=xyz(*pos))
    obj = bpy.context.object
    obj.dimensions = xyz(*size)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.rotation_euler.z = math.radians(yaw)
    if bevel:
        edge = obj.modifiers.new("Single bevel", "BEVEL")
        edge.width = bevel
        edge.segments = 1
    return tag(obj, name, group, color)


def tube(group, name, color, start, end, radius, sides=8, top_radius=None):
    a, b = xyz(*start), xyz(*end)
    bpy.ops.mesh.primitive_cone_add(vertices=sides, radius1=radius,
                                    radius2=radius if top_radius is None else top_radius,
                                    depth=(b-a).length, location=(a+b)*.5)
    obj = bpy.context.object
    obj.rotation_euler = (b-a).to_track_quat('Z', 'Y').to_euler()
    return tag(obj, name, group, color)


def label(name, color, text, x, height, z, size):
    font = bpy.data.curves.new(name, 'FONT')
    font.body = text
    font.align_x = 'CENTER'
    font.align_y = 'CENTER'
    font.size = size
    obj = bpy.data.objects.new(name, font)
    obj.location = xyz(x, height, z)
    obj.rotation_euler.x = math.pi / 2
    tag(obj, name, "Fixtures", color)


def architecture():
    group = "Architecture"
    box(group, "Back wall", "wall", (0, 4.4, 23), (23, 8.8, .65))
    box(group, "Roof deck", "ceiling", (0, 7.9, 13), (23, .32, 24))
    for side in (-1, 1):
        x = side * 11.25
        box(group, "Side wall", "wall", (x, 4, 12.5), (.64, 8, 21))
        box(group, "Front wall return", "wall", (side*7.15, 3.8, 1.7), (8.2, 7.6, .45))
        box(group, "Raised wall band", "beam", (x-side*.36, 5.6, 12.5), (.32, .45, 20))
        for z in (3.1, 7.1, 11.1, 15.1, 19.1, 22.4):
            box(group, "Side pilaster", "beam", (x-side*.37, 3.85, z), (.42, 7.7, .48), bevel=.055)
        for z in (5.1, 9.1, 13.1, 17.1, 21.1):
            box(group, "Recessed upper panel", "bay", (x-side*.35, 4.4, z), (.10, 2.0, 3.38))
            for h in (4.15, 4.4, 4.65):
                box(group, "Upper panel louver", "vents", (x-side*.41, h, z), (.06, .12, 2.7))
    for z in (4.2, 8.4, 13.0, 17.6, 22.3):
        box(group, "Cross truss", "steel", (0, 6.75, z), (22.3, .21, .24), bevel=.025)
        box(group, "Truss top chord", "beam", (0, 7.58, z), (22.3, .24, .24))
        for i in range(-5, 5):
            start = (2.15*i, 6.78 if i % 2 else 7.5, z)
            end = (2.15*(i+1), 7.5 if i % 2 else 6.78, z)
            tube(group, "Truss web", "steel", start, end, .074, 4)
    for x in (-9, -6, 0, 6, 9):
        box(group, "Back panel", "bay", (x, 3.85, 22.57), (2.7, 6.8, .16))
        box(group, "Back vertical steel", "steel", (x - 1.48, 3.8, 22.35), (.22, 7.6, .38))
    box(group, "Lobby lintel", "beam", (0, 3.9, 1.9), (6.1, .46, .9), bevel=.08)
    for x in (-3.0, 3.0):
        box(group, "Lobby pilaster", "beam", (x, 1.9, 1.9), (.48, 3.8, .82), bevel=.07)


def bleachers():
    group = "Bleachers"
    for side in (-1, 1):
        for row in range(4):
            x, y = side * (7.2 + row * .83), .37 + row * .48
            for bank in (8.5, 15.3):
                box(group, "Riser deck", "riser", (x, y*.5, bank), (.86, y, 5.75))
                box(group, "Riser nosing", "steel", (x-side*.42, y-.04, bank), (.10, .12, 5.79))
                for seat in range(8):
                    z = bank + (seat - 3.5)*.70
                    finish = "seat_alt" if (seat+row+int(bank)) % 5 == 0 else "seat"
                    box(group, "Seat pan", finish, (x, y+.1, z), (.48, .13, .54), bevel=.039 if row == 0 else 0)
                    box(group, "Seat back", finish, (x+side*.235, y+.31, z), (.09, .48, .54), yaw=side*4, bevel=.036)
            box(group, "Aisle step", "riser", (x, y*.5, 11.9), (.85, y, .95))
        for z in (5.5, 11.38, 12.42, 18.28):
            for x, height in ((7.1, .85), (8.75, 1.8), (10, 2.45)):
                tube(group, "Railing support", "steel", (side*x, height-.58, z), (side*x, height, z), .046)
            tube(group, "Raked stair rail", "steel", (side*7.1, .85, z), (side*10, 2.45, z), .06)
    for row in range(3):
        y, z = .49 + row*.46, 18.7 + row*.88
        for x in (-4.25, 4.25):
            box(group, "End stand riser", "riser", (x, y*.5, z), (5.25, y, .88))
            box(group, "End stand nosing", "steel", (x, y-.035, z-.42), (5.25, .11, .10))
            for seat in range(7):
                sx = x + (seat-3)*.70
                box(group, "End stand seat", "seat", (sx, y+.10, z), (.57, .14, .52), bevel=.035 if row == 0 else 0)
                box(group, "End stand seat back", "seat", (sx, y+.34, z+.23), (.57, .44, .10), bevel=.035)


def ring():
    group = "Ring"
    perimeter = [(-3.25, 6.0), (3.25, 6.0), (4.45, 7.2), (4.45, 14.1),
                 (3.25, 15.3), (-3.25, 15.3), (-4.45, 14.1), (-4.45, 7.2)]
    mesh = bpy.data.meshes.new("Chamfered mat")
    vertices = [xyz(x, .013, z) for x, z in perimeter]
    mesh.from_pydata(vertices, [], [tuple(range(len(vertices)))])
    obj = bpy.data.objects.new("Chamfered mat", mesh)
    bpy.context.scene.collection.objects.link(obj)
    tag(obj, "Chamfered mat", group, "mat")
    for i, ((x, z), (nx, nz)) in enumerate(zip(perimeter, perimeter[1:]+perimeter[:1])):
        angle = math.degrees(math.atan2(nz-z, nx-x))
        length = math.hypot(nx-x, nz-z)
        box(group, "Apron stripe", "border", ((x+nx)*.5, .014, (z+nz)*.5),
            (length, .012, .24), yaw=angle)
        if i != 0:
            box(group, "Apron warm stitch", "rope", ((x+nx)*.5, .023, (z+nz)*.5),
                (length-.15, .006, .045), yaw=angle)
    for x in (-2.12, 0, 2.12):
        box(group, "Mat panel seam", "seam", (x, .016, 10.65), (.018, .004, 8.95))
    for z in (7.65, 9.65, 11.65, 13.65):
        box(group, "Mat panel seam", "seam", (0, .016, z), (8.6, .004, .018))
    for side in (-1, 1):
        for z in (8.65, 11.95):
            box(group, "Training stance mark", "mark", (side*.95, .021, z), (.26, .008, .07))
            box(group, "Training stance return", "mark", (side*1.08, .022, z+.09), (.065, .008, .25))
    for a, b in zip(perimeter[2:], perimeter[3:]):
        for height in (.56, .97, 1.37):
            middle = ((a[0]+b[0])*.5, height-.075, (a[1]+b[1])*.5)
            tube(group, "Rope", "rope", (a[0], height, a[1]), middle, .035)
            tube(group, "Rope", "rope", middle, (b[0], height, b[1]), .035)
    for x, z in perimeter[2:]:
        tube(group, "Post foot", "steel", (x,.02,z), (x,.14,z), .22, 8, .16)
        tube(group, "Ring post", "beam", (x,.14,z), (x,1.55,z), .13)
        box(group, "Padded corner sleeve", "border", (x,1.07,z), (.36,.74,.36), bevel=.082)
        tube(group, "Post cap", "brass", (x,1.54,z), (x,1.61,z), .16, 8, .13)


def fixtures():
    group = "Fixtures"
    for z in (5.8, 11.1, 16.4, 21.6):
        for side in (-1, 1):
            x = side * (3.48 if z < 18 else 6.65)
            tube(group, "Fixture hanger", "steel", (x, 7.75, z), (x, 5.49, z), .05)
            box(group, "Overhead light housing", "steel", (x, 5.31, z), (1.36, .35, .58), yaw=side*10, bevel=.1)
            box(group, "Warm diffuser", "lamp", (x, 5.125, z), (1.10, .047, .42), yaw=side*10, bevel=.018)
            # Louvers keep the warm source readable from eye level.
            for dx in (-.43, -.22, 0, .22, .43):
                box(group, "Light louver", "beam", (x+dx, 5.09, z), (.031, .06, .48), yaw=side*10)
    for side in (-1, 1):
        for z in (5.1, 9.1, 13.1, 17.1, 21.1):
            x = side*10.8
            box(group, "Sconce casing", "steel", (x, 3.38, z), (.20, .70, .53), bevel=.06)
            box(group, "Sconce lens", "violet", (x-side*.12, 3.36, z), (.10, .48, .24), bevel=.025)
        for z in (2.75, 3.35, 3.95, 4.55, 5.15):
            box(group, "Start lane marker", "green", (side*1.49, .016, z), (.07, .011, .25), bevel=.012)
        box(group, "Marquee amber edge", "amber", (side*4.22, 3.53, 21.87), (.052, 1.8, .06))
        box(group, "Portrait panel", "cloth", (side*6.8, 3.8, 22.28), (1.52, 2.5, .11), bevel=.05)
        for offset in (-.27,.27):
            box(group, "Banner diagonal", "border", (side*6.8+offset, 3.79, 22.21), (.15, .96, .04))
    box(group, "Arcade marquee backplate", "vents", (0, 3.53, 22.10), (8.6, 1.95, .36), bevel=.14)
    for h in (2.62, 4.42):
        box(group, "Marquee horizontal edge", "amber", (0, h, 21.89), (8.4, .047, .061))
    label("Fighting Training title", "type", "FIGHTING TRAINING", 0, 3.74, 21.877, .68)
    label("Sparring ring label", "type_dim", "S P A R R I N G   R I N G", 0, 3.15, 21.877, .36)


def opponent():
    group = "Opponent"
    tube(group, "Octagonal base", "heavy", (0,-.96,0), (0,-.78,0), .44, 8, .37)
    tube(group, "Spring socket", "rubber", (0,-.78,0), (0,-.64,0), .22, 10, .16)
    points = []
    for i in range(41):
        t = i/40
        angle = math.tau*3.4*t
        points.append((math.cos(angle)*.155, -.72+t*.54, math.sin(angle)*.155))
    for a, b in zip(points, points[1:]):
        tube(group, "Coil", "coil", a, b, .041, 6)
    tube(group, "Lower cap", "rubber", (0,-.23,0), (0,-.13,0), .30, 10, .35)
    tube(group, "Practice torso", "foam", (0,-.15,0), (0,.43,0), .32, 10, .35)
    tube(group, "Chest band", "panel", (0,.39,0), (0,.48,0), .35, 10, .29)
    tube(group, "Neck collar", "rubber", (0,.45,0), (0,.58,0), .23, 10)
    box(group, "Practice head", "foam", (0,.75,-.028), (.49,.48,.47), bevel=.09)
    for x in (-.086,.086):
        box(group, "Inset eyes", "eye", (x,.79,-.269), (.052,.077,.014), bevel=.008)
    for x in (-.395,.395):
        box(group, "Sparring mitt", "panel", (x,.19,-.19), (.30,.33,.34), bevel=.095)
        box(group, "Mitt cuff", "rubber", (x,.19,.013), (.25,.25,.13), bevel=.052)
    tube(group, "Target outline", "rim", (0,.12,-.314), (0,.12,-.354), .20, 16)
    tube(group, "Target ring", "rubber", (0,.12,-.353), (0,.12,-.365), .147, 16)
    tube(group, "Target center", "foam", (0,.12,-.364), (0,.12,-.379), .079, 16)


def export():
    depsgraph = bpy.context.evaluated_depsgraph_get()
    direction = Vector((-.48, -.32, .81)).normalized()
    for group, collection in collections.items():
        positions, normals, colors, indices = [], [], [], []
        for obj in collection.objects:
            evaluated = obj.evaluated_get(depsgraph)
            mesh = evaluated.to_mesh()
            mesh.calc_loop_triangles()
            matrix = obj.matrix_world
            normal_matrix = matrix.to_3x3().inverted().transposed()
            corners = {}
            for tri in mesh.loop_triangles:
                face = mesh.polygons[tri.polygon_index]
                normal = (normal_matrix @ face.normal).normalized()
                rgb = obj.data.materials[face.material_index].diffuse_color
                lamp = obj.data.materials[face.material_index].name in EMISSIVE
                for index in reversed(tri.vertices):
                    key = (index, *tuple(round(component, 4) for component in normal))
                    if key in corners:
                        indices.append(corners[key])
                        continue
                    vertex = matrix @ mesh.vertices[index].co
                    diffuse = max(0, normal.dot(direction))
                    shade = .44 + .56*diffuse
                    if group != "Opponent":
                        stage = math.exp(-((vertex.x/6.5)**2 + ((vertex.y-10.5)/10)**2))
                        shade = min(1, shade + .28*stage)
                    if lamp:
                        shade = 1
                    corners[key] = len(positions)
                    positions.append(dict(zip("xyz", (round(vertex.x, 5), round(vertex.z, 5), round(vertex.y, 5)))))
                    normals.append(dict(zip("xyz", (round(normal.x, 5), round(normal.z, 5), round(normal.y, 5)))))
                    colors.append(dict(zip("rgba", (*[round(c*shade, 5) for c in rgb[:3]], 1))))
                    indices.append(corners[key])
            evaluated.to_mesh_clear()
        path = MODELS / (group + ".fightmesh")
        path.write_text(json.dumps(dict(positions=positions, normals=normals, colors=colors, indices=indices),
                                   separators=(",", ":")), encoding="utf-8")
        print(f"{group}: {len(positions)} vertices, {len(indices)//3} triangles")


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for group in GROUPS:
        collection = bpy.data.collections.new(group)
        bpy.context.scene.collection.children.link(collection)
        collections[group] = collection
    architecture()
    bleachers()
    ring()
    fixtures()
    opponent()
    bpy.context.view_layer.update()
    export()
    # The dummy mesh is exported around its own pivot; place it in the editable scene afterward.
    for obj in collections["Opponent"].objects:
        obj.location += xyz(0, 1, 10)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "FightingTraining.blend"))


if __name__ == "__main__":
    main()
