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

build = "1.4.0-mp-qa"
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
        if self.owner and recoveryRows and self.round>0 then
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
        if not self.owner or self.owner.playerID~=LocalPlayer.playerID or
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


-- Authority-owned rules. Player poses come from SDK Players, never a pose stream.
local Fighting = {}
local function length(v) return v:length() end
local function segmentDistance(point, start, finish)
    local delta = finish-start
    local squared = delta:dot(delta)
    local t = squared>0 and math.max(0, math.min(1, (point-start):dot(delta)/squared)) or 0
    return length(point-(start+delta*t))
end
local function sweptArmDistance(start, finish, shoulder, fist)
    local movement,arm=finish-start,fist-shoulder
    local offset=start-shoulder
    local aa,bb,cc=movement:dot(movement),movement:dot(arm),arm:dot(arm)
    local dd,ee=movement:dot(offset),arm:dot(offset)
    local denominator=aa*cc-bb*bb
    if aa<.000001 then return segmentDistance(start,shoulder,fist) end
    if cc<.000001 then return segmentDistance(shoulder,start,finish) end
    local t=denominator>.000001 and math.max(0,math.min(1,(bb*ee-cc*dd)/denominator)) or 0
    local u=(bb*t+ee)/cc
    if u<0 then u=0; t=math.max(0,math.min(1,-dd/aa))
    elseif u>1 then u=1; t=math.max(0,math.min(1,(bb-dd)/aa)) end
    return length(offset+movement*t-arm*u)
end
local function tracked(player)
    return player and player.bodyPosition and player.leftHandPosition and player.rightHandPosition
end
local function hand(player, index)
    if index==1 then return player.leftHandPosition end
    return player.rightHandPosition
end
function Fighting.new()
    return {roster={}, queue={}, fighters={0,0}, hp={10,10}, wins={0,0}, round=1,
        phase=0, remaining=0, revision=0, match=0, ready={}, samples={},
        cooldown={0,0}, stun={0,0}, stop={0,0}, exposed={0,0}, notice=0,
        winner=0, rematch={}, tickTime=0}
end
-- phase 0 solo, 1 countdown, 2 fighting, 3 round break, 4 match result.
-- notice 1 high, 2 middle, 3 block, 4 counter, 5 departure, 6 tracking pause.
function Fighting.slot(state, id)
    for i=1,2 do if state.fighters[i]==id then return i end end
    return 0
end
function Fighting.changed(state, notice)
    state.revision=state.revision+1
    state.notice=notice or 0
end
function Fighting.begin(state, fresh)
    if fresh then state.round=1; state.wins={0,0}; state.match=state.match+1 end
    state.hp={10,10}; state.phase=1; state.remaining=3; state.winner=0
    state.cooldown={0,0}; state.stun={0,0}; state.stop={0,0}; state.exposed={0,0}
    state.samples={}; state.rematch={}
    Fighting.changed(state)
end
function Fighting.roster(state, players)
    local roster, ids = {}, {}
    for _,player in ipairs(players) do
        if not player.isInVStump then roster[player.playerID]=player; table.insert(ids,player.playerID) end
    end
    table.sort(ids)
    local changed=false
    for id in pairs(state.roster) do
        if not roster[id] then state.ready[id]=nil; state.rematch[id]=nil; changed=true end
    end
    for _,id in ipairs(ids) do if not state.roster[id] then changed=true end end
    state.roster=roster
    local departed=false
    for i=1,2 do
        if state.fighters[i]~=0 and (not roster[state.fighters[i]] or not state.ready[state.fighters[i]]) then
            state.fighters[i]=0; departed=true
        end
    end
    -- Preserve existing queue order. Actor IDs order simultaneous new arrivals.
    local queue, queued={},{}
    for _,id in ipairs(state.queue) do
        if roster[id] and state.ready[id] and Fighting.slot(state,id)==0 then
            table.insert(queue,id); queued[id]=true
        end
    end
    for _,id in ipairs(ids) do
        if state.ready[id] and not queued[id] and Fighting.slot(state,id)==0 then table.insert(queue,id) end
    end
    state.queue=queue
    for i=1,2 do
        if state.fighters[i]==0 and #queue>0 then state.fighters[i]=table.remove(queue,1); changed=true end
    end
    if departed then
        state.phase=0; state.samples={}; state.rematch={}; Fighting.changed(state,5)
    end
    if state.fighters[1]~=0 and state.fighters[2]~=0 and state.phase==0 then Fighting.begin(state,true)
    elseif state.fighters[1]==0 or state.fighters[2]==0 then
        if state.phase~=0 then state.phase=0; Fighting.changed(state,5) end
    end
    if changed then Fighting.changed(state,departed and 5 or state.notice) end
    return changed
