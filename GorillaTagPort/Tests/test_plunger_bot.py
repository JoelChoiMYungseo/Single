import unittest
import os
from pathlib import Path
import test_plunger_coop as fixture
ROOT=fixture.ROOT
def bot_source():
    packaged=os.environ.get('PLUNGER_COOP_SOURCE')
    if packaged:return Path(packaged).read_text(encoding='utf-8-sig')
    return '\n'.join((ROOT/p).read_text(encoding='utf-8') for p in
        ('Assets/Port/MultiplayerCommon.txt','Assets/Port/CompanionCommon.txt','Assets/Port/PlungerBot/PlungerBot.txt'))
fixture.source=bot_source

class BotTests(unittest.TestCase):
    def test_authority_departure_and_return(self):
        room=fixture.Room();room.start();room.section()
        room.active.remove(1);room.step(250)
        self.assertEqual(room.client(2).api.read().stage,2)
        room.active.append(1);room.step(250);room.equal()
        g=room.client(1).api.read()
        self.assertEqual({g.id1,g.id2},{1,2})
        room.swipe(1);room.swipe(2);room.section()
        self.assertEqual(room.client(1).api.read().stage,3)
    def test_human_roles_three_stages_and_replay(self):
        room=fixture.Room((1,));c=room.client(1);room.step(220)
        c.body(0,1.2,3);room.step(100)
        for stage in (1,2,3):
            self.assertEqual(c.api.read().stage,stage)
            z=12+(stage-1)*16
            if stage%2:
                c.body(1.3,1.2,z-2.8);c.hand(1.5,1.3,z-2.8)
                room.step(250)
                self.assertEqual(c.api.read().phase,4,c.logs[-12:])
            else:
                c.body(-2.2,1.2,z-4);c.hand(-2.5,1.5,z-4);room.step(80)
                c.hand(-2.5,1.5,z-3.88);room.step()
                c.hand(-2.5,1.5,z-4.32);room.step(60)
                self.assertEqual(c.api.read().phase,3,c.logs[-8:])
                c.body(0,1.2,34);room.step(40)
            c.body(0,1.2,(18,34,51)[stage-1]);room.step(160)
        self.assertEqual(c.api.read().phase,6)
        room.step(100);self.assertEqual(c.api.read().phase,6)
        room.swipe(1);room.step(100)
        self.assertEqual(c.api.read().phase,2,c.logs[-10:])
        self.assertEqual(c.api.read().stage,1)
    def test_idle_tracking_and_real_handover(self):
        room=fixture.Room((1,));c=room.client(1);room.step(220)
        c.body(0,1.2,3);room.step(100);room.step(300)
        self.assertEqual(c.api.read().shot,0)
        c.g.LocalPlayer.rightHandPosition=None;room.step(100)
        self.assertEqual(c.api.read().shot,0)
        c.hand(.3,1.3,5)
        peer=fixture.Client(room,2);room.clients.append(peer);room.active.append(2);room.step(200)
        self.assertEqual(c.api.read().id2,2)
        self.assertEqual(c.api.read().phase,1)
        room.swipe(1);room.swipe(2);room.section()
        self.assertEqual(c.api.read().stage,2)
        room.active.remove(2);room.step(250)
        self.assertEqual(c.api.read().id2,9999000)
        self.assertEqual(c.api.read().stage,2)
        self.assertEqual(c.api.read().phase,1)

if __name__=='__main__':
    suite=unittest.defaultTestLoader.loadTestsFromTestCase(BotTests)
    for name in ('test_three_joint_checkpoints_role_swap_and_joint_restart',
                 'test_holder_release_failure_and_both_swipe_recovery',
                 'test_duplicate_reverse_signal_loss_and_old_round_packets',
                 'test_late_launch_and_tracking_interruption'):
        suite.addTest(fixture.CoopTests(name))
    result=unittest.TextTestRunner(verbosity=2).run(suite)
    raise SystemExit(not result.wasSuccessful())
