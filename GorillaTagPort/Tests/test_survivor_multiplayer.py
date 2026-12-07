"""Independent SDK clients executing the actual cooperative Survivor Luau and transport."""
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT.parent / '.codex/test-deps'))
from lupa import LuaRuntime

# Isolated SDK objects and vector arithmetic, with a separate copy per Lua VM.
MOCK = """
local mt={}; mt.__index=mt
Vec3={new=function(x,y,z) return setmetatable({x=x,y=y,z=z},mt) end}
function mt.__add(a,b) return Vec3.new(a.x+b.x,a.y+b.y,a.z+b.z) end
function mt.__sub(a,b) return Vec3.new(a.x-b.x,a.y-b.y,a.z-b.z) end
function mt.__mul(a,b) return Vec3.new(a.x*b,a.y*b,a.z*b) end
function mt.__div(a,b) return Vec3.new(a.x/b,a.y/b,a.z/b) end
function mt:length() return math.sqrt(self.x*self.x+self.y*self.y+self.z*self.z) end
function mt:dot(b) return self.x*b.x+self.y*b.y+self.z*b.z end
function mt:getSafeNormal() local n=self:length(); return n>0 and self/n or Vec3.new(0,0,0) end
clock=0; os.clock=function() return clock end
objects={}; vibrations=0
function create(name,x,y,z)
    local object={position=Vec3.new(x,y,z),visible=true}
    function object:setVisibility(value) self.visible=value end
    function object:setText(value) self.text=value end
    objects[name]=object
    return object
end
GameObject={findGameObject=function(name) return objects[name] end}
function setPlayerPosition(position,keepVelocity) LocalPlayer.bodyPosition=position end
function startVibration() vibrations=vibrations+1 end
function place(x,y,z)
    LocalPlayer={bodyPosition=Vec3.new(x,y,z),velocity=Vec3.new(0,0,0),
        leftHandPosition=Vec3.new(-.3,1,5),rightHandPosition=Vec3.new(.3,1,5),
        leftHandRotation={},rightHandRotation={},isInVStump=false}
end
"""
sys.path.insert(0, str(ROOT / 'Tests'))
from check_exports import compose
SOURCE = compose('Survivor')


class Client:
    def __init__(self, actor, room):
        self.actor = actor
        self.room = room
        self.outbox = []
        self.sent = []
        self.logs = []
        self.lua = LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute(MOCK)
        self.g = self.lua.globals()
        self.g.print = lambda text: self.logs.append(str(text))
        self.g.emitEvent = self.emit
        self.lua.execute('peers={}; Players={}')
        for index in range(1, 6):
            self.lua.execute(f'''place(0,1,4); LocalPlayer.playerID={index};
                peers[{index}]=LocalPlayer''')
        self.g.LocalPlayer = self.g.peers[actor]
        for name in ('PortOrigin', 'SurvivorStatus', 'HandPanel', 'HandPanelLabel'):
            self.g.create(name, 0, 0, 0)
        for i in range(1, 9):
            self.g.create(f'Enemy_{i}', 0, 1, 10)
        self.state, self.net, self.rows = self.lua.execute(SOURCE + '\nreturn Survivor,survivorNet,survivorRows')

    def emit(self, tag, data):
        assert len(data) == 10
        payload = []
        for index in range(1, 11):
            value = data[index]
            if isinstance(value, (float, int)):
                payload.append(value)
            elif value['playerID'] is not None:
                payload.append(('player', value.playerID))
            else:
                assert value.x is not None and value.y is not None and value.z is not None
                payload.append(('vec', value.x, value.y, value.z))
        self.outbox.append((tag, payload))
        self.sent.append(float(self.g.clock))

    def deliver(self, event):
        tag, payload = event
        values = []
        for item in payload:
            if isinstance(item, tuple):
                values.append(self.g.peers[item[1]] if item[0] == 'player' else self.g.Vec3.new(*item[1:]))
            else:
                values.append(item)
        self.g.onEvent(tag, self.lua.table_from(values))

    def roster(self, actors):
        self.g.Players = self.lua.table_from([self.g.peers[index] for index in actors])

    def step(self):
        self.g.clock += .02
        self.g.tick()
        assert not any('RUNTIME_ERROR' in entry for entry in self.logs), self.logs[-4:]

    def frozen(self):
        data = self.state.pack()
        return tuple((round(value.x, 6), round(value.y, 6), round(value.z, 6))
                     if not isinstance(value, (float, int)) else round(value, 6)
                     for value in (data[i] for i in range(1, len(data) + 1)))


