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

-- Only poses are automated. The Survivor combat and panel judges remain authoritative.
local SurvivorBot={swing=false,panel=false}
function SurvivorBot.update(buddy,S,origin,dt)
    if not buddy:humanTracked() then buddy:status(nil,"WAIT FOR HAND TRACKING");return end
    local human=buddy.human
    local slot=nil
    for i=1,2 do if S.members[i] and buddy:isBot(S.members[i].id) then slot=i end end
    if not slot then return end
    local function move(target,left,right,action)
        return buddy:move(origin+target,left,right,dt,5,action)
    end
    if S.phase==0 or S.phase==5 then
        buddy:status("PARTNER","WAIT FOR HUMAN AT GREEN ENTRY")
        local p=human.bodyPosition-origin
        if math.abs(p.x)<=3 and p.z>=2 and p.z<=6 then
            move(Vec3.new(1,1.2,4),nil,nil,"JOIN HUMAN AT ENTRY")
        end
        SurvivorBot.swing=false;SurvivorBot.panel=false
        return
    end
    if S.phase~=2 then
        local partner=S.members[3-slot]
        if not partner or partner.vote~=1 then
            buddy:status("PARTNER","WAIT FOR YOUR PANEL SWIPE")
            SurvivorBot.panel=false
            return
        end
        if move(Vec3.new(1,1.2,4),nil,nil,"JOIN PANEL") then
            local body=buddy.actor.bodyPosition
            local z=SurvivorBot.panel and 3.8 or 4.5
            buddy:pose(body,body+Vec3.new(-.25,0,0),origin+Vec3.new(0,1.4,z),"SWIPE AFTER HUMAN")
            SurvivorBot.panel=not SurvivorBot.panel
        end
        return
    end
    SurvivorBot.panel=false
    local partner=S.members[3-slot]
    if partner and partner.hp<=0 then
        buddy:status("RESCUER","REVIVE HUMAN")
        move(partner.down,Vec3.new(-.15,0,0),Vec3.new(.15,0,0),"HOLD HANDS TO REVIVE")
        return
    end
    local guard=S.wave%2==1 and 1 or 2
    if slot==guard then
        buddy:status("GUARD","EXPOSE FOR YOUR RIGHT HAND")
        move(Vec3.new(-3,1.2,10),Vec3.new(-.3,0,.1),Vec3.new(.3,0,.1),"HOLD GREEN GUARD RING")
    else
        buddy:status("STRIKER","WAIT FOR YOUR GUARD SHIELD")
        local target=nil
        for _,enemy in ipairs(S.enemies) do
            if enemy.alive and enemy.expose>0 then target=enemy;break end
        end
        if not target then
            move(Vec3.new(2,1.2,10),nil,nil,"WAIT FOR GOLD ENEMY")
            SurvivorBot.swing=false
        elseif move(target.position+Vec3.new(.95,.2,0),nil,nil,"APPROACH GOLD ENEMY") then
            local offset=SurvivorBot.swing and -.25 or .25
            local body=buddy.actor.bodyPosition
            buddy:pose(body,body+Vec3.new(-.25,0,0),origin+target.position+Vec3.new(offset,0,offset),"STRIKE EXPOSED ENEMY")
            SurvivorBot.swing=not SurvivorBot.swing
        end
    end
end

-- Survivor Arena 2.1.0-bot-qa. Compose HandHit + MultiplayerCommon + this file.
-- Two required roles. Game state stores actor numbers, never live Player references.
local S={phase=0,wave=1,score=0,time=150,hold=0,epoch=0,revision=0,cause=0,lastKill=150,
    members={},enemies={}}
local net,origin,lastClock,sendAge=nil,nil,nil,0
local buddy=SoloCompanion.new("Survivor")
local function participants() return buddy:participants(net:players()) end
local objects,motion={},{}
local localEpoch,lastHP=-1,nil
local labelText,localDown=nil,false
local readyObjects=false
local defenderCenter=Vec3.new(-3,1.2,10)
local panelCenter=Vec3.new(0,1.4,4)
local function log(event,detail) trace("SurvivorDuo",event,detail) end
local function limited(event,detail) traceLimited("SurvivorDuo",event,detail,5) end
local function object(name)
    if not objects[name] then objects[name]=GameObject.findGameObject(name) end
    return objects[name]
