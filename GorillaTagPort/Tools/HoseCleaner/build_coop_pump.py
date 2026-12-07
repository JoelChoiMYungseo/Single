"""Regenerate the two-person Hose Cleaner pump. Origin is the hand-contact centre."""
import importlib.util
import math
from pathlib import Path

import bpy

SOURCE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("wash_bay", SOURCE / "build_wash_bay.py")
wash = importlib.util.module_from_spec(spec)
spec.loader.exec_module(wash)


def make_pump():
    parts = wash.Parts()
    parts.box("Frame", (0,-.99,.08), (1.0,.15,.72))
    parts.box("Pipe", (0,-.64,.08), (.78,.60,.57))
    parts.box("Shadow", (0,-.64,-.215), (.61,.36,.035))
    for side in (-1,1):
        parts.box("Amber", (side*.24,-.65,-.242), (.10,.28,.022))
        parts.tube("Grate", [(side*.32,-.90,.08),(side*.32,-.30,.08)], .065)
    parts.tube("Amber", [(0,-.40,.08),(0,-.08,.08)], .13)
    parts.tube("Grate", [(0,-.09,.08),(0,0,.08)], .075)
    parts.tube("Amber", [(-.28,0,.08),(.28,0,.08)], .09)
    parts.tube("White", [(-.19,0,.08),(.19,0,.08)], .094)
    # Raised five-finger handprint identifies the sustained hand-contact surface.
    parts.box("Frame", (0,.16,.08), (.43,.46,.08))
    parts.box("White", (0,.09,.025), (.20,.19,.035))
    for x,height in ((-.09,.13),(-.03,.18),(.03,.19),(.09,.15)):
        parts.box("White", (x,.19+height*.5,.025), (.043,height,.035))
    parts.box("White", (-.14,.11,.025), (.12,.055,.035), -.45)
    parts.tube("Frame", [(0,-.48,-.23),(0,-.48,-.30)], .19, sides=12)
    parts.tube("White", [(0,-.48,-.305),(0,-.48,-.32)], .155, sides=12)
    parts.tube("Amber", [(0,-.48,-.334),(.07,-.40,-.334)], .020, sides=6)
    parts.tube("Pipe", [(.34,-.70,.08),(.58,-.70,.08),(.67,-.80,.08),(.67,-.95,.08)], .075)
    return parts


def make_ready_pad():
    parts = wash.Parts()
    for side in (-1,1):
        parts.box("White", (side*1.15,.015,0), (.10,.025,3.0))
        parts.box("White", (0,.015,side*1.45), (2.2,.025,.10))
    for wing in (-1,1):
        parts.box("Jade", (wing*.26,.022,.05), (.65,.025,.14), wing*.46)
    return parts


if __name__ == "__main__":
    wash.OUTPUT.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
    make_pump().export("HoseSupplyPump")
    make_ready_pad().export("HoseReadyPad")
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "HoseSupplyPump.blend"))
