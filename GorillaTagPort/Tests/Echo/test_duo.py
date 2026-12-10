"""Run the actual Echo two-player rules and common transport in two independent SDK VMs."""
from pathlib import Path
import os
import sys
import unittest
ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT.parent/'.codex/test-deps'))
from lupa import LuaRuntime
BASE=ROOT/'Assets/Port'
SOURCE=Path(os.environ['ECHO_DUO_SOURCE']).read_text(encoding='utf-8-sig') if 'ECHO_DUO_SOURCE' in os.environ else '\n'.join([
    (BASE/'HandHit.txt').read_text(encoding='utf-8-sig'),'build = "2.0.0-duo-qa"',
    (BASE/'MultiplayerCommon.txt').read_text(encoding='utf-8-sig'),(BASE/'EchoDuo/EchoDuo.txt').read_text(encoding='utf-8-sig')])

class Client:
    def __init__(self,actor):
        self.actor=actor;self.lua=LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute((Path(__file__).parent/'sdk_mock.lua').read_text())
        self.g=self.lua.globals();self.logs=[];self.outbox=[];self.sent=[]
        self.g.print=lambda s:self.logs.append(str(s));self.g.emitEvent=self.emit
        self.lua.execute('peers={};Players={}')
        for i in range(1,5):
            self.g.place(0,1.2,1);self.g.LocalPlayer.playerID=i;self.g.peers[i]=self.g.LocalPlayer
        self.g.LocalPlayer=self.g.peers[actor]
        for n in ('PortOrigin','EchoStatus','EchoRole1','EchoRole2','Opponent','EchoConsent_1','EchoConsent_2','EchoConsentLabel_1','EchoConsentLabel_2'):
            self.g.create(n,0,0,0)
        for i in range(1,4):
            self.g.create(f'EchoCaller_{i}',0,.03,6+(i-1)*15)
            self.g.create(f'EchoSwitch_{i}',-2.2 if i==2 else 2.2,1.15,17+(i-1)*15)
        for i in range(5):self.g.create('SoundCover_'+str(i),-2.5 if i%2==0 else 2.5,1.1,12+i*8)
        self.state,self.net,self.pack=self.lua.execute(SOURCE+'\nreturn Duo,net,rows')
    def emit(self,tag,data):
        assert len(data)==10
        values=[]
        for i in range(1,11):
            v=data[i]
            if isinstance(v,(int,float)):values.append(v)
            elif v.playerID is not None:values.append(('p',int(v.playerID)))
            else:values.append(('v',v.x,v.y,v.z))
        self.outbox.append((tag,values));self.sent.append(float(self.g.clock))
    def receive(self,event):
        tag,data=event
        vs=[]
        for v in data:
            vs.append((self.g.peers[v[1]] if v[0]=='p' else self.g.Vec3.new(*v[1:])) if isinstance(v,tuple) else v)
        self.g.onEvent(tag,self.lua.table_from(vs))
    def event(self,name):return [s for s in self.logs if f' EchoDuo {name} ' in s or s.endswith(f' EchoDuo {name}')]

