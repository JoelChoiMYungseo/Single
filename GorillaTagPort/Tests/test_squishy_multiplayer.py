"""Exercise the production Squishy adapter and PortNet in independent Lua VMs."""
from pathlib import Path
import json
import sys

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT.parent / '.codex/test-deps'))
from lupa import LuaRuntime

MOCK = r'''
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
objects={}; logs={}; outbox={}; vibrations=0
function print(message) table.insert(logs,tostring(message)) end
function create(name,x,y,z)
 local o={position=Vec3.new(x,y,z),scale=Vec3.new(1,1,1),visible=true}
 function o:setVisibility(v) self.visible=v end
 function o:setText(v) self.text=v end
 objects[name]=o
end
GameObject={findGameObject=function(name) return objects[name] end}
function startVibration() vibrations=vibrations+1 end
function emitEvent(tag,data) table.insert(outbox,{tag,data}) end
Players={}; people={}
function addPlayer(id)
 local p={playerID=id,bodyPosition=Vec3.new(0,1.2,1),
  leftHandPosition=Vec3.new(-.7,1,7),rightHandPosition=Vec3.new(.7,1,7),isInVStump=false}
 people[id]=p; table.insert(Players,p)
end
create('PortOrigin',0,0,0); create('SquishyStatus',0,2,5)
create('Ally',0,1,7); create('HandPanel',0,1,4); create('HandPanelLabel',0,1,4)
for i=1,8 do create('Enemy_'..i,0,1,15) end
'''
SOURCE = '\n'.join((ROOT/'Assets/Port'/name).read_text(encoding='utf-8-sig') for name in
                   ('HandHit.txt', 'MultiplayerCommon.txt', 'SquishyRun.txt'))
EXPOSE = '''
return {model=function() return squishyModel end,net=squishyNet,
 preview=function() return squishyPreview end, factory=SquishyCoop.new,
 render=function() squishyRender(clock) end}
'''

class Client:
    def __init__(self, player_id, members):
        self.id = player_id
        self.lua = LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute(MOCK)
        self.g = self.lua.globals()
        for member in members:
            self.g.addPlayer(member)
        self.g.LocalPlayer = self.g.people[player_id]
        self.api = self.lua.execute(SOURCE + EXPOSE)
        self.sent = []

    @property
    def model(self):
        return self.api.model()

    def encode(self, value):
        if isinstance(value, (int, float, str)):
            return value
        if value.playerID is not None:
            return ('player', int(value.playerID))
        if value.x is not None:
            return ('vec', float(value.x), float(value.y), float(value.z))
        raise AssertionError(f'Unsupported payload {value}')

    def decode(self, value):
        if isinstance(value, tuple):
            if value[0] == 'player':
                return self.g.people[value[1]]
            return self.g.Vec3.new(*value[1:])
        return value

    def receive(self, tag, packet):
        self.g.onEvent(tag, self.lua.table_from([self.decode(v) for v in packet]))

    def drain(self):
        events = []
        for i in range(1, len(self.g.outbox)+1):
            event = self.g.outbox[i]
            packet = [self.encode(event[2][j]) for j in range(1, len(event[2])+1)]
            assert len(packet) == 10
            assert all(not isinstance(v, str) for v in packet)
            events.append((event[1], packet))
            self.sent.append(float(self.g.clock))
        self.g.outbox = self.lua.table()
        return events

    def assert_healthy(self):
        messages = [self.g.logs[i] for i in range(1, len(self.g.logs)+1)]
        assert not any('RUNTIME_ERROR' in message for message in messages), messages[-15:]


