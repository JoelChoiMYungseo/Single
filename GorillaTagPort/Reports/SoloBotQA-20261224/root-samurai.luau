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

-- Only supplies body/hand poses and existing input intents; never changes score/phase.
local SamuraiBot={}
SamuraiBot.__index=SamuraiBot
function SamuraiBot.new() return setmetatable({clock=0,lastPhase=-1},SamuraiBot) end
function SamuraiBot:reset() self.clock=0;self.lastPhase=-1 end
function SamuraiBot:update(bot,S,enemies,duo,breaker,origin,dt,age,entry,upgrades,input)
    if not bot:humanTracked() or not bot.human.rightHandRotation then
        bot:status(nil,"WAIT FOR HAND TRACKING");bot:log("BOT_WAIT_HUMAN","tracking",8);return
    end
    local slot=duo[1]==bot.actor.playerID and 1 or 2
    bot:status(slot==breaker and "BREAK GOLD SHIELDS" or "CUT BLUE CORES")
    if self.lastPhase~=S.phase then self.clock=0;self.lastPhase=S.phase end
    local target,action=origin+Vec3.new(0,1.2,11),"WAIT FOR YOUR ACTION"
    if S.phase==0 or S.phase>=3 then
        local h=bot.human.bodyPosition-origin
        local pad=entry[3-slot]
        if math.abs(h.x-pad.x)<1.25 and math.abs(h.z-pad.z)<1.5 then
            target=origin+entry[slot];action="ENTER READY WITH YOU"
        end
    elseif S.phase==2 then target=origin+upgrades[1];action="CHOOSE POWER; ROLES SWAP"
    elseif S.phase==1 and S.paused==0 then
        local selected=nil
        for _,e in ipairs(enemies) do
            if e.hp>0 and ((slot==breaker and e.guard>0) or (slot~=breaker and e.guard==0)) then selected=e;break end
        end
        if selected then
            target=origin+selected.position+Vec3.new(0,1.2,-1.65)
            action=selected.guard>0 and "SWING AT GOLD SHIELD" or "CUT EXPOSED BLUE CORE"
            local arrived=bot:move(target,nil,nil,dt,6,action)
            if arrived then
                self.clock=self.clock+dt
                local x=math.sin(self.clock*12)*.65
                local hand=origin+selected.position+Vec3.new(x,selected.guard>0 and .9 or 1.15,-.82)
                bot:pose(target,target+Vec3.new(-.25,0,.2),hand,action)
                bot.actor.rightHandRotation=Quat.fromDirection(Vec3.new(0,0,1))
            end
            return
        end
        bot:log("BOT_WAIT_HUMAN","opposite role needed",8)
    end
    bot:move(target,nil,nil,dt,6,action)
    bot.actor.rightHandRotation=Quat.fromDirection(Vec3.new(0,0,1))
    if S.phase==0 or S.phase>=3 then input(1) elseif S.phase==2 then input(2) end
end

-- Two-role Samurai. Compose frozen HandHit + existing PortNet + this adapter.
build="1.5.0-bot-qa"
local name="Samurai"
local S={phase=0,wave=1,time=0,cuts=0,xp=0,kills=0,checkpoint=0,revision=0,
    paused=1,choiceTime=0,spawnIn=1,spawned=0,baseXP=0,baseKills=0}
local duo={0,0}
local fighters={
    {hp=6,power=1,reach=.96,basePower=1,baseReach=.96,invul=0,choice=0},
    {hp=6,power=1,reach=.96,basePower=1,baseReach=.96,invul=0,choice=0},
}
local enemies={}
local poses,tracking,visuals,swords,shields,cores={},{},{},{},{},{}
local companion=SoloCompanion.new("Samurai")
local botMotion=SamuraiBot.new()
local origin,net
local age,publishIn,heartbeat,nextIntent=0,0,0,0
local previousPresence,localCheckpoint,localRound,lastHP=nil,-1,-1,6
local missing,helpLabel
local lastProgress=0
local quotas={2,3,4}
local entryPads={Vec3.new(-1.7,1.2,4),Vec3.new(1.7,1.2,4)}
local upgradePads={Vec3.new(-3.7,1.2,9),Vec3.new(3.7,1.2,9)}
local function log(event,detail) trace(name,event,detail) end
local function limited(event,detail) traceLimited(name,event,detail,5) end
local function num(x,lo,hi) return type(x)=="number" and x==x and x>=lo and x<=hi end
local function vec(v,lo,hi)
    local ok,x,y,z=pcall(function() return v.x,v.y,v.z end)
    return ok and num(x,lo,hi) and num(y,lo,hi) and num(z,lo,hi)
