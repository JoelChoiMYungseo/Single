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

-- Pure magnetic bridge rules reused in the standalone two-player map.
local MagneticBridge = {}

function MagneticBridge.new()
    return {stage=0, holder=0, partner=0, checkpoint=0, bridge=0,
        hold=0, release=0, retry=0, elapsed=0, revision=0, resets=0}
end

local function magneticWithin(point,center,half)
    return point and math.abs(point.x-center.x)<=half.x and
        math.abs(point.y-center.y)<=half.y and math.abs(point.z-center.z)<=half.z
end

local function magneticTouches(player,point)
    if not player or not player.bodyPosition or player.isInVStump then return false end
    if (player.bodyPosition-point):length()>1.8 then return false end
    local left,right=player.leftHandPosition,player.rightHandPosition
    return (left and (left-point):length()<=.65) or (right and (right-point):length()<=.65) or false
end

local function magneticChange(state,stage,bridge)
    state.stage=stage
    state.bridge=bridge
    state.hold=0
    state.release=0
    state.revision=state.revision+1
end

function MagneticBridge.retry(state)
    state.resets=state.resets+1
    state.retry=1.5
    magneticChange(state,state.checkpoint==1 and 2 or 0,0)
    return "retry"
end

-- players is exactly the campaign's two SDK participants. Missing partner pauses.
-- Positions supplied here are relative to PortOrigin, including both hand poses.
function MagneticBridge.step(state,config,players,dt)
    if #players~=2 or not players[1].bodyPosition or not players[2].bodyPosition then return "paused" end
    dt=math.max(0,math.min(dt,.1))
    state.elapsed=state.elapsed+dt
    if state.retry>0 then state.retry=math.max(0,state.retry-dt); return end
    if state.stage==3 then return "complete" end
    local holder,partner
    for _,player in ipairs(players) do
        if player.playerID==state.holder then holder=player end
        if player.playerID==state.partner then partner=player end
    end
    if state.stage>0 and (not holder or not partner) then
        -- Replacement participants replay the nearest safe subsection.
        state.checkpoint=0
        return MagneticBridge.retry(state)
    end
    for _,player in ipairs(players) do
        local p=player.bodyPosition
        if p.y<.35 or math.abs(p.x)>5.8 then return MagneticBridge.retry(state) end
    end
    if state.stage==0 then
        local candidate,other
        for index,player in ipairs(players) do
            if player.playerID==state.holder and magneticTouches(player,config.near) then candidate=player; other=players[3-index]; break end
        end
        if candidate and other.bodyPosition.z<config.near.z+4 then
            if state.holder~=candidate.playerID then state.hold=0 end
            state.holder=candidate.playerID
            state.partner=other.playerID
            state.hold=state.hold+dt
            if state.hold>=.6 then magneticChange(state,1,1); return "outbound_open" end
        else state.hold=0 end
        return
    end
    if state.stage==1 then
        if magneticTouches(holder,config.near) then state.release=0 else state.release=math.min(.5,state.release+dt) end
        if state.release>.45 then return MagneticBridge.retry(state) end
        -- A single participant cannot both hold the near control and unlock remotely.
        if magneticTouches(partner,config.far) then
            state.hold=state.hold+dt
            if state.hold>=.4 then
                state.checkpoint=1
                magneticChange(state,2,0)
                return "swap_roles"
            end
        else state.hold=0 end
        return
    end
    if magneticTouches(partner,config.far) then
        state.release=0
        state.hold=state.hold+dt
        if state.hold>=.6 and state.bridge~=2 then
            state.bridge=2
            state.revision=state.revision+1
            return "return_open"
        end
    else
        state.hold=0
        state.release=math.min(.5,state.release+dt)
        if state.bridge==2 and state.release>.45 then return MagneticBridge.retry(state) end
    end
    if state.bridge==2 and magneticWithin(holder.bodyPosition,config.finish,Vec3.new(4,2,1.6)) and
        partner.bodyPosition.z>=config.far.z-1 then
        magneticChange(state,3,3)
        return "complete"
    end
end

function MagneticBridge.checkpoint(state,config,id)
    if state.checkpoint==1 and id==state.partner then return config.farSpawn end
    return config.nearSpawn
end


