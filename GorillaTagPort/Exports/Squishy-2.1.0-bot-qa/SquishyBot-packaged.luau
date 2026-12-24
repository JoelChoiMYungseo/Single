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

-- Shared campaign friend. The campaign authority alone calls step or changes checkpoints.
local SquishyFriend = {}
local function friendVector(value)
    local ok,x,y,z=pcall(function() return value.x,value.y,value.z end)
    return ok and type(x)=="number" and type(y)=="number" and type(z)=="number" and
        x==x and y==y and z==z and math.abs(x)<1e9 and math.abs(y)<1e9 and math.abs(z)<1e9
end
local function friendInteger(value,minimum,maximum)
    return type(value)=="number" and value==value and value%1==0 and value>=minimum and value<=maximum
end
local function friendSegment(from,to,point)
    local movement=to-from
    local length=movement:dot(movement)
    local t=length>0 and math.max(0,math.min(1,(point-from):dot(movement)/length)) or 0
    return (from+movement*t-point):length()
end
local friendHandle=Vec3.new(0,0,0)
local function friendCheek(position,side) return position+Vec3.new(side*.155,.0075,-.245) end
function SquishyFriend.new(log)
    local self={mode=0,unlocked=false,revision=0,ownerID=0,bufferID=0,throwerID=0,
        position=Vec3.new(0,1,7),velocity=Vec3.new(0,0,0),buff=0,held=0,flightAge=0,
        pincher=0,pinchHand=0,pinchSide=0,pull=0,checkpoint=1,pedestal=Vec3.new(0,1,7),
        returnAge=0,groundAge=0,cooldown=0,hitSerial=0,lastTarget=0,lastThrower=0,lastBuffer=0,landing=0,
        hitPosition=Vec3.new(0,0,0),previous={},log=log or function() end}
    function self:clearPinch()
        self.pincher=0; self.pinchHand=0; self.pinchSide=0; self.pull=0
    end
    function self:setCheckpoint(id,pedestal)
        if self.checkpoint==id then return end
        self.checkpoint=id; self.pedestal=pedestal; self.revision=self.revision+1
        -- A held friend travels with its carrier across zone transitions.
        if self.mode==0 then self.position=pedestal end
        self.log("FRIEND_CHECKPOINT",id)
    end
    function self:unlock()
        if self.unlocked then return end
        self.unlocked=true; self.position=self.pedestal; self.revision=self.revision+1
        self.log("FRIEND_RESCUED",self.checkpoint)
    end
    function self:recall(reason)
        self.landing=0; self.mode=0; self.ownerID=0; self.bufferID=0; self.throwerID=0; self.buff=0
        self.velocity=Vec3.new(0,0,0); self.returnAge=.75; self.groundAge=0; self.flightAge=0
        self:clearPinch(); self.previous={}; self.revision=self.revision+1
        self.log(reason,self.checkpoint)
    end
    function self:rows(base)
        return {{base,Vec3.new(self.mode,self.unlocked and 1 or 0,self.revision),self.position,self.velocity},
            {base+1,Vec3.new(self.ownerID,self.bufferID,self.throwerID),Vec3.new(self.buff,self.held,self.flightAge),
                Vec3.new(self.pincher,self.pinchHand,self.pinchSide)},
            {base+2,Vec3.new(self.checkpoint,self.returnAge,self.groundAge),self.pedestal,Vec3.new(self.pull,self.cooldown,self.hitSerial)},
            {base+3,Vec3.new(self.lastTarget,self.lastThrower,self.lastBuffer),self.hitPosition,self.landing}}
    end
    function self:apply(rows,base)
        local a,b,c,d=rows[base],rows[base+1],rows[base+2],rows[base+3]
        if not a or not b or not c or not d then return false end
        for _,row in ipairs({a,b,c}) do for i=1,3 do if not friendVector(row[i]) then return false end end end
        if not friendVector(d[1]) or not friendVector(d[2]) or not friendInteger(d[3],0,2) then return false end
        local flags,ids,timers,pinch,restore,stretch,hit=a[1],b[1],b[2],b[3],c[1],c[3],d[1]
        if not friendInteger(flags.x,0,2) or not friendInteger(flags.y,0,1) or not friendInteger(flags.z,0,1e8) or
            not friendInteger(ids.x,0,1e7) or not friendInteger(ids.y,0,1e7) or not friendInteger(ids.z,0,1e7) or
            timers.x<0 or timers.x>12 or timers.y<0 or timers.z<0 or timers.z>3.1 or
            not friendInteger(pinch.x,0,1e7) or not friendInteger(pinch.y,0,2) or not friendInteger(pinch.z,-1,1) or
            not friendInteger(restore.x,0,16) or restore.y<0 or restore.y>.8 or restore.z<0 or restore.z>.9 or
            stretch.x<0 or stretch.x>.6 or stretch.y<0 or stretch.y>.5 or not friendInteger(stretch.z,0,1e8) or
            not friendInteger(hit.x,0,255) or not friendInteger(hit.y,0,1e7) or not friendInteger(hit.z,0,1e7) then return false end
        if (flags.x==1)~=(ids.x>0) or (pinch.x>0 and (flags.x~=1 or pinch.x==ids.x or pinch.y==0 or pinch.z==0)) or
            (timers.x>0 and (ids.y==0 or ids.y==ids.x and flags.x==1)) then return false end
        self.mode=flags.x; self.unlocked=flags.y==1; self.revision=flags.z
        self.position=a[2]; self.velocity=a[3]; self.ownerID=ids.x; self.bufferID=ids.y; self.throwerID=ids.z
        self.buff=timers.x; self.held=timers.y; self.flightAge=timers.z
        self.pincher=pinch.x; self.pinchHand=pinch.y; self.pinchSide=pinch.z
        self.checkpoint=restore.x; self.returnAge=restore.y; self.groundAge=restore.z
        self.pedestal=c[2]; self.pull=stretch.x; self.cooldown=stretch.y; self.hitSerial=stretch.z
        self.landing=d[3]; self.lastTarget=hit.x; self.lastThrower=hit.y; self.lastBuffer=hit.z; self.hitPosition=d[2]
        self.previous={}
        return true
    end
    function self:step(dt,players,targets,paused)
        local present={}
        for _,p in ipairs(players) do present[p.id]=p end
        if self.ownerID>0 then
            local owner=present[self.ownerID]
            if not owner or not owner.right or owner.tracking==false then self:recall("FRIEND_OWNER_LOST") end
        end
        if self.pincher>0 and (not present[self.pincher] or present[self.pincher].tracking==false) then self:clearPinch() end
        dt=math.max(0,math.min(dt,.05)); self.revision=self.revision+1
        if self.returnAge>0 then
            self.returnAge=math.max(0,self.returnAge-dt)
            if self.returnAge==0 then
                self.position=self.pedestal; self.cooldown=.4
                self.log("FRIEND_RETURNED",self.checkpoint)
            end
            self.previous={}; return
        end
        if paused then self.previous={}; return end
        self.buff=math.max(0,self.buff-dt); self.cooldown=math.max(0,self.cooldown-dt)
        if self.buff==0 then self.bufferID=0 end
        if not self.unlocked then self.previous={}; return end
        if self.mode==0 and self.cooldown==0 then
            local carrier=nil
            for _,p in ipairs(players) do
                if p.canCarry and p.tracking~=false and p.right and (p.right-(self.position+friendHandle)):length()<.35 and
                    (not carrier or p.id<carrier.id) then carrier=p end
            end
            if carrier then
                self.ownerID=carrier.id; self.mode=1; self.held=0; self.groundAge=0
                if self.bufferID==self.ownerID then self.buff=0; self.bufferID=0 end
                self.log("FRIEND_PICKUP",self.ownerID)
            end
        end
        if self.mode==1 then
            local owner=present[self.ownerID]
            self.position=owner.right-friendHandle; self.held=self.held+dt
            if self.pincher==0 then
                local candidate=nil
                for _,p in ipairs(players) do
                    if p.id~=self.ownerID and p.tracking~=false and (not candidate or p.id<candidate.id) then
                        for hand=1,2 do
                            local point=hand==1 and p.left or p.right
                            if point then
                                for _,side in ipairs({-1,1}) do
                                    if (point-friendCheek(self.position,side)):length()<.18 then
                                        candidate={id=p.id,hand=hand,side=side}; break
                                    end
                                end
                            end
                            if candidate and candidate.id==p.id then break end
                        end
                    end
                end
                if candidate then
                    self.pincher=candidate.id; self.pinchHand=candidate.hand; self.pinchSide=candidate.side
                    self.log("FRIEND_PARTNER_PINCH",self.pincher)
                end
            end
            if self.pincher>0 then
                local partner=present[self.pincher]
                local point=partner and (self.pinchHand==1 and partner.left or partner.right)
                if not point or partner.tracking==false then self:clearPinch()
                else
                    local distance=(point-friendCheek(self.position,self.pinchSide)):length()
                    self.pull=math.max(0,math.min(.6,distance-.18))
                    if self.pull>=.28 and distance<=1.1 then
                        self.bufferID=self.pincher; self.buff=12; self:clearPinch()
                        self.log("FRIEND_PARTNER_BUFF",self.bufferID)
                    elseif distance>1.1 then self:clearPinch() end
                end
            end
            local previous=self.previous[self.ownerID]
            if previous and dt>0 and self.held>.25 then
                local velocity=(owner.right-previous)/dt
                if velocity:length()<=12 and velocity.z>1.8 and owner.canThrow then
                    self.velocity=velocity+Vec3.new(0,1.5,0)
                    local speed=self.velocity:length()
                    if speed>10 then self.velocity=self.velocity*(10/speed) end
                    self.throwerID=self.ownerID; self.ownerID=0; self.mode=2; self.flightAge=0; self:clearPinch()
                    self.log("FRIEND_THROW",self.throwerID)
                end
            end
        elseif self.mode==2 then
            self.flightAge=self.flightAge+dt
            local previous=self.position
            self.velocity=self.velocity+Vec3.new(0,-9.8,0)*dt; self.position=self.position+self.velocity*dt
            if self.buff>0 and self.bufferID~=0 and self.bufferID~=self.throwerID then
                for _,target in ipairs(targets or {}) do
                    if target.active and friendSegment(previous,self.position,target.position)<=target.radius and
                        (not target.thrower or target.thrower==0 or target.thrower==self.throwerID) and
                        (not target.buffer or target.buffer==0 or target.buffer==self.bufferID) then
                        self.hitSerial=self.hitSerial+1; self.lastTarget=target.id
                        self.lastThrower=self.throwerID; self.lastBuffer=self.bufferID; self.hitPosition=self.position
                        self.log("FRIEND_TARGET_HIT",target.id); self:recall("FRIEND_TARGET_RETURN"); break
                    end
                end
            end
            if self.mode==2 and self.position.y<=.4 then
                self.position=Vec3.new(self.position.x,.4,self.position.z)
                self.landing=math.abs(self.position.x)<=9 and self.position.z>=9 and self.position.z<=27 and 1 or 2
                self.mode=0
                self.log("FRIEND_LANDED",self.landing)
            end
            if self.mode==2 then
                if self.position.y<=.25 then self.groundAge=self.groundAge+dt end
                if self.groundAge>.8 or self.flightAge>=3 or self.position.y < -1 or
                    math.abs(self.position.x)>12 or self.position.z<0 or self.position.z>90 then self:recall("FRIEND_LOST") end
            end
        end
        self.previous={}
        for _,p in ipairs(players) do if p.tracking~=false then self.previous[p.id]=p.right end end
    end
    return self
