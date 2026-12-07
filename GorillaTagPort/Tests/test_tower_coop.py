"""Two isolated SDK VMs. Every cooperative action comes from body/hand inputs."""
from pathlib import Path
from zipfile import ZipFile
import json
import os
import sys
import unittest
ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT.parent/'.codex/test-deps'))
from lupa import LuaRuntime
SOURCE='\n'.join((ROOT/'Assets/Port'/p).read_text(encoding='utf-8-sig') for p in ('MultiplayerCommon.txt','TowerCoop/TowerCoop.txt'))
if os.environ.get('TOWER_COOP_ZIP'):
    with ZipFile(os.environ['TOWER_COOP_ZIP']) as z: SOURCE=json.loads(z.read('package.json'))['customGamemodeScript']
SDK='''
local mt={};mt.__index=mt
Vec3={new=function(x,y,z) return setmetatable({x=x,y=y,z=z},mt) end}
function mt.__add(a,b)return Vec3.new(a.x+b.x,a.y+b.y,a.z+b.z)end
function mt.__sub(a,b)return Vec3.new(a.x-b.x,a.y-b.y,a.z-b.z)end
function mt.__mul(a,b)return Vec3.new(a.x*b,a.y*b,a.z*b)end
function mt:length()return math.sqrt(self.x*self.x+self.y*self.y+self.z*self.z)end
clock=0;os.clock=function()return clock end
sdkPlayers={};Players={};PlayerSettings={};objects={};missing={}
function sdkPose(id,x,y,z,lobby,lx,ly,lz,rx,ry,rz)
 local p=sdkPlayers[id]
 if not p then p={playerID=id,playerName='PLAYER '..id};sdkPlayers[id]=p end
 p.bodyPosition=Vec3.new(x,y,z);p.isInVStump=lobby
 p.leftHandPosition=lx and Vec3.new(lx,ly,lz) or nil
 p.rightHandPosition=rx and Vec3.new(rx,ry,rz) or nil
end
GameObject={findGameObject=function(name)
 if missing[name] then return nil end
 if not objects[name] then
  local o={position=Vec3.new(0,0,0),visible=true,collision=true}
  function o:setText(text)
   local n=0
   for line in (text..'\\n'):gmatch('(.-)\\n') do
    n=n+1;assert(#line<=36,text);assert(not line:find('[^ -~]'),text)
   end
   assert(n<=3,text);self.text=text
  end
  function o:setVisibility(value)self.visible=value end
  function o:setCollision(value)self.collision=value end
  for stage=1,3 do
   local x=(stage-1)*12;local y=13.5+(stage-1)*2.6
   if name=='HoldPanel_L'..stage then o.position=Vec3.new(x-2.4,1.25,4.5)end
   if name=='LockPanel_L'..stage then o.position=Vec3.new(x,y+1.2,6.8)end
   if name=='NextA_L'..stage then o.position=Vec3.new(x-1,y+1.2,6.8)end
   if name=='NextB_L'..stage then o.position=Vec3.new(x+1,y+1.2,6.8)end
  end
  objects[name]=o
 end
 return objects[name]
end}
function setPlayerPosition(p,keep)teleport(p.x,p.y,p.z)end
'''
class Room:
    def __init__(self,ids=(1,2)):
        self.time=0.;self.clients={};self.poses={};self.queue=[];self.sent=[]
        self.delay=0.;self.reorder=False;self.drop_rows=False;self.drop_signals=False
        for i in ids:self.add(i)
    def add(self,i):
        lua=LuaRuntime(unpack_returned_tuples=True);logs=[]
        self.clients[i]=(lua,logs);lua.execute(SDK)
        lua.globals().print=lambda value:logs.append(str(value))
        lua.globals().emitEvent=lambda tag,data:self.emit(i,tag,data)
        lua.globals().teleport=lambda x,y,z:self.place(i,x,y,z)
        self.poses[i]=[0,1.2,4.2,False,-.3,1.2,4.2,.3,1.2,4.2]
        self.refresh();lua.globals().LocalPlayer=lua.globals().sdkPlayers[i]
        lua.execute(SOURCE+'\nCoopRead=function()return state end;CoopNet=net')
    def refresh(self):
        for lua,_ in self.clients.values():
            roster=lua.table()
            for slot,(i,p) in enumerate(sorted(self.poses.items()),1):
                lua.globals().sdkPose(i,*p);roster[slot]=lua.globals().sdkPlayers[i]
            lua.globals().Players=roster
    def place(self,i,x,y,z,lobby=False):
        self.poses[i]=[x,y,z,lobby,x-.3,y,z,x+.3,y,z];self.refresh()
    def hand(self,i,x,y,z):
        self.poses[i][7:10]=[x,y,z];self.refresh()
    def untrack(self,i):
        self.poses[i][4:10]=[None]*6;self.refresh()
    def remove(self,i):
        del self.poses[i];del self.clients[i];self.refresh()
    @staticmethod
    def encode(v):
        if isinstance(v,(int,float)):return v
        if v['playerID'] is not None:return ('player',v['playerID'])
        if v['x'] is not None:return ('vec',v['x'],v['y'],v['z'])
        raise AssertionError('unsupported SDK wire value')
    def emit(self,i,tag,data):
        assert tag=='TowerCoopNet' and len(data)==10
        payload=tuple(self.encode(data[n]) for n in range(1,11))
        assert all(not isinstance(v,tuple) or v[0]!='player' for v in payload[7:])
        self.sent.append((self.time,i,tag,payload))
        if self.drop_rows and payload[5]==1:return
        if self.drop_signals and payload[5]==5:return
        extra=.22 if self.reorder and payload[5]==0 else 0
        for peer in self.clients:
            if peer!=i:self.queue.append((self.time+self.delay+extra,peer,tag,payload))
    def deliver(self):
        due=[p for p in self.queue if p[0]<=self.time]
        self.queue=[p for p in self.queue if p[0]>self.time]
        for _,i,tag,payload in due:
            if i not in self.clients:continue
            lua=self.clients[i][0];values=[]
            for v in payload:
                if isinstance(v,tuple):
                    v=lua.globals().sdkPlayers[v[1]] if v[0]=='player' else lua.globals().Vec3.new(*v[1:])
                values.append(v)
            lua.globals().onEvent(tag,lua.table_from(values))
    def advance(self,seconds):
        for _ in range(round(seconds/.05)):
            self.time+=.05;self.deliver()
            for lua,_ in list(self.clients.values()):
                lua.globals().clock=self.time;lua.globals().tick()
            self.deliver()
        for _,logs in self.clients.values():
            assert not any('RUNTIME_ERROR' in s for s in logs),logs[-8:]
    def state(self,i=None):return self.clients[i or min(self.clients)][0].globals().CoopRead()
    def wait(self,predicate,timeout=15):
        for _ in range(round(timeout/.1)):
            if predicate():return
            self.advance(.1)
        raise AssertionError('room condition timed out '+str(self.durable()))
    def durable(self,i=None):
        s=self.state(i);return tuple(s[k] for k in ('stage','phase','revision','a','b','holder','serial','open','latch'))
    def converge(self):
        self.advance(1.5)
        assert len({self.durable(i) for i in self.clients})==1,[self.durable(i) for i in self.clients]
    def begin(self):
        self.wait(lambda:self.state().phase==2);self.converge()
    def hold(self):
        s=self.state();i=s.a if s.holder==1 else s.b;x=(s.stage-1)*12
        self.place(i,x-2.4,1.2,4.1);self.hand(i,x-2.4,1.25,4.45)
        self.advance(.9);assert self.state().open==1
        return i
    def climb(self,i):
        s=self.state();x=(s.stage-1)*12
        for step in range(2,21+(s.stage-1)*4):
            self.place(i,x,step*.65,6);self.advance(.05)
        self.place(i,x,14.2+(s.stage-1)*2.6,6.2);self.advance(.1)
    def secure(self):
        s=self.state();i=s.b if s.holder==1 else s.a
        self.climb(i);s=self.state();x=(s.stage-1)*12;y=14.7+(s.stage-1)*2.6
        self.hand(i,x,y,6.75);self.advance(.8)
        assert self.state().phase==3,self.durable()
        return i
    def reunite(self):
        s=self.state();i=s.a if s.holder==1 else s.b
        self.climb(i);self.advance(.8)
        assert self.state().phase in (4,6),self.durable()
        self.converge()
    def confirm(self):
        s=self.state();x=(s.stage-1)*12;y=14.7+(s.stage-1)*2.6
        for i,dx in ((s.a,-1),(s.b,1)):
            self.place(i,x+dx,y-.5,6.2);self.hand(i,x+dx,y,6.75)
        self.advance(.7)
        self.wait(lambda:self.state().phase==2);self.converge()
    def budget(self):
        for i in {p[1] for p in self.sent}:
            times=[p[0] for p in self.sent if p[1]==i]
            assert all(sum(t<=x<t+1 for x in times)<=14 for t in times)