end
local function flatDistance(a,b)
    local x,z=a.x-b.x,a.z-b.z
    return math.sqrt(x*x+z*z)
end
local function magnitude(a,b) return (a-b):length() end
local function tracked(player)
    return player and not player.isInVStump and player.bodyPosition and
        player.leftHandPosition and player.rightHandPosition
end
local function entry(player)
    if not tracked(player) then return false end
    local p=player.bodyPosition-origin
    return math.abs(p.x)<=3 and math.abs(p.y-1.2)<=2.1 and p.z>=2 and p.z<=6
end
local function guardSlot() return S.wave%2==1 and 1 or 2 end
local function rows()
    local data={
        {1,Vec3.new(S.phase,S.wave,S.score),Vec3.new(S.time,S.hold,S.epoch),Vec3.new(S.revision,S.cause,S.lastKill)},
    }
    for slot=1,2 do
        local m=S.members[slot]
        table.insert(data,{100+slot,Vec3.new(m and m.id or 0,m and m.hp or 3,m and m.invul or 0),
            Vec3.new(m and m.rescue or 0,m and m.vote or 0,0),m and m.down or Vec3.new(0,1.2,8)})
    end
    for i=1,8,3 do
        local row={10+i}
        for j=0,2 do
            local e=S.enemies[i+j]
            table.insert(row,e and Vec3.new(e.position.x,e.position.z,e.alive and e.expose+1 or 0) or Vec3.new(0,1,0))
        end
        table.insert(data,row)
    end
    return data
end
local function number(value,lo,hi)
    return type(value)=="number" and value==value and value>=lo and value<=hi
end
local function vec(value)
    local ok,x,y,z=pcall(function() return value.x,value.y,value.z end)
    return ok and number(x,-1e8,1e8) and number(y,-1e8,1e8) and number(z,-1e8,1e8)
end
local function apply(data)
    local head=data[1]
    if not head or not vec(head[1]) or not vec(head[2]) or not vec(head[3]) then return false end
    local a,b,c=head[1],head[2],head[3]
    if not number(a.x,0,6) or a.x%1~=0 or not number(a.y,1,3) or a.y%1~=0
        or not number(a.z,0,8) or a.z%1~=0 or not number(b.x,0,150)
        or not number(b.y,0,1.1) or not number(b.z,0,1e8) or b.z%1~=0
        or not number(c.x,0,1e9) or not number(c.y,0,3) or not number(c.z,0,150) then return false end
    local members,enemies={},{}
    for slot=1,2 do
        local row=data[100+slot]
        if not row or not vec(row[1]) or not vec(row[2]) or not vec(row[3]) then return false end
        local stats,timers=row[1],row[2]
        if not number(stats.x,0,1e7) or stats.x%1~=0 or not number(stats.y,0,3) or stats.y%1~=0
            or not number(stats.z,0,1) or not number(timers.x,0,1.5)
            or not number(timers.y,0,1) or timers.y%1~=0 then return false end
        if stats.x>0 then
            members[slot]={id=stats.x,hp=stats.y,invul=stats.z,rescue=timers.x,vote=timers.y,down=row[3]}
        end
    end
    if members[1] and members[2] and members[1].id==members[2].id then return false end
    for i=1,8,3 do
        local row=data[10+i]
        if not row then return false end
        for j=0,math.min(2,8-i) do
            local value=row[1+j]
            if not vec(value) or not number(value.x,-14,14) or not number(value.y,1,29)
                or not number(value.z,0,3) then return false end
            enemies[i+j]={position=Vec3.new(value.x,1,value.y),alive=value.z>=1,expose=math.max(0,value.z-1)}
        end
    end
    S.phase=a.x;S.wave=a.y;S.score=a.z;S.time=b.x;S.hold=b.y;S.epoch=b.z
    S.revision=c.x;S.cause=c.y;S.lastKill=c.z;S.members=members;S.enemies=enemies
    return true
