"""Build the cooperative Squishy art kit. Run with Blender 4.3 in background mode."""
import importlib.util
import json
from math import cos, pi, sin
from pathlib import Path

import bpy
from mathutils import Vector

SOURCE = Path(__file__).resolve().parent
PROJECT = SOURCE.parents[2]
spec = importlib.util.spec_from_file_location("squishy_base", PROJECT / "Tools/SquishySquad/build_art.py")
kit = importlib.util.module_from_spec(spec)
spec.loader.exec_module(kit)
kit.MODELS = PROJECT / "Assets/Port/CoopAdventure/Art/SquishyArt/Models"
kit.MODELS.mkdir(parents=True, exist_ok=True)
PALETTE = dict(kit.PALETTE, teal="17636D", aqua="39C9C4", orange="F48B45", yellow="FFD75D",
               navy="163D48", lime="B7EF64")
orb, tile, tube, ribbon = kit.orb, kit.tile, kit.tube, kit.ribbon


def arc(group, name, center, radius, width, color, start=0, sweep=2*pi, steps=32):
    x, y, z = center
    previous = None
    for i in range(steps+1):
        angle = start + sweep*i/steps
        current = (x + cos(angle)*radius, y + sin(angle)*radius, z)
        if previous:
            tube(group, name, previous, current, width, color, sides=8)
        previous = current


def star(group, name, center, radius, color):
    x, y, z = center
    mesh = bpy.data.meshes.new(name)
    verts = [(x,y,z)]
    for i in range(10):
        a = pi/2 + i*pi/5
        r = radius if i%2 == 0 else radius*.46
        verts.append((x+cos(a)*r,y+sin(a)*r,z))
    vertices = [kit.point(*v) for v in verts]
    faces = [(0,(i+1)%10+1,i+1) for i in range(10)]
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    mesh.materials.append(bpy.data.materials[color])
    kit.groups[group].append(obj)


def friend():
    kit.characters()
    for obj in kit.groups.pop("Enemy"):
        bpy.data.objects.remove(obj, do_unlink=True)
    objects = kit.groups.pop("Ally")
    kit.groups["Friend"] = objects
    for obj in objects:
        obj.location *= .66
        obj.scale *= .66
    # Bright cheek rims remain distinct from the peach face. Both cheeks can be pulled.
    for side in (-1,1):
        arc("Friend", "Yellow cheek pull rim", (.205*side,.008,-.315), .067, .013, "yellow", steps=16)
        orb("Friend", "Yellow cheek pull pad", (.205*side,.008,-.32), (.044,.027,.014), "yellow")
    # A teal U handle below the body is reachable from the opposite side to the face.
    arc("Friend", "Teal carry grip", (0,-.12,.09), .147, .038, "aqua",
        start=pi, sweep=pi, steps=12)
    for x in (-.147,.147):
        tube("Friend", "Grip attachment", (x,-.12,.09), (x,-.02,.09), .034, "teal")
    tile("Friend", "Grip center contrast", (0,-.27,.09), (.15,.058,.077), .02, "aqua")
    for side in (-1,1):
        arc("Charge", "Cheek charge rays", (.205*side,.008,-.34), .096, .011, "lime", steps=20)
    for i in range(5):
        a=i*pi/4
        orb("Charge", "Charge lantern", (.43*cos(a),.34+.18*sin(a),0),
            (.038,.038,.038), "lime", steps=8, rings=5)
    star("Happy", "Crown star", (0,.74,-.02), .18, "yellow")
    for side in (-1,1):
        star("Happy", "Celebration star", (.45*side,.26,-.05), .12, "lime")


def palm(group, center, color, size=1):
    x,y,z=center
    orb(group,"Palm", (x,y,z), (.17*size,.19*size,.025), color)
    for dx,dy in ((-.15,.20),(-.05,.28),(.06,.28),(.16,.20)):
        tile(group,"Finger", (x+dx*size,y+dy*size,z),
             (.073*size,.19*size,.045), .025, color)
    tile(group,"Thumb", (x-.20*size,y-.015*size,z),
         (.13*size,.09*size,.045), .025, color, -.5)


