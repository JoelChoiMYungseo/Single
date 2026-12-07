"""Input-driven Tower solo tests. TOWER_SOLO_ZIP selects the real packaged script."""
from pathlib import Path
from zipfile import ZipFile
import json
import os
import sys
import unittest

ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT.parent/'.codex/test-deps'))
from lupa import LuaRuntime

SOURCE=(ROOT/'Assets/Port/TowerSolo/TowerSolo.txt').read_text(encoding='utf-8-sig')
if os.environ.get('TOWER_SOLO_ZIP'):
    with ZipFile(os.environ['TOWER_SOLO_ZIP']) as archive:
        SOURCE=json.loads(archive.read('package.json'))['customGamemodeScript']

SDK='''
local mt={}; mt.__index=mt
Vec3={new=function(x,y,z) return setmetatable({x=x,y=y,z=z},mt) end}
function mt.__add(a,b) return Vec3.new(a.x+b.x,a.y+b.y,a.z+b.z) end
function mt.__sub(a,b) return Vec3.new(a.x-b.x,a.y-b.y,a.z-b.z) end
function mt.__mul(a,b) return Vec3.new(a.x*b,a.y*b,a.z*b) end
function mt:dot(b) return self.x*b.x+self.y*b.y+self.z*b.z end
function mt:length() return math.sqrt(self:dot(self)) end
clock=0; os.clock=function() return clock end
logs={}; function print(message) logs[#logs+1]=message end
origin=Vec3.new(10,-11,20); objects={}; missing={}; teleports=0; vibrations=0; saves=0
GameObject={findGameObject=function(name)
    if missing[name] then return nil end
    if not objects[name] then
        local object={position=origin,visible=true}
        function object:setText(value)
            local count=0
            for line in (value..'\\n'):gmatch('(.-)\\n') do
                count=count+1; assert(#line<=36,value)
                assert(not line:find('[^ -~]'),value)
            end
            assert(count<=3,value); self.text=value
        end
        function object:setVisibility(value) self.visible=value end
        objects[name]=object
        for stage=1,3 do
            if name=='HandPanel_L'..stage then
                object.position=origin+Vec3.new((stage-1)*12,14.7+(stage-1)*2.6,6.8)
            end
        end
    end
    return objects[name]
end}
PlayerSettings={}; LocalPlayer={isInVStump=false}
function pose(x,y,z)
    LocalPlayer.bodyPosition=origin+Vec3.new(x,y,z)
    LocalPlayer.leftHandPosition=origin+Vec3.new(x-.3,y,z)
    LocalPlayer.rightHandPosition=origin+Vec3.new(x+.3,y,z)
end
function setPlayerPosition(p,keep) teleports=teleports+1; LocalPlayer.bodyPosition=p end
function startVibration(a,b,c) vibrations=vibrations+1 end
function dataLoad() return {towerBest='corrupt'} end
function dataSave(t) saves=saves+1; saved=t end
pose(0,1,3.2)
'''

class Tower:
    def __init__(self):
        self.lua=LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute(SDK)
        self.lua.execute(SOURCE+'\nTowerRead=function() return stage,phase,peak,best,stopped end')
        self.g=self.lua.globals()
        self.tick()
    def tick(self,dt=.05):
        self.g.clock+=dt
        self.g.tick()
        assert not self.state()[4], list(self.g.logs.values())[-5:]
    def state(self): return self.g.TowerRead()
    def pose(self,x,y,z,dt=.05):
        self.g.pose(x,y,z); self.tick(dt)
    def start(self,stage=1):
        self.pose((stage-1)*12,1,5)
        assert self.state()[1]=='CLIMB'
    def climb(self,stage=1):
        self.start(stage)
        for step in range(1,21+(stage-1)*4):
            self.pose((stage-1)*12,.65*step,6)
        self.pose((stage-1)*12,14+(stage-1)*2.6,6)
        self.tick()
        assert self.state()[1]=='CLEAR'
    def touch(self,stage=1,hand='right'):
        center=self.g.origin+self.g.Vec3.new((stage-1)*12,14.7+(stage-1)*2.6,6.8)
        key=hand+'HandPosition'
        self.g.LocalPlayer[key]=center+self.g.Vec3.new(0,0,-.55)
        self.tick()
        self.g.LocalPlayer[key]=center+self.g.Vec3.new(0,0,-.05)
        self.tick()
    def logs(self,event): return [line for line in self.g.logs.values() if ' '+event+' ' in line]

