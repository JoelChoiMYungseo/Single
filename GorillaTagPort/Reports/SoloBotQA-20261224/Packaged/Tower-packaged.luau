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


-- Tower Climb 2.1.0-bot-qa. Compose MultiplayerCommon before this file.
local companion=SoloCompanion.new("Tower")
local botSerial,botStep=-1,1
local VERSION="2.1.0-bot-qa"
local WAIT,PREPARE,ACTIVE,JOIN,CHECK,PAUSED,WIN=0,1,2,3,4,5,6
local state={stage=1,phase=WAIT,revision=0,a=0,b=0,holder=1,serial=0,open=0,latch=0,
    hold=0,unlock=0,meet=0,readyA=0,readyB=0,failures=0,idle=0}
local net,origin,previousClock
local objects,lastText,notices={},{},{}
local nextScan,nextPublish,lastSerial=0,0,-1
local missing,faulted,lastVisual,lastTracking,lastRole=nil,false,nil,nil,nil
local function log(event,detail)
    print("[TOWER COOP] "..event.." build="..VERSION.." "..(detail or ""))
end
local function rate(event,detail,interval)
    local now=os.clock()
    if not notices[event] or now-notices[event]>=(interval or 5) then notices[event]=now;log(event,detail) end
end
local function number(value,low,high,integer)
    return type(value)=="number" and value==value and value>=low and value<=high and (not integer or value%1==0)
end
local function vec(v,low,high,integer)
    if type(v)~="table" and type(v)~="userdata" then return false end
    local ok,x,y,z=pcall(function() return v.x,v.y,v.z end)
    return ok and number(x,low,high,integer) and number(y,low,high,integer) and number(z,low,high,integer)
end
local function position(player)
    if not player or not origin or not vec(player.bodyPosition,-100000,100000) then return nil end
    return player.bodyPosition-origin
end
local function topY() return 13.5+(state.stage-1)*2.6 end
local function onTop(player)
    local p=position(player)
    return p and math.abs(p.x-(state.stage-1)*12)<=1.7 and p.z>=4.3 and p.z<=7.7 and p.y>=topY() and p.y<=topY()+2.5
end
local function base(player,allowEntry)
    local p=position(player)
    if not p or p.y<0 or p.y>2.5 or p.z<3.5 or p.z>8.5 then return false end
    return math.abs(p.x-(state.stage-1)*12)<=3.5 or (allowEntry and math.abs(p.x)<=3.5)
end
local function touch(player,name)
    local panel=objects[name]
    local p=position(player)
    if not p or not panel or (player.bodyPosition-panel.position):length()>1.8 then return false end
    for _,hand in ipairs({"leftHandPosition","rightHandPosition"}) do
        local value=player[hand]
        if vec(value,-100000,100000) and (value-player.bodyPosition):length()<=1.5 then
            local d=value-panel.position
            if math.abs(d.x)<=.41 and math.abs(d.y)<=.32 and math.abs(d.z)<=.15 then return true end
        end
    end
    return false
