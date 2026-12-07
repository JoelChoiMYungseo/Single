"""Blender 4.3 batch source for the cooperative wash/rescue bay."""
import importlib.util
import math
import random
from pathlib import Path

import bpy

PROJECT = Path(__file__).resolve().parents[3]
SOURCE = Path(__file__).resolve().parent
OUTPUT = PROJECT / "Assets/Port/CoopAdventure/Art/HoseArt"
spec = importlib.util.spec_from_file_location("hose_original", PROJECT / "Tools/HoseCleaner/build_wash_bay.py")
original = importlib.util.module_from_spec(spec)
spec.loader.exec_module(original)
original.OUTPUT = OUTPUT
original.PALETTE.update({
    "Cream": (.91, .85, .69), "Orange": (1, .43, .16),
    "Yellow": (1, .80, .22), "RoleTeal": (.27, .93, .90),
    "Dirt": (.40, .24, .11), "MudLight": (.53, .34, .16),
})
Parts = original.Parts


def wheel(parts, center, radius, palette="Orange"):
    x, y, z = center
    points = [(x+radius*math.cos(i*math.tau/12), y+radius*math.sin(i*math.tau/12), z)
              for i in range(12)]
    for index, point in enumerate(points):
        parts.tube(palette, [point, points[(index+1) % 12]], .075, sides=6)
    for index in (0, 4, 8):
        parts.tube(palette, [center, points[index]], .065, sides=6)
    parts.tube("Cream", [(x,y,z-.04), (x,y,z+.11)], .16, sides=12)


def make_shell():
    p = Parts()
    p.box("Deck", (0,-.18,10), (12,.36,20))
    for side in (-1, 1):
        p.box("Frame", (side*5.85,.14,10), (.30,.28,20))
        for z in (2,7,12,17):
            p.box("Frame", (side*5.75,2.1,z), (.36,4.2,.40))
            p.box("Wall", (side*5.94,1.25,z+.35), (.12,2.5,3.95))
            p.box("Cream", (side*5.85,2.95,z+.30), (.08,.85,3.8))
            p.tube("Pipe", [(side*5.36,2.62,z-2), (side*5.36,2.62,z+2.95)], .15)
            p.tube("Frame", [(side*5.36,2.62,z), (side*5.36,2.62,z+.15)], .22)
        # Low rear service duct keeps the center and partner sightline open.
        p.tube("Pipe", [(side*5.36,2.62,13), (side*5.36,1.05,13),
                        (side*5.15,.76,13), (side*4.75,.76,13)], .15)
        wheel(p, (side*5.36,1.65,12.73), .32, "Amber")
        p.box("Shadow", (side*5.35,.009,10), (.35,.018,19.9))
        for z in range(50):
            p.box("Grate", (side*5.35,.023,.20+z*.39), (.34,.024,.13))
    for z in (3,10,17):
        p.box("Frame", (0,4.13,z), (11.8,.24,.36))
        for side in (-1,1):
            p.box("Frame", (side*3.3,3.89,z), (2.4,.18,.58))
            p.box("Lamp", (side*3.3,3.78,z), (2.2,.035,.40))
    for z in (1.2,2.05,2.9):
        for side in (-1,1):
            p.box("Jade", (side*.27,.026,z), (.68,.023,.16), side*.46)
    # Open center lane links the adjacent campaign zones without a door.
    for side in (-1,1):
        for z in (4.3,15.4):
            p.box("Cream", (side*1.95,.014,z), (.07,.024,4.3))
        # Independent lock pedestals leave a central 1.3m partner sight corridor.
        p.box("Frame", (side*1.4,.13,9.12), (1.52,.26,1.12))
        p.box("Cream", (side*1.4,.65,9.28), (.20,1.1,.22))
        p.box("Pipe", (side*1.4,1.26,9.16), (1.43,1.54,.16))
        p.box("Frame", (side*1.4,2.18,9.18), (1.50,.23,.16))
        for wing in (-1,1):
            p.box("Yellow", (side*1.4+wing*.22,.029,8.03), (.53,.024,.15), -wing*.46)
    return p


