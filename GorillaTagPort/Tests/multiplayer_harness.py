"""Small deterministic room with independent Lua VMs and serialized SDK events."""
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT.parent / ".codex/test-deps"))
from lupa import LuaRuntime

SDK = """
local mt={}; mt.__index=mt
Vec3={new=function(x,y,z) return setmetatable({x=x,y=y,z=z},mt) end}
function mt.__add(a,b) return Vec3.new(a.x+b.x,a.y+b.y,a.z+b.z) end
function mt.__sub(a,b) return Vec3.new(a.x-b.x,a.y-b.y,a.z-b.z) end
function mt.__mul(a,b) return Vec3.new(a.x*b,a.y*b,a.z*b) end
function mt:dot(v) return self.x*v.x+self.y*v.y+self.z*v.z end
function mt:length() return math.sqrt(self:dot(self)) end
Vec3.rotate=function(v,q) return q.direction or v end
Quat={fromDirection=function(v) return {direction=v} end}
testClock=0; os.clock=function() return testClock end
sdkPlayers={}; Players={}; objects={}; rumbles=0
PlayerSettings={}
GameObject={findGameObject=function(name)
    if not objects[name] then
        local object={position=Vec3.new(0,0,0),scale=Vec3.new(1,1,1),visible=true}
        function object:setVisibility(value) self.visible=value end
        function object:setCollision(value) self.collision=value end
        function object:setText(value) self.text=value end
        function object:setColor(value) self.color=value end
        objects[name]=object
    end
    return objects[name]
end}
function setPlayerPosition(pos) teleport(pos.x,pos.y,pos.z) end
function startVibration() rumbles=rumbles+1 end
function sdkPose(id,x,y,z,lobby,tracked,hx,hy,hz)
    local p=sdkPlayers[id]
    if not p then p={playerID=id,playerName="Player "..id};sdkPlayers[id]=p end
    p.bodyPosition=Vec3.new(x,y,z)
    p.isInVStump=lobby
    p.rightHandPosition=tracked and Vec3.new(hx,hy,hz) or nil
    p.leftHandPosition=tracked and Vec3.new(x-.3,y,z) or nil
    p.rightHandRotation=tracked and {} or nil
    p.leftHandRotation=tracked and {} or nil
end
"""


def source(*files):
    return "\n".join((ROOT / "Assets/Port" / file).read_text(encoding="utf-8-sig")
                     for file in files)


class Client:
    def __init__(self, room, player_id):
        self.id = player_id
        self.room = room
        self.lua = LuaRuntime(unpack_returned_tuples=True)
        self.g = self.lua.globals()
        self.logs = []
        self.g.print = lambda text: self.logs.append(str(text))
        self.lua.execute(SDK)
        self.g.emitEvent = lambda tag, data: room.emit(self.id, tag, data)
        self.g.teleport = lambda x, y, z: room.place(self.id, x, y, z)
        self.test = None


class Room:
    def __init__(self, code, expose, ids=(1, 2)):
        self.code, self.expose = code, expose
        self.clients, self.poses, self.queue, self.sent = {}, {}, [], []
        self.time = 0.0
        self.delay = 0.0
        self.duplicate = False
        self.reorder = False
        self.drop = None
        for player_id in ids:
            self.add(player_id)

    def add(self, player_id):
        client = Client(self, player_id)
        self.clients[player_id] = client
        self.poses[player_id] = dict(x=0, y=1.2, z=1.25, lobby=False, tracked=True,
                                    hx=.3, hy=1.2, hz=1.25)
        self.refresh()
        client.g.LocalPlayer = client.g.sdkPlayers[player_id]
        client.test = client.lua.execute(self.code + "\n" + self.expose)
        return client

    def refresh(self):
        for client in self.clients.values():
            roster = client.lua.table()
            for index, (player_id, pose) in enumerate(sorted(self.poses.items()), 1):
                client.g.sdkPose(player_id, *pose.values())
                roster[index] = client.g.sdkPlayers[player_id]
            client.g.Players = roster

    def place(self, player_id, x, y, z):
        self.poses[player_id].update(x=x, y=y, z=z)
        self.refresh()

    def hand(self, player_id, x, y, z, tracked=True):
        self.poses[player_id].update(hx=x, hy=y, hz=z, tracked=tracked)
        self.refresh()

    def lobby(self, player_id, value):
        self.poses[player_id]["lobby"] = value
        self.refresh()

    def remove(self, player_id):
        del self.clients[player_id]
        del self.poses[player_id]
        self.refresh()

    @staticmethod
    def encode(value):
        if type(value) in (float, int):
            return value
        if value["playerID"] is not None:
            return ("player", value["playerID"])
        if value["x"] is not None:
            return ("vec", value["x"], value["y"], value["z"])
        raise AssertionError("Unsupported wire value")

    @staticmethod
    def decode(client, value):
        if isinstance(value, tuple):
            if value[0] == "player":
                player = client.g.sdkPlayers[value[1]]
                return player if player is not None else 0
            return client.g.Vec3.new(*value[1:])
        return value

    def emit(self, sender, tag, data):
        assert len(data) == 10
        packet = tuple(self.encode(data[i]) for i in range(1, 11))
        self.sent.append((self.time, sender, tag, packet))
        if self.drop and self.drop(sender, packet):
            return
        lag = self.delay + (.22 if self.reorder and packet[5] in (0, 6) else 0)
        for receiver in self.clients:
            if receiver != sender:
                self.queue.append((self.time + lag, receiver, tag, packet))
                if self.duplicate:
                    self.queue.append((self.time + lag + .01, receiver, tag, packet))

    def deliver(self):
        due = [event for event in self.queue if event[0] <= self.time]
        self.queue = [event for event in self.queue if event[0] > self.time]
        for _, receiver, tag, packet in due:
            if receiver in self.clients:
                client = self.clients[receiver]
                client.g.onEvent(tag, client.lua.table_from([self.decode(client, v) for v in packet]))

    def step(self, seconds, dt=.02):
        for _ in range(round(seconds / dt)):
            self.time += dt
            self.deliver()
            for client in list(self.clients.values()):
                client.g.testClock = self.time
                client.g.tick(dt)
                assert not any("RUNTIME_ERROR" in text for text in client.logs), client.logs[-4:]
            self.deliver()

    def owner(self):
        owners = [c for c in self.clients.values() if c.test.net.isAuthority(c.test.net)]
        assert len(owners) == 1, [(c.id, c.test.net.ready, c.test.net.term) for c in self.clients.values()]
        return owners[0]

    def budget(self):
        for time, sender, _, _ in self.sent:
            assert sum(sender == other and time-1 < stamp <= time
                       for stamp, other, _, _ in self.sent) <= 14

