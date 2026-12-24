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

build = "2.1.0-bot-qa"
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

-- Pose-only opposite-role driver. The existing game simulation owns every result.
local function EchoBotDrive(bot,phase,stage,callerSlot,botSlot,reveal,humanVote,origin,dt,age)
    if not bot:humanTracked() then
        bot:status("PARTNER","WAIT FOR HAND TRACKING");bot:log("BOT_WAIT_HUMAN","tracking",8);return
    end
    if phase~=1 then bot:status("PARTNER","WAIT FOR YOUR START OR PANEL");return end
    if stage==4 then
        local human=bot.human.bodyPosition-origin
        if human.z<43 then bot:status("EXIT PARTNER","FOLLOW HUMAN TO CYAN EXIT");return end
        bot:move(origin+Vec3.new(1.4,1.2,51),nil,nil,dt,2.9,"JOIN HUMAN AT CYAN EXIT")
    elseif botSlot==callerSlot then
        local z=6+(stage-1)*15
        local body=origin+Vec3.new(.7,1.2,z)
        local offset=math.floor(age*50)%45==1 and .12 or 0
        bot:status("CALLER","PULSE - YOU TOUCH AMBER SWITCH")
        bot:pose(body,body+Vec3.new(-.25,0,.2),body+Vec3.new(.3+offset,0,.2))
    elseif reveal>0 then
        local x=stage==2 and -2.2 or 2.2
        bot:status("RUNNER","MOVING TO AMBER SAFETY SWITCH")
        bot:move(origin+Vec3.new(x,1.2,17+(stage-1)*15),Vec3.new(-.25,0,.2),Vec3.new(0,-.05,0),dt,2.9)
    else
        bot:status("RUNNER","WAIT FOR YOUR CALLER PULSE")
        bot:log("BOT_WAIT_HUMAN","caller pulse",8)
    end
end

-- Echo Escape: exactly two players, alternating pulse caller and safety-switch runner.
local Duo={phase=0,stage=1,revision=0,spawn=0,reason=0,elapsed=0,reveal=0,alert=0,
    ids={0,0},votes={0,0},cooldowns={0,0},grace=0,pulseSeq=0,
    hunter=Vec3.new(0,1,22),heard=Vec3.new(0,1,6),target=0}
local companion=SoloCompanion.new("Echo")
local botSpawn=-1
local net,origin,lastClock,lastLabel,lastRole1,lastRole2
local objects,samples={},{}
local appliedRound,appliedSpawn,appliedSlot=-1,-1,0
local nextPublish,nextIntent,nextScan=0,0,0
local readyObjects=false
local signalPulse,signalRound,signalRevision=0,-1,-1
local stageZ={6,21,36}
local required={"PortOrigin","EchoStatus","EchoRole1","EchoRole2","Opponent",
    "EchoConsent_1","EchoConsent_2","EchoConsentLabel_1","EchoConsentLabel_2",
    "EchoCaller_1","EchoCaller_2","EchoCaller_3","EchoSwitch_1","EchoSwitch_2","EchoSwitch_3",
    "SoundCover_0","SoundCover_1","SoundCover_2","SoundCover_3","SoundCover_4"}
local function log(event,detail) trace("EchoDuo",event,detail) end
local function limited(event,detail) traceLimited("EchoDuo",event,detail,5) end
local function object(name)
    if not objects[name] then objects[name]=GameObject.findGameObject(name) end
    return objects[name]
end
local function int(v,lo,hi) return type(v)=="number" and v==v and v%1==0 and v>=lo and v<=hi end
local function vec(v,limit)
    if type(v)~="table" and type(v)~="userdata" then return false end
    local ok,x,y,z=pcall(function() return v.x,v.y,v.z end)
    return ok and type(x)=="number" and type(y)=="number" and type(z)=="number"
        and x==x and y==y and z==z and math.abs(x)<=limit and math.abs(y)<=limit and math.abs(z)<=limit
