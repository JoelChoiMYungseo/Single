"""Run production Hose Cleaner rules and PortNet in isolated SDK client VMs."""
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT.parent / ".codex/test-deps"))
from lupa import LuaRuntime

from check_exports import compose

SOURCE = compose("HoseCleaner")
MOCK = """
local vector={}; vector.__index=vector
Vec3={new=function(x,y,z) return setmetatable({x=x,y=y,z=z},vector) end}
function vector.__add(a,b) return Vec3.new(a.x+b.x,a.y+b.y,a.z+b.z) end
function vector.__sub(a,b) return Vec3.new(a.x-b.x,a.y-b.y,a.z-b.z) end
function vector.__mul(a,b) return Vec3.new(a.x*b,a.y*b,a.z*b) end
function vector.__div(a,b) return Vec3.new(a.x/b,a.y/b,a.z/b) end
function vector:length() return math.sqrt(self.x*self.x+self.y*self.y+self.z*self.z) end
function vector:dot(other) return self.x*other.x+self.y*other.y+self.z*other.z end
Vec3.rotate=function(value, rotation) return value end
clock=0; os.clock=function() return clock end
objects={}; teleports=0; vibrations=0
function create(name,x,y,z)
    local object={position=Vec3.new(x,y,z),scale=Vec3.new(1,1,1)}
    function object:setVisibility(value) self.visible=value end
    function object:setColor(value) self.color=value end
    function object:setText(value) self.text=value end
    objects[name]=object
end
GameObject={findGameObject=function(name) return objects[name] end}
function setPlayerPosition(position,keepVelocity)
    teleports=teleports+1; LocalPlayer.bodyPosition=position
end
function startVibration() vibrations=vibrations+1 end
function place(x,y,z)
    LocalPlayer={bodyPosition=Vec3.new(x,y,z),velocity=Vec3.new(0,0,0),
        leftHandPosition=Vec3.new(-.3,1,5),rightHandPosition=Vec3.new(.3,1,5),
        leftHandRotation={},rightHandRotation={},isInVStump=false}
end
"""
SDK = """
logs={}; print=function(message) table.insert(logs,message) end
peers={}; Players={}
for id=1,5 do
    place(0,1,4); LocalPlayer.playerID=id; peers[id]=LocalPlayer
end
function rayCast(position, direction)
    if obstructed then return nil end
    local nearest=nil
    for i=0,4 do
        local panel=objects['DirtTarget_'..i]
        local distance=panel.position.z-.2-position.z
        local point=position+direction*distance
        if distance>=0 and math.abs(point.x-panel.position.x)<=1 and
            math.abs(point.y-panel.position.y)<=1 and (not nearest or distance<nearest.distance) then
            nearest={object=panel,point=point,distance=distance}
        end
    end
    return nearest
end
"""


class Client:
    def __init__(self, actor):
        self.actor = actor
        self.lua = LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute(MOCK + SDK)
        self.g = self.lua.globals()
        self.g.LocalPlayer = self.g.peers[actor]
        self.outbox = []
        self.sent = []
        self.g.emitEvent = self.emit
        for name in ("PortOrigin", "HoseCleanerStatus", "HandPanel", "HandPanelLabel", "AimMarker"):
            self.g.create(name, 0, 0, 0)
        for index in range(5):
            self.g.create(f"DirtTarget_{index}", -2.5 if index % 2 == 0 else 2.5, 1, 12 + index * 8)
        self.state, self.net, self.read, self.publish = self.lua.execute(
            SOURCE + "\nreturn Trial,net,function() return dirt,members,roster end,publish")

    def emit(self, tag, data):
        assert tag == "SingleHoseCleanerNet" and len(data) == 10
        values = []
        for index in range(1, 11):
            value = data[index]
            if isinstance(value, (int, float)):
                values.append(value)
            elif value.playerID is not None:
                values.append(("player", int(value.playerID)))
            else:
                assert value.x is not None and value.y is not None and value.z is not None
                values.append(("vec", value.x, value.y, value.z))
        self.outbox.append((tag, values))
        self.sent.append(float(self.g.clock))

    def deliver(self, event):
        tag, values = event
        payload = []
        for value in values:
            if isinstance(value, tuple):
                payload.append(self.g.peers[value[1]] if value[0] == "player" else self.g.Vec3.new(*value[1:]))
            else:
                payload.append(value)
        self.g.onEvent(tag, self.lua.table_from(payload))

    def step(self):
        self.g.clock += .02
        self.g.tick()
        assert not any("RUNTIME_ERROR" in text for text in self.g.logs.values()), list(self.g.logs.values())[-8:]

    def view(self):
        dirt, members, _ = self.read()
        return (self.net.round, self.state.phase, self.state.level, self.state.score,
                tuple(round(dirt[i], 6) for i in range(1, 6)),
                tuple(sorted((key, round(row.water, 6)) for key, row in members.items())))

    def water(self, actor):
        return self.read()[1][actor].water