end
local function transition(phase,reason)
    if S.phase==phase then return end
    S.phase=phase; S.hold=0; S.revision=S.revision+1
    motion={}
    for slot=1,2 do if S.members[slot] then S.members[slot].vote=0 end end
    log("PHASE",phase.." "..reason.." wave="..S.wave)
end
local function resetWave(wave)
    net:newRound()
    S.wave=wave; S.score=0; S.time=150; S.lastKill=150; S.epoch=S.epoch+1
    for slot=1,2 do
        local m=S.members[slot]
        m.hp=3; m.invul=0; m.rescue=0; m.vote=0
    end
    for i=1,8 do
        S.enemies[i]={position=Vec3.new(i%2==0 and -10 or 10,1,10+i*2),alive=i<=2+wave*2,expose=0}
    end
    transition(2,"checkpoint_start")
    log("ROLE_SWAP","guard="..S.members[guardSlot()].id.." striker="..S.members[3-guardSlot()].id)
    net:publish(rows())
end
local function playersByID()
    local result={}
    for _,player in ipairs(participants()) do result[player.playerID]=player end
    return result
end
local function assign(present)
    local taken={}
    for slot=1,2 do
        local m=S.members[slot]
        if m and present[m.id] then taken[m.id]=true end
    end
    for _,player in ipairs(participants()) do
        if not taken[player.playerID] then
            for slot=1,2 do
                local old=S.members[slot]
                if not old or not present[old.id] then
                    S.members[slot]={id=player.playerID,hp=3,invul=0,rescue=0,vote=0,down=Vec3.new(0,1.2,8)}
                    taken[player.playerID]=true
                    if net.round==0 then net:newRound() end
                    log("SLOT_JOIN","slot="..slot.." actor="..player.playerID)
                    break
                end
            end
        end
    end
end
local function panelSwipe(previous,current)
    if not previous or not current then return false end
    local movement=current-previous
    local length=movement:length()
    if length<.02 or length>.9 or math.abs(previous.z-(origin.z+4))<.1 or math.abs(movement.z)<.001 then return false end
    local fraction=(origin.z+4-previous.z)/movement.z
    if fraction<0 or fraction>1 then return false end
    local hit=previous+movement*fraction-origin-panelCenter
    return math.abs(hit.x)<=.34 and math.abs(hit.y)<=.2
end
local function motionSample(slot,player,dt)
    local old=motion[slot]
    local sample={left=player.leftHandPosition,right=player.rightHandPosition,body=player.bodyPosition,swing=false,swipe=false}
    if old and dt>0 and dt<=.1 and magnitude(sample.body,old.body)<=1 then
        sample.previous=old.right
        local move=magnitude(sample.right,old.right)
        sample.swing=move>=.04 and move<=.9 and move/dt>=.8
        sample.swipe=panelSwipe(old.left,sample.left) or panelSwipe(old.right,sample.right)
    elseif old then limited("INPUT_REJECT","frame_gap_or_body_jump actor="..player.playerID) end
    motion[slot]=sample
    return sample
end
local function shield(player)
    if flatDistance(player.bodyPosition-origin,defenderCenter)>1.8 then return false end
    local left,right,body=player.leftHandPosition,player.rightHandPosition,player.bodyPosition
    return left.y>=body.y-.25 and right.y>=body.y-.25 and magnitude(left,body)<=1.1
        and magnitude(right,body)<=1.1 and magnitude(left,right)>=.35
end
local function down(slot,position,reason)
    local m=S.members[slot]
    if m.hp<=0 then return end
    m.hp=0; m.down=Vec3.new(math.max(-12,math.min(12,position.x)),1.2,math.max(2,math.min(28,position.z)))
    m.rescue=0
    log("DOWN","actor="..m.id.." reason="..reason)
end
local function segmentDistance(point,a,b)
    local delta=b-a
    local length=delta:dot(delta)
    local fraction=length>0 and math.max(0,math.min(1,(point-a):dot(delta)/length)) or 0
    return magnitude(point,a+delta*fraction)
