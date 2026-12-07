"""Read back the Survivor SDK ZIP with UnityPy installed in the validation copy."""
from collections import Counter
from hashlib import sha256
import json
from pathlib import Path
import sys
from zipfile import ZipFile

import UnityPy


package = Path(sys.argv[1])
results = {"sha256": sha256(package.read_bytes()).hexdigest(), "bundles": []}
with ZipFile(package) as archive:
    assert archive.testzip() is None, "ZIP CRC failure"
    results["entries"] = archive.namelist()
    for name in archive.namelist():
        data = archive.read(name)
        if not data.startswith(b"UnityFS"):
            continue
        environment = UnityPy.load(data)
        types = Counter(obj.type.name for obj in environment.objects)
        names = {}
        for obj in environment.objects:
            if obj.type.name in ("GameObject", "Mesh", "TextAsset"):
                parsed = obj.read()
                names.setdefault(obj.type.name, []).append(parsed.m_Name)
        if "survivorport_" in name.lower():
            required = {"SurvivorArenaArt", "Enemy_1", "Enemy_8", "PortOrigin", "EntryInstruction"}
            assert required.issubset(names.get("GameObject", [])), (name, "Missing Survivor objects")
            mesh_names = set(names.get("Mesh", []))
            assert {"EastGrove", "WestGrove", "NorthGrove", "Ground", "StartChevrons", "HornedEnemy"}.issubset(mesh_names)
        results["bundles"].append({"name": name, "types": dict(types), "names": names})
assert any("android" in b["name"].lower() for b in results["bundles"]), "Missing Android bundle"
assert any("win64" in b["name"].lower() for b in results["bundles"]), "Missing Windows bundle"
print(json.dumps(results, indent=2))
