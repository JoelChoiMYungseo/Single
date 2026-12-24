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

-- Compose HandHit.txt, MultiplayerCommon.txt, then this independent two-person game.
build="1.6.0-bot-qa"
local s={phase=0,level=1,index=1,water=1,pressure=0,timer=0,duo={0,0},mask=0,
    paused=true,checkpoint=0,time=0,revision=0,dirt={1,1,1,1,1}}
local companion=SoloCompanion.new("HoseCleaner")
local net,origin
local inputs,objects={},{}
local lastClock,previousHand,presence,lastCheckpoint,lastRound
local spray,sendAge,publishAge,stallAge=0,0,0,0
local mapReady=false
local nextRequested=false
local lastSupply
local lastHudText
local ready={Vec3.new(-1.5,1.2,4),Vec3.new(1.5,1.2,4)}
local nextPads={Vec3.new(-1.2,1.2,50),Vec3.new(1.2,1.2,50)}
local function log(event,detail) trace("HoseCleaner",event,detail) end
local function limited(event,detail) traceLimited("HoseCleaner",event,detail,5) end
local function number(v,lo,hi) return type(v)=="number" and v==v and v>=lo and v<=hi end
local function integer(v,lo,hi) return number(v,lo,hi) and v%1==0 end
local function vector(v)
    local ok,x,y,z=pcall(function() return v.x,v.y,v.z end)
    return ok and number(x,-1e8,1e8) and number(y,-1e8,1e8) and number(z,-1e8,1e8)
end
local function object(name)
    if not objects[name] then objects[name]=GameObject.findGameObject(name) end
    return objects[name]
end
local function world(p) return origin+p end
local function player(id)
    local bot=companion:player(id); if bot then return bot end
    for _,p in ipairs(net:players()) do if p.playerID==id then return p end end
end
local function slot(p)
    for i=1,2 do if p and s.duo[i]==p.playerID then return i end end
end
local function within(p,c,h)
    return p and math.abs(p.x-c.x)<=h.x and math.abs(p.y-c.y)<=h.y and math.abs(p.z-c.z)<=h.z
end
local function body(p) return p and p.bodyPosition and p.bodyPosition-origin end
local function roles()
    local pump=(s.index+s.level)%2+1
    return pump,3-pump
end
local function rows()
    return {
        {1,Vec3.new(s.phase,s.level,s.index),Vec3.new(s.water,s.pressure,s.timer),Vec3.new(s.duo[1],s.duo[2],s.mask)},
        {2,Vec3.new(s.dirt[1],s.dirt[2],s.dirt[3]),Vec3.new(s.dirt[4],s.dirt[5],s.paused and 1 or 0),
            Vec3.new(s.checkpoint,s.time,s.revision)},
    }
end
local function changed(event,detail)
    s.revision=s.revision+1
    publishAge=1
    if event then log(event,detail) end
end
local function clearInputs()
    inputs={}; spray=0; previousHand=nil; lastSupply=nil
end
local function apply(data)
    local a,b=data[1],data[2]
    if not a or not b then return false end
    for _,v in ipairs({a[1],a[2],a[3],b[1],b[2],b[3]}) do if not vector(v) then return false end end
    local phase,level,index=a[1].x,a[1].y,a[1].z
    local dirt={b[1].x,b[1].y,b[1].z,b[2].x,b[2].y}
    if not integer(phase,0,3) or not integer(level,1,3) or not integer(index,1,6) or
        not number(a[2].x,0,1) or not number(a[2].y,0,1) or not number(a[2].z,0,3) or
        not integer(a[3].x,0,1e7) or not integer(a[3].y,0,1e7) or
        (a[3].x~=0 and a[3].x==a[3].y) or not integer(a[3].z,0,3) or
        not integer(b[2].z,0,1) or not integer(b[3].x,0,1e8) or
        not number(b[3].y,0,1e8) or not integer(b[3].z,0,1e8) then return false end
    for i=1,5 do
        if not number(dirt[i],0,1) or (i<index and dirt[i]~=0) or (i>index and dirt[i]~=1) then return false end
    end
    if phase==2 and index~=6 then return false end
    s={phase=phase,level=level,index=index,water=a[2].x,pressure=a[2].y,timer=a[2].z,
        duo={a[3].x,a[3].y},mask=a[3].z,paused=b[2].z==1,checkpoint=b[3].x,
        time=b[3].y,revision=b[3].z,dirt=dirt}
    clearInputs()
    return true
