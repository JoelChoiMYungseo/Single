"""Solo 1.3.2 release behavior using actual SDK poses and frozen shipped baseline."""
from pathlib import Path
import importlib.util
import json
import unittest

ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location('squishy_fixture',ROOT/'Tests/test_squishy_multiplayer.py')
fixture=importlib.util.module_from_spec(spec)
spec.loader.exec_module(fixture)
SOURCE=ROOT/'Assets/Port/SquishySolo/SquishySolo.txt'

class Solo:
    def __init__(self,missing=None):
        self.lua=fixture.LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute(fixture.MOCK)
        self.g=self.lua.globals()
        self.g.addPlayer(1)
        self.g.LocalPlayer=self.g.people[1]
        self.lua.execute('''
function setPlayerPosition(p,keep) LocalPlayer.bodyPosition=p end
function setPlayerVelocity(v) LocalPlayer.velocity=v end
create('SquishyStatus',0,2,5)
''')
        if missing:
            self.g.objects[missing]=None
        self.api=self.lua.execute(SOURCE.read_text(encoding='utf-8-sig')+'''
return {trial=Trial,action=function() return state end,buff=function() return buff end,
resetObjects=function() Trial.objects={} end}
''')
        self.t=self.api.trial

    def step(self,seconds=.02,interval=.02):
        for _ in range(round(seconds/interval)):
            self.g.clock+=interval
            self.g.tick()
        assert not any('RUNTIME_ERROR' in line for line in self.logs()),self.logs()[-12:]
        status=self.g.objects.SquishyStatus
        if status and status.text:
            lines=status.text.split('\n')
            assert len(lines)<=3,lines
            assert all(len(line)<=36 and line.isascii() for line in lines),lines

    def logs(self):
        return [self.g.logs[i] for i in range(1,len(self.g.logs)+1)]

    def event(self,name):
        return [line for line in self.logs() if f' Squishy {name}' in line]

    def hand(self,side,x,y,z):
        self.g.LocalPlayer[side+'HandPosition']=self.g.Vec3.new(x,y,z)

    def start(self):
        self.g.LocalPlayer.bodyPosition=self.g.Vec3.new(0,1.2,4)
        self.step()
        assert self.t.state=='running'

    def pick(self):
        self.hand('right',0,1,7);self.hand('left',-.7,1,7)
        self.step(.4)
        assert self.api.action()=='held'

    def buff(self):
        root=self.g.objects.Ally.position
        self.hand('left',root.x+.1,root.y,root.z);self.step(.04)
        self.hand('left',root.x+.6,root.y,root.z);self.step(.04)
        assert self.api.buff()>4.9

    def throw(self,z=10, speed=6):
        # Repositioning discontinuity is safely ignored, then a normal measured flick throws.
        self.hand('right',0,1,z);self.step()
        assert self.api.action()=='held'
        self.hand('right',0,1,z+speed*.02);self.step()
        assert self.api.action()=='air'

    def swipe(self):
        p=self.g.objects.HandPanel.position
        self.hand('right',p.x,p.y,p.z-.5);self.step()
        self.hand('right',p.x,p.y,p.z+.35);self.step()