end
local function inside(p,c,half)
    return p and math.abs(p.x-c.x)<=half.x and math.abs(p.y-c.y)<=half.y and math.abs(p.z-c.z)<=half.z
end
local function player(id)
    for _,p in ipairs(companion:participants(net:players())) do if p.playerID==id then return p end end
end
local function slot(p)
    if not p then return nil end
    for i=1,2 do if duo[i]==p.playerID then return i end end
end
local function body(p) return p and p.bodyPosition and p.bodyPosition-origin end
local function breaker() return S.wave%2==1 and 1 or 2 end
local function changed()
    S.revision=S.revision+1
    publishIn=0
end
local function object(key)
    local o=GameObject.findGameObject(key)
    if not o then missing=key; limited("OBJECT_MISSING",key) end
    return o
end
local function bind()
    local marker=object("PortOrigin")
    helpLabel=object("SamuraiHelp")
    if not marker or not helpLabel then return false end
    for i=1,2 do
        swords[i]=object("SamuraiCoopBlade_"..i)
        if not swords[i] then return false end
    end
    for i=1,3 do
        visuals[i]=object("SamuraiSpirit_"..i)
        shields[i]=object("SamuraiCoopShield_"..i)
        cores[i]=object("SamuraiCoopCore_"..i)
        if not visuals[i] or not shields[i] or not cores[i] then return false end
        enemies[i]={position=Vec3.new(0,0,16),guard=0,hp=0,exposed=0,windup=0,cooldown=0,serial=0}
    end
    for i=1,5 do if not object("SamuraiStatus_"..i) then return false end end
    for _,key in ipairs({"SamuraiPowerPad","SamuraiPowerLabel","SamuraiReachPad","SamuraiReachLabel"}) do
        if not object(key) then return false end
    end
    origin=marker.position
    for i=4,10 do
        local o=GameObject.findGameObject("SamuraiSpirit_"..i)
        if o then o:setVisibility(false) end
    end
    if missing then log("OBJECT_RECOVERED",missing);missing=nil end
    log("COOP_BOUND","two roles; three pooled guardians")
    return true
end
local function resetEnemies()
    for _,e in ipairs(enemies) do
        e.hp,e.guard,e.exposed,e.windup,e.cooldown=0,0,0,0,0
        e.hit={}
    end
    poses={}
end
local function startWave(retry)
    S.phase,S.time,S.cuts,S.spawnIn,S.spawned=1,0,0,.8,0
    if retry then S.xp,S.kills=S.baseXP,S.baseKills else S.baseXP,S.baseKills=S.xp,S.kills end
    for i=1,2 do
        local f=fighters[i]
        f.hp,f.invul,f.choice=6,0,0
        if retry then f.power,f.reach=f.basePower,f.baseReach
        else f.basePower,f.baseReach=f.power,f.reach end
    end
    S.checkpoint=S.checkpoint+1
    lastProgress=age
    resetEnemies()
    changed()
    log(retry and "CHECKPOINT_RECOVER" or "WAVE_START","wave="..S.wave.." breaker_slot="..breaker())
end
local function begin()
    net:newRound()
    S.phase,S.wave,S.xp,S.kills,S.baseXP,S.baseKills=1,1,0,0,0,0
    for i=1,2 do fighters[i]={hp=6,power=1,reach=.96,basePower=1,baseReach=.96,invul=0,choice=0} end
    startWave(false)
    log("START","duo="..duo[1]..","..duo[2].." round="..net.round)
end
local function finish(clear,reason)
    S.phase=clear and 3 or 4
    resetEnemies()
    for i=1,2 do fighters[i].choice=0 end
    changed()
    log(clear and "CLEAR" or "FAIL",reason)
