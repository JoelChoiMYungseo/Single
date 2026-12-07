"""Independent Lua VMs execute the shipped Fighting adapter and real PortNet transport."""
from pathlib import Path
import sys
import json
import hashlib

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT.parent / '.codex/test-deps'))
from lupa import LuaRuntime

SDK = r'''
local V={}; V.__index=V
Vec3={new=function(x,y,z) return setmetatable({x=x,y=y,z=z},V) end}
function V.__add(a,b) return Vec3.new(a.x+b.x,a.y+b.y,a.z+b.z) end
function V.__sub(a,b) return Vec3.new(a.x-b.x,a.y-b.y,a.z-b.z) end
function V.__mul(a,b) return Vec3.new(a.x*b,a.y*b,a.z*b) end
function V.__div(a,b) return Vec3.new(a.x/b,a.y/b,a.z/b) end
function V:dot(b) return self.x*b.x+self.y*b.y+self.z*b.z end
function V:length() return math.sqrt(self:dot(self)) end
function V:getSafeNormal() local n=self:length(); return n>0 and self/n or Vec3.new(0,0,0) end
now=0; os.clock=function() return now end
logs={}; print=function(message) table.insert(logs,tostring(message)) end
objects={}
for _,name in ipairs({'PortOrigin','FightingStatus','Opponent','HandPanel','HandPanelLabel','EntryInstruction'}) do
    objects[name]={position=Vec3.new(0,0,0),text='',visible=true,
        setText=function(self,text) self.text=text end,
        setVisibility=function(self,value) self.visible=value end,
        setColor=function() end}
end
objects.Opponent.position=Vec3.new(0,1,10)
GameObject={findGameObject=function(name) return objects[name] end}
PlayerInput={}; vibrations=0
function startVibration() vibrations=vibrations+1 end
function setPlayerPosition(position) LocalPlayer.bodyPosition=position end
function setPlayerVelocity() end
'''
EXPORT = '\n_test={network=network,state=function() return duel end,rows=stateRows,apply=applyRows,signal=combatSignal,model=Fighting,training=function() return training end}\n'

class Client:
    def __init__(self, room, actor):
        self.room, self.actor = room, actor
        self.lua = LuaRuntime(unpack_returned_tuples=True)
        self.lua.execute(SDK)
        self.g = self.lua.globals()
        self.players = {}
        self.g.emitEvent = self.emit
        for other in range(1, 5):
            p = self.lua.table(playerID=other, playerName=f'P{other}', isInVStump=False)
            self.players[other] = p
        self.g.LocalPlayer = self.players[actor]
        self.sync()
        self.lua.execute(room.source + EXPORT)
        self.api = self.g._test

    def sync(self):
        self.g.Players = self.lua.table_from([self.players[i] for i in self.room.members])
        for actor in self.room.members:
            p = self.players[actor]
            for key, value in self.room.poses[actor].items():
                p[key] = None if value is None else self.g.Vec3.new(*value)

    def encode(self, value):
        if isinstance(value, (int, float)):
            return value
        if value.playerID is not None:
            return {'player': int(value.playerID)}
        return {'vector': (value.x, value.y, value.z)}

    def decode(self, value):
        if isinstance(value, dict):
            if 'player' in value:
                return self.players[value['player']]
            return self.g.Vec3.new(*value['vector'])
        return value

    def emit(self, tag, data):
        payload = [self.encode(data[i]) for i in range(1, len(data)+1)]
        assert len(payload) <= 10
        self.room.sent.append((self.room.time, self.actor, payload[5]))
        for target in self.room.members:
            if target != self.actor:
                row_delay = .25 if self.room.reorder and payload[5] == 1 and payload[6] % 2 else 0
                self.room.events.append((self.room.time+self.room.delay+row_delay, target, tag, payload))
                if self.room.duplicates:
                    self.room.events.append((self.room.time+self.room.delay+.04, target, tag, payload))

    def state(self):
        s = self.api.state()
        return (int(s.phase), int(s.round), int(s.match), int(s.hp[1]), int(s.hp[2]),
                int(s.wins[1]), int(s.wins[2]), int(s.fighters[1]), int(s.fighters[2]))