end
function Fighting.command(state, id, action)
    if not state.roster[id] then return false end
    if action==1 then state.ready[id]=true
    elseif action==2 then state.ready[id]=nil
    elseif action==3 and state.phase==4 and Fighting.slot(state,id)>0 then state.rematch[id]=true
    else return false end
    Fighting.changed(state)
    if state.phase==4 and state.rematch[state.fighters[1]] and state.rematch[state.fighters[2]] then
        Fighting.begin(state,true)
    end
    return true
end
local function finishRound(state, winner)
    state.winner=winner
    if winner>0 then state.wins[winner]=state.wins[winner]+1 end
    if state.wins[1]>=2 or state.wins[2]>=2 or state.round>=3 then
        state.phase=4; state.remaining=0
        state.winner=state.wins[1]==state.wins[2] and 0 or (state.wins[1]>state.wins[2] and 1 or 2)
    else state.phase=3; state.remaining=3 end
    Fighting.changed(state,state.notice)
end
local function guards(defender, attacker, swing, zone)
    local body=defender.bodyPosition
    local direction=(attacker.bodyPosition-body):getSafeNormal()
    local left,right=defender.leftHandPosition-body,defender.rightHandPosition-body
    local raised=zone==1 and .12 or -.35
    if left.y<raised or right.y<raised or left:dot(direction)<.08 or right:dot(direction)<.08 then return false end
    if length(left)>1.15 or length(right)>1.15 then return false end
    -- Approximate forearms with body-relative shoulder anchors and tracked hands.
    local side=Vec3.new(direction.z,0,-direction.x)*.22
    local shoulder=body+Vec3.new(0,.25,0)
    return sweptArmDistance(swing.from,swing.to,shoulder-side,defender.leftHandPosition)<.3 or
        sweptArmDistance(swing.from,swing.to,shoulder+side,defender.rightHandPosition)<.3
end
function Fighting.step(state, dt)
    state.tickTime=state.tickTime+math.max(0,dt)
    local poses={state.roster[state.fighters[1]],state.roster[state.fighters[2]]}
    if state.phase==0 or state.phase==4 then state.samples={}; return end
    if not tracked(poses[1]) or not tracked(poses[2]) or dt<=0 or dt>.1 then
        state.samples={}
        if state.notice~=6 then Fighting.changed(state,6) end
        return
    end
    if state.notice==6 then Fighting.changed(state) end
    state.remaining=math.max(0,state.remaining-dt)
    if state.phase==1 or state.phase==3 then
        state.samples={}
        if state.remaining==0 then
            if state.phase==3 then state.round=state.round+1; Fighting.begin(state,false)
            else state.phase=2; state.remaining=60; Fighting.changed(state) end
        end
        return
    end
    if state.remaining==0 then
        finishRound(state,state.hp[1]==state.hp[2] and 0 or (state.hp[1]>state.hp[2] and 1 or 2)); return
    end
    local swings={ {}, {} }
    for slot=1,2 do
        state.cooldown[slot]=math.max(0,state.cooldown[slot]-dt)
        state.stun[slot]=math.max(0,state.stun[slot]-dt)
        state.stop[slot]=math.max(0,state.stop[slot]-dt)
        state.exposed[slot]=math.max(0,state.exposed[slot]-dt)
        local previous=state.samples[slot]
        local current=poses[slot]
        if previous and length(current.bodyPosition-previous.body)<.8 then
            for index=1,2 do
                local from,to=previous[index],hand(current,index)
                local delta=to-from
                local speed=length(delta)/dt
                -- Tracking jumps and locomotion alone do not count as punches.
                local relative=delta-(current.bodyPosition-previous.body)
                local target=poses[3-slot].bodyPosition
                if speed>1.5 and speed<14 and length(relative)/dt>1.2 and length(to-current.bodyPosition)<1.5 and
                    relative:dot((target-from):getSafeNormal())/dt>.7 then
                    swings[slot][index]={from=from,to=to}
                    if state.cooldown[slot]==0 and state.stun[slot]==0 and state.stop[slot]==0 then state.exposed[slot]=.35 end
                end
            end
        end
        state.samples[slot]={hand(current,1),hand(current,2),body=current.bodyPosition}
    end
    for slot=1,2 do
        local other=3-slot
        if state.cooldown[slot]==0 and state.stun[slot]==0 and state.stop[slot]==0 then
            for index=1,2 do
                local swing=swings[slot][index]
                if swing then
                    local defender=poses[other]
                    local zone=0
                    if segmentDistance(defender.bodyPosition+Vec3.new(0,.55,0),swing.from,swing.to)<.28 then zone=1
                    elseif segmentDistance(defender.bodyPosition,swing.from,swing.to)<.38 then zone=2 end
                    if zone>0 then
                        state.cooldown[slot]=.4
                        if guards(defender,poses[slot],swing,zone) then
                            state.stun[slot]=.5; state.exposed[slot]=.5
                            state.stop={.08,.08}; Fighting.changed(state,3)
                        else
                            local counter=state.exposed[other]>0
                            state.hp[other]=math.max(0,state.hp[other]-(counter and 3 or (zone==1 and 2 or 1)))
                            state.stop={counter and .2 or .08,counter and .2 or .08}
                            Fighting.changed(state,counter and 4 or zone)
                            if state.hp[other]==0 then finishRound(state,slot) end
                        end
                        return
                    end
                end
            end
        end
    end
