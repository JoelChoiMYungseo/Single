"""Two independent production VMs. Successful play changes SDK poses only."""
from pathlib import Path
import importlib.util
import unittest

ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location('squishy_sdk',ROOT/'Tests/test_squishy_multiplayer.py')
sdk=importlib.util.module_from_spec(spec);spec.loader.exec_module(sdk)
FRAGMENTS=['HandHit.txt','MultiplayerCommon.txt','SquishyCoop/FriendModel.txt','SquishyCoop/Game.txt']
sdk.SOURCE='\n'.join((ROOT/'Assets/Port'/name).read_text(encoding='utf-8-sig') for name in FRAGMENTS)
sdk.SOURCE=sdk.SOURCE.replace('local build = "1.3.1-qa"','local build = "2.0.0-coop-qa"')
sdk.EXPOSE='\nreturn {model=function() return friend end,coop=Coop,net=net,snapshot=rows,apply=apply}\n'
sdk.MOCK+='''
Quat={new=function(x,y,z,w) return {x=x,y=y,z=z,w=w} end}
function setPlayerPosition(position,keepVelocity) LocalPlayer.bodyPosition=position end
for i=1,2 do
 create('SquishyReady_'..i,i==1 and -1.3 or 1.3,.02,4)
 create('SquishyPanel_'..i,i==1 and -1.3 or 1.3,1.1,4)
 create('SquishyRole_'..i,i==1 and -1.3 or 1.3,.55,3.965)
end
create('SquishyShield',0,1.4,9)
for _,object in pairs(objects) do function object:setColor(value) self.color=value end end
'''

class Room(sdk.Room):
    def state(self): return self.clients[0].api.coop

    def ready(self):
        state=self.state()
        for i in (1,2):
            if state.duo[i]>0:
                self.pose(int(state.duo[i]),'bodyPosition',(-1.3 if i==1 else 1.3,1.2,4))
        self.step(3)

    def start(self):
        self.step(4)
        self.ready()
        assert self.state().phase==1
        self.step(1)
        self.move_team(7)

    def move_team(self,z):
        state=self.state()
        for i in (1,2):
            actor=int(state.duo[i])
            if actor:
                self.pose(actor,'bodyPosition',(-.6 if i==1 else .6,1.2,z))
                self.pose(actor,'rightHandPosition',(-.8 if i==1 else .8,1,z))
                self.pose(actor,'leftHandPosition',(-1 if i==1 else 1,1,z))

    def roles(self):
        s=self.state();carrier=2 if s.level==2 else 1
        return int(s.duo[carrier]),int(s.duo[3-carrier])

    def pick(self):
        carrier,_=self.roles()
        p=self.clients[0].model.position
        self.pose(carrier,'rightHandPosition',(p.x,p.y,p.z))
        self.step(.4)
        assert self.clients[0].model.ownerID==carrier

    def charge(self):
        _,partner=self.roles();p=self.clients[0].model.position
        self.pose(partner,'leftHandPosition',(p.x-.155,p.y+.0075,p.z-.245))
        self.step(.1)
        self.pose(partner,'leftHandPosition',(p.x-.655,p.y+.0075,p.z-.245))
        self.step(.1)
        assert self.clients[0].model.buff>11
        assert self.clients[0].model.bufferID==partner

    def throw(self,inside=True):
        carrier,_=self.roles()
        target=10 if inside else 7
        # Walk together at 1m/s with both tracked hands, then make a measured flick.
        start=self.clients[0].model.position.z
        for _ in range(round((target-start)/.02)):
            for client_id in self.state().duo.values():
                for field in ('bodyPosition','leftHandPosition','rightHandPosition'):
                    p=self.clients[0].g.people[int(client_id)][field]
                    self.pose(int(client_id),field,(p.x,p.y,p.z+.02))
            self.step(.02)
        assert self.clients[0].model.mode==1
        speed=6 if inside else 2
        self.pose(carrier,'rightHandPosition',(0,1,target+speed*.02));self.step(.02)
        assert self.clients[0].model.mode==2

    def win(self):
        self.move_team(7);self.pick();self.charge();self.throw();self.step(38)
        assert self.state().phase in (2,3)
        self.agree('mode','ownerID','landing')
        for peer in self.clients:
            assert peer.api.coop.mask==0
            assert peer.api.coop.phase==self.state().phase

    def events(self,event):
        return [c.g.logs[i] for c in self.clients for i in range(1,len(c.g.logs)+1) if event in c.g.logs[i]]


