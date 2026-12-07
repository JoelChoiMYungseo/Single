"""Echo shipped-solo release, tested through SDK-shaped body and hand input."""
from pathlib import Path
import os
import sys
import unittest
ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT.parent/'.codex/test-deps'))
from lupa import LuaRuntime
SOURCE=Path(os.environ.get('ECHO_SOLO_SOURCE',str(ROOT/'Assets/Port/EchoSolo/EchoSolo.txt')))

class Solo:
    def __init__(self,missing=None):
        self.lua=LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute((Path(__file__).parent/'sdk_mock.lua').read_text())
        self.g=self.lua.globals(); self.logs=[];self.g.print=lambda s:self.logs.append(str(s))
        self.g.place(0,1.2,1)
        for name,x,y,z in [('PortOrigin',0,0,0),('EchoStatus',0,2,5),('HandPanel',0,1.2,4),('HandPanelLabel',0,1.2,4),('Opponent',0,1,30)]:
            self.g.create(name,x,y,z)
        for i in range(5): self.g.create('SoundCover_'+str(i),-2.5 if i%2==0 else 2.5,1.1,12+i*8)
        if missing:self.g.objects[missing]=None
        self.api=self.lua.execute(SOURCE.read_text(encoding='utf-8-sig')+'\nreturn {trial=Trial,noise=function() return noise,alert,pulse end}')
        self.t=self.api.trial
    def step(self,seconds=.02,interval=.02,healthy=True):
        for _ in range(round(seconds/interval)):
            self.g.clock+=interval;self.g.tick()
            label=self.g.objects.EchoStatus
            if label and label.text:
                lines=label.text.split('\n')
                assert len(lines)<=3 and all(len(s)<=36 and s.isascii() for s in lines),lines
        if healthy:assert not self.event('RUNTIME_ERROR'),self.logs[-8:]
    def event(self,name):return [s for s in self.logs if f' Echo {name} ' in s or s.endswith(f' Echo {name}')]
    def pose(self,x,y,z):
        p=self.g.LocalPlayer;p.bodyPosition=self.g.Vec3.new(x,y,z)
        p.leftHandPosition=self.g.Vec3.new(x-.3,y,z+.4);p.rightHandPosition=self.g.Vec3.new(x+.3,y,z+.4)
    def start(self):self.pose(0,1.2,4);self.step(.04);assert self.t.state=='running'
    def swing(self):
        self.step(.04);p=self.g.LocalPlayer.rightHandPosition
        self.g.LocalPlayer.rightHandPosition=self.g.Vec3.new(p.x+.12,p.y,p.z)
        self.step();assert self.api.noise()[2]>1.4
    def walk(self,x=1.4,end=51):
        z=self.g.LocalPlayer.bodyPosition.z
        self.pose(x,1.2,z);self.step()
        self.g.LocalPlayer.velocity=self.g.Vec3.new(0,0,1)
        while z<end and self.t.state=='running':
            z=min(end,z+.02);self.pose(x,1.2,z);self.step()
        self.g.LocalPlayer.velocity=self.g.Vec3.new(0,0,0)
    def swipe(self):
        p=self.g.objects.HandPanel.position
        self.g.LocalPlayer.rightHandPosition=self.g.Vec3.new(p.x,p.y,p.z-.5);self.step()
        self.g.LocalPlayer.rightHandPosition=self.g.Vec3.new(p.x,p.y,p.z+.35);self.step()

class EchoSoloTests(unittest.TestCase):
    def test_all_levels_and_replay(self):
        s=Solo();s.start()
        for level in (1,2,3):
            self.assertEqual(s.t.level,level);self.assertFalse(s.g.objects.HandPanel.visible)
            s.swing();s.step(7);s.walk();self.assertEqual(s.t.state,'clear')
            self.assertTrue(s.g.objects.HandPanel.visible);s.step();s.swipe()
            self.assertEqual(s.t.state,'running');self.assertEqual(s.t.level,level%3+1)
        self.assertEqual(len(s.event('CLEAR')),3);self.assertEqual(len(s.event('NEXT_LEVEL')),2);self.assertEqual(len(s.event('REPLAY')),1)
    def test_required_object_recovery_and_entry(self):
        s=Solo('SoundCover_2')
        s.pose(0,1.2,4);s.step(1.1);self.assertEqual(s.t.state,'ready');self.assertTrue(s.event('OBJECT_MISSING'))
        s.g.create('SoundCover_2',-2.5,1.1,28);s.step(1.1);self.assertEqual(s.t.state,'running');self.assertTrue(s.event('OBJECTS_RECOVERED'))
        t=Solo();t.g.LocalPlayer.isInVStump=True;t.step();self.assertEqual(t.t.state,'ready')
    def test_tracking_frame_gap_and_pose_jump(self):
        s=Solo();s.start();s.step(.1);count=len(s.event('PULSE'))
        s.g.LocalPlayer.rightHandPosition=None;s.step(1);self.assertTrue(s.event('INPUT_BLOCKED'))
        s.g.LocalPlayer.rightHandPosition=s.g.Vec3.new(20,1,5);s.step()
        s.g.LocalPlayer.rightHandPosition=s.g.Vec3.new(0,1,5);s.step()
        s.g.LocalPlayer.rightHandPosition=s.g.Vec3.new(.12,1,5);s.step(.3,.3)
        self.assertEqual(len(s.event('PULSE')),count);self.assertTrue(s.event('PULSE_REJECT'));self.assertTrue(s.event('MOTION_SKIPPED'))
    def test_hunter_contact_bounds_and_restart(self):
        s=Solo();s.start();s.walk(0,30);self.assertEqual(s.t.state,'failed');self.assertTrue(s.event('FAIL'))
        s.pose(0,1.2,4);s.step();self.assertEqual(s.t.state,'running');self.assertTrue(s.event('RESTART'))
        s.pose(0,-4,5);s.step();self.assertEqual(s.t.state,'failed');self.assertIn('out_of_bounds',s.event('FAIL')[-1])
    def test_noise_cover_quiet_stall_and_rate_limit(self):
        s=Solo();s.start();s.swing();s.step(1);self.assertTrue(s.g.objects.SoundCover_0.visible)
        s.step(7);self.assertTrue(s.event('HUNTER_QUIET'));self.assertFalse(s.g.objects.SoundCover_0.visible)
        s.g.LocalPlayer.velocity=s.g.Vec3.new(3,0,0);s.step(.1);self.assertTrue(s.event('MOVEMENT_NOISE'))
        s.g.LocalPlayer.velocity=s.g.Vec3.new(0,0,0);s.step(6)
        # Advance the player normally to the rear of first cover and make a pulse.
        s.pose(-2.5,1.2,10);s.step();s.swing();s.step(5)
        self.assertTrue(s.event('COVER_BLOCKED'),s.logs[-20:])
        s.step(30);self.assertTrue(s.event('PROGRESS_STALLED'));self.assertLess(len(s.event('PROGRESS_STALLED')),6)
    def test_exception_stops_once(self):
        s=Solo();s.start();s.g.objects.EchoStatus.setText=s.lua.eval('function() error("injected") end')
        s.last='';s.g.LocalPlayer.velocity=s.g.Vec3.new(4,0,0);s.step(1,healthy=False);s.step(1,healthy=False)
        self.assertEqual(len(s.event('RUNTIME_ERROR')),1);self.assertEqual(len(s.event('RUN_STOPPED')),1)

if __name__=='__main__':unittest.main(verbosity=2)