end


local SquishyBot={}
function SquishyBot.new(companion)
    local self={companion=companion,age=0,phase=-1,level=-1,pinch=0}
    function self:reset() self.age=0;self.phase=-1;self.level=-1;self.pinch=0 end
    function self:update(state,friend,origin,dt,carrierSlot,readyTouch)
        local c=self.companion
        if not c.active then return end
        if self.phase~=state.phase or self.level~=state.level then
            self:reset();self.phase=state.phase;self.level=state.level
        end
        if not c:humanTracked() then c:status(nil,"WAIT FOR HUMAN HANDS");return end
        local humanSlot=state.duo[1]==c.human.playerID and 1 or 2
        local botSlot=3-humanSlot
        local body=origin+Vec3.new(botSlot==1 and -1.3 or 1.3,1.2,6.8)
        local left=body+Vec3.new(-.3,0,0)
        local right=body+Vec3.new(.3,0,0)
        if state.phase~=1 then
            c:status("READY PARTNER","WAIT FOR YOUR READY PANEL")
            if readyTouch(c.human,humanSlot) then
                body=origin+Vec3.new(botSlot==1 and -1.3 or 1.3,1.2,4)
                left=body+Vec3.new(-.3,0,0);right=body+Vec3.new(.3,0,0)
                c:status(nil,"CONFIRM YOUR READY")
            end
        elseif state.retry>0 then c:status(nil,"CHECKPOINT RECOVERY")
        elseif carrierSlot~=botSlot then
            c:status("CHEEK CHARGER","WAIT FOR YOUR PICKUP")
            if friend.mode==1 and friend.ownerID==c.human.playerID then
                body=origin+friend.position+Vec3.new(.7,.2,0)
                local cheek=origin+friend.position+Vec3.new(.155,.0075,-.245)
                self.pinch=self.pinch+dt
                left=cheek+(self.pinch>.3 and Vec3.new(.5,0,0) or Vec3.new(0,0,0))
                right=body+Vec3.new(.3,0,0)
                c:status(nil,friend.buff>0 and "YOU THROW INTO GREEN" or "PULLING PARTNER CHEEK")
            else self.pinch=0 end
        else
            c:status("CARRIER AND THROWER","YOU PULL A YELLOW CHEEK")
            if friend.mode==0 and state.combat==0 then right=origin+friend.position
            elseif friend.mode==1 then
                right=origin+friend.position
                if friend.buff>0 then
                    self.age=self.age+dt
                    local z=math.min(10,friend.position.z+dt)
                    if z>=10 then z=friend.position.z+dt*6 end
                    right=origin+Vec3.new(0,1,z)
                    c:status(nil,"CARRYING THEN THROWING")
                end
            end
            body=right+Vec3.new(.6,.2,0);left=body+Vec3.new(.3,0,0)
        end
        c:pose(body,left,right)
    end
    return self
