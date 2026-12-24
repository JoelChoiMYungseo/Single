-- Check the swept hand path so a fast hit can cross the panel between ticks.
local previousLeft, previousRight
local reported = {}
local lastReported = {}
local trackingState
local build = "1.3.1-qa"
local function trace(name, event, detail)
    print("[SINGLE QA] " .. name .. " " .. event .. (detail and " " .. detail or ""))
end

local function traceOnce(name, event, detail)
    local key = event .. (detail or "")
    if reported[key] then return end
    reported[key] = true
    trace(name, event, detail)
end

local function traceLimited(name, event, detail, interval)
    local key = name .. ":" .. event
    local now = os.clock()
    if lastReported[key] and now-lastReported[key] < (interval or 10) then return end
    lastReported[key] = now
    trace(name, event, detail)
end

local function positionText(p)
    return string.format("%.2f,%.2f,%.2f", p.x, p.y, p.z)
end

local function playerReady(name)
    if LocalPlayer == nil or LocalPlayer.bodyPosition == nil then
        traceOnce(name, "WAIT_PLAYER")
        return false
    end
    if LocalPlayer.isInVStump then
        traceOnce(name, "WAIT_IN_LOBBY")
        return false
    end
    traceOnce(name, "IN_MAP")
    local tracked = (LocalPlayer.leftHandPosition and "L" or "-") ..
        (LocalPlayer.rightHandPosition and "R" or "-")
    if trackingState ~= tracked then
        trackingState = tracked
        trace(name, tracked=="LR" and "TRACKING_READY" or "TRACKING_LOST", "hands=" .. tracked)
    end
    if LocalPlayer.leftHandPosition == nil and LocalPlayer.rightHandPosition == nil then
        traceOnce(name, "NO_HAND_TRACKING")
    end
    return true
end
local function handHitsPanel(center)
    local left, right = LocalPlayer.leftHandPosition, LocalPlayer.rightHandPosition
    local function crosses(previous, current)
        if not center or not previous or not current then return false end
        local offset, movement = center - previous, current - previous
        local length = movement:length()
        if length < .025 or length > .9 or offset:length() <= .36 then return false end
        local fraction = math.max(0, math.min(1, offset:dot(movement) / (length * length)))
        return (offset - movement * fraction):length() <= .36
    end
    local hit = crosses(previousLeft, left) or crosses(previousRight, right)
    previousLeft, previousRight = left, right
    return hit
end

local function clearHandHit()
    previousLeft, previousRight = nil, nil
end

local function reportBoot(name)
    trace(name, "BOOT", "build=" .. build)
end

-- One protected tick per frame. A fault stops this run to avoid replaying a
-- partially completed attack/reset. Re-entering the room starts a clean script.
local function installDiagnostics(mapName, readState)
    local run = tick
    local faulted, previousClock = false, nil
    local nextHeartbeat = 0
    tick = function(frameDt)
        if faulted then return end
        local name = type(mapName)=="function" and mapName() or mapName
        local ok, message = pcall(function()
            local now = os.clock()
            local elapsed = previousClock and now-previousClock or 0
            previousClock = now
            if elapsed > .25 then
                traceLimited(name, "FRAME_GAP", string.format("seconds=%.3f", elapsed))
            end
            if now >= nextHeartbeat then
                nextHeartbeat = now+15
                local body = LocalPlayer and LocalPlayer.bodyPosition
                trace(name, "HEARTBEAT", "build=" .. build .. " " .. readState() ..
                    " body=" .. (body and positionText(body) or "missing"))
            end
            run(frameDt)
        end)
        if not ok then
            faulted = true
            trace(name, "RUNTIME_ERROR", "build=" .. build .. " " .. tostring(message))
            trace(name, "RUN_STOPPED", "save log and rejoin room")
            -- Best-effort feedback even if the gameplay label caused the fault.
            pcall(function()
                for i=1,5 do
                    local key = name=="Samurai" and "SamuraiStatus_"..i or
                        (name=="Tower" and (i==1 and "TowerStatus" or "TowerStatus_L"..i) or name.."Status")
                    local label = GameObject.findGameObject(key)
                    if label then label:setText("SCRIPT ERROR\nSAVE QUEST LOG - REJOIN ROOM") end
                    if name~="Samurai" and name~="Tower" then break end
                end
            end)
        end
    end
