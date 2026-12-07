"""Cooperative Samurai using independent VMs and the real shared transport."""
from multiplayer_harness import Room, source

CODE = source("HandHit.txt", "MultiplayerCommon.txt", "SamuraiRun.txt")
EXPOSE = """return {
 net=net, state=function() return S end, enemies=function() return enemies end,
 members=function() return participants end, rows=rows, apply=snapshot
}"""


def state(client):
    return client.test.state()


def fighters(client):
    return client.test.members()


def enemy(client, index):
    return client.test.enemies()[index]


def setup(ids=(1, 2)):
    room = Room(CODE, EXPOSE, ids)
    room.step(3)
    for player_id in ids:
        room.place(player_id, 0, 1.2, 3.5)
        room.step(.6)
    room.step(4)
    assert state(room.owner()).phase == 1
    assert len(fighters(room.owner())) == len(ids)
    return room


def summary(client):
    s = state(client)
    members = tuple((i, p.player.playerID, p.hp, p.power, round(p.reach, 3), p.choice)
                    for i, p in sorted(fighters(client).items()))
    enemies = tuple((i, e.hp, e.serial) for i, e in sorted(client.test.enemies().items()))
    return s.phase, s.wave, s.xp, s.kills, s.cuts, members, enemies


def settle(room):
    owner = room.owner()
    state(owner).phase = 3
    room.step(7)
    expected = summary(owner)
    assert all(summary(c) == expected for c in room.clients.values()), [
        summary(c) for c in room.clients.values()]


def swing(room, player_id, index=1):
    owner = room.owner()
    e = enemy(owner, index)
    e.pos = owner.g.Vec3.new(0, 0, 17)
    e.hp = 3 if index > 7 else 1
    e.windup, e.cooldown = 0, .4
    room.place(player_id, 0, 1.2, 15)
    room.hand(player_id, -.8, .92 if index > 7 else .77, 16.2)
    room.step(.04)
    room.hand(player_id, .2, .92 if index > 7 else .77, 16.2)
    room.step(.02)


