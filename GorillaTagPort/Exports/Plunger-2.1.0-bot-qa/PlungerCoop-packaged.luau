-- Concatenate after HandHit.txt and before the map adapter. No runtime require.
local PortNet = {}
local Net = {}
Net.__index = Net

local function finite(value)
    return type(value)=="number" and value==value and math.abs(value)<1e9
end

local function integer(value, minimum, maximum)
    return finite(value) and value%1==0 and value>=minimum and value<=maximum
end

function PortNet.new(options)
    return setmetatable({
        options=options, tag=options.tag, round=0, term=0, ready=false,
        roster={}, owner=nil, age=0, sinceSend=1, sinceRequest=10,
        sinceReplay=10, settle=0, sequence=0, inputSequence=0,
        receivedSequence=0, receivedInputs={}, notices={}, inputAge=1,
        signals={}, signalSequence=0, receivedSignal=0, signalAge=1,
        knownTerms={}, knownFrames={}, maxTerm=0, lastOwnerID=nil,
    }, Net)
end

function Net:log(event, detail)
    if self.options.log then self.options.log(event,detail or "") end
end

function Net:reject(reason)
    if not self.notices[reason] or self.age-self.notices[reason]>3 then
        self.notices[reason]=self.age
        self:log("NET_REJECT",reason)
    end
end

function Net:players() return self.roster end

function Net:isAuthority()
    return self.owner~=nil and LocalPlayer~=nil and
        self.owner.playerID==LocalPlayer.playerID and self.settle>=1 and self.ready
end

function Net:member(player)
    for _, current in ipairs(self.roster) do
        if player==current then return true end
    end
    return false
end

function Net:value(value)
    if finite(value) or self:member(value) then return true end
    if type(value)~="userdata" and type(value)~="table" then return false end
    local ok, x,y,z,w = pcall(function() return value.x,value.y,value.z,value.w end)
    return ok and finite(x) and finite(y) and finite(z) and (w==nil or finite(w))
end

function Net:invalidate()
    self.owner, self.ready, self.pending, self.outgoing, self.waiting = nil,false,nil,nil,nil
    self.roster, self.receivedInputs = {},{}
    self.donation=nil
    self.receivedSequence, self.settle = 0,0
    self.signals,self.receivedSignal,self.signalSequence={},0,0
end

function Net:publish(rows)
    if not self:isAuthority() or type(rows)~="table" or #rows>48 then return false end
    local copy, keys = {},{}
    for i,row in ipairs(rows) do
        if type(row)~="table" or #row~=4 or not integer(row[1],1,512) or keys[row[1]] or
            not self:value(row[2]) or not self:value(row[3]) or not self:value(row[4]) then
            self:reject("publish_shape")
            return false
        end
        copy[i]={row[1],row[2],row[3],row[4]}
        keys[row[1]]=true
    end
    self.waiting=copy
    self.latest=copy
    self.hasSnapshot=true
    return true
end

function Net:newRound()
    if not self:isAuthority() then return self.round end
    self.round=self.round+1
    self.outgoing,self.waiting,self.latest=nil,nil,nil
    self.pending=nil
    self.signals={}
    self:log("NET_ROUND",tostring(self.round))
    return self.round
end

function Net:input(code,a,b,c)
    if not self.ready or not integer(code,1,255) or
        not self:value(a) or not self:value(b) or not self:value(c) then return false end
    if self:isAuthority() then
        if self.options.onInput then self.options.onInput(LocalPlayer,code,a,b,c) end
        return true
    end
    self.intent={code,a,b,c}
    return true
end

function Net:signal(code,a,b,c)
    if not self:isAuthority() or not integer(code,1,255) or #self.signals>=16 or
        not self:value(a) or not self:value(b) or not self:value(c) then return false end
    self.signalSequence=self.signalSequence+1
    table.insert(self.signals,{code,a,b,c,self.signalSequence,self.round})
    if self.options.onSignal then self.options.onSignal(code,a,b,c,self.round) end
    return true
end

function Net:requestSync()
    self.syncWanted=true
end

function Net:packet(kind,key,a,b,c,sequence)
    return {1,LocalPlayer,self.term,self.round,sequence,kind,key,a,b,c}
end

function Net:emit(packet)
    emitEvent(self.tag,packet)
    self.sinceSend=0
end

