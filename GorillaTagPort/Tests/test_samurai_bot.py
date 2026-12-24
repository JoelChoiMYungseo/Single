"""Practice companion using only one real SDK player input."""
import os
from pathlib import Path
from multiplayer_harness import Room,source
from test_samurai_coop import EXPOSE,state,enemies,swing,fighters,validate_text
CODE=source("HandHit.txt","MultiplayerCommon.txt","CompanionCommon.txt","SamuraiBot/SamuraiBotMotion.txt","SamuraiBot/SamuraiBot.txt")
if os.environ.get("SAMURAI_BOT_SOURCE"):CODE=Path(os.environ["SAMURAI_BOT_SOURCE"]).read_text(encoding="utf-8-sig")
def run():
    r=Room(CODE,EXPOSE,ids=(1,));r.step(5)
    assert state(r.owner()).phase==0
    r.place(1,-1.7,1.2,4);r.step(5)
    assert state(r.owner()).phase==1 and state(r.owner()).paused==0
    o=r.owner()
    for wave in (1,2,3):
        for attempt in range(1800):
            if state(o).phase!=1:break
            live=[e for e in enemies(o).values() if e.hp>0]
            human_breaker=o.test.breaker()==1
            target=next((e for e in live if (e.guard>0)==human_breaker),None)
            if target:swing(r,1,target,target.guard>0)
            else:r.place(1,0,3.8,14);r.step(.1)
            validate_text(r)
        assert state(o).phase==(3 if wave==3 else 2),(wave,state(o).phase,state(o).cuts,o.logs[-10:])
        if wave<3:
            r.place(1,0,1.2,11);r.step(20)
            assert state(o).phase==2, "bot must wait for human upgrade before next wave"
            r.place(1,-3.7,1.2,9);r.step(5)
            assert state(o).wave==wave+1
    r.step(2);round=o.test.net.round
    r.place(1,-1.7,1.2,4);r.step(5)
    assert o.test.net.round==round+1 and state(o).wave==1
    print("PASS one real human all waves, both roles, upgrades, clear and replay")
    r.hand(1,0,1,12,tracked=False);r.step(2)
    t=state(o).time;r.step(2);assert state(o).time==t
    r.hand(1,0,1,12,tracked=True);r.step(2)
    assert state(o).paused==0
    print("PASS tracking loss freezes practice")
    r.add(2);r.step(5)
    assert o.test.duo()[1]!=9999000 and o.test.duo()[2]!=9999000
    assert state(o).paused==0
    r.remove(2);r.step(6)
    assert 9999000 in (o.test.duo()[1],o.test.duo()[2]) and state(o).paused==0
    print("PASS real second human replaces bot, leave restores bot checkpoint")
    r=Room(CODE,EXPOSE,ids=(1,));r.step(5);r.place(1,-1.7,1.2,4);r.step(8)
    r.place(1,0,3.8,14);r.step(35)
    assert state(r.owner()).cuts==0 and state(r.owner()).phase!=3
    print("PASS stationary human cannot be completed by bot")
if __name__=="__main__":
    run()
    import test_samurai_coop as regression
    regression.CODE=CODE
    regression.run(skip_single=True)