end
local function objectCheck(now)
    if now<nextScan then return readyObjects end
    nextScan=now+1
    local missing
    for _,name in ipairs(required) do if not object(name) then missing=missing or name; limited("OBJECT_MISSING",name) end end
    if missing then
        readyObjects=false
        local label=object("EchoStatus")
        if label then label:setText("MAP OBJECT MISSING\n"..missing.."\nRELOAD MAP") end
    else
        if not readyObjects then log("OBJECTS_READY") end
        readyObjects=true
    end
    return readyObjects
end
local function slot(id)
    if id~=0 and Duo.ids[1]==id then return 1 end
    if id~=0 and Duo.ids[2]==id then return 2 end
    return 0
end
local function player(id)
    if companion:player(id) then return companion:player(id) end
    for _,p in ipairs(net:players()) do if p.playerID==id then return p end end
    return nil
end
local function localPos(p) return p.bodyPosition-origin end
local function within(p,c,h)
    return math.abs(p.x-c.x)<=h.x and math.abs(p.y-c.y)<=h.y and math.abs(p.z-c.z)<=h.z
end
local function atEntry(p) return p and p.bodyPosition and within(localPos(p),Vec3.new(0,1.2,4),Vec3.new(3,2.1,2)) end
local function caller() return Duo.stage==2 and 2 or 1 end
local function checkpoint() return stageZ[math.min(Duo.stage,3)] end
local function consentPos(i)
    return origin+Vec3.new(i==1 and -.9 or .9,1.3,Duo.phase==3 and 51.8 or checkpoint()-1)
end
local function touches(p,position)
    if not p or not p.bodyPosition or (p.bodyPosition-position):length()>2 then return false end
    return (p.rightHandPosition and (p.rightHandPosition-position):length()<=.45)
        or (p.leftHandPosition and (p.leftHandPosition-position):length()<=.45)
end
local function rows()
    return {
        {1,Vec3.new(Duo.phase,Duo.stage,Duo.revision),Vec3.new(Duo.elapsed,Duo.reveal,Duo.alert),Vec3.new(Duo.spawn,Duo.reason,Duo.target)},
        {2,Duo.hunter,Duo.heard,Vec3.new(Duo.votes[1],Duo.votes[2],Duo.grace)},
        {3,Vec3.new(Duo.ids[1],Duo.ids[2],Duo.pulseSeq),Vec3.new(Duo.cooldowns[1],Duo.cooldowns[2],0),0},
    }
end
local function apply(snapshot,round)
    local a,b,c=snapshot[1],snapshot[2],snapshot[3]
    local count=0;for _ in pairs(snapshot) do count=count+1 end
    if count~=3 or not a or not b or not c or not vec(a[1],1e8) or not vec(a[2],1e8) or not vec(a[3],1e8)
        or not vec(b[1],10000) or not vec(b[2],10000) or not vec(b[3],10) or not vec(c[1],1e8) or not vec(c[2],2)
        or not int(a[1].x,0,4) or not int(a[1].y,1,4) or not int(a[1].z,0,1e8)
        or a[2].x<0 or a[2].y<0 or a[2].y>4 or a[2].z<0 or a[2].z>4
        or not int(a[3].x,0,1e8) or not int(a[3].y,0,5) or not int(a[3].z,0,1e7)
        or not int(c[1].x,0,1e7) or not int(c[1].y,0,1e7) or not int(c[1].z,0,1e8)
        or (c[1].x~=0 and c[1].x==c[1].y) or b[3].x<0 or b[3].y<0 or b[3].z<0
        or c[2].x<0 or c[2].y<0 then limited("SNAPSHOT_INVALID","fields");return false end
    if round==net.round and a[1].z<Duo.revision then limited("SNAPSHOT_OLD","revision");return false end
    Duo.phase,Duo.stage,Duo.revision=a[1].x,a[1].y,a[1].z
    Duo.elapsed,Duo.reveal,Duo.alert=a[2].x,a[2].y,a[2].z
    Duo.spawn,Duo.reason,Duo.target=a[3].x,a[3].y,a[3].z
    Duo.hunter,Duo.heard=b[1],b[2]
    Duo.votes={b[3].x,b[3].y};Duo.grace=b[3].z
    Duo.ids={c[1].x,c[1].y};Duo.pulseSeq=c[1].z;Duo.cooldowns={c[2].x,c[2].y}
    return true
