"""Independent SDK VMs exercise the shipped two-role rules through actual poses."""
from pathlib import Path
import os
import unittest
from test_hose_multiplayer import MOCK, SDK, LuaRuntime, Client as WireClient, Room as WireRoom

ROOT=Path(__file__).resolve().parents[1]
def compose():
    override=os.environ.get('HOSE_COOP_TEST_SOURCE')
    if override:return Path(override).read_text(encoding='utf-8-sig')
    return '\n'.join((ROOT/'Assets/Port'/p).read_text(encoding='utf-8-sig') for p in
        ('HandHit.txt','MultiplayerCommon.txt','HoseCleanerCoop/HoseCleanerCoop.txt'))

class Client(WireClient):
    def __init__(self,actor):
        self.actor=actor; self.lua=LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute(MOCK+SDK);self.g=self.lua.globals();self.g.LocalPlayer=self.g.peers[actor]
        self.outbox=[]; self.sent=[]; self.g.emitEvent=self.emit
        for name in ('PortOrigin','HoseCleanerStatus','AimMarker'):self.g.create(name,0,0,0)
        for i in range(5):
            self.g.create(f'DirtTarget_{i}',-2.5 if i%2==0 else 2.5,1,12+8*i)
            self.g.create(f'HosePump_{i}',1.8 if i%2==0 else -1.8,1.1,10+8*i)
            self.g.create(f'HoseStationStatus_{i}',0,2.55,9+8*i)
        for i in (1,2):
            self.g.create(f'HoseReady_{i}',-1.5 if i==1 else 1.5,1.2,4)
            self.g.create(f'HoseNext_{i}',-1.2 if i==1 else 1.2,1.2,50)
            self.g.create(f'HoseNextLabel_{i}',-1.2 if i==1 else 1.2,1.2,49.91)
        self.api=self.lua.execute(compose()+'\nreturn {state=function() return s end,net=net}')
        self.net=self.api.net
        self.g.LocalPlayer.bodyPosition=self.g.Vec3.new(-1.5 if actor==1 else 1.5,1,4)

    @property
    def state(self):return self.api.state()
    def emit(self,tag,data):
        assert tag=='HoseCleanerDuo' and len(data)==10
        values=[]
        for i in range(1,11):
            value=data[i]
            if isinstance(value,(int,float)):values.append(value)
            elif value.playerID is not None:values.append(('player',int(value.playerID)))
            else: values.append(('vec',value.x,value.y,value.z))
        self.outbox.append((tag,values));self.sent.append(float(self.g.clock))
    def view(self):
        s=self.state
        return (self.net.round,s.phase,s.level,s.index,s.paused,s.mask,s.checkpoint,
            s.duo[1],s.duo[2],round(s.water,5),round(s.pressure,5),tuple(round(s.dirt[i],5) for i in range(1,6)))
    def step(self):
        super().step()
        text=self.g.objects.HoseCleanerStatus.text
        if text:
            assert len(text.splitlines())<=3,text
            assert all(len(line)<=36 and line.isascii() for line in text.splitlines()),text

class Room(WireRoom):
    def __init__(self,actors=(1,2)):
        self.clients=[Client(i) for i in actors];self.history=[];self.pending=[];self.frame=0
        self.delay=0;self.duplicate=False;self.drop=False;self.spraying={};self.roster()
    def owner(self):return next(c for c in self.clients if c.net.isAuthority(c.net))
    def wait(self,predicate,limit=600):
        for _ in range(limit):
            if predicate():return
            self.step()
        raise AssertionError([c.view() for c in self.clients])
    def settle(self):
        self.spraying.clear();self.step(120)
        self.wait(lambda:all(c.view()==self.owner().view() for c in self.clients))
    def start(self):
        self.wait(lambda:all(c.net.ready and c.state.phase==1 and not c.state.paused for c in self.clients))
        self.step(40)
    def stations(self,pump_on=True):
        s=self.owner().state;idx=s.index-1
        pump_slot=(s.index+s.level)%2+1; pump=s.duo[pump_slot];cleaner=s.duo[3-pump_slot]
        x=-2.5 if idx%2==0 else 2.5;px=1.8 if idx%2==0 else -1.8;z=12+idx*8
        self.pose(pump,(px,1,z-2.5),(px,1.1,z-2) if pump_on else (0,1,z-5))
        self.pose(cleaner,(x,1,z-3),(x,1,z-2))
        self.spraying.clear()
        return pump,cleaner,(x,1,z-2)
    def clean_plate(self):
        index=self.owner().state.index
        _,cleaner,hand=self.stations()
        self.step(140) # Hold supply, rest the spray hand and refill the shared reservoir.
        self.spraying[cleaner]=hand
        self.wait(lambda:self.owner().state.index==index+1)
        self.spraying.clear()
        self.wait(lambda:all(c.state.index==index+1 for c in self.clients))
    def swipe(self,actor):
        s=self.owner().state;slot=1 if s.duo[1]==actor else 2;x=-1.2 if slot==1 else 1.2
        self.pose(actor,(x,1,51),(x,1.2,49.5));self.step(2)
        self.pose(actor,(x,1,51),(x,1.2,50.35));self.step(2)

