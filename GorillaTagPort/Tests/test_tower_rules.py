"""Independent SDK clients using the real Tower adapter and PortNet transport."""
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / '.codex/test-deps'))
from lupa import LuaRuntime

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'Tests'))
from check_exports import compose

SOURCE = compose('Tower')
SDK = '''
local mt={}; mt.__index=mt
Vec3={new=function(x,y,z) return setmetatable({x=x,y=y,z=z},mt) end}
function mt.__add(a,b) return Vec3.new(a.x+b.x,a.y+b.y,a.z+b.z) end
function mt.__sub(a,b) return Vec3.new(a.x-b.x,a.y-b.y,a.z-b.z) end
function mt.__mul(a,b) return Vec3.new(a.x*b,a.y*b,a.z*b) end
function mt:length() return math.sqrt(self:dot(self)) end
function mt:dot(v) return self.x*v.x+self.y*v.y+self.z*v.z end
os.clock=function() return testClock end
testClock=0; Players={}; PlayerSettings={}; labels={}; sdkPlayers={}
GameObject={findGameObject=function(name)
    if name=='PortOrigin' then return {position=Vec3.new(0,0,0)} end
    return {setText=function(self,text) labels[name]=text end}
end}
function dataLoad() return {towerBest='old corrupt save'} end
function dataSave(data) end
function startVibration(a,b,c) end
function setPlayerPosition(p,keep) teleport(p.x,p.y,p.z) end
function sdkPose(id,x,y,z,lobby,tracked)
    local p=sdkPlayers[id]
    if not p then p={playerID=id,playerName='Player '..id}; sdkPlayers[id]=p end
    p.bodyPosition=Vec3.new(x,y,z); p.isInVStump=lobby
    p.leftHandPosition=tracked and Vec3.new(x-.3,y,z) or nil
    p.rightHandPosition=tracked and Vec3.new(x+.3,y,z) or nil
end
'''


class Room:
    def __init__(self, ids=(1, 2)):
        self.time = 0.0
        self.clients = {}
        self.poses = {}
        self.queue = []
        self.sent = []
        self.delay = 0.0
        self.reorder = False
        self.drop_rows = False
        self.drop_signals = False
        for player_id in ids:
            self.add(player_id)

    def add(self, player_id):
        lua = LuaRuntime(unpack_returned_tuples=True)
        logs = []
        self.clients[player_id] = (lua, logs)
        lua.globals().print = lambda message: logs.append(str(message))
        lua.execute(SDK)
        lua.globals().emitEvent = lambda tag, data: self.emit(player_id, tag, data)
        lua.globals().teleport = lambda x, y, z: self.place(player_id, x, y, z)
        self.poses[player_id] = (0, 1.2, 5, False, True)
        self.refresh()
        lua.globals().LocalPlayer = lua.globals().sdkPlayers[player_id]
        lua.execute(SOURCE + '\nTowerTest={state=function() return race end,net=net,apply=applySnapshot}')

    def refresh(self):
        for lua, _ in self.clients.values():
            roster = lua.table()
            for slot, (player_id, pose) in enumerate(sorted(self.poses.items()), 1):
                lua.globals().sdkPose(player_id, *pose)
                roster[slot] = lua.globals().sdkPlayers[player_id]
            lua.globals().Players = roster

    def place(self, player_id, x, y, z, lobby=False, tracked=True):
        self.poses[player_id] = (x, y, z, lobby, tracked)
        self.refresh()

    def remove(self, player_id):
        del self.poses[player_id]
        del self.clients[player_id]
        self.refresh()

    @staticmethod
    def encode(value):
        if isinstance(value, (int, float)):
            return value
        if value['playerID'] is not None:
            return ('player', value['playerID'])
        if value['x'] is not None:
            return ('vec', value['x'], value['y'], value['z'])
        raise AssertionError(f'unsupported wire value {value}')

    def decode(self, lua, value):
        if isinstance(value, tuple):
            if value[0] == 'player':
                return lua.globals().sdkPlayers[value[1]]
            return lua.globals().Vec3.new(*value[1:])
        return value

    def emit(self, sender, tag, data):
        assert tag == 'SingleTowerNet'
        assert len(data) == 10
        payload = tuple(self.encode(data[index]) for index in range(1, 11))
        assert all(not isinstance(value, tuple) or value[0] != 'player' for value in payload[7:]), 'Tower snapshot retained a live Player'
        self.sent.append((self.time, sender, tag, payload))
        if self.drop_rows and payload[5] == 1:
            return
        if self.drop_signals and payload[5] == 5:
            return
        extra = 0.22 if self.reorder and payload[5] == 0 else 0
        for receiver in self.clients:
            if receiver != sender:
                self.queue.append((self.time + self.delay + extra, receiver, tag, payload))

    def deliver(self):
        due = [item for item in self.queue if item[0] <= self.time]
        self.queue = [item for item in self.queue if item[0] > self.time]
        for _, receiver, tag, payload in due:
            if receiver not in self.clients:
                continue
            lua = self.clients[receiver][0]
            data = lua.table_from([self.decode(lua, value) for value in payload])
            lua.globals().onEvent(tag, data)

    def advance(self, seconds):
        for _ in range(round(seconds / .05)):
            self.time += .05
            self.deliver()
            for lua, _ in list(self.clients.values()):
                lua.globals().testClock = self.time
                lua.globals().tick()
            self.deliver()
        for _, logs in self.clients.values():
            assert not any('RUNTIME_ERROR' in line for line in logs), logs[-10:]

    def state(self, player_id=1):
        return self.clients[player_id][0].globals().TowerTest.state()

    def rows(self, player_id=1):
        return {row.id: row for row in self.state(player_id).rows.values()}

    def durable(self, player_id):
        state = self.state(player_id)
        return (state.stage, state.phase, state.serial,
                tuple((row.id, row.active, row.rank, row.reset) for row in state.rows.values()))

    def assert_converged(self):
        states = [self.durable(player_id) for player_id in self.clients]
        assert len(set(states)) == 1, states

    def assert_budget(self):
        for sender in self.clients:
            times = [time for time, player, _, _ in self.sent if player == sender]
            assert all(sum(start <= time < start + 1 for time in times) <= 14 for start in times)

    def start(self):
        self.wait_for(lambda: self.state(min(self.clients)).phase == 2)
        self.advance(1.5)
        self.assert_converged()

    def wait_for(self, predicate, timeout=15):
        for _ in range(round(timeout / .1)):
            if predicate():
                return
            self.advance(.1)
        raise AssertionError('Room did not reach the expected state')

    def finish(self, player_id, stage):
        self.place(player_id, (stage - 1) * 12, 13.6 + (stage - 1) * 2.6, 6)
        self.advance(.15)