class Room:
    def __init__(self, count=2):
        self.members = list(range(1, count+1))
        self.clients = [Client(i, self.members) for i in self.members]
        self.time = 0
        self.queue = []
        self.delay = 0
        self.duplicate = False
        self.drop_next_signal = False
        self.drop_next_row = False
        self.reorder = False
        self.captured = []

    def pose(self, player_id, field, value):
        for client in self.clients:
            player = client.g.people[player_id]
            player[field] = client.g.Vec3.new(*value) if value is not None else None

    def step(self, seconds):
        for _ in range(round(seconds/.02)):
            self.time += .02
            for client in self.clients:
                client.g.clock = self.time
                client.g.tick()
                for tag, packet in client.drain():
                    self.captured.append((client.id, tag, packet))
                    if self.drop_next_signal and packet[5] == 5:
                        self.drop_next_signal = False
                        continue
                    if self.drop_next_row and packet[5] == 1:
                        self.drop_next_row = False
                        continue
                    extra_delay = 0
                    if self.reorder and packet[5] in (0, 1, 2):
                        extra_delay = {0: .28, 1: .12 if packet[6] == 1 else 0, 2: 0}[packet[5]]
                    for peer in self.clients:
                        if peer.id != client.id:
                            self.queue.append((self.time+self.delay+extra_delay, peer.id, tag, packet))
                            if self.duplicate:
                                self.queue.append((self.time+self.delay+extra_delay+.04, peer.id, tag, packet))
            due = [event for event in self.queue if event[0] <= self.time]
            self.queue = [event for event in self.queue if event[0] > self.time]
            for _, player_id, tag, packet in due:
                peer = next((p for p in self.clients if p.id == player_id), None)
                if peer:
                    peer.receive(tag, packet)
        for client in self.clients:
            client.assert_healthy()

    def start(self):
        self.step(2)
        self.pose(1, 'bodyPosition', (0,1.2,4))
        self.step(2)
        assert all(c.model.phase == 1 for c in self.clients)
        self.pose(1, 'bodyPosition', (0,1.2,7))

    def leave(self, player_id):
        self.clients = [c for c in self.clients if c.id != player_id]
        self.members.remove(player_id)
        for client in self.clients:
            client.g.Players = client.lua.table_from([client.g.people[i] for i in self.members])
        self.queue = [event for event in self.queue if event[1] != player_id]

    def join(self, player_id):
        self.members.append(player_id)
        for client in self.clients:
            client.g.addPlayer(player_id)
        client = Client(player_id, self.members)
        client.g.clock = self.time
        self.clients.append(client)
        return client

    def agree(self, *fields):
        authority = self.clients[0].model
        for client in self.clients[1:]:
            for field in fields:
                assert client.model[field] == authority[field], (field, client.id, client.model[field], authority[field])

    def budget(self):
        for client in self.clients:
            for timestamp in client.sent:
                assert sum(timestamp-1 < other <= timestamp for other in client.sent) <= 14


