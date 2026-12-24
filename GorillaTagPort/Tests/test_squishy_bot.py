from pathlib import Path
import importlib.util,json,unittest,os
R=Path(__file__).resolve().parents[1]
s=importlib.util.spec_from_file_location('coop_base',R/'Tests/test_squishy_coop.py');base=importlib.util.module_from_spec(s);s.loader.exec_module(base)
cfg=json.loads((R/'Assets/Port/SquishyBot/Sources.json').read_text());parts=[]
for i,name in enumerate(cfg['scripts']):
 parts.append((R/'Assets/Port'/name).read_text(encoding='utf-8-sig'))
 if i==0:parts.append('build = "'+cfg['version']+'"')
base.sdk.SOURCE=(Path(os.environ['SQUISHY_BOT_SOURCE']).read_text(encoding='utf-8-sig')
                 if os.environ.get('SQUISHY_BOT_SOURCE') else '\n'.join(parts))
base.sdk.EXPOSE=base.sdk.EXPOSE.replace('snapshot=rows','companion=companion,snapshot=rows')
class BotTests(unittest.TestCase):
 def test_human_inputs_all_roles_and_replay(self):
  r=base.Room(1);r.step(5);a=r.clients[0];self.assertTrue(a.api.companion.active)
  r.step(3);self.assertEqual(r.state().phase,0)
  for level in (1,2,3):
   r.pose(1,'bodyPosition',(-1.3,1.2,4));r.step(2);self.assertEqual(r.state().level,level);self.assertEqual(r.state().phase,1)
   r.pose(1,'bodyPosition',(-.6,1.2,7));r.pose(1,'leftHandPosition',(-.8,1,7));r.pose(1,'rightHandPosition',(-.8,1,7));r.step(2)
   if level!=2:
    r.pose(1,'rightHandPosition',(0,1,7));r.step(1)
    self.assertGreater(a.model.buff,0)
    r.pose(1,'rightHandPosition',(0,1,7.12));r.step(.02)
   else:
    self.assertEqual(a.model.buff,0)
    r.step(3);self.assertEqual(r.state().combat,0);self.assertEqual(r.state().phase,1)
    r.pose(1,'leftHandPosition',(.155,1.0075,6.755));r.step(.1)
    r.pose(1,'leftHandPosition',(.655,1.0075,6.755));r.step(.1)
   r.step(42);self.assertIn(r.state().phase,(2,3))
  r.pose(1,'bodyPosition',(-1.3,1.2,4));r.step(2);self.assertEqual(r.state().level,1);self.assertEqual(r.state().phase,1)
 def test_tracking_and_real_handover(self):
  r=base.Room(1);r.step(5);a=r.clients[0];r.pose(1,'bodyPosition',(-1.3,1.2,4));r.step(2)
  r.pose(1,'leftHandPosition',None);elapsed=r.state().elapsed;r.step(3);self.assertEqual(r.state().elapsed,elapsed)
  r.pose(1,'leftHandPosition',(-.6,1,7));r.join(2);r.step(5);self.assertFalse(a.api.companion.active)
  self.assertEqual(set(r.state().duo.values()),{1,2});r.leave(2);r.step(5);self.assertTrue(a.api.companion.active)
 def test_two_human_regression(self):
  for name in ('test_actual_two_player_three_round_role_swap_and_joint_replay',
               'test_missing_origin_logs_once_and_heartbeat_preserves_fault'):
   getattr(base.CooperativeTests(name),name)()
 def test_delayed_duplicate_packets_and_lobby_bot_replacement(self):
  r=base.Room(2);r.delay=.12;r.duplicate=True;r.reorder=True
  r.start();r.pick();r.charge();r.drop_next_signal=True;r.drop_next_row=True
  r.throw();r.step(38);self.assertEqual(r.state().phase,2)
  for c in r.clients:c.g.people[2].isInVStump=True
  r.step(4);self.assertTrue(r.clients[0].api.companion.active)
  self.assertEqual(r.state().phase,2);self.assertEqual(r.state().level,1)
  for c in r.clients:c.g.people[2].isInVStump=False
  r.step(6);self.assertFalse(r.clients[0].api.companion.active)
  self.assertEqual(r.state().phase,2);self.assertEqual(set(r.state().duo.values()),{1,2})
  r.ready();self.assertEqual(r.state().level,2);r.budget()
 def test_authority_leaves_bot_and_real_partner_returns(self):
  r=base.Room(2);r.start();r.pick();r.charge();level=r.state().level
  r.leave(1);r.step(6);a=r.clients[0]
  self.assertTrue(a.api.net.isAuthority(a.api.net));self.assertTrue(a.api.companion.active)
  self.assertEqual(r.state().level,level);self.assertEqual(set(r.state().duo.values()),{2,9999000})
  self.assertEqual(a.model.ownerID,0);self.assertEqual(a.model.buff,0)
  r.join(3);r.step(6)
  self.assertFalse(a.api.companion.active);self.assertEqual(set(r.state().duo.values()),{2,3})
  self.assertEqual(r.state().level,level)
  r.win();r.budget()
if __name__=='__main__':unittest.main(verbosity=2)
