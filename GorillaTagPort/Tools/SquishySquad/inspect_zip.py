"""Inspect both SDK scene bundles with UnityPy installed in the verification copy."""
import hashlib
import json
import sys
from pathlib import Path
from zipfile import ZipFile

import UnityPy


def inspect(path):
    result = {"sha256": hashlib.sha256(path.read_bytes()).hexdigest(), "bundles": {}}
    with ZipFile(path) as archive:
        assert archive.testzip() is None, "ZIP CRC failure"
        result["entries"] = archive.namelist()
        for name in archive.namelist():
            if not name.lower().endswith(("_android", "_win64")):
                continue
            environment = UnityPy.load(archive.read(name))
            objects = []
            meshes = {}
            for obj in environment.objects:
                if obj.type.name == "GameObject":
                    objects.append(obj.read().m_Name)
                elif obj.type.name == "Mesh":
                    data = obj.read()
                    meshes[data.m_Name] = sum(s.indexCount // 3 for s in data.m_SubMeshes)
            required = {"SquishySquadArt", "Candy_Entry", "Candy_Landing",
                        "Candy_LeftCandy", "Candy_RightCandy", "Candy_RearCandy",
                        "Ally", "Enemy_1", "PortOrigin"}
            assert required.issubset(objects), (name, required.difference(objects))
            assert {"Ally", "Enemy", "ArenaPost"}.issubset(meshes), (name, meshes)
            assert meshes["Ally"] == 2672 and meshes["Enemy"] == 1032, (name, meshes)
            background = sum(count for mesh, count in meshes.items()
                             if mesh.startswith("Combined Mesh") or mesh in
                             {"Entry", "Landing", "LeftCandy", "RearCandy", "RightCandy"})
            assert background == 25304, (name, meshes)
            result["bundles"][name] = {"objects": sorted(set(objects)), "meshes": meshes}
    assert len(result["bundles"]) == 2, "Expected Android and Windows scene bundles"
    print(json.dumps(result, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    inspect(Path(sys.argv[1]))
