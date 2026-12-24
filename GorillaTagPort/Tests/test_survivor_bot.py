from pathlib import Path
import importlib.util
import sys
import unittest
ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'Tests'))
import test_survivor_duo as base
spec=importlib.util.spec_from_file_location('survivor_bot_compose',ROOT/'Tools/SurvivorArena/bot/compose.py')
module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)
base.CODE=module.compose()

class BotTests(unittest.TestCase):
    def test_human_plays_both_roles_three_waves_and_replay(self):
        r=base.room((1,));base.both_entry(r);r.step(2)
        for wave in (1,2,3):
            self.assertEqual(base.state(r).wave,wave)
            for _ in range(6500):
                s=base.state(r)
                if s.phase in (3,6):break
                self.assertEqual(s.phase,2)
                guard,striker=base.guard_and_striker(r)
                if guard==1:
                    base.pose(r,1,-3,1.2,10);r.step(.04)
                else:
                    targets=[s.enemies[i] for i in range(1,9) if s.enemies[i].alive and s.enemies[i].expose>0]
                    if targets:
                        p=targets[0].position
                        base.pose(r,1,p.x+.9,1.2,p.z)
                        r.hand(1,p.x+.3,1,p.z+.25);r.step(.04)
                        r.hand(1,p.x-.1,1,p.z-.25);r.step(.04)
                        base.pose(r,1,2,1.2,10)
                    else:r.step(.04)
            self.assertIn(base.state(r).phase,(3,6))
            r.step(1);base.swipe_panel(r,1);r.step(3)
            self.assertEqual(base.state(r).phase,2)
            self.assertEqual(base.state(r).wave,wave%3+1)
        self.assertEqual(len(r.clients[1].g.Players),1)
        r.budget()

    def test_bot_revives_human_using_pose(self):
        r=base.room((1,));base.both_entry(r);r.step(2)
        base.pose(r,1,-3,-4,10);r.step(.1)
        self.assertEqual(base.state(r).members[1].hp,0)
        r.step(4)
        self.assertGreater(base.state(r).members[1].hp,0)
        self.assertTrue(any('REVIVE' in line for line in r.clients[1].logs))

    def test_idle_tracking_and_real_partner_handover(self):
        r=base.room((1,));r.step(5)
        self.assertEqual(base.state(r).phase,0)
        base.both_entry(r);r.step(2)
        base.pose(r,1,2,1.2,4);r.step(2)
        self.assertEqual(base.state(r).score,0)
        r.hand(1,0,1,4,tracked=False);r.step(1)
        self.assertEqual(base.state(r).phase,5)
        r.hand(1,0,1,4,tracked=True)
        r.add(2);r.step(3)
        self.assertTrue(all(base.state(r).members[i].id<9999000 for i in (1,2)))
        base.both_entry(r);self.assertEqual(base.state(r).phase,2)
        r.remove(2);r.step(4)
        self.assertEqual(base.state(r).phase,5)
        base.both_entry(r);r.step(2);self.assertEqual(base.state(r).phase,2)
        self.assertTrue(any(base.state(r).members[i].id==9999000 for i in (1,2)))

if __name__=='__main__':
    suite=unittest.defaultTestLoader.loadTestsFromTestCase(BotTests)
    for name in ('test_actual_two_role_three_waves_and_joint_replay','test_down_rescue_with_two_hands',
                 'test_two_down_joint_retry_and_tracking_checkpoint','test_lobby_return_and_required_objects',
                 'test_leave_rejoin_authority_duplicate_delayed_events'):
        suite.addTest(base.DuoTests(name))
    result=unittest.TextTestRunner(verbosity=2).run(suite)
    raise SystemExit(not result.wasSuccessful())
