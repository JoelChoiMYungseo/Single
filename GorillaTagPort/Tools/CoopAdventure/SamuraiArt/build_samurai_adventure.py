"""Blender 4.3 CLI source for the toy-factory guardian, shield and exit."""
import importlib.util
import json
from math import cos, sin, tau
from pathlib import Path

SOURCE = Path(__file__).resolve().parent
PROJECT = SOURCE.parents[2]
OUTPUT = PROJECT / "Assets/Port/CoopAdventure/Art/SamuraiArt"
spec = importlib.util.spec_from_file_location("samurai_mesh", PROJECT / "Tools/build_samurai_roof.py")
shared = importlib.util.module_from_spec(spec)
spec.loader.exec_module(shared)
shared.OUTPUT = OUTPUT
Model = shared.Model

PALETTE = {
    "Teal": "24545A", "TealLight": "3F8588", "Dark": "192C36",
    "Cream": "E9D5AA", "Orange": "E67C36", "Gold": "F4C65B",
    "Cyan": "5CD7DA", "Pink": "EF8DB8", "Green": "7ED497",
    "White": "FFF1C9", "Red": "C75850",
}
MODELS = []


def disc(m, mat, x, y, z, radius, depth=.10, count=16):
    points = [(x+cos(tau*i/count)*radius, y+sin(tau*i/count)*radius, z+d)
              for d in (-depth/2,depth/2) for i in range(count)]
    m.mesh(mat, points, [tuple(reversed(range(count))), tuple(range(count,count*2))] +
           [(i,(i+1)%count,(i+1)%count+count,i+count) for i in range(count)])


def ring(m, mat, x, y, z, radius, width, start=0, end=tau, count=24, flat=False):
    points = [(x+cos(start+(end-start)*i/count)*r, y+sin(start+(end-start)*i/count)*r, z+d)
              for d in (-.055,.055) for i in range(count+1) for r in (radius-width,radius)]
    stride = (count+1)*2
    faces = []
    for i in range(count):
        a=i*2
        faces.extend([(a,a+2,a+3,a+1),(stride+a+1,stride+a+3,stride+a+2,stride+a),
                      (a,stride+a,stride+a+2,a+2),(a+1,a+3,stride+a+3,stride+a+1)])
    faces.extend([(0,1,stride+1,stride),(stride-2,stride*2-2,stride*2-1,stride-1)])
    if flat:
        points=[(a,y+(c-z),z+(b-y)) for a,b,c in points]
    m.mesh(mat,points,faces)


def arrow(m,mat,x,y,z,scale=1):
    p=[(-.58,-.14),(.08,-.14),(.08,-.33),(.59,0),(.08,.33),(.08,.14),(-.58,.14)]
    m.mesh(mat, [(x+a*scale,y+b*scale,z) for a,b in p], [tuple(range(7)),tuple(reversed(range(7)))])


def emit(name,m):
    # Adapt the reusable source geometry to campaign v1 target centres.
    if name.startswith("Shield"):
        for vertices, _ in m.parts.values():
            for i,(x,minus_z,y) in enumerate(vertices):
                vertices[i]=(x*.85, -(15+(-minus_z-11.25)), 1.25+(y-1.60)*.85)
    elif name.startswith("Weak"):
        for vertices, _ in m.parts.values():
            for i,(x,minus_z,y) in enumerate(vertices):
                vertices[i]=(x,minus_z-2,y-.28)
    elif name.startswith("Roles"):
        for vertices, _ in m.parts.values():
            for i,(x,minus_z,y) in enumerate(vertices):
                vertices[i]=(x*.90,minus_z-3.75,y)
    elif name == "GuardianBody":
        for vertices, _ in m.parts.values():
            for i,(x,minus_z,y) in enumerate(vertices):
                vertices[i]=(x,minus_z-4,y)
    elif name.startswith("Exit"):
        for vertices, _ in m.parts.values():
            for i,(x,minus_z,y) in enumerate(vertices):
                vertices[i]=(x,minus_z-1,y)
    m.export(name)
    MODELS.append(name)