end

-- Independent, two-person role-dependent Squishy arena. Compose after HandHit/PortNet/FriendModel.
local Coop={phase=0,level=1,duo={0,0},paused=true,mask=7,ready=0,revision=0,checkpoint=0,
    combat=0,elapsed=0,attack=0,retry=0,restore=0,stalled=0}
local net
local companion=SoloCompanion.new("Squishy")
local bot=SquishyBot.new(companion)
local function participants() return companion:participants(net:players()) end
local friend
local origin=nil
local previousClock=nil
local tracked={}
local touchLatch={}
local publishAge=0
local heartbeat=0
local teleportRevision=-1
local authoritySince=0
local preview=nil
local objects={}
local fault=nil
local required={"Ally","SquishyStatus","SquishyReady_1","SquishyReady_2","SquishyPanel_1","SquishyPanel_2",
    "SquishyRole_1","SquishyRole_2","SquishyShield"}
for i=1,8 do table.insert(required,"Enemy_"..i) end
local function log(event,detail,limited)
    if limited then traceLimited("SquishyCoop",event,detail,5) else trace("SquishyCoop",event,detail) end
end
local function changed() Coop.revision=Coop.revision+1; publishAge=1 end
local function find(name)
    if not objects[name] then objects[name]=GameObject.findGameObject(name) end
    return objects[name]
