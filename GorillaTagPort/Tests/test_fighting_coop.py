"""Two independent VMs play Fighting cooperative encounters using SDK poses and visible plates."""
from pathlib import Path
import importlib.util
import json
import sys
import unittest
import os
ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location('fighting_transport',ROOT/'Tools/FightingTraining/test_multiplayer.py')
f=importlib.util.module_from_spec(spec);spec.loader.exec_module(f)

class Client(f.Client):
    def __init__(self,room,actor):
        self.room,self.actor=room,actor
        self.lua=f.LuaRuntime(unpack_returned_tuples=True);self.lua.execute(f.SDK)
        self.g=self.lua.globals();self.players={};self.g.emitEvent=self.emit
        for other in range(1,5):self.players[other]=self.lua.table(playerID=other,playerName=f'P{other}',isInVStump=False)
        self.g.LocalPlayer=self.players[actor];self.sync()
        self.lua.execute(room.source+'\n_test={network=net,state=function() return S end}\n')
        self.api=self.g._test
    def state(self):
        s=self.api.state()
        return tuple(int(x) for x in (s.phase,s.stage,s.hits,s.hp,s.ids[1],s.ids[2],s.defender,s.zone))

class Room(f.Room):
    def __init__(self,count=2):
        self.members=list(range(1,count+1));self.time=0;self.delay=.08;self.duplicates=True;self.reorder=True
        self.drop_rows=False;self.drop_signals=False;self.health_ceiling=None
        self.events=[];self.sent=[]
        self.poses={i:{'bodyPosition':(i*.3,1.2,4),'leftHandPosition':(i*.3-.2,1.2,4.3),
                       'rightHandPosition':(i*.3+.2,1.2,4.3)} for i in range(1,5)}
        if os.environ.get('FIGHTING_COOP_TEST_SOURCE'):
            self.source=Path(os.environ['FIGHTING_COOP_TEST_SOURCE']).read_text(encoding='utf-8-sig')
        else:
            port=ROOT/'Assets/Port'
            self.source='\n'.join([(port/'HandHit.txt').read_text(encoding='utf-8-sig'),'build="1.5.0-coop-qa"',
                (port/'MultiplayerCommon.txt').read_text(encoding='utf-8-sig'),
                (port/'FightingCoop/FightingCoop.txt').read_text(encoding='utf-8-sig')])
        self.clients={i:Client(self,i) for i in self.members}

    def run(self,seconds):
        super().run(seconds)
        for i in self.members:
            text=self.clients[i].g.objects.FightingStatus.text
            lines=text.split('\n')
            assert len(lines)<=3 and all(len(line)<=36 and line.isascii() for line in lines),lines

    def authority(self):return self.clients[min(self.members)]
    def state(self):return self.authority().api.state()
    def stand(self):
        for i in self.members:
            x=-.9 if i==1 else .9
            self.poses[i]={'bodyPosition':(x,1.2,8.7),'leftHandPosition':(x-.15,.75,8.9),'rightHandPosition':(x+.15,.75,8.9)}
        self.run(.2)
    def guard(self):
        s=self.state();actor=int(s.ids[s.defender]);p=self.poses[actor];x=p['bodyPosition'][0]
        y=1.6 if s.zone==1 else 1.0
        p['leftHandPosition']=(x-.15,y,9.25);p['rightHandPosition']=(x+.15,y,9.25)
    def strike(self,actor):
        self.poses[actor]['rightHandPosition']=(0,1,9.4);self.run(.06)
        self.poses[actor]['rightHandPosition']=(0,1,9.65);self.run(.02)
        self.poses[actor]['rightHandPosition']=(self.poses[actor]['bodyPosition'][0],.75,8.9)
        self.run(.04)
    def hit_plate(self,actor):
        c=self.clients[actor];assert c.g.objects.HandPanel.visible
        p=c.g.objects.HandPanel.position
        self.poses[actor]['leftHandPosition']=(p.x,p.y,p.z-.6);self.run(.04)
        self.poses[actor]['leftHandPosition']=(p.x,p.y,p.z+.2);self.run(.04)
    def linked_hit(self):
        assert self.state().phase==1
        self.guard()
        for _ in range(200):
            if self.state().phase!=1:break
            self.run(.02)
        assert self.state().phase==2,self.authority().state()
        self.strike(int(self.state().ids[3-self.state().defender]))
    def consent(self):
        self.run(1.5)
        self.hit_plate(1);self.hit_plate(2);self.run(1.5)