end
local function resetCheckpoint(reason,newLevel)
    net:newRound()
    if newLevel then s.index=1; s.dirt={1,1,1,1,1}; s.time=0 end
    if s.index<=5 then s.dirt[s.index]=1 end
    s.phase=1; s.water=1; s.pressure=0; s.timer=0; s.mask=0
    s.checkpoint=s.checkpoint+1
    clearInputs(); stallAge=0
    changed("CHECKPOINT_RECOVER",reason.." plate="..s.index.." round="..net.round)
end
local function atReady(p,i) return within(body(p),ready[i],Vec3.new(1.2,2,1.5)) end
local function onInput(p,code,a,b,generation)
    local i=slot(p)
    if not mapReady or not i or s.paused or generation~=net.round then limited("INPUT_REJECT","membership_pause_or_generation"); return end
    if code==1 and s.phase==0 and atReady(p,i) then
        local bit=i==1 and 1 or 2
        if s.mask%(bit*2)<bit then s.mask=s.mask+bit; changed("PLAYER_READY","slot="..i) end
        if s.mask==3 and atReady(player(s.duo[1]),1) and atReady(player(s.duo[2]),2) then
            resetCheckpoint("TEAM_START",true)
        end
    elseif code==3 and s.phase==2 then
        local center=world(nextPads[i])
        local left,right=p.leftHandPosition,p.rightHandPosition
        if not ((left and (left-center):length()<=1.2) or (right and (right-center):length()<=1.2)) then
            limited("INPUT_REJECT","swipe_your_green_panel"); return
        end
        local bit=i==1 and 1 or 2
        if s.mask%(bit*2)<bit then s.mask=s.mask+bit; changed("NEXT_READY","slot="..i) end
        if s.mask==3 then
            local replay=s.level==3
            s.level=s.level%3+1
            resetCheckpoint(replay and "TEAM_REPLAY" or "NEXT_LEVEL",true)
        end
    elseif code==2 and s.phase==1 and integer(a,0,1) and integer(b,0,3) then
        inputs[i]={active=a,tracking=b,expires=os.clock()+.9}
    else limited("INPUT_REJECT","phase_or_payload") end
