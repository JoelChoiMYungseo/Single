"""Reuse the real two-VM harness with the companion adapter and real human input."""
from pathlib import Path
import unittest
import os,json
from zipfile import ZipFile
import test_tower_coop as original
ROOT=Path(__file__).resolve().parents[1]
original.SOURCE='\n'.join((ROOT/'Assets/Port'/p).read_text(encoding='utf-8-sig') for p in ('CompanionCommon.txt','MultiplayerCommon.txt','TowerBot/TowerBot.txt'))
if os.environ.get('TOWER_BOT_ZIP'):
    with ZipFile(os.environ['TOWER_BOT_ZIP']) as z: original.SOURCE=json.loads(z.read('package.json'))['customGamemodeScript']
Room=original.Room

class TwoHumanRegression(original.TowerCoopTests):
    def test_one_person_and_unassigned_holder_cannot_complete(self):
        r=Room((1,));r.begin();r.advance(30)
        self.assertEqual(r.state().latch,0)
        self.assertNotIn(r.state().phase,(4,6))
    def test_partner_exit_pause_rejoin_and_authority_migration(self):
        r=Room();r.begin();r.hold();r.secure();serial=r.state().serial
        r.remove(1);r.advance(4)
        self.assertGreater(r.state().serial,serial)
        self.assertEqual(r.state().latch,0)
        r.add(3);r.wait(lambda:r.state().phase==2);r.converge()
        self.assertEqual({r.state().a,r.state().b},{2,3})
        r.hold();r.secure();r.reunite()


class BotTests(unittest.TestCase):
    def test_one_human_all_towers_roles_and_replay(self):
        r=Room((1,));r.begin()
        for stage in range(1,4):
            s=r.state();human_holds=s.holder==1
            if human_holds:
                r.hold();r.wait(lambda:r.state().phase==3,40)
                r.climb(1)
            else:
                r.wait(lambda:r.state().open==1,15)
                r.secure()
            r.wait(lambda:r.state().phase in (4,6),40)
            s=r.state();x=(stage-1)*12;y=14.7+(stage-1)*2.6
            r.place(1,x-1,y-.5,6.2);r.hand(1,x-1,y,6.75)
            r.wait(lambda:r.state().stage!=stage or r.state().phase==1,15)
            r.wait(lambda:r.state().phase==2)
        self.assertEqual(r.state().stage,1)
        self.assertEqual(len(r.poses),1)
        r.budget()
    def test_idle_tracking_and_real_partner_handover(self):
        r=Room((1,));r.begin();r.advance(30)
        self.assertEqual(r.state().phase,2)
        r.untrack(1);r.advance(3)
        self.assertEqual(r.state().latch,0)
        r.place(1,0,1.2,4.2);r.add(2);r.advance(4)
        self.assertEqual({r.state().a,r.state().b},{1,2})
        r.remove(2);r.advance(5)
        self.assertIn(9999000,{r.state().a,r.state().b})
        self.assertNotIn(r.state().phase,(4,6))
        r.budget()

if __name__=='__main__':unittest.main()
