"""Campaign and boss regression with real modules and independent PortNet VMs."""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from multiplayer_harness import Room, source

CODE = """
Quat.new=function(x,y,z,w) return {x=x,y=y,z=z,w=w} end
function rayCast() return nil end
""" + source(
    "HandHit.txt", "MultiplayerCommon.txt", "CoopAdventure/Campaign.txt",
    "CoopAdventure/Magnetic.txt", "CoopAdventure/Hose.txt", "CoopAdventure/Friend.txt",
    "CoopAdventure/Boss.txt", "CoopAdventure/EntryPoint.txt")
EXPOSE = "return {net=Adventure.net,A=Adventure,boss=function() return boss end}"


def setup(ids=(1, 2)):
    room = Room(CODE, EXPOSE, ids)
    room.step(4)
    for player_id, c in room.clients.items():
        slot = c.test.A.slot(c.g.LocalPlayer)
        room.place(player_id, -1.8 if slot == 1 else 1.8, 1.2, 4)
    room.step(6)
    assert room.owner().test.A.state.phase == 1
    return room


def settle(room):
    # Pause live simulation without fabricating SDK participant departure.
    room.owner().test.A.state.phase = 2
    room.step(5)
    values = [(c.test.A.state.stage, c.test.A.state.checkpoint, c.test.A.rescued,
               c.test.A.duo[1], c.test.A.duo[2], c.test.net.round,
               c.test.boss().pattern, c.test.boss().phase) for c in room.clients.values()]
    assert len(set(values)) == 1, values


def skip_to_boss(room):
    owner = room.owner()
    a = owner.test.A
    # Earlier modules have dedicated physical-input tests. Here verify stage manager routing.
    a.complete(1)
    a.rescued = 1
    a.complete(2)
    assert a.friend.unlocked
    a.complete(3)
    for player_id in room.clients:
        room.place(player_id, 0, 1.2, 59)
        room.hand(player_id, -.9, 1.2, 60.48)
    room.step(4)
    return owner


def swing(room, player_id):
    room.hand(player_id, -.9, 1.2, 60.48)
    room.step(.04)
    room.hand(player_id, .16, 1.2, 60.48)
    room.step(.02)


def run():
    room = setup()
    owner = room.owner()
    assert owner.test.A.duo[1] == 1 and owner.test.A.duo[2] == 2
    assert owner.test.net.round == 1
    assert len(owner.test.A.snapshotRows()) <= 48
    # One player leaves. State must pause, then resume through the same checkpoint.
    stage = owner.test.A.state.stage
    room.lobby(2, True)
    room.step(1)
    assert owner.test.A.paused and owner.test.A.state.stage == stage
    room.lobby(2, False)
    room.step(6)
    assert not owner.test.A.paused and owner.test.A.state.checkpoint == stage
    assert room.poses[2]["z"] > 8
    print("PASS shared ready/start, pause, partner return and checkpoint restore")

    owner = skip_to_boss(room)
    a, boss = owner.test.A, owner.test.boss()
    assert boss.phase == 0
    assert not a.friendHit(1, 1, 1, 1)  # owner cannot buff itself
    assert a.friendHit(1, 1, 2, 1)
    assert owner.test.boss().phase == 1
    swing(room, 1)
    assert owner.test.boss().phase == 1  # thrower cannot also cut
    swing(room, 2)
    assert owner.test.boss().phase == 2
    room.step(1.2)
    assert owner.test.boss().pattern == 2 and owner.test.boss().phase == 0
    assert not a.friendHit(1, 1, 2, 2)
    assert a.friendHit(1, 2, 1, 2)
    # Tracking recovery and standing blade cannot complete pattern two.
    room.hand(1, 0, 1.2, 60.48, tracked=False)
    room.step(.05)
    room.hand(1, 0, 1.2, 60.48, tracked=True)
    room.step(.02)
    assert owner.test.boss().phase == 1
    swing(room, 1)
    assert owner.test.boss().phase == 2
    room.step(1.2)
    assert a.state.stage == 5
    print("PASS two cooperative boss patterns, forced role swap, swept katana, tracking reset")

    # A checkpoint retry keeps stage5 and friend rescue, with one shared generation.
    round_before = owner.test.net.round
    assert a.retry("test")
    room.step(5)
    assert a.state.stage == 5 and a.rescued == 1 and owner.test.net.round == round_before
    # Target2 needs final passage completion and both players must arrive.
    assert not a.friendHit(2, 1, 2, 3)
    module = a.modules[1]
    original = module.exitOpen
    module.exitOpen = lambda: True
    assert a.friendHit(2, 1, 2, 3)
    room.place(1, 0, 1.2, 85)
    room.step(.05)
    assert a.state.phase == 1
    room.place(2, 0, 1.2, 85)
    room.step(.1)
    assert a.state.phase == 2
    module.exitOpen = original
    room.step(5)
    assert room.clients[2].test.A.state.phase == 2
    room.budget()
    print("PASS rescued friend continuity, stage retry, final gate prerequisites and shared arrival")

    # Drop complete transactions, then recover. A lower-ID entrant must inherit boss state.
    room = setup(ids=(2, 3))
    owner = skip_to_boss(room)
    assert owner.test.A.friendHit(1, 2, 3, 1)
    room.step(3)
    room.lobby(3, True)
    room.step(.3)
    room.lobby(3, False)
    room.reorder = room.duplicate = True
    room.step(6)
    assert not room.owner().test.A.paused
    room.add(1)
    room.step(6)
    assert room.owner().id == 1 and room.owner().test.A.state.stage == 4
    # New authority can spectate while retained duo 2/3 owns gameplay.
    assert room.owner().test.A.slot(room.owner().g.LocalPlayer) is None
    room.remove(1)
    room.step(5)
    assert room.owner().id == 2
    room.drop = lambda sender, packet: packet[5] == 1
    room.step(2)
    room.drop = None
    settle(room)
    room.budget()
    print("PASS duplicate/delayed/lost snapshots, stateless low-ID migration and departed authority")


if __name__ == "__main__":
    run()
