"""Solo Samurai input regression. Executes the whole release script with SDK poses."""
from pathlib import Path
import os
import unittest
from multiplayer_harness import Client, Room, source, SDK, LuaRuntime

ROOT=Path(__file__).resolve().parents[1]
SOURCE=Path(os.environ.get("SAMURAI_SOURCE",ROOT/"Assets/Port/SamuraiSolo/SamuraiSolo.txt"))

class Solo:
    def __init__(self,missing=None):
        self.lua=LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute(SDK)
        self.g=self.lua.globals()
        self.logs=[]
        self.g.print=lambda text:self.logs.append(str(text))
        self.lua.execute("""
sdkPose(1,0,1.2,1.25,false,true,.3,1.2,1.25)
LocalPlayer=sdkPlayers[1]
function setPlayerPosition(p) LocalPlayer.bodyPosition=p end
for _,n in ipairs({"PortOrigin","Blade","SamuraiHelp","SamuraiPowerPad","SamuraiReachPad","SamuraiPowerLabel","SamuraiReachLabel"}) do GameObject.findGameObject(n) end
for i=1,10 do GameObject.findGameObject("SamuraiSpirit_"..i) end
for i=1,5 do GameObject.findGameObject("SamuraiStatus_"..i) end
GameObject.findGameObject=function(n) return objects[n] end
""")
        if missing:self.g.objects[missing]=None
        self.api=self.lua.execute(SOURCE.read_text(encoding="utf-8-sig")+"""
return {read=function() return state,wave,waveTime,waveKills,hp,xp,level,power,reach,enemies end}
""")

    def read(self):return self.api.read()
    def step(self,seconds=.02,dt=.02,check=True):
        for _ in range(round(seconds/dt)):
            self.g.testClock+=dt
            self.g.tick(dt)
        if check:
            assert not any("RUNTIME_ERROR" in text for text in self.logs),self.logs[-5:]
            for name in ("SamuraiHelp","SamuraiStatus_1","SamuraiStatus_2"):
                obj=self.g.objects[name]
                if obj and obj.text:
                    lines=obj.text.split("\n")
                    assert len(lines)<=3 and all(len(s)<=36 and s.isascii() for s in lines),lines

    def place(self,x,y,z):self.g.LocalPlayer.bodyPosition=self.g.Vec3.new(x,y,z)
    def hand(self,x,y,z):self.g.LocalPlayer.rightHandPosition=self.g.Vec3.new(x,y,z)
    def start(self):
        self.step(.04)
        assert self.read()[0]=="ready"
        self.place(0,1.2,3.5);self.step(.02)
        assert self.read()[0]=="running"

    def cut(self,enemy):
        x,z=enemy.x,enemy.z
        y=.92 if enemy.brute else .77
        self.place(x,1.2,z-1.65)
        self.hand(x-.7,y,z-.82)
        self.step(.04)
        self.hand(x+.20,y,z-.82)
        self.step(.02)
        self.place(0,3.9,17)
        self.step(.30)

    def finish_wave(self,quota):
        for _ in range(7000):
            if self.read()[0]!="running":break
            living=[e for e in self.read()[-1].values() if e.active]
            if self.read()[3]<quota and living:self.cut(living[0])
            else:self.place(0,3.9,17);self.step(.1)
        assert self.read()[0] in ("choice","clear"),self.read()[:-1]

    def choose(self,x):
        self.place(0,1.2,11);self.step()
        self.place(x,1.2,9);self.step()