def guardian():
    m=Model()
    # Wind-up teddy robot with large mitten hands and round friendly eyes.
    for s in (-1,1):
        m.post("Dark",s*1.11,14.0,.18,.95,1.20,1.0,1.65,1.25)
        m.box("TealLight",s*1.11,.34,13.75,1.25,.45,1.65)
        m.box("Cream",s*1.1,1.29,14.17,.72,1.05,.83)
        m.box("Teal",s*2.33,2.65,14.05,.94,1.97,1.05)
        m.box("Orange",s*2.33,3.62,13.95,1.27,.52,1.23)
        disc(m,"Cream",s*2.33,1.81,13.33,.63,.57)
        disc(m,"Orange",s*1.13,4.81,14.3,.55,.58)
        disc(m,"Cream",s*1.13,4.81,13.98,.31,.06)
    m.post("Teal",0,14.28,1.68,3.81,3.40,3.17,1.66,1.60)
    m.box("Cream",0,3.16,13.39,2.43,.76,.14)
    for i in (-1,0,1):
        m.box("Orange",i*.48,3.16,13.30,.19,.40,.08)
    m.post("Orange",0,14.17,3.95,5.03,2.50,2.29,1.24,1.21)
    m.box("Cream",0,4.46,13.49,2.18,.87,.14)
    for s in (-1,1):
        disc(m,"Dark",s*.53,4.56,13.39,.25,.09)
        disc(m,"White",s*.55-.045,4.61,13.33,.08,.025)
    m.box("Dark",0,4.21,13.37,.55,.09,.04)
    m.box("Gold",0,5.25,14.2,.22,.49,.24)
    m.box("Gold",0,5.40,14.2,1.33,.22,.24)
    for s in (-1,1):
        disc(m,"Gold",s*.62,5.40,14.20,.30,.29)
    # Clear mechanical cradle for the stateful core.
    ring(m,"Dark",0,1.48,11.92,.89,.18)
    m.box("Teal",0,.38,12.25,2.16,.43,1.34)
    m.box("Teal",0,1.49,12.70,2.04,1.75,.76)
    m.box("Teal",0,.23,10.8,1.4,.35,3.6)
    emit("GuardianBody",m)


def shield():
    m=Model()
    # Opaque armour petals cover the core. Gaps create a mechanical iris silhouette.
    for i in range(8):
        a=tau*i/8
        ring(m,"TealLight" if i%2 else "Teal",0,1.60,11.43,1.73,.51,a+.025,a+tau/8-.025,3)
    disc(m,"Orange",0,1.60,11.36,1.19,.13)
    ring(m,"Gold",0,1.60,11.24,1.10,.11)
    disc(m,"Dark",0,1.60,11.22,.81,.09)
    # Three friend-shaped lobes plus cheeks denote a throw target without text.
    disc(m,"Pink",0,1.60,11.15,.46,.08)
    for s in (-1,1):
        disc(m,"Pink",s*.39,1.91,11.15,.21,.08)
        disc(m,"White",s*.17,1.68,11.09,.065,.025)
    emit("ShieldIntact",m)
    m=Model()
    for s in (-1,1):
        ring(m,"Orange",s*1.3,.42,11.88,.73,.26,.12,tau*.41,5)
        m.box("TealLight",s*1.46,.13,11.82,.75,.20,.68)
    emit("ShieldBroken",m)
    m=Model()
    disc(m,"Dark",0,1.48,11.82,.66,.16)
    for s in (-1,1):
        m.box("Teal",s*.20,1.48,11.69,.24,1.14,.16)
    emit("WeakLocked",m)
    m=Model()
    disc(m,"Gold",0,1.48,11.78,.73,.15)
    ring(m,"White",0,1.48,11.65,.68,.10)
    m.box("Orange",0,1.48,11.58,.83,.24,.10)
    m.box("White",0,1.48,11.50,1.04,.075,.04)
    for s in (-1,1):
        arrow(m,"White",s*1.13,1.48,11.69,.38)
    emit("WeakExposed",m)
    m=Model()
    for s in (-1,1):
        disc(m,"Green",s*.41,1.48,11.80,.32,.12)
        m.box("White",s*.41,1.48,11.70,.42,.055,.04)
    emit("WeakCut",m)


