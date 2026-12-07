"""Standalone solo guidance overlay. Leaves the multiplayer lab model untouched."""
import ast
from math import cos, pi, sin, tau
from pathlib import Path
import bpy
from mathutils import Vector

SOURCE = Path(__file__).resolve().parent
PROJECT = SOURCE.parents[1]
OUTPUT = PROJECT / "Assets/Port/MagneticRun/SoloArt/Models"
OUTPUT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
materials = {}
for name, rgba in {
    "Frame": (.15,.21,.30,1), "Board": (.035,.055,.085,1),
    "Blue": (.10,.65,.85,1), "Red": (.90,.20,.28,1),
    "Green": (.15,.80,.47,1), "Amber": (.95,.65,.19,1),
}.items():
    material = bpy.data.materials.new(name)
    material.diffuse_color = rgba
    material.use_nodes = True
    shader = next(node for node in material.node_tree.nodes if node.type=="BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = rgba
    shader.inputs["Roughness"].default_value = .8
    materials[name] = material

tree = ast.parse((SOURCE / "build_lab.py").read_text(encoding="utf-8"))
assembler = next(node for node in tree.body if isinstance(node,ast.ClassDef) and node.name=="Assembly")
exec(compile(ast.Module(body=[assembler],type_ignores=[]),str(SOURCE/"build_lab.py"),"exec"),globals())


def plate(assembly, center, width, height, accent):
    x,y,z = center
    assembly.box("Frame",(x,y,z+.09),(width+.12,height+.12,.18),.06)
    assembly.box("Board",(x,y,z-.018),(width,height,.06),.04)
    for side in (-1,1):
        assembly.box(accent,(x+side*(width/2-.08),y,z-.06),(.035,height-.14,.025),.01)


guidance = Assembly("SoloGuidance")
plate(guidance,(0,2.71,8.32),5.50,1.25,"Blue")
plate(guidance,(-2.55,1.70,5.40),2.65,1.48,"Blue")
plate(guidance,(2.55,1.70,5.40),2.65,1.48,"Amber")
plate(guidance,(0,3.82,9.2),4.6,.62,"Green")
for index in range(3):
    x = -2.5 if index%2==0 else 2.5
    z = 18+13*index
    plate(guidance,(x,2.78,z-2.60),1.65,.56,"Blue" if index%2==0 else "Red")
plate(guidance,(0,2.40,55.75),3.4,.82,"Green")
# Outline the actual exit volume z53..57 with thin non-colliding paint.
for x in (-3.35,3.35):
    guidance.box("Green",(x,.022,55),(.08,.022,3.8))
for z in (53.1,56.9):
    guidance.box("Green",(0,.022,z),(6.7,.022,.08))
for z in (2.1,2.9,3.7,4.5):
    for x in (-2.4,2.4):
        guidance.box("Green",(x,.020,z),(.08,.018,.40))
guidance.build()
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/"MagneticSoloMarkers.blend"))
bpy.ops.export_scene.fbx(filepath=str(OUTPUT/"MagneticSoloMarkers.fbx"),
    object_types={"MESH"},axis_forward="-Z",axis_up="Y",bake_space_transform=True,
    add_leaf_bones=False,bake_anim=False,colors_type="LINEAR")
triangles = 0
for obj in scene.objects:
    if obj.type=="MESH":
        obj.data.calc_loop_triangles()
        triangles += len(obj.data.loop_triangles)
print(f"Magnetic solo overlay: {triangles} triangles")
