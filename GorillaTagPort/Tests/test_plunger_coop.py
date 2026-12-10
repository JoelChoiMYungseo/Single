"""Two separate VMs, real PortNet, normal hand/region entry points and shared checkpoints."""
import ast
import os
from pathlib import Path
import sys
import unittest

ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT.parent/'.codex/test-deps'))
from lupa import LuaRuntime

tree=ast.parse((ROOT/'Tests/test_plunger_multiplayer.py').read_text(encoding='utf-8'))
MOCKS={node.targets[0].id:ast.literal_eval(node.value) for node in tree.body
       if isinstance(node,ast.Assign) and isinstance(node.targets[0],ast.Name)
       and node.targets[0].id in ('MOCK','RAYS')}
def source():
    packaged=os.environ.get('PLUNGER_COOP_SOURCE')
    if packaged:return Path(packaged).read_text(encoding='utf-8-sig')
    return (ROOT/'Assets/Port/MultiplayerCommon.txt').read_text(encoding='utf-8')+'\n'+(ROOT/'Assets/Port/PlungerCoop/PlungerCoop.txt').read_text(encoding='utf-8')

class Client:
    def __init__(self,room,actor):
        self.actor,self.room=actor,room
        self.lua=LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute(MOCKS['MOCK'].replace('function object:setText(value) label=value end',
                                               'function object:setText(value) self.text=value; label=value end'))
        self.g=self.lua.globals();self.logs=[]
        self.g.print=lambda line:self.logs.append(str(line))
        self.players={}
        for i in range(1,5):
            self.g.place(0,-9.898,4.1795)
            p=self.g.LocalPlayer;p.playerID=i;p.playerName='P'+str(i);p.isMasterClient=i==1
            p.rightHandPosition=self.vec(.3,1.3,5);p.leftHandPosition=self.vec(-.3,1.3,5)
            self.players[i]=p
        self.g.LocalPlayer=self.players[actor]
        self.g.Players=self.lua.table_from([self.players[i] for i in room.active])
        names=['PortOrigin','PlungerStatus','AimMarker','CoopStatusBacking','CoopHoldPad','CoopDock','CoopSocketCue',
               'CoopPanel1','CoopPanel2','CoopPanelLabel1','CoopPanelLabel2']
        for name in names:self.g.create(name,*self.world(0,0,0))
        for i in range(5):self.g.create('Anchor_'+str(i),*self.world(-2.5 if i%2==0 else 2.5,1.5,12+i*8))
        self.g.emitEvent=lambda tag,data:room.emit(self,tag,data)
        self.lua.execute(MOCKS['RAYS'])
        self.api=self.lua.execute(source()+'\nreturn {net=net,read=function() return game end,fault=function() return faulted end}')
    def world(self,x,y,z):return x,y-11.098,z+2.9295
    def vec(self,x,y,z):return self.g.Vec3.new(*self.world(x,y,z))
    def body(self,x,y,z):self.g.LocalPlayer.bodyPosition=self.vec(x,y,z)
    def hand(self,x,y,z):self.g.LocalPlayer.rightHandPosition=self.vec(x,y,z)
    def state(self):
        g=self.api.read()
        return tuple(g[name] for name in ('phase','stage','id1','id2','reset','armed','votes','started','ack1','ack2','shot','shotBy','reason'))
    def events(self,event):return [line for line in self.logs if ' '+event in line]

