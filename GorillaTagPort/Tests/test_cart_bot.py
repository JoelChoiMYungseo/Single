from pathlib import Path
import sys,unittest,os,json
from zipfile import ZipFile
sys.path.insert(0,str(Path(__file__).parent))
import test_cart_coop as base
ROOT=base.ROOT
base.fixture.SOURCE='\n'.join((ROOT/'Assets/Port'/f).read_text(encoding='utf-8-sig') for f in ('HandHit.txt','MultiplayerCommon.txt','CompanionCommon.txt','CartBot/CartBot.txt'))+'\nlocal Cart=Coop'
if os.environ.get('CART_BOT_PACKAGE'):
 with ZipFile(os.environ['CART_BOT_PACKAGE']) as archive:
  base.fixture.SOURCE=json.loads(archive.read('package.json'))['customGamemodeScript']+'\nlocal Cart=Coop'
base.fixture.MOCK+='''
for _,n in ipairs({'CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'}) do create(n,0,1,3) end
'''
Room=base.Room
class BotTests(unittest.TestCase):
 def test_human_inputs_three_legs_and_replay(self):
  r=Room(1);r.step(6);self.assertEqual(r.view().phase,1)
  for stage in (1,2,3):
   r.swipe(1,'CartCoopReady_1');r.step(1);self.assertEqual(r.view().phase,2)
   if stage==2:
    z=36;r.move_path(1,(5.2,5-(z-35)*.13165,z))
    r.swipe(1,'CartCoopSwitch_2');r.step(6)
   else:
    z=stage*20
    r.move_path(1,(-1.4,5-(z-35)*.13165,z-3),2)
    r.step(2)
    r.move_path(1,(-1.4,5-(z-35)*.13165,z),1)
    if stage==3:
     r.move_path(1,(0,1.2,68.5),2);r.step(5)
   r.step(1);self.assertEqual(r.view().done,stage)
  self.assertEqual(r.view().phase,3)
  r.step(3);self.assertEqual(r.view().phase,3)
  r.swipe(1,'CartCoopReplay_1');r.step(2)
  self.assertEqual(r.view().phase,1);self.assertEqual(r.view().done,0)
 def test_real_pair_regression(self):
  for name in ('test_two_people_roles_three_legs_and_replay','test_duplicates_loss_tracking_and_old_intent'):
   case=base.CooperativeTests(name);getattr(case,name)()
 def test_authority_exit_bot_then_new_real_partner(self):
  r=Room((2,3));r.join();r.ready_pair();r.open_route();r.carry()
  del r.clients[2];del r.world[2];r.step(5)
  self.assertEqual(r.view(3).done,1);self.assertEqual(r.view(3).phase,1)
  self.assertIn(9999000,(r.view(3).id1,r.view(3).id2))
  r.world[1]=(100,1.2,203);r.add(1);r.step(9);r.consistent()
  self.assertEqual(r.view().done,1)
  self.assertNotIn(9999000,(r.view().id1,r.view().id2))
  r.ready_pair();r.open_route();r.carry();self.assertEqual(r.view().done,2)
 def test_idle_tracking_and_real_handover(self):
  r=Room(1);r.step(8);self.assertEqual(r.view().phase,1)
  r.step(10);self.assertEqual(r.view().done,0);self.assertEqual(r.view().ready2,0)
  r.swipe(1,'CartCoopReady_1');r.step(2)
  r.clients[1][1].LocalPlayer.leftHandPosition=None;r.clients[1][1].LocalPlayer.rightHandPosition=None
  r.step(4);self.assertEqual(r.view().done,0)
  r.world[2]=(100,1.2,203);r.add(2);r.step(7)
  self.assertEqual(r.view().id2,2);self.assertEqual(r.view().phase,1)
  self.assertNotIn(9999000,(r.view().id1,r.view().id2))
  del r.clients[2];del r.world[2];r.step(6)
  self.assertEqual(r.view().id2,9999000);self.assertEqual(r.view().done,0)
if __name__=='__main__':unittest.main()
