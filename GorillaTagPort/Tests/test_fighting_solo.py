"""Frozen Fighting solo rules driven through real tick hand/body inputs."""
from pathlib import Path
import importlib.util
import os
import unittest

ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location('fighting_fixture',ROOT/'Tools/FightingTraining/test_multiplayer.py')
fixture=importlib.util.module_from_spec(spec);spec.loader.exec_module(fixture)
SOURCE=Path(os.environ.get('FIGHTING_TEST_SOURCE', ROOT/'Assets/Port/FightingSolo/FightingSolo.txt'))

class Solo:
    def __init__(self,missing=None):
        self.lua=fixture.LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute(fixture.SDK)
        self.g=self.lua.globals()
        self.lua.execute('''
LocalPlayer={playerID=1,playerName='Tester',isInVStump=false,bodyPosition=Vec3.new(0,1.2,1.25),
leftHandPosition=Vec3.new(-.3,1.2,1.5),rightHandPosition=Vec3.new(.3,1.2,1.5)}
function setPlayerPosition(p) LocalPlayer.bodyPosition=p end
''')
        if missing: self.g.objects[missing]=None
        self.api=self.lua.execute(SOURCE.read_text(encoding='utf-8-sig')+'''
return {trial=Trial,enemy=function() return enemyHP end,cycle=function() return cycle end,
stun=function() return stun end,stop=function() return hitstop end}
''')
        self.t=self.api.trial

    def step(self,seconds=.02,dt=.02):
        for _ in range(round(seconds/dt)):
            self.g.now+=dt;self.g.tick()
            label=self.g.objects.FightingStatus
            if label:
                lines=label.text.split('\n')
                assert len(lines)<=3 and all(len(line)<=36 and line.isascii() for line in lines),lines
        assert not self.events('RUNTIME_ERROR'),list(self.g.logs.values())[-10:]

    def events(self,event):
        return [v for v in self.g.logs.values() if ' Fighting '+event in v]

    def hand(self,side,x,y,z): self.g.LocalPlayer[side+'HandPosition']=self.g.Vec3.new(x,y,z)

    def start(self):
        self.g.LocalPlayer.bodyPosition=self.g.Vec3.new(0,1.2,4);self.step()
        assert self.t.state=='running'
        self.g.LocalPlayer.bodyPosition=self.g.Vec3.new(0,1.2,8.7)
        self.hand('left',-.2,1.4,9.2);self.hand('right',.2,1.4,9.2);self.step(.1)

    def punch(self):
        self.hand('right',0,1,9.4);self.step()
        self.hand('right',0,1,9.65);self.step()
        self.hand('right',0,1,9.3);self.step(.46)

    def swipe(self):
        p=self.g.objects.HandPanel.position
        self.hand('right',p.x,p.y,p.z-.5);self.step()
        self.hand('right',p.x,p.y,p.z+.3);self.step()
        self.step()