class TowerRaceTests(unittest.TestCase):
    def test_first_countdown_donation_after_participant_departure(self):
        room = Room((2, 3, 4))
        room.wait_for(lambda: room.state(2).phase == 1)
        self.assertGreater(room.clients[2][0].globals().TowerTest.net.round, 0)
        serial = room.state(2).serial
        room.advance(1)
        room.remove(4)
        room.add(1)
        room.advance(4)
        room.wait_for(lambda: all(room.state(player_id).phase == 2 for player_id in room.clients))
        self.assertEqual(room.state(1).serial, serial)
        self.assertEqual(room.state(1).phase, 2)
        self.assertEqual(room.rows(1)[4].active, 0)
        self.assertNotIn(1, room.rows(1))
        room.assert_converged()

    def test_result_donation_retains_departed_finishers(self):
        room = Room((2, 3))
        room.start()
        room.finish(3, 1)
        room.finish(2, 1)
        room.advance(1.5)
        serial = room.state(2).serial
        room.remove(3)
        room.advance(1)
        room.add(1)
        room.advance(3)
        self.assertEqual(room.state(1).phase, 3)
        self.assertEqual(room.state(1).serial, serial)
        self.assertEqual(room.rows(1)[3].rank, 1)
        self.assertEqual(room.rows(1)[3].active, 0)
        room.assert_converged()

    def test_cancelled_wait_donation_and_fresh_countdown(self):
        room = Room((2, 3))
        room.wait_for(lambda: room.state(2).phase == 1)
        room.remove(3)
        room.place(2, 0, 1, 2)
        room.advance(1)
        serial = room.state(2).serial
        self.assertEqual(room.state(2).phase, 0)
        self.assertGreater(room.clients[2][0].globals().TowerTest.net.round, 0)
        room.add(1)
        room.advance(3)
        self.assertEqual(room.state(1).serial, serial)
        self.assertEqual(room.state(1).phase, 0)
        self.assertEqual(room.rows(1)[3].active, 0)
        room.assert_converged()
        room.place(2, 0, 1, 5)
        room.start()
        self.assertGreater(room.state(1).serial, serial)
        self.assertEqual(set(room.rows(1)), {1, 2})

    def test_four_racers_capacity_goal_bounds_and_stale_go(self):
        room = Room((1, 2, 3, 4, 5))
        room.start()
        self.assertEqual(set(room.rows()), {1, 2, 3, 4})
        room.place(5, 0, -4, 5)
        room.advance(.2)
        self.assertGreater(room.poses[5][1], 0)
        room.place(1, 5, 14, 6)
        room.advance(.2)
        self.assertEqual(room.rows()[1].rank, 0)
        old_go = next(item for item in room.sent if item[3][5] == 5)
        for player_id in (4, 3, 2, 1):
            room.finish(player_id, 1)
        room.advance(1)
        room.assert_converged()
        self.assertEqual([room.rows()[index].rank for index in (4, 3, 2, 1)], [1, 2, 3, 4])
        room.advance(12)
        for receiver in (2, 3, 4, 5):
            room.queue.append((room.time, receiver, old_go[2], old_go[3]))
        room.advance(1)
        self.assertEqual(room.state().stage, 2)
        room.assert_converged()
        room.assert_budget()

    def test_go_loss_snapshot_recovery_and_invalid_game_snapshot(self):
        room = Room()
        room.drop_signals = True
        room.start()
        lua = room.clients[2][0]
        before = room.durable(2)
        lua.execute('TowerTest.apply({[1]={7,8,9}})')
        self.assertEqual(before, room.durable(2))
        self.assertTrue(any('SNAPSHOT_INVALID' in line for line in room.clients[2][1]))
        room.place(2, 0, 5, 6)
        room.advance(1)
        self.assertEqual(room.rows()[2].height, 5)
        room.assert_converged()

    def test_lower_id_late_join_preserves_race(self):
        room = Room((2, 3))
        room.start()
        room.finish(3, 1)
        room.advance(2)
        room.add(1)
        room.advance(6)
        self.assertEqual(room.state(1).phase, 2)
        self.assertEqual(room.rows(1)[3].rank, 1)
        room.assert_converged()

    def test_two_clients_falls_ranks_three_towers_and_restart(self):
        room = Room()
        room.start()
        room.place(1, 0, 7, 6)
        room.place(2, 0, 4, 6)
        room.advance(1)
        room.place(1, 0, -4, 6)
        room.advance(1.5)
        self.assertEqual(room.rows()[1].reset, 2)
        self.assertEqual(room.rows()[2].reset, 1)
        self.assertLess(room.poses[1][1], 3)
        room.finish(2, 1)
        room.finish(1, 1)
        room.advance(1)
        room.assert_converged()
        self.assertEqual(room.rows()[2].rank, 1)
        self.assertEqual(room.rows()[1].rank, 2)
        for stage in (2, 3):
            room.advance(12)
            self.assertEqual(room.state().stage, stage)
            self.assertEqual(room.state().phase, 2)
            room.finish(1, stage)
            room.finish(2, stage)
            room.advance(1)
            room.assert_converged()
        self.assertEqual(room.state().phase, 4)
        room.advance(17)
        self.assertEqual(room.state().stage, 1)
        self.assertEqual(room.state().phase, 2)
        room.assert_converged()
        room.assert_budget()

    def test_join_leave_authority_and_tracking(self):
        room = Room((1, 2, 3))
        room.start()
        room.add(4)
        room.advance(2)
        self.assertNotIn(4, room.rows())
        room.place(2, 0, 6, 6, tracked=False)
        room.advance(1)
        self.assertTrue(any('TRACKING_LOST' in line for line in room.clients[2][1]))
        room.remove(1)
        room.advance(3)
        self.assertTrue(room.clients[2][0].globals().TowerTest.net.isAuthority(room.clients[2][0].globals().TowerTest.net))
        self.assertEqual(room.rows(2)[1].active, 0)
        room.finish(2, 1)
        room.finish(3, 1)
        room.advance(12)
        self.assertIn(4, room.rows(2))
        self.assertEqual(room.state(2).stage, 2)
        room.assert_converged()
        room.assert_budget()

    def test_duplicate_delayed_loss_and_prior_owner_packets(self):
        room = Room()
        room.delay = .1
        room.reorder = True
        room.start()
        old = next(item for item in room.sent if item[3][5] == 2)
        room.drop_rows = True
        room.place(1, 0, 8, 6)
        room.advance(2)
        room.drop_rows = False
        room.advance(3)
        room.assert_converged()
        for _ in range(3):
            room.queue.append((room.time, 2, old[2], old[3]))
        room.advance(.2)
        self.assertTrue(any('NET_REJECT' in line for line in room.clients[2][1]))
        room.remove(1)
        room.advance(2)
        room.queue.append((room.time, 2, old[2], old[3]))
        room.advance(.2)
        self.assertEqual(room.state(2).phase, 2)
        room.assert_budget()

    def test_countdown_cancel_timeout_and_lobby_rejoin(self):
        room = Room()
        room.wait_for(lambda: room.state().phase == 1)
        self.assertEqual(room.state().phase, 1)
        room.place(2, 0, 1, 5, lobby=True)
        room.advance(2)
        self.assertEqual(room.state().phase, 0)
        room.place(2, 0, 1, 5)
        room.advance(6)
        self.assertEqual(room.state().phase, 2)
        room.advance(181)
        self.assertEqual(room.state().phase, 3)
        room.assert_converged()
        room.assert_budget()


if __name__ == '__main__':
    unittest.main()