function Net:tick(dt)
    dt=finite(dt) and math.max(0,math.min(dt,.1)) or 0
    self.age,self.sinceSend,self.inputAge = self.age+dt,self.sinceSend+dt,self.inputAge+dt
    self.signalAge=self.signalAge+dt
    self.sinceRequest,self.sinceReplay=self.sinceRequest+dt,self.sinceReplay+dt
    if not LocalPlayer or LocalPlayer.isInVStump or not LocalPlayer.bodyPosition then
        if self.owner then self:log("NET_LEAVE","local") end
        self:invalidate()
        return
    end
    local roster,seen={},{}
    for _, player in ipairs(Players or {}) do
        if player and player.bodyPosition and not player.isInVStump and
            integer(player.playerID,1,1e7) and not seen[player.playerID] then
            table.insert(roster,player)
            seen[player.playerID]=true
        end
    end
    if not seen[LocalPlayer.playerID] then table.insert(roster,LocalPlayer) end
    table.sort(roster,function(a,b) return a.playerID<b.playerID end)
    local rosterChanged=#roster~=#self.roster
    for i,player in ipairs(roster) do
        if not self.roster[i] or self.roster[i].playerID~=player.playerID then rosterChanged=true end
    end
    self.roster=roster
    local elected=roster[1]
    if not self.owner or elected.playerID~=self.owner.playerID then
        local previous=self.owner and self.owner.playerID or 0
        local recoveryRows=self.latest or self.committedRows
        if self.owner and recoveryRows and elected.playerID~=LocalPlayer.playerID then
            self.donation={rows=recoveryRows,index=0,sequence=self.sequence+1,term=self.term,round=self.round}
        end
        local known=self.knownTerms[elected.playerID] or 0
        local changedOwner=self.lastOwnerID and self.lastOwnerID~=elected.playerID
        self.owner=elected
        if elected.playerID==LocalPlayer.playerID then
            self.term=math.max(self.maxTerm,known)+1
            self.knownTerms[elected.playerID]=self.term
            self.maxTerm=self.term
        else
            -- Rejoining the same authority must reuse its term, while an actual
            -- authority transfer requires a strictly newer epoch.
            self.term=changedOwner and math.max(self.maxTerm+1,known+1) or known
        end
        self.lastOwnerID=elected.playerID
        self.pending,self.outgoing,self.waiting,self.latest=nil,nil,nil,nil
        local committed=self.knownFrames[elected.playerID]
        self.receivedSequence=committed and committed.term==self.term and committed.seq or 0
        self.receivedInputs,self.sequence={},0
        self.intent=nil
        self.signals,self.receivedSignal,self.signalSequence={},0,0
        self.ready=false
        self.settle=0
        self.sinceRequest=10
        self:log("NET_AUTHORITY",previous.." -> "..elected.playerID.." term="..self.term)
        self.authorityNotice=previous
        self.recovering=false
        self.discovery={}
        self.needsDiscovery=elected.playerID==LocalPlayer.playerID and #roster>1 and
            (previous==0 or not self.hasSnapshot)
        self.recoveryDonor=nil
        self.recoveryFrame=nil
        self.recoveryDone=nil
    end
    self.settle=self.settle+dt
    local discovered=true
    if self.needsDiscovery then
        for _,peer in ipairs(roster) do
            if peer.playerID~=LocalPlayer.playerID and not self.discovery[peer.playerID] then discovered=false end
        end
    end
    if self.settle>=1 and self.authorityNotice~=nil and not self.recovering and discovered then
        if elected.playerID==LocalPlayer.playerID then
            self.ready=true
        end
        self.recovering=false
        self.needsDiscovery=false
        if self.options.onAuthority then
            self.options.onAuthority(elected.playerID==LocalPlayer.playerID,self.authorityNotice)
        end
        self.authorityNotice=nil
    end
    if rosterChanged then
        self:log("NET_ROSTER","count="..#roster)
        if self.options.onRoster then self.options.onRoster(roster) end
        self:requestSync()
    end
    if self.sinceSend<.075 or (self.settle<1 and not self.donation) then return end
    if self.donation then
        local frame=self.donation
        local packet
        if frame.index==0 then
            packet=self:packet(6,#frame.rows,0,0,0,frame.sequence)
        elseif frame.index<=#frame.rows then
            local row=frame.rows[frame.index]
            packet=self:packet(7,row[1],row[2],row[3],row[4],frame.sequence)
        else packet=self:packet(8,#frame.rows,0,0,0,frame.sequence) end
        packet[3],packet[4]=frame.term,frame.round
        self:emit(packet)
        frame.index=frame.index+1
        if frame.index>#frame.rows+1 then frame.index=0 end
        return
    end
    if self:isAuthority() then
        if #self.signals>0 and self.signalAge>=.125 then
            local signal=table.remove(self.signals,1)
            local packet=self:packet(5,signal[1],signal[2],signal[3],signal[4],signal[5])
            packet[4]=signal[6]
            self:emit(packet)
            self.signalAge=0
            return
        end
        if not self.outgoing then
            local rows=self.waiting
            if not rows and self.sinceReplay>=1 then rows=self.latest end
            if rows then
                self.sequence=self.sequence+1
                self.outgoing={rows=rows,index=0,sequence=self.sequence,round=self.round}
                self.waiting=nil
                self.sinceReplay=0
            end
        end
        local frame=self.outgoing
        if frame then
            local index=frame.index
            local packet
            if index==0 then
                packet=self:packet(0,#frame.rows,0,0,0,frame.sequence)
            elseif index<=#frame.rows then
                local row=frame.rows[index]
                packet=self:packet(1,row[1],row[2],row[3],row[4],frame.sequence)
            else
                packet=self:packet(2,#frame.rows,0,0,0,frame.sequence)
            end
            packet[4]=frame.round
            self:emit(packet)
            frame.index=index+1
            if frame.index>#frame.rows+1 then self.outgoing=nil end
        end
    elseif self.intent and self.inputAge>=.25 and self.ready then
        self.inputSequence=self.inputSequence+1
        local intent=self.intent
        self:emit(self:packet(3,intent[1],intent[2],intent[3],intent[4],self.inputSequence))
        self.intent=nil
        self.inputAge=0
    elseif self.sinceRequest>= ((self.syncWanted or not self.ready) and 1 or 4) then
        self:emit(self:packet(4,0,self.hasSnapshot and 1 or 0,0,0,0))
        self.sinceRequest=0
        self.syncWanted=false
    end
end

function Net:onEvent(tag,data)
    if tag~=self.tag then return false end
    if type(data)~="table" or #data~=10 or data[1]~=1 or not self:member(data[2]) or
        not integer(data[3],0,1e7) or not integer(data[4],0,1e7) or
        not integer(data[5],0,1e8) or not integer(data[6],0,8) or
        not integer(data[7],0,512) or not self:value(data[8]) or
        not self:value(data[9]) or not self:value(data[10]) then
        self:reject("payload")
        return true
    end
    local player,term,round,seq,kind,key = data[2],data[3],data[4],data[5],data[6],data[7]
    if kind>=6 then
        local completed=self.recoveryDone
        if completed and completed.player==player.playerID and completed.term==term and seq<=completed.seq then return true end
        if (not self.needsDiscovery and not self.recovering) or not self.owner or
            self.owner.playerID~=LocalPlayer.playerID or
            player.playerID==self.owner.playerID or round<self.round or
            (not self.recovering and self.authorityNotice==nil) then return true end
        if self.recoveryDone then return true end
        if self.recoveryDonor and self.recoveryDonor~=player.playerID then return true end
        self.recoveryDonor=player.playerID
        self.discovery[player.playerID]=true
        self.recovering=true
        local frame=self.recoveryFrame
        if not frame or frame.player~=player.playerID or seq>frame.sequence then
            frame={player=player.playerID,sequence=seq,round=round,rows={},count=0}
            self.recoveryFrame=frame
        end
        if seq~=frame.sequence or round~=frame.round then return true end
        if kind==6 or kind==8 then
            if key>48 or (frame.expected and key~=frame.expected) then return true end
            frame.expected=key
            if kind==6 then frame.begun=true else frame.committed=true end
        elseif key>0 then
            if not frame.rows[key] then frame.count=frame.count+1 end
            frame.rows[key]={data[8],data[9],data[10]}
        end
        if frame.begun and frame.committed and frame.count==frame.expected then
            local accepted=not self.options.onSnapshot or self.options.onSnapshot(frame.rows,round)~=false
            if accepted then
                self.round=round
                self.term=math.max(self.term,term+1)
                self.maxTerm=math.max(self.maxTerm,self.term)
                self.knownTerms[LocalPlayer.playerID]=self.term
                self.hasSnapshot=true
                self.recoveryDone={player=player.playerID,term=term,seq=seq}
                self.recovering=false
                self.needsDiscovery=false
                self:log("NET_AUTHORITY_RECOVERY","donor="..player.playerID.." round="..round)
            end
            self.recoveryFrame=nil
        end
        return true
    end
    if kind==4 then
        if self.discovery then self.discovery[player.playerID]=true end
        if self.needsDiscovery and data[8]==1 and not self.recoveryDone then self.recovering=true end
        if self:isAuthority() then self.waiting=self.latest end
        return true
    end
    if kind==3 then
        if not self:isAuthority() or term~=self.term or round~=self.round or key<1 or key>255 then
            self:reject("input_generation")
            return true
        end
        local previous=self.receivedInputs[player.playerID]
        if previous and (seq<=previous.seq or self.age-previous.time<.20) then
            self:reject("input_duplicate_or_rate")
            return true
        end
        self.receivedInputs[player.playerID]={seq=seq,time=self.age}
        if self.options.onInput then self.options.onInput(player,key,data[8],data[9],data[10]) end
        return true
    end
    if not self.owner or player.playerID~=self.owner.playerID or self:isAuthority() then
        self:reject("snapshot_owner")
        return true
    end
    if kind==5 then
        if term~=self.term or round<self.round or seq<=self.receivedSignal or key<1 or key>255 then
            self:reject("signal_stale")
            return true
        end
        self.receivedSignal=seq
        if self.ready and self.options.onSignal then
            self.options.onSignal(key,data[8],data[9],data[10],round)
        end
        return true
    end
    if term<self.term or round<self.round or seq<=self.receivedSequence then
        self:reject("snapshot_stale")
        return true
    end
    if term>self.term then
        self.term=term
        self.knownTerms[player.playerID]=term
        self.maxTerm=math.max(self.maxTerm,term)
        self.pending=nil
        self.receivedSequence=0
    end
    local frame=self.pending
    if not frame or seq>frame.sequence then
        frame={sequence=seq,round=round,rows={},count=0}
        self.pending=frame
    end
    if seq~=frame.sequence or round~=frame.round then self:reject("snapshot_delayed"); return true end
    if kind==0 or kind==2 then
        if key>48 or (frame.expected and frame.expected~=key) then
            self:reject("snapshot_count")
            self.pending=nil
            return true
        end
        frame.expected=key
        if kind==0 then frame.begun=true else frame.committed=true end
    else
        if key<1 then self:reject("snapshot_key"); return true end
        if not frame.rows[key] then frame.count=frame.count+1 end
        frame.rows[key]={data[8],data[9],data[10]}
    end
    if frame.begun and frame.committed and frame.count==frame.expected then
        self.donation=nil
        self.round,self.receivedSequence=round,seq
        self.knownTerms[player.playerID]=term
        self.maxTerm=math.max(self.maxTerm,term)
        self.knownFrames[player.playerID]={term=term,seq=seq}
        self.pending=nil
        self.ready=true
        self.hasSnapshot=true
        self.committedRows={}
        for rowKey,row in pairs(frame.rows) do
            table.insert(self.committedRows,{rowKey,row[1],row[2],row[3]})
        end
        table.sort(self.committedRows,function(a,b) return a[1]<b[1] end)
        if self.options.onSnapshot and self.options.onSnapshot(frame.rows,round)==false then
            self.ready=false
            self:requestSync()
        end
        self:log("NET_SNAPSHOT","round="..round.." revision="..seq)
    end
    return true
end


-- Local practice actor only. Never insert this actor into SDK Players or PortNet.
local SoloCompanion = {}
SoloCompanion.__index = SoloCompanion
local function companionVector(v)
    if v==nil then return false end
    local ok,x,y,z=pcall(function() return v.x,v.y,v.z end)
    return ok and type(x)=="number" and type(y)=="number" and type(z)=="number"
        and x==x and y==y and z==z and math.abs(x)<100000 and math.abs(y)<100000 and math.abs(z)<100000
end
function SoloCompanion.new(game)
    return setmetatable({game=game or "Coop",active=false,age=0,humanID=0,revision=0,
        actor={playerID=9999000,playerName="Practice Bot",isPracticeBot=true,isInVStump=false},
        objects={},notices={},lastLabel=nil,action="WAIT FOR PLAYER",role="PARTNER"},SoloCompanion)
end
function SoloCompanion:log(event,detail,interval)
    local now=os.clock()
    if interval and self.notices[event] and now-self.notices[event]<interval then return end
    self.notices[event]=now
    print("[SOLO BOT] "..self.game.." "..event.." "..(detail or ""))
end
function SoloCompanion:object(name)
    if not self.objects[name] then self.objects[name]=GameObject.findGameObject(name) end
    return self.objects[name]
end
function SoloCompanion:isBot(value)
    local id=type(value)=="number" and value or (value and value.playerID)
    return self.active and id==self.actor.playerID
end
function SoloCompanion:player(id)
    return self:isBot(id) and self.actor or nil
end
function SoloCompanion:participants(real)
    local list={}
    for _,p in ipairs(real) do table.insert(list,p) end
    if self.active then table.insert(list,self.actor) end
    return list
end
function SoloCompanion:humanTracked()
    local p=self.human
    return self.active and p and not p.isInVStump and companionVector(p.bodyPosition)
        and companionVector(p.leftHandPosition) and companionVector(p.rightHandPosition)
end
function SoloCompanion:status(role,action)
    if role then self.role=string.sub(role,1,36) end
    if action then
        action=string.sub(action,1,36)
        if self.action~=action then self:log("BOT_ACTION",action,1);self.action=action end
    end
end
function SoloCompanion:render()
    local p=self.actor
    for _,pair in ipairs({{"CompanionBody","bodyPosition"},{"CompanionLeftHand","leftHandPosition"},
        {"CompanionRightHand","rightHandPosition"}}) do
        local o=self:object(pair[1])
        if o then
            o:setVisibility(self.active and p[pair[2]]~=nil)
            if self.active and p[pair[2]] then o.position=p[pair[2]] end
        else self:log("BOT_OBJECT_MISSING",pair[1],10) end
    end
    local label=self:object("CompanionStatus")
    if label then
        label:setVisibility(self.active)
        if self.active and p.bodyPosition then label.position=p.bodyPosition+Vec3.new(0,1.0,0) end
        local text="SOLO + BOT\n"..self.role.."\n"..self.action
        if text~=self.lastLabel then label:setText(text);self.lastLabel=text end
    else self:log("BOT_OBJECT_MISSING","CompanionStatus",10) end
end
function SoloCompanion:pose(body,left,right,action)
    if not self.active or not companionVector(body) or not companionVector(left) or not companionVector(right) then return false end
    self.actor.bodyPosition=body;self.actor.leftHandPosition=left;self.actor.rightHandPosition=right
    self.actor.velocity=Vec3.new(0,0,0)
    if action then self:status(nil,action) end
    self:render()
    return true
end
function SoloCompanion:move(target,leftOffset,rightOffset,dt,speed,action)
    if not self:humanTracked() or not companionVector(target) then
        self:status(nil,"WAIT FOR HAND TRACKING");self:log("BOT_WAIT_HUMAN","tracking",8);self:render();return false
    end
    local body=self.actor.bodyPosition or target
    local delta=target-body;local distance=delta:length()
    local step=math.max(0,math.min(dt or 0,.1))*math.min(speed or 3,12)
    if distance>step and distance>0 then body=body+delta*(step/distance) else body=target end
    self:pose(body,body+(leftOffset or Vec3.new(-.25,0,.2)),body+(rightOffset or Vec3.new(.25,0,.2)),action)
    return (body-target):length()<.08
end
-- Returns true only when practice participation changes. The map adapter must
-- reset its current checkpoint/input latches before assigning replacement slots.
function SoloCompanion:sync(real,dt,origin)
    local one=#real==1 and real[1] or nil
    local eligible=one and LocalPlayer and one.playerID==LocalPlayer.playerID and not one.isInVStump
    if eligible and self.humanID==one.playerID then self.age=self.age+math.max(0,math.min(dt or 0,.25))
    elseif eligible then self.humanID=one.playerID;self.age=0
    else self.humanID=0;self.age=0 end
    self.human=eligible and one or nil
    local wanted=eligible and self.age>=1.5 or false
    local changed=wanted~=self.active
    if changed then
        self.active=wanted;self.revision=self.revision+1;self.lastLabel=nil
        if wanted then
            -- IDs remain adapter-local numeric state, never network Player refs.
            local id=9999000
            for _,p in ipairs(real) do if p.playerID==id then id=id-1 end end
            self.actor.playerID=id
            local body=companionVector(one.bodyPosition) and one.bodyPosition+Vec3.new(1,0,0) or (origin or Vec3.new(0,0,0))
            self:pose(body,body+Vec3.new(-.25,0,.2),body+Vec3.new(.25,0,.2),"WAIT FOR PLAYER")
            self:log("BOT_JOIN","local practice actor="..id)
        else
            self.actor.bodyPosition=nil;self.actor.leftHandPosition=nil;self.actor.rightHandPosition=nil
            self:log("BOT_HANDOVER","real participants="..#real)
        end
    end
    self:render()
    return changed
end

-- Plunger Launch 2.1.0-bot-qa. Compose MultiplayerCommon.txt before this file.
-- Phases: 0 partner wait, 1 checkpoint consent, 2 anchor, 3 flight, 4 meet, 5 retry, 6 clear.
local companion=SoloCompanion.new("Plunger")
local botTick
local game={revision=0,phase=0,stage=1,id1=0,id2=0,reset=0,armed=0,votes=0,started=0,
    ack1=0,ack2=0,shot=0,shotBy=0,reason=0,hold=0,flight=0,meet=0}
local net,origin,clock,anchor,previousHand,panelPreviousLeft,panelPreviousRight
local lastRound,lastReset,lastStage,lastText,localNonce=-1,-1,-1,nil,0
local pending,committed=nil,nil
local objects,history,logs={}, {}, {}
local faulted,objectsReady=false,false
local nextObjects,nextPublish,nextHeartbeat,stallClock=0,0,0,0
local stateRound=-1
local function log(event,detail,interval)
    local now=os.clock()
    if interval and logs[event] and now-logs[event]<interval then return end
    logs[event]=now
    print("[PLUNGER COOP] 2.1.0-bot-qa "..event..(detail and " "..detail or ""))
end
local function integer(value,low,high)
    return type(value)=="number" and value==value and value%1==0 and value>=low and value<=high
end
local function vector(value)
    if type(value)~="table" and type(value)~="userdata" then return false end
    local ok,x,y,z=pcall(function() return value.x,value.y,value.z end)
    local function finite(n) return type(n)=="number" and n==n and math.abs(n)<1e8 end
    return ok and finite(x) and finite(y) and finite(z)
end
local function obj(name) return objects[name] end
local function findPlayer(id)
    if companion:isBot(id) then return companion.actor end
    for _,player in ipairs(net:players()) do if player.playerID==id then return player end end
end
local function slot(id) return id==game.id1 and 1 or (id==game.id2 and 2 or 0) end
local function keeperSlot() return game.stage%2==1 and 1 or 2 end
local function launcherSlot() return 3-keeperSlot() end
local function playerAt(index) return findPlayer(index==1 and game.id1 or game.id2) end
local function socketID() return math.floor((game.stage-1)*2) end
local function socketZ() return 12+(game.stage-1)*16 end
local function checkpointZ() return ({5,18,34})[game.stage] end
local function dockZ() return ({18,34,51})[game.stage] end
local function world(x,y,z) return origin+Vec3.new(x,y,z) end
local function inside(p,c,h)
    return p and math.abs(p.x-c.x)<=h.x and math.abs(p.y-c.y)<=h.y and math.abs(p.z-c.z)<=h.z
end
local function dock(player)
    return player and inside(player.bodyPosition,world(0,1,dockZ()),Vec3.new(3,2,1.5))
end
local function padPosition() return world(1.5,1.3,socketZ()-2.8) end
local function panelPosition(index) return world(index==1 and -.8 or .8,1.4,checkpointZ()+1) end
local function clearMotion(reason)
    if anchor then log("LATCH_CANCEL",reason) end
    anchor=nil; previousHand=nil; panelPreviousLeft=nil; panelPreviousRight=nil
    if obj("AimMarker") then obj("AimMarker"):setVisibility(false) end
end
local function header()
    return Vec3.new(game.revision,game.phase,game.stage),Vec3.new(game.id1,game.id2,game.reset),
        Vec3.new(game.armed,game.votes,game.started)
end
local function validHeader(a,b,c)
    return vector(a) and vector(b) and vector(c) and integer(a.x,0,1e8) and integer(a.y,0,6) and
        integer(a.z,1,3) and integer(b.x,0,1e7) and integer(b.y,0,1e7) and
        (b.x==0 or b.x~=b.y) and integer(b.z,0,1e8) and integer(c.x,0,1) and
        integer(c.y,0,3) and integer(c.z,0,1)
end
local function applyHeader(a,b,c)
    game.revision=a.x; game.phase=a.y; game.stage=a.z
    game.id1=b.x; game.id2=b.y; game.reset=b.z
    game.armed=c.x; game.votes=c.y; game.started=c.z
end
local function publish()
    local a,b,c=header()
    net:publish({{1,a,b,c},{2,Vec3.new(game.ack1,game.ack2,game.shot),
        Vec3.new(game.shotBy,game.reason,0),Vec3.new(game.hold,game.flight,game.meet)}})
end
local function change(event,detail)
    game.revision=game.revision+1; stallClock=os.clock()
    log(event,detail)
    local a,b,c=header()
    if not net:signal(1,a,b,c) then log("SIGNAL_WAIT","snapshot recovers",5) end
    publish()
end
local function snapshot(rows,round)
    local h,r=rows[1],rows[2]
    local total=0; for _ in pairs(rows) do total=total+1 end
    if total~=2 or not h or not r or not validHeader(h[1],h[2],h[3]) or not vector(r[1]) or
        not vector(r[2]) or not vector(r[3]) or not integer(r[1].x,0,1e8) or not integer(r[1].y,0,1e8) or
        not integer(r[1].z,0,1e8) or not integer(r[2].x,0,1e7) or not integer(r[2].y,0,6) or
        r[2].z~=0 or r[3].x<0 or r[3].x>1 or r[3].y<0 or r[3].y>30 or r[3].z<0 or r[3].z>1 then
        log("SNAPSHOT_REJECT","semantic_bounds",5); return false
    end
    committed={round=round,header={h[1],h[2],h[3]},row={r[1],r[2],r[3]}}
    if round~=stateRound or h[1].x>=game.revision then
        stateRound=round
        applyHeader(h[1],h[2],h[3])
        game.ack1=r[1].x; game.ack2=r[1].y; game.shot=r[1].z
        game.shotBy=r[2].x; game.reason=r[2].y
        game.hold=r[3].x; game.flight=r[3].y; game.meet=r[3].z
    end
    return true
end
local function swept(previous,current,center)
    if not previous or not current then return false end
    local movement=current-previous
    if movement:length()<.025 or movement:length()>.8 or inside(previous,center,Vec3.new(.33,.24,.07)) then return false end
    local low,high=0,1
    for _,axis in ipairs({"x","y","z"}) do
        local half=axis=="x" and .33 or (axis=="y" and .24 or .07)
        if math.abs(movement[axis])<.000001 then
            if math.abs(previous[axis]-center[axis])>half then return false end
        else
            local a=(center[axis]-half-previous[axis])/movement[axis]
            local b=(center[axis]+half-previous[axis])/movement[axis]
            low=math.max(low,math.min(a,b)); high=math.min(high,math.max(a,b))
        end
    end
    return low<=high
end
local function remember(player)
    local id=player.playerID
    local list=history[id] or {}; history[id]=list
    if not player.rightHandPosition or not player.rightHandRotation then history[id]={}; return end
    local now=os.clock(); local previous=list[#list]
    local hand=player.rightHandPosition
    local flick=false
    if previous then
        local dt=now-previous.time
        if dt>0 and dt<=.15 then
            local velocity=(hand-previous.right)/dt
            flick=velocity:length()<=30 and velocity:dot(Vec3.rotate(Vec3.new(0,0,1),player.rightHandRotation))>1.4
        end
    end
    list[#list+1]={time=now,right=hand,left=player.leftHandPosition,body=player.bodyPosition,flick=flick}
    while list[1] and now-list[1].time>3.5 do table.remove(list,1) end
end
local function releaseEvidence(player,point,initial,stretch)
    local list=history[player.playerID] or {}
    for i=#list,1,-1 do
        local release=list[i]
        local distance=(point-release.right):length()
        if i>1 and distance-(point-list[i-1].right):length()>.001 and
            os.clock()-release.time<=.8 and math.abs(distance-initial-stretch)<=.8 and distance-initial>.17 and
            inside(release.body,world(0,1.3,socketZ()-3.5),Vec3.new(3,2,2.5)) then
            for j=i-1,1,-1 do
                local latch=list[j]
                if latch.flick and math.abs((point-latch.right):length()-initial)<=.35 and
                    distance-(point-latch.right):length()>.17 then return release.right end
            end
        end
    end
end
local function panelEvidence(player,index)
    local list=history[player.playerID] or {}
    for i=#list,2,-1 do
        local current,previous=list[i],list[i-1]
        if os.clock()-current.time<=.8 and current.time-previous.time<=.1 and
            (swept(previous.right,current.right,panelPosition(index)) or swept(previous.left,current.left,panelPosition(index))) then return true end
    end
    return false
end
local function resetAttempt(phase,reason)
    game.phase=phase; game.reason=reason or 0; game.armed=0; game.votes=0
    game.hold=0; game.flight=0; game.meet=0; game.shotBy=0
    game.reset=game.reset+1
    clearMotion("checkpoint_reset"); history={}
end
local function input(player,code,a,b,c)
    if not net:isAuthority() or not objectsReady then return end
    local index=slot(player.playerID)
    local nonce=code==1 and vector(c) and c.z or c
    if index==0 or not integer(nonce,1,1e8) or a~=game.stage then return end
    local key=index==1 and "ack1" or "ack2"
    if nonce<=game[key] then log("INPUT_DUPLICATE",tostring(player.playerID),5); return end
    if nonce~=game[key]+1 then log("INPUT_DELAYED","nonce_gap",5); return end
    game[key]=nonce
    if code==2 and (game.phase==1 or game.phase==5 or game.phase==6) then
        if not panelEvidence(player,index) then change("INPUT_REJECT","panel_evidence"); return end
        local bit=2^(index-1)
        if math.floor(game.votes/bit)%2==0 then game.votes=game.votes+bit end
        change("PARTNER_READY","slot="..index)
        if game.votes==3 and playerAt(1) and playerAt(2) then
            if game.phase==6 then game.stage=1; log("TEAM_RESTART") else log("CHECKPOINT_RECOVER") end
            net:newRound(); resetAttempt(2,0); game.started=1
            change("TEAM_RESUME","stage="..game.stage)
        end
        return
    end
    if code~=1 or game.phase~=2 or index~=launcherSlot() or game.armed~=1 or not vector(b) or not vector(c) or
        c.x<.05 or c.x>12 or c.y<=.27 or c.y>3 then change("INPUT_REJECT","role_phase_or_hold"); return end
    local keeper=playerAt(keeperSlot())
    local held=keeper and keeper.rightHandPosition and (keeper.rightHandPosition-padPosition()):length()<=.25 and
        (keeper.bodyPosition-padPosition()):length()<=2.5
    local target=obj("Anchor_"..socketID())
    local hand=releaseEvidence(player,b,c.x,c.y)
    local hit=hand and rayCast(hand,(b-hand):getSafeNormal())
    if not held or not hand or not inside(b,target.position,Vec3.new(.77,1.52,.77)) or not hit or hit.player or
        hit.object~=target or hit.distance>13.5 then change("INPUT_REJECT","hold_or_launch_evidence"); return end
    game.phase=3; game.flight=0; game.shot=game.shot+1; game.shotBy=player.playerID
    change("TEAM_LAUNCH","launcher="..player.playerID.." keeper="..keeper.playerID)
end
net=PortNet.new({tag="PlungerBotV21",onSnapshot=snapshot,onInput=input,
    onSignal=function(code,a,b,c,round)
        if code==1 and round==net.round and round==stateRound and validHeader(a,b,c) and a.x>game.revision then applyHeader(a,b,c) end
    end,
    onAuthority=function(isLocal,previous)
        clearMotion("authority_change"); pending=nil; history={}
        -- Active hand/flight state is intentionally rolled back to the last team checkpoint.
        if isLocal and game.started==1 then
            if committed then
                local h,r=committed.header,committed.row
                applyHeader(h[1],h[2],h[3])
                game.ack1=r[1].x; game.ack2=r[1].y; game.shot=r[1].z
            end
            net:newRound(); resetAttempt(1,0); change("AUTHORITY_CHECKPOINT","previous="..previous)
        end
        log("AUTHORITY_CHANGE","local="..tostring(isLocal).." previous="..previous)
    end,onRoster=function(players) log("ROSTER","count="..#players) end,log=log})

local function requiredObjects(now)
    if now<nextObjects and objectsReady then return true end
    nextObjects=now+.5
    local names={"PortOrigin","PlungerStatus","CoopStatusBacking","AimMarker","CoopHoldPad","CoopDock","CoopSocketCue"}
    for i=0,4 do names[#names+1]="Anchor_"..i end
    for i=1,2 do names[#names+1]="CoopPanel"..i; names[#names+1]="CoopPanelLabel"..i end
    local missing={}
    for _,name in ipairs(names) do objects[name]=GameObject.findGameObject(name); if not objects[name] then missing[#missing+1]=name end end
    local ready=#missing==0
    if ready~=objectsReady then log(ready and "OBJECTS_READY" or "OBJECT_MISSING",table.concat(missing,",")); clearMotion("objects_changed") end
    if not ready then log("OBJECT_MISSING",table.concat(missing,","),5) end
    objectsReady=ready
    if obj("PortOrigin") then origin=obj("PortOrigin").position end
    return ready
end
local botStep,botStage,botPhase,botAge=0,-1,-1,0
botTick=function(dt)
    if not companion.active then return end
    local bot=companion.actor
    bot.rightHandRotation=Quat.fromDirection(Vec3.new(0,0,1))
    if botStage~=game.stage or botPhase~=game.phase then
        botStep=0;botAge=0;botStage=game.stage;botPhase=game.phase
    end
    if not companion:humanTracked() then
        companion:status("PARTNER","WAIT FOR HAND TRACKING")
        companion:log("BOT_WAIT_HUMAN","tracking",5);return
    end
    local index=slot(bot.playerID)
    if game.phase==0 then
        companion:pose(LocalPlayer.bodyPosition+Vec3.new(.6,0,0),LocalPlayer.leftHandPosition,LocalPlayer.rightHandPosition,"WAIT FOR HUMAN TO ENTER")
        return
    end
    if index==0 then return end
    local ack=index==1 and game.ack1 or game.ack2
    if game.phase==1 or game.phase==5 or game.phase==6 then
        local humanIndex=3-index
        if math.floor(game.votes/2^(humanIndex-1))%2==0 then
            companion:status("READY PARTNER","WAIT FOR YOUR PANEL SWIPE");return
        end
        local center=panelPosition(index)
        botAge=botAge+dt
        local hand=center+Vec3.new(0,0,botStep==0 and -.25 or .15)
        companion:pose(center+Vec3.new(0,-.2,-.6),hand+Vec3.new(-.2,0,0),hand,"CONFIRM YOUR PANEL SWIPE")
        if botAge>.08 then
            botAge=0
            if botStep==0 then botStep=1 else input(bot,2,game.stage,0,ack+1) end
        end
        return
    end
    if game.phase==4 then
        companion:status("MEET PARTNER","MOVE TO SHARED GREEN DOCK")
        companion:move(world(1,1.2,dockZ()),Vec3.new(-.2,.1,0),Vec3.new(.2,.1,0),dt,4)
        return
    end
    if index==keeperSlot() then
        local center=padPosition()
        companion:status("SAFETY HOLDER","KEEP RIGHT HAND ON BLUE PAD")
        companion:pose(center+Vec3.new(-.2,-.1,0),center+Vec3.new(-.4,0,0),center)
        return
    end
    companion:status("LAUNCH PARTNER",game.armed==1 and "FLICK PULL THEN REACH DOCK" or "WAIT FOR YOU TO HOLD BLUE PAD")
    if game.phase==3 then
        companion:move(world(0,1.2,dockZ()),Vec3.new(-.2,.1,0),Vec3.new(.2,.1,0),dt,7)
        return
    end
    if game.phase~=2 or game.armed~=1 then return end
    local base=world(-2.5,1.5,socketZ()-4)
    botAge=botAge+dt
    local hand=base+Vec3.new(0,0,botStep==1 and .12 or (botStep>=2 and -.32 or 0))
    companion:pose(world(-2.2,1.2,socketZ()-4),base+Vec3.new(-.2,0,0),hand)
    if botAge>.06 then
        botAge=0
        if botStep<2 then botStep=botStep+1
        else
            local point=world(-2.5,1.5,socketZ()-.75)
            input(bot,1,game.stage,point,Vec3.new(3.13,.44,ack+1))
        end
    end
end

local function authorityTick(dt)
    if net.round==0 then net:newRound(); publish() end
    local roster=companion:participants(net:players())
    local changedRoster=false
    for _,player in ipairs(roster) do
        remember(player)
        if slot(player.playerID)==0 then
            if not findPlayer(game.id1) then game.id1=player.playerID; changedRoster=true
            elseif not findPlayer(game.id2) then game.id2=player.playerID; changedRoster=true end
        end
    end
    if changedRoster then
        if game.started==1 then net:newRound(); resetAttempt(1,0) end
        change("SLOT_ASSIGN","ids="..game.id1..","..game.id2)
    end
    local first,second=playerAt(1),playerAt(2)
    if not first or not second then
        if game.phase~=0 then net:newRound(); resetAttempt(0,0); change("PARTNER_LEFT","checkpoint="..game.stage) end
        log("PARTNER_WAIT","two people required",10); return
    end
    if game.phase==0 then
        if game.started==1 then game.phase=1; change("PARTNER_RETURN","both swipe checkpoint panels")
        elseif inside(first.bodyPosition,world(0,1.2,4),Vec3.new(3,2.1,2)) and
            inside(second.bodyPosition,world(0,1.2,4),Vec3.new(3,2.1,2)) then
            game.started=1; resetAttempt(2,0); change("TEAM_START","stage=1")
        end
    elseif game.phase==2 or game.phase==3 or game.phase==4 then
        for _,player in ipairs({first,second}) do
            local p=player.bodyPosition-origin
            if p.y< -3 or math.abs(p.x)>4 or p.z<1 or p.z>55 then
                resetAttempt(5,1); change("TEAM_FAIL","out_of_bounds player="..player.playerID); return
            end
        end
        local keeper=playerAt(keeperSlot())
        local held=keeper.rightHandPosition and (keeper.rightHandPosition-padPosition()):length()<=.25 and
            (keeper.bodyPosition-padPosition()):length()<=2.5
        if not keeper.rightHandPosition then log("TRACKING_LOST","keeper="..keeper.playerID,5) end
        if game.phase==2 then
            game.hold=held and math.min(1,game.hold+dt) or 0
            local armed=game.hold>=.35 and 1 or 0
            if armed~=game.armed then game.armed=armed; change(armed==1 and "SAFETY_HELD" or "SAFETY_RELEASED") end
        elseif game.phase==3 then
            game.flight=game.flight+dt
            if not held then resetAttempt(5,keeper.rightHandPosition and 2 or 5); change("TEAM_FAIL","safety_released_during_flight"); return end
            if dock(playerAt(launcherSlot())) then game.phase=4; game.armed=0; change("DOCK_OPEN","keeper may follow")
            elseif game.flight>20 then resetAttempt(5,3); change("TEAM_FAIL","flight_timeout"); return end
        else
            game.meet=dock(first) and dock(second) and math.min(1,game.meet+dt) or 0
            if game.meet>=.3 then
                if game.stage==3 then game.phase=6; game.votes=0; change("TEAM_CLEAR","all three checkpoints")
                else game.stage=game.stage+1; game.phase=2; game.hold=0; game.armed=0; game.meet=0
                    net:newRound(); change("CHECKPOINT","roles swapped stage="..game.stage) end
            end
        end
    end
    if os.clock()-stallClock>20 then log("PROGRESS_STALLED","phase="..game.phase.." stage="..game.stage,10) end
    if os.clock()>=nextPublish then nextPublish=os.clock()+.5; publish() end
end
local function queue(code,a,b,c)
    if pending then return end
    localNonce=localNonce+1
    pending={code=code,a=a,b=b,c=code==1 and Vec3.new(c.x,c.y,localNonce) or localNonce,nonce=localNonce,retry=0}
end
local function localMotion(index,dt,elapsed)
    if index~=launcherSlot() or game.phase~=2 or game.armed~=1 then
        if anchor then log("LATCH_CANCEL","role_or_safety") end
        anchor=nil; previousHand=nil; obj("AimMarker"):setVisibility(false); return
    end
    local hand,rotation=LocalPlayer.rightHandPosition,LocalPlayer.rightHandRotation
    if not hand or not rotation or elapsed<=0 or elapsed>.1 then
        clearMotion("tracking_or_frame_gap"); log("TRACKING_WAIT","right hand pose required",5); return
    end
    local velocity=previousHand and (hand-previousHand)/elapsed or Vec3.new(0,0,0)
    previousHand=hand
    if velocity:length()>30 then clearMotion("pose_jump"); previousHand=hand; log("INPUT_REJECT","pose_jump",5); return end
    local direction=Vec3.rotate(Vec3.new(0,0,1),rotation)
    if not anchor and not pending and velocity:dot(direction)>1.4 then
        local hit=rayCast(hand,direction)
        local target=obj("Anchor_"..socketID())
        if hit and hit.object==target and not hit.player and hit.distance<=12 then
            anchor={point=hit.point,initial=(hit.point-hand):length(),time=0}; log("LATCH","slot="..index)
            startVibration(false,.3,.08)
        else log("INPUT_REJECT","aim at marked socket within 12m",5) end
    end
    if anchor then
        anchor.time=anchor.time+dt
        local stretch=(anchor.point-hand):length()-anchor.initial
        if stretch>.27 then
            local delta=world(0,2,dockZ())-LocalPlayer.bodyPosition
            setPlayerVelocity(delta:getSafeNormal()*math.min(8+stretch*4,12))
            queue(1,game.stage,anchor.point,Vec3.new(anchor.initial,stretch,0))
            log("LAUNCH_LOCAL","slot="..index); startVibration(false,.3,.08); anchor=nil
        elseif anchor.time>3 then anchor=nil; log("LATCH_TIMEOUT","pull back 27cm") end
    end
    obj("AimMarker"):setVisibility(anchor~=nil)
    if anchor then obj("AimMarker").position=anchor.point end
end
local function render(index,elapsed)
    obj("CoopHoldPad").position=padPosition()
    obj("CoopDock").position=world(0,.05,dockZ())
    obj("CoopSocketCue").position=world(-1.7,1.5,socketZ())
    local panelMode=game.phase==1 or game.phase==5 or game.phase==6
    for i=1,2 do
        local panel,label=obj("CoopPanel"..i),obj("CoopPanelLabel"..i)
        panel.position=panelPosition(i); label.position=panel.position+Vec3.new(0,0,-.09)
        panel:setVisibility(panelMode); label:setVisibility(panelMode)
        label:setText("P"..i.." SWIPE\n"..(game.phase==6 and "TO RESTART" or "TO RESUME"))
    end
    if panelMode and index>0 and not pending and math.floor(game.votes/2^(index-1))%2==0 then
        local left,right=LocalPlayer.leftHandPosition,LocalPlayer.rightHandPosition
        if elapsed>0 and elapsed<=.1 and (swept(panelPreviousLeft,left,panelPosition(index)) or swept(panelPreviousRight,right,panelPosition(index))) then
            queue(2,game.stage,0,0); log("PANEL_SWIPE","slot="..index)
        end
        panelPreviousLeft=left; panelPreviousRight=right
    else panelPreviousLeft=nil; panelPreviousRight=nil end
    local a,b,c="PLUNGER COOP | 2 PLAYERS","WAITING FOR YOUR PARTNER","ENTER THE MARKED START AREA"
    if game.phase==1 or game.phase==5 then
        a=game.phase==5 and "CHECKPOINT RETRY" or "PARTNER BACK | CHECKPOINT READY"
        b="SWIPE YOUR PANEL | BOT FOLLOWS"; c=game.reason==2 and "KEEP SAFETY HELD UNTIL DOCK OPENS" or "RESUME FROM LAST TEAM CHECKPOINT"
        if game.reason==5 then c="RESTORE RIGHT HAND TRACKING" end
        if index>0 and math.floor(game.votes/2^(index-1))%2==1 then b="YOU ARE READY | WAIT FOR PARTNER" end
    elseif game.phase==6 then a="TEAM CLEAR | 3 CHECKPOINTS"; b="BOTH SWIPE TO RESTART"; c="YOU FINISHED TOGETHER"
    elseif game.phase>=2 and game.phase<=4 then
        a="STAGE "..game.stage.." | YOU ARE P"..index
        if game.phase==4 then b="DOCK OPEN | BOTH GO TO GREEN DOCK"; c="NEXT CHECKPOINT SWAPS YOUR ROLES"
        elseif index==keeperSlot() then b="HOLD RIGHT HAND ON SAFETY PAD"; c="KEEP HOLDING UNTIL DOCK OPENS"
        elseif game.phase==3 then b="REACH THE GREEN DOCK"; c="PARTNER MUST KEEP SAFETY HELD"
        elseif game.armed~=1 then b="WAIT FOR PARTNER ON SAFETY PAD"; c="THEN FLICK AT THE MARKED SOCKET"
        elseif anchor then b="SOCKET LATCHED | PULL BACK 27 CM"; c="PARTNER KEEPS THE SAFETY PAD"
        else b="FLICK RIGHT HAND AT MARKED SOCKET"; c="THEN PULL BACK 27 CM TO LAUNCH" end
    end
    if (game.phase==2 or game.phase==3) and not LocalPlayer.rightHandPosition then
        b="RIGHT HAND TRACKING LOST"; c="BRING RIGHT HAND INTO VIEW"
    end
    if companion.active then a="SOLO + BOT | STAGE "..game.stage end
    if #net:players()==1 and not companion.active then a="SOLO + BOT OR TWO PLAYERS"; b="BOT JOINS AFTER 1.5 SECONDS"; c="ENTER THE MARKED START AREA" end
    local text=a.."\n"..b.."\n"..c
    if text~=lastText then obj("PlungerStatus"):setText(text); lastText=text end
    local offset=Vec3.new(0,1.05,2.5)
    local label=obj("PlungerStatus")
    label.position=LocalPlayer.bodyPosition+offset
    local rotation=LocalPlayer.headRotation
    if rotation then
        label.position=LocalPlayer.bodyPosition+Vec3.rotate(offset,rotation)
        label.rotation=rotation
    end
    obj("CoopStatusBacking").position=label.position+(rotation and Vec3.rotate(Vec3.new(0,0,.06),rotation) or Vec3.new(0,0,.06))
    if rotation then obj("CoopStatusBacking").rotation=rotation end
end
local function update()
    local now=os.clock(); local elapsed=clock and now-clock or 0; clock=now
    local dt=math.min(math.max(elapsed,0),.1)
    if elapsed>1 then
        net:invalidate(); clearMotion("execution_resumed"); pending=nil
        log("RECOVERY_SYNC","long pause requires fresh authority checkpoint")
    end
    net:tick(dt)
    if not LocalPlayer or not LocalPlayer.bodyPosition or LocalPlayer.isInVStump then clearMotion("outside_map"); return end
    if not requiredObjects(now) then
        if obj("PlungerStatus") then obj("PlungerStatus"):setText("MAP OBJECT MISSING\nRESTORE MAP OR REJOIN ROOM") end
        if net:isAuthority() and game.started==1 and game.phase~=5 then resetAttempt(5,4); change("TEAM_FAIL","object_missing") end
        return
    end
    if companion:sync(net:players(),dt,origin) and net:isAuthority() then
        net:newRound(); resetAttempt(game.started==1 and 1 or 0,0)
        game.id1=0; game.id2=0; pending=nil
        change("BOT_RECOVER","participation changed")
    end
    if net.ready and net:isAuthority() then botTick(dt); authorityTick(dt) end
    local index=slot(LocalPlayer.playerID)
    if net.round~=lastRound or game.reset~=lastReset or game.stage~=lastStage then
        clearMotion("checkpoint_or_generation"); pending=nil
        localNonce=index==1 and game.ack1 or game.ack2
        if game.reset~=lastReset and game.started==1 and index>0 then
            setPlayerPosition(world(index==1 and -.6 or .6,1.2,checkpointZ()),false)
            log("CHECKPOINT_POSITION","slot="..index.." stage="..game.stage)
        end
        lastRound=net.round; lastReset=game.reset; lastStage=game.stage
    end
    local ack=index==1 and game.ack1 or game.ack2
    localNonce=math.max(localNonce,ack)
    if pending and pending.nonce<=ack then pending=nil end
    if net.ready then
        localMotion(index,dt,elapsed)
        render(index,elapsed)
        if pending then
            pending.retry=pending.retry-dt
            if pending.retry<=0 then net:input(pending.code,pending.a,pending.b,pending.c); pending.retry=.35 end
        end
    else clearMotion("network_sync"); obj("PlungerStatus"):setText("SYNCING TEAM CHECKPOINT\nWAIT FOR YOUR PARTNER") end
    if now>=nextHeartbeat then nextHeartbeat=now+15; log("HEARTBEAT","phase="..game.phase.." stage="..game.stage.." revision="..game.revision) end
end
function tick()
    if faulted then return end
    local ok,message=pcall(update)
    if not ok then
        faulted=true; log("RUNTIME_ERROR",tostring(message)); log("RUN_STOPPED","save log and rejoin room")
        pcall(function() clearMotion("exception"); obj("PlungerStatus"):setText("SCRIPT ERROR\nSAVE LOG AND REJOIN ROOM") end)
    end
end
function onEvent(tag,data)
    if faulted then return end
    local ok,message=pcall(function() return net:onEvent(tag,data) end)
    if not ok then faulted=true; log("RUNTIME_ERROR",tostring(message)); log("RUN_STOPPED","network handler") end
end
log("BOOT","two_player_shared_checkpoints")