def pedestal():
    tile("Pedestal","Foot", (0,.12,0), (1.44,.24,1.2), .11,"navy")
    tile("Pedestal","Cream cabinet", (0,.37,0), (1.22,.43,.98), .10,"cream")
    tile("Pedestal","Teal bumper", (0,.61,0), (1.38,.15,1.14), .065,"teal")
    tile("Pedestal","Soft landing cushion", (0,.71,0), (.94,.12,.80), .05,"sherbet")
    tile("Pedestal","Pickup panel", (-.34,.38,-.504), (.49,.30,.07), .04,"teal")
    palm("Pedestal",(-.34,.35,-.55),"aqua",.43)
    for x in (.13,.30,.47):
        tile("Pedestal","Pull indicator", (x,.39,-.52), (.11,.06,.05), .02,"yellow")
    for x in (-.7,.7):
        orb("Pedestal","Corner rivet",(x,.12,-.44),(.05,.05,.045),"orange",steps=8)
    # State accent overlays share the pedestal's local origin.
    for x in (-.48,0,.48):
        tile("PedestalReady","Ready light",(x,.62,-.58),(.30,.07,.05),.025,"lime")
    for x in (-.48,.48):
        arc("PedestalSuccess","Raised victory arc",(x,.72,-.25),.24,.025,"lime",
            start=0,sweep=pi,steps=12)


def target():
    # Decorative frame has an open centre and no collider. Gameplay contact is a separate disc.
    for x in (-.84,.84):
        tile("TargetFrame","Machine foot",(x,.73,.17),(.72,.24,.72),.09,"navy")
        tube("TargetFrame","Support",(x,.85,.17),(x,1.38,.17),.105,"teal")
    arc("TargetFrame","Chunky orange rim",(0,1.85,.08),1.32,.12,"orange",steps=32)
    arc("TargetFrame","Cream inner rim",(0,1.85,-.09),1.23,.034,"cream",steps=32)
    for side in (-1,1):
        tile("TargetFrame","Role tab",(side*1.48,1.85,.02),(.33,.55,.25),.10,
             "aqua" if side<0 else "yellow")
    # A circular solid face is separate so a miss cannot look like a hit.
    tube("TargetIdle","Target face",(0,1.85,.015),(0,1.85,.095),1.2,"teal",sides=32)
    arc("TargetIdle","Inner target ring",(0,1.85,-.042),.55,.026,"cream",steps=32)
    orb("TargetIdle","Target heart",(0,1.85,-.076),(.17,.17,.028),"sherbet",steps=12)
    arc("TargetReady","Lime ready ring",(0,1.85,-.11),1.17,.032,"lime",steps=32)
    for x in (-1,1):
        tile("TargetReady","Large inward arrow",(x*1.15,2.82,-.12),(.47,.13,.08),.04,"lime",x*.70)
    tube("TargetSuccess","Success face",(0,1.85,.006),(0,1.85,.10),1.2,"lime",sides=32)
    tube("TargetSuccess","Check short",(-.43,1.85,-.12),(-.12,1.55,-.12),.085,"navy",sides=8)
    tube("TargetSuccess","Check tall",(-.12,1.55,-.12),(.48,2.18,-.12),.085,"navy",sides=8)
    for x,y,r in ((-1.35,2.75,.24),(0,3.32,.32),(1.35,2.75,.24)):
        star("TargetSuccess","Success star",(x,y,-.10),r,"yellow")
    for name in ("TargetFrame", "TargetIdle", "TargetReady", "TargetSuccess"):
        for obj in kit.groups[name]:
            obj.location.z -= 1.85


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for name, color in PALETTE.items():
        mat=bpy.data.materials.new(name)
        rgba=(*[kit.linear(int(color[i:i+2],16)/255) for i in (0,2,4)],1)
        mat.diffuse_color=rgba
        mat.use_nodes=True
        node=next(n for n in mat.node_tree.nodes if n.type=="BSDF_PRINCIPLED")
        node.inputs["Base Color"].default_value=rgba
        node.inputs["Roughness"].default_value=.72
    friend()
    pedestal()
    target()
    manifest={}
    source=bpy.context.collection
    for name,objects in kit.groups.items():
        col=bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
        for obj in objects:
            col.objects.link(obj)
            source.objects.unlink(obj)
        kit.export_group(name,objects)
        manifest[name]={"parts":len(objects)}
    # Source staging rows allow inspection of each state without overlapping models.
    for name,objects in kit.groups.items():
        idx=list(kit.groups).index(name)
        for obj in objects:
            obj.location.x+=(idx%4)*3.8
            obj.location.y+=(idx//4)*4
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/"CoopSquishyArt.blend"),compress=True)
    (SOURCE/"model-manifest.json").write_text(json.dumps(manifest,indent=2))
    print("COOP_SQUISHY_ART_OK",len(manifest))


if __name__=="__main__":
    main()