end
local function pack()
    local rows={
        {1,Vec3.new(S.phase,S.wave,S.time),Vec3.new(S.cuts,S.xp,S.kills),Vec3.new(S.checkpoint,S.revision,S.paused)},
        {2,Vec3.new(duo[1],duo[2],S.choiceTime),Vec3.new(S.spawnIn,S.spawned,S.baseXP),Vec3.new(S.baseKills,0,0)},
    }
    for i=1,2 do
        local f=fighters[i] or {hp=6,power=1,reach=.96,invul=0,choice=0,basePower=1,baseReach=.96}
        rows[#rows+1]={10+i,Vec3.new(f.hp,f.power,f.reach),Vec3.new(f.invul,f.choice,0),Vec3.new(f.basePower,f.baseReach,0)}
    end
    for i,e in ipairs(enemies) do
        rows[#rows+1]={20+i,e.position,Vec3.new(e.hp,e.guard,e.exposed),Vec3.new(e.windup,e.cooldown,e.serial)}
    end
    return rows
end
local function apply(rows)
    local a,b=rows[1],rows[2]
    if not a or not b then return false end
    for _,row in ipairs({a,b}) do
        for i=1,3 do if not vec(row[i],0,1e8) then return false end end
    end
    if not num(a[1].x,0,4) or a[1].x%1~=0 or not num(a[1].y,1,3) or a[1].y%1~=0 or
        not num(a[1].z,0,100) or not num(a[3].z,0,2) or
        (b[1].x>0 and b[1].x==b[1].y) then return false end
    local nextFighters,nextEnemies={},{}
    for i=1,2 do
        local row=rows[10+i]
        if not row or not vec(row[1],0,6) or not vec(row[2],0,20) or not vec(row[3],0,6) then return false end
        if row[1].y<1 or row[1].y>3 or row[1].z<.95 or row[1].z>1.61 or row[2].y>2 then return false end
        nextFighters[i]={hp=row[1].x,power=row[1].y,reach=row[1].z,invul=row[2].x,choice=row[2].y,
            basePower=row[3].x,baseReach=row[3].y}
    end
    for i=1,3 do
        local row=rows[20+i]
        if not row or not vec(row[1],-30,30) or not vec(row[2],0,20) or not vec(row[3],0,1e8) then return false end
        if row[2].x>3 or row[2].y>2 or row[2].z>12 or row[3].x>1 or row[3].y>2 then return false end
        nextEnemies[i]={position=row[1],hp=row[2].x,guard=row[2].y,exposed=row[2].z,
            windup=row[3].x,cooldown=row[3].y,serial=row[3].z,hit={}}
    end
    S={phase=a[1].x,wave=a[1].y,time=a[1].z,cuts=a[2].x,xp=a[2].y,kills=a[2].z,
        checkpoint=a[3].x,revision=a[3].y,paused=a[3].z,choiceTime=b[1].z,
        spawnIn=b[2].x,spawned=b[2].y,baseXP=b[2].z,baseKills=b[3].x}
    duo,fighters,enemies={b[1].x,b[1].y},nextFighters,nextEnemies
    poses={}
    return true
end
local function intent(p,code,a)
    local i=slot(p)
    if not i then limited("INPUT_REJECT","spectator"); return end
    if code==3 and (a==0 or a==1) then
        tracking[p.playerID]={valid=a==1,time=age}
        return
    end
    if S.paused~=0 then limited("INPUT_REJECT","partner or tracking not ready");return end
    if code==1 and (S.phase==0 or S.phase>=3) then
        if inside(body(p),entryPads[i],Vec3.new(1.25,2,1.5)) then
            if fighters[i].choice~=1 then
                fighters[i].choice=1
                changed()
                log("READY","slot="..i)
            end
            if fighters[1].choice==1 and fighters[2].choice==1 then begin() end
        else limited("INPUT_REJECT","enter your ready circle") end
    elseif code==2 and S.phase==2 and fighters[i].choice==0 then
        for choice,centre in ipairs(upgradePads) do
            if inside(body(p),centre,Vec3.new(1.35,1.5,1.45)) then
                fighters[i].choice=choice
                if choice==1 then fighters[i].power=fighters[i].power+1
                else fighters[i].reach=fighters[i].reach+.32 end
                changed()
                log("UPGRADE","slot="..i.." choice="..choice)
                return
            end
        end
        limited("INPUT_REJECT","enter upgrade circle")
    end
end
local function presence()
    local before=previousPresence
    local replaced=false
    for i=1,2 do
        if not player(duo[i]) then
            for _,p in ipairs(companion:participants(net:players())) do
                if p.playerID~=duo[3-i] then
                    if duo[i]~=p.playerID then
                        replaced=duo[i]>0 or replaced
                        duo[i]=p.playerID
                        if S.phase==0 or S.phase>=3 then fighters[i].choice=0 end
                        changed();log("PARTICIPANT","slot="..i.." player="..p.playerID)
                    end
                    break
                end
            end
        end
    end
    local present=player(duo[1]) and player(duo[2]) and true or false
    local tracked=present
    if present then
        for i=1,2 do
            local p=player(duo[i])
            local t=tracking[p.playerID]
            if companion:isBot(p) then t={valid=companion:humanTracked(),time=age} end
            if not p.rightHandPosition or not p.rightHandRotation or not t or not t.valid or age-t.time>1.8 then tracked=false end
        end
    end
    local paused=not present and 1 or not tracked and 2 or 0
    if S.paused~=paused then
        S.paused=paused;poses={};changed()
        log(paused==0 and "PARTNER_READY" or "PARTNER_WAIT","reason="..paused)
    end
    if present and (before==false or replaced) and S.phase==1 then startWave(true) end
    previousPresence=present
end
local function bladeDistance(point,from,to)
    local axis,offset=to-from,point-from
    local n=axis:dot(axis)
    local f=n>.00001 and math.max(0,math.min(1,offset:dot(axis)/n)) or 0
    return (from+axis*f-point):length()
end
local function attack(i,p,dt)
    local hand,rotation=p.rightHandPosition,p.rightHandRotation
    if not hand or not rotation or dt<=0 or dt>.1 then poses[i]=nil;return end
    local tip=hand+Vec3.rotate(Vec3.new(0,0,1),rotation)*fighters[i].reach
    local previous=poses[i]
    poses[i]={hand=hand,tip=tip,body=p.bodyPosition}
    if not previous then return end
    local motion,travel=tip-previous.tip,p.bodyPosition-previous.body
    if motion:length()>1.35 or travel:length()>.8 then limited("SWING_REJECT","tracking jump");return end
    if (motion-travel):length()/dt<1.55 then limited("SWING_REJECT","swing faster");return end
    local hit=false
    for enemyIndex,e in ipairs(enemies) do
        if e.hp>0 and age-(e.hit[i] or -10)>=.3 then
            local centre=origin+e.position+Vec3.new(0,e.guard>0 and .9 or 1.15,0)
            local contact=false
            for n=0,5 do
                local f=n/5
                if bladeDistance(centre,previous.hand+(hand-previous.hand)*f,previous.tip+motion*f)<= (e.guard>0 and .68 or .45) then contact=true;break end
            end
            if contact then
                if e.guard>0 and i~=breaker() then limited("ROLE_REJECT","partner must break gold shield")
                elseif e.guard==0 and i==breaker() then limited("ROLE_REJECT","partner must cut the blue core")
                else
                    hit=true
                    e.hit[i]=age
                    if e.guard>0 then
                        e.guard=math.max(0,e.guard-fighters[i].power)
                        log("SHIELD_HIT","slot="..i.." enemy="..enemyIndex.." remaining="..e.guard)
                        if e.guard==0 then e.exposed=12;log("CORE_EXPOSED","cutter_slot="..(3-i)) end
                    else
                        e.hp=math.max(0,e.hp-fighters[i].power)
                        log("CORE_HIT","slot="..i.." enemy="..enemyIndex)
                        if e.hp==0 then
                            S.cuts,S.kills,S.xp=S.cuts+1,S.kills+1,S.xp+2
                            log("COOP_KILL","breaker="..breaker().." cutter="..i.." wave_cuts="..S.cuts)
                        end
                    end
                    lastProgress=age
                    changed()
                    net:signal(10,p,Vec3.new(enemyIndex,e.guard,e.hp),0)
                end
            end
        end
    end
    if not hit then limited("SWING_MISS","move through your role target") end
end
local function spawn()
    local active=0
    for _,e in ipairs(enemies) do if e.hp>0 then active=active+1 end end
    if active>=math.min(S.wave,3) or S.cuts+active>=quotas[S.wave] then return end
    for i,e in ipairs(enemies) do
        if e.hp==0 then
            e.position=Vec3.new((i-2)*3,0,17+(S.spawned%2)*3)
            e.hp,e.guard,e.exposed,e.windup,e.cooldown=S.wave,2,0,0,.7
            e.serial,e.hit=e.serial+1,{}
            S.spawned,S.spawnIn=S.spawned+1,4.5
            changed()
            log("GUARDIAN_SPAWN","pool="..i.." wave="..S.wave)
            return
        end
    end
end
local function enemyTick(e,dt)
    if e.hp<=0 then return end
    if e.guard==0 then
        e.exposed=math.max(0,e.exposed-dt)
        if e.exposed==0 then e.guard=2;e.hit={};changed();log("SHIELD_RECOVER","core window expired") end
    end
    local target=player(duo[breaker()])
    local pos=body(target)
    if not pos then return end
    local dx,dz=pos.x-e.position.x,pos.z-e.position.z
    local distance=math.sqrt(dx*dx+dz*dz)
    if e.windup>0 then
        e.windup=math.max(0,e.windup-dt)
        if e.windup==0 then
            e.cooldown=1.5
            local f=fighters[breaker()]
            if distance<1.5 and math.abs(pos.y-1.1)<1.2 and f.invul==0 then
                f.hp,f.invul=math.max(0,f.hp-1),1
                changed();log("HURT","slot="..breaker().." hp="..f.hp)
            end
        end
    else
        e.cooldown=math.max(0,e.cooldown-dt)
        if distance<1.15 and e.cooldown==0 then e.windup=.85
        elseif distance>1.1 and e.guard>0 then
            local stride=.75*dt
            e.position=e.position+Vec3.new(dx/distance*stride,0,dz/distance*stride)
        end
    end
end
local function simulate(dt)
    if S.phase==1 then
        S.time=S.time+dt
        if age-lastProgress>15 then limited("PROGRESS_STALLED","breaker_slot="..breaker().." shield_then_partner_core") end
        S.spawnIn=math.max(0,S.spawnIn-dt)
        for i=1,2 do
            local f,p=fighters[i],player(duo[i])
            f.invul=math.max(0,f.invul-dt)
            local pos=body(p)
            if pos.y< -2.7 or pos.y>5 or math.abs(pos.x)>12.8 or pos.z<0 or pos.z>29 then
                startWave(true);log("FALL_RECOVERY","slot="..i);return
            end
            if f.hp==0 then finish(false,"one teammate down");return end
            attack(i,p,dt)
        end
        for _,e in ipairs(enemies) do enemyTick(e,dt) end
        if S.spawnIn<=0 then spawn() end
        if S.cuts>=quotas[S.wave] then
            if S.wave==3 then finish(true,"all cooperative waves defeated")
            else
                S.phase,S.choiceTime=2,18
                for i=1,2 do fighters[i].choice=0 end
                resetEnemies()
                changed();log("ROLE_SWAP_READY","next breaker_slot="..(3-breaker()))
            end
        elseif S.time>=90 then finish(false,"cooperative cut goal missed") end
    elseif S.phase==2 then
        S.choiceTime=math.max(0,S.choiceTime-dt)
        if (fighters[1].choice>0 and fighters[2].choice>0) or (S.choiceTime==0 and not companion.active) then
            S.wave=S.wave+1
            startWave(false)
        end
    end
end
local function render()
    local own=slot(LocalPlayer)
    local active=S.phase==1 and S.paused==0
    for i=1,2 do
        local p=player(duo[i])
        local visible=active and p and p.rightHandPosition and p.rightHandRotation
        swords[i]:setVisibility(visible and true or false)
        if visible then
            swords[i].position,swords[i].rotation=p.rightHandPosition,p.rightHandRotation
            swords[i].scale=Vec3.new(1,1,fighters[i].reach/.96)
            swords[i]:setColor(i==breaker() and Vec3.new(1,.7,.15) or Vec3.new(.12,.8,.9))
        end
    end
    for i,e in ipairs(enemies) do
        local visible=S.phase==1 and e.hp>0
        visuals[i]:setVisibility(visible and e.guard>0)
        shields[i]:setVisibility(visible and e.guard>0)
        cores[i]:setVisibility(visible and e.guard==0)
        if visible then
            visuals[i].position=origin+e.position
            visuals[i]:setColor(e.windup>0 and Vec3.new(1,.7,.15) or Vec3.new(.53,.25,.74))
            shields[i].position=origin+e.position+Vec3.new(0,.9,0)
            cores[i].position=origin+e.position+Vec3.new(0,1.15,0)
        end
    end
    for i,key in ipairs({"Power","Reach"}) do
        local pad,label=GameObject.findGameObject("Samurai"..key.."Pad"),GameObject.findGameObject("Samurai"..key.."Label")
        local visible=S.phase==2 and own and fighters[own].choice==0
        pad.position=origin+Vec3.new(upgradePads[i].x,.035,9)
        label.position=origin+Vec3.new(upgradePads[i].x,1.4,7.52)
        pad:setVisibility(visible and true or false);label:setVisibility(visible and true or false)
    end
    local text,help
    if not net.ready then text="SAMURAI CO-OP SYNCING\nWAIT FOR SHARED STATE";help="WAIT FOR YOUR PARTNER\nPROGRESS WILL RECOVER\nNO BUTTONS NEEDED"
    elseif S.paused~=0 then
        text=S.paused==1 and "PARTNER NEEDED\nCO-OP PROGRESS PAUSED" or "RIGHT HAND TRACKING LOST\nCO-OP PROGRESS PAUSED"
        help="BOTH PLAYERS RESTORE RIGHT HANDS\nWAIT FOR YOUR PARTNER\nTHEN RESUME THIS CHECKPOINT"
    elseif S.phase==0 or S.phase>=3 then
        text=S.phase==0 and "SOLO + BOT OR TWO PLAYERS\nENTER YOUR READY CIRCLE" or
            (S.phase==3 and "TEAM CLEAR!" or "TEAM TRY AGAIN").."\nBOTH ENTER READY CIRCLES"
        help=own and ("YOU ARE PLAYER "..own.."\nENTER YOUR COLORED READY CIRCLE\nWAIT FOR YOUR PARTNER") or "TWO PLAYERS ARE ALREADY ASSIGNED\nWATCH YOUR TEAMMATES\nWAIT FOR AN OPEN SLOT"
    elseif S.phase==2 then
        text="UPGRADE | "..math.ceil(S.choiceTime).."s\nGOLD POWER / BLUE REACH\nNEXT WAVE: SWAP ROLES"
        help=own and fighters[own].choice>0 and "YOUR UPGRADE IS READY\nWAIT FOR YOUR PARTNER\nTHEN YOUR ROLES SWAP" or "ENTER GOLD FOR MORE POWER\nENTER BLUE FOR LONGER REACH\nEACH TEAMMATE CHOOSES ONCE"
    else
        text="WAVE "..S.wave.."/3 | CUT "..S.cuts.."/"..quotas[S.wave].." | "..math.ceil(math.max(0,90-S.time)).."s"..
            "\n"..(own and "YOUR HP "..fighters[own].hp.."/6 | TEAM XP "..S.xp or "TEAM XP "..S.xp)..
            "\n"..(own==breaker() and "YOUR ROLE: BREAK GOLD SHIELDS" or "YOUR ROLE: CUT BLUE CORES")
        help=own==breaker() and "SWING THROUGH THE GOLD SHIELD\nLET YOUR PARTNER CUT THE BLUE CORE\nSTEP BACK FROM GOLD ATTACK FLASH" or
            "WAIT FOR PARTNER TO BREAK SHIELD\nSWING THROUGH THE BLUE CORE\nYOU CANNOT BREAK GOLD SHIELDS"
    end
    if S.phase==0 and not companion.active then
        help="BOT JOINS AFTER 1.5 SECONDS\nOR A REAL PLAYER CAN JOIN\nENTER YOUR READY CIRCLE"
    elseif companion.active and (S.phase==0 or S.phase>=3) then
        help="SOLO + BOT: ENTER YOUR CIRCLE\nYOUR BOT WILL READY WITH YOU\nREAL PLAYER REPLACES THE BOT"
    end
    helpLabel:setText(help)
    for i=1,5 do
        local board=GameObject.findGameObject("SamuraiStatus_"..i)
        board:setText(((i==1)==(S.phase==0 or S.phase>=3 or S.paused~=0)) and text or "")
    end
end
net=PortNet.new({
    tag="SingleSamuraiTwoRoles",log=log,onInput=intent,
    onSnapshot=function(rows) local ok=apply(rows);if not ok then limited("SNAPSHOT_REJECT","semantic bounds") end;return ok end,
    onAuthority=function(localOwner)
        poses={};tracking={}
        if localOwner then previousPresence=nil;publishIn=0 end
        log("AUTHORITY_RECOVERED","local="..tostring(localOwner))
    end,
    onSignal=function(code,p)
        if code==10 and p==LocalPlayer then startVibration(false,.4,.08) end
    end,
})
function onEvent(tag,data) return net:onEvent(tag,data) end
function tick(frameDt)
    if not origin and not bind() then
        for i=1,5 do
            local board=GameObject.findGameObject("SamuraiStatus_"..i)
            if board then board:setText("MAP OBJECT MISSING\n"..tostring(missing).."\nRELOAD THE MAP") end
        end
        return
    end
    local raw=type(frameDt)=="number" and frameDt or .02
    local dt=math.max(0,math.min(raw,.05))
    age=age+dt
    if raw>.1 then poses={};limited("MOTION_RESET","frame gap") end
    net:tick(dt)
    if companion:sync(net:players(),dt,origin) then
        duo={0,0};poses={};tracking={};previousPresence=false
        botMotion:reset()
        if S.phase==1 then startWave(true) end
        for i=1,2 do fighters[i].choice=0 end
        changed();companion:log("BOT_RECOVER","checkpoint and hands reset")
    end
    if not playerReady(name) then localCheckpoint,localRound=-1,-1;return end
    local own=slot(LocalPlayer)
    if net.ready then
        if age>=heartbeat then
            heartbeat=age+.45
            net:input(3,LocalPlayer.rightHandPosition and LocalPlayer.rightHandRotation and 1 or 0,0,0)
        end
        if S.phase==1 and own and (localCheckpoint~=S.checkpoint or localRound~=net.round) then
            setPlayerPosition(origin+Vec3.new(own==1 and -1.5 or 1.5,1.2,11),false)
            poses={}
            log("CHECKPOINT_APPLIED","wave="..S.wave)
        elseif S.phase>=3 and own and localCheckpoint~=-2 then
            setPlayerPosition(origin+Vec3.new(own==1 and -1.7 or 1.7,1.2,1.25),false)
            localCheckpoint=-2
        end
        if S.phase==1 then localCheckpoint,localRound=S.checkpoint,net.round end
        if own and age>=nextIntent then
            nextIntent=age+.35
            if (S.phase==0 or S.phase>=3) and inside(body(LocalPlayer),entryPads[own],Vec3.new(1.25,2,1.5)) then net:input(1,0,0,0)
            elseif S.phase==2 and fighters[own].choice==0 then
                for _,p in ipairs(upgradePads) do
                    if inside(body(LocalPlayer),p,Vec3.new(1.35,1.5,1.45)) then net:input(2,0,0,0) end
                end
            end
        end
    end
    if net:isAuthority() then
        presence()
        if companion.active then
            botMotion:update(companion,S,enemies,duo,breaker(),origin,dt,age,entryPads,upgradePads,
                function(code) intent(companion.actor,code,0) end)
        end
        if S.paused==0 then simulate(dt) else poses={} end
        publishIn=publishIn-dt
        if publishIn<=0 then if not companion.active then net:publish(pack()) end;publishIn=.3 end
    end
    if own and fighters[own] then
        if fighters[own].hp<lastHP then startVibration(true,.6,.15);startVibration(false,.6,.15) end
        lastHP=fighters[own].hp
    end
    render()
end
reportBoot(name)
installDiagnostics(name,function() return "two_roles phase="..S.phase.." wave="..S.wave.." paused="..S.paused.." round="..net.round end)