class Room:
    def __init__(self,actors=(1,2)):
        self.active=list(actors);self.clients=[Client(self,actor) for actor in actors]
        self.queue=[];self.sent=[];self.drop_signals=False;self.duplicate=False;self.reverse=False
        self.hold_input=False;self.delayed=[]
    def client(self,actor):return next(c for c in self.clients if c.actor==actor)
    def pack(self,value):
        if isinstance(value,(int,float)):return value
        if value.playerID is not None:return ('player',int(value.playerID))
        return ('vec',float(value.x),float(value.y),float(value.z))
    def unpack(self,client,value):
        if isinstance(value,(int,float)):return value
        if value[0]=='player':return client.players[value[1]]
        return client.g.Vec3.new(*value[1:])
    def emit(self,client,tag,data):
        values=[self.pack(data[i]) for i in range(1,len(data)+1)]
        assert len(values)==10
        self.sent.append((client.actor,float(client.g.clock),tag,values))
        if self.drop_signals and values[5]==5:return
        for other in self.clients:
            if other.actor!=client.actor and other.actor in self.active:
                target=self.delayed if self.hold_input and values[5]==3 else self.queue
                target.append((other,tag,values))
                if self.duplicate:target.append((other,tag,values))
    def step(self,frames=1):
        for _ in range(frames):
            poses={}
            for client in self.clients:
                p=client.g.LocalPlayer
                poses[client.actor]={field:((p[field].x,p[field].y,p[field].z) if p[field] is not None else None)
                                     for field in ('bodyPosition','rightHandPosition','leftHandPosition')}
                poses[client.actor]['isInVStump']=p.isInVStump
            for client in self.clients:
                client.g.Players=client.lua.table_from([client.players[i] for i in self.active])
                for actor,pose in poses.items():
                    for field,value in pose.items():
                        client.players[actor][field]=(client.g.Vec3.new(*value) if value is not None else None) if field!='isInVStump' else value
                client.g.clock+=.02
                if client.actor in self.active:
                    client.g.tick()
                    assert not client.api.fault(),client.logs[-5:]
                    text=client.g.objects.PlungerStatus.text
                    if text:
                        lines=text.split('\n')
                        assert len(lines)<=3 and all(len(line)<=36 and line.isascii() for line in lines),lines
            messages,self.queue=self.queue,[]
            if self.reverse:messages.reverse()
            for client,tag,data in messages:
                client.g.onEvent(tag,client.lua.table_from([self.unpack(client,value) for value in data]))
    def equal(self):
        states=[c.state() for c in self.clients if c.actor in self.active and not c.g.LocalPlayer.isInVStump]
        assert all(state==states[0] for state in states),states
    def start(self):
        self.step(200)
        for c in self.clients:c.body(0,1.2,3)
        self.step(100);self.equal()
        assert self.clients[0].api.read().phase==2
    def arm(self):
        g=self.clients[0].api.read();stage=int(g.stage);keeper=1 if stage%2 else 2
        keeper_id=int(g.id1 if keeper==1 else g.id2)
        launch_id=int(g.id2 if keeper==1 else g.id1)
        z=12+(stage-1)*16
        hold=self.client(keeper_id);launch=self.client(launch_id)
        hold.body(1.3,1.2,z-2.8);hold.hand(1.5,1.3,z-2.8)
        launch.body(-2.2,1.2,z-4);launch.hand(-2.5,1.5,z-4)
        self.step(70);self.equal();assert g.armed==1
        return hold,launch,z
    def launch(self):
        hold,launch,z=self.arm()
        launch.hand(-2.5,1.5,z-3.88);self.step()
        assert launch.g.objects.AimMarker.visible,launch.logs[-5:]
        before=launch.g.velocityWrites
        launch.hand(-2.5,1.5,z-4.32);self.step()
        assert launch.g.velocityWrites==before+1
        self.step(80);self.equal()
        assert launch.api.read().phase==3,[c.logs[-8:] for c in self.clients]
        assert not hold.g.objects.AimMarker.visible
        return hold,launch
    def section(self):
        hold,launch=self.launch()
        stage=int(launch.api.read().stage);z=(18,34,51)[stage-1]
        launch.body(0,1.2,z);self.step(40)
        assert launch.api.read().phase==4
        assert launch.api.read().stage==stage,'one partner alone cannot complete the checkpoint'
        hold.body(1,1.2,z);hold.hand(1,1.3,z);self.step(100);self.equal()
        return hold.actor,launch.actor
    def swipe(self,actor):
        c=self.client(actor);g=c.api.read();index=1 if g.id1==actor else 2
        p=c.g.objects['CoopPanel'+str(index)].position
        c.g.LocalPlayer.rightHandPosition=c.g.Vec3.new(p.x,p.y,p.z-.25);self.step(2)
        c.g.LocalPlayer.rightHandPosition=c.g.Vec3.new(p.x,p.y,p.z+.15);self.step(70)