end
net=PortNet.new({tag="HoseCleanerDuo",log=function(event,detail) limited(event,detail) end,
    onInput=onInput,onSnapshot=apply,
    onAuthority=function(localOwner,old)
        clearInputs(); presence=nil
        log("AUTHORITY_CHANGED","local="..tostring(localOwner).." previous="..tostring(old))
    end,
    onRoster=function(list) log("ROSTER_CHANGED","count="..#list) end,
})
local function refreshParty()
    local replacement=false
    for i=1,2 do
        if not player(s.duo[i]) then
            for _,p in ipairs(companion:participants(net:players())) do
                if p.playerID~=s.duo[3-i] then
                    if s.duo[i]~=p.playerID then
                        replacement=replacement or s.duo[i]~=0
                        s.duo[i]=p.playerID; s.mask=0; clearInputs()
                        changed("SLOT_JOIN","slot="..i.." player="..p.playerID)
                    end
                    break
                end
            end
        end
    end
    local together=player(s.duo[1])~=nil and player(s.duo[2])~=nil and s.duo[1]~=s.duo[2]
    if presence~=together then
        local wasPaused=s.paused
        s.paused=not together
        clearInputs(); s.mask=0
        changed(together and "PARTNER_READY" or "PARTNER_WAIT","plate="..s.index)
        if together and wasPaused and s.phase>0 then resetCheckpoint("partner_return",false) end
        presence=together
    elseif together and replacement and s.phase>0 then
        resetCheckpoint("partner_replaced",false)
    end
end
local function trackedInput(i)
    local input=inputs[i]
    return input and input.expires>=os.clock() and input or nil
end
local function pumping(i)
    local p=player(s.duo[i]); local input=trackedInput(i)
    local marker=object("HosePump_"..(s.index-1))
    if not p or not marker or not input or not p.bodyPosition or (p.bodyPosition-marker.position):length()>1.8 then return false end
    local left=input.tracking>=2 and p.leftHandPosition
    local right=input.tracking%2==1 and p.rightHandPosition
    return (left and (left-marker.position):length()<=.55) or (right and (right-marker.position):length()<=.55) or false
end
local function aim(p)
    if not p or not p.rightHandPosition or not p.rightHandRotation then return nil end
    local hit=rayCast(p.rightHandPosition,Vec3.rotate(Vec3.new(0,0,1),p.rightHandRotation))
    if not hit or not hit.object or hit.player~=nil or not number(hit.distance,0,8) then return nil end
    local plate=object("DirtTarget_"..(s.index-1))
    if not plate or not within(hit.point,plate.position,Vec3.new(1.02,1.02,.22)) then return nil end
    return hit
end
local function simulate(dt)
    if s.paused or s.phase==0 or s.phase==2 then return end
    if s.phase==3 then
        s.timer=math.max(0,s.timer-dt)
        if s.timer==0 then resetCheckpoint("fall_retry",false) end
        return
    end
    s.time=s.time+dt; stallAge=stallAge+dt
    for i=1,2 do
        local p=body(player(s.duo[i]))
        if p and (p.y< -3 or math.abs(p.x)>4 or p.z<1 or p.z>55) then
            s.phase=3; s.timer=1; clearInputs()
            changed("TEAM_FAIL","fall slot="..i.." checkpoint="..s.index); return
        end
    end
    if s.index==6 then
        if within(body(player(s.duo[1])),Vec3.new(0,1,51),Vec3.new(3,2,2)) and
            within(body(player(s.duo[2])),Vec3.new(0,1,51),Vec3.new(3,2,2)) then
            s.phase=2; s.mask=0; changed("TEAM_CLEAR","level="..s.level)
        end
        return
    end
    local pump,cleaner=roles()
    local supply=pumping(pump)
    if lastSupply~=supply then lastSupply=supply; log(supply and "PUMP_ON" or "PUMP_OFF","slot="..pump.." plate="..s.index) end
    s.pressure=math.max(0,math.min(1,s.pressure+(supply and 1.5 or -2)*dt))
    local input=trackedInput(cleaner)
    local p=player(s.duo[cleaner])
    local spraying=input and input.active==1 and input.tracking%2==1 and p and p.rightHandPosition and p.rightHandRotation
    if supply and spraying and s.pressure>=.25 and s.water>0 then
        local spent=math.min(dt,s.water/.15)
        s.water=math.max(0,s.water-spent*.15)
        local hit=aim(p)
        if hit then
            s.dirt[s.index]=math.max(0,s.dirt[s.index]-spent/(1+s.level*.6))
            stallAge=0
            if s.dirt[s.index]==0 then
                local completed=s.index
                s.index=s.index+1
                net:newRound(); clearInputs(); s.pressure=0
                changed("PLATE_TEAM_CLEAN","plate="..completed.." pump="..pump.." sprayer="..cleaner)
                log("ROLE_SWAP","next="..s.index)
            end
        else limited("SPRAY_REJECT","aim_at_current_brown_plate_within_8m") end
    elseif supply and not spraying then s.water=math.min(1,s.water+dt*.5)
    elseif spraying then limited("SPRAY_REJECT",s.water==0 and "pump_and_pause_to_refill" or "partner_must_hold_pump") end
    if stallAge>15 then limited("PROGRESS_STALLED","plate="..s.index.." pressure="..s.pressure.." water="..s.water) end
end
local function checkMap()
    local names={"PortOrigin","HoseCleanerStatus","HoseReady_1","HoseReady_2","HoseNext_1","HoseNext_2",
        "HoseNextLabel_1","HoseNextLabel_2","AimMarker"}
    for i=0,4 do
        names[#names+1]="DirtTarget_"..i; names[#names+1]="HosePump_"..i; names[#names+1]="HoseStationStatus_"..i
    end
    for _,name in ipairs(names) do
        if not object(name) then limited("OBJECT_MISSING",name); return false,name end
    end
    return true
end
local function localInputs(dt,elapsed)
    local i=slot(LocalPlayer)
    if not net.ready or not i or s.paused or not mapReady then previousHand=nil; spray=0; return end
    local hand=LocalPlayer.rightHandPosition
    local motion=elapsed>0 and elapsed<=.1 and hand and previousHand and (hand-previousHand):length()<=.9
    if hand and previousHand and (hand-previousHand):length()>.9 then limited("INPUT_REJECT","hand_jump_discarded") end
    if elapsed>.1 then limited("INPUT_REJECT","frame_gap_discarded") end
    spray=math.max(0,spray-dt)
    if not motion or not LocalPlayer.rightHandRotation then spray=0 end
    if motion and (hand-previousHand):length()/elapsed>1.1 then spray=.65 end
    previousHand=hand
    sendAge=sendAge+dt
    if s.phase==2 and handHitsPanel(world(nextPads[i])) then nextRequested=true; net:input(3,0,0,net.round) end
    if sendAge<.3 then return end
    sendAge=0
    if s.phase==2 and nextRequested then net:input(3,0,0,net.round)
    elseif s.phase==0 and atReady(LocalPlayer,i) then net:input(1,0,0,net.round)
    elseif s.phase==1 then
        local _,cleaner=roles()
        local mask=(LocalPlayer.leftHandPosition and 2 or 0)+(hand and LocalPlayer.rightHandRotation and 1 or 0)
        net:input(2,i==cleaner and spray>0 and 1 or 0,mask,net.round)
    end
end
local function render(missing)
    local i=slot(LocalPlayer)
    local text="CONNECTING TEAM\nWAIT FOR STATE RECOVERY"
    if not mapReady then text="MAP OBJECT MISSING\n"..tostring(missing).."\nREJOIN OR REBUILD MAP"
    elseif net.ready then
        if not i then text="TWO PLAYER TEAM IS FULL"
        elseif s.paused then text="SOLO BOT JOINS AFTER A SHORT WAIT\nOR INVITE YOUR REAL PARTNER"
        elseif s.phase==0 then text="SOLO + BOT OR TWO PLAYERS\nENTER YOUR COLORED READY ZONE\nSWAP JOBS AFTER EACH CLEAN PLATE"
        elseif s.phase==3 then text="TEAM RETRY - CHECKPOINT SAVED\nRETURNING BOTH TO CURRENT PLATE"
        elseif s.phase==2 then text="TEAM CLEAR - BOTH SWIPE PANELS\nSWIPE YOUR GREEN PANEL TO CONTINUE"
        elseif s.index==6 then text="ALL FIVE PLATES CLEAN\nBOTH ENTER THE GREEN EXIT"
        else
            local pump=roles()
            text="L"..s.level.." PLATE "..s.index.."/5 | WATER "..math.floor(s.water*100).."%\n"..
                (i==pump and "YOU PUMP - HOLD THE HANDPRINT\nPARTNER SPRAYS - KEEP SUPPLY ON" or
                    "YOU SPRAY - SWEEP RIGHT HAND\nPARTNER PUMPS - PAUSE TO REFILL")
            if i~=pump and s.pressure<.25 then
                text="YOU SPRAY - SUPPLY IS OFF\nPARTNER MUST HOLD THE PUMP GRIP\nTHEN SWEEP AT THE BROWN PLATE"
            elseif s.water<.08 then
                text=i==pump and "YOU PUMP - KEEP HOLDING THE GRIP\nPARTNER MUST REST THE SPRAY HAND\nWAIT FOR THE WATER TO REFILL" or
                    "YOU SPRAY - STOP MOVING YOUR HAND\nPARTNER KEEPS HOLDING THE PUMP\nWAIT FOR THE WATER TO REFILL"
            end
        end
    end
    if lastHudText~=text then
        local label=object("HoseCleanerStatus"); if label then label:setText(text) end
        for j=0,4 do local station=object("HoseStationStatus_"..j); if station then station:setText(text) end end
        lastHudText=text
    end
    for j=1,5 do
        local plate=object("DirtTarget_"..(j-1))
        if plate then plate:setColor(Vec3.new(.2+.2*s.dirt[j],.8-.58*s.dirt[j],.7-.6*s.dirt[j])) end
        local pump=object("HosePump_"..(j-1))
        if pump then pump:setVisibility(s.phase==1 and j==s.index and not s.paused) end
    end
    for j=1,2 do
        local panel,label=object("HoseNext_"..j),object("HoseNextLabel_"..j)
        local visible=s.phase==2 and not s.paused
        if panel then panel:setVisibility(visible) end
        if label then label:setVisibility(visible); label:setText(s.level<3 and "SWIPE FOR\nNEXT AREA" or "SWIPE TO\nREPLAY") end
    end
    local marker=object("AimMarker")
    if marker then
        local _,cleaner=roles()
        local hit=s.phase==1 and not s.paused and s.index<=5 and i==cleaner and spray>0 and aim(LocalPlayer)
        marker:setVisibility(hit~=nil and hit~=false); if hit then marker.position=hit.point end
    end
end
local function botUpdate(dt)
    if not companion.active or not net:isAuthority() or not mapReady then return end
    local bot=companion.actor
    local botSlot=slot(bot)
    local humanSlot=slot(companion.human)
    if not botSlot or not humanSlot then return end
    if not companion:humanTracked() then
        inputs[botSlot]=nil
        companion:status("PARTNER","WAIT FOR HAND TRACKING")
        companion:log("BOT_WAIT_HUMAN","tracking",5)
        return
    end
    local humanBit=humanSlot==1 and 1 or 2
    if s.phase==0 then
        companion:pose(world(ready[botSlot]),world(ready[botSlot])+Vec3.new(-.2,0,.2),world(ready[botSlot])+Vec3.new(.2,0,.2),"WAIT FOR YOUR READY ZONE")
        if s.mask%(humanBit*2)>=humanBit then onInput(bot,1,0,0,net.round) end
    elseif s.phase==2 then
        local center=world(nextPads[botSlot])
        companion:pose(center,center+Vec3.new(-.2,0,0),center,"WAIT FOR YOUR PANEL SWIPE")
        if s.mask%(humanBit*2)>=humanBit then onInput(bot,3,0,0,net.round) end
    elseif s.phase==1 and s.index==6 then
        companion:status("EXIT PARTNER","WAIT FOR YOU AT GREEN EXIT")
        if within(body(companion.human),Vec3.new(0,1,51),Vec3.new(3,2,2)) then
            companion:move(world(Vec3.new(0,1.2,51)),Vec3.new(-.2,0,.2),Vec3.new(.2,0,.2),dt,6,"JOINING YOU AT EXIT")
        end
    elseif s.phase==1 then
        local pump,cleaner=roles()
        if botSlot==pump then
            local point=object("HosePump_"..(s.index-1)).position
            companion:status("BOT PUMPS / YOU SPRAY","MOVING TO PUMP")
            local arrived=companion:move(point+Vec3.new(0,0,-.5),Vec3.new(-.1,0,.5),Vec3.new(0,0,.5),dt,6,"HOLDING PUMP FOR YOUR SPRAY")
            onInput(bot,2,0,arrived and 3 or 0,net.round)
        else
            local target=object("DirtTarget_"..(s.index-1)).position
            companion:status("BOT SPRAYS / YOU PUMP","WAIT FOR YOUR PUMP HAND")
            local arrived=companion:move(target+Vec3.new(0,0,-3),Vec3.new(-.2,0,1),Vec3.new(0,0,1),dt,6,"AIMING AT THE DIRTY PLATE")
            bot.rightHandRotation=Quat.fromDirection(Vec3.new(0,0,1))
            onInput(bot,2,arrived and pumping(pump) and 1 or 0,arrived and 3 or 0,net.round)
        end
    end
end
function onEvent(tag,data) return net:onEvent(tag,data) end
function tick()
    local now=os.clock(); local elapsed=lastClock and now-lastClock or 0; lastClock=now
    local dt=math.min(.05,math.max(0,elapsed))
    playerReady("HoseCleaner")
    if not origin then local marker=object("PortOrigin"); origin=marker and marker.position end
    net:tick(dt)
    if not origin or not LocalPlayer or not LocalPlayer.bodyPosition or LocalPlayer.isInVStump then clearInputs(); return end
    local modeChanged=companion:sync(net:players(),dt,origin)
    if modeChanged then
        clearInputs(); presence=nil; clearHandHit(); nextRequested=false
        if net:isAuthority() and s.phase>0 then resetCheckpoint("companion_handover",false) end
    end
    local missing
    mapReady,missing=checkMap()
    if net:isAuthority() and mapReady then
        refreshParty(); botUpdate(dt); simulate(dt)
        publishAge=publishAge+dt
        if publishAge>=.3 then publishAge=0; net:publish(rows()) end
    end
    local i=slot(LocalPlayer)
    if net.ready and i and s.phase>0 and s.checkpoint~=lastCheckpoint then
        local z=s.index<=5 and 9+(s.index-1)*8 or 48
        setPlayerPosition(world(Vec3.new(i==1 and -.8 or .8,1.2,z)),false)
        lastCheckpoint=s.checkpoint; clearHandHit(); previousHand=nil
        log("LOCAL_CHECKPOINT","plate="..s.index)
    end
    if lastRound~=net.round then lastRound=net.round; previousHand=nil; spray=0; nextRequested=false; clearHandHit() end
    localInputs(dt,elapsed); render(missing); companion:render()
end
installDiagnostics("HoseCleaner",function()
    return "duo phase="..s.phase.." level="..s.level.." plate="..s.index.." paused="..tostring(s.paused).." round="..net.round
end)
reportBoot("HoseCleaner")
