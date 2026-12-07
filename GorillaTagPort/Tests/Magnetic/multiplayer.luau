local now, clients, queue, logs, sent = 0, {}, {}, {}, {}
local vector={}
vector.__index=vector
local function vec(x,y,z) return setmetatable({x=x,y=y,z=z},vector) end
function vector.__add(a,b) return vec(a.x+b.x,a.y+b.y,a.z+b.z) end
function vector.__sub(a,b) return vec(a.x-b.x,a.y-b.y,a.z-b.z) end
function vector.__mul(a,b) return vec(a.x*b,a.y*b,a.z*b) end
function vector.__div(a,b) return a*(1/b) end
function vector:dot(b) return self.x*b.x+self.y*b.y+self.z*b.z end
function vector:length() return math.sqrt(self:dot(self)) end
function vector:getSafeNormal() return self:length()>0 and self/self:length() or vec(0,0,0) end
local Vec3={new=vec,rotate=function(_,q) return q.direction end}
local function gate(index) return vec(index%2==0 and -2.5 or 2.5,1.2,18+index*13) end
local function clone(value,env)
    if type(value)~="table" then return value end
    if value.playerID then return env.byID[value.playerID] end
    if getmetatable(value)==vector then return vec(value.x,value.y,value.z) end
    local copy={}
    for k,v in pairs(value) do copy[k]=clone(v,env) end
    return copy