class CoopTests(unittest.TestCase):
    def test_parry_and_second_checkpoint_departure(self):
        r=Room();r.run(4);r.stand();r.guard()
        defender=int(r.state().ids[r.state().defender]);x=r.poses[defender]['bodyPosition'][0]
        r.poses[defender]['leftHandPosition']=(x-.15,1.6,9.05)
        r.poses[defender]['rightHandPosition']=(x+.15,1.6,9.05)
        while r.state().timer>.021:r.run(.02)
        r.guard();r.run(.02)
        self.assertEqual(r.state().phase,2);self.assertGreater(r.state().timer,2.8)
        r.strike(int(r.state().ids[3-r.state().defender]))
        r.linked_hit();r.linked_hit();r.consent()
        self.assertEqual(r.state().stage,2)
        r.members.remove(2);r.clients[2].g.LocalPlayer.isInVStump=True;r.clients[2].g.tick();r.run(3)
        self.assertEqual(r.state().stage,2);self.assertEqual(r.state().phase,0)
        r.members.append(2);r.clients[2]=Client(r,2);r.run(3)
        self.assertEqual(r.state().stage,2);self.assertEqual(r.state().hits,0)
        self.assertEqual(r.state().phase,1);r.budget()

    def test_real_two_player_success_roles_checkpoint_and_replay(self):
        r=Room();r.run(4);r.stand()
        defenders=[]
        for stage in range(1,4):
            for hit in range(3):
                self.assertEqual(r.state().stage,stage)
                defenders.append(int(r.state().defender))
                r.linked_hit()
                self.assertEqual(r.state().hits,hit+1 if stage==3 and hit==2 else (0 if hit==2 else hit+1))
            self.assertEqual(r.state().phase,5 if stage==3 else 3)
            if stage<3:r.consent()
        self.assertEqual(set(defenders),{1,2})
        r.run(2);self.assertEqual(r.equal()[0],5)
        r.consent();self.assertEqual(r.state().stage,1);self.assertEqual(r.state().phase,1)
        self.assertEqual(r.state().hits,0);r.budget()

    def test_wrong_role_cannot_counter_and_no_guard_no_progress(self):
        r=Room();r.run(4);r.stand()
        r.strike(1);r.strike(2);self.assertEqual(r.state().hits,0)
        r.guard()
        while r.state().phase==1:r.run(.02)
        self.assertEqual(r.state().phase,2)
        r.strike(int(r.state().ids[r.state().defender]));self.assertEqual(r.state().hits,0)
        r.run(3);self.assertLess(r.state().hp,4)
        for p in r.poses.values():p['leftHandPosition']=(0,.2,8);p['rightHandPosition']=(0,.2,8)
        r.run(18);self.assertEqual(r.state().phase,4)
        r.consent();self.assertEqual(r.state().phase,1);self.assertEqual(r.state().hp,4)

    def test_single_wait_tracking_pause_partner_reentry_and_authority_transfer(self):
        solo=Room(1);solo.run(20);solo.stand();solo.run(10)
        self.assertEqual(solo.state().hits,0);self.assertEqual(solo.state().phase,0)
        r=Room();r.run(4);r.stand();r.linked_hit();self.assertEqual(r.state().hits,1)
        r.poses[2]['rightHandPosition']=None;r.run(1)
        self.assertEqual(r.state().phase,6);self.assertEqual(r.state().hits,0)
        r.poses[2]['rightHandPosition']=(.9,.75,8.9);r.run(1)
        self.assertEqual(r.state().phase,1)
        r.members.remove(1);r.clients[1].g.LocalPlayer.isInVStump=True;r.clients[1].g.tick();r.run(5)
        self.assertEqual(r.state().phase,0)
        r.clients[1]=Client(r,1);r.members.append(1);r.run(7)
        self.assertEqual(r.state().ids[2],2);self.assertEqual(r.state().phase,1)
        r.run(1);r.equal();r.budget()

if __name__=='__main__':unittest.main(verbosity=2)
