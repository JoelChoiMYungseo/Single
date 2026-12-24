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

-- Two-role cooperative delivery. Compose HandHit + MultiplayerCommon + this file.
build="2.1.0-bot-qa"
local companion=SoloCompanion.new("Cart")
local botToken=-1
local botTimer=0
local Coop={phase=0,stage=1,left=75,open=0,ready1=0,ready2=0,token=0,revision=0,done=0,id1=0,id2=0,replay1=0,replay2=0,passed=0,round=0}
local net,origin,lastClock,lastPublished,lastInput,lastProgress
local placedToken=-1
local objects={}
local previousLeft,previousRight
local dirty=true
local required={"PortOrigin","CartCoopStatus","CartCoopRole_1","CartCoopRole_2","CartCoopCargo"}
for i=1,2 do
 table.insert(required,"CartCoopReady_"..i)
 table.insert(required,"CartCoopReplay_"..i)
 table.insert(required,"CartCoopReadyLabel_"..i)
 table.insert(required,"CartCoopReplayLabel_"..i)
end
for i=1,3 do table.insert(required,"CartCoopSwitch_"..i); table.insert(required,"CartCoopBarrier_"..i) end
local function log(event,detail) trace("Cart",event,detail) end
local function finite(n) return type(n)=="number" and n==n and math.abs(n)<1e7 end
local function integer(n,a,b) return finite(n) and n%1==0 and n>=a and n<=b end
local function vector(v)
 local ok,x,y,z=pcall(function() return v.x,v.y,v.z end)
 return ok and finite(x) and finite(y) and finite(z)
end
local function changed(event,detail)
 Coop.revision=Coop.revision+1; dirty=true; lastProgress=os.clock(); log(event,detail)
end
local function driverSlot() return Coop.stage%2==1 and 1 or 2 end
local function playerFor(id)
 if companion:isBot(id) then return companion:player(id) end
 for _,p in ipairs(Players or {}) do if p.playerID==id and not p.isInVStump then return p end end
 if LocalPlayer and LocalPlayer.playerID==id and not LocalPlayer.isInVStump then return LocalPlayer end
end
local function slotFor(id)
 if Coop.id1==id then return 1 end
 if Coop.id2==id then return 2 end
 return 0
end
local function surface(z) return 5-(z-35)*.13165 end
local function gate(index)
 local z=index*20
 return Vec3.new(index%2==1 and -1.4 or 1.4,surface(z),z)
end
local function spawn(slot)
 if slot==driverSlot() then
  local z=Coop.stage==1 and 6 or (Coop.stage-1)*20+4
  return Vec3.new(0,surface(z),z)
 end
 local z=Coop.stage*20-4.5
 return Vec3.new(5.2,surface(z),z)
end
local function inside(p,c,h)
 return p and math.abs(p.x-c.x)<=h.x and math.abs(p.y-c.y)<=h.y and math.abs(p.z-c.z)<=h.z
end
local function prepare(reason)
 Coop.phase=1; Coop.open=0; Coop.left=75; Coop.ready1=0; Coop.ready2=0
 Coop.passed=0; Coop.replay1=0; Coop.replay2=0
 Coop.token=Coop.token+1
 changed("CHECKPOINT_RECOVER",reason.." stage="..Coop.stage)
end
local function rows()
 return {{1,Vec3.new(Coop.phase,Coop.stage,Coop.left),Vec3.new(Coop.open,Coop.ready1,Coop.ready2),Vec3.new(Coop.token,Coop.revision,Coop.done)},
  {2,Vec3.new(Coop.id1,Coop.id2,Coop.replay1),Vec3.new(Coop.replay2,Coop.passed,0),0}}
