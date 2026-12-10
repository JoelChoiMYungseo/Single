"""Regenerate independent two-player Magnetic Run visuals in background Blender."""
import ast
import json
from math import cos, sin, pi, tau
from pathlib import Path
import bpy
from mathutils import Vector

SOURCE = Path(__file__).resolve().parent
PROJECT = SOURCE.parents[2]
ART = PROJECT/"Assets/Port/MagneticRun/DuoArt"
MODELS = ART/"Models"
MODELS.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
materials={}
for item in json.loads((ART/"Palette.json").read_text())["entries"]:
    rgb=[value/255 for value in bytes.fromhex(item["hex"][1:])]
    rgba=tuple(value/12.92 if value<=.04045 else ((value+.055)/1.055)**2.4 for value in rgb)+(1,)
    material=bpy.data.materials.new(item["name"])
    material.diffuse_color=rgba
    material.use_nodes=True
    shader=next(node for node in material.node_tree.nodes if node.type=="BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value=rgba
    shader.inputs["Roughness"].default_value=.72
    materials[item["name"]]=material

legacy=PROJECT/"Tools/MagneticRun/build_lab.py"
tree=ast.parse(legacy.read_text(encoding="utf-8"))
assembly=next(node for node in tree.body if isinstance(node,ast.ClassDef) and node.name=="Assembly")
exec(compile(ast.Module(body=[assembly],type_ignores=[]),str(legacy),"exec"),globals())


def export(part):
    existing=set(bpy.data.objects)
    part.build()
    bpy.ops.object.select_all(action="DESELECT")
    for obj in set(bpy.data.objects)-existing:
        obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(MODELS/(part.name+".fbx")),use_selection=True,
        object_types={"MESH"},axis_forward="-Z",axis_up="Y",bake_space_transform=True,
        add_leaf_bones=False,bake_anim=False,colors_type="LINEAR")


# Local palm face z=0, station centre y=0. Rear structure stays behind the hit face.
station=Assembly("DuoHandStation")
station.box("Frame",(0,-.62,.27),(1.06,.94,.66),.11)
station.box("Steel",(0,-1.10,.27),(1.24,.16,.92),.07)
station.box("Steel",(0,0,.19),(1.10,.92,.34),.12)
station.box("Board",(0,0,.009),(.92,.73,.045),.10)
station.box("Cream",(0,-.04,-.022),(.21,.27,.018),.055)
for i in range(4):
    station.box("Cream",(-.12+i*.08,.155,-.022),(.052,.22,.018),.025)
station.box("Cream",(.17,-.025,-.022),(.085,.18,.018),.025,-.55)
station.box("Board",(0,0,.385),(.92,.73,.045),.10)
station.box("Cream",(0,-.04,.43),(.21,.27,.018),.055)
for i in range(4):
    station.box("Cream",(-.12+i*.08,.155,.43),(.052,.22,.018),.025)
station.box("Cream",(.17,-.025,.43),(.085,.18,.018),.025,-.55)
station.tube("Frame",[(.47,-.85,.42),(.67,-.75,.42),(.77,-.33,.42),
    (.69,.13,.42),(.39,.35,.42)],.072)
station.box("Board",(0,.69,.21),(1.80,.46,.12),.06)
export(station)

# Single flat renderer per state lets the SDK address each active object by name.
halo=Assembly("DuoStateHalo")
halo.ring("Cream",(0,0,0),.405,.35,.025,sides=16)
halo.ring("Cream",(0,0,.49),.405,.35,.025,sides=16)
export(halo)

floor_ring=Assembly("DuoFloorRing")
floor_ring.ring("Cream",(0,0,0),.405,.35,.025,sides=24)
export(floor_ring)

# Bridge pivot lies on the walking surface. The art builder derives metres from collider size.
deck=Assembly("DuoBridgeDeck")
deck.box("Frame",(0,-.15,0),(2.6,.30,6),.10)
for z in (-2.5,-1.5,-.5,.5,1.5,2.5):
    deck.box("Steel",(0,-.005,z),(2.22,.01,.91),.04)
    for side in (-1,1):
        deck.box("Yellow",(side*1.20,.007,z),(.13,.014,.54))
for z in (-2,0,2):
    shape=[(-.36,-.15),(0,.12),(.36,-.15),(.36,-.02),(0,.25),(-.36,-.02)]
    deck.faces("Teal",[(x,.014,z+dz) for x,dz in shape],[(0,1,4,5),(1,2,3,4)])
export(deck)

board=Assembly("DuoStatusBoard")
board.box("Frame",(0,0,.10),(5.42,1.42,.20),.08)
board.box("Board",(0,0,-.025),(5.20,1.20,.06),.04)
for side in (-1,1):
    board.box("Teal" if side<0 else "Yellow",(side*2.53,0,-.07),(.04,1.06,.025))
export(board)

bay=Assembly("DuoBayFrame")
for side in (-1,1):
    bay.box("Board",(side*5.83,2.2,10),(.22,4.4,20),.04)
    for z in (1,5,11,15,19):
        bay.box("Frame",(side*5.5,2.15,z),(.40,4.3,.44),.06)
        bay.box("Steel",(side*5.5,.14,z),(.70,.28,.70),.06)
    bay.box("Steel",(side*5.58,.67,10),(.12,.16,19.8))
    bay.tube("Orange",[(side*5.25,1.5,2),(side*5.25,3,2),
        (side*5.25,3.55,2.6),(side*5.25,3.7,3.4),(side*5.25,3.7,16),
        (side*5.25,3.5,17),(side*5.25,2.5,17.5)],.12)
    for z in (3,17):
        bay.box("Frame",(side*5.15,1.0,z),(.55,1.8,.85),.10)
        for coil in range(6):
            bay.box("Teal" if side<0 else "Yellow",(side*5.15,.44+coil*.19,z-.47),(.44,.07,.09),.025)
for z in (1,19):
    bay.box("Frame",(0,4.32,z),(11.3,.30,.44),.05)
    for x in (-3.8,0,3.8):
        bay.box("Cream",(x,4.10,z),(.8,.06,.20))
    for x in (-4,-2,0,2,4):
        bay.box("Orange",(x,4.58,z),(1.83,.10,.10),.02,.27 if x%4==0 else -.27)
for x in (-3.95,3.95):
    bay.box("Green",(x,.012,18),(.07,.012,3.10))
for z in (16.45,19.55):
    bay.box("Green",(0,.012,z),(7.90,.012,.07))
export(bay)

lobby=Assembly("DuoLobbyFrame")
for side in (-1,1):
    lobby.box("Board",(side*5.83,2.2,4),(.22,4.4,8),.04)
    for z in (1,7):
        lobby.box("Frame",(side*5.5,2.15,z),(.40,4.3,.44),.06)
    lobby.tube("Orange",[(side*5.25,.5,2),(side*5.25,2.8,2),
        (side*5.25,3.5,2.7),(side*5.25,3.7,3.5),(side*5.25,3.7,7.5)],.12)
lobby.box("Frame",(0,4.32,7),(11.3,.30,.44),.05)
for x in (-3.8,0,3.8):
    lobby.box("Cream",(x,4.10,7),(.8,.06,.20))
export(lobby)

stats={}
for obj in scene.objects:
    if obj.type=="MESH":
        obj.data.calc_loop_triangles()
        stats[obj.name]=len(obj.data.loop_triangles)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/"MagneticDuoArt.blend"))
(SOURCE/"mesh-statistics.json").write_text(json.dumps({"triangles":sum(stats.values()),"meshes":stats},indent=2))
print(f"Magnetic duo visuals: {len(stats)} meshes / {sum(stats.values())} triangles")