end

-- Composed after HandHit, MultiplayerCommon and FightingDuel. No TrialCommon.
local duel=Fighting.new()
local network
local origin, label, dummy
local lastClock, lastPublished, lastRevision=nil,0,-1
local entryLatched, lastButton, lastAction=false,false,0
local localRound, localSlot, localRevision=-1,-1,-1
local acceptedRound, signalRevision=0,-1
local feedbackStop=0
local training={hp=3, dummy=5, cycle=0, cooldown=0, stop=0, round=1, result=0, samples=nil}
local function log(event, detail) trace("Fighting",event,detail) end
local function vector(a,b,c) return Vec3.new(a,b,c) end
local function inEntry(player)
    if not origin or not player or not player.bodyPosition then return false end
    local p=player.bodyPosition-origin
    return math.abs(p.x)<=3 and p.y>=-1 and p.y<=3.5 and p.z>=2 and p.z<=6
end
local function finite(value, minimum, maximum, integer)
    return type(value)=="number" and value==value and value>=minimum and value<=maximum and
        (not integer or value==math.floor(value))
end
local function tuple(value, minimum, maximum, integer)
    return (type(value)=="table" or type(value)=="userdata") and finite(value.x,minimum,maximum,integer) and finite(value.y,minimum,maximum,integer) and
        finite(value.z,minimum,maximum,integer)
