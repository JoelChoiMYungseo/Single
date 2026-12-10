"""Two independent SDK VMs, actual body/hand input, no gameplay state injection."""
from pathlib import Path
import importlib.util
import math
import os
from zipfile import ZipFile
import json
import unittest

ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location('cart_network_fixture',ROOT/'Tests/test_cart_multiplayer.py')
fixture=importlib.util.module_from_spec(spec)
spec.loader.exec_module(fixture)
fixture.SOURCE='\n'.join((ROOT/'Assets/Port'/f).read_text(encoding='utf-8-sig') for f in ('HandHit.txt','MultiplayerCommon.txt','CartCoop/CartCoop.txt'))+'\nlocal Cart=Coop'
if os.environ.get('CART_COOP_PACKAGE'):
    with ZipFile(os.environ['CART_COOP_PACKAGE']) as archive:
        fixture.SOURCE=json.loads(archive.read('package.json'))['customGamemodeScript']+'\nlocal Cart=Coop'
fixture.MOCK+=r'''
function create(name,x,y,z)
 local o={position=Vec3.new(100+x,y,200+z),visible=true,collision=true,text=''}
 function o:setVisibility(v) self.visible=v end
 function o:setCollision(v) self.collision=v end
 function o:setText(t) self.text=t end
 function o:setColor(c) self.color=c end
 objects[name]=o
 return o
end
create('CartCoopStatus',0,2.5,5)
create('CartCoopRole_1',-4,10,9)
create('CartCoopRole_2',7,8,16)
create('CartCoopCargo',0,8,6)
for i=1,2 do
 create('CartCoopReady_'..i,0,9,7)
 create('CartCoopReadyLabel_'..i,0,9,7)
 create('CartCoopReplay_'..i,i==1 and -1.6 or 1.6,1.4,70)
 create('CartCoopReplayLabel_'..i,i==1 and -1.6 or 1.6,1.4,70)
end
for i=1,3 do
 local z=i*20
 local y=5-(z-35)*.13165
 create('CartCoopSwitch_'..i,5.2,y+.2,z-3)
 create('CartCoopBarrier_'..i,0,y,z)
end
'''

class Room(fixture.Room):
    def step(self,seconds=.02):
        for _ in range(round(seconds/.02)):
            # SDK replicates poses. The network module never sends them as events.
            for sender,(_,g,_,_) in self.clients.items():
                for side in ('leftHandPosition','rightHandPosition'):
                    p=g.LocalPlayer[side]
                    for receiver,(_,other,players,_) in self.clients.items():
                        if receiver!=sender and sender in players:
                            players[sender][side]=other.Vec3.new(p.x,p.y,p.z) if p else None
            super().step(.02)
            for _,g,_,_ in self.clients.values():
                for name in ('CartCoopStatus','CartCoopRole_1','CartCoopRole_2'):
                    text=g.objects[name].text
                    if text:
                        self.assert_text(text)

    @staticmethod
    def assert_text(text):
        assert len(text.split('\n'))<=3,text
        assert all(len(line)<=36 and line.isascii() for line in text.split('\n')),text

    def view(self,identifier=None):
        identifier=identifier or min(self.clients)
        return self.clients[identifier][3].state

    def slot_id(self,slot):
        state=self.view()
        return int(state.id1 if slot==1 else state.id2)

    def driver(self):
        return self.slot_id(1 if self.view().stage%2 else 2)

    def opener(self):
        return self.slot_id(2 if self.view().stage%2 else 1)

    def swipe(self,identifier,name):
        _,g,_,_=self.clients[identifier]
        panel=g.objects[name].position
        g.LocalPlayer.rightHandPosition=g.Vec3.new(panel.x,panel.y,panel.z-.45)
        self.step(.04)
        g.LocalPlayer.rightHandPosition=g.Vec3.new(panel.x,panel.y,panel.z+.35)
        self.step(.04)
        self.step(.6)

    def join(self):
        self.step(6)
        assert self.view().phase==1,[self.view(i).phase for i in self.clients]

    def ready_pair(self):
        self.step(1)
        for slot in (1,2): self.swipe(self.slot_id(slot),'CartCoopReady_'+str(slot))
        self.step(1)
        assert self.view().phase==2

    def move_path(self,identifier,target,seconds=.8):
        start=self.world[identifier]
        token=self.view().token
        for k in range(1,round(seconds/.02)+1):
            t=k/round(seconds/.02)
            self.world[identifier]=tuple(a+(b-a)*t for a,b in zip(start,(100+target[0],target[1],200+target[2])))
            self.step(.02)
            if self.view().token!=token:
                break

    def open_route(self):
        identifier=self.opener()
        stage=int(self.view().stage)
        z=stage*20-4
        self.move_path(identifier,(5.2,5-(z-35)*.13165,z))
        self.swipe(identifier,'CartCoopSwitch_'+str(stage))
        assert self.view().open>0

    def carry(self):
        stage=int(self.view().stage)
        z=stage*20
        self.move_path(self.driver(),(-1.4 if stage%2 else 1.4,5-(z-35)*.13165,z),3)
        self.step(2)
        if stage==3:
            assert self.view().passed==1 and self.view().done==2
            self.move_path(self.driver(),(0,1.2,68.5),2)
            assert self.view().phase==2  # both people must reach the dock
            self.move_path(self.opener(),(5.2,1.2,68.5),2)
            self.step(2)
        assert self.view().done==stage

    def consistent(self):
        self.step(3)
        fields=('phase','stage','done','id1','id2','token','ready1','ready2')
        expected=tuple(self.view()[k] for k in fields)
        assert all(tuple(self.view(i)[k] for k in fields)==expected for i in self.clients)