class CooperativeTests(unittest.TestCase):
    def test_missing_origin_logs_once_and_heartbeat_preserves_fault(self):
        room=Room(2)
        # Inject a missing SDK scene object before first tick, not game state.
        for peer in room.clients:
            peer.g.objects.PortOrigin=None
        room.step(16)
        for peer in room.clients:
            messages=[peer.g.logs[i] for i in range(1,len(peer.g.logs)+1)]
            self.assertEqual(sum('OBJECT_MISSING PortOrigin' in line for line in messages),1)
            self.assertTrue(any('HEARTBEAT' in line and 'fault=PortOrigin' in line for line in messages))
            self.assertEqual(peer.api.coop.phase,0)
            self.assertEqual(peer.model.ownerID,0)
            self.assertIn('PortOrigin',peer.g.objects.SquishyStatus.text)
        room.step(16)
        self.assertEqual(len(room.events('OBJECT_MISSING PortOrigin')),2)

    def test_actual_two_player_three_round_role_swap_and_joint_replay(self):
        room=Room(2);room.start()
        initial=tuple(room.state().duo.values())
        for level in (1,2,3):
            self.assertEqual(room.state().level,level)
            carrier,partner=room.roles()
            self.assertEqual(carrier,initial[1 if level==2 else 0])
            room.win()
            old_round=room.clients[0].api.net.round
            # One participant alone cannot approve the next round/replay.
            room.pose(carrier,'bodyPosition',(-1.3 if carrier==initial[0] else 1.3,1.2,4))
            room.step(2)
            self.assertEqual(room.clients[0].api.net.round,old_round)
            room.ready()
            self.assertEqual(room.state().phase,1)
            self.assertEqual(room.state().level,level%3+1)
        self.assertEqual(len(room.events('COOP_DEPLOYED')),3)
        room.budget()

    def test_partner_required_wrong_role_and_self_charge_rejected(self):
        solo=Room(1);solo.step(5)
        solo.pose(1,'bodyPosition',(-1.3,1.2,4));solo.step(3)
        self.assertEqual(solo.state().phase,0)
        self.assertIn('PARTNER NEEDED',solo.clients[0].g.objects.SquishyStatus.text)
        room=Room(2);room.start();carrier,partner=room.roles()
        room.pose(partner,'rightHandPosition',(0,1,7));room.step(.4)
        self.assertEqual(room.clients[0].model.ownerID,0)
        room.pick()
        room.pose(carrier,'leftHandPosition',(-.155,1.0075,6.755));room.step(.1)
        room.pose(carrier,'leftHandPosition',(-.655,1.0075,6.755));room.step(.1)
        self.assertEqual(room.clients[0].model.buff,0)
        room.pose(carrier,'rightHandPosition',(0,1,7.12));room.step(.02)
        self.assertEqual(room.clients[0].model.mode,1)
        self.assertEqual(room.state().combat,0)
        self.assertTrue(room.events('ROLE_REJECT'))
        self.assertTrue(room.events('SELF_BUFF_REJECT'))

    def test_missed_throw_tracking_and_checkpoint_retry(self):
        room=Room(2);room.start();room.pick();room.charge();room.throw(False)
        carrier,_=room.roles();room.pose(carrier,'rightHandPosition',(-.8,1,7));room.step(2)
        self.assertEqual(room.state().combat,0)
        self.assertEqual(room.clients[0].model.position.z,7)
        self.assertTrue(room.events('DEPLOY_REJECT'))
        room.move_team(7);room.pick()
        carrier,_=room.roles();room.pose(carrier,'rightHandPosition',None);room.step(2)
        self.assertEqual(room.clients[0].model.ownerID,0)
        room.pose(carrier,'bodyPosition',(0,-4,7));room.step(.1)
        self.assertTrue(room.events('CHECKPOINT_RETRY'))
        room.step(3);self.assertEqual(room.state().phase,1)

    def test_pause_replacement_and_authority_handoff(self):
        room=Room(2);room.start();room.pick();room.charge();room.step(3)
        level=room.state().level
        room.leave(1);room.step(4)
        self.assertTrue(room.state().paused)
        before=room.state().elapsed;room.step(2);self.assertEqual(room.state().elapsed,before)
        room.join(3);room.step(6)
        self.assertFalse(room.state().paused)
        self.assertEqual(room.state().level,level)
        room.win();room.budget()

    def test_duplicate_delayed_dropped_and_lobby_return(self):
        room=Room(2);room.delay=.12;room.duplicate=True;room.reorder=True
        room.start();room.pick();room.charge()
        room.drop_next_signal=True;room.drop_next_row=True
        room.throw();room.step(38)
        self.assertEqual(room.state().phase,2)
        for client in room.clients:client.g.people[2].isInVStump=True
        room.step(3);self.assertTrue(room.state().paused)
        for client in room.clients:client.g.people[2].isInVStump=False
        room.step(6);self.assertFalse(room.state().paused)
        self.assertEqual(room.state().phase,2)
        room.ready();self.assertEqual(room.state().level,2)
        room.budget()

if __name__=='__main__':unittest.main(verbosity=2)
