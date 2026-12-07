"""Actual PortNet protocol across independent VMs, including recovery and pacing."""
from multiplayer_harness import Room, source

CODE = source("MultiplayerCommon.txt") + """
local state={value=17,epoch=0}
local signals={}
local net
net=PortNet.new({
 tag="CommonTest", log=function(event,detail) print(event.." "..detail) end,
 onSnapshot=function(rows,round) state.value=rows[101][1]; state.epoch=round end,
 onSignal=function(code,a,b,c,round) table.insert(signals,{code,a,round}) end,
})
function tick(dt)
 net:tick(dt)
 if net:isAuthority() then net:publish({{1,4,0,0},{101,state.value,0,0}}) end
end
function onEvent(tag,data) return net:onEvent(tag,data) end
"""
EXPOSE = "return {net=net,state=state,signals=signals}"


def run():
    room = Room(CODE, EXPOSE)
    room.reorder = room.duplicate = True
    room.step(3)
    owner = room.owner()
    owner.test.state.value = 44
    owner.test.net.newRound(owner.test.net)
    room.step(3)
    assert all(c.test.state.value == 44 for c in room.clients.values())
    assert room.clients[2].test.net.round == 1

    # Priority signal preempts a large frozen transaction without committing it.
    net = owner.test.net
    rows = owner.lua.table_from([owner.lua.table_from([i, i, 0, 0]) for i in range(1, 49)])
    net.publish(net, rows)
    room.step(.08)
    before = room.time
    net.signal(net, 7, 55, 0, 0)
    room.step(.1)
    assert any(event[0] - before <= .1 and event[3][5] == 5 for event in room.sent
               if event[0] >= before)
    assert owner.test.signals[1][2] == 55
    room.step(.2)
    assert room.clients[2].test.signals[1][2] == 55

    # Ordinary peer returns to exactly the same authority term.
    room.lobby(2, True)
    room.step(.3)
    room.lobby(2, False)
    room.step(4)
    assert room.clients[2].test.state.value == 44
    assert room.clients[2].test.net.term == owner.test.net.term

    # Current authority visits the lobby, then resumes after a donated snapshot.
    room.lobby(1, True)
    room.step(3)
    assert room.owner().id == 2
    room.owner().test.state.value = 91
    room.step(2)
    room.lobby(1, False)
    room.step(4)
    assert room.owner().id == 1
    assert all(c.test.state.value == 91 for c in room.clients.values())

    # Stateless lower-ID joins a running round and inherits the committed value.
    room = Room(CODE, EXPOSE, ids=(2, 3))
    room.step(3)
    owner = room.owner()
    owner.test.state.value = 73
    owner.test.net.newRound(owner.test.net)
    room.step(2)
    old = room.sent[-1]
    room.add(1)
    room.step(4)
    assert room.owner().id == 1
    assert all(c.test.state.value == 73 and c.test.net.round == 1 for c in room.clients.values())
    # The previous authority's delayed packet cannot overwrite the new term.
    room.queue.append((room.time, 1, old[2], old[3]))
    room.step(.2)
    assert room.owner().test.state.value == 73
    assert any("NET_AUTHORITY_RECOVERY" in text for text in room.clients[1].logs)
    room.budget()

    # All donation packets are lost for the first 1.5 seconds of an election.
    room = Room(CODE, EXPOSE, ids=(2, 3))
    room.step(3)
    owner = room.owner()
    owner.test.state.value = 108
    owner.test.net.newRound(owner.test.net)
    room.step(2)
    newcomer = room.add(1)
    deadline = room.time + 1.5
    room.drop = lambda sender, packet: room.time < deadline and packet[5] in (6, 7, 8)
    room.step(1.4)
    assert not newcomer.test.net.ready and newcomer.test.state.value == 17
    room.step(5)
    assert room.owner().id == 1
    assert all(c.test.state.value == 108 for c in room.clients.values())
    # Once the new owner's complete snapshot arrives, donors stop consuming their send slots.
    room.step(2)
    assert all(c.test.net.donation is None for c in room.clients.values())
    room.budget()
    print("PASS PortNet sparse snapshots, reordered duplicates, signal preemption, lobby/authority return, lower-ID recovery, stale authority and rolling budget")


if __name__ == "__main__":
    run()

