"""Independent Lua VMs execute the real PortNet and Plunger adapter."""
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT.parent / '.codex/test-deps'))
from lupa import LuaRuntime
from check_exports import compose

MOCK = '''
local mt={}; mt.__index=mt
Vec3={new=function(x,y,z) return setmetatable({x=x,y=y,z=z},mt) end}
function mt.__add(a,b) return Vec3.new(a.x+b.x,a.y+b.y,a.z+b.z) end
function mt.__sub(a,b) return Vec3.new(a.x-b.x,a.y-b.y,a.z-b.z) end
function mt.__mul(a,b) return Vec3.new(a.x*b,a.y*b,a.z*b) end
function mt.__div(a,b) return Vec3.new(a.x/b,a.y/b,a.z/b) end
function mt:length() return math.sqrt(self.x*self.x+self.y*self.y+self.z*self.z) end
function mt:dot(b) return self.x*b.x+self.y*b.y+self.z*b.z end
function mt:getSafeNormal() local n=self:length(); return n>0 and self/n or Vec3.new(0,0,0) end
Vec3.rotate=function(v,q) return v end
clock=0; os.clock=function() return clock end
objects={}; teleports=0; vibrations=0; velocityWrites=0; label=''
function create(name,x,y,z)
 local object={position=Vec3.new(x,y,z),visible=true,collision=true,scale=Vec3.new(1,1,1)}
 function object:setVisibility(value) self.visible=value end
 function object:setText(value) label=value end
 objects[name]=object; return object
end
GameObject={findGameObject=function(name) return objects[name] end}
function setPlayerPosition(p,k) teleports=teleports+1; LocalPlayer.bodyPosition=p end
function setPlayerVelocity(v) velocityWrites=velocityWrites+1; LocalPlayer.velocity=v end
function startVibration() vibrations=vibrations+1 end
function place(x,y,z)
 LocalPlayer={bodyPosition=Vec3.new(x,y,z),velocity=Vec3.new(0,0,0),
 leftHandPosition=Vec3.new(-.3,1,5),rightHandPosition=Vec3.new(.3,1,5),
 leftHandRotation={},rightHandRotation={},isInVStump=false}
end
'''
SOURCE = compose('Plunger')
INSPECT = '''
return {net=net,read=function() return race end,
    pending=function() return #pending end,
    snapshot=snapshot,signal=signal}
'''
RAYS = '''
function rayCast(hand,direction)
 if blocked then return nil end
 local nearest=nil
 for i=0,4 do
  local target=objects['Anchor_'..i]
  local low,high=0,100
  for _,axis in ipairs({'x','y','z'}) do
   local half=axis=='y' and 1.5 or .75
   if math.abs(direction[axis])<.00001 then
    if math.abs(hand[axis]-target.position[axis])>half then high=-1 end
   else
    local a=(target.position[axis]-half-hand[axis])/direction[axis]
    local b=(target.position[axis]+half-hand[axis])/direction[axis]
    low=math.max(low,math.min(a,b)); high=math.min(high,math.max(a,b))
   end
  end
  if low<=high and low>=0 and (not nearest or low<nearest.distance) then
   nearest={object=target,point=hand+direction*low,distance=low}
  end
 end
 return nearest
end
'''


class Client:
    def __init__(self, room, actor):
        self.room, self.actor = room, actor
        self.lua = LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute(MOCK)
        self.g = self.lua.globals()
        self.logs = []
        self.g.print = lambda message: self.logs.append(str(message))
        self.g.create('PortOrigin', 0, -11.098, 2.9295)
        self.g.create('PlungerStatus', 0, 2, 5)
        for name in ('HandPanel', 'HandPanelLabel', 'AimMarker'):
            self.g.create(name, 0, 1.2, 4)
        for i in range(5):
            self.g.create(f'Anchor_{i}', -2.5 if i % 2 == 0 else 2.5,
                          -11.098 + 1.5, 2.9295 + 12 + i * 8)
        self.players = {}
        for actor_id in range(1, 6):
            self.g.place(0, -10.098, 2.9295 + 3)
            player = self.g.LocalPlayer
            player.playerID = actor_id
            player.playerName = f'P{actor_id}'
            player.isMasterClient = actor_id == 1
            player.rightHandPosition = self.vec(.3, 1.5, 5)
            player.leftHandPosition = self.vec(-.3, 1.5, 5)
            self.players[actor_id] = player
        self.g.LocalPlayer = self.players[actor]
        self.g.Players = self.lua.table_from([self.players[i] for i in room.active])
        self.g.emitEvent = lambda tag, data: room.emit(self, tag, data)
        self.lua.execute(RAYS)
        self.api = self.lua.execute(SOURCE + '\n' + INSPECT)

    def vec(self, x, y, z):
        return self.g.Vec3.new(x, y - 11.098, z + 2.9295)

    def row(self, actor):
        return self.api.read().players[actor]

    def state(self):
        fields = ('stage', 'status', 'mask', 'place', 'ack', 'revision')
        return {int(key): tuple(row[field] for field in fields)
                for key, row in self.api.read().players.items()}