class TowerSoloTests(unittest.TestCase):
    def test_three_towers_and_visible_panel_replay(self):
        t=Tower()
        self.assertFalse(t.g.objects.HandPanel_L1.visible)
        for stage in range(1,4):
            t.climb(stage)
            self.assertTrue(t.g.objects['HandPanel_L'+str(stage)].visible)
            t.touch(stage,'left' if stage==2 else 'right')
            self.assertEqual(t.state()[0], stage+1 if stage<3 else 1)
            self.assertEqual(t.state()[1],'WAIT')
        self.assertEqual(t.g.vibrations,6)
        self.assertEqual(len(t.logs('CLEAR')),3)
        self.assertEqual(len(t.logs('REPLAY')),1)

    def test_prestart_fall_and_incourse_failure_same_tower(self):
        t=Tower()
        t.pose(0,-4,4)
        self.assertEqual(t.g.teleports,1)
        t.start()
        for height in (2,3,4,5):t.pose(0,height,6)
        t.pose(0,1,6)
        self.assertEqual(t.g.teleports,2)
        self.assertEqual(t.state()[:2],(1,'WAIT'))
        self.assertTrue(t.logs('FAIL'))
        t.start()
        t.pose(7,1,5)
        self.assertEqual(t.g.teleports,3)
        t.start()

    def test_no_start_no_clear_and_goal_bounds(self):
        t=Tower()
        for height in range(2,15): t.pose(0,height,6)
        self.assertEqual(t.state()[1],'WAIT')
        t.pose(0,1,5)
        for height in range(2,15):t.pose(4,height,6)
        self.assertEqual(t.state()[1],'CLIMB')
        t.pose(1.6,14,6)
        t.tick()
        self.assertEqual(t.state()[1],'CLEAR')

    def test_missing_required_object_blocks_then_restores(self):
        t=Tower()
        t.g.missing.Step_04=True
        t.pose(0,1,5,2.1)
        self.assertEqual(t.state()[1],'WAIT')
        self.assertIn('Step_04',t.g.objects.TowerStatus.text)
        t.g.missing.Step_04=None
        t.tick(2.1)
        self.assertEqual(t.state()[1],'CLIMB')
        self.assertTrue(t.logs('OBJECT_MISSING'))
        self.assertTrue(t.logs('OBJECTS_READY'))

    def test_tracking_frame_gap_and_pose_jump_do_not_advance(self):
        t=Tower(); t.climb()
        center=t.g.objects.HandPanel_L1.position
        t.g.LocalPlayer.rightHandPosition=center+t.g.Vec3.new(0,0,-.55); t.tick()
        t.g.LocalPlayer.leftHandPosition=None; t.g.LocalPlayer.rightHandPosition=None; t.tick()
        t.g.LocalPlayer.rightHandPosition=center; t.tick()
        self.assertEqual(t.state()[0],1)
        t.g.LocalPlayer.rightHandPosition=center+t.g.Vec3.new(0,0,-.55);t.tick()
        t.g.LocalPlayer.rightHandPosition=center;t.tick(.8)
        self.assertEqual(t.state()[0],1)
        t.g.LocalPlayer.rightHandPosition=center+t.g.Vec3.new(0,0,-1.2);t.tick()
        t.g.LocalPlayer.rightHandPosition=center;t.tick()
        self.assertEqual(t.state()[0],1)
        t.touch()
        self.assertEqual(t.state()[0],2)
        self.assertTrue(t.logs('TRACKING_LOST'))
        self.assertTrue(t.logs('FRAME_GAP'))
        self.assertTrue(t.logs('INPUT_REJECT'))

    def test_panel_must_be_visible_and_physically_touched(self):
        t=Tower();t.start()
        t.touch()
        self.assertEqual(t.state()[0],1)
        t.climb()
        center=t.g.objects.HandPanel_L1.position
        t.g.LocalPlayer.rightHandPosition=center+t.g.Vec3.new(.5,0,-.3);t.tick()
        t.g.LocalPlayer.rightHandPosition=center+t.g.Vec3.new(.5,0,.1);t.tick()
        self.assertEqual(t.state()[0],1)
        t.touch();self.assertEqual(t.state()[0],2)

    def test_progress_stall_rate_limit_save_failure_and_error_stop(self):
        t=Tower();t.start()
        for _ in range(800):t.tick()
        self.assertGreaterEqual(len(t.logs('PROGRESS_STALLED')),1)
        self.assertLessEqual(len(t.logs('PROGRESS_STALLED')),3)
        t.lua.execute('function dataSave() error("disk unavailable") end')
        t.pose(0,2,6)
        self.assertTrue(t.logs('SAVE_FAILED'))
        t.lua.execute('function GameObject.findGameObject() error("SDK injected failure") end')
        t.g.clock+=2.1;t.g.tick();t.g.tick()
        self.assertTrue(t.state()[4])
        self.assertEqual(len(t.logs('RUNTIME_ERROR')),1)
        self.assertEqual(len(t.logs('RUN_STOPPED')),1)

if __name__=='__main__':unittest.main()
