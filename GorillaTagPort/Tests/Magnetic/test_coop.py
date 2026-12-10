"""Real shared transport and SDK poses in two independent VMs for Magnetic cooperation."""
from pathlib import Path
import hashlib
import json
import os
import sys
import unittest

ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT/'Tests'))
from multiplayer_harness import Room,source

PREFIX='''
local find=GameObject.findGameObject
GameObject.findGameObject=function(name)
 local object=find(name)
 function object:setCollision(enabled) self.colliding=enabled end
 return object
end
'''
FILES=('HandHit.txt','MultiplayerCommon.txt','MagneticCoop/BridgeRules.txt','MagneticCoop/MagneticCoop.txt')
def compose():
    return source('HandHit.txt')+'\nbuild="2.0.0-coop-qa"\n'+source(*FILES[1:])
CODE=PREFIX+(Path(os.environ['MAGNETIC_COOP_SOURCE']).read_text(encoding='utf-8-sig') if 'MAGNETIC_COOP_SOURCE' in os.environ else compose())
EXPOSE='return {net=net,state=function() return game end,bridge=function() return bridge end}'

def setup(ids=(1,2)):
    room=Room(CODE,EXPOSE,ids)
    room.step(9)
    for client in room.clients.values():
        index=1 if client.id==min(ids) else 2
        room.place(client.id,-1.8 if index==1 else 1.8,1.2,4)
    room.step(4)
    assert room.owner().test.state().phase==1
    return room

def hold(room,player_id,far=False):
    section=int(room.owner().test.state().section)
    base=8+(section-1)*20
    point=(3 if far else -3,1.2,base+(16 if far else 2))
    room.place(player_id,*point)
    room.hand(player_id,*point)

def release(room,player_id):
    base=8+(int(room.owner().test.state().section)-1)*20
    room.place(player_id,0,1.2,base+3)
    room.hand(player_id,0,1.2,base+3)

def outbound(room):
    bridge=room.owner().test.bridge()
    holder,partner=int(bridge.holder),int(bridge.partner)
    hold(room,holder); room.step(.8)
    assert room.owner().test.bridge().stage==1
    assert room.owner().g.objects['MC_Bridge_'+str(int(room.owner().test.state().section))].colliding
    base=8+(int(room.owner().test.state().section)-1)*20
    # Move the partner along the real opened span with the holder still physically on the pad.
    for z in (base+4,base+7,base+10,base+13):
        room.place(partner,0,1.2,z); room.hand(partner,0,1.2,z); room.step(.4)
    hold(room,partner,True); room.step(1.4)
    assert room.owner().test.bridge().stage==2
    assert room.owner().test.bridge().bridge==2
    return holder,partner

def finish_section(room):
    holder,partner=outbound(room)
    section=int(room.owner().test.state().section)
    base=8+(section-1)*20
    for z in (base+4,base+7,base+10,base+13,base+18):
        room.place(holder,0,1.2,z); room.hand(holder,0,1.2,z); room.step(.25)
    room.step(1.6)
    return holder,partner