class Room:
    def __init__(self, count=2, delay=.03, duplicates=False, members=None):
        self.members = members or list(range(1, count+1))
        self.poses = {i: {'bodyPosition': (i*.3, 1.2, 4),
                          'leftHandPosition': (i*.3-.2, 1.3, 4),
                          'rightHandPosition': (i*.3+.2, 1.3, 4)} for i in range(1,5)}
        port = ROOT / 'Assets/Port'
        manifest = json.loads((port / 'MultiplayerSources.json').read_text(encoding='utf-8-sig'))
        scripts = next(item['scripts'] for item in manifest['maps'] if item['game'] == 'Fighting')
        self.source = '\n'.join([
            (port / 'HandHit.txt').read_text(encoding='utf-8-sig'),
            'build = ' + json.dumps(manifest['version']),
            (port / 'MultiplayerCommon.txt').read_text(encoding='utf-8-sig'),
            *[(port / name).read_text(encoding='utf-8-sig') for name in scripts]])
        self.time, self.delay, self.duplicates = 0, delay, duplicates
        self.events, self.sent = [], []
        self.drop_rows = False
        self.drop_signals, self.reorder = False, False
        self.health_ceiling = None
        self.clients = {i: Client(self,i) for i in self.members}

    def run(self, seconds):
        for _ in range(round(seconds/.02)):
            self.time += .02
            for actor in self.members:
                c = self.clients[actor]
                c.sync(); c.g.now = self.time; c.g.tick()
            due = [event for event in self.events if event[0] <= self.time]
            self.events = [event for event in self.events if event[0] > self.time]
            for _, actor, tag, payload in sorted(due, key=lambda event: event[0]):
                if actor in self.members:
                    if self.drop_rows and payload[5] == 1 and payload[6] == 3:
                        continue
                    if self.drop_signals and payload[5] == 5:
                        continue
                    c = self.clients[actor]
                    c.g.onEvent(tag, c.lua.table_from([c.decode(v) for v in payload]))
            for actor in self.members:
                logs = self.clients[actor].g.logs
                assert not any('RUNTIME_ERROR' in logs[i] for i in range(1,len(logs)+1)), list(logs.values())
                if self.health_ceiling is not None:
                    assert self.clients[actor].state()[4] <= self.health_ceiling

    def equal(self):
        states = [self.clients[i].state() for i in self.members]
        assert len(set(states)) == 1, states
        return states[0]

    def budget(self):
        for time, actor, _ in self.sent:
            assert sum(1 for t,a,_ in self.sent if a==actor and time<=t<time+1) <= 14


