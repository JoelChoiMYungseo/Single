"""Check error containment and log frequency without a running Quest."""
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT.parent / ".codex/test-deps"))
from lupa import LuaRuntime

lua = LuaRuntime(unpack_returned_tuples=True)
lua.execute("""
clock=0; os.clock=function() return clock end
logs={}; function print(message) table.insert(logs,message) end
label={}; function label:setText(text) self.text=text end
GameObject={findGameObject=function() return label end}
calls=0; LocalPlayer={bodyPosition={x=0,y=1,z=4},leftHandPosition={},rightHandPosition={}}
""")
lua.execute((ROOT / "Assets/Port/HandHit.txt").read_text(encoding="utf-8") + """
function tick() calls=calls+1; playerReady("Test") end
installDiagnostics("Test", function() return "state=running" end)
""")
lua.execute("for i=1,100 do clock=clock+.01; tick() end")
g = lua.globals()
assert g.calls == 100
assert sum("HEARTBEAT" in v for v in g.logs.values()) == 1
lua.execute("LocalPlayer.leftHandPosition=nil; tick(); LocalPlayer.leftHandPosition={}; tick()")
assert sum("TRACKING_LOST" in v for v in g.logs.values()) == 1
assert sum("TRACKING_READY" in v for v in g.logs.values()) == 2
lua.execute("clock=16; tick()")
assert sum("HEARTBEAT" in v for v in g.logs.values()) == 2
assert sum("FRAME_GAP" in v for v in g.logs.values()) == 1

lua.execute((ROOT / "Assets/Port/HandHit.txt").read_text(encoding="utf-8") + """
function tick() calls=calls+1; error("injected SDK failure") end
installDiagnostics("Test", function() return "state=running" end)
""")
before = g.calls
lua.execute("tick(); tick(); tick()")
assert g.calls == before + 1
assert sum("RUNTIME_ERROR" in v for v in g.logs.values()) == 1
assert any("injected SDK failure" in v for v in g.logs.values())
assert "REJOIN ROOM" in g.label.text
print("PASS: diagnostics heartbeat, tracking recovery, frame gap, one fault and stopped partial run")