end
local function vector(v)
    local ok,x,y,z=pcall(function() return v.x,v.y,v.z end)
    return ok and type(x)=="number" and type(y)=="number" and type(z)=="number" and
        x==x and y==y and z==z and math.abs(x)<1e9 and math.abs(y)<1e9 and math.abs(z)<1e9
end
local function integer(n,a,b) return type(n)=="number" and n==n and n%1==0 and n>=a and n<=b end
local function slot(id)
    for i=1,2 do if Coop.duo[i]==id then return i end end
end
local function player(id)
    if companion:isBot(id) then return companion.actor end
    for _,p in ipairs(participants()) do if p.playerID==id then return p end end
end
local function carrierSlot() return Coop.level==2 and 2 or 1 end
local function readyCentre(i) return Vec3.new(i==1 and -1.3 or 1.3,1.2,4) end
local function readyTouch(p,i)
    if not p.bodyPosition then return false end
    local centre=readyCentre(i)
    local body=p.bodyPosition-origin
    if math.abs(body.x-centre.x)<=.65 and math.abs(body.y-centre.y)<=2 and math.abs(body.z-centre.z)<=.8 then return true end
    local handCentre=centre+Vec3.new(0,-.1,0)
    return (p.leftHandPosition and (p.leftHandPosition-origin-handCentre):length()<.4) or
        (p.rightHandPosition and (p.rightHandPosition-origin-handCentre):length()<.4) or false
end
local function score()
    local alive=0
    for i=1,2+Coop.level do if math.floor(Coop.mask/2^(i-1))%2==1 then alive=alive+1 end end
    return 2+Coop.level-alive
end
local function friendLog(event,detail)
    log(event,tostring(detail))
    changed()