class Room:
    def __init__(self, actors=(1, 2)):
        self.clients = [Client(actor) for actor in actors]
        self.history = []
        self.pending = []
        self.frame = 0
        self.delay = 0
        self.duplicate = False
        self.drop = False
        self.spraying = {}
        self.roster()

    def roster(self):
        actors = [client.actor for client in self.clients]
        for client in self.clients:
            client.g.Players = client.lua.table_from([client.g.peers[actor] for actor in actors])

    def pose(self, actor, body, hand=None):
        for client in self.clients:
            peer = client.g.peers[actor]
            peer.bodyPosition = client.g.Vec3.new(*body)
            if hand is not None:
                peer.rightHandPosition = client.g.Vec3.new(*hand)

    def spray(self, actors, panel=0):
        for actor in actors:
            x = -2.5 if panel % 2 == 0 else 2.5
            self.pose(actor, (x, 1, 9 + panel * 8), (x, 1, 10 + panel * 8))
            self.spraying[actor] = (x, 1, 10 + panel * 8)

    def sync_poses(self):
        for source in self.clients:
            player = source.g.LocalPlayer
            for target in self.clients:
                if target is source:
                    continue
                peer = target.g.peers[source.actor]
                for field in ("bodyPosition", "rightHandPosition", "leftHandPosition"):
                    value = player[field]
                    peer[field] = None if value is None else target.g.Vec3.new(value.x, value.y, value.z)
                peer.isInVStump = player.isInVStump
                peer.rightHandRotation = None if player.rightHandRotation is None else target.lua.table()

    def step(self, frames=1):
        for _ in range(frames):
            self.frame += 1
            for source in self.clients:
                base = self.spraying.get(source.actor)
                if base:
                    source.g.LocalPlayer.rightHandPosition = source.g.Vec3.new(
                        base[0] + (.08 if self.frame % 2 else 0), base[1], base[2])
            self.sync_poses()
            for client in self.clients:
                client.step()
            for source in self.clients:
                packets, source.outbox = source.outbox, []
                for event in packets:
                    self.history.append((source.actor, event))
                    if self.drop:
                        continue
                    for target in self.clients:
                        if target is source:
                            continue
                        # Reverse some packet arrival order, including commit before rows.
                        delay = self.delay + (6 if self.duplicate and event[1][5] == 1 else 0)
                        self.pending.append((self.frame + delay, target, event))
                        if self.duplicate:
                            self.pending.append((self.frame + delay + 3, target, event))
            due = [packet for packet in self.pending if packet[0] <= self.frame]
            self.pending = [packet for packet in self.pending if packet[0] > self.frame]
            for _, target, event in due:
                if target in self.clients:
                    target.deliver(event)

    def converge(self):
        self.spraying.clear()
        self.step(100)  # Expire the local spray tail and the authority's input lease first.
        for _ in range(24):
            self.step(25)
            authority = self.clients[0]
            if all(client.view() == authority.view() for client in self.clients) and all(
                    water == 1 for _, water in authority.view()[-1]):
                return
        raise AssertionError([client.view() for client in self.clients])