end
local function apply(rows,round)
 local a,b=rows[1],rows[2]
 if not a or not b or not vector(a[1]) or not vector(a[2]) or not vector(a[3]) or not vector(b[1]) or not vector(b[2]) then return false end
 local state,progress,meta,ids,replay=a[1],a[2],a[3],b[1],b[2]
 if not integer(state.x,0,5) or not integer(state.y,1,3) or state.z<0 or state.z>75 or progress.x<0 or progress.x>12 or
  not integer(progress.y,0,1) or not integer(progress.z,0,1) or not integer(meta.x,0,1e6) or not integer(meta.y,0,1e6) or not integer(meta.z,0,3) or
  not integer(ids.x,0,1e7) or not integer(ids.y,0,1e7) or not integer(ids.z,0,1) or not integer(replay.x,0,1) or not integer(replay.y,0,1) then return false end
 if ids.x~=0 and ids.x==ids.y then return false end
 if round==Coop.round and meta.y<Coop.revision then return false end
 Coop.phase=state.x; Coop.stage=state.y; Coop.left=state.z
 Coop.open=progress.x; Coop.ready1=progress.y; Coop.ready2=progress.z
 Coop.token=meta.x; Coop.revision=meta.y; Coop.done=meta.z
 Coop.id1=ids.x; Coop.id2=ids.y; Coop.replay1=ids.z; Coop.replay2=replay.x; Coop.passed=replay.y; Coop.round=round
 return true
end
local function nearPanel(player,panel)
 if not player.bodyPosition or (player.bodyPosition-panel):length()>3 then return false end
 local left,right=player.leftHandPosition,player.rightHandPosition
 return left and (left-panel):length()<.9 or right and (right-panel):length()<.9
end
local function teamFail(reason)
 Coop.phase=5; Coop.left=2; Coop.open=0; Coop.token=Coop.token+1
 changed("TEAM_FAIL",reason.." restore_checkpoint="..(Coop.stage-1))
end
local function reject(reason) traceLimited("Cart","INPUT_REJECT",reason,5) end
local function input(player,code,stage,token,unused)
 if not net:isAuthority() or not origin or not player.bodyPosition or player.isInVStump then return end
 local slot=slotFor(player.playerID)
 if code==1 and (Coop.phase==0 or Coop.phase==4) and slot==0 then
  if not inside(player.bodyPosition-origin,Vec3.new(0,1.2,4),Vec3.new(3,2.1,2)) then reject("join_requires_green_entry"); return end
  if Coop.id1~=0 and Coop.id2~=0 then reject("two_slots_full"); return end
  if Coop.round==0 then Coop.round=net:newRound() end
  if Coop.id1==0 then Coop.id1=player.playerID else Coop.id2=player.playerID end
  changed("PARTNER_JOIN","player="..player.playerID)
  return
 end
 if slot==0 or stage~=Coop.stage or token~=Coop.token then reject("wrong_slot_stage_or_checkpoint"); return end
 if code==5 and Coop.phase==2 then
  teamFail("partner_reported_boundary")
 elseif code==2 and Coop.phase==1 then
  local center=origin+spawn(slot)+Vec3.new(0,.2,1)
  if not nearPanel(player,center) then reject("ready_requires_visible_panel_contact"); return end
  if slot==1 then Coop.ready1=1 else Coop.ready2=1 end
  changed("ROLE_READY","slot="..slot)
 elseif code==3 and Coop.phase==2 then
  if slot==driverSlot() then reject("only_path_partner_opens_route"); return end
  local panel=objects["CartCoopSwitch_"..Coop.stage].position
  if not nearPanel(player,panel) then reject("switch_requires_front_panel_contact"); return end
  Coop.open=12
  changed("ROUTE_OPEN","partner="..player.playerID.." stage="..Coop.stage)
 elseif code==4 and Coop.phase==3 then
  if not nearPanel(player,objects["CartCoopReplay_"..slot].position) then reject("replay_requires_panel_contact"); return end
  if slot==1 then Coop.replay1=1 else Coop.replay2=1 end
  changed("REPLAY_READY","slot="..slot)
 else reject("action_wrong_phase") end
