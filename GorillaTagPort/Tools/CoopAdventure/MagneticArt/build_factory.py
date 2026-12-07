"""Generate CoopAdventure entrance and bridge parts in an isolated Blender process."""
import ast
import json
from math import cos, sin, pi, tau
from pathlib import Path
import bpy
from mathutils import Vector

SOURCE = Path(__file__).resolve().parent
PROJECT = SOURCE.parents[2]
ART = PROJECT / "Assets/Port/CoopAdventure/Art/MagneticArt"
ART.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
materials = {}
for swatch in json.loads((ART / "Palette.json").read_text())["entries"]:
    rgb = [v / 255 for v in bytes.fromhex(swatch["hex"][1:])]
    rgba = tuple(v / 12.92 if v <= .04045 else ((v+.055)/1.055)**2.4 for v in rgb) + (1,)
    material = bpy.data.materials.new(swatch["name"])
    material.diffuse_color = rgba
    material.use_nodes = True
    shader = next(n for n in material.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = rgba
    shader.inputs["Roughness"].default_value = .72
    materials[material.name] = material

# Reuse only the established mesh assembler. Running the old generator would
# also rebuild the independent Magnetic Run map, so compile its class alone.
old_source = PROJECT / "Tools/MagneticRun/build_lab.py"
tree = ast.parse(old_source.read_text(encoding="utf-8"))
assembly = next(node for node in tree.body if isinstance(node, ast.ClassDef) and node.name == "Assembly")
exec(compile(ast.Module(body=[assembly], type_ignores=[]), str(old_source), "exec"), globals())


def export_part(part):
    before = set(bpy.data.objects)
    part.build()
    bpy.ops.object.select_all(action="DESELECT")
    for obj in set(bpy.data.objects) - before:
        obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(ART / (part.name + ".fbx")), use_selection=True,
        object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        add_leaf_bones=False, bake_anim=False, colors_type="LINEAR")


def arch(a, z, width, height):
    for side in (-1, 1):
        a.box("DeepTeal", (side*width/2,height/2,z), (.48,height,.62), .10)
        a.box("Steel", (side*width/2,.12,z), (.78,.24,.88), .08)
        a.box("Orange", (side*(width/2-.10),height-.38,z-.33), (.28,.48,.06), .07)
    a.box("DeepTeal", (0,height,z), (width+.45,.48,.62), .10)
    a.box("Cream", (0,height-.05,z-.35), (width-.56,.22,.06), .05)
    for x in (-width*.28, width*.28):
        a.box("CreamLight", (x,height-.30,z), (.76,.07,.22))


def arrow(a, x, z, material="Green"):
    points = [(-.48,-.20),(0,.13),(.48,-.20),(.48,-.04),(0,.30),(-.48,-.04)]
    a.faces(material, [(x+dx,.022,z+dz) for dx,dz in points], [(0,1,4,5),(1,2,3,4)])


entry = Assembly("FactoryEntrance")
entry.box("DeepTeal", (0,-.21,4), (12,.42,8))
for z in (1,3,5,7):
    for x in (-4,-2,0,2,4):
        entry.box("Cream", (x,.006,z), (1.96,.012,1.96))
arch(entry, 1.3, 10.6, 4.4)
arch(entry, 7.65, 10.6, 4.4)
for side in (-1,1):
    entry.box("Cream", (side*5.72,1.7,4.5), (.38,3.4,6.6), .10)
    entry.box("DeepTeal", (side*5.48,.45,4.5), (.18,.78,6.5), .06)
    entry.box("Orange", (side*5.44,1.15,4.5), (.14,.14,6.5))
    entry.tube("Teal", [(side*5.30,2.1,2),(side*5.30,3.2,2),
        (side*5.30,3.56,2.35),(side*5.30,3.66,3),(side*5.30,3.66,6.7),
        (side*5.30,3.35,7.2)], .17)
    entry.ring("Orange", (side*5.3,2.65,1.95), .27,.18,.16, sides=10)
for z in (2.1,3.1,4.1,5.1,6.1):
    arrow(entry, 0,z)
# Large inset header, readable through the entry camera without covering the partner.
entry.box("DeepTeal", (0,3.67,7.19), (4.6,.86,.22), .12)
entry.box("Cream", (0,3.67,7.057), (4.35,.63,.08), .08)
export_part(entry)

shell = Assembly("MagneticBridgeShell")
for center, length in ((2.5,5),(15.5,9)):
    shell.box("DeepTeal", (0,-.22,center), (12,.44,length))
    for x in (-4,-2,0,2,4):
        shell.box("Cream", (x,.007,center), (1.96,.014,length-.08))