class Room:
    def __init__(self, actors):
        self.clients = [Client(actor, self) for actor in actors]
        self.set_roster(actors)
        self.history = []

    def set_roster(self, actors):
        self.clients = [client for client in self.clients if client.actor in actors]
        for client in self.clients:
            client.roster(actors)

    def step(self, frames=1, duplicate=False, drop=False):
        for _ in range(frames):
            for client in self.clients:
                client.step()
            for sender in self.clients:
                events, sender.outbox = sender.outbox, []
                self.history.extend((sender.actor, event) for event in events)
                for event in events:
                    if drop:
                        continue
                    for receiver in self.clients:
                        if receiver is not sender:
                            receiver.deliver(event)
                            if duplicate:
                                receiver.deliver(event)

    def settle(self):
        # Pause simulation, then deliver one immutable full state to all VMs.
        owner = next(client for client in self.clients if client.net.isAuthority(client.net))
        owner.state.phase = 2
        self.step(220)
        assert all(client.frozen() == owner.frozen() for client in self.clients)


def run():
    room = Room([1, 2])
    room.step(200, duplicate=True)
    a, b = room.clients
    assert a.net.ready and b.net.ready and a.state.phase == 1 and len(a.state.members) == 2
    # Shared pool, one death awarded once even when both clients are within attack range.
    for client in room.clients:
        client.lua.execute('peers[1].bodyPosition=Vec3.new(10,1,12); peers[2].bodyPosition=Vec3.new(10,1,12)')
    room.step(90, duplicate=True)
    assert a.state.score > 0
    room.settle()
    print('PASS two independent clients, shared kills, duplicate packets and convergence')

    # Join during a round with 4 participants, preserving existing member HP/cooldowns.
    c, d = Client(3, room), Client(4, room)
    room.clients += [c, d]
    room.set_roster([1, 2, 3, 4])
    a.state.phase = 1
    room.step(180)
    assert len(a.state.members) == 4 and c.net.ready and d.net.ready
    room.settle()
    print('PASS four-client late join and complete recovery')

    # Tracking loss is authoritative and cannot keep auto-attacking through missing hands.
    a.state.phase = 1
    for client in room.clients:
        client.g.peers[2].leftHandPosition = None
    room.step(5)
    assert any('INPUT_LOST 2' in entry for entry in a.logs)
    for client in room.clients:
        client.g.peers[2].leftHandPosition = client.g.Vec3.new(-.3, 1, 5)
    room.step(5)
    assert any('INPUT_RESUMED 2' in entry for entry in a.logs)
    room.settle()

    # Save old-generation traffic, leave owner, and make the next client resume committed data.
    delayed = [event for actor, event in room.history if actor == 1][-15:]
    room.set_roster([2, 3, 4])
    room.step(180, duplicate=True)
    assert b.net.isAuthority(b.net)
    for event in delayed:
        for client in room.clients:
            client.deliver(event)
    room.settle()
    assert len(b.state.members) == 3
    print('PASS tracking interruption, authority exit, old-owner delayed events')

    # Lost transactions never partially replace state; periodic full state repairs loss.
    b.state.phase = 1
    room.step(75, drop=True)
    room.step(180)
    room.settle()
    print('PASS dropped snapshots and eventual atomic recovery')

    # Authority restart and stale rounds cannot restore the previous outcome.
    b.state.phase = 3
    for client in room.clients:
        client.g.peers[2].bodyPosition = client.g.Vec3.new(0, 1, 4)
    old_round = b.net.round
    b.net.input(b.net, 1, 0, 0, 0)
    assert b.net.round == old_round + 1 and b.state.wave == 1 and b.state.phase == 1
    room.step(160, duplicate=True)
    room.settle()
    assert all(client.net.round == b.net.round for client in room.clients)
    print('PASS shared restart, round generation and duplicate safety')

    # Contact damage, per-player i-frames, team defeat, and cooldown restore.
    trial = Client(1, None)
    trial.roster([1, 2])
    trial.state.roster(trial.g.Players, trial.g.Vec3.new(0, 0, 0))
    trial.state.reset(1)
    trial.state.feedback = lambda *args: None
    for i in range(1, 5):
        trial.state.enemies[i].position = trial.g.Vec3.new(0, 1, 4)
    for member in trial.state.members.values():
        member.cooldown = 100
    trial.state.advance(.02, trial.g.Players, trial.g.Vec3.new(0, 0, 0))
    assert all(member.hp == 2 for member in trial.state.members.values())
    trial.state.advance(.02, trial.g.Players, trial.g.Vec3.new(0, 0, 0))
    assert all(member.hp == 2 for member in trial.state.members.values())
    for _ in range(110):
        trial.state.advance(.02, trial.g.Players, trial.g.Vec3.new(0, 0, 0))
    assert trial.state.phase == 3
    print('PASS per-player contact HP, one-second invulnerability and team defeat')

    # Serialized timers and enemy positions survive a VM boundary exactly.
    for member in trial.state.members.values():
        member.cooldown = .8
    follower = Client(2, None)
    follower.roster([1, 2])
    rows = trial.rows()
    encoded = follower.lua.table()
    for row in rows.values():
        values = []
        for value in (row[2], row[3], row[4]):
            values.append(value if isinstance(value, (int, float)) else follower.g.Vec3.new(value.x, value.y, value.z))
        encoded[row[1]] = follower.lua.table_from(values)
    follower.net.options.onSnapshot(encoded, 1)
    assert follower.frozen() == trial.frozen()
    print('PASS full timer/state serialization across independent VMs')
    before = follower.frozen()
    malformed = follower.lua.table_from({1: follower.lua.table_from([0, 0, 0])})
    follower.net.options.onSnapshot(malformed, 1)
    assert follower.frozen() == before
    print('PASS malformed snapshot safely preserves committed state')

    capped = Client(1, None)
    capped.roster([1, 2, 3, 4, 5])
    capped.state.roster(capped.g.Players, capped.g.Vec3.new(0, 0, 0))
    assert len(capped.state.members) == 4
    assert [member.id for member in capped.state.members.values()] == [1, 2, 3, 4]
    print('PASS active roster cap and deterministic participant order')


    # Receiver only commits a complete transaction even with commit-before-begin.
    atom = Room([1, 2])
    atom.step(200)
    atom.settle()
    owner, receiver = atom.clients
    by_sequence = {}
    for actor, event in atom.history:
        if actor == 1 and event[1][5] in (0, 1, 2):
            by_sequence.setdefault(event[1][4], []).append(event)
    complete = [events for events in by_sequence.values()
                if events[0][1][5] == 0 and events[-1][1][5] == 2]
    events = complete[-1]
    receiver.net.receivedSequence = 0
    receiver.net.pending = None
    receiver.state.wave = 3
    for event in reversed(events[1:]):
        receiver.deliver(event)
        receiver.deliver(event)
        assert receiver.state.wave == 3
    receiver.deliver(events[0])
    assert receiver.state.wave == owner.state.wave
    print('PASS reordered commit/rows/begin apply atomically with duplicates')

    # Feedback signals do not mutate state and cannot override snapshot HP.
    before = receiver.frozen()
    owner.net.signal(owner.net, 1, owner.g.Vec3.new(2, 0, 8), 0, 0)
    atom.step(5)
    assert receiver.frozen() == before
    print('PASS combat signal during snapshot does not change or roll back HP')

    # Every shared wave transition uses authority intent and a new generation.
    rounds = Room([1, 2])
    rounds.step(200)
    leader = rounds.clients[0]
    for wave in (2, 3, 1):
        leader.state.phase = 2
        leader.g.peers[1].bodyPosition = leader.g.Vec3.new(0, 1, 4)
        generation = leader.net.round
        leader.net.input(leader.net, 2, 0, 0, 0)
        assert leader.state.wave == wave and leader.net.round == generation + 1
        rounds.step(150)
        rounds.settle()
    print('PASS all three shared waves and replay generation')

    for client in [a, b, c, d]:
        for timestamp in client.sent:
            assert sum(timestamp - 1 < other <= timestamp for other in client.sent) <= 14
    assert any('NET_REJECT' in entry for client in room.clients for entry in client.logs)
    print('PASS ten-entry numeric/vector/player payloads, rolling event budget and rejection logs')