end
local function botStep(dt)
 if not companion.active or not net:isAuthority() then return end
 local actor=companion.actor
 local slot=slotFor(actor.playerID)
 if slot==0 then
  if Coop.phase==0 or Coop.phase==4 then
   local at=origin+Vec3.new(0,1.2,3)
   companion:pose(at,at,at,"JOIN CHECKPOINT")
   input(actor,1,Coop.stage,Coop.token,0)
  end
  return
 end
 if botToken~=Coop.token then
  botToken=Coop.token; botTimer=0
  local at=origin+(Coop.phase==3 and Vec3.new(slot==1 and -1.6 or 1.6,1.2,68.5) or spawn(slot))
  companion:pose(at,at+Vec3.new(-.25,0,.2),at+Vec3.new(.25,0,.2),"CHECKPOINT RECOVER")
 end
 if not companion:humanTracked() then
  companion:status(nil,"WAIT FOR HAND TRACKING")
  companion:log("BOT_WAIT_HUMAN","tracking",8)
  return
 end
 botTimer=botTimer+dt
 local humanSlot=slot==1 and 2 or 1
 if Coop.phase==1 then
  local humanReady=humanSlot==1 and Coop.ready1==1 or humanSlot==2 and Coop.ready2==1
  if not humanReady then companion:status("PRACTICE PARTNER","WAIT FOR YOUR READY SWIPE"); return end
  local panel=origin+spawn(slot)+Vec3.new(0,.2,1)
  companion:pose(origin+spawn(slot),panel+Vec3.new(-.3,0,0),panel,"READY PANEL CONTACT")
  if (slot==1 and Coop.ready1==0 or slot==2 and Coop.ready2==0) then input(actor,2,Coop.stage,Coop.token,0) end
 elseif Coop.phase==2 then
  if slot==driverSlot() then
   companion:status("PRACTICE PATH DRIVER","WAIT FOR YOUR ROUTE SWITCH")
   if Coop.open<=0 and Coop.passed==0 then return end
   local target=Coop.passed==1 and Vec3.new(0,1.2,68.5) or gate(Coop.stage)
   companion:move(origin+target,nil,nil,dt,4,"FOLLOW MARKED PRACTICE PATH")
  else
   companion:status("FRONT ROUTE OPENER","WAIT FOR YOUR DRIVE")
   local human=companion.human
   if Coop.passed==1 then
    companion:move(origin+Vec3.new(5.2,1.2,68.5),nil,nil,dt,4,"WALK TO SIDE FINISH DOCK")
   elseif (human.bodyPosition-(origin+spawn(humanSlot))):length()>.5 then
    local panel=objects["CartCoopSwitch_"..Coop.stage].position
    local target=panel-Vec3.new(0,.2,1)
    if companion:move(target,nil,Vec3.new(0,.2,1),dt,3,"APPROACH FRONT SWITCH") and Coop.open<2 and botTimer>.5 then
     input(actor,3,Coop.stage,Coop.token,0); botTimer=0
    end
   end
  end
 elseif Coop.phase==3 then
  local humanReplay=humanSlot==1 and Coop.replay1==1 or humanSlot==2 and Coop.replay2==1
  companion:status("PRACTICE PARTNER","WAIT FOR YOUR REPLAY SWIPE")
  if humanReplay then
   local panel=objects["CartCoopReplay_"..slot].position
   companion:pose(panel-Vec3.new(0,0,1),panel,panel,"REPLAY PANEL CONTACT")
   input(actor,4,Coop.stage,Coop.token,0)
  end
 end
 companion:render()