class Room:
    def __init__(self,actors=(1,2)):
        self.clients=[Client(i) for i in actors];self.history=[];self.roster(actors)
    def roster(self,actors):
        for c in self.clients:c.g.Players=c.lua.table_from([c.g.peers[i] for i in actors])
    def pose(self,actor,x,y,z):
        for c in self.clients:
            p=c.g.peers[actor];p.bodyPosition=c.g.Vec3.new(x,y,z)
            p.rightHandPosition=c.g.Vec3.new(x+.3,y,z+.35);p.leftHandPosition=c.g.Vec3.new(x-.3,y,z+.35)
    def velocity(self,actor,z):
        for c in self.clients:c.g.peers[actor].velocity=c.g.Vec3.new(0,0,z)
    def hand(self,actor,x,y,z):
        for c in self.clients:c.g.peers[actor].rightHandPosition=None if x is None else c.g.Vec3.new(x,y,z)
    def step(self,frames=1,duplicates=False,drop=False,hold=False):
        held=[]
        for _ in range(frames):
            for c in self.clients:
                c.g.clock+=.02;c.g.tick()
                assert not c.event('RUNTIME_ERROR'),c.logs[-8:]
                for name in ('EchoStatus','EchoRole1','EchoRole2'):
                    text=c.g.objects[name].text
                    if text:assert len(text.split('\n'))<=3 and all(len(s)<=36 and s.isascii() for s in text.split('\n')),text
            for c in self.clients:
                p=c.g.LocalPlayer.bodyPosition
                for peer in self.clients:peer.g.peers[c.actor].bodyPosition=peer.g.Vec3.new(p.x,p.y,p.z)
            for c in self.clients:
                events,c.outbox=c.outbox,[]
                self.history.extend((c.actor,e) for e in events)
                if drop:continue
                for e in events:
                    if hold:held.append((c.actor,e));continue
                    for peer in self.clients:
                        if peer is not c:
                            peer.receive(e)
                            if duplicates:peer.receive(e)
        return held
    def start(self):
        self.step(130)
        for c in self.clients:self.pose(c.actor,-.7 if c.actor==1 else .7,1.2,4)
        self.step(180,duplicates=True)
        assert all(c.state.phase==1 for c in self.clients)
        self.step(60)
    def consent(self):
        for c in self.clients:
            i=1 if c.state.ids[1]==c.actor else 2
            p=c.g.objects[f'EchoConsent_{i}'].position
            self.pose(c.actor,p.x,1.2,p.z-.35)
            self.hand(c.actor,p.x,p.y,p.z)
        self.step(180,duplicates=True)
    def complete_stage(self,settle_frames=170):
        owner=next(c for c in self.clients if c.net.isAuthority(c.net))
        stage=int(owner.state.stage);call=2 if stage==2 else 1;run=3-call
        caller_id=int(owner.state.ids[call]);runner_id=int(owner.state.ids[run]);z=6+(stage-1)*15
        x=-2.2 if stage==2 else 2.2;end=z+11
        self.pose(caller_id,0,1.2,z);self.pose(runner_id,x,1.2,z);self.step(5)
        for frame in range(620):
            # Measured repeated right-hand swings while the runner walks slowly.
            hx=.45 if frame%45==1 else .3
            self.hand(caller_id,hx,1.2,z+.35)
            rz=min(end,z+frame*.028)
            self.pose(runner_id,x,1.2,rz);self.velocity(runner_id,1.4 if rz<end else 0)
            if rz>=end:self.hand(runner_id,x,1.15,end)
            self.step(duplicates=True)
            assert owner.state.phase==1,owner.logs[-10:]
            if owner.state.stage>stage:break
        assert owner.state.stage==stage+1,owner.logs[-12:]
        self.velocity(runner_id,0);self.step(settle_frames)
        if settle_frames:assert all(c.state.stage==stage+1 for c in self.clients)

