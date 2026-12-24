import importlib.util
from pathlib import Path
import unittest
import os
ROOT=Path(__file__).resolve().parents[2]
spec=importlib.util.spec_from_file_location('echo_duo_fixture',Path(__file__).with_name('test_duo.py'))
f=importlib.util.module_from_spec(spec);spec.loader.exec_module(f)
p=ROOT/'Assets/Port'
f.SOURCE='\n'.join((p/n).read_text(encoding='utf-8-sig') for n in ('HandHit.txt','MultiplayerCommon.txt','CompanionCommon.txt','EchoBot/EchoBotDriver.txt','EchoBot/EchoBotRun.txt'))
if os.environ.get('ECHO_BOT_SOURCE'):
    f.SOURCE=Path(os.environ['ECHO_BOT_SOURCE']).read_text(encoding='utf-8-sig')

_original_init=f.Client.__init__
def marker_client(self,actor):
    _original_init(self,actor)
    for name in ('CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'):
        self.g.create(name,0,1,5)
f.Client.__init__=marker_client

class BotTests(unittest.TestCase):
    def test_human_all_roles_replay(self):
        r=f.Room((1,));r.start();c=r.clients[0]
        for stage in (1,2,3):
            z=6+(stage-1)*15
            for frame in range(1100):
                if stage==2:
                    rz=min(z+11,z+frame*.028)
                    r.pose(1,-2.2,1.2,rz)
                    if rz==z+11:r.hand(1,-2.2,1.15,rz)
                else:
                    r.pose(1,0,1.2,z)
                    r.hand(1,.45 if frame%45==1 else .3,1.2,z+.35)
                r.step()
                self.assertEqual(c.state.phase,1,c.logs[-12:])
                if c.state.stage>stage:break
            self.assertEqual(c.state.stage,stage+1,c.logs[-12:]);r.step(110)
        for frame in range(650):
            r.pose(1,-1.4,1.2,min(51,36+frame*.028));r.step()
            if c.state.phase==3:break
        self.assertEqual(c.state.phase,3)
        r.consent();self.assertEqual(c.state.phase,1);self.assertEqual(c.state.stage,1)
    def test_idle_tracking_and_real_handover(self):
        r=f.Room((1,));r.start();c=r.clients[0];r.step(300)
        self.assertTrue(c.g.objects.CompanionBody.visible)
        self.assertIn('SOLO + BOT',c.g.objects.CompanionStatus.text)
        self.assertEqual(c.state.stage,1)
        r.hand(1,None,0,0);r.step(20);self.assertEqual(c.state.phase,4)
        r.hand(1,.3,1.2,6);r.consent();self.assertEqual(c.state.phase,1)
        r.clients.append(f.Client(2));r.roster((1,2));r.step(150)
        self.assertTrue(all(x.state.phase==4 for x in r.clients))
        self.assertFalse(c.g.objects.CompanionBody.visible)
        self.assertTrue(all(x.state.ids[1]<9999000 and x.state.ids[2]<9999000 for x in r.clients))
        r.consent();self.assertTrue(all(x.state.phase==1 for x in r.clients))
        r.clients.pop();r.roster((1,));r.step(180);r.consent();self.assertEqual(c.state.phase,1)

if __name__=='__main__':
    suite=unittest.TestLoader().loadTestsFromTestCase(BotTests)
    for name in unittest.TestLoader().getTestCaseNames(f.EchoDuoTests):
        if name!='test_solo_cannot_start_or_clear':suite.addTest(f.EchoDuoTests(name))
    result=unittest.TextTestRunner(verbosity=2).run(suite)
    raise SystemExit(not result.wasSuccessful())
