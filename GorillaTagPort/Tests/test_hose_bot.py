"""Single SDK human plus local companion, using the production rules and transport."""
import unittest
import os
from pathlib import Path
import test_hose_coop as base
ROOT=Path(__file__).resolve().parents[1]
def compose():
    if os.environ.get("HOSE_BOT_TEST_SOURCE"):
        return Path(os.environ["HOSE_BOT_TEST_SOURCE"]).read_text(encoding="utf-8-sig")+"\n testCompanion=companion"
    return "\n".join((ROOT/'Assets/Port'/p).read_text(encoding='utf-8-sig') for p in
        ('HandHit.txt','MultiplayerCommon.txt','CompanionCommon.txt','HoseCleanerBot/HoseCleanerBot.txt'))+"\n testCompanion=companion"
base.compose=compose
class Client(base.Client):
    def __init__(self,actor):
        super().__init__(actor)
        self.lua.execute('Quat={fromDirection=function() return {} end}')
        for name in ('CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'):
            self.g.create(name,0,0,0)
class Room(base.Room):
    def __init__(self,actors=(1,)):
        super().__init__(())
        self.clients=[Client(i) for i in actors];self.roster()
    def human_plate(self):
        c=self.clients[0];s=self.owner().state;index=s.index
        pump=(s.index+s.level)%2+1
        human=1 if s.duo[1]==c.actor else 2
        j=index-1;x=-2.5 if j%2==0 else 2.5;z=12+j*8
        if pump==human:
            px=1.8 if j%2==0 else -1.8
            self.pose(c.actor,(px,1,z-2.5),(px,1.1,z-2))
        else:
            self.pose(c.actor,(x,1,z-3),(x,1,z-2));self.step(80)
            self.spraying[c.actor]=(x,1,z-2)
        self.wait(lambda:self.owner().state.index==index+1,limit=1000)
        self.spraying.clear();self.step(20)
class BotTests(unittest.TestCase):
    def test_single_human_all_levels_replay(self):
        r=Room();r.start();c=r.clients[0]
        for level in (1,2,3):
            self.assertEqual(c.state.level,level)
            for _ in range(5):r.human_plate()
            r.pose(1,(0,1,51),(0,1,48));r.wait(lambda:c.state.phase==2,1000)
            r.swipe(1);r.wait(lambda:c.state.phase==1 and c.state.level==level%3+1);r.step(30)
        self.assertEqual(len(c.g.Players),1)
        self.assertEqual(len(c.net.players(c.net)),1)
    def test_idle_tracking_and_real_handover(self):
        r=Room();r.start();c=r.clients[0];r.step(300)
        self.assertEqual(c.state.index,1);self.assertEqual(c.state.dirt[1],1)
        c.g.LocalPlayer.rightHandPosition=None;r.step(60)
        self.assertEqual(c.state.index,1)
        r.pose(1,(-1.5,1,9),(-.3,1,9))
        r.clients.append(Client(2));r.roster();r.step(150)
        self.assertFalse(c.g.testCompanion.active)
        self.assertFalse(c.state.paused)
        r.clean_plate();self.assertEqual(r.owner().state.index,2)
        r.clients.pop();r.roster();r.step(220)
        self.assertTrue(c.g.testCompanion.active)
        self.assertEqual(c.state.index,2)
    def test_existing_two_human_success(self):
        r=Room((1,2));r.start()
        for _ in range(5):r.clean_plate()
        for i in (1,2):r.pose(i,(0,1,51),(0,1,48))
        r.wait(lambda:all(c.state.phase==2 for c in r.clients))
        for i in (1,2):r.swipe(i)
        r.wait(lambda:all(c.state.level==2 for c in r.clients))
    def test_owner_exit_remaining_human_gets_bot(self):
        r=Room((1,2));r.start();r.clean_plate()
        r.clients=[r.clients[1]];r.roster()
        r.wait(lambda:r.clients[0].net.isAuthority(r.clients[0].net) and r.clients[0].g.testCompanion.active,1000)
        r.wait(lambda:not r.owner().state.paused)
        self.assertEqual(r.owner().state.index,2)
        r.human_plate();self.assertEqual(r.owner().state.index,3)
if __name__=='__main__':unittest.main()
