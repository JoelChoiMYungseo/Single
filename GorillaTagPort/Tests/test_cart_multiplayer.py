"""Real PortNet + Cart in independent SDK VMs. No Quest certification."""
from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).resolve().parents[2] / '.codex/test-deps'))
from lupa import LuaRuntime
from check_exports import compose
ROOT = Path(__file__).resolve().parents[1]
MOCK = r'''
local mt={}; mt.__index=mt
Vec3={new=function(x,y,z) return setmetatable({x=x,y=y,z=z},mt) end}
function mt.__add(a,b) return Vec3.new(a.x+b.x,a.y+b.y,a.z+b.z) end
function mt.__sub(a,b) return Vec3.new(a.x-b.x,a.y-b.y,a.z-b.z) end
function mt.__mul(a,b) return Vec3.new(a.x*b,a.y*b,a.z*b) end
function mt:length() return math.sqrt(self.x*self.x+self.y*self.y+self.z*self.z) end
function mt:dot(b) return self.x*b.x+self.y*b.y+self.z*b.z end
clock=0; os.clock=function() return clock end
objects={PortOrigin={position=Vec3.new(100,0,200)},CartStatus={}}
function objects.CartStatus:setText(text) label=text end
GameObject={findGameObject=function(name) return objects[name] end}
PlayerInput={rightTrigger=0}; Players={}; logLines={}
print=function(line) table.insert(logLines,tostring(line)) end
function emitEvent(tag,data) send(tag,data) end
function setPlayerPosition(p,keep) teleport(p.x,p.y,p.z); LocalPlayer.bodyPosition=p end
function startVibration() end
function makePlayer(id)
 local p={playerID=id,playerName='P'..id,isInVStump=false,isMasterClient=id==1,
 bodyPosition=Vec3.new(100,1.2,203),leftHandPosition=Vec3.new(100,1,203),rightHandPosition=Vec3.new(100,1,203)}
 Players[#Players+1]=p; return p
end
'''
SOURCE = compose("Cart")

