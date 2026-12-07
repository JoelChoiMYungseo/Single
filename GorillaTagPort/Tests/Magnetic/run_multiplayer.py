"""Run the shipped adapter and shared transport in independent Luau environments."""
from pathlib import Path
import hashlib
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[2]
WORKSPACE = ROOT.parent
sys.path.insert(0, str(ROOT / "Tests"))
from check_exports import compose

source = compose("Magnetic")
source += "\nreturn {state=function() return race end, net=net, publish=snapshot, intent=intent, rules=MagneticRules}\n"
harness = (Path(__file__).with_name("multiplayer.luau")).read_text(encoding="utf-8")
output = WORKSPACE / ".codex/luau-runtime-check/MagneticMultiplayerTest.luau"
output.write_text("local SOURCE = [====[\n" + source + "\n]====]\n" + harness, encoding="utf-8")
result = subprocess.run([str(WORKSPACE / ".codex/luau-runtime-check/luau.exe"), str(output)],
                        capture_output=True, text=True)
log = ROOT / "Reports/Magnetic/logs/Luau-multiplayer.log"
log.parent.mkdir(parents=True, exist_ok=True)
hashes = "\n".join(f"{name} sha256 {hashlib.sha256((ROOT / 'Assets/Port' / name).read_bytes()).hexdigest()}"
                   for name in ("MultiplayerSources.json", "HandHit.txt", "MultiplayerCommon.txt", "MagneticRun.txt"))
log.write_text(hashes + "\n" + result.stdout + result.stderr, encoding="utf-8")
print(result.stdout, end="")
print(result.stderr, end="")
result.check_returncode()