end
local function stateRows()
    local rows={
        {1,vector(duel.phase,duel.round,duel.match),vector(duel.hp[1],duel.hp[2],duel.remaining),vector(duel.wins[1],duel.wins[2],duel.winner)},
        {2,vector(duel.fighters[1],duel.fighters[2],duel.revision),vector(duel.cooldown[1],duel.cooldown[2],duel.notice),vector(duel.stun[1],duel.stun[2],0)},
        {3,vector(duel.stop[1],duel.stop[2],0),vector(duel.exposed[1],duel.exposed[2],0),#duel.queue},
        {4,vector(training.hp,training.dummy,training.round),vector(training.cycle,training.cooldown,training.stop),training.result}}
    for i,id in ipairs(duel.queue) do table.insert(rows,{10+i,id,0,0}) end
    local ids={}
    for id in pairs(duel.roster) do table.insert(ids,id) end
    table.sort(ids)
    for i,id in ipairs(ids) do
        table.insert(rows,{20+i,id,duel.ready[id] and 1 or 0,duel.rematch[id] and 1 or 0})
    end
    return rows
end
local function applyRows(rows, round)
    -- Decode transaction into a fresh candidate before committing any field.
    local byKey={}
    for key,value in pairs(rows) do
        byKey[key]={key,value[1],value[2],value[3]}
    end
    local a,b,c,t=byKey[1],byKey[2],byKey[3],byKey[4]
    if not a or not b or not c or not t then log("SNAPSHOT_INVALID","missing header"); return false end
    if not tuple(a[2],0,1000000,true) or not finite(a[2].x,0,4,true) or not finite(a[2].y,1,3,true) or
        not tuple(a[3],0,60) or not finite(a[3].x,0,10,true) or not finite(a[3].y,0,10,true) or
        not tuple(a[4],0,3,true) or not finite(a[4].z,0,2,true) or
        not tuple(b[2],0,1000000000,true) or not tuple(b[3],0,6) or not finite(b[3].z,0,6,true) or
        not tuple(b[4],0,.5) or not tuple(c[2],0,.2) or not tuple(c[3],0,.5) or not finite(c[4],0,4,true) or
        not tuple(t[2],0,20,true) or not finite(t[2].z,1,3,true) or not tuple(t[3],0,4) or not finite(t[4],0,2,true) then
        log("SNAPSHOT_INVALID","bounds"); return false
    end
    if round<acceptedRound or (round==acceptedRound and b[2].z<signalRevision) then
        log("STATE_DELAYED","older than combat signal"); return false
    end
    local candidate=Fighting.new()
    candidate.phase=a[2].x; candidate.round=a[2].y; candidate.match=a[2].z
    candidate.hp={a[3].x,a[3].y}; candidate.remaining=a[3].z
    candidate.wins={a[4].x,a[4].y}; candidate.winner=a[4].z
    candidate.fighters={b[2].x,b[2].y}; candidate.revision=b[2].z
    candidate.cooldown={b[3].x,b[3].y}; candidate.notice=b[3].z
    candidate.stun={b[4].x,b[4].y}; candidate.stop={c[2].x,c[2].y}; candidate.exposed={c[3].x,c[3].y}
    if candidate.fighters[1]~=0 and candidate.fighters[1]==candidate.fighters[2] then return false end
    for _,player in ipairs(network:players()) do candidate.roster[player.playerID]=player end
    for key,row in pairs(byKey) do
        if key>=21 and key<=24 then
            if not finite(row[2],1,1000000000,true) or not finite(row[3],0,1,true) or not finite(row[4],0,1,true) then return false end
            candidate.ready[row[2]]=row[3]==1; candidate.rematch[row[2]]=row[4]==1
        elseif key>=11 and key<=14 then
            if not finite(row[2],1,1000000000,true) then return false end
            candidate.queue[key-10]=row[2]
        elseif key>4 then return false end
    end
    if #candidate.queue~=c[4] then return false end
    duel=candidate
    acceptedRound=round; signalRevision=math.max(signalRevision,candidate.revision)
    training.hp=t[2].x; training.dummy=t[2].y; training.round=t[2].z
    training.cycle=t[3].x; training.cooldown=t[3].y; training.stop=t[3].z; training.result=t[4]; training.samples=nil
    log("STATE_APPLIED","revision="..duel.revision.." phase="..duel.phase)
    return true
end
local function command(player, code)
    if not player or not duel.roster[player.playerID] then return end
    local id=player.playerID
    if code==1 and inEntry(player) then
        local count=0; for _,ready in pairs(duel.ready) do if ready then count=count+1 end end
        if not duel.ready[id] and count>=4 then return end
        duel.ready[id]=true; Fighting.changed(duel); log("JOIN_QUEUE","player="..id)
    elseif code==2 then
        duel.ready[id]=nil; duel.rematch[id]=nil; Fighting.changed(duel); log("LEAVE_MATCH","player="..id)
    elseif code==3 and duel.phase==4 and Fighting.slot(duel,id)>0 then
        duel.rematch[id]=true; Fighting.changed(duel)
        if duel.rematch[duel.fighters[1]] and duel.rematch[duel.fighters[2]] then
            network:newRound(); Fighting.begin(duel,true); log("REMATCH","match="..duel.match)
        end
    elseif code==3 and duel.phase==0 and training.result>0 then
        training={hp=3,dummy=5,cycle=0,cooldown=0,stop=0,round=1,result=0}; Fighting.changed(duel)
    end
end
local function combatSignal(code,a,b,c,round)
    if code~=1 or not tuple(a,0,1000000000,true) or not tuple(b,0,60) or not tuple(c,0,3,true) or
        not finite(a.y,1,4,true) or not finite(a.z,0,4,true) or
        not finite(b.x,0,10,true) or not finite(b.y,0,10,true) or not finite(c.z,0,2,true) then return end
    if round~=acceptedRound and not network:isAuthority() then network:requestSync(); return end
    if a.x<=signalRevision then return end
    signalRevision=a.x
    if not network:isAuthority() then
        duel.revision=a.x; duel.notice=a.y; duel.phase=a.z
        duel.hp={b.x,b.y}; duel.remaining=b.z; duel.wins={c.x,c.y}; duel.winner=c.z
    end
    if Fighting.slot(duel,LocalPlayer.playerID)>0 then
        feedbackStop=a.y==4 and .2 or .08
        startVibration(true,.45,feedbackStop); startVibration(false,.45,feedbackStop)
    end
    log("COMBAT_SIGNAL","revision="..a.x.." notice="..a.y)
end
network=PortNet.new({tag="FightingMP", onSnapshot=applyRows, onInput=command,
    onSignal=combatSignal, onAuthority=function(isLocal,previous)
        duel.samples={}; training.samples=nil
        if isLocal then lastRevision=-1; log("AUTHORITY_RESUME","previous="..previous) end
    end, log=log})
local function solo(dt)
    local player=LocalPlayer
    if not dummy or not player.leftHandPosition or not player.rightHandPosition or not player.bodyPosition then training.samples=nil; return end
    if dt<=0 or dt>.1 or training.result>0 then training.samples=nil; return end
    if training.stop>0 then training.stop=math.max(0,training.stop-dt); training.samples=nil; return end
    training.cooldown=math.max(0,training.cooldown-dt); training.cycle=training.cycle+dt
    local windup=training.cycle>math.max(.8,2-training.round*.3)
    dummy:setColor(windup and vector(1,.1,.1) or vector(.3,.5,.8))
    for index=1,2 do
        local position=index==1 and player.leftHandPosition or player.rightHandPosition
        local previous=training.samples and training.samples[index]
        if previous and training.cooldown==0 then
            local speed=(position-previous):length()/dt
            if speed>1.5 and speed<14 and (position-dummy.position):length()<.9 then
                training.dummy=math.max(0,training.dummy-(windup and 2 or 1)); training.cooldown=.4; training.stop=windup and .2 or .08
                log(windup and "TRAINING_COUNTER" or "TRAINING_PUNCH"); startVibration(index==1,.3,.08)
                if training.dummy<=0 then
                    training.round=training.round+1
                    if training.round>3 then training.round=3; training.result=1
                    else training.dummy=3+training.round*2; training.cycle=0 end
                end
                Fighting.changed(duel); break
            end
        end
    end
    training.samples={player.leftHandPosition,player.rightHandPosition}
    if training.cycle>math.max(.8,2-training.round*.3)+.6 then
        training.cycle=0
        if (player.bodyPosition-dummy.position):length()<2 then
            local toward=(dummy.position-player.bodyPosition):getSafeNormal()
            local left,right=player.leftHandPosition-player.bodyPosition,player.rightHandPosition-player.bodyPosition
            if left.y>-.15 and right.y>-.15 and left:dot(toward)>.1 and right:dot(toward)>.1 and left:length()<1 and right:length()<1 then
                training.cooldown=.5; log("TRAINING_BLOCK")
            else training.hp=training.hp-1; log("TRAINING_HIT") end
            if training.hp<=0 then training.result=2 end
            Fighting.changed(duel)
        end
    end
end
local function display()
    local slot=Fighting.slot(duel,LocalPlayer.playerID)
    local count=0; for _ in pairs(duel.roster) do count=count+1 end
    if dummy then dummy:setVisibility(count<=1) end
    if network.ready and slot>0 and duel.phase==1 and (localRound~=network.round or localSlot~=slot or localRevision~=duel.match*10+duel.round) then
        setPlayerPosition(origin+vector(slot==1 and -1.1 or 1.1,1.2,10.65),false)
        localRound=network.round; localSlot=slot; localRevision=duel.match*10+duel.round
    elseif slot==0 and localSlot>0 then
        setPlayerPosition(origin+vector(4,1.2,5),false); localSlot=0
    end
    if not label then return end
    if not network.ready then label:setText("FIGHTING | SYNCING ROOM"); return end
    if count<=1 then
        label:setText("SOLO TRAINING | HP "..training.hp.." | DUMMY "..training.dummy.." | ROUND "..training.round..
            (training.result>0 and "\nRIGHT A TO REPLAY" or "\nPUNCH FAST | RED = COUNTER | BOTH HANDS FRONT = BLOCK")); return
    end
    local names={}
    for i=1,2 do local p=duel.roster[duel.fighters[i]]; names[i]=p and p.playerName or "WAITING" end
    local role=slot>0 and ("FIGHTER "..slot) or "SPECTATOR | ENTER GREEN AREA TO QUEUE"
    for i,id in ipairs(duel.queue) do if id==LocalPlayer.playerID then role="SPECTATOR | QUEUE "..i end end
    local notices={[0]="",[1]="HIGH HIT",[2]="MID HIT",[3]="BLOCK | ATTACKER STUN",[4]="COUNTER",[5]="PLAYER LEFT",[6]="TRACKING PAUSED"}
    local phase=duel.phase==1 and ("START IN "..math.ceil(duel.remaining)) or
        duel.phase==3 and "ROUND BREAK" or duel.phase==4 and
        ((duel.winner==0 and "DRAW" or (names[duel.winner].." WINS")).." | BOTH PRESS RIGHT A TO REMATCH") or
        duel.phase==0 and "WAITING FOR TWO READY FIGHTERS" or ("ROUND "..duel.round.." | "..math.ceil(duel.remaining).."s")
    label:setText(role.."\n"..names[1].." HP "..duel.hp[1].." ["..duel.wins[1].."] vs "..
        names[2].." HP "..duel.hp[2].." ["..duel.wins[2].."]\n"..phase.."\n"..(notices[duel.notice] or "").."\nLEFT SECONDARY TO LEAVE")
end
function onEvent(tag,data) network:onEvent(tag,data) end
function tick()
    local now=os.clock(); local dt=lastClock and now-lastClock or 0; lastClock=now
    network:tick(dt)
    if not LocalPlayer then return end
    if LocalPlayer.isInVStump then
        lastClock=nil; feedbackStop=0; entryLatched=false; return
    end
    if not origin then
        local marker=GameObject.findGameObject("PortOrigin")
        if not marker then traceOnce("Fighting","ORIGIN_MISSING"); return end
        origin=marker.position; label=GameObject.findGameObject("FightingStatus"); dummy=GameObject.findGameObject("Opponent")
    end
    if network:isAuthority() and network.ready then
        Fighting.roster(duel,network:players())
        local count=0; for _ in pairs(duel.roster) do count=count+1 end
        local before=duel.revision
        if count<=1 then solo(dt) else training.samples=nil; Fighting.step(duel,dt) end
        if count>1 and duel.revision~=before then
            log(duel.notice==6 and "TRACKING_PAUSED" or "DUEL_CHANGED",
                "revision="..duel.revision.." phase="..duel.phase.." notice="..duel.notice)
        end
        if duel.revision~=before then
            log(duel.notice==6 and "TRACKING_PAUSED" or "RULE_STATE",
                "revision="..duel.revision.." phase="..duel.phase.." notice="..duel.notice)
        end
        if count>1 and duel.revision~=before and duel.notice>=1 and duel.notice<=4 then
            local sent=network:signal(1,vector(duel.revision,duel.notice,duel.phase),
                vector(duel.hp[1],duel.hp[2],duel.remaining),vector(duel.wins[1],duel.wins[2],duel.winner))
            if not sent then log("SIGNAL_BACKPRESSURE","snapshot recovery") end
        end
        if duel.revision~=lastRevision or now-lastPublished>=.5 then
            network:publish(stateRows()); lastRevision=duel.revision; lastPublished=now
        end
    end
    local entry=inEntry(LocalPlayer)
    if network.ready and entry and not entryLatched then
        entryLatched=network:input(1,0,0,0)
    elseif not entry then entryLatched=false end
    local buttons=PlayerInput
    local button=buttons and (buttons.leftSecondaryButton or buttons.rightPrimaryButton)
    if network.ready and button and not lastButton and now-lastAction>.5 then
        network:input(buttons.leftSecondaryButton and 2 or 3,0,0,0); lastAction=now
    end
    lastButton=button
    if feedbackStop>0 then
        feedbackStop=math.max(0,feedbackStop-math.max(0,math.min(dt,.1)))
        setPlayerVelocity(vector(0,0,0))
    end
    display()
end
installDiagnostics("Fighting",function() return "multiplayer phase="..duel.phase.." revision="..duel.revision end)
reportBoot("Fighting")