end

build = "1.6.0-bot-qa"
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

-- Fighting Training two-player cooperative boss. Compose after HandHit and MultiplayerCommon.
local build="1.6.0-bot-qa"
local S={rev=0,phase=0,stage=1,hits=0,hp=4,timer=0,defender=1,zone=1,pattern=0,ids={0,0},consent={0,0},reason=0}
-- phase 0 partner wait, 1 incoming attack, 2 partner counter, 3 checkpoint, 4 failure, 5 clear, 6 tracking pause.
local companion=SoloCompanion.new("Fighting")
local updateBot
local net,origin,label,dummy,plate,plateLabel,entryLabel
local lastClock,lastPublish,previous,lastProgress=nil,0,{},0
local lastText,panelAction,panelCentre,lastJoin,lastPanel=nil,nil,nil,-10,-10
local acceptedRound,acceptedRevision=0,-1
local requiredNames={"PortOrigin","FightingStatus","Opponent","HandPanel","HandPanelLabel","EntryInstruction"}
local objects={}
local function log(event,detail) trace("FightingCoop",event,detail) end
local function limited(event,detail) traceLimited("FightingCoop",event,detail,8) end
local function V(x,y,z) return Vec3.new(x,y,z) end
local function slot(id)
    for i=1,2 do if S.ids[i]==id then return i end end
    return 0
end
local function member(id)
    local bot=companion:player(id)
    if bot then return bot end
    for _,p in ipairs(net:players()) do if p.playerID==id then return p end end
    return nil
end
local function inEntry(p)
    if not origin or not p or not p.bodyPosition then return false end
    local v=p.bodyPosition-origin
    return math.abs(v.x)<=3 and v.y>-.9 and v.y<3.4 and v.z>=2 and v.z<=6
end
local function row1()
    return V(S.rev,S.phase,S.stage),V(S.hits,S.hp,S.timer),V(S.defender,S.zone,S.pattern)
end
local function rows()
    local a,b,c=row1()
    return {{1,a,b,c},{2,V(S.ids[1],S.ids[2],S.reason),V(S.consent[1],S.consent[2],0),S.rev}}
end
local function change(event,detail)
    S.rev=S.rev+1; lastProgress=os.clock()
    log(event,detail or ("stage="..S.stage.." hits="..S.hits.." hp="..S.hp))
    if net:isAuthority() then
        local a,b,c=row1()
        if not net:signal(1,a,b,c) then limited("SIGNAL_BACKPRESSURE","full snapshot recovery") end
        net:publish(rows())
    end
end
local function number(n,low,high,integer)
    return type(n)=="number" and n==n and n>=low and n<=high and (not integer or n%1==0)
end
local function tuple(v,low,high,integer)
    return (type(v)=="table" or type(v)=="userdata") and number(v.x,low,high,integer) and number(v.y,low,high,integer) and number(v.z,low,high,integer)
end
local function core(a,b,c)
    return tuple(a,0,1e8,true) and number(a.y,0,6,true) and number(a.z,1,3,true) and
        tuple(b,0,4) and number(b.x,0,3,true) and number(b.y,0,4,true) and
        tuple(c,0,1e7,true) and number(c.x,1,2,true) and number(c.y,1,2,true)
end
local function applyCore(a,b,c)
    S.rev=a.x;S.phase=a.y;S.stage=a.z;S.hits=b.x;S.hp=b.y;S.timer=b.z
    S.defender=c.x;S.zone=c.y;S.pattern=c.z
end
local function snapshot(r,round)
    local a,b=r[1],r[2]
    if not a or not b or not core(a[1],a[2],a[3]) or not tuple(b[1],0,1e7,true) or
        not tuple(b[2],0,1,true) or b[3]~=a[1].x or b[1].z>6 or
        (b[1].x>0 and b[1].x==b[1].y) then limited("SNAPSHOT_INVALID","shape or bounds");return false end
    if round<acceptedRound or (round==acceptedRound and a[1].x<acceptedRevision) then
        limited("SNAPSHOT_DELAYED","older than accepted combat revision");return true
    end
    applyCore(a[1],a[2],a[3]);S.ids={b[1].x,b[1].y};S.reason=b[1].z;S.consent={b[2].x,b[2].y}
    acceptedRound=round;acceptedRevision=S.rev;previous={}
    return true