class Room:
    def __init__(self, count):
        self.time = 0
        identifiers = range(1, count + 1) if isinstance(count, int) else count
        self.world = {i: (100, 1.2, 203) for i in identifiers}
        self.lobby = set()
        self.clients = {}
        self.queue = []
        self.history = []
        self.duplicate = False
        self.drop = False
        self.reverse = False
        for i in self.world:
            self.add(i)

    def encode(self, v):
        if isinstance(v, (float, int, str)):
            return v
        if v['playerID'] is not None:
            return ('player', int(v['playerID']))
        if v['x'] is not None:
            return ('vector', v['x'], v['y'], v['z'])
        raise AssertionError(f'Unsupported payload {v}')

    def add(self, identifier):
        lua = LuaRuntime(unpack_returned_tuples=True)
        lua.execute(MOCK)
        g = lua.globals()
        players = {i: g.makePlayer(i) for i in self.world}
        g.LocalPlayer = players[identifier]
        g.teleport = lambda x,y,z: self.world.__setitem__(identifier, (x,y,z))
        def send(tag, data):
            packet = [self.encode(data[i]) for i in range(1, 11)]
            self.history.append((self.time, identifier, packet))
            if not self.drop:
                self.queue.append((identifier, tag, packet))
        g.send = send
        api = lua.execute(SOURCE + '\nreturn {state=Cart,net=net,spawn=spawn,apply=apply,signal=signal}')
        self.clients[identifier] = (lua, g, players, api)
        return api

    def decode(self, value, client):
        lua, g, players, api = client
        if isinstance(value, tuple):
            if value[0] == 'player':
                identifier = value[1]
                if identifier not in players:
                    players[identifier] = g.makePlayer(identifier)
                return players[identifier]
            return g.Vec3.new(*value[1:])
        return value

    def step(self, seconds=.02):
        for _ in range(round(seconds/.02)):
            self.time += .02
            for identifier, (lua, g, players, api) in list(self.clients.items()):
                for i, pos in self.world.items():
                    if i not in players:
                        players[i] = g.makePlayer(i)
                    players[i].bodyPosition = g.Vec3.new(*pos) if pos else None
                    players[i].isInVStump = i in self.lobby
                for i in set(players) - set(self.world):
                    players[i].isInVStump = True
                g.clock = self.time + identifier * 13  # clocks are intentionally unrelated
                g.tick()
                errors = [v for _,v in g.logLines.items() if 'RUNTIME_ERROR' in v or 'RUN_STOPPED' in v]
                assert not errors, errors
            queued, self.queue = self.queue, []
            if self.reverse:
                queued.reverse()
            for sender, tag, packet in queued:
                for identifier, client in list(self.clients.items()):
                    if identifier == sender:
                        continue
                    lua, g, players, api = client
                    payload = lua.table_from([self.decode(v, client) for v in packet])
                    g.onEvent(tag, payload)
                    if self.duplicate:
                        g.onEvent(tag, payload)

    def state(self, identifier=1):
        return self.clients[identifier][3].state

    def racers(self, identifier=1):
        return {int(r.player.playerID): (int(r.gate), int(r.status), int(r.rank), int(r.slot), int(r.ready))
                for _,r in self.state(identifier).racers.items()}

    def move(self, identifier, x,y,z):
        self.world[identifier] = (100+x, y, 200+z)

    def hit_ready(self):
        centers={}
        for identifier,(lua,g,players,api) in self.clients.items():
            racer=next(r for _,r in api.state.racers.items() if r.player.playerID==identifier)
            p=api.spawn(racer.slot)
            centers[identifier]=(100+p.x,p.y+.2,200+p.z+1)
            g.LocalPlayer.rightHandPosition=g.Vec3.new(100+p.x,p.y+.2,200+p.z+.55)
        self.step(.02)
        for identifier,(_,g,_,_) in self.clients.items():
            x,y,z=centers[identifier]
            g.LocalPlayer.rightHandPosition=g.Vec3.new(x,y,z+.35)
        self.step(.02)

    def ready(self):
        self.step(5)
        assert all(len(self.racers(i)) == len(self.clients) for i in self.clients), [self.racers(i) for i in self.clients]
        # Buttons alone cannot mark a participant ready.
        for _,g,_,_ in self.clients.values(): g.PlayerInput.rightTrigger=1
        self.step(.5)
        assert all(r.ready==0 for _,r in self.state(next(iter(self.clients))).racers.items())
        self.hit_ready()
        self.step(8)
        assert all(self.state(i).phase == 3 for i in self.clients)

    def gate(self, identifier, number):
        z=20+(number-1)*20
        self.move(identifier, -1.4 if number%2 else 1.4, 5-(z-35)*.13165,z)
        self.step(.1)

    def equal(self):
        self.step(3)
        ids=list(self.clients)
        expected=self.racers(ids[0])
        assert all(self.racers(i)==expected for i in ids), [self.racers(i) for i in ids]
        assert all(self.state(i).phase==self.state(ids[0]).phase for i in ids)


def test_order_ranks_timeout():
    room=Room(4)
    room.ready()
    room.move(1,0,1,68); room.step(.1)
    assert room.racers()[1][0:3]==(0,1,0)
    room.gate(2,2); assert room.racers()[2][0]==0
    for i in (2,1,3):
        for gate in (1,2,3): room.gate(i,gate)
        room.move(i,0,1,68); room.step(.1)
    assert [room.racers()[i][2] for i in (2,1,3)]==[1,2,3]
    room.step(90)
    room.equal()
    assert room.racers()[4][1]==3
    assert room.state().phase==4
    for sender in room.clients:
        times=[t for t,i,p in room.history if i==sender]
        assert all(sum(t-1 < other <= t for other in times)<=14 for t in times)
    # Same sampled finish ties use assigned slot order.
    print('PASS four clients ordered checkpoints, ranks, timeout, <=14 events/s')


def test_tie_countdown_and_round_replay():
    room=Room(2); room.ready()
    for gate in (1,2,3):
        z=20+(gate-1)*20
        for identifier in (1,2):
            room.move(identifier,-1.4 if gate%2 else 1.4,5-(z-35)*.13165,z)
        room.step(.1)
    for identifier in (1,2): room.move(identifier,0,1,68)
    room.step(.1)
    assert room.racers()[1][2]==1 and room.racers()[2][2]==2
    room.equal()
    stale=[record for record in room.history if record[1]==1]
    room.move(1,0,1.2,3); room.step(5)
    assert room.state().phase==1 and room.state().level==2
    lua,g,players,api=room.clients[2]
    for _,sender,packet in stale:
        g.onEvent('SingleCartNet',lua.table_from([room.decode(v,room.clients[2]) for v in packet]))
    assert room.state(2).phase==1 and room.state(2).level==2
    room=Room(2); room.step(5)
    room.hit_ready()
    room.step(1)
    assert room.state().phase==2
    del room.clients[2]; del room.world[2]
    room.step(3)
    assert room.state().phase==4
    print('PASS same-sample tie order, old round replay rejection, countdown departure cancellation')


