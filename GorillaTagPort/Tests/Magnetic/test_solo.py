"""Standalone Magnetic 1.3.2 using real hand/body movement and geometric SDK rays."""
from pathlib import Path
import importlib.util
import os
import unittest

ROOT = Path(__file__).resolve().parents[2]
spec = importlib.util.spec_from_file_location("magnetic_sdk", ROOT / "Tests/test_squishy_multiplayer.py")
fixture = importlib.util.module_from_spec(spec)
spec.loader.exec_module(fixture)
SOURCE = Path(os.environ.get("MAGNETIC_SOLO_SOURCE", ROOT / "Assets/Port/MagneticSolo/MagneticSolo.txt"))

SDK = r'''
Vec3.rotate=function(v,q) return q.direction end
Quat={fromDirection=function(v) return {direction=v} end}
function setPlayerPosition(p) LocalPlayer.bodyPosition=p end
impulses=0
function setPlayerVelocity(v) LocalPlayer.velocity=v; impulses=impulses+1 end
LocalPlayer.velocity=Vec3.new(0,0,0)
LocalPlayer.leftHandRotation=Quat.fromDirection(Vec3.new(0,0,1))
LocalPlayer.rightHandRotation=Quat.fromDirection(Vec3.new(0,0,1))
for _,name in ipairs({'MagneticStatus','EntryInstruction','StartPad','Runway','GoalPad'}) do create(name,0,0,0) end
for i=0,2 do
 create('MetalGate_'..i,i%2==0 and -2.5 or 2.5,1.2,18+i*13)
 create('GravityZone_'..i,0,2,18+i*13)
end
function rayCast(point,direction)
 local best
 for i=0,2 do
  local object=objects['MetalGate_'..i]
  if object then
   local near,far=0,1000
   for _,axis in ipairs({'x','y','z'}) do
    local half=axis=='x' and .5 or axis=='y' and 1.2 or 2.5
    local v=direction[axis]
    local center=object.position[axis]
    if math.abs(v)<.0001 then
     if math.abs(point[axis]-center)>half then far=-1 end
    else
     local a,b=(center-half-point[axis])/v,(center+half-point[axis])/v
     near=math.max(near,math.min(a,b)); far=math.min(far,math.max(a,b))
    end
   end
   if near<=far and (not best or near<best.distance) then best={point=point+direction*near,distance=near,object=object} end
  end
 end
 return best
end
'''


class Solo:
    def __init__(self, missing=None):
        self.lua = fixture.LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute(fixture.MOCK)
        self.g = self.lua.globals()
        self.g.addPlayer(1)
        self.g.LocalPlayer = self.g.people[1]
        self.lua.execute(SDK)
        if missing:
            self.g.objects[missing] = None
        self.api = self.lua.execute(SOURCE.read_text(encoding="utf-8-sig") +
                                    "\nreturn {trial=Trial,faulted=function() return faulted end}")
        self.t = self.api.trial

    def logs(self, event=""):
        return [self.g.logs[i] for i in range(1, len(self.g.logs) + 1)
                if not event or f" Magnetic {event} " in self.g.logs[i]]

    def step(self, seconds=.02, interval=.02, allow_fault=False):
        for _ in range(round(seconds / interval)):
            self.g.clock += interval
            self.g.tick()
            status = self.g.objects.MagneticStatus
            if status and status.text:
                lines = status.text.split("\n")
                assert len(lines) <= 3 and all(len(line) <= 36 and line.isascii() for line in lines), lines
        if not allow_fault:
            assert not self.api.faulted(), self.logs()[-5:]

    def hand(self, side, point):
        self.g.LocalPlayer[side + "HandPosition"] = self.g.Vec3.new(*point)

    def start(self):
        self.g.LocalPlayer.bodyPosition = self.g.Vec3.new(0, 1.2, 4)
        self.step()
        assert self.t.state == "running"

    def aim(self, gate, side="right", distance=None):
        center = self.g.objects["MetalGate_" + str(gate)].position
        z = center.z if distance is None else center.z - distance
        self.g.LocalPlayer.bodyPosition = self.g.Vec3.new(0, 1.2, z)
        self.hand("left", (-.3, 1.2, z))
        self.hand("right", (.3, 1.2, z))
        point = self.g.LocalPlayer[side + "HandPosition"]
        direction = (center - point).getSafeNormal(center - point)
        self.g.LocalPlayer[side + "HandRotation"] = self.g.Quat.fromDirection(direction)
        self.step(.4)
        return direction

    def stroke(self, gate, side="right", push=False, distance=None):
        direction = self.aim(gate, side, distance)
        point = self.g.LocalPlayer[side + "HandPosition"]
        self.g.LocalPlayer[side + "HandPosition"] = point + direction * (.08 if push else -.08)
        self.step()
        return direction

    def swipe(self):
        p = self.g.objects.HandPanel.position
        self.hand("right", (p.x, p.y, p.z - .45))
        self.step()
        self.hand("right", (p.x, p.y, p.z + .35))
        self.step()