end
local function signal(code,a,b,c,round)
    if code~=1 or not core(a,b,c) then return end
    if net:isAuthority() then return end
    if round~=acceptedRound then net:requestSync();return end
    if a.x<=acceptedRevision then limited("SIGNAL_DUPLICATE","revision="..a.x);return end
    applyCore(a,b,c);acceptedRevision=a.x
    if slot(LocalPlayer.playerID)>0 then startVibration(true,.3,.08);startVibration(false,.3,.08) end
end
local function startPattern(reason)
    S.phase=1;S.timer=3.5;S.pattern=S.pattern+1
    S.defender=(S.stage+S.hits)%2+1
    S.zone=math.floor((S.pattern-1)/2)%2+1
    S.consent={0,0};S.reason=0;previous={}
    change(reason or "ROLE_SWAP","defender="..S.ids[S.defender].." counter="..S.ids[3-S.defender].." zone="..S.zone)
end
local function restore(reason)
    S.hits=0;S.hp=4;S.consent={0,0};previous={}
    startPattern(reason)
end
local function input(p,code)
    local own=slot(p.playerID)
    if code==1 and inEntry(p) then
        if own>0 then return end
        for i=1,2 do
            if S.ids[i]==0 or not member(S.ids[i]) then
                S.ids[i]=p.playerID;change("PARTNER_JOIN","slot="..i.." id="..p.playerID);return
            end
        end
        limited("INPUT_REJECT","reason=two_slots_full")
    elseif code==2 and own>0 and (S.phase==3 or S.phase==4 or S.phase==5) and
        p.leftHandPosition and p.rightHandPosition and member(S.ids[3-own]) then
        if S.consent[own]==1 then return end
        S.consent[own]=1;change("READY_CONSENT","slot="..own)
        if companion.active and not companion:isBot(p) and companion:humanTracked() then
            input(companion.actor,2);return
        end
        if S.consent[1]==1 and S.consent[2]==1 then
            if S.phase==5 then S.stage=1;net:newRound() end
            restore(S.phase==3 and "CHECKPOINT_CONTINUE" or "TEAM_RESTART")
        end
    else limited("INPUT_REJECT","code="..code.." reason=phase_or_partner_or_entry") end
end
net=PortNet.new({tag="FightingBot160",onSnapshot=snapshot,onSignal=signal,onInput=input,log=log,
    onAuthority=function(localOwner,previousID)
        previous={}
        if localOwner then
            if net.round==0 then net:newRound() end
            log("AUTHORITY_RECOVER","previous="..previousID);net:publish(rows())
        end
    end})
local function setup()
    for _,name in ipairs(requiredNames) do
        if not objects[name] then objects[name]=GameObject.findGameObject(name) end
        if not objects[name] then
            limited("OBJECT_MISSING",name.." save log and rejoin")
            local status=GameObject.findGameObject("FightingStatus")
            if status then status:setText("MAP OBJECT MISSING\n"..name.."\nSAVE LOG AND REJOIN MAP") end
            return false
        end
    end
    origin=objects.PortOrigin.position;label=objects.FightingStatus;dummy=objects.Opponent
    plate=objects.HandPanel;plateLabel=objects.HandPanelLabel;entryLabel=objects.EntryInstruction
    return true
end
local function tracked(p)
    return p and p.bodyPosition and p.leftHandPosition and p.rightHandPosition
end
local function guard(p)
    if (p.bodyPosition-dummy.position):length()>2.6 then return false end
    local direction=(dummy.position-p.bodyPosition):getSafeNormal()
    local low,high=S.zone==1 and .25 or -.45,S.zone==1 and .8 or .1
    for _,hand in ipairs({p.leftHandPosition,p.rightHandPosition}) do
        local offset=hand-p.bodyPosition
        if offset.y<low or offset.y>high or offset:length()>1.05 or offset:dot(direction)<.12 then return false end
    end
    return true
end
local function crossing(from,to)
    local delta=to-from;local d=delta:dot(delta)
    local t=d>0 and math.max(0,math.min(1,(dummy.position-from):dot(delta)/d)) or 0
    local v=from+delta*t-dummy.position
    return math.abs(v.x)<=.55 and math.abs(v.y)<=1 and math.abs(v.z)<=.55
