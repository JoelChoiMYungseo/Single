"""Exercise practice participation and bounded pose behavior in the SDK mock."""
from pathlib import Path
import sys
import unittest

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'Tests'))
from multiplayer_harness import SDK, LuaRuntime


class CompanionTests(unittest.TestCase):
    def setUp(self):
        self.lua = LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute(SDK)
        self.logs = []
        self.g = self.lua.globals()
        self.g.print = lambda text: self.logs.append(str(text))
        self.bot = self.lua.execute((ROOT / 'Assets/Port/CompanionCommon.txt').read_text(encoding='utf-8')
                                    + '\nreturn SoloCompanion.new("QA")')
        self.human = self.player(1)
        self.g.LocalPlayer = self.human

    def player(self, actor):
        return self.lua.table(playerID=actor, isInVStump=False, bodyPosition=self.vec(0, 1.2, 4),
                              leftHandPosition=self.vec(-.25, 1.2, 4), rightHandPosition=self.vec(.25, 1.2, 4))

    def vec(self, x, y, z):
        return self.g.Vec3.new(x, y, z)

    def sync(self, people, dt=.25):
        self.g.testClock += dt
        return self.bot.sync(self.bot, self.lua.table_from(people), dt, self.vec(0, 0, 0))

    def join(self):
        for _ in range(8):
            self.sync([self.human])
        self.assertTrue(self.bot.active)

    def test_stable_single_player_join_does_not_invent_sdk_members(self):
        self.assertFalse(self.sync([self.human]))
        self.assertFalse(self.bot.active)
        self.join()
        self.assertEqual(len(self.g.Players), 0)
        combined = self.bot.participants(self.bot, self.lua.table_from([self.human]))
        self.assertEqual(len(combined), 2)
        self.assertTrue(self.bot.isBot(self.bot, combined[2]))
        self.assertEqual(sum('BOT_JOIN' in text for text in self.logs), 1)

    def test_real_partner_handover_and_stable_return(self):
        self.join()
        partner = self.player(2)
        self.assertTrue(self.sync([self.human, partner]))
        self.assertFalse(self.bot.active)
        self.assertIsNone(self.bot.actor.bodyPosition)
        self.assertFalse(self.g.objects.CompanionBody.visible)
        self.assertEqual(len(self.bot.participants(self.bot, self.lua.table_from([self.human, partner]))), 2)
        self.sync([self.human])
        self.assertFalse(self.bot.active)
        self.join()
        self.assertEqual(sum('BOT_HANDOVER' in text for text in self.logs), 1)

    def test_tracking_loss_freezes_motion_and_limits_wait_logs(self):
        self.join()
        before = self.bot.actor.bodyPosition
        self.human.leftHandPosition = None
        for _ in range(20):
            self.g.testClock += .1
            self.assertFalse(self.bot.move(self.bot, self.vec(10, 1.2, 4), None, None, .1, 3, 'MOVE'))
        self.assertEqual(self.bot.actor.bodyPosition.x, before.x)
        self.assertEqual(sum('BOT_WAIT_HUMAN' in text for text in self.logs), 1)
        self.assertIn('WAIT FOR HAND TRACKING', self.g.objects.CompanionStatus.text)

    def test_bounded_pose_and_readable_status(self):
        self.join()
        before = self.bot.actor.bodyPosition.x
        self.bot.move(self.bot, self.vec(10, 1.2, 4), None, None, 5, 100, 'GO TO SWITCH')
        self.assertLessEqual(self.bot.actor.bodyPosition.x - before, 1.200001)
        self.bot.status(self.bot, 'R' * 80, 'A' * 80)
        self.bot.render(self.bot)
        rows = self.g.objects.CompanionStatus.text.split('\n')
        self.assertEqual(len(rows), 3)
        self.assertTrue(all(len(row) <= 36 and row.isascii() for row in rows))
        self.assertFalse(self.bot.pose(self.bot, None, None, None, 'BAD POSE'))

    def test_nonlocal_or_lobby_player_does_not_spawn_bot_and_id_collision_is_avoided(self):
        other = self.player(5)
        for _ in range(10):
            self.sync([other])
        self.assertFalse(self.bot.active)
        self.human.isInVStump = True
        for _ in range(10):
            self.sync([self.human])
        self.assertFalse(self.bot.active)
        self.human.isInVStump = False
        self.human.playerID = 9999000
        self.join()
        self.assertNotEqual(self.human.playerID, self.bot.actor.playerID)


if __name__ == '__main__':
    unittest.main(verbosity=2)