end
local function changed(event)
    Duo.revision=Duo.revision+1
    log(event,"stage="..Duo.stage.." revision="..Duo.revision.." reason="..Duo.reason)
    net:publish(rows())
end
local function resetCheckpoint(event)
    Duo.phase=1;Duo.reason=0;Duo.spawn=Duo.spawn+1;Duo.elapsed=0;Duo.reveal=0;Duo.alert=0
    Duo.grace=2;Duo.votes={0,0};Duo.cooldowns={0,0};samples={}
    Duo.hunter=Vec3.new(0,1,math.min(checkpoint()+16,50));Duo.heard=Vec3.new(0,1,checkpoint());Duo.target=0
    changed(event)
end
local function pause(reason,event)
    Duo.phase=4;Duo.reason=reason;Duo.votes={0,0};Duo.reveal=0;Duo.alert=0;samples={}
    changed(event)
end
local function fail(reason)
    Duo.phase=2;Duo.reason=reason;Duo.votes={0,0};Duo.reveal=0;Duo.alert=0
    changed("TEAM_FAIL")
end
net=PortNet.new({tag="SingleEchoBotV21",log=function(event,detail) limited(event,tostring(detail)) end,
    onSnapshot=apply,
    onAuthority=function(isLocal,previous)
        samples={};signalPulse=0
        log("AUTHORITY_CHANGE",tostring(isLocal).." previous="..tostring(previous))
    end,
    onRoster=function(ps) log("ROSTER_CHANGED","count="..#ps) end,
    onSignal=function(code,a,b,c,round)
        if code==1 and round==net.round and vec(a,1e8) and int(a.x,0,1e8)
            and (round~=signalRound or a.x>signalRevision) then
            signalRound=round;signalRevision=a.x;signalPulse=os.clock()+1.2
            if a.y==LocalPlayer.playerID then startVibration(false,.3,.08) end
        end
    end,
    onInput=function(p,code,a,b,c)
        local i=slot(p.playerID)
        if not origin or i==0 or code~=1 or a~=Duo.stage or b~=Duo.spawn or Duo.phase==1 then limited("INPUT_REJECT","generation_or_role");return end
        if not p.rightHandPosition then limited("INPUT_REJECT","tracking_missing");return end
        if atEntry(p) or touches(p,consentPos(i)) then
            Duo.votes[i]=5;changed("CONSENT")
        else limited("INPUT_REJECT","enter_green_or_touch_own_panel") end
    end,
})
local function membership()
    local lost=false
    for i=1,2 do
        if Duo.ids[i]~=0 and not player(Duo.ids[i]) then
            log("PARTNER_LEFT","slot="..i);Duo.ids[i]=0;Duo.votes[i]=0;lost=true
        end
    end
    if lost and Duo.phase==1 then pause(3,"PARTNER_PAUSE") end
    for _,p in ipairs(companion:participants(net:players())) do
        if slot(p.playerID)==0 then
            for i=1,2 do if Duo.ids[i]==0 then Duo.ids[i]=p.playerID;Duo.votes[i]=0;log("PARTNER_JOIN","slot="..i);break end end
        end
    end
end
local function hear(p,isPulse)
    local at=localPos(p)
    Duo.alert=4;Duo.heard=Vec3.new(at.x,1,at.z);Duo.target=p.playerID
    if isPulse then
        Duo.reveal=4;Duo.pulseSeq=Duo.pulseSeq+1
        log("PULSE_APPROVED","caller="..p.playerID)
        net:signal(1,Vec3.new(Duo.pulseSeq,p.playerID,Duo.stage),0,0)
    end
end
local function simulate(dt,elapsed)
    Duo.elapsed=Duo.elapsed+dt
    Duo.reveal=math.max(0,Duo.reveal-dt);Duo.alert=math.max(0,Duo.alert-dt);Duo.grace=math.max(0,Duo.grace-dt)
    local ps={player(Duo.ids[1]),player(Duo.ids[2])}
    if not ps[1] or not ps[2] then pause(3,"PARTNER_PAUSE");return end
    for i=1,2 do
        local p=ps[i]
        if not p.rightHandPosition then pause(4,"TRACKING_PAUSE");return end
        if Duo.grace==0 then
            local at=localPos(p)
            if at.y< -3 or math.abs(at.x)>4 or at.z<1 or at.z>55 then fail(2);return end
            if (Duo.hunter-at):length()<.8 then fail(1);return end
        end
    end
    if Duo.grace>0 then return end
    if Duo.stage==4 then
        if within(localPos(ps[1]),Vec3.new(0,1,51),Vec3.new(3,2,2)) and within(localPos(ps[2]),Vec3.new(0,1,51),Vec3.new(3,2,2)) then
            Duo.phase=3;Duo.votes={0,0};changed("TEAM_CLEAR")
        else limited("WAIT_EXIT_PARTNER","both_enter_cyan_exit") end
        return
    end
    local call=caller()
    for i=1,2 do
        local p=ps[i]
        Duo.cooldowns[i]=math.max(0,Duo.cooldowns[i]-dt)
        local sample=samples[i] or {}
        local motion=sample.hand and p.rightHandPosition-sample.hand
        local swing=elapsed>0 and elapsed<=.1 and motion and motion:length()<=.8 and motion:length()/elapsed>2.4
        if elapsed>.1 or (motion and motion:length()>.8) then limited("MOTION_REJECT","slot="..i) end
        if swing and not sample.swing and Duo.cooldowns[i]==0 then
            local at=localPos(p)
            if i==call and (Vec3.new(at.x,1,at.z)-Vec3.new(0,1,checkpoint())):length()<=2 then
                Duo.cooldowns[i]=.8;hear(p,true)
            else limited("PULSE_REJECT",i~=call and "runner_role" or "stand_in_caller_ring") end
        end
        sample.hand=p.rightHandPosition;sample.swing=swing and true or false;samples[i]=sample
        if p.velocity and p.velocity:length()>1.8 then hear(p,false);limited("MOVEMENT_NOISE","slot="..i) end
    end
    local runner=ps[3-call]
    if touches(runner,object("EchoSwitch_"..Duo.stage).position) then
        if Duo.reveal>0 then
            log("SAFETY_ACTIVATED","runner="..runner.playerID.." caller="..ps[call].playerID)
            Duo.stage=Duo.stage+1;resetCheckpoint(Duo.stage==4 and "EXIT_UNLOCKED" or "ROLE_SWAP");return
        else limited("SWITCH_REJECT","ask_caller_for_pulse") end
    end
    if Duo.alert>0 then
        local delta=Duo.heard-Duo.hunter
        local nextPos=Duo.hunter+delta:getSafeNormal()*math.min(delta:length(),dt*1.15)
        local blocked=false
        for i=0,4 do if within(nextPos,object("SoundCover_"..i).position-origin,Vec3.new(1.35,2,1.35)) then blocked=true end end
        if not blocked then Duo.hunter=nextPos else limited("COVER_BLOCKED","hunter_stopped") end
    end
    if Duo.elapsed>18 then limited("PROGRESS_STALLED","caller_pulse_runner_touch_switch") end
    if Duo.elapsed>90 then fail(5) end
end
local function setText(name,text)
    local label=object(name)
    if label then label:setText(text) end
end
local function render()
    local i=slot(LocalPlayer.playerID)
    if Duo.phase==1 and i>0 and (appliedRound~=net.round or appliedSpawn~=Duo.spawn or appliedSlot~=i) then
        setPlayerPosition(origin+Vec3.new(i==1 and -.7 or .7,1.2,checkpoint()),false)
        log("CHECKPOINT_RESTORE","slot="..i.." stage="..Duo.stage)
    end
    appliedRound,appliedSpawn,appliedSlot=net.round,Duo.spawn,i
    object("Opponent").position=origin+Duo.hunter
    for n=0,4 do object("SoundCover_"..n):setVisibility(Duo.phase==1 and (Duo.reveal>0 or os.clock()<signalPulse)) end
    for n=1,3 do object("EchoSwitch_"..n):setVisibility(Duo.stage>n or (Duo.phase==1 and Duo.stage==n and Duo.reveal>0)) end
    for n=1,2 do
        local visible=Duo.phase==2 or Duo.phase==3 or Duo.phase==4
        local panel,label=object("EchoConsent_"..n),object("EchoConsentLabel_"..n)
        panel.position=consentPos(n);label.position=panel.position+Vec3.new(0,0,-.14)
        panel:setVisibility(visible);label:setVisibility(visible)
        label:setText("SLOT "..n.."\nTOUCH TO "..(Duo.phase==3 and "REPLAY" or "RESUME"))
    end
    local count=(Duo.ids[1]~=0 and 1 or 0)+(Duo.ids[2]~=0 and 1 or 0)
    local text
    if not net.ready then text="SYNCING TWO-PLAYER ROOM\nWAIT FOR PARTNER STATE\nPLEASE STAY IN THE MAP"
    elseif count<2 then text="SOLO + BOT OR TWO PLAYERS\nBOT JOINS IN ABOUT 1.5 SECONDS\nENTER THE MARKED START AREA"
    elseif Duo.phase==0 then text="YOUR SLOT: "..i.." | PARTNER READY\nBOTH ENTER GREEN START\nCALLER AND RUNNER WORK TOGETHER"
    elseif Duo.phase==2 then text="SLOT "..i.." | "..(Duo.reason==1 and "CAUGHT BY THE HUNTER" or
        (Duo.reason==2 and "LEFT THE SAFE PATH" or "SAFETY WINDOW TIMED OUT"))..
        "\nBOTH TOUCH YOUR RESUME PANELS\nOR RETURN TO GREEN START"
    elseif Duo.phase==3 then text="TEAM CLEAR | YOUR SLOT "..i.."\nBOTH TOUCH YOUR REPLAY PANELS\nTO START AGAIN"
    elseif Duo.phase==4 then text="SLOT "..i.." | "..(Duo.reason==4 and "HAND TRACKING LOST" or "PARTNER LOST - PAUSED").."\nRESTORE PARTNER AND HAND TRACKING\nBOTH TOUCH YOUR RESUME PANELS"
    elseif Duo.stage==4 then text="EXIT UNLOCKED\nBOTH ENTER THE CYAN EXIT\nWAIT FOR YOUR PARTNER"
    else text="STAGE "..Duo.stage.." | SLOT "..i.." "..(i==caller() and "CALLER" or "RUNNER").."\n"..
        (i==caller() and "SWING RIGHT HAND IN CYAN RING" or "WAIT FOR PULSE, TOUCH AMBER SWITCH").."\n"..
        (Duo.alert>0 and "HUNTER HEARD YOU - USE COVER" or "QUIET - KEEP YOUR PARTNER SAFE") end
    if companion.active then
        text="SOLO + BOT | "..(Duo.stage<4 and (i==caller() and "CALLER" or "RUNNER") or "EXIT").."\n"..companion.action.."\n"..(Duo.phase==1 and "WORK WITH YOUR BOT PARTNER" or "ENTER START OR TOUCH YOUR PANEL")
    end
    if text~=lastLabel then setText("EchoStatus",text);lastLabel=text end
    for n=1,2 do
        local role=Duo.stage<4 and (n==caller() and "CALLER" or "RUNNER") or "EXIT PARTNER"
        local task=Duo.stage==4 and "ENTER CYAN EXIT TOGETHER" or (n==caller() and "SWING RIGHT HAND IN CYAN RING" or "ASK FOR PULSE, THEN TOUCH SWITCH")
        local action=Duo.votes[n]>0 and "READY - WAIT FOR PARTNER" or "TOUCH YOUR PANEL TO RESUME"
        if Duo.phase==0 then action="ENTER MARKED START AREA"
        elseif Duo.phase==1 then action=Duo.stage==4 and "WAIT FOR YOUR PARTNER" or
            (n==caller() and "KEEP RUNNER IN PULSE WINDOW" or "WAIT FOR YOUR CALLER")
        elseif Duo.phase==3 then action="TOUCH YOUR PANEL TO REPLAY" end
        local roleText="SLOT "..n.." | "..role.."\n"..task.."\n"..action
        if n==1 and roleText~=lastRole1 then setText("EchoRole1",roleText);lastRole1=roleText end
        if n==2 and roleText~=lastRole2 then setText("EchoRole2",roleText);lastRole2=roleText end
    end
end
function onEvent(tag,data) net:onEvent(tag,data) end
function tick()
    local now=os.clock();local elapsed=lastClock and now-lastClock or 0;lastClock=now
    local dt=math.min(math.max(elapsed,0),.05)
    net:tick(dt)
    if not playerReady("EchoDuo") then appliedSlot=0;lastClock=nil;return end
    if not objectCheck(now) then return end
    origin=object("PortOrigin").position
    local swapped=companion:sync(net:players(),dt,origin)
    if swapped then
        samples={};botSpawn=-1;Duo.votes={0,0};Duo.ids={0,0}
        if Duo.phase==1 then pause(3,"BOT_HANDOVER") end
    end
    if net:isAuthority() then
        membership()
        if companion.active then
            if botSpawn~=Duo.spawn then
                local body=origin+Vec3.new(.7,1.2,checkpoint())
                companion:pose(body,body+Vec3.new(-.25,0,.2),body+Vec3.new(.25,0,.2),"WAIT FOR PLAYER")
                botSpawn=Duo.spawn
            end
            local humanSlot=slot(companion.human.playerID)
            local botSlot=slot(companion.actor.playerID)
            EchoBotDrive(companion,Duo.phase,Duo.stage,caller(),botSlot,Duo.reveal,Duo.votes[humanSlot] or 0,origin,dt,Duo.elapsed)
            if Duo.phase~=1 and companion:humanTracked() and humanSlot>0 and Duo.votes[humanSlot]>0 then
                local target=consentPos(botSlot)
                local body=target+Vec3.new(0,-.1,-.35)
                companion:pose(body,body+Vec3.new(-.25,0,.2),target,"TOUCHING MY CONSENT PANEL")
                if touches(companion.actor,target) then Duo.votes[botSlot]=5 end
            end
        end
        for i=1,2 do Duo.votes[i]=math.max(0,Duo.votes[i]-dt) end
        if Duo.phase==1 then simulate(dt,elapsed)
        elseif Duo.ids[1]~=0 and Duo.ids[2]~=0 and Duo.votes[1]>0 and Duo.votes[2]>0 then
            local a,b=player(Duo.ids[1]),player(Duo.ids[2])
            if a and b and a.rightHandPosition and b.rightHandPosition then
                if Duo.phase==3 then Duo.stage=1 end
                net:newRound();resetCheckpoint(Duo.phase==0 and "TEAM_START" or "TEAM_RESTART")
            end
        end
    end
    local i=slot(LocalPlayer.playerID)
    if net.ready and i>0 and Duo.phase~=1 and now>=nextIntent
        and (atEntry(LocalPlayer) or touches(LocalPlayer,consentPos(i))) then
        net:input(1,Duo.stage,Duo.spawn,0);nextIntent=now+.5
    end
    render()
    if net:isAuthority() and now>=nextPublish then net:publish(rows());nextPublish=now+.2 end
end
-- The map's actual label is EchoStatus. Stop after a partial failing tick.
local runTick=tick
local faulted=false
function tick()
    if faulted then return end
    local ok,message=pcall(runTick)
    if not ok then
        faulted=true
        log("RUNTIME_ERROR",tostring(message));log("RUN_STOPPED","save_log_and_rejoin_map")
        pcall(function() setText("EchoStatus","SCRIPT ERROR\nSAVE LOG AND REJOIN MAP\nYOUR PARTNER SHOULD ALSO REJOIN") end)
    end
end
reportBoot("EchoDuo")