class CoopTests(unittest.TestCase):
    def test_full_three_levels_replay_via_two_inputs(self):
        r=Room();r.delay=3;r.duplicate=True;r.start()
        for level in (1,2,3):
            self.assertEqual(r.owner().state.level,level)
            for _ in range(5):r.clean_plate()
            ids=[r.owner().state.duo[i] for i in (1,2)]
            r.pose(ids[0],(0,1,51),(0,1,48));r.step(40)
            self.assertEqual(r.owner().state.phase,1)
            r.pose(ids[1],(0,1,51),(0,1,48))
            r.wait(lambda:all(c.state.phase==2 for c in r.clients))
            r.swipe(ids[0]);r.step(60);self.assertEqual(r.owner().state.phase,2)
            r.drop=True;r.swipe(ids[1]);r.step(20);r.drop=False
            r.wait(lambda:all(c.state.phase==1 and c.state.level==level%3+1 for c in r.clients))
            r.step(40)
        logs=list(r.owner().g.logs.values())
        self.assertEqual(sum('PLATE_TEAM_CLEAN' in line for line in logs),15)
        self.assertTrue(any('TEAM_REPLAY' in line for line in logs))
        for c in r.clients:
            self.assertLessEqual(max(sum(t<=v<t+1 for v in c.sent) for t in c.sent),14)

    def test_partner_pump_tracking_and_checkpoint(self):
        r=Room();r.start();pump,cleaner,hand=r.stations(False)
        r.spraying[cleaner]=hand;r.step(180)
        self.assertEqual(r.owner().state.dirt[1],1)
        r.spraying.clear();r.clean_plate()
        self.assertEqual(r.owner().state.index,2)
        pump,cleaner,hand=r.stations()
        for c in r.clients:c.g.peers[pump].rightHandPosition=None;c.g.peers[pump].leftHandPosition=None
        r.spraying[cleaner]=hand;r.step(100)
        self.assertEqual(r.owner().state.dirt[2],1)
        r.spraying.clear();r.pose(cleaner,(0,-4,17),(0,1,16));r.step(2)
        self.assertEqual(r.owner().state.phase,3)
        r.wait(lambda:all(c.state.phase==1 and c.state.checkpoint>=2 for c in r.clients))
        self.assertEqual(r.owner().state.dirt[1],0)
        self.assertEqual(r.owner().state.dirt[2],1)

    def test_solo_late_join_pause_reconnect_and_authority(self):
        r=Room((1,));r.step(250)
        self.assertTrue(r.clients[0].state.paused)
        self.assertEqual(r.clients[0].state.phase,0)
        r.clients.append(Client(2));r.roster();r.start();r.clean_plate()
        old_owner=r.owner(); survivor=next(c for c in r.clients if c is not old_owner)
        old_traffic=[event for actor,event in r.history if actor==old_owner.actor][-18:]
        r.clients.remove(old_owner);r.roster();r.step(160)
        self.assertTrue(survivor.state.paused);self.assertEqual(survivor.state.index,2)
        r.clients.append(Client(3));r.roster()
        r.wait(lambda:all(c.net.ready and not c.state.paused and c.state.phase==1 for c in r.clients))
        for c in r.clients:
            for event in old_traffic:c.deliver(event)
        r.step(100);r.clean_plate()
        self.assertEqual(r.owner().state.index,3)
        r.settle()
        self.assertTrue(all(c.view()==r.owner().view() for c in r.clients))

    def test_missing_marker_loss_gap_and_fresh_owner(self):
        r=Room();a,b=r.clients
        a.g.objects.HosePump_0=None;r.step(220)
        self.assertEqual(a.state.phase,0)
        self.assertTrue(any('OBJECT_MISSING' in line for line in a.g.logs.values()))
        a.g.create('HosePump_0',1.8,1.1,10);r.start();r.clean_plate()
        pump,cleaner,hand=r.stations();r.step(80)
        # A long tracking gap and a large pose jump cannot manufacture spraying.
        actor=next(c for c in r.clients if c.actor==cleaner)
        actor.g.clock+=1;actor.g.LocalPlayer.rightHandPosition=actor.g.Vec3.new(*hand);actor.g.tick()
        r.step(15)
        self.assertEqual(r.owner().state.dirt[2],1)
        r.drop=True;r.step(80);r.drop=False;r.settle()
        # Drop one peer, then a fresh lower-ID client resumes a committed checkpoint.
        r.clients.remove(a);r.roster();r.step(160)
        fresh=Client(1);r.clients.append(fresh);r.roster()
        r.wait(lambda:all(c.net.ready and not c.state.paused for c in r.clients))
        r.step(80)
        self.assertTrue(fresh.net.isAuthority(fresh.net))
        self.assertEqual(fresh.state.index,2)
        r.clean_plate();r.settle()
        self.assertEqual(fresh.state.index,3)

    def test_replacement_without_empty_roster_tick_recovers_checkpoint(self):
        r=Room();r.start();r.clean_plate()
        _,cleaner,hand=r.stations();r.step(100);r.spraying[cleaner]=hand;r.step(35)
        self.assertLess(r.owner().state.dirt[2],1)
        checkpoint=r.owner().state.checkpoint
        # Replace the non-owner in one observed roster update, with no intermediate vacancy tick.
        other=next(c for c in r.clients if c is not r.owner())
        r.clients.remove(other);r.clients.append(Client(3));r.roster();r.spraying.clear()
        r.wait(lambda:all(c.state.checkpoint>checkpoint and not c.state.paused for c in r.clients))
        self.assertEqual(r.owner().state.index,2)
        self.assertEqual(r.owner().state.dirt[1],0)
        self.assertEqual(r.owner().state.dirt[2],1)

if __name__=='__main__':unittest.main()
