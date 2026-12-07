"""Regenerate centred, vertex-coloured Samurai cooperative shield/core in Blender 4.3."""
from math import cos, sin, tau
from pathlib import Path
import bpy
from mathutils import Vector

PROJECT = Path(__file__).resolve().parents[2]
OUTPUT = PROJECT / "Assets/Port/SamuraiArt"
OUTPUT.mkdir(parents=True,exist_ok=True)


def export(name, vertices, faces, colors):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([(x,-z,y) for x,y,z in vertices],[],faces)
    mesh.update()
    attr=mesh.color_attributes.new(name="Color",type="FLOAT_COLOR",domain="CORNER")
    for polygon,color in zip(mesh.polygons,colors):
        for index in polygon.loop_indices:
            attr.data[index].color=(*color,1)
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    # FBX keeps vertex colour data and a single visible mesh per runtime marker.
    bpy.ops.export_scene.fbx(filepath=str(OUTPUT/(name+".fbx")),use_selection=True,
                             object_types={"MESH"},axis_forward="-Z",axis_up="Y",
                             bake_space_transform=True,use_mesh_modifiers=True,
                             add_leaf_bones=False,path_mode="AUTO")
    bpy.data.objects.remove(obj,do_unlink=True)


def shield():
    vertices,faces,colors=[],[],[]
    for axis in range(3):
        for i in range(20):
            start=len(vertices)
            for a in (tau*i/20,tau*(i+1)/20):
                for radius,depth in ((.60,-.025),(.68,-.025),(.60,.025),(.68,.025)):
                    p=(radius*cos(a),radius*sin(a),depth)
                    vertices.append(p if axis==0 else ((p[2],p[0],p[1]) if axis==1 else (p[1],p[2],p[0])))
            for face in ((0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)):
                faces.append(tuple(start+j for j in face))
                colors.append((1,.71,.19) if i%5 else (1,.94,.62))
    export("CoopShield",vertices,faces,colors)


def core():
    vertices,faces,colors=[],[],[]
    points=[(0,.29,0),(0,-.29,0)]
    for i in range(8):
        points.append((.27*cos(tau*i/8),0,.27*sin(tau*i/8)))
    vertices.extend(points)
    for i in range(8):
        j=2+i
        k=2+(i+1)%8
        faces.extend(((0,k,j),(1,j,k)))
        colors.extend(((.12,.85,.90),(.08,.54,.65)))
    # Horizontal blade cue made from two perpendicular white bands.
    for axis in range(2):
        start=len(vertices)
        for x,y,z in ((-.28,-.025,-.04),(.28,-.025,-.04),(.28,.025,-.04),(-.28,.025,-.04),
                      (-.28,-.025,.04),(.28,-.025,.04),(.28,.025,.04),(-.28,.025,.04)):
            vertices.append((x,y,z) if axis==0 else (z,y,x))
        for face in ((3,2,1,0),(4,5,6,7),(0,1,5,4),(3,7,6,2)):
            faces.append(tuple(start+j for j in face))
            colors.append((.95,1,1))
    export("CoopCore",vertices,faces,colors)


if __name__=="__main__":
    shield()
    core()