def check_model(client):
    lua = client.lua
    lua.execute(r'''
local F=_test.model
local function p(id,x)
    return {playerID=id,bodyPosition=Vec3.new(x,1.2,16),leftHandPosition=Vec3.new(x,1.2,15.7),rightHandPosition=Vec3.new(x,1.2,15.7)}
end
local a,b=p(1,0),p(2,.8)
local s=F.new(); s.ready[1]=true; s.ready[2]=true; F.roster(s,{a,b})
assert(s.phase==1 and s.fighters[1]==1 and s.fighters[2]==2)
s.phase=2; s.remaining=60
F.step(s,.05)
a.rightHandPosition=Vec3.new(.55,1.75,16)
-- Seed a nearby high punch start, then sweep through head sphere.
s.samples[1][2]=Vec3.new(.3,1.75,16)
F.step(s,.05)
assert(s.hp[2]==8 and s.notice==1,'high punch')
assert(s.stop[1]>0 and s.stop[2]>0,'bilateral hitstop')
local health=s.hp[2]; F.step(s,.02); assert(s.hp[2]==health,'hitstop/cooldown')
-- Body hit and counter exposure.
s.cooldown={0,0}; s.stop={0,0}; s.exposed={0,.4}
a.rightHandPosition=Vec3.new(.55,1.2,16); s.samples[1][2]=Vec3.new(.3,1.2,16)
F.step(s,.05); assert(s.hp[2]==health-3 and s.notice==4,'counter')
-- A two-hand guard near the incoming high fist blocks.
s.cooldown={0,0}; s.stop={0,0}; s.exposed={0,0}
b.leftHandPosition=Vec3.new(.55,1.75,16); b.rightHandPosition=Vec3.new(.55,1.75,16)
a.rightHandPosition=Vec3.new(.55,1.75,16); s.samples[1][2]=Vec3.new(.3,1.75,16)
F.step(s,.05); assert(s.notice==3 and s.stun[1]==.5,'arm guard and block stun')
-- One raised hand cannot block. Slow motion and body translation cannot hit.
s.cooldown={0,0}; s.stop={0,0}; s.stun={0,0}; s.exposed={0,0}
b.leftHandPosition=Vec3.new(.55,.8,16)
a.rightHandPosition=Vec3.new(.55,1.75,16); s.samples[1][2]=Vec3.new(.3,1.75,16)
health=s.hp[2]; F.step(s,.05); assert(s.hp[2]==health-2,'one hand guard fails')
s.cooldown={0,0}; s.stop={0,0}; s.exposed={0,0}
health=s.hp[2]; s.samples[1][2]=a.rightHandPosition-Vec3.new(.01,0,0)
F.step(s,.05); assert(s.hp[2]==health,'slow touch rejected')
local motion=Vec3.new(.2,0,0)
a.bodyPosition=a.bodyPosition+motion; a.leftHandPosition=a.leftHandPosition+motion; a.rightHandPosition=a.rightHandPosition+motion
F.step(s,.05); assert(s.hp[2]==health,'locomotion rejected')
-- Missing input and long frames cannot become a punch.
b.rightHandPosition=nil; health=s.hp[2]; F.step(s,.05); assert(s.notice==6 and s.hp[2]==health)
b.rightHandPosition=Vec3.new(.55,1.75,16); F.step(s,.5); assert(s.hp[2]==health)
-- Player exit promotes queue, resets old round.
local c=p(3,2); s.ready[3]=true; F.roster(s,{a,b,c}); assert(s.queue[1]==3)
F.roster(s,{a,c}); assert(s.fighters[2]==3 and s.phase==1 and s.wins[1]==0)
-- Timeout and two wins finish a match.
s.phase=2; s.remaining=.01; s.hp={10,5}; F.step(s,.02); assert(s.wins[1]==1 and s.phase==3)
s.phase=2; s.remaining=.01; F.step(s,.02); assert(s.wins[1]==2 and s.phase==4)
''')

def hit_panel(room, actor):
    center=room.clients[actor].g.objects.HandPanel.position
    room.poses[actor]['leftHandPosition']=(center.x,center.y,center.z-.6)
    room.run(.04)
    room.poses[actor]['leftHandPosition']=(center.x,center.y,center.z)
    room.run(.04)