class EchoDuoTests(unittest.TestCase):
    def test_real_two_player_success_role_swaps_and_replay(self):
        r=Room();r.start()
        self.assertIn('SLOT 1 CALLER',r.clients[0].g.objects.EchoStatus.text)
        self.assertIn('SLOT 2 RUNNER',r.clients[1].g.objects.EchoStatus.text)
        for _ in range(3):r.complete_stage()
        for actor in (1,2):
            for frame in range(540):
                r.pose(actor,-1.4 if actor==1 else 1.4,1.2,min(51,36+frame*.028))
                r.step()
            if actor==1:self.assertTrue(all(c.state.phase==1 for c in r.clients))
        r.step(80);self.assertTrue(all(c.state.phase==3 for c in r.clients))
        self.assertEqual(len(r.clients[0].event('SAFETY_ACTIVATED')),3)
        self.assertEqual(len(r.clients[0].event('ROLE_SWAP')),2)
        r.consent();self.assertTrue(all(c.state.stage==1 and c.state.phase==1 for c in r.clients))
        for c in r.clients:
            for j,t in enumerate(c.sent):self.assertLessEqual(sum(t-1<s<=t for s in c.sent[:j+1]),14)
    def test_solo_cannot_start_or_clear(self):
        r=Room((1,));r.step(80);r.pose(1,0,1.2,4);r.step(90)
        r.pose(1,2.2,1.2,17);r.hand(1,2.2,1.15,17);r.step(100)
        r.pose(1,0,1.2,51);r.step(100)
        self.assertEqual(r.clients[0].state.phase,0);self.assertEqual(r.clients[0].state.stage,1)
        self.assertIn('WAITING FOR PARTNER',r.clients[0].g.objects.EchoStatus.text)
    def test_switch_requires_partner_pulse_and_correct_role(self):
        r=Room();r.start();r.pose(2,2.2,1.2,17);r.hand(2,2.2,1.15,17);r.step(10)
        self.assertEqual(r.clients[0].state.stage,1);self.assertTrue(r.clients[0].event('SWITCH_REJECT'))
        r.pose(1,2.2,1.2,17);r.hand(1,2.2,1.15,17);r.pose(2,0,1.2,6);r.step(5)
        r.hand(2,.5,1.2,6.35);r.step(2)
        self.assertEqual(r.clients[0].state.stage,1);self.assertTrue(r.clients[0].event('PULSE_REJECT'))
    def test_failure_checkpoint_and_both_resume(self):
        r=Room();r.start();r.complete_stage();r.pose(2,0,-4,21);r.step(80)
        self.assertTrue(all(c.state.phase==2 and c.state.stage==2 for c in r.clients))
        # One consent cannot resume the team.
        a=r.clients[0];p=a.g.objects.EchoConsent_1.position;r.pose(1,p.x,1.2,p.z-.35);r.hand(1,p.x,p.y,p.z)
        r.step(45);self.assertEqual(a.state.phase,2)
        r.consent();self.assertTrue(all(c.state.phase==1 and c.state.stage==2 for c in r.clients))
    def test_tracking_pause_and_restore(self):
        r=Room();r.start();r.hand(2,None,0,0);r.step(80)
        self.assertTrue(all(c.state.phase==4 and c.state.reason==4 for c in r.clients))
        r.hand(2,.3,1.2,6);r.consent();self.assertTrue(all(c.state.phase==1 for c in r.clients))

    def test_hunter_contact_fails_the_team(self):
        r=Room();r.start()
        for frame in range(620):
            r.pose(2,0,1.2,6+frame*.028);r.step()
            if r.clients[0].state.phase==2:break
        r.step(80)
        self.assertTrue(all(c.state.phase==2 and c.state.reason==1 for c in r.clients))
    def test_partner_leave_authority_transfer_rejoin_and_delays(self):
        r=Room();r.start();r.complete_stage();old=r.history[-30:]
        # Keep disconnected VM for re-entry, while live client transfers authority.
        gone=r.clients.pop(0);r.roster((2,));r.step(180)
        b=r.clients[0];self.assertEqual(b.state.phase,4);self.assertEqual(b.state.stage,2)
        gone.g.LocalPlayer.isInVStump=True;gone.g.clock+=1;gone.g.tick();gone.g.LocalPlayer.isInVStump=False
        r.clients.insert(0,gone);r.roster((1,2));r.step(200)
        self.assertTrue(all(c.state.stage==2 and c.state.phase==4 for c in r.clients))
        for sender,event in reversed(old):
            for c in r.clients:
                if c.actor!=sender:c.receive(event)
        r.consent();self.assertTrue(all(c.state.phase==1 and c.state.stage==2 for c in r.clients))
        r.step(80,drop=True);r.step(140)
        self.assertTrue(all(c.net.ready for c in r.clients))

    def test_authority_leaves_before_checkpoint_snapshot_commit(self):
        r=Room();r.start();r.complete_stage(settle_frames=0)
        gone=r.clients.pop(0);r.roster((2,));r.step(180)
        survivor=r.clients[0]
        # The transport may resume the previous committed checkpoint after abrupt departure.
        checkpoint=survivor.state.stage
        self.assertEqual(survivor.state.phase,4)
        gone.g.LocalPlayer.isInVStump=True;gone.g.clock+=1;gone.g.tick()
        gone.g.LocalPlayer.isInVStump=False
        r.clients.insert(0,gone);r.roster((1,2));r.step(220)
        self.assertTrue(all(c.net.ready and c.state.phase==4 and c.state.stage==checkpoint for c in r.clients))

if __name__=='__main__':unittest.main(verbosity=2)