def run():
    results = []
    room = Room(4)
    room.start()
    for player_id in (4,3,2,1):
        room.pose(player_id, 'rightHandPosition', (0,1,7))
    room.step(1)
    room.agree('owner', 'mode', 'mask')
    assert room.clients[0].model.owner == 1
    results.append('4 clients: simultaneous grab selects one lowest-ID owner')
    room.pose(1, 'leftHandPosition', (.1,1,7))
    room.step(.1)
    room.pose(1, 'leftHandPosition', (.7,1,7))
    room.step(.4)
    assert room.clients[0].model.buff > 4
    room.pose(1, 'rightHandPosition', (0,1,10))
    room.step(.02)
    assert room.clients[0].model.mode == 1
    room.pose(1, 'rightHandPosition', (0,1,10.08))
    room.step(.02)
    assert room.clients[0].model.mode == 2
    room.step(22)
    room.agree('phase', 'mask', 'level', 'owner', 'mode')
    assert room.clients[0].model.phase == 2 and room.clients[0].model.mask == 0
    results.append('owner cheek buff, discontinuity-safe throw, green landing, shared AI kills and clear')
    late = room.join(5)
    room.step(2)
    room.agree('phase', 'mask', 'level')
    assert not late.api.net.isAuthority(late.api.net)
    assert 'SPECTATING' in late.g.objects.SquishyStatus.text
    results.append('late join restores clear state and fifth participant spectates')
    old_events = list(room.captured)
    room.pose(2, 'bodyPosition', (0,1.2,4))
    room.step(2)
    room.agree('phase', 'level', 'mask')
    assert room.clients[0].model.level == 2 and room.clients[0].model.mask == 15
    for sender, tag, packet in old_events[-35:]:
        for client in room.clients:
            if client.id != sender:
                client.receive(tag, packet)
    room.step(1)
    room.agree('phase', 'level', 'mask')
    assert room.clients[0].model.level == 2
    results.append('shared next-round restart rejects delayed previous-round events')
    room.budget()

    room = Room(2)
    room.delay = .12
    room.duplicate = True
    room.start()
    room.pose(2, 'rightHandPosition', (0,1,7))
    room.step(1.2)
    room.agree('owner', 'mode')
    assert room.clients[0].model.owner == 2
    room.pose(2, 'rightHandPosition', None)
    room.step(1.4)
    room.agree('owner', 'mode')
    assert room.clients[0].model.owner == 0
    room.pose(2, 'rightHandPosition', (0,1,7))
    room.step(1.5)
    assert room.clients[0].model.owner == 2
    room.leave(2)
    room.step(.1)
    assert room.clients[0].model.owner == 0
    results.append('delayed duplicate events converge; lost tracking recovers; departed owner releases ally')
    room.budget()

    room = Room(3)
    room.start()
    room.pose(2, 'rightHandPosition', (0,1,7))
    room.step(1)
    room.leave(1)
    room.step(3)
    assert room.clients[0].api.net.isAuthority(room.clients[0].api.net)
    room.agree('phase','owner','mode','mask','level')
    assert room.clients[0].model.phase == 1
    results.append('authority exit resumes complete shared state on next client')
    room.budget()

    # Signal state is visual only. An older snapshot cannot undo a newer visual revision.
    follower = room.clients[1]
    follower.api.net.options.onSignal(1, follower.g.Vec3.new(1,3,100000),
                                      follower.g.Vec3.new(0,1,7), follower.g.Vec3.new(0,0,0),
                                      follower.api.net.round)
    rows = follower.model.rows(follower.model)
    sparse = follower.lua.table_from({int(rows[i][1]): follower.lua.table_from([rows[i][j] for j in (2,3,4)])
                                     for i in range(1,len(rows)+1)})
    follower.api.net.options.onSnapshot(sparse, follower.api.net.round)
    assert follower.api.preview().revision == 100000
    follower.api.render()
    assert follower.g.objects.Ally.position.z == follower.g.people[3].rightHandPosition.z
    results.append('priority ownership revision survives older snapshot without mutating recovery model')

    room = Room(2)
    room.reorder = True
    room.duplicate = True
    room.start()
    room.drop_next_signal = True
    room.drop_next_row = True
    room.pose(2, 'rightHandPosition', (0,1,7))
    room.step(3)
    room.agree('owner','mode','phase','mask')
    assert room.clients[0].model.owner == 2
    results.append('reordered begin/rows/commit and lost ownership signal/row recover atomically')
    room.budget()

    room = Room(2)
    room.start()
    for client in room.clients:
        client.g.people[2].isInVStump = True
    room.step(.6)
    for client in room.clients:
        client.g.people[2].isInVStump = False
    room.step(4)
    room.agree('phase','level','mask')
    results.append('Virtual Stump exit and re-entry converge through the current common module')

    room = Room(3)
    for client in room.clients:
        client.g.people[1].isInVStump = True
    room.step(2)
    room.pose(2,'bodyPosition',(0,1.2,4))
    room.step(2)
    assert room.clients[1].model.phase == 1
    for client in room.clients:
        client.g.people[1].isInVStump = False
    room.step(5)
    room.agree('phase','level','mask')
    assert room.clients[0].model.phase == 1
    results.append('stateless lower-ID entrant inherits the running room before becoming authority')
    print(json.dumps({'status':'passed','checks':results},ensure_ascii=False,indent=2))

if __name__ == '__main__':
    run()