end
local function driveBot(dt)
    if not companion.active then return end
    local bot=companion.actor
    if botSerial~=state.serial then
        botSerial,botStep=state.serial,1
        local body=origin+Vec3.new((state.stage-1)*12+.65,1.2,4.2)
        companion:pose(body,body+Vec3.new(-.25,0,0),body+Vec3.new(.25,0,0),"CHECKPOINT RETURN")
    end
    if not companion:humanTracked() then
        bot.leftHandPosition,bot.rightHandPosition=nil,nil
        companion:status(nil,"WAIT FOR HAND TRACKING")
        companion:log("BOT_WAIT_HUMAN","tracking",8);companion:render();return
    end
    local slot=state.a==bot.playerID and 1 or (state.b==bot.playerID and 2 or 0)
    local holder=slot==state.holder
    companion:status(holder and "HOLDER" or "CLIMBER")
    local x=(state.stage-1)*12
    local target=Vec3.new(x+.65,1.2,4.2)
    local offset=Vec3.new(.25,0,0)
    local action="WAIT AT GREEN START"
    if state.phase==ACTIVE and holder then
        target=Vec3.new(x-2.4,1.2,4.1);offset=Vec3.new(0,.05,.35);action="HOLD BLUE PANEL"
    elseif (state.phase==ACTIVE and not holder and state.open==1) or state.phase==JOIN then
        local count=20+(state.stage-1)*4
        if botStep<=count then
            local corners={{-.85,5.25},{.85,5.25},{.85,6.75},{-.85,6.75}}
            local corner=corners[(botStep-1)%4+1]
            target=Vec3.new(x+corner[1],.65*botStep+.65,corner[2]);offset=Vec3.new(.25,-.5,0);action="CLIMB LIT STEPS"
        else
            target=Vec3.new(x,topY()+.7,6.2);offset=Vec3.new(0,.5,.55);action=holder and "JOIN HUMAN AT SUMMIT" or "TOUCH GOLD SAFETY LOCK"
        end
    elseif state.phase==CHECK or state.phase==WIN then
        local humanSlot=state.a==companion.human.playerID and 1 or 2
        local panel=(humanSlot==1 and "NextA_L" or "NextB_L")..state.stage
        if touch(companion.human,panel) and onTop(companion.human) then
            target=Vec3.new(x+(slot==1 and -1 or 1),topY()+.7,6.2)
            offset=Vec3.new(0,.5,.55);action="CONFIRM WITH HUMAN"
        else
            target=Vec3.new(x,topY()+.7,6.2);action="WAIT FOR HUMAN CONFIRM"
            companion:log("BOT_WAIT_HUMAN","next/replay panel",8)
        end
    elseif state.phase==ACTIVE then
        action="WAIT FOR HUMAN BLUE PANEL"
    end
    local reached=companion:move(origin+target,Vec3.new(-.25,0,0),offset,dt,2.5,action)
    if reached and action=="CLIMB LIT STEPS" then botStep=botStep+1 end
end
local function pack()
    return {
        {1,Vec3.new(state.stage,state.phase,state.revision),Vec3.new(state.a,state.b,state.holder),Vec3.new(state.serial,state.open,state.latch)},
        {2,Vec3.new(state.hold,state.unlock,state.meet),Vec3.new(state.readyA,state.readyB,state.failures),Vec3.new(state.idle,0,0)}
    }
end
local function primary(a,b,c)
    if not vec(a,0,100000000,true) or not number(a.x,1,3,true) or not number(a.y,0,6,true) or
        not vec(b,0,10000000,true) or not number(b.z,1,2,true) or (b.x>0 and b.x==b.y) or
        not vec(c,0,100000000,true) or not number(c.y,0,1,true) or not number(c.z,0,1,true) then return false end
    if a.z<state.revision then return true end
    state.stage,state.phase,state.revision=a.x,a.y,a.z
    state.a,state.b,state.holder=b.x,b.y,b.z
    state.serial,state.open,state.latch=c.x,c.y,c.z
    return true
end
local function apply(rows)
    local count=0
    for _ in pairs(rows) do count=count+1 end
    local head,timers=rows[1],rows[2]
    if count~=2 or not head or not timers or not vec(timers[1],0,2) or
        not vec(timers[2],0,1000000) or not number(timers[2].x,0,1,true) or
        not number(timers[2].y,0,1,true) or not number(timers[2].z,0,1000000,true) or
        not vec(timers[3],0,1000000) then rate("SNAPSHOT_REJECT","shape");return false end
    if not primary(head[1],head[2],head[3]) then rate("SNAPSHOT_REJECT","bounds");return false end
    if head[1].z<state.revision then return true end
    state.hold,state.unlock,state.meet=timers[1].x,timers[1].y,timers[1].z
    state.readyA,state.readyB,state.failures=timers[2].x,timers[2].y,timers[2].z
    state.idle=timers[3].x
    return true
end
local function publish() net:publish(pack()) end
local function changed(event,detail)
    state.revision=state.revision+1
    state.idle=0
    log(event,detail)
    publish()
    local row=pack()[1]
    net:signal(1,row[2],row[3],row[4])
end
local function restore(phase,reason)
    net:newRound()
    state.phase,state.serial,state.open,state.latch=phase,state.serial+1,0,0
    state.hold,state.unlock,state.meet,state.readyA,state.readyB=0,0,0,0,0
    changed("CHECKPOINT_RESTORE",reason.." tower="..state.stage)