shell.box("Dark", (0,-1.15,8), (11.8,.25,6))
for side in (-1,1):
    # Side rails and services remain outside the long mutual sightline.
    for z in (2,6.3,10.3,14.4,18.4):
        shell.box("DeepTeal",(side*5.5,1.75,z),(.45,3.5,.50),.07)
    shell.box("Cream",(side*5.75,1.25,10),(.27,2.5,20),.06)
    shell.box("Teal",(side*5.55,2.7,10),(.35,.30,20),.07)
    shell.tube("Orange",[(side*5.15,.5,3),(side*5.15,2.7,3),
        (side*5.15,3.2,3.5),(side*5.15,3.36,5),(side*5.15,3.36,12),
        (side*5.15,3.1,13),(side*5.15,1.0,13)],.16)
    for z in (5,11):
        shell.box("Orange",(side*3.45,-.08,z), (5.0,.18,.30),.05)
    for z in (5.8,7.2,8.6,10.0,11.4,12.5):
        shell.box("Teal",(side*3,-.58,z),(.22,.35,.95),.07)
arch(shell, 1, 10.8,4.4)
arch(shell,18.6,10.8,4.4)
for z in (3,4,12,13.1,17.3,18.3):
    arrow(shell,0,z)
for side in (-1,1):
    for z in (1,2,3,4,12,13,14,15,16,17):
        shell.box("Orange",(side*5.12,.017,z),(.30,.02,.58),.03)
export_part(shell)

deck = Assembly("MagneticBridgeDeck")
deck.box("DeepTeal",(0,-.18,0),(2.6,.36,6),.12)
for z in (-2.5,-1.5,-.5,.5,1.5,2.5):
    deck.box("Cream",(0,.012,z),(2.25,.024,.91),.08)
    for side in (-1,1):
        deck.box("Orange",(side*1.21,.028,z),(.16,.03,.56),.025)
for z in (-2,0,2):
    arrow(deck,0,z,"RoleTeal")
for side in (-1,1):
    deck.box("Steel",(side*1.1,-.40,0),(.14,.17,6),.04)
export_part(deck)

console = Assembly("MagneticTouchConsole")
console.box("DeepTeal",(0,-.66,.14),(1.05,.96,.66),.13)
console.box("Steel",(0,-1.11,.13),(1.28,.16,.94),.07)
console.box("Orange",(0,-.03,.055),(1.14,.97,.36),.13)
console.box("Cream",(0,0,-.155),(.94,.76,.10),.12)
console.ring("DeepTeal",(0,.04,-.218),.30,.25,.04,sides=12)
console.box("DeepTeal",(0,.03,-.25),(.21,.26,.025),.05)
for i in range(4):
    console.box("DeepTeal",(-.12+i*.08,.22,-.25),(.055,.21,.025),.02)
console.box("DeepTeal",(.18,.035,-.25),(.085,.20,.025),.025, -.45)
for y in (-.25,.31):
    console.box("Steel",(0,y,.29),(.85,.085,.08),.025)
console.tube("Teal",[(.40,-.8,.35),(.68,-.7,.38),(.75,-.35,.45),
    (.66,.11,.45),(.38,.35,.43)],.07)
export_part(console)

lamp = Assembly("MagneticConsoleLamp")
lamp.ring("Steel",(0,0,.015),.13,.09,.06,sides=10)
lamp.box("CreamLight",(0,0,-.03),(.15,.15,.035),.04)
export_part(lamp)

statistics = {}
for obj in scene.objects:
    if obj.type == "MESH":
        obj.data.calc_loop_triangles()
        statistics[obj.name] = len(obj.data.loop_triangles)
camera = bpy.data.cameras.new("Entrance eye")
camera_obj = bpy.data.objects.new("Entrance eye",camera)
scene.collection.objects.link(camera_obj)
camera_obj.location = (0,-1.25,1.47)
camera_obj.rotation_euler = (Vector((0,-8,1.47))-camera_obj.location).to_track_quat("-Z","Y").to_euler()
scene.camera = camera_obj
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "CoopMagneticFactory.blend"))
(SOURCE / "mesh-statistics.json").write_text(json.dumps({"triangles":sum(statistics.values()),"meshes":statistics},indent=2))
print(f"Coop Magnetic factory: {len(statistics)} meshes, {sum(statistics.values())} triangles")
