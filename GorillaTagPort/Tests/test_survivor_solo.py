"""Exercise shipped solo rules with SDK-shaped body/hand poses, never lifecycle shortcuts."""
from pathlib import Path
import importlib.util
import sys
import unittest

ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT.parent/'.codex/test-deps'))
from lupa import LuaRuntime
spec=importlib.util.spec_from_file_location('survivor_fixture',ROOT/'Tests/test_survivor_multiplayer.py')
fixture=importlib.util.module_from_spec(spec)
spec.loader.exec_module(fixture)
SOURCE=ROOT/'Assets/Port/SurvivorSolo/SurvivorSolo.txt'

class Game:
    def __init__(self,missing=None,origin=(0,0,0)):
        self.lua=LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute(fixture.MOCK)
        self.g=self.lua.globals()
        self.messages=[]
        self.g.print=lambda message:self.messages.append(str(message))
        for name in ('SurvivorStatus','HandPanel','HandPanelLabel','PortOrigin'):
            self.g.create(name,*origin)
        for i in range(1,9):self.g.create(f'Enemy_{i}',0,1,10)
        self.missing=missing
        if missing:self.g.objects[missing]=None
        self.g.place(origin[0],origin[1]+1.2,origin[2]+1.25)
        self.g.LocalPlayer.playerID=1
        self.origin=origin
        self.t=self.lua.execute(SOURCE.read_text(encoding='utf-8-sig')+'\nreturn Trial')

    def step(self,count=1,dt=.02,allow_fault=False):
        for _ in range(count):
            self.g.clock+=dt
            self.g.tick()
            label=self.g.objects.SurvivorStatus
            if label and label.text:
                lines=label.text.split('\n')
                assert len(lines)<=3 and all(len(line)<=36 and line.isascii() for line in lines),lines
        if not allow_fault:assert not any('RUNTIME_ERROR' in m for m in self.messages),self.messages[-8:]

    def body(self,x,y,z):
        self.g.LocalPlayer.bodyPosition=self.g.Vec3.new(x+self.origin[0],y+self.origin[1],z+self.origin[2])
        self.step(2)

    def start(self):
        self.step()
        assert self.t.state=='ready'
        self.body(0,1.2,3)
        assert self.t.state=='running'

    def clear(self):
        # SDK enemies chase a real, stationary in-arena player into auto attack range.
        for _ in range(2600):
            if self.t.state=='clear':return
            self.step()
        raise AssertionError((self.t.state,self.t.score,self.messages[-6:]))

    def swipe(self,left=False):
        center=self.g.objects.HandPanel.position
        field='leftHandPosition' if left else 'rightHandPosition'
        self.g.LocalPlayer[field]=self.g.Vec3.new(center.x,center.y,center.z+.5)
        self.step()
        self.g.LocalPlayer[field]=self.g.Vec3.new(center.x,center.y,center.z-.2)
        self.step()

