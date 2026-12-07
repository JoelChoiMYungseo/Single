"""Actual pose-driven solo behavior, optionally against code extracted from the final ZIP."""
import ast
import math
import os
from pathlib import Path
import sys
import unittest

ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT.parent/'.codex/test-deps'))
from lupa import LuaRuntime

# The game's existing independent fixture supplies SDK vector/ray shapes only.
tree=ast.parse((ROOT/'Tests/test_plunger_multiplayer.py').read_text(encoding='utf-8'))
fixtures={node.targets[0].id:ast.literal_eval(node.value) for node in tree.body
          if isinstance(node,ast.Assign) and isinstance(node.targets[0],ast.Name)
          and node.targets[0].id in ('MOCK','RAYS')}
SOURCE=Path(os.environ.get('PLUNGER_SOURCE',ROOT/'Assets/Port/PlungerSolo/PlungerSolo.txt'))


class Solo:
    def __init__(self,missing=None,offset=(0,-11.098,2.9295)):
        self.lua=LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute(fixtures['MOCK'])
        self.g=self.lua.globals()
        self.offset=offset
        self.logs=[]
        self.g.print=lambda value:self.logs.append(str(value))
        for name,x,y,z in [('PortOrigin',0,0,0),('PlungerStatus',0,2.96,3.922),
                           ('AimMarker',0,0,0),('HandPanel',0,-20,4),
                           ('HandPanelLabel',0,-20,3.91),('GoalPad',0,-.1,51)]:
            if name!=missing:self.create(name,x,y,z)
        for i in range(5):
            if f'Anchor_{i}'!=missing:self.create(f'Anchor_{i}',-2.5 if i%2==0 else 2.5,1.5,12+i*8)
        self.g.place(*self.world(0,1.2,1.25))
        self.hand(.3,1.5,5)
        self.lua.execute(fixtures['RAYS'])
        self.api=self.lua.execute(SOURCE.read_text(encoding='utf-8-sig')+
                                  '\nreturn {trial=Trial,anchor=function() return anchor end,fault=function() return faulted end}')
        self.t=self.api.trial
        self.step()

    def world(self,x,y,z):return x+self.offset[0],y+self.offset[1],z+self.offset[2]
    def vec(self,x,y,z):return self.g.Vec3.new(*self.world(x,y,z))
    def body(self,x,y,z):self.g.LocalPlayer.bodyPosition=self.vec(x,y,z)
    def hand(self,x,y,z,left=False):
        self.g.LocalPlayer['leftHandPosition' if left else 'rightHandPosition']=self.vec(x,y,z)
    def create(self,name,x,y,z):return self.g.create(name,*self.world(x,y,z))
    def step(self,seconds=.02,frame=.02):
        for _ in range(max(1,math.ceil(seconds/frame))):
            self.g.clock+=frame;self.g.tick()
            for name in ('PlungerStatus','HandPanelLabel'):
                item=self.g.objects[name]
                if item and item.text:
                    lines=item.text.split('\n')
                    assert len(lines)<=3 and all(len(line)<=36 and line.isascii() for line in lines),lines
    def event(self,name):return [line for line in self.logs if f' {name}' in line]
    def start(self):self.body(0,1.2,3);self.step();self.step();assert self.t.state=='running'
    def latch(self,socket=0):
        x,z=(-2.5 if socket%2==0 else 2.5),12+socket*8
        self.body(0,1.2,z-4);self.hand(x,1.5,z-4)
        self.step(.65)
        self.hand(x,1.5,z-3.85);self.step()
        assert self.api.anchor() is not None
        assert self.g.objects.AimMarker.visible
        return x,z
    def launch(self,socket=0):
        x,z=self.latch(socket)
        before=self.g.velocityWrites
        self.hand(x,1.5,z-4.3);self.step()
        assert self.g.velocityWrites==before+1
        assert self.api.anchor() is None
        assert not self.g.objects.AimMarker.visible
        assert 0<self.g.LocalPlayer.velocity.length(self.g.LocalPlayer.velocity)<=12
    def exit(self):self.body(0,1.2,51);self.step();self.step()
    def swipe(self,xoffset=0,left=False):
        p=self.g.objects.HandPanel.position
        key='leftHandPosition' if left else 'rightHandPosition'
        self.g.LocalPlayer[key]=self.g.Vec3.new(p.x+xoffset,p.y,p.z-.25);self.step()
        self.g.LocalPlayer[key]=self.g.Vec3.new(p.x+xoffset,p.y,p.z+.15);self.step()


