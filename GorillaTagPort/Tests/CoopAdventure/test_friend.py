"""Real campaign + PortNet + Friend service in two independent Lua VMs."""
from pathlib import Path
import importlib.util
import json
import sys

ROOT = Path(__file__).resolve().parents[2]
TESTS = ROOT / 'Tests'
spec = importlib.util.spec_from_file_location('friend_sdk_fixture', TESTS / 'test_squishy_multiplayer.py')
sdk = importlib.util.module_from_spec(spec)
spec.loader.exec_module(sdk)

manifest = json.loads((ROOT/'Assets/Port/CoopAdventure/CoopAdventureSources.json').read_text(encoding='utf-8-sig'))
sdk.SOURCE = '\n'.join((ROOT/'Assets/Port'/name).read_text(encoding='utf-8-sig') for name in manifest['scripts'])
sdk.EXPOSE = '''
return {model=function() return friendModel end,net=Adventure.net,adventure=Adventure,
 preview=function() return friendPreview end, factory=CoopFriendModel.new}
'''
sdk.MOCK += '''
Quat={new=function(x,y,z,w) return {x=x,y=y,z=z,w=w} end}
Vec3.rotate=function(v,q) return v end
function setPlayerPosition(position,keepVelocity) LocalPlayer.bodyPosition=position end
create('CoopFriend',0,1.1,43); create('CoopStatus',0,2,4)
create('CoopExitStatus',0,2,85)
'''

class CampaignRoom(sdk.Room):
    def start(self):
        self.step(3)
        duo=self.clients[0].api.adventure.duo
        self.pose(int(duo[1]),'bodyPosition',(-1.8,1.2,4))
        self.pose(int(duo[2]),'bodyPosition',(1.8,1.2,4))
        self.step(4)
        assert all(c.api.adventure.state.phase==1 for c in self.clients)
        self.pose(1,'bodyPosition',(-1,1.2,29))
        self.pose(2,'bodyPosition',(1,1.2,29))
        # Isolate this service at its checkpoint through the production lifecycle.
        # Magnetic/Hose behavior is covered by the owners' campaign suites.
        authority=self.clients[0].api.adventure
        authority.complete(1)
        authority.rescued=1
        authority.complete(2)
        self.step(3)
        assert all(c.api.adventure.state.stage==3 for c in self.clients)

    def carry(self,owner=1):
        self.pose(owner,'rightHandPosition',(0,.83,43.09))
        self.step(1.5)
        assert self.clients[0].model.ownerID==owner
        self.agree('ownerID','mode')
        p=self.clients[0].g.objects.CoopFriend.position
        assert abs(p.y-1.1)<1e-6 and abs(p.z-43)<1e-6

    def charge(self,owner=1,partner=2):
        root=self.clients[0].model.position
        cheek=(root.x-.205,root.y+.008,root.z-.32)
        self.pose(partner,'leftHandPosition',cheek)
        self.step(.1)
        self.pose(partner,'leftHandPosition',(cheek[0]-.50,cheek[1],cheek[2]))
        self.step(.1)
        assert self.clients[0].model.buff>10
        assert self.clients[0].model.bufferID==partner

    def throw(self,owner,from_z,speed=8):
        # Reposition while held without turning a tracking discontinuity into a throw.
        self.pose(owner,'rightHandPosition',(0,.83,from_z+.09))
        self.step(.02)
        assert self.clients[0].model.mode==1
        self.pose(owner,'rightHandPosition',(0,.83,from_z+.09+speed*.02))
        self.step(.02)
        assert self.clients[0].model.mode==2


def run():
    checks=[]
    room=CampaignRoom(2)
    room.start()
    room.carry()
    room.pose(1,'leftHandPosition',(-.205,1.108,42.68))
    room.step(.1)
    room.pose(1,'leftHandPosition',(-.705,1.108,42.68))
    room.step(.2)
    assert room.clients[0].model.buff==0
    checks.append('owner cannot self-buff at the actual art cheek anchor')
    room.charge()
    room.throw(1,43)
    assert room.clients[0].api.adventure.state.stage==4
    room.step(2)
    room.agree('ownerID','mode','checkpoint')
    checks.append('partner cheek pull, handle alignment and velocity throw complete tutorial')

    # Preserve ownership while checkpoint changes.
    room.pose(1,'rightHandPosition',(0,.83,52.09))
    room.step(2)
    room.agree('ownerID','mode')
    assert room.clients[0].model.ownerID==1
    room.clients[0].api.adventure.complete(4)
    room.step(.1)
    assert room.clients[0].model.ownerID==1 and room.clients[0].model.checkpoint==5
    checks.append('zone transition preserves owner and changes only future recall pedestal')

    # Retry restores the current checkpoint through the campaign's own path.
    room.clients[0].api.adventure.retry('friend test retry')
    room.step(2)
    room.agree('ownerID','mode','checkpoint')
    assert room.clients[0].model.position.z==74
    checks.append('checkpoint retry returns the same friend service to the stage5 pedestal')
    room.budget()

    room=CampaignRoom(2)
    room.start(); room.carry(); room.charge()
    room.throw(1,43)
    room.step(4)
    room.pose(1,'rightHandPosition',(0,.83,52.09))
    room.step(2)
    room.charge()
    room.throw(1,60.9)
    room.step(.5)
    assert room.clients[0].model.lastTarget==1
    assert room.clients[0].model.lastThrower==1 and room.clients[0].model.lastBuffer==2
    boss_rows=room.clients[0].api.adventure.modules[4].rows()
    assert boss_rows[1][2].y==1
    checks.append('swept target1 hit calls the real boss with distinct thrower and buffer')
    room.step(2)
    room.agree('lastTarget','hitSerial','lastThrower','lastBuffer')
    room.budget()

    room=CampaignRoom(2)
    room.delay=.12; room.duplicate=True; room.reorder=True
    room.start(); room.carry(); room.charge()
    room.drop_next_signal=True; room.drop_next_row=True
    room.throw(1,43)
    room.step(4)
    room.agree('mode','ownerID','checkpoint','hitSerial')
    assert all(c.api.adventure.state.stage==4 for c in room.clients)
    checks.append('lost signal/row and reordered duplicated snapshots restore tutorial and friend state')
    room.budget()

    room=CampaignRoom(2)
    room.start(); room.carry()
    room.pose(1,'rightHandPosition',None)
    room.step(2)
    room.agree('ownerID','mode')
    assert room.clients[0].model.position.z==43 and room.clients[0].model.ownerID==0
    checks.append('tracking loss recalls the friend in less than three seconds')
    room.pose(1,'rightHandPosition',(0,.83,43.09))
    room.step(2)
    room.leave(1)
    room.step(3)
    assert room.clients[0].api.adventure.paused
    replacement=room.join(3)
    room.step(5)
    assert not room.clients[0].api.adventure.paused
    room.agree('checkpoint','mode','ownerID')
    checks.append('carrier authority departure pauses campaign; replacement restores checkpoint and ownership')
    room.budget()
    print(json.dumps({'status':'passed','checks':checks},indent=2))

if __name__=='__main__':
    run()