def test_join_leave_migration_restart():
    room=Room(2); room.ready()
    room.gate(2,1); room.equal()
    room.world[3]=(100,1.2,203); room.add(3); room.step(4)
    assert 3 not in room.racers(1) and room.state(3).phase==3
    del room.clients[1]; del room.world[1]
    room.step(5)
    assert room.clients[2][3].net.isAuthority(room.clients[2][3].net)
    assert room.racers(2)[1][1]==4 and room.racers(2)[2][0]==1
    for gate in (2,3): room.gate(2,gate)
    room.move(2,0,1,68); room.step(3); room.equal()
    assert room.state(2).phase==4
    room.move(2,0,1.2,3); room.step(4)
    assert room.state(2).phase==1 and room.state(3).phase==1
    assert room.state(2).level==2
    print('PASS late spectator, authority departure, DNF, state recovery, next level')


def test_duplicates_loss_tracking():
    room=Room(2); room.duplicate=True; room.ready()
    room.gate(1,1); room.step(2)
    assert room.racers()[1][0]==1
    room.drop=True
    room.gate(1,2); room.step(1)
    room.drop=False; room.reverse=True; room.equal()
    assert room.racers(2)[1][0]==2
    room.world[2]=None; room.step(1)
    assert room.racers()[2][1]==1
    room.move(2,0,1,6); room.step(.1)
    room.clients[1][1].LocalPlayer.leftHandPosition=None
    room.clients[1][1].LocalPlayer.rightHandPosition=None
    room.step(.2)
    assert any('TRACKING_LOST' in v for _,v in room.clients[1][1].logLines.items())
    room.equal()
    print('PASS duplicate/dropped/reordered events, body and hand tracking interruption')


def test_signal_revision_and_snapshot_validation():
    countdown=Room(2); countdown.step(5)
    countdown.hit_ready()
    countdown.step(1)
    lua,g,players,api=countdown.clients[2]
    assert api.state.phase==2
    api.signal(1,g.Vec3.new(3,1,90),api.state.revision+1,0,api.state.round)
    assert all(r.status==1 for _,r in api.state.racers.items())
    room=Room(2); room.ready()
    lua,g,players,api=room.clients[2]
    state=api.state
    old=state.revision
    api.signal(1,g.Vec3.new(3,1,40),old+10,0,state.round)
    assert state.remaining==40
    stale=lua.table_from({1:lua.table_from([2,1,5]),2:lua.table_from([old,0,0])})
    api.apply(stale,state.round)
    assert state.remaining==40 and state.phase==3
    api.signal(1,g.Vec3.new(4,1,0),old+11,0,state.round+1)
    assert state.phase==3
    invalid=lua.table_from({1:lua.table_from([3,1,40]),2:lua.table_from([old+11,0,0]),
                            11:lua.table_from([1,123,g.Vec3.new(0,0,0)])})
    api.apply(invalid,state.round)
    assert state.revision==old+10
    print('PASS sparse rows, old snapshots after phase signals, wrong round, malformed rows')

def test_lobby_and_lower_id_recovery():
    room=Room(3); room.ready()
    room.gate(1,1); room.equal()
    for _ in range(2):
        room.lobby.add(3); room.step(2)
        room.lobby.remove(3); room.step(5)
        room.equal()
        assert room.state(3).phase==3 and room.racers(3)[1][0]==1
    room=Room((2,3)); room.ready()
    room.gate(2,1); room.equal()
    room.world[1]=(100,1.2,203); room.add(1)
    room.step(8); room.equal()
    assert room.state(1).phase==3 and room.racers(1)[2][0]==1
    print('PASS repeated lobby return and fresh lower-ID authority recovery')

if __name__=='__main__':
    test_order_ranks_timeout()
    test_tie_countdown_and_round_replay()
    test_join_leave_migration_restart()
    test_duplicates_loss_tracking()
    test_signal_revision_and_snapshot_validation()
    test_lobby_and_lower_id_recovery()