class FightingSoloTests(unittest.TestCase):
    def test_three_rounds_and_hand_replay(self):
        s=Solo();s.start()
        for level in (1,2,3):
            self.assertEqual(s.t.level,level)
            for _ in range(12):
                if s.t.state=='clear':break
                s.punch()
            self.assertEqual(s.t.state,'clear')
            self.assertEqual(s.api.enemy(),0)
            self.assertTrue(s.g.objects.HandPanel.visible)
            s.swipe()
            self.assertEqual(s.t.state,'running')
            self.assertEqual(s.t.level,level%3+1)
            self.assertFalse(s.g.objects.HandPanel.visible)
            s.g.LocalPlayer.bodyPosition=s.g.Vec3.new(0,1.2,8.7)
            s.step(.1)
        self.assertEqual(len(s.events('CLEAR')),3)
        self.assertEqual(len(s.events('NEXT_LEVEL')),2)
        self.assertEqual(len(s.events('REPLAY')),1)

    def test_block_counter_and_rejections(self):
        s=Solo();s.start();s.step(2.6)
        self.assertTrue(s.events('BLOCK'));self.assertEqual(s.t.health,3)
        # Stay guarded until the red windup, then hit with a measured hand sweep.
        for _ in range(150):
            if s.api.cycle()>1.72 and s.api.stun()==0:break
            s.step()
        before=s.api.enemy();s.punch()
        self.assertEqual(s.api.enemy(),before-2)
        self.assertTrue(s.events('COUNTER'))
        slow=Solo();slow.start();slow.hand('right',0,1,9.5);slow.step(.2)
        before=slow.api.enemy();slow.hand('right',0,1,9.51);slow.step()
        self.assertEqual(slow.api.enemy(),before)
        self.assertTrue(slow.events('PUNCH_REJECT'))

    def test_failure_plate_and_entry_retry(self):
        s=Solo();s.start();s.hand('left',-.3,.5,8.5);s.hand('right',.3,.5,8.5);s.step(8)
        self.assertEqual(s.t.state,'failed');self.assertTrue(s.events('FAIL'))
        self.assertTrue(s.g.objects.HandPanel.visible);s.swipe()
        self.assertEqual(s.t.state,'running');self.assertEqual(s.t.health,3)
        s.g.LocalPlayer.bodyPosition=s.g.Vec3.new(0,-4,5);s.step()
        self.assertEqual(s.t.state,'failed')
        s.g.LocalPlayer.bodyPosition=s.g.Vec3.new(0,1.2,4);s.step()
        self.assertEqual(s.t.state,'running');self.assertTrue(s.events('RESTART'))

    def test_missing_objects_tracking_and_frame_recovery(self):
        for name in ('Opponent','HandPanelLabel','PortOrigin','FightingStatus'):
            s=Solo(missing=name);s.g.LocalPlayer.bodyPosition=s.g.Vec3.new(0,1.2,4);s.step(.2)
            self.assertEqual(s.t.state,'ready');self.assertTrue(s.events('OBJECT_MISSING'))
            replacement=s.lua.table(position=s.g.Vec3.new(0,0,0),text='',visible=True)
            s.lua.execute('function restore(o) function o:setText(v) self.text=v end; function o:setVisibility(v) self.visible=v end; function o:setColor(v) end; return o end')
            s.g.objects[name]=s.g.restore(replacement);s.step()
            self.assertEqual(s.t.state,'running')
        s=Solo();s.start();before=s.api.enemy();cycle=s.api.cycle()
        s.g.LocalPlayer.rightHandPosition=None;s.step(.8)
        self.assertEqual(s.api.cycle(),cycle);self.assertIn('NOT TRACKED',s.g.objects.FightingStatus.text)
        s.hand('right',0,1,10);s.step()
        self.assertEqual(s.api.enemy(),before)
        s.hand('right',0,1,7);s.step()
        s.hand('right',0,1,10);s.step(.5,.5)
        self.assertEqual(s.api.enemy(),before);self.assertTrue(s.events('MOTION_SKIPPED'))
        self.assertTrue(s.events('INPUT_RECOVERED'))

    def test_stall_logs_and_fault_stop(self):
        s=Solo();s.start();s.g.LocalPlayer.bodyPosition=s.g.Vec3.new(0,1.2,5);s.step(40)
        self.assertGreater(len(s.events('PROGRESS_STALLED')),0)
        self.assertLessEqual(len(s.events('PROGRESS_STALLED')),5)
        self.assertLess(len(list(s.g.logs.values())),45)
        s.g.objects.Opponent.position=None;s.g.now+=.02;s.g.tick()
        self.assertEqual(len(s.events('RUNTIME_ERROR')),1)
        self.assertEqual(len(s.events('RUN_STOPPED')),1)
        count=len(list(s.g.logs.values()))
        for _ in range(30):s.g.now+=.02;s.g.tick()
        self.assertEqual(len(list(s.g.logs.values())),count)

if __name__=='__main__':unittest.main(verbosity=2)