end
net=PortNet.new({tag="CartCoopNet",onInput=input,onSnapshot=apply,
 onAuthority=function(localOwner,old) dirty=true; log("AUTHORITY","local="..tostring(localOwner).." old="..tostring(old)) end,
 onRoster=function(players) log("ROSTER","count="..#players) end,log=log})
local function simulate(dt)
 local p1,p2=playerFor(Coop.id1),playerFor(Coop.id2)
 local missing=(Coop.id1~=0 and not p1) or (Coop.id2~=0 and not p2)
 if missing then
  if not p1 then Coop.id1=0 end
  if not p2 then Coop.id2=0 end
  Coop.phase=4; Coop.open=0; Coop.ready1=0; Coop.ready2=0; Coop.token=Coop.token+1
  changed("PARTNER_LEFT","pause and restore checkpoint stage="..Coop.stage)
  return
 end
 if not p1 or not p2 then return end
 if not p1.bodyPosition or not p2.bodyPosition then
  if Coop.phase~=4 then Coop.phase=4; Coop.open=0; changed("TRACKING_PAUSE","body pose unavailable") end
  return
 end
 if Coop.phase==0 or Coop.phase==4 then prepare("both_partners_present"); return end
 if Coop.phase==1 then
  if Coop.ready1==1 and Coop.ready2==1 then Coop.phase=2; changed("START","stage="..Coop.stage.." driver_slot="..driverSlot()) end
  return
 end
 if Coop.phase==5 then
  Coop.left=math.max(0,Coop.left-dt)
  if Coop.left<=0 then prepare("team_failure_retry") end
  return
 end
 if Coop.phase==3 then
  if Coop.replay1==1 and Coop.replay2==1 then
   Coop.round=net:newRound(); Coop.stage=1; Coop.done=0; Coop.replay1=0; Coop.replay2=0
   prepare("both_players_replay"); changed("RESTART","new_round="..Coop.round)
  end
  return
 end
 Coop.left=math.max(0,Coop.left-dt)
 Coop.open=math.max(0,Coop.open-dt)
 local driver=driverSlot()==1 and p1 or p2
 local partner=driverSlot()==1 and p2 or p1
 local body=driver.bodyPosition-origin
 local operator=partner.bodyPosition-origin
 local failure=Coop.left<=0 and "timer_expired" or
  (body.y< -3 or math.abs(body.x)>3 or body.z<1 or body.z>75) and "cargo_left_track" or
  (operator.y< -3 or math.abs(operator.x)>8 or operator.z<1 or operator.z>75) and "partner_fell"
 if failure then
  teamFail(failure)
  return
 end
 if body.z>=Coop.stage*20 and inside(body,gate(Coop.stage),Vec3.new(1.5,2,1)) then
  if Coop.open<=0 and Coop.passed==0 then traceLimited("Cart","GATE_BLOCKED","partner must swipe front switch",5); return end
  if Coop.stage<3 then
   Coop.done=Coop.stage
   changed("JOINT_CHECKPOINT","stage="..Coop.stage.." driver="..driver.playerID.." opener="..partner.playerID)
   Coop.stage=Coop.stage+1; prepare("roles_swap"); changed("ROLE_SWAP","driver_slot="..driverSlot())
  elseif Coop.passed==0 then
   Coop.passed=1; changed("FINAL_GATE","both partners must reach finish dock")
  end
 end
 if Coop.stage==3 and Coop.passed==1 and inside(body,Vec3.new(0,1,68.5),Vec3.new(4,2,3)) and
  inside(operator,Vec3.new(5.2,1,68.5),Vec3.new(1.2,2,3)) then
  Coop.done=3; Coop.phase=3; Coop.open=0; Coop.token=Coop.token+1
  changed("COOP_CLEAR","both roles delivered cargo to finish dock")
 end
end
local function render()
 local slot=slotFor(LocalPlayer.playerID)
 if slot~=0 and placedToken~=Coop.token and Coop.phase~=0 then
  local target=Coop.phase==3 and Vec3.new(slot==1 and -1.6 or 1.6,1.2,68.5) or spawn(slot)
  setPlayerPosition(origin+target,false)
  placedToken=Coop.token
  clearHandHit(); previousLeft=nil; previousRight=nil
  log("CHECKPOINT_PLACED","slot="..slot.." stage="..Coop.stage)
 end
 for i=1,2 do
  local ready=objects["CartCoopReady_"..i]
  ready.position=origin+spawn(i)+Vec3.new(0,.2,1)
  ready:setVisibility(Coop.phase==1); ready:setCollision(false)
  local readyLabel=objects["CartCoopReadyLabel_"..i]
  if readyLabel then readyLabel.position=ready.position+Vec3.new(0,0,-.09); readyLabel:setVisibility(Coop.phase==1) end
  local replayLabel=objects["CartCoopReplayLabel_"..i]
  if replayLabel then replayLabel:setVisibility(Coop.phase==3) end
  objects["CartCoopReplay_"..i]:setVisibility(Coop.phase==3)
  objects["CartCoopReplay_"..i]:setCollision(false)
 end
 for i=1,3 do
  local open=i<Coop.stage or i==Coop.stage and Coop.phase==2 and Coop.open>0
  objects["CartCoopBarrier_"..i]:setVisibility(not open)
  objects["CartCoopBarrier_"..i]:setCollision(not open)
  objects["CartCoopSwitch_"..i]:setColor(i==Coop.stage and Vec3.new(.1,.9,.5) or Vec3.new(.3,.3,.3))
 end
 local driverID=driverSlot()==1 and Coop.id1 or Coop.id2
 local driver=playerFor(driverID)
 local cargo=objects.CartCoopCargo
 cargo:setVisibility(Coop.id1~=0 and Coop.id2~=0)
 if driver and driver.bodyPosition then cargo.position=driver.bodyPosition+Vec3.new(0,0,-.7) end
 local text
 if Coop.phase==0 or Coop.phase==4 then text="SOLO + BOT OR TWO PLAYERS\nENTER THE MARKED START AREA\nBOT JOINS AFTER 1.5 SECONDS"
 elseif Coop.phase==1 then text="CHECKPOINT "..Coop.done.." - ROLES SET\nBOTH SWIPE YOUR READY PANELS\nDRIVER TAKES OFFICIAL BOARD"
 elseif Coop.phase==2 then text="STAGE "..Coop.stage.."  TIME "..math.ceil(Coop.left).."s\nDRIVER: PASS THE OPEN GATE\nPARTNER: SWIPE FRONT SWITCH"
 elseif Coop.phase==5 then text="TEAM FAILED - RECOVERING\nRETURN TO SHARED CHECKPOINT\nBOTH SWIPE READY TO TRY AGAIN"
 else text="COOPERATIVE DELIVERY COMPLETE\nBOTH SWIPE REPLAY PANELS\nTO START A NEW DELIVERY" end
 if Coop.phase==2 and Coop.stage==3 and Coop.passed==1 then
  text="FINAL DELIVERY - TIME "..math.ceil(Coop.left).."s\nDRIVER: CARRY CARGO TO FINISH\nPARTNER: REACH THE SIDE DOCK"
 end
 if companion.active then text="SOLO + BOT - STAGE "..Coop.stage.."\n"..companion.role.."\n"..companion.action end
 objects.CartCoopStatus:setText(text)
 for i=1,2 do
  local role=i==driverSlot() and "DRIVER: KEEP CARGO ON TRACK" or "OPENER: SWIPE FRONT SWITCH"
  local action="SWIPE YOUR READY PANEL"
  if Coop.phase==0 or Coop.phase==4 then action="WAIT FOR PARTNER AT GREEN ENTRY"
  elseif Coop.phase==1 and (i==1 and Coop.ready1==1 or i==2 and Coop.ready2==1) then action="READY - WAIT FOR YOUR PARTNER"
  elseif Coop.phase==2 then
   if Coop.stage==3 and Coop.passed==1 then action=i==driverSlot() and "CARRY CARGO TO THE FINISH" or "WALK TO THE SIDE FINISH DOCK"
   elseif i==driverSlot() then action=Coop.open>0 and "CARRY CARGO THROUGH GATE "..Coop.stage or "WAIT FOR PARTNER TO OPEN GATE"
   else action="SWIPE THE FRONT ROUTE SWITCH" end
  elseif Coop.phase==3 then action="BOTH SWIPE REPLAY TO START"
  elseif Coop.phase==5 then action="RECOVERING SHARED CHECKPOINT" end
  local label=objects["CartCoopRole_"..i]
  if Coop.phase~=0 and Coop.phase~=4 then
   local at=Coop.phase==3 and Vec3.new(i==1 and -1.6 or 1.6,1.2,68.5) or spawn(i)
   label.position=origin+at+Vec3.new(0,1.8,3.5)
  end
  label:setText("PLAYER "..i.." - STAGE "..Coop.stage.."\n"..role.."\n"..action)
 end
 if Coop.phase==2 and os.clock()-(lastProgress or 0)>10 then
  traceLimited("Cart","PROGRESS_STALLED","stage="..Coop.stage.." open="..string.format("%.1f",Coop.open).." action=coordinate roles",10)
 end
 return slot
end
function tick()
 local now=os.clock()
 local dt=lastClock and math.max(0,now-lastClock) or 0
 lastClock=now
 net:tick(dt)
 if not playerReady("Cart") then clearHandHit(); placedToken=-1; return end
 if not origin then
  for _,name in ipairs(required) do
   objects[name]=GameObject.findGameObject(name)
   if not objects[name] then traceLimited("Cart","OBJECT_MISSING",name,5); return end
  end
  origin=objects.PortOrigin.position
 end
 local modeChanged=companion:sync(net:players(),dt,origin)
 if modeChanged then
  botToken=-1; placedToken=-1; previousLeft=nil; previousRight=nil; clearHandHit()
  if net:isAuthority() then
   if not companion.active then
    if Coop.id1==companion.actor.playerID then Coop.id1=0 end
    if Coop.id2==companion.actor.playerID then Coop.id2=0 end
   end
   Coop.phase=4; Coop.open=0; Coop.ready1=0; Coop.ready2=0; Coop.token=Coop.token+1
   changed("BOT_HANDOVER","recover current shared checkpoint")
  end
 end
 if net:isAuthority() then
  botStep(dt)
  simulate(dt)
  if dirty or now-(lastPublished or -10)>.4 then net:publish(rows()); lastPublished=now; dirty=false end
 end
 if not net.ready then return end
 local slot=render()
 if slot~=0 and Coop.phase==2 then
  local body=LocalPlayer.bodyPosition-origin
  local width=slot==driverSlot() and 3 or 8
  if body.y< -3 or math.abs(body.x)>width or body.z<1 or body.z>75 then
   net:input(5,Coop.stage,Coop.token,0)
   setPlayerPosition(origin+spawn(slot),false)
   clearHandHit()
   log("LOCAL_BOUNDARY_RECOVER","checkpoint safety, notify authority")
  end
 end
 if slot==0 and (Coop.phase==0 or Coop.phase==4) and now-(lastInput or -10)>.6 and
  inside(LocalPlayer.bodyPosition-origin,Vec3.new(0,1.2,4),Vec3.new(3,2.1,2)) then
  net:input(1,Coop.stage,Coop.token,0); lastInput=now
 end
 local panel,code
 if slot~=0 and Coop.phase==1 then panel=objects["CartCoopReady_"..slot]; code=2
 elseif slot~=0 and Coop.phase==2 and slot~=driverSlot() then panel=objects["CartCoopSwitch_"..Coop.stage]; code=3
 elseif slot~=0 and Coop.phase==3 then panel=objects["CartCoopReplay_"..slot]; code=4 end
 local left,right=LocalPlayer.leftHandPosition,LocalPlayer.rightHandPosition
 local valid=dt>0 and dt<=.1 and not (left and previousLeft and (left-previousLeft):length()>.9) and
  not (right and previousRight and (right-previousRight):length()>.9)
 if not valid then clearHandHit(); traceLimited("Cart","MOTION_RESET","frame gap or hand tracking jump",5) end
 previousLeft=left; previousRight=right
 if panel and valid then
  if handHitsPanel(panel.position) then net:input(code,Coop.stage,Coop.token,0); log("PANEL_HIT","action="..code.." slot="..slot) end
 else clearHandHit() end
end
function onEvent(tag,data) net:onEvent(tag,data) end
installDiagnostics("Cart",function() return "coop phase="..Coop.phase.." stage="..Coop.stage.." checkpoint="..Coop.done end)
reportBoot("Cart")