class TowerCoopTests(unittest.TestCase):
    def test_two_people_three_towers_roles_and_joint_replay(self):
        r=Room();r.begin();previous=r.state().holder
        for stage in range(1,4):
            self.assertEqual(r.state().stage,stage)
            holder=r.hold();r.secure()
            self.assertEqual(r.state().latch,1)
            # Removing the holding hand after the other player's lock is safe.
            r.untrack(holder);r.advance(.8);self.assertEqual(r.state().phase,3)
            r.reunite();r.confirm()
            self.assertNotEqual(r.state().holder,previous);previous=r.state().holder
        self.assertEqual(r.state().stage,1)
        self.assertTrue(any('COOP_COMPLETE' in s for _,logs in r.clients.values() for s in logs))
        r.budget()
    def test_one_person_and_unassigned_holder_cannot_complete(self):
        r=Room((1,));r.advance(3)
        for y in (1,4,8,14):r.place(1,0,y,6);r.advance(.1)
        self.assertEqual(r.state().phase,0);self.assertEqual(r.state().latch,0)
        r.place(1,0,1.2,4.2);r.add(2);r.begin()
        # The climber's touching the blue panel does not open its own route.
        r.place(2,-2.4,1.2,4.1);r.hand(2,-2.4,1.25,4.45);r.advance(1)
        self.assertEqual(r.state().open,0)
        r.place(2,0,4,6);r.advance(.2)
        self.assertGreater(r.state().failures,0)
        self.assertNotIn(r.state().phase,(4,6))
    def test_release_failure_checkpoint_and_tracking_recovery(self):
        r=Room();r.begin();holder=r.hold();s=r.state();climber=s.b if s.holder==1 else s.a
        r.place(climber,0,5,6);r.advance(.2);serial=r.state().serial
        r.untrack(holder);r.advance(1.5)
        self.assertGreater(r.state().serial,serial);self.assertEqual(r.state().latch,0)
        self.assertLess(r.poses[climber][1],2)
        r.wait(lambda:r.state().phase==2);r.hold();r.secure();r.reunite();r.converge()
    def test_partner_exit_pause_rejoin_and_authority_migration(self):
        r=Room();r.begin();r.hold();r.secure();stage=r.state().stage
        r.remove(1);r.advance(3)
        self.assertEqual(r.state().phase,5);self.assertEqual(r.state().latch,0)
        r.add(3);r.wait(lambda:r.state().phase==2);r.converge()
        self.assertEqual(r.state().stage,stage)
        r.hold();r.secure();r.reunite();r.converge()
        # Both roles now exist, even though the holder/authority was replaced.
        self.assertEqual({r.state().a,r.state().b},{2,3})
    def test_one_confirmation_and_far_hands_are_rejected(self):
        r=Room();r.begin();r.hold();r.secure();r.reunite()
        s=r.state();serial=s.serial
        r.hand(s.a,-1,14.7,6.75);r.advance(1)
        self.assertEqual(r.state().serial,serial)
        # B's body at the base cannot confirm with a remote stretched hand.
        r.place(s.b,0,1.2,4.2);r.hand(s.b,1,14.7,6.75);r.advance(.7)
        self.assertEqual(r.state().serial,serial)
        r.climb(s.b);r.confirm()
    def test_late_lower_id_and_network_loss_duplication_stale_state(self):
        r=Room((2,3));r.delay=.1;r.reorder=True;r.begin();r.hold()
        old=next(p for p in r.sent if p[3][5]==2)
        r.drop_rows=True;r.drop_signals=True;r.advance(1);r.drop_rows=False;r.drop_signals=False
        r.converge();r.secure();r.converge()
        for _ in range(3):r.queue.append((r.time,3,old[2],old[3]))
        r.advance(.2);self.assertEqual(r.state(3).latch,1)
        r.add(1);r.advance(6);r.converge()
        self.assertEqual(r.state(1).latch,1)
        self.assertNotIn(1,{r.state().a,r.state().b})
        r.budget()

if __name__=='__main__':unittest.main()