class CooperativeTests(unittest.TestCase):
    def test_two_people_roles_three_legs_and_replay(self):
        room=Room(2); room.join()
        self.assertEqual(room.view().done,0)
        room.swipe(room.slot_id(1),'CartCoopReady_1')
        self.assertEqual(room.view().phase,1)
        room.swipe(room.slot_id(2),'CartCoopReady_2'); room.step(1)
        drivers=[]
        for stage in (1,2,3):
            if stage>1: room.ready_pair()
            drivers.append(room.driver())
            room.open_route()
            self.assertEqual(room.view().done,stage-1) # opener alone cannot deliver
            room.carry()
            room.consistent()
        self.assertEqual(drivers,[1,2,1])
        self.assertEqual(room.view().phase,3)
        self.assertEqual(room.view(2).phase,3)
        room.swipe(room.slot_id(1),'CartCoopReplay_1')
        self.assertEqual(room.view().phase,3)
        room.swipe(room.slot_id(2),'CartCoopReplay_2'); room.step(3)
        self.assertEqual(room.view().phase,1)
        self.assertEqual(room.view().done,0)
        self.assertEqual(room.view().stage,1)

    def test_solo_driver_and_no_opener_cannot_finish(self):
        solo=Room(1); solo.step(8)
        self.assertEqual(solo.view().phase,0)
        self.assertEqual(solo.view().done,0)
        room=Room(2); room.join(); room.ready_pair()
        z=20
        room.move_path(room.driver(),(-1.4,5-(z-35)*.13165,z))
        room.step(2)
        self.assertEqual(room.view().done,0)
        self.assertEqual(room.view().open,0)
        self.assertTrue(any('GATE_BLOCKED' in line for _,line in room.clients[1][1].logLines.items()))

    def test_fall_timeout_and_partner_return_keep_checkpoint(self):
        room=Room(2); room.join(); room.ready_pair(); room.open_route(); room.carry()
        room.ready_pair()
        room.move(room.driver(),0,-4,25); room.step(.6)
        self.assertEqual(room.view().phase,5)
        self.assertTrue(all(position[1]>0 for position in room.world.values()))
        room.step(3.4)
        self.assertEqual(room.view().phase,1)
        self.assertEqual(room.view().done,1)
        room.ready_pair(); room.step(79)
        self.assertEqual(room.view().phase,1)
        self.assertEqual(room.view().done,1)
        room.lobby.add(1); room.step(3)
        self.assertEqual(room.view(2).phase,4)
        self.assertEqual(room.view(2).done,1)
        room.move(1,0,1.2,3); room.lobby.remove(1); room.step(8)
        room.consistent()
        self.assertEqual(room.view().phase,1)
        self.assertEqual(room.view().done,1)

    def test_authority_departure_and_fresh_lower_id_partner(self):
        room=Room((2,3)); room.join(); room.ready_pair(); room.open_route(); room.carry()
        self.assertEqual(room.view(3).done,1)
        del room.clients[2]; del room.world[2]
        room.step(4)
        self.assertEqual(room.view(3).phase,4)
        self.assertEqual(room.view(3).done,1)
        room.world[1]=(100,1.2,203); room.add(1)
        room.step(9); room.consistent()
        self.assertEqual(room.view().done,1)
        self.assertEqual(room.view().phase,1)
        room.ready_pair(); room.open_route(); room.carry()
        self.assertEqual(room.view().done,2)

    def test_duplicates_loss_tracking_and_old_intent(self):
        room=Room(2); room.duplicate=True; room.reverse=True
        room.join(); room.ready_pair(); room.open_route(); room.carry()
        self.assertEqual(room.view().done,1)
        old=[r for r in room.history if r[2][5]==3]
        room.drop=True; room.step(1); room.drop=False; room.consistent()
        for sender,tag,packet in [(s,'CartCoopNet',p) for _,s,p in old]:
            for identifier,client in room.clients.items():
                if sender!=identifier:
                    lua,g,_,_=client
                    g.onEvent(tag,lua.table_from([room.decode(v,client) for v in packet]))
        self.assertEqual(room.view().done,1)
        self.assertEqual(room.view().stage,2)
        for identifier,(_,g,_,_) in room.clients.items():
            g.LocalPlayer.leftHandPosition=None; g.LocalPlayer.rightHandPosition=None
        room.step(.4)
        self.assertEqual(room.view().phase,1)
        self.assertTrue(any('TRACKING_LOST' in v for _,v in room.clients[1][1].logLines.items()))
        for sender in room.clients:
            times=[t for t,i,p in room.history if i==sender]
            self.assertTrue(all(sum(t-1<other<=t for other in times)<=14 for t in times))

if __name__=='__main__': unittest.main()