end
local function combat(dt,present,samples)
    local guard=guardSlot()
    local defender=S.members[guard]
    local striker=S.members[3-guard]
    local guardPlayer=present[defender.id]
    local attacker=present[striker.id]
    local guarded=defender.hp>0 and shield(guardPlayer)
    S.time=math.max(0,S.time-dt)
    for slot=1,2 do
        local m=S.members[slot]
        m.invul=math.max(0,m.invul-dt)
        local p=present[m.id].bodyPosition-origin
        if m.hp>0 and (p.y< -3 or math.abs(p.x)>13 or p.z<1 or p.z>29) then down(slot,p,"out_of_bounds") end
    end
    for i,e in ipairs(S.enemies) do
        if e.alive then
            e.expose=math.max(0,e.expose-dt)
            if guarded and flatDistance(e.position,guardPlayer.bodyPosition-origin)<=3 then
                if e.expose<=0 then log("EXPOSE","enemy="..i.." guard="..defender.id) end
                e.expose=2
            end
            local target=defender.hp>0 and guardPlayer or (striker.hp>0 and attacker or nil)
            if target then
                local p=target.bodyPosition-origin
                local delta=Vec3.new(p.x-e.position.x,0,p.z-e.position.z)
                local distance=delta:length()
                e.position=e.position+delta*(math.min(distance,(.9+S.wave*.3)*dt)/math.max(distance,.001))
            end
            for slot=1,2 do
                local m=S.members[slot]
                local player=present[m.id]
                if m.hp>0 and m.invul<=0 and flatDistance(e.position,player.bodyPosition-origin)<.8
                    and not (slot==guard and guarded) then
                    m.hp=m.hp-1; m.invul=1
                    log("HIT","actor="..m.id.." hp="..m.hp)
                    if m.hp==0 then
                        -- Preserve the position for a stable rescue marker.
                        m.down=Vec3.new(player.bodyPosition.x-origin.x,1.2,player.bodyPosition.z-origin.z)
                        log("DOWN","actor="..m.id.." reason=contact")
                    end
                end
            end
        end
    end
    for slot=1,2 do
        local m=S.members[slot]
        if m.hp<=0 then
            local partner=S.members[3-slot]
            local player=present[partner.id]
            local rescuing=partner.hp>0 and flatDistance(player.bodyPosition-origin,m.down)<=2
                and magnitude(player.leftHandPosition,player.rightHandPosition)<=.4
            m.rescue=rescuing and math.min(1.5,m.rescue+dt) or 0
            if m.rescue>=1.5 then
                m.hp=2;m.invul=1;m.rescue=0
                log("REVIVE","actor="..m.id.." by="..partner.id)
            end
        end
    end
    local sample=samples[3-guard]
    if sample.swing and striker.hp>0 then
        local hit=false
        for i,e in ipairs(S.enemies) do
            if e.alive and e.expose>0 and defender.hp>0
                and flatDistance(attacker.bodyPosition-origin,e.position)<=2.5
                and segmentDistance(origin+e.position,sample.previous,sample.right)<=.8 then
                e.alive=false;S.score=S.score+1;S.lastKill=S.time;hit=true
                log("COOP_KILL","guard="..defender.id.." striker="..striker.id.." enemy="..i.." kills="..S.score)
                break
            end
        end
        if not hit then limited("INPUT_REJECT","strike_needs_exposed_enemy_and_range") end
    end
    if S.lastKill-S.time>=12 then
        limited("COOP_STALLED","guard_shield="..tostring(guarded).." kills="..S.score.." need_partner_strike")
    end
    if S.members[1].hp<=0 and S.members[2].hp<=0 then transition(4,"both_down")
    elseif S.time<=0 then transition(4,"wave_timeout")
    elseif S.score==2+S.wave*2 then transition(S.wave==3 and 6 or 3,"shared_wave_clear") end