end
friend=SquishyFriend.new(friendLog)
friend:unlock()
local function resetCheckpoint(reason)
    Coop.mask=2^(2+Coop.level)-1; Coop.combat=0; Coop.attack=0; Coop.stalled=0
    Coop.retry=.75; Coop.checkpoint=Coop.checkpoint+1
    friend:recall("CHECKPOINT_FRIEND_RETURN")
    friend.landing=0
    tracked={}; authoritySince=os.clock()
    changed(); log("CHECKPOINT_RETRY","reason="..reason.." level="..Coop.level)
end
local function begin(level,reason)
    net:newRound()
    Coop.phase=1; Coop.level=level; Coop.ready=0; Coop.elapsed=0; Coop.restore=0
    resetCheckpoint(reason)
    log("ROUND_START","level="..level.." carrier="..Coop.duo[carrierSlot()].." buffer="..Coop.duo[3-carrierSlot()])
end
local function rows()
    local result={
        {1,Vec3.new(Coop.phase,Coop.level,Coop.revision),Vec3.new(Coop.duo[1],Coop.duo[2],Coop.paused and 1 or 0),
            Vec3.new(Coop.mask,Coop.ready,Coop.checkpoint)},
        {2,Vec3.new(Coop.elapsed,Coop.attack,Coop.combat),Vec3.new(Coop.retry,Coop.restore,Coop.stalled),0},
    }
    for _,row in ipairs(friend:rows(40)) do table.insert(result,row) end
    return result
end
local function apply(snapshot)
    local a,b=snapshot[1],snapshot[2]
    if not a or not b or not vector(a[1]) or not vector(a[2]) or not vector(a[3]) or
        not vector(b[1]) or not vector(b[2]) or b[3]~=0 then return false end
    local phase,level=a[1].x,a[1].y
    if not integer(phase,0,3) or not integer(level,1,3) or not integer(a[1].z,0,1e8) or
        not integer(a[2].x,0,1e7) or not integer(a[2].y,0,1e7) or
        (a[2].x>0 and a[2].x==a[2].y) or not integer(a[2].z,0,1) or
        not integer(a[3].x,0,2^(2+level)-1) or not integer(a[3].y,0,3) or not integer(a[3].z,0,1e8) or
        b[1].x<0 or b[1].y<0 or b[1].y>.8 or not integer(b[1].z,0,1) or
        b[2].x<0 or b[2].x>.76 or not integer(b[2].y,0,1) or b[2].z<0 then return false end
    local candidate=SquishyFriend.new()
    if not candidate:apply(snapshot,40) then return false end
    if candidate.ownerID>0 and candidate.ownerID~=(level==2 and a[2].y or a[2].x) then return false end
    if candidate.buff>0 and candidate.bufferID~=(level==2 and a[2].x or a[2].y) then return false end
    candidate.log=friendLog; friend=candidate
    Coop.phase=phase; Coop.level=level; Coop.revision=a[1].z
    Coop.duo={a[2].x,a[2].y}; Coop.paused=a[2].z==1
    Coop.mask=a[3].x; Coop.ready=a[3].y; Coop.checkpoint=a[3].z
    Coop.elapsed=b[1].x; Coop.attack=b[1].y; Coop.combat=b[1].z
    Coop.retry=b[2].x; Coop.restore=b[2].y; Coop.stalled=b[2].z
    if preview and preview.revision<=friend.revision then preview=nil end
    return true
end
local function input(p,code,a,b,c)
    if not slot(p.playerID) then return end
    if code==1 and (a==0 or a==1) then tracked[p.playerID]={valid=a==1,time=os.clock()} end
end
net=PortNet.new({tag="SquishyTwoPlayerCoop",log=function(e,d) log(e,d) end,onInput=input,
    onSnapshot=function(snapshot)
        if not apply(snapshot) then log("SNAPSHOT_REJECT","semantic state",true); return false end
        return true
    end,
    onAuthority=function(localAuthority,previous)
        tracked={}; touchLatch={}; authoritySince=os.clock(); friend.previous={}; preview=nil
        log("AUTHORITY_CHANGED","local="..tostring(localAuthority).." previous="..tostring(previous))
        if localAuthority then net:publish(rows()) end
    end,
    onSignal=function(code,a,b,c,round)
        if net:isAuthority() or round~=net.round then return end
        if code==1 and vector(a) and vector(b) and vector(c) and integer(a.x,0,2) and integer(a.y,0,1e7) and
            integer(a.z,0,1e8) and (a.x==1)==(a.y>0) and a.z>friend.revision then
            preview={mode=a.x,owner=a.y,revision=a.z,position=b,velocity=c,time=os.clock(),round=round}
        end
    end})