end
local function punch(p,old,dt)
    if not old or dt<=0 or dt>.1 or (p.bodyPosition-old.body):length()>.8 then return false end
    for i,hand in ipairs({p.leftHandPosition,p.rightHandPosition}) do
        local movement=hand-old[i]
        local relative=movement-(p.bodyPosition-old.body)
        local speed=relative:length()/dt
        if movement:length()<.9 and speed>1.5 and speed<14 and (hand-p.bodyPosition):length()<1.5 and crossing(old[i],hand) then return true end
    end
    return false
end
local function failedPattern(reason)
    S.hp=S.hp-1;S.reason=reason
    if S.hp<=0 then S.phase=4;S.timer=0;S.consent={0,0};change("TEAM_FAIL","reason="..reason)
    else change("PATTERN_FAILED","reason="..reason);startPattern("ROLE_SWAP") end
end
local function simulate(dt)
    local players={member(S.ids[1]),member(S.ids[2])}
    local terminal=S.phase>=3 and S.phase<=5
    if not players[1] or not players[2] then
        if terminal then
            if S.reason~=1 then S.reason=1;S.consent={0,0};change("PARTNER_PAUSE","result/checkpoint preserved") end
            return
        end
        if S.phase~=0 then S.phase=0;S.hits=0;S.hp=4;S.timer=0;S.reason=1;S.consent={0,0};previous={};change("PARTNER_PAUSE","checkpoint="..S.stage) end
        limited("WAIT_PARTNER","two participants required; checkpoint="..S.stage);return
    end
    if not tracked(players[1]) or not tracked(players[2]) then
        if terminal then
            if S.reason~=2 then S.reason=2;S.consent={0,0};change("TRACKING_LOST","result/checkpoint preserved") end
            return
        end
        if S.phase~=6 then S.phase=6;S.hits=0;S.hp=4;S.timer=0;S.reason=2;previous={};change("TRACKING_LOST","team paused at checkpoint") end
        return
    end
    if S.phase==0 or S.phase==6 then
        if (players[1].bodyPosition-dummy.position):length()>2.6 or (players[2].bodyPosition-dummy.position):length()>2.6 then
            S.reason=6;limited("WAIT_START_POSITIONS","both approach the blue dummy");return
        end
        restore("CHECKPOINT_RECOVER");return
    end
    if S.phase>=3 then
        if S.reason==1 or S.reason==2 then S.reason=0;change("PARTNER_RETURN","both must swipe to continue") end
        return
    end
    if dt<=0 or dt>.1 then previous={};limited("MOTION_SKIPPED","long frame or tracking discontinuity");return end
    for _,p in ipairs(players) do
        local relative=p.bodyPosition-origin
        if math.abs(relative.x)>13 or relative.y< -3 or relative.z<1 or relative.z>29 then
            S.hp=0;S.phase=4;S.reason=3;S.consent={0,0};change("TEAM_FAIL","out_of_bounds");return
        end
    end
    local old=previous;previous={}
    for i,p in ipairs(players) do previous[i]={p.leftHandPosition,p.rightHandPosition,body=p.bodyPosition} end
    S.timer=math.max(0,S.timer-dt)
    if S.timer<.000001 then S.timer=0 end
    if S.phase==1 and S.timer==0 then
        if guard(players[S.defender]) then
            local defender=players[S.defender];local history=old[S.defender]
            local direction=(dummy.position-defender.bodyPosition):getSafeNormal()
            local bodyDelta=history and defender.bodyPosition-history.body or V(0,0,0)
            local parry=history and
                (defender.leftHandPosition-history[1]):length()<.9 and
                (defender.rightHandPosition-history[2]):length()<.9 and
                (defender.leftHandPosition-history[1]-bodyDelta):dot(direction)/dt>.8 and
                (defender.rightHandPosition-history[2]-bodyDelta):dot(direction)/dt>.8
            S.phase=2;S.timer=parry and 3 or 2.5
            change(parry and "PARRY" or "BLOCK","defender="..S.defender.." partner_counter_required")
        else failedPattern(4) end
    elseif S.phase==2 then
        local attacker=3-S.defender
        if punch(players[attacker],old[attacker],dt) then
            S.hits=S.hits+1;change("PARTNER_COUNTER","guard="..S.defender.." striker="..attacker.." contribution_required=true")
            if S.hits>=3 then
                if S.stage==3 then S.phase=5;S.timer=0;S.consent={0,0};change("COOP_CLEAR","both partners completed 9 linked counters")
                else S.stage=S.stage+1;S.hits=0;S.hp=4;S.phase=3;S.timer=0;S.consent={0,0};change("CHECKPOINT","stage="..S.stage) end
            else startPattern("ROLE_SWAP") end
        elseif punch(players[S.defender],old[S.defender],dt) then limited("COUNTER_REJECT","defender cannot strike own opening")
        elseif S.timer==0 then failedPattern(5) end
    elseif punch(players[1],old[1],dt) or punch(players[2],old[2],dt) then limited("COUNTER_REJECT","weakpoint closed; partner must guard first") end
