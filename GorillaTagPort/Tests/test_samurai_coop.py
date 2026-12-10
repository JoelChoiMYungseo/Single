"""Two-role Samurai regression through real SDK hand/body input in independent VMs."""
import os
from pathlib import Path
from multiplayer_harness import Room, source

ROOT=Path(__file__).resolve().parents[1]
override=os.environ.get("SAMURAI_COOP_SOURCE")
CODE=Path(override).read_text(encoding="utf-8-sig") if override else source("HandHit.txt","MultiplayerCommon.txt","SamuraiCoop/SamuraiCoop.txt")
EXPOSE="return {net=net,state=function() return S end,duo=function() return duo end,fighters=function() return fighters end,enemies=function() return enemies end,breaker=breaker}"
def state(c):return c.test.state()
def enemies(c):return c.test.enemies()
def fighters(c):return c.test.fighters()

def setup(ids=(1,2)):
    r=Room(CODE,EXPOSE,ids);r.step(4)
    for i in ids:
        c=r.clients[i]
        slot=1 if c.test.duo()[1]==i else 2
        r.place(i,-1.7 if slot==1 else 1.7,1.2,4)
    r.step(5)
    assert state(r.owner()).phase==1,[(i,state(c).phase,state(c).paused,c.logs[-4:]) for i,c in r.clients.items()]
    return r

def validate_text(r):
    for c in r.clients.values():
        for key in ("SamuraiHelp","SamuraiStatus_1","SamuraiStatus_2"):
            text=c.g.objects[key].text or ""
            lines=text.split("\n")
            assert len(lines)<=3 and all(len(line)<=36 and line.isascii() for line in lines),(key,lines)

def swing(r,player_id,e,shield):
    x,z=e.position.x,e.position.z
    y=.9 if shield else 1.15
    r.place(player_id,x,1.2,z-1.65)
    r.hand(player_id,x-.70,y,z-.82)
    r.step(.04)
    r.hand(player_id,x+.20,y,z-.82)
    r.step(.02)
    r.place(player_id,x,3.8,z-1.65)
    r.step(.32)

def clear_wave(r):
    for _ in range(1300):
        owner=r.owner()
        if state(owner).phase!=1:return
        live=[e for e in enemies(owner).values() if e.hp>0]
        if not live:
            for i in r.clients:r.place(i,0,3.8,14)
            r.step(.1)
            continue
        e=live[0]
        b=owner.test.breaker()
        slot=b if e.guard>0 else 3-b
        player_id=owner.test.duo()[slot]
        swing(r,player_id,e,e.guard>0)
        validate_text(r)
    raise AssertionError("input-driven wave did not finish")

def choose(r):
    owner=r.owner()
    for i in r.clients:r.place(i,0,1.2,11)
    r.step(1)
    for slot in (1,2):
        i=owner.test.duo()[slot]
        r.place(i,-3.7 if slot==1 else 3.7,1.2,9)
    r.step(4)
    assert state(owner).phase==1

def run():
    single=Room(CODE,EXPOSE,ids=(1,));single.step(5)
    single.place(1,-1.7,1.2,4);single.step(5)
    assert state(single.owner()).phase==0 and state(single.owner()).paused==1
    assert "PARTNER" in single.clients[1].g.objects.SamuraiStatus_1.text
    print("PASS one player waits; no cooperative completion")

    r=setup();o=r.owner()
    e=next(e for e in enemies(o).values() if e.hp>0)
    b=o.test.breaker()
    wrong=o.test.duo()[3-b]
    before=e.guard
    swing(r,wrong,e,True)
    assert e.guard==before
    while e.guard>0:swing(r,o.test.duo()[b],e,True)
    assert e.exposed>0
    assert not o.g.objects.SamuraiSpirit_1.visible
    assert o.g.objects.SamuraiCoopCore_1.visible
    hp=e.hp
    swing(r,o.test.duo()[b],e,False)
    assert e.hp==hp
    swing(r,wrong,e,False)
    assert state(o).cuts==1
    assert any("ROLE_REJECT" in log for log in o.logs)
    print("PASS shield breaker and partner core cutter are both physically required")

    for wave in (1,2,3):
        clear_wave(r)
        assert state(o).phase==(3 if wave==3 else 2)
        if wave<3:
            previous=o.test.breaker()
            choose(r)
            assert state(o).wave==wave+1 and o.test.breaker()!=previous
    r.step(6)
    assert all(state(c).phase==3 for c in r.clients.values())
    validate_text(r)
    for i in r.clients:
        slot=1 if o.test.duo()[1]==i else 2
        r.place(i,-1.7 if slot==1 else 1.7,1.2,4)
    previous_round=o.test.net.round
    r.step(5)
    assert o.test.net.round==previous_round+1 and state(o).wave==1
    assert state(o).cuts==0 and fighters(o)[1].power==1
    r.budget()
    print("PASS three cooperative waves, independent upgrades, role swaps, shared clear and replay")

    r=setup();o=r.owner()
    r.lobby(2,True);r.step(2)
    t=state(o).time
    assert state(o).paused==1
    r.step(2);assert state(o).time==t
    r.lobby(2,False);r.step(6)
    assert state(o).paused==0
    assert all(state(c).checkpoint==state(o).checkpoint for c in r.clients.values())
    r.hand(2,0,1,12,tracked=False);r.step(2)
    assert state(o).paused==2
    r.hand(2,0,1,12,tracked=True);r.step(3)
    assert state(o).paused==0
    print("PASS partner exit/return restores wave checkpoint; tracking loss pauses both")
    old_checkpoint=state(o).checkpoint
    r.remove(2);r.step(.3);r.add(3);r.step(6)
    assert o.test.duo()[2]==3 and state(o).checkpoint>old_checkpoint
    assert state(o).paused==0
    print("PASS replacement partner fills vacant slot and recovers shared checkpoint")

    # Fail with genuine enemy proximity. No state injection.
    b=o.test.breaker();bid=o.test.duo()[b]
    for _ in range(1500):
        live=[e for e in enemies(o).values() if e.hp>0]
        if live:r.place(bid,live[0].position.x,1.2,live[0].position.z)
        r.step(.02)
        if state(o).phase==4:break
    assert state(o).phase==4
    print("PASS authoritative enemy attacks and teammate-down shared failure")

    r=setup(ids=(2,3));r.duplicate=r.reorder=True;o=r.owner()
    checkpoint=state(o).checkpoint
    r.add(1);r.step(7)
    assert r.owner().id==1 and state(r.owner()).phase==1
    assert state(r.owner()).wave==1
    r.remove(1);r.step(6)
    assert r.owner().id==2 and state(r.owner()).phase==1
    r.drop=lambda sender,p:p[5]==1
    r.step(2);r.drop=None;r.step(6)
    assert all(state(c).checkpoint==state(r.owner()).checkpoint for c in r.clients.values())
    r.budget()
    print("PASS real transport duplicate/delay/loss, low-ID state recovery and authority handoff")

if __name__=="__main__":run()