def run():
    room = setup()
    owner = room.owner()
    assert owner.id == 1
    swing(room, 2)
    assert state(owner).kills == 1 and state(owner).xp == 1
    room.step(1)
    assert room.clients[2].g.objects.Blade_2.visible
    assert room.clients[2].g.rumbles > 0
    print("PASS remote participant sword, shared authoritative kill/XP and peer blade")

    # An enemy cannot be killed twice by simultaneous swings or a duplicate event.
    e = enemy(owner, 1)
    e.pos, e.hp, e.cooldown = owner.g.Vec3.new(0, 0, 17), 0, .4
    for player_id in room.clients:
        room.place(player_id, 0, 1.2, 15)
        room.hand(player_id, -.8, .77, 16.2)
    room.step(.04)
    before = state(owner).kills
    e.hp = 1
    for player_id in room.clients:
        room.hand(player_id, .2, .77, 16.2)
    room.duplicate = True
    room.step(.02)
    assert state(owner).kills == before + 1
    room.hand(2, 0, .77, 16.2, tracked=False)
    room.step(.1)
    before = state(owner).kills
    room.hand(2, 0, .77, 16.2, tracked=True)
    room.step(.02)
    assert state(owner).kills == before
    print("PASS simultaneous cut exactly once; tracking loss/resume has no phantom cut")

    # Each surviving fighter chooses independently through authoritative body zones.
    s = state(owner)
    s.time, s.cuts = 60, 3
    room.step(.04)
    assert s.phase == 2
    for player_id in room.clients:
        room.place(player_id, 0, 1.2, 12)
    room.step(3)
    room.place(1, -3.7, 1.2, 9)
    room.place(2, 3.7, 1.2, 9)
    room.step(4)
    assert state(owner).wave == 2 and state(owner).phase == 1
    assert fighters(owner)[1].power == 2
    assert abs(fighters(owner)[2].reach - 1.28) < .001
    assert owner.g.objects.Blade_2.scale.z > 1
    print("PASS shared wave transition and independent power/reach upgrades")

    # Damage is per-player. A downed participant cannot create damage.
    e = enemy(owner, 1)
    room.place(1, 0, 1.2, 17)
    room.place(2, 8, 1.2, 17)
    e.pos, e.hp, e.windup, e.target = owner.g.Vec3.new(0, 0, 17), 1, .02, 1
    fighters(owner)[1].invul = 0
    before = fighters(owner)[2].hp
    room.step(.04)
    assert fighters(owner)[1].hp < 6 and fighters(owner)[2].hp == before
    # Finish the remaining two shared waves and then exercise all-down defeat.
    state(owner).time, state(owner).cuts = 60, 5
    room.step(.04)
    assert state(owner).phase == 2
    for player_id in room.clients: room.place(player_id, 0, 1.2, 12)
    room.step(3)
    for player_id in room.clients: room.place(player_id, -3.7, 1.2, 9)
    room.step(4)
    assert state(owner).wave == 3 and state(owner).phase == 1
    state(owner).time, state(owner).cuts = 60, 7
    room.step(.04)
    assert state(owner).phase == 3
    room.step(5)
    assert all(state(c).phase == 3 for c in room.clients.values())
    for player_id in room.clients: room.place(player_id, 0, 1.2, 3.5)
    room.step(1)
    for p in fighters(owner).values(): p.hp = 0
    room.step(.04)
    assert state(owner).phase == 4
    settle(room)
    room.budget()

    # Four players, upper bound, late spectator and complete snapshot restoration.
    room = setup((1, 2, 3, 4))
    owner = room.owner()
    late = room.add(5)
    room.step(4)
    room.place(5, 0, 1.2, 3.5)
    room.step(3)
    assert len(fighters(owner)) == 4 and len(fighters(late)) == 4
    assert all(p.player.playerID != 5 for p in fighters(owner).values())
    for player_id in room.clients:
        room.place(player_id, 0, 3.8, 17)
    room.step(12)
    assert sum(e.hp > 0 for e in owner.test.enemies().values()) <= 5
    settle(room)
    print("PASS four fighters, fifth spectator, fixed enemy pool and full late snapshot")

    # Existing authoritative state survives low-ID arrival and host exit.
    room = setup((2, 3))
    owner = room.owner()
    state(owner).phase, state(owner).wave, state(owner).xp = 3, 2, 9
    room.step(5)
    room.add(1)
    room.reorder = room.duplicate = True
    room.step(6)
    assert room.owner().id == 1 and state(room.owner()).wave == 2
    settle(room)
    delayed = room.sent[-1]
    room.remove(1)
    room.step(5)
    assert room.owner().id == 2 and state(room.owner()).wave == 2
    room.queue.append((room.time, 2, delayed[2], delayed[3]))
    room.step(.2)
    assert state(room.owner()).wave == 2
    room.lobby(3, True)
    room.step(.3)
    room.lobby(3, False)
    room.step(5)
    settle(room)
    print("PASS low-ID recovery, host exit, delayed previous owner and lobby return")

    # Retry starts one shared generation with reset stats and rejects old packets.
    owner = room.owner()
    old_round = owner.test.net.round
    room.place(2, 0, 1.2, 3.5)
    room.step(.2)
    assert owner.test.net.round == old_round + 1
    assert state(owner).phase == 1 and state(owner).wave == 1 and state(owner).xp == 0
    assert all(p.hp == 6 and p.power == 1 for p in fighters(owner).values())
    for player_id in room.clients:
        room.place(player_id, 0, 3.8, 17)
    room.step(2)
    # Lost rows and signals eventually recover through the latest complete snapshot.
    room.drop = lambda sender, packet: packet[5] in (1, 5)
    state(owner).phase, state(owner).wave = 3, 3
    room.step(2)
    room.drop = None
    room.step(7)
    assert all(state(c).phase == 3 and state(c).wave == 3 for c in room.clients.values())
    room.budget()
    print("PASS restart generations, dropped snapshots/signals recover and <=14 events/s")


if __name__ == "__main__":
    run()