class Room:
    def __init__(self, count=2, actors=None):
        self.active = list(actors) if actors else list(range(1, count + 1))
        self.clients = [Client(self, i) for i in self.active]
        self.queue, self.sent = [], []
        self.drop_signals = False
        self.duplicate = False
        self.reverse_delivery = False
        self.hold_inputs = False
        self.delayed_inputs = []

    def pack(self, value):
        if isinstance(value, (int, float)):
            return value
        if value.playerID is not None:
            return ('player', int(value.playerID))
        return ('vec', float(value.x), float(value.y), float(value.z))

    def unpack(self, client, value):
        if isinstance(value, (int, float)):
            return value
        if value[0] == 'player':
            return client.players[value[1]]
        return client.g.Vec3.new(*value[1:])

    def emit(self, client, tag, data):
        packet = [self.pack(data[i]) for i in range(1, len(data) + 1)]
        assert len(packet) == 10
        assert all(not isinstance(value, str) for value in packet)
        self.sent.append((client.actor, float(client.g.clock), packet))
        if self.drop_signals and packet[5] == 5:
            return
        for target in self.clients:
            if target.actor != client.actor and target.actor in self.active:
                outgoing = self.delayed_inputs if self.hold_inputs and packet[5] == 3 else self.queue
                outgoing.append((target, tag, packet))
                if self.duplicate:
                    outgoing.append((target, tag, packet))

    def step(self, frames=1):
        for _ in range(frames):
            # SDK poses are replicated by the host game, independently of map events.
            for target in self.clients:
                target.g.Players = target.lua.table_from([target.players[i] for i in self.active])
                for source in self.clients:
                    if source.actor not in self.active:
                        continue
                    local = source.g.LocalPlayer
                    remote = target.players[source.actor]
                    for field in ('bodyPosition', 'rightHandPosition', 'leftHandPosition'):
                        value = local[field]
                        remote[field] = (target.g.Vec3.new(value.x, value.y, value.z)
                                         if value is not None else None)
                    remote.isInVStump = local.isInVStump
            for client in self.clients:
                if client.actor in self.active:
                    client.g.clock += .02
                    client.g.tick()
            queue, self.queue = self.queue, []
            if self.reverse_delivery:
                queue.reverse()
            for client, tag, packet in queue:
                client.g.onEvent(tag, client.lua.table_from(
                    [self.unpack(client, value) for value in packet]))
            assert not any('RUNTIME_ERROR' in line for c in self.clients for line in c.logs)

    def launch(self, actor, socket, settle_frames=75):
        client = next(c for c in self.clients if c.actor == actor)
        x, z = (-2.5 if socket % 2 == 0 else 2.5), 12 + socket * 8
        client.g.LocalPlayer.bodyPosition = client.vec(x, 1.2, z - 4)
        client.g.LocalPlayer.rightHandPosition = client.vec(x, 1.5, z - 4)
        self.step(8)
        client.g.LocalPlayer.rightHandPosition = client.vec(x, 1.5, z - 3.85)
        self.step()
        assert client.g.objects.AimMarker.visible
        before = client.g.velocityWrites
        client.g.LocalPlayer.rightHandPosition = client.vec(x, 1.5, z - 4.3)
        self.step()
        assert client.g.velocityWrites == before + 1, 'launch must react before network ACK'
        assert client.g.LocalPlayer.velocity.length(client.g.LocalPlayer.velocity) <= 12
        self.step(settle_frames)

    def assert_equal(self):
        states = [c.state() for c in self.clients if c.actor in self.active]
        assert all(state == states[0] for state in states), states


room = Room(4)
room.step(450)
room.assert_equal()
assert len(room.clients[0].state()) == 4
room.duplicate = True
room.launch(2, 0)
room.assert_equal()
assert room.clients[0].row(2).mask == 1
assert room.clients[0].row(1).mask == 0
assert not room.clients[0].g.objects.AimMarker.visible
room.launch(2, 0)
assert room.clients[0].row(2).mask == 1, 'same socket counts once'
room.drop_signals = True
room.reverse_delivery = True
room.launch(2, 1)
room.step(120)
room.assert_equal()
assert room.clients[1].row(2).mask == 3, 'snapshot recovers missing priority signals'
room.drop_signals = False