def role_panels():
    for cycle in (1,2):
        m=Model()
        for side in (-1,1):
            throw = (side == -1) == (cycle == 1)
            x=side*3.8
            mat = "Cyan" if side == -1 else "Gold"
            m.box("Dark",x,1.48,8.25,1.54,1.35,.20)
            ring(m,mat,x,1.50,8.11,.56,.07)
            if throw:
                disc(m,"Pink",x-.14,1.50,8.03,.19,.08)
                arrow(m,"White",x+.20,1.50,7.97,.40)
            else:
                m.box("White",x,1.54,8.02,.095,.68,.07)
                m.box(mat,x,1.32,7.97,.43,.09,.10)
                m.box("Orange",x,1.13,8.02,.10,.27,.08)
            m.box("Teal",x,.68,8.30,.20,1.34,.24)
            m.box("Dark",x,.07,8.30,1.2,.14,.90)
        # Two opposing arrows communicate the second-round exchange.
        if cycle == 2:
            arrow(m,"Cyan",-.45,3.12,11.6,.62)
            arrow(m,"Gold",.45,3.44,11.6,-.62)
        emit("RolesRound"+str(cycle),m)


def exit_gate():
    m=Model()
    for s in (-1,1):
        m.box("Teal",s*2.82,2.23,12,.87,4.46,1.14)
        m.box("Orange",s*2.82,.38,12,1.1,.76,1.4)
        m.box("Cream",s*2.82,2.3,11.40,.50,2.38,.13)
        for y in (1.50,2.3,3.1):
            disc(m,"Gold",s*2.82,y,11.30,.095,.04)
    m.box("Teal",0,4.38,12,6.5,.68,1.35)
    m.box("Cream",0,4.41,11.26,4.55,.60,.12)
    m.box("Orange",0,4.87,12,3.55,.31,1.12)
    for x in (-1.03,0,1.03):
        arrow(m,"Green",x,4.43,11.15,.55)
    m.box("Teal",0,.08,12,4.78,.16,1.9)
    emit("ExitFrame",m)
    for state in ("Closed","Open"):
        m=Model()
        for s in (-1,1):
            x=s*(1.16 if state == "Closed" else 3.9)
            m.box("Cream",x,2.12,12,2.24,3.93,.48)
            m.box("TealLight",x,2.12,11.72,1.83,3.43,.12)
            for y in (1.05,2.12,3.18):
                m.box("Dark",x,y,11.63,1.84,.07,.07)
            m.box("Orange",x-s*.84,2.12,11.60,.17,.90,.14)
        emit("Exit"+state,m)
    m=Model()
    for s in (-1,1):
        ring(m,"Green",s*.95,.075,14.1,.67,.10,flat=True)
    # Floor rings are authored as flat mesh in the XZ plane.
    # The world-facing arrival arrows remain on the rear wall.
    for x in (-1.05,1.05):
        arrow(m,"Green",x,1.1,16.7,.65)
    emit("ExitSuccess",m)


def sword():
    m=Model()
    m.box("Dark",0,0,-.12,.072,.07,.25)
    for z in (-.2,-.14,-.08):
        m.box("Gold",0,0,z,.085,.085,.025)
    m.box("Orange",0,0,.025,.32,.07,.12)
    # Broad blunt toy blade, with a distinct straight cutting edge.
    m.mesh("Cream",[(-.09,-.025,.08),(.09,-.025,.08),(.07,-.025,.88),(0,-.025,1.04),
                    (-.09,.025,.08),(.09,.025,.08),(.07,.025,.88),(0,.025,1.04)],
           [(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)])
    m.box("White",.062,0,.47,.027,.057,.74)
    emit("ToySword",m)


if __name__ == "__main__":
    OUTPUT.mkdir(parents=True, exist_ok=True)
    guardian()
    shield()
    role_panels()
    exit_gate()
    sword()
    (OUTPUT/"SamuraiArtLayout.json").write_text(json.dumps({
        "palette":[{"name":name,"rgb":rgb} for name,rgb in PALETTE.items()],
        "models":MODELS,
        "bossMapOrigin":[0,0,48],"exitMapOrigin":[0,0,70],
        "shield":{"center":[0,1.25,15],"radius":1.45,"normal":[0,0,-1]},
        "weakpoint":{"center":[0,1.2,13.5],"halfExtents":[.53,.24,.2]},
        "exitTarget":{"center":[0,1.2,12],"radius":1.2,"normal":[0,0,-1]},
        "gateOpening":{"center":[0,1.7,13],"size":[4.48,3.93,.48]},
        "swordSegment":{"base":[0,0,.08],"tip":[0,0,1.04]}
    },indent=2)+"\n",encoding="utf-8")