def make_case():
    p = Parts()
    p.box("Frame", (0,.14,0), (4.2,.28,2.4))
    p.box("Cream", (0,.35,0), (3.93,.18,2.14))
    p.box("Shadow", (0,.47,.10), (3.53,.055,1.70))
    for side in (-1,1):
        p.box("Pipe", (side*1.85,1.65,0), (.27,2.6,2.1))
        p.box("Cream", (side*1.85,1.65,-.94), (.38,2.6,.18))
        for y in (.55,2.72):
            p.box("Orange", (side*1.85,y,-1.065), (.41,.14,.08))
    p.box("Panel", (0,1.65,1.0), (3.45,2.3,.20))
    p.box("Frame", (0,2.97,0), (4.15,.25,2.34))
    p.box("Cream", (0,2.78,-1.03), (3.46,.32,.16))
    p.box("Shadow", (0,2.80,-1.125), (2.50,.25,.055))
    # Concentric circular bracket follows the independent-map plate's silhouette.
    for side in (-1,1):
        p.tube("Frame", [(side*2.08,.34,0), (side*2.08,1.37,0),
                         (side*2.08,1.55,-.24)], .14)
    return p


def make_door():
    p = Parts()
    p.box("Orange", (0,-.96,0), (3.35,.22,.20))
    p.box("Cream", (0,1.01,0), (3.35,.15,.20))
    for x in (-1.58,-.84,0,.84,1.58):
        p.box("Cream", (x,.02,0), (.12,1.96,.12))
    p.box("Frame", (0,-.72,.02), (3.30,.09,.16))
    return p


def make_clean_mount():
    p = Parts(depth_scale=.4)
    p.lathe_z("Cream", [(.001,.26),(.72,.26),(.88,.11),(.94,-.30),(.87,-.40),(.001,-.40)])
    p.lathe_z("Pipe", [(.94,-.30),(.94,-.42),(.88,-.47),(.81,-.43)])
    return p


def make_cover():
    p = Parts()
    p.lathe_z("Dirt", [(.001,-.22),(.65,-.22),(.84,-.26),(.90,-.31),
                       (.88,-.48),(.71,-.51),(.001,-.51)], sides=24)
    rng = random.Random(208)
    for i in range(24):
        angle = rng.uniform(0,math.tau)
        radius = rng.uniform(.08,.68)
        x,y = radius*math.cos(angle),radius*math.sin(angle)
        p.box("MudLight", (x,y,-.517), (rng.uniform(.05,.12),rng.uniform(.05,.12),.016), angle)
    return p


def make_handle():
    p = Parts()
    wheel(p, (0,0,-.12), .24, "Yellow")
    p.tube("Orange", [(0,0,-.17),(0,0,.11)], .20)
    for side in (-1,1):
        p.box("Orange", (side*.38,-.24,.02), (.12,.14,.12))
    return p


def make_role(palette):
    p = Parts()
    p.box("Frame", (0,.016,0), (2.45,.032,2.30))
    for side in (-1,1):
        p.box(palette, (side*1.14,.039,0), (.13,.028,2.30))
        p.box(palette, (0,.039,side*1.08), (2.20,.028,.13))
    for side in (-1,1):
        p.box(palette, (side*.22,.052,-.12), (.53,.025,.15), side*.46)
    return p


if __name__ == "__main__":
    OUTPUT.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
    models = {
        "HoseRescueShell":make_shell(), "RescueCase":make_case(), "RescueDoor":make_door(),
        "WashLock":make_clean_mount(), "DirtCover":make_cover(), "RevealHandle":make_handle(),
        "CleanerPad":make_role("RoleTeal"), "RescuerPad":make_role("Yellow"),
    }
    for name, model in models.items():
        model.export(name)
    for name, offset in {"RescueCase":(0,-12.3,0),"RescueDoor":(0,-11.2,1.35),
                         "WashLock":(1.4,-9,1.35), "DirtCover":(1.4,-9,1.35),
                         "RevealHandle":(1.4,-8.68,1.25),
                         "CleanerPad":(2.2,-7,0),"RescuerPad":(-2.2,-8,0)}.items():
        for obj in bpy.data.collections[name].objects:
            obj.location=offset
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/"HoseRescue.blend"))
