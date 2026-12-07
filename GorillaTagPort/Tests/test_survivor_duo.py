"""Two SDK clients must perform their own roles with actual body/hand poses."""
from pathlib import Path
import sys
import unittest

ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'Tests'))
from multiplayer_harness import Room

sys.path.insert(0,str(ROOT/'Tools/SurvivorArena/duo'))
from compose import compose
CODE=compose()
EXPOSE='return {state=S,net=net}'

def room(ids=(1,2)):
    result=Room(CODE,EXPOSE,ids=ids)
    result.step(2)
    for client in result.clients.values():
        text=client.g.objects.SurvivorStatus.text
        if text:
            assert len(text.split('\n'))<=3 and all(len(line)<=36 and line.isascii() for line in text.split('\n'))
    return result

def both_entry(r):
    for actor in r.clients:
        r.place(actor,0,1.2,4)
        r.hand(actor,.3,1.2,4)
    r.step(2)

def state(r):return r.owner().test.state

def actor_slots(r):
    s=state(r)
    return [s.members[i].id for i in (1,2)]

def guard_and_striker(r):
    s=state(r);actors=actor_slots(r)
    return (actors[0],actors[1]) if s.wave%2==1 else (actors[1],actors[0])

def pose(r,actor,x,y,z,guard=False,rescue=False,hand_z=None):
    r.place(actor,x,y,z)
    r.hand(actor,x+.3 if not rescue else x-.2,y,z if hand_z is None else hand_z)
    # Harness left hand is at body.x-.3/body.y. Both SDK hands remain independent.

def swipe_panel(r,actor):
    pose(r,actor,0,1.2,4,hand_z=4.5);r.step(.04)
    r.hand(actor,0,1.4,3.8);r.step(.04)

def kill_wave(r):
    s=state(r)
    assert s.phase==2
    guard,striker=guard_and_striker(r)
    pose(r,guard,-3,1.2,10)
    # Keep the striker safely away while the shield exposes the first approaching enemy.
    pose(r,striker,2,1.2,10)
    for _ in range(6000):
        s=state(r)
        if s.phase!=2:
            assert s.phase in (3,6),(s.phase,s.score)
            return
        enemies=[s.enemies[i] for i in range(1,9) if s.enemies[i].alive and s.enemies[i].expose>0]
        if enemies:
            e=enemies[0];p=e.position
            # Genuine right-hand sweep at >.8m/s. Body within2.5m, hand path at enemy.
            pose(r,striker,p.x+.9,1.2,p.z)
            r.hand(striker,p.x+.3,1,p.z+.25);r.step(.04)
            r.hand(striker,p.x-.1,1,p.z-.25);r.step(.04)
            pose(r,striker,2,1.2,10)
        else:r.step(.02)
    raise AssertionError('No complete two-role wave')

class DuoTests(unittest.TestCase):
    def test_actual_two_role_three_waves_and_joint_replay(self):
        r=room();both_entry(r)
        for wave in (1,2,3):
            self.assertEqual(state(r).wave,wave)
            kill_wave(r)
            self.assertEqual(state(r).score,2+wave*2)
            r.step(2)
            phases=[client.test.state.phase for client in r.clients.values()]
            self.assertTrue(all(p==phases[0] for p in phases))
            swipe_panel(r,1)
            self.assertNotEqual(state(r).phase,2,'One player cannot advance alone')
            swipe_panel(r,2)
            r.step(2)
            self.assertEqual(state(r).phase,2)
            self.assertEqual(state(r).wave,wave%3+1)
        self.assertTrue(any('ROLE_SWAP' in line for c in r.clients.values() for line in c.logs))
        self.assertTrue(any('COOP_KILL' in line for c in r.clients.values() for line in c.logs))
        r.budget()

    def test_solo_and_unexposed_strike_do_not_clear(self):
        r=room((1,));both_entry(r);r.step(5)
        self.assertEqual(state(r).phase,0);self.assertEqual(state(r).score,0)
        r.add(2);both_entry(r)
        # Guard leaves the ring, partner swings at an unexposed enemy.
        pose(r,1,0,1.2,4)
        e=state(r).enemies[1].position
        pose(r,2,e.x+.5,1.2,e.z);r.step(.1)
        r.hand(2,e.x,1,e.z-.3);r.step(.04)
        self.assertEqual(state(r).score,0)
        self.assertTrue(any('INPUT_REJECT' in m for m in r.owner().logs))

    def test_down_rescue_with_two_hands(self):
        r=room();both_entry(r)
        guard,striker=guard_and_striker(r)
        # Falling downs the guard. A live partner approaches the clamped marker.
        pose(r,guard,-3,-4,10);r.step(.1)
        self.assertEqual(state(r).members[1].hp,0)
        p=state(r).members[1].down
        pose(r,striker,p.x,1.2,p.z,rescue=True)
        r.step(1.4)
        self.assertEqual(state(r).members[1].hp,0)
        r.step(.3)
        self.assertGreater(state(r).members[1].hp,0)
        self.assertTrue(any('REVIVE' in m for m in r.owner().logs))

    def test_two_down_joint_retry_and_tracking_checkpoint(self):
        r=room();both_entry(r)
        for actor in (1,2):pose(r,actor,0,-4,10)
        r.step(.2);self.assertEqual(state(r).phase,4)
        swipe_panel(r,1);self.assertEqual(state(r).phase,4)
        swipe_panel(r,2);r.step(2);self.assertEqual(state(r).phase,2)
        r.hand(2,0,1,10,tracked=False);r.step(.2)
        self.assertEqual(state(r).phase,5)
        timer=state(r).time;r.step(2);self.assertEqual(state(r).time,timer)
        r.hand(2,0,1,10,tracked=True);both_entry(r)
        self.assertEqual(state(r).phase,2);self.assertEqual(state(r).score,0)
        self.assertTrue(all(state(r).members[i].hp==3 for i in (1,2)))

    def test_lobby_return_and_required_objects(self):
        r=room();both_entry(r)
        r.lobby(2,True);r.step(2)
        self.assertEqual(state(r).phase,5)
        r.lobby(2,False);r.step(3);both_entry(r)
        self.assertEqual(state(r).phase,2)
        missing=Room(CODE,EXPOSE)
        for client in missing.clients.values():
            client.lua.execute('''
local originalFind=GameObject.findGameObject
GameObject.findGameObject=function(name)
    if name=="SurvivorRescue_2" then return nil end
    return originalFind(name)
end
''')
        both_entry(missing);missing.step(6)
        self.assertTrue(all(c.test.state.phase==0 for c in missing.clients.values()))
        self.assertTrue(any('OBJECT_MISSING' in m for c in missing.clients.values() for m in c.logs))

    def test_leave_rejoin_authority_duplicate_delayed_events(self):
        r=room();both_entry(r)
        r.duplicate=True;r.reorder=True;r.delay=.1
        r.remove(1);r.step(3)
        self.assertEqual(state(r).phase,5)
        r.add(1);r.step(5)
        both_entry(r)
        self.assertEqual(state(r).phase,2)
        kill_wave(r);r.step(3)
        self.assertEqual(r.clients[1].test.state.score,r.clients[2].test.state.score)
        # Delayed custom intents cannot kill or vote because authority uses SDK poses.
        peer=r.clients[2]
        peer.test.net.input(peer.test.net,1,0,0,0)
        r.step(.5)
        self.assertEqual(state(r).phase,3)
        self.assertEqual(state(r).members[1].vote,0)
        self.assertEqual(state(r).members[2].vote,0)
        r.budget()

if __name__=='__main__':unittest.main()