class SoloTests(unittest.TestCase):
    def test_all_levels_and_replay_actual_pose(self):
        game=Game(origin=(50,2,-30));game.start()
        for level in (1,2,3):
            game.clear()
            self.assertEqual(game.t.score,2+level*2)
            self.assertTrue(game.g.objects.HandPanel.visible)
            self.assertEqual(game.g.objects.HandPanelLabel.position.z,game.g.objects.HandPanel.position.z+.09)
            game.swipe(left=level==2)
            self.assertEqual(game.t.level,level%3+1)
            self.assertEqual(game.t.state,'running')
            self.assertFalse(game.g.objects.HandPanel.visible)
            self.assertEqual(game.t.health,3)
        self.assertTrue(any('REPLAY' in line for line in game.messages))

    def test_missing_objects_and_restore(self):
        for missing in ('PortOrigin','Enemy_8','HandPanelLabel','SurvivorStatus'):
            game=Game(missing);game.body(0,1.2,3)
            self.assertEqual(game.t.state,'ready')
            game.step(300)
            self.assertLessEqual(sum('OBJECT_MISSING' in m for m in game.messages),3)
            game.g.create(missing,0,0,0);game.step(2)
            self.assertEqual(game.t.state,'running')
            self.assertTrue(any('OBJECTS_RECOVERED' in m for m in game.messages))

    def test_damage_invulnerability_and_retry(self):
        game=Game();game.start()
        first=None
        for _ in range(600):
            if game.t.state=='failed':break
            target=next((game.g.objects[f'Enemy_{i}'] for i in range(1,9) if game.g.objects[f'Enemy_{i}'].visible),None)
            self.assertIsNotNone(target)
            game.g.LocalPlayer.bodyPosition=target.position
            game.step()
            if game.t.health<3 and first is None:
                first=float(game.g.clock)
                hp=game.t.health
                game.step(10)
                self.assertEqual(game.t.health,hp)
        self.assertEqual(game.t.state,'failed')
        self.assertTrue(any('health_depleted' in m for m in game.messages))
        hits=[line for line in game.messages if ' HIT ' in line]
        self.assertEqual(len(hits),3)
        game.body(0,1.2,3)
        self.assertEqual(game.t.state,'running');self.assertEqual(game.t.health,3)

    def test_boundary_failure_and_retry(self):
        game=Game();game.start();game.body(14,1.2,5)
        self.assertEqual(game.t.state,'failed')
        game.body(0,1.2,3)
        self.assertEqual(game.t.state,'running')
        self.assertTrue(any('out_of_bounds' in m for m in game.messages))

    def test_tracking_gap_jump_and_panel_rejection(self):
        game=Game();game.start()
        game.g.LocalPlayer.leftHandPosition=None
        score=game.t.score;hp=game.t.health;clock=game.t.time
        game.step(100)
        self.assertEqual((game.t.score,game.t.health,game.t.time),(score,hp,clock))
        game.g.LocalPlayer.leftHandPosition=game.g.Vec3.new(-.3,1,5)
        game.step(2);game.clear()
        level=game.t.level
        center=game.g.objects.HandPanel.position
        game.g.LocalPlayer.rightHandPosition=game.g.Vec3.new(center.x+1,center.y,center.z+.5);game.step()
        game.g.LocalPlayer.rightHandPosition=game.g.Vec3.new(center.x+1,center.y,center.z-.2);game.step()
        self.assertEqual(game.t.level,level)
        # A missing frame cannot sweep through the visible panel.
        game.g.LocalPlayer.rightHandPosition=game.g.Vec3.new(center.x,center.y,center.z+.5);game.step()
        game.g.LocalPlayer.rightHandPosition=game.g.Vec3.new(center.x,center.y,center.z-.2);game.step(dt=.5)
        game.step();self.assertEqual(game.t.level,level)
        game.swipe();self.assertEqual(game.t.level,2)
        self.assertTrue(any('INPUT_RECOVERED' in m for m in game.messages))
        self.assertTrue(any('frame_gap' in m for m in game.messages))

    def test_stall_guidance_and_exception(self):
        game=Game();game.start()
        # Move around arena sides to keep distance while time actually advances.
        for i in range(1000):
            if i%100==0:
                enemies=[game.g.objects[f'Enemy_{j}'].position for j in range(1,9)
                         if game.g.objects[f'Enemy_{j}'].visible]
                choices=[(-12,2),(12,2),(-12,28),(12,28)]
                x,z=max(choices,key=lambda p:min((p[0]-e.x)**2+(p[1]-e.z)**2 for e in enemies))
                game.g.LocalPlayer.bodyPosition=game.g.Vec3.new(x,1.2,z)
            game.step()
        self.assertTrue(any('COMBAT_STALLED' in m for m in game.messages))
        faults=Game();faults.start()
        faults.lua.execute('objects.Enemy_1.setVisibility=function() error("injected_visibility_fault") end')
        target=faults.g.objects.Enemy_1
        faults.g.LocalPlayer.bodyPosition=target.position
        faults.step(100,allow_fault=True)
        self.assertEqual(sum('RUNTIME_ERROR' in m for m in faults.messages),1)
        self.assertTrue(any('RUN_STOPPED' in m for m in faults.messages))

if __name__=='__main__':unittest.main()