-- Practice companion supplies only world-space body/hand contacts to bridge rules.
local MagneticBot={}
function MagneticBot.update(buddy,game,bridge,config,origin,dt)
    if not buddy.active then return end
    if not buddy:humanTracked() then
        buddy:status("PARTNER","WAIT FOR HAND TRACKING")
        buddy:log("BOT_WAIT_HUMAN","tracking",8)
        return
    end
    local human=buddy.human.bodyPosition-origin
    local target,action
    if game.phase~=1 then
        local z=game.phase==2 and 73 or 4
        if math.abs(human.x+1.8)>1.25 or math.abs(human.z-z)>1.2 then
            buddy:status("PARTNER","ENTER YOUR READY CIRCLE")
            return
        end
        target=Vec3.new(1.8,1.2,z); action="READY WITH YOU"
    elseif bridge.retry>0 then
        target=MagneticBridge.checkpoint(bridge,config,buddy.actor.playerID)
        action="RETURN TO CHECKPOINT"
    elseif game.exitReady==1 then
        if human.z<69 then buddy:status("PARTNER","FOLLOW GREEN EXIT");return end
        target=Vec3.new(1.8,1.2,73);action="JOIN YOU AT EXIT"
    elseif buddy:isBot(bridge.holder) then
        if bridge.stage<2 then target=config.near; action="HOLDING TEAL FOR YOU"
        elseif bridge.bridge==2 then target=config.finish; action="CROSSING YOUR BRIDGE"
        else buddy:status("FIRST HOLDER","WAIT FOR YOUR YELLOW HOLD");return end
    else
        if bridge.stage==0 then buddy:status("CROSS THEN HOLD","WAIT FOR YOUR TEAL HOLD");return end
        target=config.far; action=bridge.stage==1 and "CROSSING TO UNLOCK" or "HOLDING YELLOW FOR YOU"
    end
    buddy:status("COOPERATIVE PARTNER",action)
    local body=buddy.actor.bodyPosition and buddy.actor.bodyPosition-origin
    if game.phase==1 and target.z>config.near.z+4 and body and body.z<config.near.z+10 then
        if body.z<config.near.z+1.95 or math.abs(body.x)>.9 then
            target=Vec3.new(0,1.2,config.near.z+2)
        else target=Vec3.new(0,1.2,config.near.z+10) end
    end
    buddy:move(origin+target,Vec3.new(-.2,0,0),Vec3.new(.2,0,0),dt,3,action)
end

-- Standalone two-player cooperative course. One shared goal and checkpoint.
local function initialGame()
    return {phase=0,section=1,reset=0,duo={0,0},ready=0,paused=true,
        elapsed=0,revision=0,exitReady=0,resume=0}
