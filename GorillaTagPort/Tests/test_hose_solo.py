"""Actual hand/body input against the complete solo CUSTOM script or packaged script."""
from pathlib import Path
import os
import unittest
from test_hose_multiplayer import MOCK, LuaRuntime

ROOT=Path(__file__).resolve().parents[1]
SOURCE=Path(os.environ.get('HOSE_TEST_SOURCE',str(ROOT/'Assets/Port/HoseCleanerSolo/HoseCleanerSolo.txt')))

class Solo:
    def __init__(self):
        self.lua=LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute(MOCK+'''
logs={}; print=function(text) table.insert(logs,tostring(text)) end
place(0,1,1); LocalPlayer.playerID=1
function rayCast(hand,direction)
 if obstructed then return nil end
 local nearest=nil
 for i=0,4 do
  local panel=objects['DirtTarget_'..i]
  if panel then
   local distance=panel.position.z-.2-hand.z
   local point=hand+direction*distance
   if distance>=0 and math.abs(point.x-panel.position.x)<=1 and math.abs(point.y-panel.position.y)<=1 and
      (not nearest or distance<nearest.distance) then nearest={object=panel,point=point,distance=distance} end
  end
 end
 return nearest
end
''')
        self.g=self.lua.globals()
        for name in ('PortOrigin','HoseCleanerStatus','HandPanel','HandPanelLabel','AimMarker'):
            self.g.create(name,0,0,0)
        for i in range(5): self.g.create(f'DirtTarget_{i}',-2.5 if i%2==0 else 2.5,1,12+i*8)
        self.t,self.water,self.dirt=self.lua.execute(SOURCE.read_text(encoding='utf-8-sig')+
            '\nreturn Trial,function() return water end,function() return dirt end')

    def step(self,n=1,gap=.02):
        for _ in range(n): self.g.clock+=gap; self.g.tick()
        assert not any('RUNTIME_ERROR' in text for text in self.logs()),self.logs()[-5:]
        text=self.g.objects.HoseCleanerStatus.text
        if text:
            assert len(text.splitlines())<=3,text
            assert all(line.isascii() and len(line)<=36 for line in text.splitlines()),text

    def logs(self): return list(self.g.logs.values())
    def body(self,x,y,z): self.g.LocalPlayer.bodyPosition=self.g.Vec3.new(x,y,z)
    def hand(self,x,y,z): self.g.LocalPlayer.rightHandPosition=self.g.Vec3.new(x,y,z)
    def start(self): self.body(0,1,4); self.step(2); assert self.t.state=='running'
    def spray(self,index,frames=30):
        x=-2.5 if index%2==0 else 2.5; z=12+index*8
        self.body(x,1,z-3)
        for i in range(frames): self.hand(x+(i%2)*.08,1,z-2); self.step()
    def clean(self,index):
        for _ in range(12):
            self.spray(index,20)
            if self.dirt()[index]==0: break
        assert self.dirt()[index]==0
        self.step(180)
    def swipe(self):
        p=self.g.objects.HandPanel.position
        self.hand(p.x,p.y,p.z-.5); self.step()
        self.hand(p.x,p.y,p.z+.35); self.step()

class HoseSoloTests(unittest.TestCase):
    def test_three_levels_and_replay(self):
        s=Solo(); s.start()
        for level in (1,2,3):
            self.assertEqual(s.t.level,level)
            self.assertFalse(s.g.objects.HandPanel.visible)
            s.body(0,1,51); s.step(); self.assertEqual(s.t.state,'running')
            for i in range(5): s.clean(i)
            self.assertEqual(s.t.score,5)
            s.spray(0,10); self.assertEqual(s.t.score,5)
            s.body(0,1,51); s.step(2)
            self.assertEqual(s.t.state,'clear')
            self.assertTrue(s.g.objects.HandPanel.visible)
            s.swipe(); self.assertEqual(s.t.state,'running')
            s.step(3); self.assertEqual(s.t.level,level%3+1)
        self.assertTrue(any(' REPLAY' in text for text in s.logs()))

    def test_missing_object_blocks_and_recovers(self):
        s=Solo(); s.g.objects.DirtTarget_3=None
        s.body(0,1,4); s.step(200)
        self.assertEqual(s.t.state,'ready')
        self.assertLess(sum('INPUT_BLOCKED' in text for text in s.logs()),3)
        s.g.create('DirtTarget_3',2.5,1,36); s.step(2)
        self.assertEqual(s.t.state,'running')

    def test_tracking_gap_and_jump_do_not_spray(self):
        s=Solo(); s.start(); s.spray(0,15)
        s.g.LocalPlayer.rightHandPosition=None; s.step(10)
        before=s.dirt()[0]
        s.hand(-2.5,1,10); s.step(); s.step(10)
        self.assertEqual(before,s.dirt()[0])
        s.hand(-2.4,1,10); s.step(gap=1)
        self.assertEqual(before,s.dirt()[0])
        s.hand(-2.5,1,9); s.step(); self.assertEqual(before,s.dirt()[0])
        self.assertTrue(any('HAND_JUMP' in text for text in s.logs()))

    def test_water_miss_range_stall_and_fall(self):
        s=Solo(); s.start(); s.g.obstructed=True
        s.spray(0,450)
        self.assertEqual(s.water(),0)
        self.assertEqual(s.t.score,0)
        s.step(200); self.assertEqual(s.water(),1)
        s.step(700)
        self.assertTrue(any('PROGRESS_STALLED' in text for text in s.logs()))
        self.assertTrue(any('SPRAY_REJECT' in text for text in s.logs()))
        s.body(0,-4,9); s.step(); self.assertEqual(s.t.state,'failed')
        s.body(0,1,4); s.step(2); self.assertEqual(s.t.state,'running')

    def test_fault_is_logged_once_and_stops(self):
        s=Solo(); s.start()
        s.t.update=s.lua.eval('function() error("injected hose failure") end')
        for _ in range(10): s.g.clock+=.02; s.g.tick()
        self.assertEqual(sum('RUNTIME_ERROR' in text for text in s.logs()),1)
        self.assertEqual(sum('RUN_STOPPED' in text for text in s.logs()),1)

if __name__=='__main__': unittest.main()