end
local function show()
    local own=slot(LocalPlayer.playerID)
    local heading="TEAM HP "..S.hp.." | STAGE "..S.stage.."/3 "..S.hits.."/3"
    local text
    if not net.ready then text="FIGHTING COOP | SYNCING\nWAIT FOR THE SHARED CHECKPOINT\nKEEP BOTH HANDS TRACKED"
    elseif own==0 then text="SOLO + BOT OR TWO PLAYERS\nENTER THE GREEN AREA TO JOIN\nBOT JOINS AFTER 1.5 SECONDS"
    elseif S.phase==0 and member(S.ids[1]) and member(S.ids[2]) then text="BOTH APPROACH THE BLUE DUMMY\nSTAND ON THE TWO START RINGS\nROLES SWAP AFTER EACH PATTERN"
    elseif S.phase==0 then text="WAITING FOR YOUR PARTNER\nPARTNER: ENTER THE GREEN AREA\nPRACTICE ONLY - NO TEAM CLEAR"
    elseif S.phase==6 then text="PARTNER HAND TRACKING LOST\nBOTH: SHOW BOTH CONTROLLERS\nRESUME FROM SHARED CHECKPOINT"
    elseif S.phase>=3 and S.phase<=5 and (not member(S.ids[1]) or not member(S.ids[2])) then text="SHARED RESULT / CHECKPOINT SAVED\nWAITING FOR YOUR PARTNER\nREJOIN THEN BOTH SWIPE TO CONTINUE"
    elseif S.phase==3 then text="SHARED CHECKPOINT "..S.stage.."/3\nBOTH SWIPE YOUR READY PLATE\nTHEN SWAP BLOCK / COUNTER ROLES"
    elseif S.phase==4 then text="TEAM FAILED | CHECKPOINT "..S.stage.."\nBOTH SWIPE YOUR RETRY PLATE\nRETRY THIS STAGE TOGETHER"
    elseif S.phase==5 then text="COOP CLEAR | 3 STAGES\nBOTH SWIPE TO PLAY TOGETHER AGAIN\n9 BLOCK + PARTNER COUNTER HITS"
    elseif S.phase==2 then text=heading.."\n"..(own==S.defender and "YOU BLOCKED! LET PARTNER PUNCH" or "YOU: PUNCH THE OPEN GOLD DUMMY").."\n"..(own==S.defender and "NEXT PATTERN: SWAP ROLES" or "FAST HAND INTO THE DUMMY BODY")
    else text=heading.."\n"..(own==S.defender and (S.zone==1 and "YOU: BLOCK HIGH WITH BOTH HANDS" or "YOU: BLOCK MID WITH BOTH HANDS") or "PARTNER BLOCKS; GET READY TO PUNCH").."\n"..(own==S.defender and "BOTH HANDS IN FRONT; FACE DUMMY" or "WAIT FOR GOLD WEAKPOINT TO OPEN") end
    if companion.active then
        local lines={}
        for line in text:gmatch("[^\n]+") do table.insert(lines,line) end
        text="SOLO + BOT | STAGE "..S.stage.."/3\n"..(lines[2] or "WAIT FOR PARTNER").."\n"..(lines[3] or "KEEP BOTH HANDS TRACKED")
    end
    if text~=lastText then label:setText(text);lastText=text end
    dummy:setColor(S.phase==2 and V(1,.7,.15) or S.phase==1 and (S.zone==1 and V(1,.2,.15) or V(.7,.15,1)) or V(.3,.5,.8))
    local action
    if net.ready and own>0 and S.consent[own]==0 and member(S.ids[3-own]) then
        if S.phase==3 then action="SWIPE TO\nREADY" elseif S.phase==4 then action="SWIPE TO\nRETRY" elseif S.phase==5 then action="SWIPE TO\nREPLAY" end
    end
    if action~=panelAction then
        panelAction=action;clearHandHit();plate:setVisibility(action~=nil);plateLabel:setVisibility(action~=nil)
        if action then
            panelCentre=LocalPlayer.bodyPosition+V(0,.2,.8);plate.position=panelCentre;plateLabel.position=panelCentre+V(0,0,-.09);plateLabel:setText(action)
            log("PANEL_READY",action:gsub("\n"," / "))
        end
    end
    if action and handHitsPanel(panelCentre) and os.clock()-lastPanel>.5 then net:input(2,0,0,0);lastPanel=os.clock();log("PANEL_HIT",action) end