end
local buddy=SoloCompanion.new("Magnetic")
local game,bridge=initialGame(),MagneticBridge.new()
local net,origin
local objects,notices,lastTracking={},{},{}
local publishAge,scanAge,lastTick,lastProgress=0,0,nil,0
local missing,localReset,localRound=nil,-1,-1
local inputLatch,inputAge=false,0
local replayArmed,previousPhase=false,0
local required={"PortOrigin","MC_Status","MC_Ready_1","MC_Ready_2","MC_Replay_1","MC_Replay_2"}
for section=1,3 do
    for _,prefix in ipairs({"MC_Bridge_","MC_Near_","MC_Far_","MC_Retry_","MC_Status_"}) do
        required[#required+1]=prefix..section
    end
end
local function log(event,detail) trace("MagneticCoop",event,detail) end
local function limited(event,detail,interval)
    local now=os.clock()
    if notices[event] and now-notices[event]<(interval or 8) then return end
    notices[event]=now; log(event,detail)
end
local function config()
    local base=8+(game.section-1)*20
    return {near=Vec3.new(-3,1.2,base+2),far=Vec3.new(3,1.2,base+16),
        nearSpawn=Vec3.new(0,1.2,base+3),farSpawn=Vec3.new(3,1.2,base+16),
        finish=Vec3.new(0,1.2,base+18),retryPanel=Vec3.new(-4.5,1.2,base+1)}
end
local function within(p,c,h)
    return p and math.abs(p.x-c.x)<=h.x and math.abs(p.y-c.y)<=h.y and math.abs(p.z-c.z)<=h.z
end
local function integer(n,lo,hi) return type(n)=="number" and n==n and n%1==0 and n>=lo and n<=hi end
local function vector(v)
    local ok,x,y,z=pcall(function() return v.x,v.y,v.z end)
    return ok and type(x)=="number" and type(y)=="number" and type(z)=="number" and
        x==x and y==y and z==z and math.abs(x)<1e9 and math.abs(y)<1e9 and math.abs(z)<1e9
end
local function slot(id)
    for index=1,2 do if game.duo[index]==id then return index end end
end
local function player(id)
    if buddy:player(id) then return buddy:player(id) end
    for _,p in ipairs(net:players()) do if p.playerID==id then return p end end
end
local function localPose(p)
    if not p or not p.bodyPosition then return nil end
    return {playerID=p.playerID,bodyPosition=p.bodyPosition-origin,isInVStump=p.isInVStump,
        leftHandPosition=p.leftHandPosition and p.leftHandPosition-origin,
        rightHandPosition=p.rightHandPosition and p.rightHandPosition-origin}
end
local function touches(p,point)
    if not p or not p.bodyPosition or (p.bodyPosition-point):length()>1.8 then return false end
    return (p.leftHandPosition and (p.leftHandPosition-point):length()<=.65) or
        (p.rightHandPosition and (p.rightHandPosition-point):length()<=.65) or false
end
local function assignRoles()
    local holderSlot=game.section%2==1 and 1 or 2
    bridge.holder=game.duo[holderSlot]
    bridge.partner=game.duo[3-holderSlot]
end
local function changed() game.revision=game.revision+1; publishAge=1; lastProgress=os.clock() end
local function retry(reason)
    if bridge.retry==0 then MagneticBridge.retry(bridge) end
    assignRoles()
    game.reset=game.reset+1; game.resume=0; game.exitReady=0; game.ready=0
    log("CHECKPOINT_RETRY","section="..game.section.." half="..bridge.checkpoint.." reason="..reason)
    changed()
end
local function rows()
    return {
        {1,Vec3.new(game.phase,game.section,game.reset),Vec3.new(game.duo[1],game.duo[2],game.ready),
            Vec3.new(game.paused and 1 or 0,game.elapsed,game.revision)},
        {2,Vec3.new(bridge.stage,bridge.holder,bridge.partner),Vec3.new(bridge.checkpoint,bridge.bridge,bridge.revision),
            Vec3.new(bridge.hold,bridge.release,bridge.retry)},
        {3,Vec3.new(bridge.elapsed,bridge.resets,game.exitReady),game.resume,0},
    }
end
local function receive(snapshot)
    local a,b,c=snapshot[1],snapshot[2],snapshot[3]
    if not a or not b or not c then return false end
    for _,v in ipairs({a[1],a[2],a[3],b[1],b[2],b[3],c[1]}) do if not vector(v) then return false end end
    if not integer(a[1].x,0,2) or not integer(a[1].y,1,3) or not integer(a[1].z,0,1e8) or
        not integer(a[2].x,0,1e7) or not integer(a[2].y,0,1e7) or
        (a[2].x>0 and a[2].x==a[2].y) or not integer(a[2].z,0,3) or
        not integer(a[3].x,0,1) or a[3].y<0 or a[3].y>86400 or not integer(a[3].z,0,1e8) or
        not integer(b[1].x,0,3) or not integer(b[1].y,0,1e7) or not integer(b[1].z,0,1e7) or
        not integer(b[2].x,0,1) or not integer(b[2].y,0,3) or not integer(b[2].z,0,1e8) or
        b[3].x<0 or b[3].x>86400 or b[3].y<0 or b[3].y>.5 or b[3].z<0 or b[3].z>1.5 or
        c[1].x<0 or c[1].x>86400 or not integer(c[1].y,0,1e7) or not integer(c[1].z,0,1) or not integer(c[2],0,1) then return false end
    if b[1].x==1 and (b[2].x~=0 or b[2].y~=1) then return false end
    if b[1].x==2 and (b[2].x~=1 or (b[2].y~=0 and b[2].y~=2)) then return false end
    if b[1].x==3 and (b[2].x~=1 or b[2].y~=3) then return false end
    game={phase=a[1].x,section=a[1].y,reset=a[1].z,duo={a[2].x,a[2].y},ready=a[2].z,
        paused=a[3].x==1,elapsed=a[3].y,revision=a[3].z,exitReady=c[1].z,resume=c[2]}
    bridge={stage=b[1].x,holder=b[1].y,partner=b[1].z,checkpoint=b[2].x,bridge=b[2].y,
        revision=b[2].z,hold=b[3].x,release=b[3].y,retry=b[3].z,elapsed=c[1].x,resets=c[1].y}
    return true
end
local function begin()
    net:newRound()
    local duo=game.duo
    local revision=game.revision+1
    game=initialGame(); game.duo=duo; game.paused=false; game.phase=1
    game.reset=1; game.revision=revision
    bridge=MagneticBridge.new(); assignRoles()
    changed(); log("START","two-player shared bridge course")
end
local function readyPosition(index)
    return Vec3.new(index==1 and -1.8 or 1.8,1.2,game.phase==2 and 73 or 4)
end
local function inReady(p,index)
    return p and within(p.bodyPosition,readyPosition(index),Vec3.new(1.25,2,1.2))
end
local function input(p,code,a,b)
    if not origin or not slot(p.playerID) or game.paused then limited("INPUT_REJECT","partner or membership"); return end
    if a~=game.section or b~=game.reset then limited("INPUT_REJECT","stale section/checkpoint"); return end
    local pose=localPose(p)
    if code==1 and (game.phase==0 or game.phase==2) then
        local index=slot(p.playerID)
        if not inReady(pose,index) then limited("INPUT_REJECT","enter your visible ready circle"); return end
        local bit=index==1 and 1 or 2
        if game.ready%(bit*2)<bit then game.ready=game.ready+bit; changed(); log("READY","slot="..index) end
        if buddy.active and not buddy:isBot(p) and inReady(localPose(buddy.actor),slot(buddy.actor.playerID)) then
            input(buddy.actor,code,a,b)
        end
        if game.ready==3 and inReady(localPose(player(game.duo[1])),1) and inReady(localPose(player(game.duo[2])),2) then
            if game.phase==2 then log("REPLAY","both players in replay circles") end
            begin()
        end
    elseif code==2 and game.phase==1 then
        if touches(pose,config().retryPanel) then retry("visible retry panel")
        else limited("INPUT_REJECT","retry hand/body too far") end
    end
end
net=PortNet.new({tag="SingleMagneticBot21",onSnapshot=receive,onInput=input,
    onAuthority=function(isLocal,old)
        publishAge=1; inputLatch=false
        log("AUTHORITY","local="..tostring(isLocal).." previous="..tostring(old))
    end,
    onRoster=function(players) log("ROSTER","in-map="..#players) end,
    log=log})
local function roster()
    local revised=false
    for index=1,2 do
        if not player(game.duo[index]) then
            for _,p in ipairs(buddy:participants(net:players())) do
                if p.playerID~=game.duo[3-index] then
                    if game.duo[index]~=p.playerID then log("SLOT","slot="..index.." id="..p.playerID) end
                    game.duo[index]=p.playerID; revised=true; break
                end
            end
        end
    end
    if revised then
        if net.round==0 then net:newRound() end
        assignRoles(); changed()
    end
    local present=player(game.duo[1])~=nil and player(game.duo[2])~=nil
    if game.paused==present then
        game.paused=not present
        if not present then
            game.ready=0; game.resume=game.phase==1 and 1 or 0
            log("PARTNER_WAIT","checkpoint preserved")
        else
            log("PARTNER_READY","two participants")
            if game.phase==1 and game.resume==1 then retry("partner returned or replacement") end
        end
        changed()
    end
end
local function scan(dt)
    scanAge=scanAge-dt
    if scanAge>0 then return missing==nil end
    scanAge=.5; missing=nil
    for _,name in ipairs(required) do
        objects[name]=GameObject.findGameObject(name)
        if not objects[name] then missing=missing or name; limited("OBJECT_MISSING",name,10) end
    end
    if objects.PortOrigin then origin=objects.PortOrigin.position end
    return missing==nil
end
local function authorityStep(dt)
    roster()
    MagneticBot.update(buddy,game,bridge,config(),origin,dt)
    if game.phase~=1 or game.paused then return end
    game.elapsed=math.min(86400,game.elapsed+dt)
    local poses={}
    for index=1,2 do
        local pose=localPose(player(game.duo[index])); poses[index]=pose
        local tracked=(pose.leftHandPosition and "L" or "-")..(pose.rightHandPosition and "R" or "-")
        if lastTracking[pose.playerID]~=tracked then
            lastTracking[pose.playerID]=tracked; log("TRACKING",pose.playerID.." "..tracked)
        end
        if pose.bodyPosition.z<0 or pose.bodyPosition.z>78 then retry("out of map"); return end
    end
    local event=MagneticBridge.step(bridge,config(),poses,dt)
    if event=="retry" then retry("fall, hand release or tracking loss")
    elseif event=="complete" then
        if game.section<3 then
            game.section=game.section+1; bridge=MagneticBridge.new(); assignRoles()
            game.reset=game.reset+1; game.ready=0
            log("SECTION_CLEAR","next="..game.section.." first holder swapped"); changed()
        elseif game.exitReady==0 then game.exitReady=1; log("EXIT_OPEN","both contributed to all bridges"); changed() end
    elseif event and event~="paused" then
        log("BRIDGE",event.." section="..game.section.." holder="..bridge.holder.." partner="..bridge.partner)
        changed()
    end
    if game.exitReady==1 and within(poses[1].bodyPosition,Vec3.new(0,1.2,73),Vec3.new(4,2,2)) and
        within(poses[2].bodyPosition,Vec3.new(0,1.2,73),Vec3.new(4,2,2)) then
        game.phase=2; game.ready=0
        log("CLEAR","shared seconds="..string.format("%.1f",game.elapsed)); changed()
    end
    if os.clock()-lastProgress>20 then limited("PROGRESS_STALLED","section="..game.section.." substep="..bridge.stage.." keep holding / cross / swap",10) end
end
local function setText(name,text)
    local label=objects[name] or GameObject.findGameObject(name)
    if label then label:setText(text) end
end
local function render()
    for section=1,3 do
        local surface=objects["MC_Bridge_"..section]
        local open=section<game.section or section==game.section and bridge.bridge>0
        if surface then surface:setVisibility(open); surface:setCollision(open) end
        for _,side in ipairs({"MC_Near_","MC_Far_"}) do
            local held=section==game.section and
                ((side=="MC_Near_" and bridge.stage==1) or (side=="MC_Far_" and bridge.stage==2 and bridge.bridge==2))
            local mode="Idle"
            if game.paused then mode="Paused"
            elseif section<game.section or section==game.section and bridge.stage==3 then mode="Latched"
            elseif held then mode="Held" end
            for _,candidate in ipairs({"Idle","Held","Latched","Paused"}) do
                local halo=GameObject.findGameObject(side..section.."_"..candidate)
                if halo then halo:setVisibility(candidate==mode) end
            end
        end
    end
    local text
    if missing then text="MAP OBJECT MISSING\n"..missing.."\nREJOIN AFTER MAP IS FIXED"
    elseif not net.ready then text="SOLO + BOT OR TWO PLAYERS\nCONNECTING - PLEASE WAIT\nBOT JOINS AFTER ABOUT 1.5 SECONDS"
    elseif game.paused then text="SOLO + BOT OR TWO PLAYERS\nBOT JOINS AFTER ABOUT 1.5 SECONDS\nKEEP YOUR HANDS VISIBLE"
    elseif game.phase==0 then text="SOLO + BOT OR TWO PLAYERS\nENTER YOUR MARKED START CIRCLE\nFOLLOW YOUR ROLE AND BOT"
    elseif game.phase==2 then text="TOGETHER! ALL BRIDGES CLEAR\nSTEP OUT, THEN BOTH RE-ENTER\nTHE GREEN REPLAY CIRCLES"
    elseif game.exitReady==1 then text="ALL BRIDGES OPEN\nBOTH FOLLOW THE GREEN EXIT\nARRIVE TOGETHER"
    elseif bridge.retry>0 then text="CHECKPOINT RESTORED\nRETURN TO YOUR COLORED CONTROL\nTRY AGAIN TOGETHER"
    elseif bridge.stage==0 then text="BRIDGE "..game.section.." OF 3 | HOLD TEAL\nFIRST HOLDER TOUCHES TEAL PAD\nPARTNER WAITS TO CROSS"
    elseif bridge.stage==1 then text="KEEP HOLDING THE TEAL PAD\nPARTNER CROSSES THE BRIDGE\nTOUCH THE FAR YELLOW PAD"
    else text="SWAP ROLES | KEEP HOLDING YELLOW\nFIRST HOLDER CROSSES THE BRIDGE\nJOIN ON THE FAR GREEN PLATFORM" end
    setText("MC_Status",text)
    setText("MC_Status_"..game.section,text)
    setText("MC_FarStatus_"..game.section,text)
    for index=1,2 do
        local duty=game.duo[index]==bridge.holder and "HOLD TEAL / THEN CROSS" or "CROSS / THEN HOLD YELLOW"
        setText("MC_Role_"..index,"PLAYER "..index.." | BRIDGE "..game.section.."\n"..duty.."\nWATCH YOUR PARTNER")
    end
end
function tick(frameDt)
    local now=os.clock()
    local raw=type(frameDt)=="number" and frameDt or (lastTick and now-lastTick or 0)
    lastTick=now
    local dt=math.max(0,math.min(raw,.05))
    net:tick(dt)
    if not LocalPlayer or LocalPlayer.isInVStump or not LocalPlayer.bodyPosition then
        localReset=-1; localRound=-1; inputLatch=false; return
    end
    local valid=scan(dt)
    if valid and buddy:sync(net:players(),dt,origin) then
        inputLatch=false; replayArmed=false
        if net:isAuthority() then
            game.duo={net:players()[1] and net:players()[1].playerID or 0,
                buddy.active and buddy.actor.playerID or (net:players()[2] and net:players()[2].playerID or 0)}
            game.ready=0; assignRoles()
            if game.phase==1 then retry("bot / human handover") end
            changed()
        end
    end
    if valid and net:isAuthority() then
        if raw<=.1 then authorityStep(dt) else roster() end
        publishAge=publishAge+dt
        if publishAge>=.25 then publishAge=0; net:publish(rows()) end
    end
    if valid and net.ready and slot(LocalPlayer.playerID) then
        if game.phase==1 and (localReset~=game.reset or localRound~=net.round) then
            local destination=MagneticBridge.checkpoint(bridge,config(),LocalPlayer.playerID)
            if bridge.checkpoint==0 then destination=destination+Vec3.new(slot(LocalPlayer.playerID)==1 and -.8 or .8,0,0) end
            setPlayerPosition(origin+destination,false)
            log("RECOVERY","section="..game.section.." half="..bridge.checkpoint.." reset="..game.reset)
        end
        localReset=game.reset; localRound=net.round
        local pose=localPose(LocalPlayer)
        if game.phase~=previousPhase then replayArmed=false; inputLatch=false; previousPhase=game.phase end
        if game.phase==2 and not inReady(pose,slot(LocalPlayer.playerID)) then replayArmed=true end
        local active=game.phase==1 and touches(pose,config().retryPanel) or
            (game.phase==0 or game.phase==2 and replayArmed) and inReady(pose,slot(LocalPlayer.playerID))
        inputAge=inputAge+dt
        if not game.paused and active and (not inputLatch or inputAge>.6) then
            inputAge=0; net:input(game.phase==1 and 2 or 1,game.section,game.reset,0)
        end
        inputLatch=active
    end
    if raw>.1 then limited("TRACKING_GAP","hold progress suspended on long frame",8) end
    render()
    buddy:render()
end
function onEvent(tag,data) return net:onEvent(tag,data) end
local magneticUpdate=tick
local stopped=false
function tick(dt)
    if stopped then return end
    local ok,message=pcall(magneticUpdate,dt)
    if not ok then
        stopped=true
        log("RUNTIME_ERROR",tostring(message))
        log("RUN_STOPPED","save log and rejoin room")
        pcall(function() setText("MC_Status","SCRIPT ERROR\nSAVE LOG AND REJOIN THE ROOM\nYOUR MAP NEEDS A RESTART") end)
    end
end
installDiagnostics("MagneticCoop",function()
    return "phase="..game.phase.." section="..game.section.." half="..bridge.stage.." paused="..tostring(game.paused)
end)
reportBoot("MagneticCoop")
