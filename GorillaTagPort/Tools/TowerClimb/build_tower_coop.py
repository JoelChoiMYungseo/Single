"""Build visibility-safe Tower cooperation art with Blender 4.3."""

import importlib.util
from pathlib import Path
from random import Random

import bpy


HERE = Path(__file__).resolve().parent
OUTPUT = HERE.parents[1] / "Assets/Port/TowerCoopArt"
spec = importlib.util.spec_from_file_location("tower_shapes", HERE / "build_tower_climb.py")
shapes = importlib.util.module_from_spec(spec)
spec.loader.exec_module(shapes)


def tower(stage, rng):
    """Static masonry excludes every conditional gameplay step."""
    geo = shapes.Geometry()
    x = stage * 12
    count = 20 + stage * 4
    geo.block(x, -.25, 6, 7, .5, 5 if stage == 0 else 8, "Ruin", "Paving")
    if stage == 0:
        geo.block(0, -.25, 1.75, 2.8, .5, 3.5, "Clay", "Sandstone")
    for z in (2.45, 3.03, 3.64):
        shapes.chevron(geo, x, z)
    for side in (-1, 1):
        for z in (4.2, 5.05, 5.9, 6.75, 7.6):
            geo.cap("Sandstone", shapes.rect(x + side * 3.12, .002, z, .27, .77, .035))
    top = .65 * count + .3
    shapes.shaft(geo, x, top, rng)
    shapes.summit(geo, x, top)
    return geo


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.name = "Tower Cooperative Ruins"
    bpy.context.preferences.filepaths.save_version = 0
    OUTPUT.mkdir(parents=True, exist_ok=True)
    materials = {}
    for name, rgb in shapes.PALETTE.items():
        mat = bpy.data.materials.new(name)
        mat.diffuse_color = tuple(int(rgb[i:i + 2], 16) / 255 for i in (0, 2, 4)) + (1,)
        materials[name] = mat
    rng = Random(8327)
    models = {f"CoopTower{stage + 1:02d}": tower(stage, rng) for stage in range(3)}
    grip = shapes.Geometry()
    grip.block(0, 0, 0, 1, 1, 1, "Clay", "Ledge", "Edge")
    models["CoopGrip"] = grip
    for name, geo in models.items():
        bpy.ops.object.select_all(action="DESELECT")
        collection = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(collection)
        objects = geo.export_objects(collection, materials)
        shapes.export_unity_obj(OUTPUT / (name + ".obj"), objects)
        print(name, sum(len(obj.data.polygons) for obj in objects), "source polygons")
    bpy.ops.wm.save_as_mainfile(filepath=str(HERE / "TowerCoop.blend"), compress=True)


if __name__ == "__main__":
    build()
