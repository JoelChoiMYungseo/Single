"""Execute Echo and the real PortNet in independent Lua VMs with SDK event serialization."""
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT.parent / '.codex/test-deps'))
from lupa import LuaRuntime

sys.path.insert(0, str(ROOT / 'Tests'))
from check_exports import compose
SOURCE = compose('Echo')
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
objects={}; teleports=0; vibrations=0
function create(name,x,y,z)
    local object={position=Vec3.new(x,y,z),visible=true,collision=true}
    function object:setVisibility(value) self.visible=value end
    function object:setText(value) self.text=value end
    objects[name]=object
    return object
end
GameObject={findGameObject=function(name) return objects[name] end}
function setPlayerPosition(position,keepVelocity) teleports=teleports+1; LocalPlayer.bodyPosition=position end
function startVibration() vibrations=vibrations+1 end
function place(x,y,z)
    LocalPlayer={bodyPosition=Vec3.new(x,y,z),velocity=Vec3.new(0,0,0),
        leftHandPosition=Vec3.new(-.3,1,5),rightHandPosition=Vec3.new(.3,1,5),
        leftHandRotation={},rightHandRotation={},isInVStump=false}
end
"""


class Client:
    def __init__(self, actor):
        self.actor = actor
        self.lua = LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute(MOCK)
        self.g = self.lua.globals()
        self.logs, self.outbox, self.sent = [], [], []
        self.g.print = lambda value: self.logs.append(str(value))
        self.g.emitEvent = self.emit
        self.lua.execute('peers={}; Players={}')
        for actor_id in range(1, 6):
            self.lua.execute(f'place(0,1,4); LocalPlayer.playerID={actor_id}; peers[{actor_id}]=LocalPlayer')
        self.g.LocalPlayer = self.g.peers[actor]
        for name in ('PortOrigin', 'EchoStatus', 'Opponent'):
            self.g.create(name, 0, 0, 0)
        for i in range(5):
            self.g.create(f'SoundCover_{i}', -2.5 if i % 2 == 0 else 2.5, 1.1, 12 + 8*i)
        self.state, self.net, self.pack = self.lua.execute(SOURCE + '\nreturn Echo,net,pack')

    def emit(self, tag, data):
        assert len(data) == 10
        payload = []
        for index in range(1, 11):
            value = data[index]
            if isinstance(value, (int, float)):
                payload.append(value)
            elif value.playerID is not None:
                payload.append(('player', int(value.playerID)))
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

    def frozen(self):
        rows = self.pack()
        return tuple(tuple(round(v, 6) if isinstance(v, (int, float))
                           else (round(v.x, 6), round(v.y, 6), round(v.z, 6))
                           for v in (rows[i][j] for j in range(1, 5)))
                     for i in range(1, 5))


class Room:
    def __init__(self, actors):
        self.clients = [Client(actor) for actor in actors]
        self.history = []
        self.roster(actors)

    def roster(self, actors):
        self.clients = [client for client in self.clients if client.actor in actors]
        for client in self.clients:
            client.g.Players = client.lua.table_from([client.g.peers[a] for a in actors])

    def pose(self, actor, x, y, z):
        for client in self.clients:
            client.g.peers[actor].bodyPosition = client.g.Vec3.new(x, y, z)

    def velocity(self, actor, x, y, z):
        for client in self.clients:
            client.g.peers[actor].velocity = client.g.Vec3.new(x, y, z)

    def hand(self, actor, x=None, y=1, z=5):
        for client in self.clients:
            client.g.peers[actor].rightHandPosition = None if x is None else client.g.Vec3.new(x, y, z)

    def step(self, frames=1, duplicate=False, drop=False, freeze=False):
        for _ in range(frames):
            for client in self.clients:
                client.g.clock += .02
                if freeze:
                    client.net.tick(client.net, .02)
                else:
                    client.g.tick()
                assert not any('RUNTIME_ERROR' in line for line in client.logs), client.logs[-8:]
            if not freeze:
                for sender in self.clients:
                    p = sender.g.LocalPlayer.bodyPosition
                    self.pose(sender.actor, p.x, p.y, p.z)
            for sender in self.clients:
                events, sender.outbox = sender.outbox, []
                self.history.extend((sender.actor, event) for event in events)
                if drop:
                    continue
                for receiver in self.clients:
                    if receiver is not sender:
                        for event in events:
                            receiver.deliver(event)
                            if duplicate:
                                receiver.deliver(event)

    def converge(self):
        owner = next(c for c in self.clients if c.net.isAuthority(c.net))
        owner.net.publish(owner.net, owner.pack())
        self.step(240, duplicate=True, freeze=True)
        assert all(c.frozen() == owner.frozen() for c in self.clients), [(c.actor,c.net.term,c.net.ready,c.logs[-5:],c.frozen()) for c in self.clients]


def run():
    room = Room([1, 2])
    room.step(210, duplicate=True)
    a, b = room.clients
    assert a.state.phase == b.state.phase == 1 and a.net.round == b.net.round == 1
    room.velocity(2, 3, 0, 0)
    room.step(10)
    assert a.state.target == 2 and a.state.alert > 0
    room.velocity(2, 0, 0, 0)
    room.hand(2, .3)
    room.step(1)
    room.hand(2, .5)
    room.step(1)
    assert a.state.pulse > 0 and a.state.target == 2
    room.step(10, duplicate=True)
    assert b.g.objects['SoundCover_0'].visible
    room.converge()
    print('PASS two independent clients, remote movement and pulse, duplicate events and state convergence')

    room.hand(2)
    room.step(3)
    pulses = sum(' PULSE player=' in line for line in a.logs)
    room.hand(2, 20)
    room.step(2)
    assert sum(' PULSE player=' in line for line in a.logs) == pulses
    assert any('INPUT_TRACKING_LOST 2' in line for line in a.logs)
    assert any('INPUT_TRACKING_READY 2' in line for line in a.logs)
    room.converge()
    print('PASS tracking loss and resumed discontinuity without false pulse')

    # Block hunter at an actual cover footprint while chasing a remote noise.
    a.state.hunter = a.g.Vec3.new(-2.5, 1, 10.64)
    room.pose(2, -2.5, 1, 13)
    room.velocity(2, 3, 0, 0)
    room.step(10)
    assert a.state.blocked == 1 and a.state.hunter.z < 10.66
    room.velocity(2, 0, 0, 0)
    room.pose(2, 0, 1, 5)
    room.converge()
    print('PASS cover blocks hunter and synchronized pursuit state')

    room.clients += [Client(3), Client(4)]
    room.roster([1, 2, 3, 4])
    room.step(150)
    assert all(c.net.ready and c.state.slots[4] == 4 for c in room.clients)
    room.converge()
    room.pose(1, 0, 1, 51)
    room.step(5)
    assert a.state.phase == 1 and a.state.escaped == 1
    for actor in (2, 3, 4):
        room.pose(actor, 0, 1, 51)
    room.step(60)
    assert all(c.state.phase == 2 for c in room.clients)
    room.converge()
    print('PASS four-client midround join, partial exit waits and shared team clear')

    old_events = [event for actor, event in room.history if actor == 1][-30:]
    old_round = a.net.round
    room.step(110)
    room.pose(2, 0, 1, 4)
    room.step(170, duplicate=True)
    assert a.net.round == old_round + 1 and all(c.state.level == 2 for c in room.clients)
    assert all(c.state.escaped == 0 for c in room.clients), 'Previous-round exit poses must not escape the new round'
    for event in reversed(old_events):
        b.deliver(event)
    room.converge()
    assert b.net.round == a.net.round
    print('PASS shared restart, progression, delayed old-round snapshots and signals')

    room.roster([2, 3, 4])
    room.step(160, duplicate=True)
    assert b.net.isAuthority(b.net) and b.state.slots[1] == 0
    for event in old_events:
        b.deliver(event)
    room.converge()
    print('PASS authority departure, slot removal and old-authority rejection')

    room.step(80, drop=True)
    room.step(150)
    room.converge()
    # Escaped players are safe. Fail the still-active teammate.
    assert not b.state.escaped % 2
    room.pose(2, 0, -4, 5)
    room.step(90)
    assert all(c.state.phase == 3 and c.state.result == 2 for c in room.clients), [(c.actor,c.state.phase,c.state.result,c.state.escaped,c.state.grace[2]) for c in room.clients]
    room.converge()
    print('PASS packet loss recovery and shared out-of-bounds failure')

    for client in room.clients:
        for index, stamp in enumerate(client.sent):
            assert sum(stamp - 1 < prior <= stamp for prior in client.sent[:index+1]) <= 14
    print('PASS numeric/Vec3/Player payloads, ten-item limit and <=14 events/client/second')


if __name__ == '__main__':
    run()