class CoopTests(unittest.TestCase):
    def test_three_joint_checkpoints_role_swap_and_joint_restart(self):
        room=Room();room.start()
        roles=[room.section() for _ in range(3)]
        self.assertEqual(roles,[(1,2),(2,1),(1,2)])
        self.assertEqual(room.client(1).api.read().phase,6)
        room.swipe(1);self.assertEqual(room.client(1).api.read().phase,6)
        room.swipe(2);room.equal()
        self.assertEqual(room.client(1).api.read().phase,2)
        self.assertEqual(room.client(2).api.read().stage,1)
        self.assertTrue(room.client(1).events('TEAM_RESTART'))
    def test_solo_and_wrong_role_cannot_complete(self):
        solo=Room((1,));solo.step(150);solo.client(1).body(0,1.2,3);solo.step(100)
        solo.client(1).body(0,1.2,51);solo.step(150)
        self.assertEqual(solo.client(1).api.read().phase,0)
        self.assertEqual(solo.client(1).api.read().started,0)
        room=Room();room.start();hold,launch,z=room.arm()
        before=hold.g.velocityWrites
        hold.hand(1.5,1.3,z-2.65);room.step();hold.hand(1.5,1.3,z-3);room.step(50)
        self.assertEqual(hold.g.velocityWrites,before)
        self.assertEqual(launch.api.read().shot,0)
    def test_holder_release_failure_and_both_swipe_recovery(self):
        room=Room();room.start();hold,launch=room.launch()
        hold.hand(0,1.3,8);room.step(70);room.equal()
        self.assertEqual(hold.api.read().phase,5)
        self.assertEqual(hold.api.read().stage,1)
        room.swipe(1);self.assertEqual(hold.api.read().phase,5)
        room.swipe(2);room.equal();self.assertEqual(hold.api.read().phase,2)
        room.section();self.assertEqual(hold.api.read().stage,2)
    def test_duplicate_reverse_signal_loss_and_old_round_packets(self):
        room=Room();room.start();room.duplicate=True;room.reverse=True;room.drop_signals=True
        room.section();room.step(100);room.equal()
        before=room.client(1).state();round_id=room.client(1).api.net.round
        for _,_,tag,packet in room.sent[:]:
            if packet[3]<round_id and packet[5] in (3,5):
                for c in room.clients:c.g.onEvent(tag,c.lua.table_from([room.unpack(c,value) for value in packet]))
        self.assertEqual(room.client(1).state(),before)
        self.assertEqual(room.client(1).api.read().stage,2)
    def test_partner_reentry_host_migration_and_checkpoint_preserved(self):
        room=Room();room.start();room.section()
        room.active.remove(1);room.step(200)
        survivor=room.client(2)
        self.assertTrue(survivor.api.net.isAuthority(survivor.api.net))
        self.assertEqual(survivor.api.read().phase,0)
        self.assertEqual(survivor.api.read().stage,2)
        room.active.append(1);room.step(250);room.equal()
        self.assertEqual(survivor.api.read().phase,1)
        room.swipe(1);room.swipe(2);room.equal()
        self.assertEqual(survivor.api.read().stage,2)
        self.assertEqual(survivor.api.read().phase,2)
        room.section();self.assertEqual(survivor.api.read().stage,3)
    def test_lobby_pause_fall_and_input_budget(self):
        room=Room();room.start()
        room.client(2).g.LocalPlayer.isInVStump=True;room.step(150)
        self.assertEqual(room.client(1).api.read().phase,0)
        room.client(2).g.LocalPlayer.isInVStump=False;room.step(200)
        room.swipe(1);room.swipe(2)
        room.client(2).body(0,-4,8);room.step(100);room.equal()
        self.assertEqual(room.client(1).api.read().phase,5)
        for actor,time,_,_ in room.sent:
            count=sum(a==actor and time<=t<time+1-1e-8 for a,t,_,_ in room.sent)
            self.assertLessEqual(count,14)

    def test_late_launch_and_tracking_interruption(self):
        room=Room();room.start();hold,launch,z=room.arm()
        room.hold_input=True
        launch.hand(-2.5,1.5,z-3.88);room.step()
        launch.hand(-2.5,1.5,z-4.32);room.step(100)
        room.hold_input=False;room.queue.extend(room.delayed);room.delayed=[]
        room.step(100);room.equal()
        self.assertEqual(launch.api.read().shot,0,'expired release proof cannot open a dock')
        self.assertEqual(launch.api.read().phase,2)
        room.launch()
        hold.g.LocalPlayer.rightHandPosition=None;room.step(80)
        self.assertEqual(hold.api.read().phase,5)
        self.assertEqual(hold.api.read().reason,5)
        self.assertTrue(hold.events('TRACKING_LOST'))

if __name__=='__main__':unittest.main(verbosity=2)