class SoloReleaseTests(unittest.TestCase):
    def test_three_levels_and_replay(self):
        s=Solo();s.start()
        self.assertFalse(s.g.objects.HandPanel.visible)
        self.assertFalse(s.g.objects.HandPanelLabel.visible)
        for level in (1,2,3):
            self.assertEqual(s.t.level,level)
            s.pick();s.buff();s.throw();s.step(38)
            self.assertEqual(s.t.state,'clear')
            self.assertEqual(s.t.score,2+level)
            self.assertTrue(s.g.objects.HandPanel.visible)
            s.swipe()
            self.assertEqual(s.t.state,'running')
            self.assertEqual(s.t.level,level%3+1)
            self.assertFalse(s.g.objects.HandPanel.visible)
        self.assertEqual(len(s.event('CLEAR')),3)
        self.assertEqual(len(s.event('NEXT_LEVEL')),2)
        self.assertEqual(len(s.event('REPLAY')),1)
        self.assertTrue(s.event('LAND_COMBAT'))

    def test_entry_and_required_objects(self):
        s=Solo();s.g.LocalPlayer.isInVStump=True;s.step(.2)
        self.assertEqual(s.t.state,'ready')
        s.g.LocalPlayer.isInVStump=False;s.step(1)
        self.assertTrue(s.event('WAIT_ENTRY'))
        for name in ('Ally','Enemy_3','HandPanelLabel','PortOrigin','SquishyStatus'):
            broken=Solo(missing=name);broken.step(2)
            self.assertEqual(broken.t.state,'ready')
            self.assertTrue(broken.event('OBJECT_MISSING'))
            broken.g.create(name,0,0,0);broken.step()
            self.assertTrue(broken.event('OBJECTS_READY'))

    def test_rejection_thresholds_and_instructions(self):
        early=Solo();early.start();early.hand('right',0,1,7);early.step()
        early.hand('right',0,1,7.06);early.step()
        self.assertEqual(early.api.action(),'held')
        self.assertTrue(any('hold_under_.25s' in line for line in early.event('THROW_REJECT')))
        s=Solo();s.start()
        s.hand('right',.36,1,7);s.step(1)
        self.assertEqual(s.api.action(),'idle')
        self.assertTrue(s.event('PICKUP_REJECT'))
        s.pick()
        s.hand('left',.24,1,7);s.step(1)
        self.assertEqual(s.api.buff(),0)
        self.assertTrue(s.event('CHEEK_WAIT'))
        s.hand('left',.1,1,7);s.step()
        s.hand('left',.54,1,7);s.step(1)
        self.assertEqual(s.api.buff(),0)
        self.assertTrue(s.event('BUFF_REJECT'))
        self.assertIn('55 CM',s.t.hint)
        s.hand('left',.56,1,7);s.step()
        self.assertGreater(s.api.buff(),4.9)
        s.step(1)
        self.assertTrue(s.event('THROW_REJECT'))
        self.assertEqual(s.api.action(),'held')

    def test_tracking_gaps_and_jump_do_not_throw(self):
        s=Solo();s.start();s.pick()
        s.g.LocalPlayer.leftHandPosition=None;s.step(1)
        self.assertIn('NOT TRACKED',s.t.hint)
        self.assertTrue(s.event('INPUT_BLOCKED'))
        s.hand('right',0,1,10);s.hand('left',-.7,1,10);s.step()
        self.assertEqual(s.api.action(),'held')
        s.hand('right',0,1,13);s.step()
        self.assertEqual(s.api.action(),'held')
        self.assertTrue(s.event('MOTION_SKIPPED'))
        s.hand('right',0,1,14);s.step(.5,.5)
        self.assertEqual(s.api.action(),'held')

    def test_outside_landing_recovery_and_fall_retry(self):
        s=Solo();s.start();s.pick();s.throw(z=7,speed=2)
        s.step(1)
        self.assertTrue(s.event('LAND_OUTSIDE'))
        self.assertEqual(s.api.action(),'idle')
        self.assertIn('OUTSIDE GREEN',s.t.hint)
        p=s.g.objects.Ally.position
        s.hand('right',p.x,p.y,p.z);s.step(.4)
        self.assertEqual(s.api.action(),'held')
        s.hand('right',13,1,7);s.step()
        self.assertTrue(s.event('ALLY_RECOVER'))
        self.assertEqual(s.g.objects.Ally.position.z,7)
        s.g.LocalPlayer.bodyPosition=s.g.Vec3.new(0,-4,5);s.step()
        self.assertEqual(s.t.state,'failed')
        s.g.LocalPlayer.bodyPosition=s.g.Vec3.new(0,1.2,4);s.step()
        self.assertEqual(s.t.state,'running')

    def test_stalled_combat_and_log_rate_limit(self):
        s=Solo();s.start();s.pick();s.throw();s.step(1)
        self.assertEqual(s.api.action(),'combat')
        for i in (1,2,3):
            s.g.objects['Enemy_'+str(i)].position=s.g.Vec3.new(0,80,20)
        s.step(12)
        self.assertTrue(s.event('COMBAT_STALLED'))
        self.assertIn('WAIT FOR THE NEXT HIT',s.t.hint)
        self.assertLessEqual(len(s.event('COMBAT_STALLED')),2)
        idle=Solo();idle.start();idle.step(60)
        self.assertLessEqual(len(idle.event('PICKUP_REJECT')),13)
        self.assertLess(len(idle.logs()),60)

    def test_unexpected_runtime_fault_stops_once_with_visible_feedback(self):
        s=Solo();s.start()
        s.g.objects.Ally.position=None
        s.g.clock+=.02;s.g.tick()
        self.assertEqual(len(s.event('RUNTIME_ERROR')),1)
        self.assertEqual(len(s.event('RUN_STOPPED')),1)
        count=len(s.logs())
        for _ in range(100):
            s.g.clock+=.02;s.g.tick()
        self.assertEqual(len(s.logs()),count)
        self.assertIn('SCRIPT ERROR',s.g.objects.SquishyStatus.text)

if __name__=='__main__':
    unittest.main(verbosity=2)
