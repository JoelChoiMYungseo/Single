import argparse
import os
import hashlib
import json
import sys
import zipfile
from pathlib import Path
parser = argparse.ArgumentParser()
parser.add_argument("--verify-root", type=Path,
                    default=Path(os.environ["LOCALAPPDATA"])/"Temp/CartDownhill-ArtVerify")
args = parser.parse_args()
root = args.verify_root
sys.path.insert(0,str(root/"BundleInspect"))
import UnityPy
package = sorted((root/"Exports").glob("CartOutput-*/*.zip"))[-1]
source = Path(__file__).resolve().parents[2]
with zipfile.ZipFile(package) as archive:
    assert archive.testzip() is None
    info = json.loads(archive.read("package.json"))
    assert info["initialScenes"] == ["CartPort"]
    assert info["maxPlayers"] == 1 and info["defaultGameMode"] == 7
    assert info["availableGameModes"] == [7] and not info["luauDevMode"]
    def source_text(name):
        return (source/"Assets/Port"/name).read_bytes().decode("utf-8-sig")
    expected = source_text("HandHit.txt")+"\n"+source_text("TrialCommon.txt")+"\n"+source_text("CartRun.txt")+"\nreportBoot(Trial.name)\n"
    assert info["customGamemodeScript"] == expected
    report = {"package":str(package), "sha256":hashlib.sha256(package.read_bytes()).hexdigest(),
              "crc":"pass", "scriptMatchesSource":True, "initialScenes":info["initialScenes"],
              "bundles":{}}
    for name in (info["pcFileName"],info["androidFileName"]):
        payload = archive.read(name)
        assert payload.startswith(b"UnityFS\0")
        env = UnityPy.load(payload)
        names = set()
        shaders = set()
        for obj in env.objects:
            if obj.type.name == "GameObject":
                names.add(obj.read().m_Name)
            elif obj.type.name == "Shader":
                shaders.add(obj.read().m_ParsedForm.m_Name)
        expected_names = {"CartDownhillScenery","Cliffs","DistantRidges","MaintenanceBay","EntrySigns",
                          "RoadMarkings","RaceGate01","RaceGate02","RaceGate03","Cascade","PortOrigin",
                          "EntryArrows","DownhillTrack","FinishPad"}
        assert expected_names.issubset(names), expected_names - names
        assert "GorillaTag/UberShader" in shaders, shaders
        assert not any(other in names for other in ("SamuraiPortContent","MagneticPortContent","TowerPortContent"))
        report["bundles"][name] = {"bytes":len(payload),"parsedObjects":len(env.objects),
                                  "gameObjects":len(names), "artSectionsPresent":True,
                                  "sdkUberShaderPresent":True}
    output = source/"Exports/Cart-Downhill-art-local"
    (output/"package-validation.json").write_text(json.dumps(report,indent=2)+"\n",encoding="utf-8")
    (output/"CartPort.zip").write_bytes(package.read_bytes())
    print(json.dumps(report,indent=2))