class SamuraiTests(unittest.TestCase):
    def test_three_waves_both_upgrades_and_replay(self):
        s=Solo();s.start()
        s.finish_wave(3)
        self.assertEqual(s.read()[0],"choice")
        s.choose(-3.7)
        self.assertEqual(s.read()[7],2)
        s.finish_wave(5)
        s.choose(3.7)
        self.assertAlmostEqual(s.read()[8],1.28)
        s.finish_wave(7)
        self.assertEqual(s.read()[0],"clear")
        s.step();s.place(0,1.2,4);s.step()
        self.assertEqual(s.read()[0],"running")
        self.assertEqual(s.read()[4:9],(6,0,1,1,.96))
        for event in ("FIRST_ATTACK","SPIRIT_CUT","WAVE_END","UPGRADE","CLEAR","RETRY"):
            self.assertTrue(any(event in text for text in s.logs),event)

    def test_missing_required_object_blocks_and_recovers(self):
        s=Solo("SamuraiSpirit_4");s.place(0,1.2,4);s.step(2)
        self.assertEqual(s.read()[0],"ready")
        self.assertIn("MAP OBJECT MISSING",s.g.objects.SamuraiStatus_1.text)
        self.assertLessEqual(sum("OBJECT_MISSING" in text for text in s.logs),2)
        s.lua.execute('objects.SamuraiSpirit_4=objects.SamuraiSpirit_3')
        s.step()
        self.assertEqual(s.read()[0],"running")
        self.assertTrue(any("OBJECT_RECOVERED" in text for text in s.logs))

    def test_tracking_loss_pauses_and_motion_gap_does_not_cut(self):
        s=Solo();s.start();s.step(1.1)
        before=s.read()[2]
        s.g.LocalPlayer.rightHandPosition=None
        s.step(2)
        self.assertEqual(s.read()[2],before)
        self.assertIn("RUN PAUSED",s.g.objects.SamuraiStatus_2.text)
        s.hand(0,1,12);s.step(.02)
        self.assertTrue(any("TRACKING_RECOVERED" in text for text in s.logs))
        e=next(e for e in s.read()[-1].values() if e.active)
        s.hand(e.x-.6,.77,e.z-.8);s.step(.04)
        kills=s.read()[3]
        s.hand(e.x+.2,.77,e.z-.8);s.step(.3,dt=.3)
        self.assertEqual(s.read()[3],kills)

    def test_still_sword_no_cut_and_body_motion_is_removed(self):
        s=Solo();s.start();s.step(1.1)
        e=next(e for e in s.read()[-1].values() if e.active)
        s.hand(e.x,.77,e.z-.8);s.place(e.x,1.2,e.z-2);s.step(.04)
        cuts=s.read()[3];s.step(.08)
        self.assertEqual(s.read()[3],cuts)
        old=s.g.LocalPlayer.bodyPosition
        hand=s.g.LocalPlayer.rightHandPosition
        s.place(old.x+.3,old.y,old.z);s.hand(hand.x+.3,hand.y,hand.z);s.step()
        self.assertEqual(s.read()[3],cuts)
        self.assertTrue(any("swing_too_slow" in text for text in s.logs))

    def test_dodge_hurt_invulnerability_and_defeat(self):
        s=Solo();s.start();s.place(0,3.9,17);s.step(1.1)
        e=next(e for e in s.read()[-1].values() if e.active)
        s.place(e.x,1.2,e.z)
        for _ in range(50):
            s.step()
            if e.windup>0:break
        self.assertGreater(e.windup,0)
        s.place(0,3.9,17);s.step(.9)
        self.assertEqual(s.read()[4],6)
        s.place(e.x,1.2,e.z);s.step(7)
        self.assertLess(s.read()[4],6)
        s.step(20)
        self.assertEqual(s.read()[0],"failed")
        self.assertTrue(any("HURT" in text for text in s.logs))
        s.step();s.place(0,1.2,4);s.step()
        self.assertEqual(s.read()[4],6)

    def test_overtime_choice_timeout_bounds_and_stall(self):
        s=Solo();s.start();s.place(0,3.9,17);s.step(61)
        self.assertIn("OVERTIME",s.g.objects.SamuraiHelp.text)
        self.assertTrue(any("PROGRESS_STALLED" in text for text in s.logs))
        self.assertLess(sum("PROGRESS_STALLED" in text for text in s.logs),8)
        s.step(20);self.assertEqual(s.read()[0],"failed")
        s.step();s.place(0,1.2,4);s.step();s.finish_wave(3)
        s.place(0,1.2,11);s.step(18.1)
        self.assertEqual(s.read()[1],2)
        self.assertEqual(s.read()[7],1)
        s.place(15,1,15);s.step()
        self.assertEqual(s.read()[0],"failed")

    def test_unexpected_exception_stops_once(self):
        s=Solo();s.start();s.step(.04)
        s.g.objects.Blade.setVisibility=None
        s.g.LocalPlayer.rightHandPosition=None
        s.step(.02,check=False);s.step(1,check=False)
        self.assertEqual(sum("RUNTIME_ERROR" in text for text in s.logs),1)
        self.assertEqual(sum("RUN_STOPPED" in text for text in s.logs),1)


if __name__=="__main__":unittest.main()