class MagneticSoloTests(unittest.TestCase):
    def test_three_levels_finish_next_and_replay(self):
        s = Solo(); s.start()
        self.assertFalse(s.g.objects.HandPanel.visible)
        for level in (1, 2, 3):
            self.assertEqual(s.t.level, level)
            # The shipped rule permits any distinct panels, without imposing gate order.
            for index in reversed(range(level)):
                s.stroke(index, side="left" if index % 2 == 0 else "right", push=index % 2 == 1)
            self.assertEqual(s.t.score, level)
            s.g.LocalPlayer.bodyPosition = s.g.Vec3.new(0, 1.2, 55)
            s.step()
            self.assertEqual(s.t.state, "clear")
            s.step()
            self.assertTrue(s.g.objects.HandPanel.visible)
            s.swipe()
            self.assertEqual(s.t.state, "running")
            self.assertFalse(s.g.objects.HandPanel.visible)
        self.assertEqual(s.t.level, 1)
        self.assertEqual(len(s.logs("CLEAR")), 3)
        self.assertEqual(len(s.logs("NEXT_LEVEL")), 2)
        self.assertEqual(len(s.logs("REPLAY")), 1)

    def test_pull_push_duplicate_and_speed_limit(self):
        s = Solo(); s.start()
        direction = s.stroke(0, "left")
        self.assertGreater(s.g.LocalPlayer.velocity.dot(s.g.LocalPlayer.velocity, direction), 0)
        score = s.t.score
        s.g.LocalPlayer.velocity = s.g.Vec3.new(0, 0, 0)
        direction = s.stroke(0, "right", push=True)
        self.assertLess(s.g.LocalPlayer.velocity.dot(s.g.LocalPlayer.velocity, direction), 0)
        self.assertEqual(s.t.score, score)
        self.assertTrue(s.logs("MAGNET_REPEAT"))
        s.g.LocalPlayer.velocity = direction * -100
        s.stroke(0, push=True)
        self.assertLessEqual(s.g.LocalPlayer.velocity.length(s.g.LocalPlayer.velocity), 10.0001)

    def test_missing_objects_recover_and_entry_wait(self):
        for name in ("PortOrigin", "MetalGate_2", "GravityZone_1", "HandPanelLabel", "MagneticStatus"):
            s = Solo(missing=name); s.step(1)
            self.assertEqual(s.t.state, "ready")
            self.assertTrue(s.logs("OBJECT_MISSING"))
            s.g.create(name, 0, 0, 0); s.step(.6)
            self.assertTrue(s.logs("OBJECTS_READY"))
        s = Solo(); s.g.LocalPlayer.isInVStump = True; s.step(.2)
        self.assertTrue(s.logs("WAIT_IN_LOBBY"))
        s.g.LocalPlayer.isInVStump = False; s.step(.2)
        self.assertTrue(s.logs("WAIT_ENTRY"))

    def test_aim_range_no_target_and_slow_stroke_rejected(self):
        s = Solo(); s.start(); s.stroke(2, distance=24)
        self.assertEqual(s.t.score, 0)
        self.assertTrue(any("beyond16m" in x for x in s.logs("INPUT_REJECT")))
        s.aim(0)
        s.g.LocalPlayer.rightHandRotation = s.g.Quat.fromDirection(s.g.Vec3.new(0, 1, 0))
        p = s.g.LocalPlayer.rightHandPosition
        s.g.LocalPlayer.rightHandPosition = p + s.g.Vec3.new(0, .08, 0)
        s.step(); self.assertEqual(s.t.score, 0)
        s.step(6)
        self.assertTrue(any("no surface" in x for x in s.logs("INPUT_REJECT")))
        direction = s.aim(0)
        p = s.g.LocalPlayer.rightHandPosition
        s.g.LocalPlayer.rightHandPosition = p - direction * .01
        s.step(); self.assertEqual(s.t.score, 0)

    def test_tracking_stall_jump_and_body_translation(self):
        s = Solo(); s.start(); s.aim(0)
        initial = s.g.impulses
        s.g.LocalPlayer.leftHandPosition = None; s.g.LocalPlayer.rightHandPosition = None
        s.step(.2); self.assertTrue(s.logs("INPUT_BLOCKED"))
        self.assertIn("HANDS NOT TRACKED", s.g.objects.MagneticStatus.text)
        s.hand("left", (0, 1.2, 18)); s.hand("right", (.3, 1.2, 18)); s.step()
        self.assertEqual(s.g.impulses, initial)
        s.hand("right", (3, 1.2, 18)); s.step()
        self.assertEqual(s.g.impulses, initial)
        s.hand("right", (2.8, 1.2, 18)); s.step(.5, .5)
        self.assertEqual(s.g.impulses, initial)
        s.aim(0)
        player = s.g.LocalPlayer
        shift = s.g.Vec3.new(.1, 0, 0)
        player.bodyPosition = player.bodyPosition + shift
        player.leftHandPosition = player.leftHandPosition + shift
        player.rightHandPosition = player.rightHandPosition + shift
        s.step(); self.assertEqual(s.g.impulses, initial)
        self.assertTrue(s.logs("MOTION_SKIPPED"))

    def test_failure_body_reentry_and_hand_retry(self):
        s = Solo(); s.start(); s.stroke(0)
        s.g.LocalPlayer.bodyPosition = s.g.Vec3.new(0, -4, 18); s.step()
        self.assertEqual(s.t.state, "failed")
        s.step(); s.swipe()
        self.assertEqual(s.t.state, "running")
        self.assertEqual(s.t.score, 0)
        s.g.LocalPlayer.bodyPosition = s.g.Vec3.new(5, 1.2, 18); s.step()
        s.g.LocalPlayer.bodyPosition = s.g.Vec3.new(0, 1.2, 4); s.step()
        self.assertEqual(s.t.state, "running")
        self.assertEqual(len(s.logs("RECOVERY")), 2)

    def test_goal_requires_score_and_stall_logs_are_limited(self):
        s = Solo(); s.start()
        s.g.LocalPlayer.bodyPosition = s.g.Vec3.new(0, 1.2, 55); s.step()
        self.assertEqual(s.t.state, "running")
        s.step(60)
        self.assertTrue(s.logs("PROGRESS_STALLED"))
        self.assertLessEqual(len(s.logs("PROGRESS_STALLED")), 5)
        self.assertLess(len(s.logs()), 40)

    def test_unexpected_exception_stops_once(self):
        s = Solo(); s.start(); s.aim(0)
        s.lua.execute("function rayCast() error('forced ray failure') end")
        direction = s.g.LocalPlayer.rightHandRotation.direction
        s.g.LocalPlayer.rightHandPosition = s.g.LocalPlayer.rightHandPosition - direction * .08
        s.step(1, allow_fault=True)
        self.assertTrue(s.api.faulted())
        self.assertEqual(len(s.logs("RUNTIME_ERROR")), 1)
        self.assertEqual(len(s.logs("RUN_STOPPED")), 1)


if __name__ == "__main__":
    unittest.main(verbosity=2)
