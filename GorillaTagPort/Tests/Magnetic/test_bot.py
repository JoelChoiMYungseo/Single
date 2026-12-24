from pathlib import Path
import importlib.util,json,sys,unittest,os
P=Path(__file__).resolve().parent
spec=importlib.util.spec_from_file_location("coop",P/"test_coop.py")
coop=importlib.util.module_from_spec(spec);spec.loader.exec_module(coop)
r=coop.ROOT
manifest=json.loads((r/"Assets/Port/MagneticBot/Sources.json").read_text())
parts=[]
for f in manifest["scripts"]:
 parts.append((r/"Assets/Port"/f).read_text())
 if f=="HandHit.txt":parts.append('build="2.1.0-bot-qa"')
coop.CODE=coop.PREFIX+"\n".join(parts)
if os.environ.get("MAGNETIC_BOT_SOURCE"):coop.CODE=coop.PREFIX+Path(os.environ["MAGNETIC_BOT_SOURCE"]).read_text(encoding="utf-8-sig")
coop.EXPOSE='return {net=net,state=function() return game end,bridge=function() return bridge end,buddy=buddy}'
class BotTests(unittest.TestCase):
 def test_human_full_course_and_replay(self):
  room=coop.Room(coop.CODE,coop.EXPOSE,(1,));room.step(10)
  room.place(1,-1.8,1.2,4);room.step(5)
  self.assertEqual(room.owner().test.state().phase,1)
  for section in (1,2,3):
   self.assertEqual(room.owner().test.state().section,section)
   base=8+(section-1)*20
   if section%2:
    coop.hold(room,1);room.step(12)
    self.assertEqual(room.owner().test.bridge().bridge,2)
    for z in (base+4,base+7,base+10,base+13,base+18):
     room.place(1,0,1.2,z);room.hand(1,0,1.2,z);room.step(.4)
   else:
    room.step(6)
    for z in (base+4,base+7,base+10,base+13):
     room.place(1,0,1.2,z);room.hand(1,0,1.2,z);room.step(.4)
    coop.hold(room,1,True);room.step(12)
   room.step(2)
  room.place(1,-1.8,1.2,73);room.step(5)
  self.assertEqual(room.owner().test.state().phase,2)
  room.place(1,0,1.2,73);room.step(.3)
  room.place(1,-1.8,1.2,73);room.step(5)
  self.assertEqual(room.owner().test.state().phase,1)
  self.assertEqual(room.owner().test.state().section,1)
 def test_idle_tracking_and_handover(self):
  room=coop.Room(coop.CODE,coop.EXPOSE,(1,));room.step(10)
  room.place(1,-1.8,1.2,4);room.step(5);room.step(20)
  self.assertEqual(room.owner().test.state().section,1)
  self.assertEqual(room.owner().test.bridge().stage,0)
  coop.hold(room,1);room.hand(1,-3,1.2,10,False);room.step(10)
  self.assertEqual(room.owner().test.state().section,1)
  room.add(2);room.step(4)
  self.assertFalse(room.clients[1].test.buddy.active)
  self.assertEqual(set((room.owner().test.state().duo[1],room.owner().test.state().duo[2])),{1,2})
  room.remove(2);room.step(5)
  self.assertTrue(room.owner().test.buddy.active)
  self.assertEqual(len(room.owner().test.net.players(room.owner().test.net)),1)
 def test_authority_reconnect_and_real_pair_regression(self):
  room=coop.setup((2,3));coop.outbound(room);room.step(3)
  room.add(1);room.step(7)
  self.assertEqual(room.owner().id,1)
  self.assertEqual(room.owner().test.bridge().checkpoint,1)
  room.remove(1);room.step(4)
  room.lobby(3,True);room.step(5)
  self.assertTrue(room.owner().test.buddy.active)
  self.assertEqual(room.owner().test.bridge().checkpoint,1)
  room.lobby(3,False);room.step(5)
  self.assertFalse(room.owner().test.buddy.active)
  self.assertEqual(room.owner().test.bridge().checkpoint,1)
  room.budget()
 def test_existing_two_player_success_and_failure(self):
  for name in ('test_physical_three_bridges_shared_exit_and_replay','test_release_fall_tracking_and_nearest_checkpoint','test_delayed_duplicate_lost_packets_retry_panel_and_schema'):
   case=coop.MagneticCoopTests(name)
   case.debug()
if __name__=="__main__":unittest.main(verbosity=2)