end
local function addClient(id,ids)
    local env={Vec3=Vec3,Players={},byID={},InRoom=true}
    setmetatable(env,{__index=getfenv()})
    env.os={clock=function() return now end}
    env.print=function(line) table.insert(logs,tostring(line)) end
    env.objects={PortOrigin={position=vec(0,0,0)},MagneticStatus={setText=function() end}}
    for i=0,2 do env.objects["MetalGate_"..i]={position=gate(i)} end
    env.GameObject={findGameObject=function(name) return env.objects[name] end}
    for _,pid in ipairs(ids) do
        local p={playerID=pid,playerName="P"..pid,bodyPosition=vec(0,1.2,4),velocity=vec(0,0,0),
            leftHandPosition=vec(-.3,1.2,4),rightHandPosition=vec(.3,1.2,4),
            leftHandRotation={direction=vec(0,0,1)},rightHandRotation={direction=vec(0,0,1)},isInVStump=false}
        env.byID[pid]=p; table.insert(env.Players,p)
    end
    env.LocalPlayer=env.byID[id]
    env.startVibration=function() env.vibrations=(env.vibrations or 0)+1 end
    env.setPlayerPosition=function(p) env.LocalPlayer.bodyPosition=p; env.teleports=(env.teleports or 0)+1 end
    env.setPlayerVelocity=function(v) env.LocalPlayer.velocity=v; env.impulses=(env.impulses or 0)+1 end
    env.rayCast=function(point,direction)
        local best
        for i=0,2 do
            local c=gate(i)
            local near,far=0,16
            for _,axis in ipairs({"x","y","z"}) do
                local half=axis=="x" and .5 or axis=="y" and 1.2 or 2.5
                local delta=direction[axis]
                if math.abs(delta)<.0001 then
                    if math.abs(point[axis]-c[axis])>half then far=-1 end
                else
                    local a,b=(c[axis]-half-point[axis])/delta,(c[axis]+half-point[axis])/delta
                    near=math.max(near,math.min(a,b)); far=math.min(far,math.max(a,b))
                end
            end
            if near<=far and (not best or near<best.distance) then
                best={point=point+direction*near,distance=near,object=env.objects["MetalGate_"..i]}
            end
        end
        return best
    end
    env.emitEvent=function(tag,data)
        assert(#data<=10,"wire width")
        for _,value in ipairs(data) do assert(type(value)~="string" and type(value)~="boolean","wire type") end
        sent[id]=sent[id] or {}; table.insert(sent[id],now)
        local count=0
        for _,time in ipairs(sent[id]) do if now-time<1 then count+=1 end end
        assert(count<=20,"event budget exceeded")
        for other,target in pairs(clients) do
            if other~=id then
                local packet=clone(data,target)
                table.insert(queue,{at=now+.1+(data[5]%3)*.02,target=target,tag=tag,data=packet})
                -- Duplicate delivery exercises input and snapshot idempotence.
                table.insert(queue,{at=now+.16,target=target,tag=tag,data=clone(data,target)})
            end
        end
    end
    local chunk=assert(loadstring(SOURCE))
    setfenv(chunk,env)
    env.test=chunk()
    clients[id]=env
    return env
end
local function synchronizePoses()
    for id,client in pairs(clients) do
        for other,target in pairs(clients) do
            if id~=other and target.byID[id] then
                local p=target.byID[id]
                for _,field in ipairs({"bodyPosition","leftHandPosition","rightHandPosition","leftHandRotation","rightHandRotation","velocity"}) do
                    p[field]=client.LocalPlayer[field]
                end
            end
        end
    end
end
local function step(seconds,networkOnly)
    for _=1,math.ceil(seconds/.05) do
        now+=.05
        synchronizePoses()
        for _,client in pairs(clients) do
            if networkOnly then client.test.net:tick(.05) else client.tick() end
        end
        for index=#queue,1,-1 do
            local item=queue[index]
            if item.at<=now then item.target.onEvent(item.tag,item.data); table.remove(queue,index) end
        end
    end
end
local function converge()
    for _,client in pairs(clients) do if client.test.net:isAuthority() then client.test.publish() end end
    step(3,true)
    local expected
    for _,client in pairs(clients) do
        local s=client.test.state()
        local parts={s.phase,s.round,s.winner,string.format("%.5f",s.clock)}
        for _,r in ipairs(s.racers) do
            table.insert(parts,string.format("%d/%d/%d/%d/%.5f/%d/%.5f",r.id,r.level,r.gate,r.status,r.elapsed,r.serial,r.cooldown or 0))
        end
        local signature=table.concat(parts,",")
        assert(not expected or expected==signature,"replicas diverged "..tostring(expected).." vs "..signature)
        expected=signature
    end
end
local ids={1,2,3,4}
for _,id in ipairs(ids) do addClient(id,ids) end
step(12)
assert(#clients[1].test.state().racers==4,"four entrants")
assert(clients[1].test.state().phase==2,"race started")
converge()
local function setPose(id,gateIndex,hand,pushing)
    local p=clients[id].LocalPlayer
    local center=gate(gateIndex-1)
    p.bodyPosition=vec(0,1.2,center.z)
    p.leftHandPosition=vec(-.3,1.2,center.z)
    p.rightHandPosition=vec(.3,1.2,center.z)
    p.leftHandRotation={direction=vec(center.x<0 and -1 or 1,0,0)}
    p.rightHandRotation=p.leftHandRotation
    step(.15)
    local key=hand==1 and "leftHandPosition" or "rightHandPosition"
    p[key]=p[key]+p.leftHandRotation.direction*(pushing and .15 or -.15)
    step(.05)
end
setPose(2,2,1); step(1.2)
assert(clients[1].test.rules.find(clients[1].test.state(),2).gate==0,"out of order rejected")
setPose(2,1,2); step(1.2)
assert(clients[1].test.rules.find(clients[1].test.state(),2).gate==1,"remote gate validated")
assert((clients[2].impulses or 0)>0,"local SDK acceleration")
converge()
local accepted=clients[1].test.rules.find(clients[1].test.state(),2).serial
clients[1].test.intent(clients[1].byID[2],2,vec(1,1,2),accepted,-1)
assert(clients[1].test.rules.find(clients[1].test.state(),2).gate==1,"duplicate does not advance")
clients[1].test.intent(clients[1].byID[2],2,42,0,0)
local function exit(id)
    clients[id].LocalPlayer.bodyPosition=vec(0,1.2,55)
    step(1.5)
end
exit(2)
assert(clients[2].test.rules.find(clients[2].test.state(),2).level==2,"authority advances level")
setPose(2,1,1,true); step(1)
assert(clients[2].LocalPlayer.velocity:dot(clients[2].LocalPlayer.leftHandRotation.direction)<0,"push accelerates away")
setPose(2,2,2); step(1)
exit(2)
assert(clients[2].test.rules.find(clients[2].test.state(),2).level==3,"second level")
for gateIndex=1,3 do setPose(2,gateIndex,gateIndex%2+1); step(1) end
exit(2)
assert(clients[1].test.state().winner==2,"first finisher winner")
converge()
-- Tracking loss/resume and a frame stall must not synthesize a hand gesture.
local impulses=clients[3].impulses or 0
clients[3].LocalPlayer.leftHandPosition=nil; clients[3].LocalPlayer.rightHandPosition=nil
step(.3)
clients[3].LocalPlayer.leftHandPosition=vec(-.3,1.2,18)
clients[3].LocalPlayer.rightHandPosition=vec(.3,1.2,18)
now+=1; step(.05)
assert((clients[3].impulses or 0)==impulses,"tracking resume impulse")
-- Existing client remains authority while a late spectator receives the whole state.
for _,client in pairs(clients) do
    local p=clone(client.byID[4],client)
    p={playerID=5,playerName="Late",bodyPosition=vec(0,1.2,4),velocity=vec(0,0,0),isInVStump=false}
    client.byID[5]=p; table.insert(client.Players,p)
end
addClient(5,{1,2,3,4,5})
step(4)
assert(#clients[5].test.state().racers==4,"late arrival spectates")
converge()
local function remove(id)
    clients[id]=nil
    for _,client in pairs(clients) do
        for i=#client.Players,1,-1 do if client.Players[i].playerID==id then table.remove(client.Players,i) end end
        client.byID[id].isInVStump=true
    end
    queue={}
end
remove(1)
step(3)
assert(clients[2].test.net:isAuthority(),"authority migration")
converge()
assert(clients[2].test.state().winner==2,"winner recovered across migration")
remove(3); remove(4)
step(3)
assert(clients[2].test.state().phase==3,"disconnects terminate race")
step(6)
clients[2].LocalPlayer.bodyPosition=vec(0,1.2,4)
step(2)
assert(clients[2].test.state().phase==0 or clients[2].test.state().phase==1,"restart accepted")
converge()
print("PASS Magnetic: four independent clients, SDK pull/push, ordered gates, 3 levels, winner, duplicates, delayed/reordered packets, tracking loss/stall, late spectator, authority handoff, DNF, restart, <=20 events/s")

clients={}; queue={}; sent={}
addClient(10,{10,20}); addClient(20,{10,20})
step(12)
assert(#clients[10].test.state().racers==2 and clients[10].test.state().phase==2,"two-client start")
setPose(20,1,2); step(1.5)
assert(clients[10].test.rules.find(clients[10].test.state(),20).gate==1,"two-client gate progress")
converge()
-- Drop a complete transaction and allow periodic snapshots to recover.
clients[10].test.publish()
step(.15,true); queue={}
step(4,true)
converge()
local stateBefore=clients[20].test.state().round
clients[20].LocalPlayer.isInVStump=true
step(.3)
assert(#clients[20].test.state().racers==0,"local lobby clears previous race")
clients[20].LocalPlayer.isInVStump=false
step(4)
converge()
assert(clients[20].test.state().round==stateBefore,"lobby rejoin recovers generation")
print("PASS Magnetic: two-client race, dropped transaction recovery, lobby exit/rejoin")

-- A newly arrived lower actor ID must recover existing state before taking authority.
local oldRound=clients[10].test.state().round
local rules=clients[10].test.rules
local timed=rules.new()
rules.enter(timed,10); rules.enter(timed,20); rules.start(timed); rules.step(timed,3)
rules.step(timed,180.05)
assert(timed.phase==3 and timed.racers[1].elapsed==180 and timed.racers[1].status==2,"timeout fits snapshot bounds")
for _,client in pairs(clients) do
    local p={playerID=5,playerName="Lower",bodyPosition=vec(0,1.2,4),velocity=vec(0,0,0),isInVStump=false}
    client.byID[5]=p; table.insert(client.Players,p)
end
addClient(5,{5,10,20})
step(5)
assert(clients[5].test.state().round==oldRound,"lower-ID late authority lost committed race")
assert(clients[5].test.rules.find(clients[5].test.state(),20).gate==1,"lower-ID recovery preserved gate progress")
converge()
print("PASS Magnetic: lower-ID late authority recovery")

-- The first accepted entrant is meaningful state before the first race starts.
clients={}; queue={}; sent={}
addClient(10,{10,20}); addClient(20,{10,20})
clients[20].LocalPlayer.bodyPosition=vec(0,1.2,10)
step(10)
assert(clients[10].test.state().phase==0 and #clients[10].test.state().racers==1,"single entrant waits")
assert(clients[10].test.net.round>0,"first approval has a recoverable generation")
converge()
for _,client in pairs(clients) do
    local p={playerID=5,playerName="Lower",bodyPosition=vec(0,1.2,10),velocity=vec(0,0,0),isInVStump=false}
    client.byID[5]=p; table.insert(client.Players,p)
end
addClient(5,{5,10,20})
clients[5].LocalPlayer.bodyPosition=vec(0,1.2,10)
step(5)
assert(clients[5].test.net:isAuthority(),"waiting-room authority moved")
assert(clients[5].test.state().phase==0 and clients[5].test.rules.find(clients[5].test.state(),10),"initial entrant survived lower-ID arrival")
converge()
remove(10)
step(3)
assert(#clients[5].test.state().racers==0,"departed waiting entrant removed")
converge()
print("PASS Magnetic: first entrant generation, pre-race lower-ID recovery and waiting entrant departure")