end
local function simulate(dt)
    if buddy:sync(net:players(),dt,origin) then
        S.members={};motion={}
        if S.epoch>0 then transition(5,"companion_checkpoint_handover") end
        SurvivorBot.swing=false;SurvivorBot.panel=false
    end
    SurvivorBot.update(buddy,S,origin,dt)
    local present=playersByID()
    assign(present)
    local p1=S.members[1] and present[S.members[1].id]
    local p2=S.members[2] and present[S.members[2].id]
    if not tracked(p1) or not tracked(p2) then
        local cause=(not p1 or not p2) and 1 or 2
        if S.epoch>0 and S.phase==2 then S.cause=cause;transition(5,"partner_lost_checkpoint_pause") end
        S.hold=0;motion={}
        limited("PARTNER_WAIT",cause==1 and "need_two_players" or "restore_both_players_hand_tracking")
        return
    end
    local samples={motionSample(1,p1,dt),motionSample(2,p2,dt)}
    if S.phase==0 or S.phase==5 then
        S.hold=(entry(p1) and entry(p2)) and math.min(1,S.hold+dt) or 0
        if S.hold>=1 then resetWave(S.wave) end
    elseif S.phase==2 then combat(dt,present,samples)
    else
        for slot=1,2 do
            local m=S.members[slot]
            if samples[slot].swipe and flatDistance(present[m.id].bodyPosition-origin,panelCenter)<=3 then
                if m.vote==0 then log("PANEL_APPROVED","actor="..m.id) end
                m.vote=1
            end
        end
        if S.members[1].vote==1 and S.members[2].vote==1 then
            resetWave(S.phase==6 and 1 or (S.phase==3 and S.wave+1 or S.wave))
        else limited("PANEL_WAIT","both_players_swipe_visible_panel") end
    end
end
for i=1,8 do S.enemies[i]={position=Vec3.new(0,1,1),alive=false,expose=0} end
net=PortNet.new({tag="SurvivorBotV21",onSnapshot=apply,log=log,
    onInput=function() limited("INPUT_REJECT","use_sdk_hand_pose_not_custom_event") end,
    onAuthority=function(isLocal,previous)
        motion={}
        log("AUTHORITY","local="..tostring(isLocal).." previous="..previous)
        if isLocal and S.phase==2 then S.cause=3;transition(5,"authority_checkpoint_recovery") end
    end})
local function hud(slot)
    local m=slot and S.members[slot]
    if not net.ready then return "SYNCING PARTNER STATE\nPLEASE WAIT FOR BOTH PLAYERS" end
    if not slot then return "TWO CO-OP SLOTS ARE OCCUPIED\nWAIT FOR A FREE PARTNER SLOT" end
    if S.phase==0 or S.phase==5 then
        return (S.phase==5 and "CHECKPOINT PAUSED - PARTNER LOST" or "TWO PLAYERS MUST ENTER TOGETHER")..
            "\nBOTH RETURN TO GREEN START ZONE\nHOLD THERE TO START THIS WAVE"
    end
    if S.phase==3 or S.phase==4 or S.phase==6 then
        return (S.phase==6 and "TEAM VICTORY - ALL 3 WAVES CLEAR" or
            (S.phase==4 and "TEAM DOWN - RETRY THIS WAVE" or "WAVE CLEAR - SWAP YOUR ROLES"))..
            "\nBOTH SWIPE THE AMBER PANEL\n"..(m.vote==1 and "YOU ARE READY - WAIT FOR PARTNER" or "RETURN TO ENTRY AND SWIPE")
    end
    if m.hp<=0 then return "YOU ARE DOWN - CALL YOUR PARTNER\nPARTNER: COME TO THE RESCUE RING\nHOLD HANDS TOGETHER TO REVIVE" end
    local partner=S.members[3-slot]
    if partner.hp<=0 then return "PARTNER DOWN - FOLLOW RESCUE RING\nSTAND WITHIN 2M OF YOUR PARTNER\nHANDS TOGETHER FOR 1.5 SECONDS" end
    local stats="W"..S.wave.." HP"..m.hp.." TEAM "..S.score.."/"..(2+S.wave*2).." "..math.ceil(S.time).."s"
    if slot==guardSlot() then return stats.."\nGUARD: STAND IN THE GREEN RING\nRAISE BOTH HANDS TO EXPOSE ENEMIES" end
    return stats.."\nSTRIKER: FOLLOW THE GOLD ENEMY\nSWING YOUR RIGHT HAND THROUGH IT"