class MagneticCoopTests(unittest.TestCase):
    def test_physical_three_bridges_shared_exit_and_replay(self):
        room=setup()
        initial_holders=[]
        for section in (1,2,3):
            self.assertEqual(room.owner().test.state().section,section)
            initial_holders.append(int(room.owner().test.bridge().holder))
            finish_section(room)
        self.assertEqual(initial_holders,[1,2,1])
        self.assertEqual(room.owner().test.state().exitReady,1)
        room.place(1,-1.8,1.2,73); room.step(.3)
        self.assertEqual(room.owner().test.state().phase,1)
        room.place(2,1.8,1.2,73); room.step(.05)
        self.assertEqual(room.owner().test.state().phase,2)
        room.step(2)
        self.assertTrue(any(' CLEAR ' in line for line in room.owner().logs))
        self.assertTrue(all(c.test.state().phase==2 for c in room.clients.values()))
        # Standing in the arrival circles never starts an unintended new round.
        for pid in (1,2): room.place(pid,0,1.2,73)
        room.step(.2)
        for pid in (1,2): room.place(pid,-1.8 if pid==1 else 1.8,1.2,73)
        room.step(4)
        self.assertEqual(room.owner().test.state().phase,1)
        self.assertEqual(room.owner().test.state().section,1)
        room.budget()

    def test_one_player_waits_and_solo_actions_cannot_solve(self):
        room=Room(CODE,EXPOSE,(1,)); room.step(9)
        hold(room,1); room.step(4)
        self.assertTrue(room.owner().test.state().paused)
        self.assertEqual(room.owner().test.bridge().stage,0)
        self.assertIn('TWO PLAYERS',room.owner().g.objects.MC_Status.text)
        room=setup()
        # Wrong participant cannot act as the scheduled first holder.
        hold(room,2); room.step(2)
        self.assertEqual(room.owner().test.bridge().stage,0)
        hold(room,1); room.step(.8)
        release(room,1); hold(room,1,True); room.step(1)
        self.assertEqual(room.owner().test.bridge().stage,0)
        self.assertEqual(room.owner().test.state().section,1)

    def test_release_fall_tracking_and_nearest_checkpoint(self):
        room=setup(); holder,partner=outbound(room)
        reset=room.owner().test.state().reset
        room.place(holder,0,-.5,16); room.step(2)
        self.assertGreater(room.owner().test.state().reset,reset)
        self.assertEqual(room.owner().test.bridge().checkpoint,1)
        self.assertAlmostEqual(room.poses[partner]['z'],24)
        self.assertAlmostEqual(room.poses[holder]['z'],11)
        hold(room,partner,True); room.step(.8)
        room.hand(partner,3,1.2,24,tracked=False); room.step(1)
        self.assertEqual(room.owner().test.bridge().bridge,0)
        self.assertEqual(room.owner().test.bridge().checkpoint,1)
        self.assertTrue(any('CHECKPOINT_RETRY' in x for x in room.owner().logs))

    def test_partner_lobby_reconnect_and_new_authority(self):
        room=setup(ids=(2,3)); holder,partner=outbound(room)
        room.step(3)
        room.lobby(partner,True); room.step(2)
        frozen=room.owner().test.bridge().stage
        room.step(2)
        self.assertTrue(room.owner().test.state().paused)
        self.assertEqual(room.owner().test.bridge().stage,frozen)
        room.lobby(partner,False); room.step(5)
        self.assertFalse(room.owner().test.state().paused)
        self.assertEqual(room.owner().test.bridge().checkpoint,1)
        room.add(1); room.step(7)
        self.assertEqual(room.owner().id,1)
        self.assertEqual(room.owner().test.bridge().checkpoint,1)
        self.assertEqual(set((room.owner().test.state().duo[1],room.owner().test.state().duo[2])),{2,3})
        room.remove(1); room.step(4)
        room.remove(2); room.step(2)
        self.assertTrue(room.owner().test.state().paused)
        room.add(4); room.step(6)
        self.assertFalse(room.owner().test.state().paused)
        self.assertEqual(room.owner().test.bridge().checkpoint,1)
        room.budget()

    def test_delayed_duplicate_lost_packets_retry_panel_and_schema(self):
        room=setup(); room.delay=.14; room.duplicate=True; room.reorder=True
        holder,partner=outbound(room)
        room.step(4)
        # Invalid retry intent must not change the subsection.
        client=room.clients[partner]
        state=client.test.state()
        before=room.owner().test.state().reset
        client.test.net.input(client.test.net,2,state.section,state.reset,0)
        room.step(1)
        self.assertEqual(room.owner().test.state().reset,before)
        # A real visible-pad contact retries the current half and keeps the partner's unlock.
        room.place(holder,-4.5,1.2,9); room.hand(holder,-4.5,1.2,9); room.step(2)
        self.assertGreater(room.owner().test.state().reset,before)
        self.assertEqual(room.owner().test.bridge().checkpoint,1)
        room.drop=lambda sender,packet:packet[5]==1
        room.step(2); room.drop=None; room.step(5)
        signatures=[]
        for client in room.clients.values():
            state,b=client.test.state(),client.test.bridge()
            signatures.append((state.phase,state.section,state.reset,state.duo[1],state.duo[2],b.stage,b.checkpoint,b.bridge))
        self.assertEqual(signatures[0],signatures[1])
        room.budget()

if __name__=='__main__':
    unittest.main(verbosity=2)