end
net=PortNet.new({tag="TowerCoopNet",log=log,
    onSnapshot=function(rows) return apply(rows) end,
    onSignal=function(code,a,b,c,round)
        if code==1 and round>=net.round then
            if not primary(a,b,c) then rate("SIGNAL_REJECT","bounds") end
        end
    end,
    onAuthority=function(isLocal,previous)
        log("AUTHORITY_CHANGED","local="..tostring(isLocal).." previous="..tostring(previous))
        nextPublish=0
    end,
    onRoster=function(players) log("ROSTER","in-map="..#players) end,
    onInput=function(player,code) rate("INPUT_REJECT","remote intent code="..tostring(code).." uses SDK hand/body only") end
})
local function scan()
    local names={"PortOrigin"}
    for stage=1,3 do
        for _,key in ipairs({"CoopStatus_L","CoopSummitStatus_L","HoldPanel_L","LockPanel_L","NextA_L","NextB_L","GoalPlatform_L"}) do
            names[#names+1]=key..stage
        end
        for i=1,20+(stage-1)*4 do names[#names+1]="CoopStep_L"..stage.."_"..i end
    end
    local absent
    for _,name in ipairs(names) do
        local object=GameObject.findGameObject(name)
        if objects[name]~=object then lastText[name]=nil end
        objects[name]=object
        if not object and not absent then absent=name end
    end
    if absent~=missing then
        missing=absent
        log(absent and "OBJECT_MISSING" or "OBJECTS_READY",absent or "all interaction objects")
        lastVisual=nil
    end
    if objects.PortOrigin then origin=objects.PortOrigin.position end
end
local function authority(dt)
    local players,present=companion:participants(net:players()),{}
    for _,player in ipairs(players) do present[player.playerID]=player end
    local lost=(state.a>0 and not present[state.a]) or (state.b>0 and not present[state.b])
    if lost then
        if not present[state.a] then state.a=0 end
        if not present[state.b] then state.b=0 end
        restore(PAUSED,"partner left; current tower checkpoint")
    end
    if state.a==0 or state.b==0 then
        for _,player in ipairs(players) do
            if player.playerID~=state.a and player.playerID~=state.b and base(player,true) then
                if state.a==0 then state.a=player.playerID else state.b=player.playerID end
                if net.round==0 then net:newRound() end
                changed("PARTNER_SLOT","A="..state.a.." B="..state.b)
                if state.a>0 and state.b>0 then restore(PREPARE,"two players joined");break end
            end
        end
        if state.a==0 or state.b==0 then rate("PARTNER_WAIT","two distinct in-map players required",10);return end
    end
    local a,b=present[state.a],present[state.b]
    if not a or not b then return end
    state.idle=math.min(1000000,state.idle+dt)
    if state.phase==PREPARE then
        if base(a,false) and base(b,false) then
            state.meet=math.min(.4,state.meet+dt)
            if state.meet>=.4 then state.phase,state.meet=ACTIVE,0;changed("TEAM_START","holder="..state.holder) end
        else state.meet=0;rate("PREPARE_WAIT","both return to current tower base",10) end
        return
    end
    if state.phase==WAIT or state.phase==PAUSED then restore(PREPARE,"partner recovered");return end
    local pa,pb=position(a),position(b)
    local x=(state.stage-1)*12
    for _,p in ipairs({pa,pb}) do
        if p and (p.y< -3 or (state.phase~=WIN and (math.abs(p.x-x)>6 or p.z<1 or p.z>11))) then
            state.failures=state.failures+1
            log("TEAM_FAIL","fall or left course")
            restore(PREPARE,"team fall")
            return
        end
    end
    local holder=state.holder==1 and a or b
    local climber=state.holder==1 and b or a
    if state.phase==ACTIVE then
        local holding=base(holder,false) and touch(holder,"HoldPanel_L"..state.stage)
        if holding then
            state.hold=math.min(.65,state.hold+dt)
            if state.open==0 and state.hold>=.25 then state.open=1;changed("BRIDGE_HELD","holder hand on blue panel") end
        else
            state.hold=math.max(0,state.hold-dt)
            if state.hold==0 and state.open==1 then
                local p=position(climber)
                state.open=0
                if p and p.y>2.5 then
                    state.failures=state.failures+1
                    restore(PREPARE,"holder released before safety lock")
                    return
                end
                changed("BRIDGE_RELEASED","climber still at base")
            end
        end
        if state.open==0 then
            state.unlock=0
            local p=position(climber)
            if p and p.y>2.5 then
                state.failures=state.failures+1
                restore(PREPARE,"climb requires holder contribution")
                return
            end
            rate("HOLD_WAIT","assigned holder must maintain blue panel",10)
        elseif holding and onTop(climber) and touch(climber,"LockPanel_L"..state.stage) then
            state.unlock=math.min(.4,state.unlock+dt)
            if state.unlock>=.4 then
                state.phase,state.latch,state.open=JOIN,1,1
                state.unlock=0
                changed("SAFETY_LOCKED","climber secured route; holder may climb")
            end
        else
            state.unlock=0
            if onTop(holder) then rate("INPUT_REJECT","holder cannot unlock own route",5) end
        end
    elseif state.phase==JOIN then
        if onTop(a) and onTop(b) then
            state.meet=math.min(.5,state.meet+dt)
            if state.meet>=.5 then
                state.phase=state.stage==3 and WIN or CHECK
                state.meet=0
                changed(state.phase==WIN and "COOP_COMPLETE" or "CHECKPOINT_COMPLETE","both distinct players on summit")
            end
        else state.meet=0;rate("PARTNER_SUMMIT_WAIT","both players must reach summit",10) end
    elseif state.phase==CHECK or state.phase==WIN then
        local readyA=onTop(a) and touch(a,"NextA_L"..state.stage)
        local readyB=onTop(b) and touch(b,"NextB_L"..state.stage)
        -- Both contacts must coexist. Old one-sided confirmations do not latch.
        state.readyA,state.readyB=readyA and 1 or 0,readyB and 1 or 0
        if readyA and readyB then
            state.meet=math.min(.4,state.meet+dt)
            if state.meet>=.4 then
                local replay=state.phase==WIN
                state.stage=replay and 1 or state.stage+1
                state.holder=3-state.holder
                log(replay and "TEAM_REPLAY" or "ROLE_SWAP","new holder slot="..state.holder)
                restore(PREPARE,replay and "both replay panels" or "both next panels")
            end
        else state.meet=0;rate("BOTH_CONFIRM_WAIT","A and B touch their own visible panel together",10) end
    end
    if state.idle>=25 then rate("PROGRESS_STALLED","tower="..state.stage.." phase="..state.phase.." follow role task",10) end
end
local function show(value)
    for stage=1,3 do
        for _,key in ipairs({"CoopStatus_L","CoopSummitStatus_L"}) do
            local name=key..stage
            if objects[name] and lastText[name]~=value then objects[name]:setText(value);lastText[name]=value end
        end
    end
end
local function visuals()
    local stamp=state.stage..":"..state.phase..":"..state.open..":"..state.latch..":"..tostring(missing)
    if stamp==lastVisual then return end
    lastVisual=stamp
    for stage=1,3 do
        local open=not missing and (stage<state.stage or (stage==state.stage and state.open==1))
        for i=1,20+(stage-1)*4 do
            local step=objects["CoopStep_L"..stage.."_"..i]
            if step then step:setCollision(open);step:setVisibility(open) end
        end
        for _,key in ipairs({"NextA_L","NextB_L"}) do
            local panel=objects[key..stage]
            if panel then panel:setVisibility(not missing and stage==state.stage and (state.phase==CHECK or state.phase==WIN)) end
            local label=GameObject.findGameObject(key..stage.."Label")
            if label then label:setVisibility(not missing and stage==state.stage and (state.phase==CHECK or state.phase==WIN)) end
        end
    end
end
local function localEffects()
    if not LocalPlayer or not position(LocalPlayer) then return end
    local slot=LocalPlayer.playerID==state.a and 1 or (LocalPlayer.playerID==state.b and 2 or 0)
    if slot>0 and lastSerial~=state.serial then
        lastSerial=state.serial
        setPlayerPosition(origin+Vec3.new((state.stage-1)*12+(slot==1 and -.65 or .65),1.2,4.2),false)
        log("LOCAL_CHECKPOINT","slot="..slot.." serial="..state.serial)
    end
    local hands=(LocalPlayer.leftHandPosition and "L" or "-")..(LocalPlayer.rightHandPosition and "R" or "-")
    if hands~=lastTracking then lastTracking=hands;log(hands=="LR" and "TRACKING_READY" or "TRACKING_LOST",hands) end
    local role=slot==state.holder and "HOLD" or "CLIMB"
    if role~=lastRole and slot>0 then lastRole=role;log("LOCAL_ROLE",role) end
    local title="TOWER "..state.stage.." / 3 - YOU "..role
    if slot==0 then show("SOLO + BOT OR TWO PLAYERS\nENTER THE MARKED START AREA\nBOT JOINS AFTER 1.5 SECONDS");return end
    if hands=="--" then show("HAND TRACKING LOST\nBRING A HAND BACK INTO VIEW\nPARTNER MAY NEED TO RETRY");return end
    if state.phase==WAIT or state.phase==PAUSED then
        show("SOLO + BOT OR TWO PLAYERS\nCHECKPOINT SAVED - ENTER START\nHUMAN PARTNER REPLACES THE BOT")
    elseif state.phase==PREPARE then
        show(title.."\nBOTH RETURN TO GREEN START\nTHEN FOLLOW YOUR ROLE PANEL")
    elseif state.phase==ACTIVE then
        if role=="HOLD" then show(title.."\nHOLD THE BLUE SAFETY PANEL\nKEEP HOLDING UNTIL GOLD LOCK")
        elseif state.open==0 then show(title.."\nWAIT FOR PARTNER TO HOLD BLUE\nONLY LIT GREEN STEPS ARE SAFE")
        else show(title.."\nCLIMB THE LIT GREEN STEPS\nTOUCH GOLD LOCK AT THE TOP") end
    elseif state.phase==JOIN then
        show(title.."\nPATH LOCKED - BOTH CLIMB TO TOP\nMEET ON THE MINT SUMMIT")
    else
        show((state.phase==WIN and "TOGETHER! THREE TOWERS CLEAR" or "TOGETHER! CHECKPOINT COMPLETE")..
            "\nTOUCH YOUR "..(slot==1 and "A" or "B").." CONFIRM PANEL\n"..
            (state.phase==WIN and "BOTH HOLD TO PLAY AGAIN" or "BOTH HOLD TO SWAP ROLES"))
    end
end
local function run()
    local now=os.clock()
    local dt=previousClock and math.max(0,math.min(.1,now-previousClock)) or 0
    if previousClock and now-previousClock>.25 then rate("FRAME_GAP","role dwell paused for long frame") end
    previousClock=now
    net:tick(dt)
    if now>=nextScan then nextScan=now+2;scan() end
    if missing or not origin then
        visuals()
        show("MAP OBJECT MISSING\n"..string.sub(missing or "PortOrigin",1,36).."\nREJOIN MAP OR UPDATE FILE")
        rate("INPUT_BLOCKED","missing="..tostring(missing),10)
        return
    end
    if not LocalPlayer or LocalPlayer.isInVStump or not position(LocalPlayer) then rate("WAIT_PLAYER","enter CUSTOM Tower map",10);return end
    PlayerSettings.maxJumpSpeed,PlayerSettings.jumpMultiplier=6.5,1.1
    local modeChanged=companion:sync(net:players(),dt,origin)
    if not net.ready then show("SOLO + BOT OR TWO PLAYERS\nSYNCING ROOM - ENTER GREEN START\nBOT JOINS AFTER 1.5 SECONDS");return end
    if modeChanged and net:isAuthority() then
        state.a,state.b=0,0
        restore(PAUSED,"practice / real partner handover")
        botSerial=-1
    end
    if net:isAuthority() then
        driveBot(dt)
        authority(dt)
        if now>=nextPublish then nextPublish=now+.5;publish() end
    end
    visuals()
    localEffects()
end
function onEvent(tag,data)
    if not faulted then net:onEvent(tag,data) end
end
function tick()
    if faulted then return end
    local ok,problem=pcall(run)
    if not ok then
        faulted=true
        log("RUNTIME_ERROR",tostring(problem))
        log("RUN_STOPPED","save log and rejoin map")
        pcall(function() show("TOWER COOP SCRIPT ERROR\nSAVE LOG AND REJOIN MAP\nBOTH PLAYERS REJOIN CHECKPOINT") end)
    end
end
log("BOOT","two distinct players; hold / climb / lock / reunite")