# Exit without enough distinct sockets cannot finish, then finish all three stages.
for actor in (1, 2):
    client = room.clients[actor - 1]
    if actor == 1:
        client.g.LocalPlayer.bodyPosition = client.vec(0, 1, 51)
        room.step(40)
        assert client.row(actor).status == 1
    for stage in (1, 2, 3):
        for socket in range(stage + 1):
            if not (stage == 1 and actor == 2):
                room.launch(actor, socket)
        client.g.LocalPlayer.bodyPosition = client.vec(0, 1, 51)
        room.step(100)
        assert client.row(actor).status == (3 if stage == 3 else 2)
        if stage < 3:
            client.api.net.input(client.api.net, 2, stage, 0, 0)
            room.step(100)
            assert client.row(actor).stage == stage + 1
room.assert_equal()
assert room.clients[0].row(1).place == 1
assert room.clients[1].row(2).place == 2

# A stale sparse snapshot must not undo a newer signal revision.
client = room.clients[1]
row = client.row(2)
a, b, c = client.g.Vec3.new(2, 3, 3), client.g.Vec3.new(15, 2, row.ack), client.g.Vec3.new(0, row.revision + 5, 0)
round_id = client.api.read().round
client.api.signal(1, a, b, c, round_id)
revision = client.row(2).revision
sparse = client.lua.table_from({1: client.lua.table_from([round_id, 0, 0]),
                               102: client.lua.table_from([a, b, client.g.Vec3.new(0, revision - 1, 0)])})
client.api.snapshot(sparse, round_id)
assert client.row(2).revision == revision

# Separate room checks tracking, rejection, late join, migration, restart and limits.
room = Room(2)
room.step(450)
client = room.clients[1]
client.g.LocalPlayer.rightHandPosition = None
room.step(4)
before = client.g.velocityWrites
client.g.LocalPlayer.rightHandPosition = client.vec(-2.5, 1.5, 8)
room.step()
assert client.g.velocityWrites == before
room.hold_inputs = True
room.launch(2, 0, settle_frames=4)
# The SDK avatar travels toward the socket while the launch intent is delayed.
client.g.LocalPlayer.bodyPosition = client.vec(-2.5, 1.2, 10.5)
client.g.LocalPlayer.rightHandPosition = client.vec(-2.5, 1.5, 10.2)
room.step(12)
room.hold_inputs = False
room.queue.extend(room.delayed_inputs)
room.delayed_inputs = []
room.step(100)
assert client.row(2).mask == 1, 'recent release evidence must survive avatar travel during latency'
client.api.net.input(client.api.net, 1, 11, client.vec(0, 1, 0), client.g.Vec3.new(3, .4, 2))
room.step(100)
assert room.clients[0].row(2).mask == 1
assert room.clients[0].row(2).ack == 2
late = Client(room, 3)
room.clients.append(late)
room.active.append(3)
room.step(200)
room.assert_equal()
assert late.row(2).mask == 1
room.active.remove(1)
room.step(200)
room.assert_equal()
assert client.api.net.isAuthority(client.api.net)
assert client.row(1).status == 4
for row in client.api.read().players.values():
    row.status = 4
client.api.net.input(client.api.net, 3, 0, 0, 0)
room.step(200)
room.assert_equal()
assert client.api.read().round == 2
before = client.state()
for actor, _, packet in room.sent[:]:
    if packet[3] == 1 and packet[5] in (3, 5) and actor in room.active:
        client.g.onEvent('SinglePlungerNet', client.lua.table_from(
            [room.unpack(client, value) for value in packet]))
assert client.state() == before, 'old-round delayed input and signal must have no effect'
for actor, timestamp, _ in room.sent:
    count = sum(a == actor and timestamp <= time < timestamp + 1 - 1e-8
                for a, time, _ in room.sent)
    assert count <= 14, count

room = Room(actors=[2, 3])
room.step(450)
room.launch(2, 0)
new_owner = Client(room, 1)
room.clients.append(new_owner)
room.active.append(1)
room.step(450)
room.assert_equal()
assert new_owner.row(2).mask == 1, 'stateless lower ID must recover existing socket usage'
assert new_owner.api.net.isAuthority(new_owner.api.net)
peer = room.clients[1]
peer.g.LocalPlayer.isInVStump = True
room.step(100)
peer.g.LocalPlayer.isInVStump = False
room.step(250)
room.assert_equal()
assert peer.row(2).mask == 1, 'lobby round trip must retain the authoritative race'
print('PASS Plunger real PortNet, 2/4 independent VMs, local launch, distinct sockets, 3 stages, ranks, '
      'duplicate/drop/revision recovery, tracking loss, rejected claims, late/lower-ID join, lobby reentry, '
      'host migration, restart, launch latency with avatar travel, 14/s envelope')