end
local function render()
    local slot=nil
    for i=1,2 do if S.members[i] and S.members[i].id==LocalPlayer.playerID then slot=i end end
    if slot and S.epoch~=localEpoch and S.phase==2 then
        localEpoch=S.epoch
        setPlayerPosition(origin+Vec3.new(slot==guardSlot() and -3 or 0,1.2,10),false)
        clearHandHit()
    end
    if slot then
        local hp=S.members[slot].hp
        if lastHP and hp<lastHP then startVibration(true,.3,.08) end
        lastHP=hp
        if hp<=0 and not localDown then setPlayerPosition(origin+S.members[slot].down,false) end
        localDown=hp<=0
    end
    local label=object("SurvivorStatus")
    local text=hud(slot)
    if not buddy.active and #net:players()==1 and S.phase==0 then
        text="SOLO + BOT OR TWO PLAYERS\nBOT JOINS AFTER A SHORT WAIT\nENTER THE MARKED START AREA"
    end
    if buddy.active then
        local first,rest=string.match(text,"([^\n]+)\n(.*)")
        text="SOLO + BOT"..(rest and "\n"..rest or "\n"..text)
        if S.phase==0 or S.phase==5 then
            text="SOLO + BOT\nHUMAN: ENTER GREEN START ZONE\nBOT FOLLOWS AFTER 1.5 SECONDS"
        elseif S.phase==3 or S.phase==4 or S.phase==6 then
            text="SOLO + BOT\nSWIPE AMBER PANEL TO CONTINUE\nBOT RESPONDS AFTER YOUR SWIPE"
        end
    end
    if label and text~=labelText then label:setText(text);labelText=text end
    local panelVisible=S.phase==3 or S.phase==4 or S.phase==6
    object("HandPanel").position=origin+panelCenter
    object("HandPanel"):setVisibility(panelVisible)
    object("HandPanelLabel").position=origin+panelCenter+Vec3.new(0,0,.09)
    object("HandPanelLabel"):setVisibility(panelVisible)
    object("HandPanelLabel"):setText(S.phase==3 and "BOTH SWIPE\nNEXT WAVE" or "BOTH SWIPE\nRESTART")
    for i,e in ipairs(S.enemies) do
        local enemy=object("Enemy_"..i)
        enemy.position=origin+e.position
        enemy:setVisibility(e.alive and S.phase==2)
        enemy:setColor(e.expose>0 and Vec3.new(1,.78,.16) or Vec3.new(.8,.16,.12))
    end
    for i=1,2 do
        local marker=object("SurvivorRescue_"..i)
        local m=S.members[i]
        marker:setVisibility(S.phase==2 and m~=nil and m.hp<=0)
        if m then marker.position=origin+m.down+Vec3.new(0,.4,0) end
    end
end
function onEvent(tag,data) net:onEvent(tag,data) end
function tick()
    local now=os.clock()
    local dt=lastClock and now-lastClock or 0
    lastClock=now
    net:tick(math.max(0,math.min(.05,dt)))
    if not playerReady("SurvivorDuo") then lastClock=nil;motion={};return end
    if not readyObjects then
        local required={"PortOrigin","SurvivorStatus","HandPanel","HandPanelLabel","SurvivorRescue_1","SurvivorRescue_2"}
        for i=1,8 do table.insert(required,"Enemy_"..i) end
        for _,name in ipairs(required) do
            if not object(name) then
                limited("OBJECT_MISSING",name)
                local label=object("SurvivorStatus")
                if label then label:setText("CO-OP MAP OBJECT MISSING\n"..name.."\nREJOIN AFTER THE MAP IS UPDATED") end
                return
            end
        end
        origin=object("PortOrigin").position; readyObjects=true;log("OBJECTS_READY")
    end
    if dt>.1 then
        motion={};limited("INPUT_REJECT","frame_gap_skip")
    elseif net:isAuthority() then simulate(math.max(0,dt)) end
    if net:isAuthority() then
        sendAge=sendAge+math.max(0,math.min(.05,dt))
        if sendAge>=.15 then sendAge=0;net:publish(rows()) end
    end
    render()
    buddy:render()
end
installDiagnostics("Survivor",function() return "phase="..S.phase.." wave="..S.wave.." kills="..S.score end)
log("BOOT","version=2.1.0-bot-qa maxPlayers=2")