def run():
    room = Room()
    room.duplicate = True
    room.delay = 4
    room.step(500)  # Includes the common module's initial room-recovery window.
    a, b = room.clients
    assert a.net.ready and b.net.ready and a.state.phase == b.state.phase == 1
    assert len(a.read()[1]) == len(b.read()[1]) == 2
    room.spray([1, 2])
    room.step(40)
    assert a.read()[0][1] < .4  # Both participants contribute before either could finish alone.
    room.step(65)
    assert a.state.score == 1
    room.step(35)
    assert a.state.score == 1  # Fully clean panel cannot award a second completion.
    room.converge()
    print("PASS two independent VMs, concurrent cleaning, duplicate/reordered packets, sparse member rows")

    # The follower can aim locally while an occluding wall is visible to the authority.
    a.g.obstructed = True
    before = a.read()[0][2]
    room.spray([2], panel=1)
    room.step(60)
    assert a.read()[0][2] == before
    a.g.obstructed = False
    room.converge()
    room.pose(2, (-2.5, 1, 3), (-2.5, 1, 3))
    room.spraying[2] = (-2.5, 1, 3)
    before = a.read()[0][1]
    room.step(60)
    assert a.read()[0][1] == before
    room.converge()
    print("PASS authority ray occlusion and eight-metre range checks")

    room.spray([2], panel=1)
    room.step(35)
    assert a.water(2) < a.water(1)
    room.spraying.clear()
    before = a.water(1)
    room.step(20)
    assert a.water(1) == before == 1
    room.converge()
    print("PASS independent water consumption and pause refill")

    room.spray([2], panel=2)
    room.step(20)
    room.spraying.clear()
    for client in room.clients:
        client.g.peers[2].rightHandPosition = None
    before = a.read()[0][3]
    room.step(35)
    assert a.read()[0][3] == before
    assert any("INPUT_TRACKING_LOST" in text for text in b.g.logs.values())
    room.pose(2, (0, 1, 8), (.3, 1, 8))
    room.converge()
    print("PASS tracking interruption stops authoritative cleaning")

    # Join mid-round, then transfer authority while delayed old-owner traffic is in flight.
    room.clients.extend([Client(3), Client(4)])
    room.roster()
    room.step(220)
    assert all(client.net.ready and len(client.read()[1]) == 4 for client in room.clients)
    room.converge()
    delayed = [event for actor, event in room.history if actor == 1][-24:]
    room.clients.remove(a)
    room.roster()
    room.step(210)
    assert b.net.isAuthority(b.net), (b.net.ready, b.net.recovering, list(b.g.logs.values())[-14:])
    for client in room.clients:
        for event in delayed:
            client.deliver(event)
    room.converge()
    assert len(list(b.read()[1].keys())) == 3 and b.state.score >= 1, b.view()
    print("PASS four-client late join, authority departure, delayed departed-owner packets")

    # Lose a whole transaction, then recover with atomic periodic snapshots.
    room.spray([2], panel=3)
    room.drop = True
    room.step(35)
    room.drop = False
    room.converge()
    print("PASS lost snapshots recover and converge")

    # All five shared panels plus one SDK player at exit completes the team together.
    for panel in range(5):
        room.spray([2, 3, 4], panel)
        room.step(100)
        room.spraying.clear()
        room.step(180)
    room.spraying.clear()
    room.step(60)
    assert b.state.score == 5 and b.state.phase == 1, b.view()
    room.pose(3, (0, 1, 51), (0, 1, 50))
    room.converge()
    assert all(client.state.phase == 2 for client in room.clients)
    old_round = b.net.round
    old = [event for actor, event in room.history if actor == 2][-24:]
    c = room.clients[1]
    center = c.g.objects.HandPanel.position
    room.pose(3, (0, 1, 51), (center.x, center.y, center.z - .5))
    room.step(3)
    room.drop = True  # Lose the first hand-panel intent, then let its same-round retry arrive.
    room.pose(3, (0, 1, 51), (center.x, center.y, center.z + .35))
    room.step(20)
    room.drop = False
    room.step(160)
    assert b.net.round == old_round + 1 and b.state.level == 2 and b.state.score == 0
    for client in room.clients:
        for event in old:
            client.deliver(event)
    room.converge()
    assert all(client.net.round == old_round + 1 and client.state.phase == 1 for client in room.clients)
    print("PASS team clear, hand-panel restart retries after packet loss, stale generation rejection")

    # Drain water while aiming at a wall. Continued motion cannot spend negative water.
    room.pose(3, (0, 1, 8), (0, 1, 8))
    room.spraying[3] = (0, 1, 8)
    room.step(450)
    assert b.water(3) == 0
    assert all(value >= 0 for _, value in b.view()[-1])
    room.converge()
    assert b.water(3) == 1
    print("PASS per-player exhaustion and refill after empty tank")

    # A lobby round trip must recover the active owner's term and committed state.
    c.g.LocalPlayer.isInVStump = True
    room.step(80)
    assert not c.net.ready
    c.g.LocalPlayer.isInVStump = False
    room.step(220)
    room.converge()
    assert c.net.ready and c.net.term == b.net.term
    print("PASS lobby leave/re-entry recovers current authority term")

    # A fresh lowest-ID VM has no game state and must recover from surviving donors.
    fresh = Client(1)
    room.clients.append(fresh)
    room.roster()
    room.step(500)
    room.converge()
    assert fresh.net.isAuthority(fresh.net) and fresh.state.level == 2
    assert fresh.net.round == old_round + 1
    assert len(list(fresh.read()[1].keys())) == 4
    print("PASS fresh low-ID authority recovers level, round and participants from peers")

    # A long frame cannot generate spray from an old hand sample.
    room.spraying.clear()
    fresh.g.clock += 2
    fresh.g.LocalPlayer.rightHandPosition = fresh.g.Vec3.new(-2.5, 1, 10)
    fresh.g.tick()
    room.step(35)
    assert fresh.read()[1][1].active == 0
    assert any("FRAME_GAP" in text for text in fresh.g.logs.values())
    print("PASS tracking resume after a long frame creates no spray")

    before = fresh.view()
    malformed = fresh.lua.table_from({1: fresh.lua.table_from([0, 0, 0])})
    assert fresh.net.options.onSnapshot(malformed, fresh.net.round) is False
    assert fresh.view() == before
    print("PASS malformed semantic snapshot rejects atomically without state mutation")

    for client in [a] + room.clients:
        assert max(sum(start <= stamp < start + 1 for stamp in client.sent)
                   for start in client.sent) <= 14
    assert any("NET_REJECT" in text for text in b.g.logs.values())
    print("PASS fixed ten-field numeric/vector/player payload, <=14 events per rolling second")


if __name__ == "__main__":
    run()