local function roster()
    local present=participants()
    for i=1,2 do
        if not player(Coop.duo[i]) then
            for _,p in ipairs(present) do
                if p.playerID~=Coop.duo[3-i] then
                    if Coop.duo[i]~=p.playerID then
                        log("SLOT_ASSIGNED","slot="..i.." player="..p.playerID)
                        Coop.duo[i]=p.playerID; changed()
                    end
                    break
                end
            end
        end
    end
    local paused=not player(Coop.duo[1]) or not player(Coop.duo[2])
    if paused~=Coop.paused then
        Coop.paused=paused
        Coop.ready=0; touchLatch={}
        if paused then
            if Coop.phase==1 then Coop.restore=1 end
            friend.previous={}
            if friend.ownerID>0 and not player(friend.ownerID) then friend:recall("PARTNER_OWNER_LEFT") end
            log("PARTNER_MISSING","level="..Coop.level.." checkpoint="..Coop.checkpoint)
        else
            log("PARTNER_RETURNED","level="..Coop.level)
            if Coop.restore==1 and Coop.phase==1 then Coop.restore=0; resetCheckpoint("partner_return") end
        end
        changed()
    end
    -- Slot/ready state is meaningful even before the first game starts.
    if net.round==0 and Coop.duo[1]>0 then net:newRound(); changed() end
end
local function sdkPlayers()
    local list={}
    local now=os.clock()
    for i=1,2 do
        local p=player(Coop.duo[i])
        if p then
            local freshness=tracked[p.playerID]
            local valid=companion:isBot(p) or (freshness and freshness.valid and now-freshness.time<1.5)
            if not freshness and now-authoritySince<1.5 then valid=true end
            local right=p.rightHandPosition and p.rightHandPosition-origin
            local left=p.leftHandPosition and p.leftHandPosition-origin
            local body=p.bodyPosition and p.bodyPosition-origin
            valid=valid and right~=nil and left~=nil and body~=nil
            if valid then valid=(right-body):length()<2.5 and (left-body):length()<2.5 end
            table.insert(list,{id=p.playerID,right=right,left=left,tracking=valid==true,
                canCarry=i==carrierSlot(),canThrow=friend.buff>0 and friend.bufferID==Coop.duo[3-carrierSlot()]})
        end
    end
    return list
end
local function processReady()
    for i=1,2 do
        local p=player(Coop.duo[i])
        local touching=p and readyTouch(p,i)
        if not Coop.paused and Coop.phase~=1 and touching and not touchLatch[i] then
            local bit=i==1 and 1 or 2
            if math.floor(Coop.ready/bit)%2==0 then
                Coop.ready=Coop.ready+bit; changed()
                log("READY_APPROVED","slot="..i.." phase="..Coop.phase)
            end
        end
        touchLatch[i]=touching==true
    end
    if not Coop.paused and Coop.ready==3 then
        begin((Coop.phase==0 or Coop.phase==3) and 1 or Coop.level+1,"both_ready")
    end
end
local function combat(dt)
    Coop.attack=math.max(0,Coop.attack-dt); Coop.stalled=Coop.stalled+dt
    friend.buff=math.max(0,friend.buff-dt)
    if friend.buff==0 then friend.bufferID=0 end
    local index,nearest,distance=nil,nil,100
    for i=1,2+Coop.level do
        if math.floor(Coop.mask/2^(i-1))%2==1 then
            local target=Vec3.new(i%2==0 and -5 or 5,1,13+i*2)
            local d=(target-friend.position):length()
            if d<distance then index=i; nearest=target; distance=d end
        end
    end
    if nearest then
        friend.position=friend.position+(nearest-friend.position):getSafeNormal()*math.min(distance,dt*(friend.buff>0 and 4 or 2))
        if distance<.8 and Coop.attack==0 then
            Coop.mask=Coop.mask-2^(index-1); Coop.attack=friend.buff>0 and .4 or .8; Coop.stalled=0
            changed(); log("ENEMY_DEFEATED","level="..Coop.level.." score="..score())
        end
    end
    if Coop.stalled>7 then log("COMBAT_STALLED","target="..tostring(index).." distance="..string.format("%.2f",distance),true) end
    if Coop.mask==0 then
        Coop.phase=Coop.level==3 and 3 or 2; Coop.combat=0; Coop.ready=0
        touchLatch={}; changed(); log("TEAM_CLEAR","level="..Coop.level.." thrower="..friend.throwerID.." buffer="..friend.lastBuffer)
    end