class PlungerSoloTests(unittest.TestCase):
    def test_full_three_levels_and_visible_panel_replay(self):
        s=Solo();s.start()
        for level in (1,2,3):
            self.assertEqual(s.t.level,level)
            self.assertFalse(s.g.objects.HandPanel.visible)
            s.exit();self.assertEqual(s.t.state,'running')
            for socket in range(level+1):s.launch(socket)
            self.assertEqual(s.t.score,level+1)
            s.exit();self.assertEqual(s.t.state,'clear')
            self.assertTrue(s.g.objects.HandPanel.visible)
            s.swipe(.4);self.assertEqual(s.t.state,'clear','outside visible plate must not activate')
            s.swipe(left=level==2)
            self.assertEqual(s.t.state,'running')
            self.assertEqual(s.t.level,level%3+1)
        self.assertEqual(len(s.event('CLEAR')),3)
        self.assertEqual(len(s.event('NEXT_LEVEL')),2)
        self.assertEqual(len(s.event('REPLAY')),1)

    def test_thresholds_reuse_timeout_and_rejection_reasons(self):
        s=Solo();s.start();x,z=s.latch()
        s.hand(x,1.5,z-4.05);s.step()
        self.assertEqual(s.t.score,0)
        self.assertIn('27 CM',s.g.label)
        s.step(3.2);self.assertIsNone(s.api.anchor())
        self.assertTrue(s.event('LATCH_TIMEOUT'))
        s.launch();s.launch()
        self.assertEqual(s.t.score,1)
        self.assertTrue(s.event('SOCKET_REUSED'))
        s.g.blocked=True;s.hand(x,1.5,z-4);s.step(.6)
        s.hand(x,1.5,z-3.85);s.step()
        self.assertIsNone(s.api.anchor())
        self.assertTrue(any('no_ray_target' in line for line in s.event('INPUT_REJECTED')))

    def test_missing_objects_and_restoration(self):
        for name in ('PortOrigin','Anchor_4','HandPanelLabel','PlungerStatus','AimMarker','GoalPad'):
            s=Solo(missing=name);s.body(0,1.2,3);s.step(.7)
            self.assertEqual(s.t.state,'ready')
            self.assertTrue(s.event('OBJECT_MISSING'))
            if name=='PortOrigin':s.create(name,0,0,0)
            elif name=='Anchor_4':s.create(name,-2.5,1.5,44)
            else:s.create(name,0,1,5)
            s.step(.7);self.assertEqual(s.t.state,'running')
            self.assertTrue(s.event('OBJECTS_READY'))

    def test_tracking_frame_and_pose_jump_cancel_latch(self):
        s=Solo();s.start();s.latch()
        before=s.g.velocityWrites
        s.g.LocalPlayer.rightHandPosition=None;s.step()
        self.assertIsNone(s.api.anchor());self.assertTrue(s.event('TRACKING_LOST'))
        s.hand(-2.5,1.5,5);s.step()
        self.assertEqual(s.g.velocityWrites,before)
        s.latch();s.hand(-2.5,1.5,7.7);s.step(frame=.3)
        self.assertIsNone(s.api.anchor())
        self.assertEqual(s.g.velocityWrites,before)
        s.latch();s.hand(-2.5,1.5,4);s.step()
        self.assertIsNone(s.api.anchor())
        self.assertEqual(s.g.velocityWrites,before)

    def test_fall_reentry_lobby_and_stall_log_limit(self):
        s=Solo();s.g.LocalPlayer.isInVStump=True;s.body(0,1,3);s.step(1)
        self.assertEqual(s.t.state,'ready')
        s.g.LocalPlayer.isInVStump=False;s.step();s.body(0,-4,8);s.step()
        self.assertEqual(s.t.state,'failed');self.assertTrue(s.event('FAIL'))
        s.body(0,1.2,3);s.step();self.assertEqual(s.t.state,'running')
        self.assertTrue(s.event('RECOVER'))
        before=len(s.logs);s.step(60)
        self.assertTrue(s.event('PROGRESS_STALLED'))
        self.assertLess(len(s.logs)-before,35,'stationary play must not spam logs')

    def test_held_hand_no_skip_and_exception_stop(self):
        s=Solo(offset=(0,0,0));s.start();s.launch(0);s.launch(1);s.exit()
        s.swipe();s.step(1)
        self.assertEqual(s.t.level,2)
        s.lua.execute("objects.PlungerStatus.setText=function() error('injected text fault') end")
        s.hand(0,1,7);s.step(.5)
        self.assertTrue(s.api.fault())
        self.assertEqual(len(s.event('RUNTIME_ERROR')),1)
        self.assertEqual(len(s.event('RUN_STOPPED')),1)


if __name__=='__main__':unittest.main(verbosity=2)
