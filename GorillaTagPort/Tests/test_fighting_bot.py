from pathlib import Path
import sys,os,importlib.util,unittest
ROOT=Path(__file__).resolve().parents[1]
p=ROOT/'Assets/Port';out=ROOT/'Reports/Fighting/Coop/FightingBot-current.luau'
out.write_text('\n'.join([(p/'HandHit.txt').read_text(), 'build="1.6.0-bot-qa"', (p/'MultiplayerCommon.txt').read_text(),(p/'CompanionCommon.txt').read_text(),(p/'FightingBot/FightingBot.txt').read_text(),(p/'FightingBot/FightingBotActor.txt').read_text(encoding='utf-8-sig')]),encoding='utf-8')
os.environ['FIGHTING_COOP_TEST_SOURCE']=os.environ.get('FIGHTING_BOT_TEST_SOURCE',str(out))
spec=importlib.util.spec_from_file_location('coop',ROOT/'Tests/test_fighting_coop.py');c=importlib.util.module_from_spec(spec);spec.loader.exec_module(c)
c.f.SDK += r"""
for _,name in ipairs({'CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'}) do
    objects[name]={position=Vec3.new(0,0,0),visible=false,text='',
        setVisibility=function(self,value) self.visible=value end,
        setText=function(self,value) self.text=value end}
end
"""
class BotTests(unittest.TestCase):
 def test_human_all_stages_and_replay(self):
  r=c.Room(1);r.run(5);r.stand();roles=set()
  for stage in range(1,4):
   for hit in range(3):
    roles.add(int(r.state().defender))
    if r.state().defender==1:r.guard()
    while r.state().phase==1:r.run(.02)
    self.assertEqual(r.state().phase,2)
    if r.state().defender==2:r.strike(1)
    else:
     for _ in range(90):
      if r.state().phase!=2:break
      r.run(.02)
    self.assertNotEqual(r.state().phase,2)
   self.assertEqual(r.state().phase,5 if stage==3 else 3)
   r.run(.3);r.hit_plate(1);r.run(.3)
  self.assertEqual(roles,{1,2});self.assertEqual(r.state().stage,1);self.assertEqual(r.state().phase,1)
  r.budget()
 def test_authority_exit_to_remaining_human_bot(self):
  r=c.Room();r.run(4);r.stand()
  r.members.remove(1);r.clients[1].g.LocalPlayer.isInVStump=True;r.clients[1].g.tick();r.run(5)
  self.assertEqual(r.state().ids[1],2)
  self.assertIn(9999000,list(r.state().ids.values()))
  self.assertEqual(r.state().hits,0)
  r.members.append(1);r.clients[1]=c.Client(r,1);r.run(5)
  self.assertNotIn(9999000,list(r.state().ids.values()))
  r.budget()
 def test_idle_tracking_handover(self):
  r=c.Room(1);r.run(5);r.stand();r.run(25)
  self.assertNotEqual(r.state().phase,5);self.assertEqual(r.state().hits,0)
  r.poses[1]['leftHandPosition']=None;r.run(1);self.assertEqual(r.state().reason,2)
  r.poses[1]['leftHandPosition']=(-1,.8,9);r.run(.3)
  r.members.append(2);r.clients[2]=c.Client(r,2);r.run(2)
  self.assertNotIn(9999000,list(r.state().ids.values()))
  r.members.remove(2);r.run(3);self.assertIn(9999000,list(r.state().ids.values()))
class TwoHumanRegression(c.CoopTests):
 test_single_wait_tracking_pause_partner_reentry_and_authority_transfer=None
 test_parry_and_second_checkpoint_departure=None
 def test_checkpoint_human_to_bot_and_back(self):
  r=c.Room();r.run(4);r.stand()
  for _ in range(3):r.linked_hit()
  r.consent();self.assertEqual(r.state().stage,2)
  r.members.remove(2);r.run(3)
  self.assertEqual(r.state().stage,2);self.assertEqual(r.state().hits,0)
  self.assertIn(9999000,list(r.state().ids.values()))
  r.members.append(2);r.clients[2]=c.Client(r,2);r.run(3)
  self.assertEqual(r.state().stage,2);self.assertNotIn(9999000,list(r.state().ids.values()))
if __name__=='__main__':unittest.main(verbosity=2)