def main():
    results = []
    room = Room(4, delay=.12, duplicates=True)
    room.run(12)
    state = room.equal()
    assert state[0] == 2 and state[7:9] == (1,2), state
    assert list(room.clients[1].api.state().queue.values()) == [3,4]
    results.append('4 independent clients assign two fighters and FIFO spectators under delay/duplicates')
    check_model(room.clients[1]); results.append('swept high hit, counter, bilateral hitstop, two-arm block/stun, tracking loss, long frame, departure promotion, rounds')
    actual=Room(2)
    actual.run(9)
    actual.poses[1]={'bodyPosition':(0,1.2,10.65),'leftHandPosition':(-.2,1.3,10.4),'rightHandPosition':(.3,1.75,10.65)}
    actual.poses[2]={'bodyPosition':(.8,1.2,10.65),'leftHandPosition':(1,1,10.4),'rightHandPosition':(1,1,10.4)}
    actual.run(.2)
    actual.poses[1]['rightHandPosition']=(.55,1.75,10.65)
    actual.run(3)
    assert actual.equal()[4] == 8
    assert actual.clients[1].g.vibrations > 0 and actual.clients[2].g.vibrations > 0
    results.append('normal tick consumes SDK opponent poses and synchronizes a real high punch with bilateral haptics')
    actual.drop_signals=True
    actual.poses[1]['rightHandPosition']=(.3,1.2,10.65)
    actual.run(.5)
    actual.poses[1]['rightHandPosition']=(.55,1.2,10.65)
    actual.run(3)
    assert actual.equal()[4] == 7
    results.append('lost combat signal recovers middle-hit HP from complete snapshot')
    actual.poses[2]['rightHandPosition']=None
    actual.run(.5)
    assert actual.clients[1].api.state().notice == 6
    actual.poses[2]['rightHandPosition']=(1,1,10.4)
    actual.run(2)
    assert actual.equal()[4] == 7
    actual.reorder=True
    actual.run(4)
    actual.equal(); actual.budget()
    results.append('tracking pause/resume and reordered snapshot rows retain combat state')
    # Urgent signal advances state while an older frozen snapshot is in flight.
    authority = room.clients[1]
    authority.lua.execute('local s=_test.state(); s.hp[2]=6; s.revision=s.revision+1; _test.network:signal(1,Vec3.new(s.revision,1,2),Vec3.new(10,6,50),Vec3.new(0,0,0))')
    room.run(.4)
    room.health_ceiling = 6
    room.run(2.5)
    assert all(room.clients[i].state()[4] == 6 for i in room.members)
    room.health_ceiling = None
    results.append('priority signal and subsequent stale snapshot preserve assigned HP')
    # An incomplete transaction cannot commit any rows. A later repeat recovers.
    room.drop_rows = True
    room.run(3)
    authority.lua.execute('local s=_test.state(); s.hp[2]=5; s.revision=s.revision+1')
    room.run(3)
    assert room.clients[2].state()[4] == 6
    room.drop_rows = False
    room.run(3)
    assert room.equal()[4] == 5
    results.append('missing snapshot row prevents partial application and periodic repeat recovers')
    authority.lua.execute('local s=_test.state(); s.phase=4; s.wins={2,0}; s.winner=1; s.revision=s.revision+1')
    room.run(3)
    previous_generation=room.clients[1].api.network.round
    assert room.clients[1].g.objects.HandPanel.visible
    assert room.clients[2].g.objects.HandPanel.visible
    hit_panel(room,1)
    hit_panel(room,2)
    room.run(6)
    assert room.equal()[2] == 2
    assert room.clients[2].api.network.round == previous_generation+1
    results.append('both fighters hit visible plates to consent to rematch and advance generation')
    room.members.remove(1); room.run(7)
    state=room.equal(); assert state[7:9] == (3,2),state
    results.append('authority exit resumes committed state and promotes waiting fighter')
    room.budget(); results.append('all emitted packets stay at or below 14 per rolling second')
    late=Room(2)
    late.run(8)
    late.members.append(3); late.clients[3]=Client(late,3)
    late.run(6)
    assert late.equal()[7:9] == (1,2)
    assert late.clients[3].api.state().queue[1] == 3
    results.append('late spectator recovers complete state and joins waiting queue')
    returning=late.clients[2]
    late.members.remove(2); returning.g.LocalPlayer.isInVStump=True
    returning.g.tick(); late.run(4)
    returning.g.LocalPlayer.isInVStump=False
    late.members.append(2); late.run(7)
    late.equal()
    results.append('lobby return converges to authority state')
    lower=Room(members=[2,3])
    lower.run(8)
    lower.clients[2].lua.execute('local s=_test.state(); s.hp[2]=7; s.revision=s.revision+1')
    lower.run(3)
    lower.members.append(1); lower.clients[1]=Client(lower,1)
    lower.run(9)
    assert lower.equal()[4] == 7
    assert lower.equal()[7:9] == (2,3)
    results.append('lower-ID late authority recovers existing fighters and HP')
    solo=Room(1); solo.run(2); assert solo.clients[1].state()[0]==0
    assert 'SOLO TRAINING' in solo.clients[1].g.objects.FightingStatus.text
    results.append('one-player room explicitly displays solo training')
    solo.clients[1].api.training().result=1
    solo.run(.1)
    assert solo.clients[1].g.objects.HandPanel.visible
    hit_panel(solo,1)
    solo.run(.3)
    assert solo.clients[1].api.training().result == 0
    results.append('solo player hits visible plate to restart training')
    solo.poses[1]['bodyPosition']=(0,1.2,8)
    solo.run(.1)
    solo.poses[1]['bodyPosition']=(0,1.2,4)
    solo.run(.1)
    assert not solo.clients[1].api.state().ready[1]
    results.append('returning through visible green entry leaves participation without hardware buttons')
    port = ROOT / 'Assets/Port'
    sources = ['HandHit.txt','MultiplayerCommon.txt','FightingDuel.txt','FightingRun.txt','MultiplayerSources.json']
    hashes = {name: hashlib.sha256((port/name).read_bytes()).hexdigest() for name in sources}
    print(json.dumps({'passed':results,'independent_vms':4,
                      'source_sha256':hashes,
                      'sdk_validation':'separate Unity-SDK-validation.log',
                      'quest_two_devices':'not run'},indent=2))

if __name__ == '__main__':
    main()