end
local function simulate(dt,raw)
    roster(); bot:update(Coop,friend,origin,dt,carrierSlot(),readyTouch)
    if companion.active and not companion:humanTracked() then friend.previous={}; return end
    processReady()
    if Coop.paused then
        friend:step(dt,sdkPlayers(),{},true)
        return
    end
    if Coop.phase~=1 then return end
    Coop.elapsed=Coop.elapsed+dt
    for _,p in ipairs(sdkPlayers()) do
        local body=player(p.id).bodyPosition-origin
        if body.y < -3 or math.abs(body.x)>13 or body.z<1 or body.z>29 then resetCheckpoint("player_fell"); return end
    end
    if Coop.retry>0 then Coop.retry=math.max(0,Coop.retry-dt); friend:step(dt,sdkPlayers(),{},true); return end
    if Coop.combat==1 then combat(dt); return end
    if raw>.1 then friend.previous={}; log("MOTION_SKIPPED","long_frame="..raw,true) end
    local before,owner=friend.mode,friend.ownerID
    local participants=sdkPlayers()
    for _,p in ipairs(participants) do
        if p.tracking and p.right then
            if not p.canCarry and friend.mode==0 and (p.right-friend.position):length()<.35 then
                log("ROLE_REJECT","player="..p.id.." required_carrier="..Coop.duo[carrierSlot()],true)
            elseif p.canCarry and friend.mode==0 and (p.right-friend.position):length()>=.35 then
                log("PICKUP_WAIT","distance="..string.format("%.2f",(p.right-friend.position):length()).." required<.35",true)
            end
            if p.id==friend.ownerID and p.left and (p.left-friend.position):length()<.3 then
                log("SELF_BUFF_REJECT","partner_must_pull player="..p.id,true)
            end
            if p.id==friend.ownerID and not p.canThrow then log("THROW_WAIT","partner_charge_required",true) end
        elseif friend.ownerID==p.id then log("TRACKING_LOST","carrier="..p.id,true) end
    end
    friend:step(dt,participants,{},false)
    if before~=friend.mode or owner~=friend.ownerID then
        changed(); net:signal(1,Vec3.new(friend.mode,friend.ownerID,friend.revision),friend.position,friend.velocity)
    end
    if friend.landing>0 then
        local powered=friend.buff>0 and friend.throwerID==Coop.duo[carrierSlot()] and
            friend.bufferID==Coop.duo[3-carrierSlot()] and friend.throwerID~=friend.bufferID
        if friend.landing==1 and powered then
            Coop.combat=1; Coop.stalled=0; friend.lastBuffer=friend.bufferID
            log("COOP_DEPLOYED","thrower="..friend.throwerID.." buffer="..friend.bufferID)
        else
            log("DEPLOY_REJECT","reason="..(friend.landing==2 and "outside_green" or "partner_charge_expired"))
            friend:recall("MISSED_THROW_RETURN")
        end
        friend.landing=0; changed()
    end
end
local function visible(name,on)
    local o=find(name); if o then o:setVisibility(on) end
end
local function text(name,value)
    local o=find(name); if o then o:setText(value) end