end
function onEvent(tag,data) net:onEvent(tag,data) end
function tick()
    local now=os.clock();local dt=lastClock and now-lastClock or 0;lastClock=now
    net:tick(dt)
    if not LocalPlayer or LocalPlayer.isInVStump then previous={};return end
    if not setup() then return end
    if not panelAction then plate:setVisibility(false);plateLabel:setVisibility(false) end
    local modeChanged=companion:sync(net:players(),dt,origin)
    local staleBot=false
    if not companion.active and #net:players()>=2 then
        for _,id in ipairs(S.ids) do
            if id==companion.actor.playerID and not member(id) then staleBot=true end
        end
    end
    if (modeChanged or staleBot) and net:isAuthority() then
        local human=companion.human
        if not human then
            for _,p in ipairs(net:players()) do if slot(p.playerID)>0 then human=p;break end end
        end
        human=human or net:players()[1]
        local joined=human and slot(human.playerID)>0
        S.ids={joined and human.playerID or 0,0};S.phase=0;S.hits=0;S.hp=4;S.timer=0;S.consent={0,0}
        previous={};panelAction=nil;clearHandHit()
        change("BOT_RECOVER","checkpoint="..S.stage)
    end
    if net:isAuthority() then
        if companion.active and slot(companion.human.playerID)>0 then S.ids[2]=companion.actor.playerID end
        updateBot(dt)
        simulate(dt)
        if now-lastPublish>.5 then net:publish(rows());lastPublish=now end
    end
    if net.ready and slot(LocalPlayer.playerID)==0 and inEntry(LocalPlayer) and now-lastJoin>1 then net:input(1,0,0,0);lastJoin=now end
    if now-lastProgress>12 and S.phase<3 then limited("PROGRESS_STALLED","phase="..S.phase.." partner="..S.ids[2]) end
    show()
end
installDiagnostics("Fighting",function() return "coop phase="..S.phase.." stage="..S.stage.." hits="..S.hits end)
reportBoot("FightingCoop")

-- Only actor poses are generated here. Shared combat predicates award all progress.
local botPhase=-1
local botClock=0
updateBot=function(dt)
    if not companion.active then return end
    if not companion:humanTracked() then
        companion:status("PARTNER","WAIT FOR HUMAN TRACKING")
        companion:log("BOT_WAIT_HUMAN","tracking",8)
        return
    end
    if botPhase~=S.phase then botPhase=S.phase;botClock=0 end
    botClock=botClock+math.max(0,math.min(dt,.1))
    local side=companion.human.bodyPosition.x-origin.x>0 and -.9 or .9
    local body=origin+V(side,1.2,8.7)
    local left=body+V(-.15,-.45,.2)
    local right=body+V(.15,-.45,.2)
    if S.defender==2 and S.phase==1 then
        local y=S.zone==1 and .4 or -.2
        left=body+V(-.15,y,.55);right=body+V(.15,y,.55)
        companion:status("DEFEND","HOLDING BOTH HANDS IN FRONT")
    elseif S.defender==1 and S.phase==2 then
        local z=9.4+math.max(0,math.min(.25,(botClock-.3)*5))
        right=origin+V(0,1,z)
        companion:status("COUNTER","PUNCHING YOUR OPENING")
    else
        companion:status("PARTNER",S.phase>=3 and "WAIT FOR YOUR READY PLATE" or "WAIT FOR YOUR BLOCK OR COUNTER")
        companion:log("BOT_WAIT_HUMAN","opposite role required",8)
    end
    companion:pose(body,left,right)
end