def reentry_regressions():
    room = Room([1, 2])
    room.step(200)
    room.settle()
    for client in room.clients:
        client.g.peers[2].isInVStump = True
    room.step(80)
    for client in room.clients:
        client.g.peers[2].isInVStump = False
    room.step(240)
    room.settle()
    print('PASS lobby leave/reentry recovers on existing client VM')

    room = Room([2, 3])
    room.step(200)
    room.clients[0].state.wave = 2
    room.settle()
    room.clients.append(Client(1, room))
    room.set_roster([1, 2, 3])
    room.step(300)
    owner = next(client for client in room.clients if client.net.isAuthority(client.net))
    assert owner.state.wave == 2, 'uninitialized low-ID authority lost committed wave'
    room.settle()
    print('PASS lower-ID late authority recovers existing committed round')


def admission_recovery_regressions():
    for phase in (0, 1, 2, 3):
        room = Room([2, 3])
        for client in room.clients:
            for actor in (2, 3):
                client.g.peers[actor].bodyPosition = client.g.Vec3.new(0, 1, 10)
        room.step(180)
        owner = room.clients[0]
        assert owner.state.phase == 0 and owner.net.round > 0
        assert len(owner.state.members) == 2
        owner.state.phase = phase
        owner.state.wave = 2
        # Pause combat through SDK hand tracking, preserving all shared timers/HP.
        for client in room.clients:
            for actor in (2, 3):
                client.g.peers[actor].leftHandPosition = None
        room.step(180)
        assert room.clients[1].state.phase == phase
        fresh = Client(1, room)
        room.clients.append(fresh)
        for client in room.clients:
            for actor in (1, 3):
                client.g.peers[actor].bodyPosition = client.g.Vec3.new(0, 1, 10)
                client.g.peers[actor].leftHandPosition = None
        # Remove the old authority before the low-ID new VM can recover. A surviving
        # follower donates its committed snapshot, which still contains actor2's ID.
        room.set_roster([1, 3])
        room.step(420)
        assert fresh.net.isAuthority(fresh.net) and fresh.net.ready
        assert fresh.state.phase == phase and fresh.state.wave == 2
        assert [member.id for member in fresh.state.members.values()] == [3]
        follower = next(client for client in room.clients if client.actor == 3)
        assert follower.net.ready
        expected, actual = fresh.frozen(), follower.frozen()
        # Running authority time advances while its in-flight snapshot is delivered.
        assert actual[:3] + actual[4:] == expected[:3] + expected[4:]
        assert abs(actual[3] - expected[3]) < 2
    print('PASS admitted-ready, combat, wave-clear and failed state recover after low-ID join plus old-owner exit')


if __name__ == '__main__':
    run()
    reentry_regressions()
    admission_recovery_regressions()