end
local function render()
    local me=LocalPlayer and slot(LocalPlayer.playerID)
    local status
    if fault then status="MAP OBJECT MISSING\n"..fault.."\nSAVE LOG AND REJOIN"
    elseif not net.ready then status="SYNCING SHARED CHECKPOINT\nPLEASE WAIT"
    elseif Coop.paused then status="PARTNER NEEDED\nPROGRESS IS SAVED"
    elseif Coop.phase==0 then status="BOTH ENTER YOUR READY ZONES\nOR TOUCH YOUR READY PANELS"
    elseif Coop.phase==2 or Coop.phase==3 then status=Coop.phase==3 and "TEAM WON ALL THREE ROUNDS\nBOTH READY TO PLAY AGAIN" or "TEAM ROUND CLEAR - SWAP ROLES\nBOTH READY FOR NEXT ROUND"
    elseif Coop.retry>0 then status="CHECKPOINT RESTORED\nPICK UP YOUR FRIEND AGAIN"
    elseif Coop.combat==1 then status="SHARED BATTLE "..score().."/"..(2+Coop.level).."\nFRIEND FIGHTS AUTOMATICALLY"
    elseif friend.mode==2 then status="WATCH THE FRIEND LAND IN GREEN"
    elseif friend.mode==1 and friend.buff>0 then status="PARTNER CHARGE "..math.ceil(friend.buff).."s\nCARRIER FLICKS INTO GREEN"
    elseif friend.mode==1 then status="PARTNER TOUCHES A YELLOW CHEEK\nTHEN PULLS OUTWARD TO CHARGE"
    else status="CARRIER PICKS UP THE PINK BODY\nPARTNER GETS READY TO CHARGE" end
    if companion.active and not fault then status="SOLO + BOT\n"..status end
    text("SquishyStatus",status)
    companion:render()
    for i=1,2 do
        local role=i==carrierSlot() and "CARRY AND THROW" or "PULL PARTNER CHEEK"
        text("SquishyRole_"..i,"PLAYER "..i.."\n"..role.."\n"..(Coop.paused and "WAIT FOR PARTNER" or "ROUND "..Coop.level))
    end
    visible("SquishyShield",Coop.phase==1 and Coop.combat==0 and friend.buff==0)
    visible("HandPanel",false); visible("HandPanelLabel",false)
    for i=1,2 do
        local panel=find("SquishyPanel_"..i)
        if panel then panel:setColor(math.floor(Coop.ready/(i==1 and 1 or 2))%2==1 and Vec3.new(.1,.9,.4) or Vec3.new(.1,.7,.9)) end
    end
    if not origin then return end
    local position,mode,owner=friend.position,friend.mode,friend.ownerID
    if preview and preview.round~=net.round then preview=nil end
    if preview and preview.revision>friend.revision then
        position=preview.position; mode=preview.mode; owner=preview.owner
        if mode==2 then local age=math.min(.7,os.clock()-preview.time); position=position+preview.velocity*age+Vec3.new(0,-4.9*age*age,0) end
    end
    if mode==1 then local p=player(owner); if p and p.rightHandPosition then position=p.rightHandPosition-origin end end
    local ally=find("Ally")
    if ally then ally.position=origin+position; ally.scale=Vec3.new(.5,.5,.5); ally.rotation=Quat.new(0,0,0,1) end
    for i=1,8 do
        local enemy=find("Enemy_"..i)
        if enemy then enemy.position=origin+Vec3.new(i%2==0 and -5 or 5,1,13+i*2); enemy:setVisibility(Coop.phase==1 and math.floor(Coop.mask/2^(i-1))%2==1) end
    end
end
function onEvent(tag,data) return net:onEvent(tag,data) end
function tick()
    local now=os.clock()
    local raw=previousClock and now-previousClock or 0; previousClock=now
    local dt=math.min(.05,math.max(0,raw))
    net:tick(dt)
    if not LocalPlayer or LocalPlayer.isInVStump or not LocalPlayer.bodyPosition then return end
    if not origin then local marker=find("PortOrigin"); if marker then origin=marker.position end end
    if not origin then
        if fault~="PortOrigin" then log("OBJECT_MISSING","PortOrigin") end
        fault="PortOrigin"; render(); return
    end
    if not fault then
        for _,name in ipairs(required) do
            if not find(name) then fault=name; log("OBJECT_MISSING",name); break end
        end
    end
    if fault then render(); return end
    if companion:sync(net:players(),dt,origin) then
        Coop.duo={0,0}; Coop.ready=0; touchLatch={}; tracked={}; friend.previous={}; preview=nil
        bot:reset()
        if Coop.phase==1 then resetCheckpoint("bot_handover") end
        changed()
    end
    playerReady("SquishyCoop")
    if net.ready and slot(LocalPlayer.playerID) and now>=heartbeat then
        heartbeat=now+.5
        net:input(1,LocalPlayer.leftHandPosition and LocalPlayer.rightHandPosition and 1 or 0,0,0)
    end
    if net:isAuthority() then
        simulate(dt,raw); publishAge=publishAge+dt
        if publishAge>=.35 then net:publish(rows()); publishAge=0 end
    end
    if net.ready and slot(LocalPlayer.playerID) and Coop.phase==1 and teleportRevision~=Coop.checkpoint then
        local i=slot(LocalPlayer.playerID)
        setPlayerPosition(origin+Vec3.new(i==1 and -.8 or .8,1.2,5.8),false)
        teleportRevision=Coop.checkpoint
        log("CHECKPOINT_APPLIED","revision="..Coop.checkpoint)
    end
    render()
end
installDiagnostics("Squishy",function() return "coop phase="..Coop.phase.." level="..Coop.level.." paused="..tostring(Coop.paused).." owner="..friend.ownerID.." buffer="..friend.bufferID.." fault="..tostring(fault) end)
reportBoot("Squishy")
