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


-- HandHit -> MultiplayerCommon -> PlungerMultiplayer. No TrialCommon lifecycle.
local race={round=0,players={}}
local net,origin,anchor,previousHand,previousClock
local cooldown,publishClock,nonce=0,0,0
local pending,seenRound,seenStage,seenStatus={},-1,-1,-1
local objects,lastText,panelPosition={},nil,nil
local committed={round=0,players={}}
local recovering=false
local handHistory={}
local function log(event,detail) trace("Plunger",event,detail) end
local function object(name)
    if not objects[name] then objects[name]=GameObject.findGameObject(name) end
    return objects[name]
end
local function integer(value,low,high)
    return type(value)=="number" and value==value and value>=low and value<=high and value%1==0
end
local function finite(value)
    return type(value)=="number" and value==value and math.abs(value)<1000000
end
local function vector(value)
    if type(value)~="table" and type(value)~="userdata" then return false end
    local ok,x,y,z=pcall(function() return value.x,value.y,value.z end)
    return ok and finite(x) and finite(y) and finite(z)
end
local function inside(point,center,half)
    return point and math.abs(point.x-center.x)<=half.x and
        math.abs(point.y-center.y)<=half.y and math.abs(point.z-center.z)<=half.z
end
local function position(player) return player.bodyPosition-origin end
local function inEntry(player)
    return inside(position(player),Vec3.new(0,1.2,4),Vec3.new(3,2.1,2))
end
local function count(mask)
    local total=0
    for i=0,4 do total=total+math.floor(mask/2^i)%2 end
    return total
end
local function findPlayer(id)
    for _,player in ipairs(net:players()) do if player.playerID==id then return player end end
end
local function clearInput(reason)
    if anchor then log("LATCH_CANCEL",reason) end
    anchor=nil; previousHand=nil; cooldown=0
    local marker=object("AimMarker")
    if marker then marker:setVisibility(false) end
end
local function encode(row)
    return Vec3.new(row.id,row.stage,row.status),Vec3.new(row.mask,row.place,row.ack),
        Vec3.new(row.cooldown,row.revision,0)
end
local function decode(a,b,c)
    if not vector(a) or not vector(b) or not vector(c) or not integer(a.x,1,1000000000) or
        not integer(a.y,1,3) or not integer(a.z,1,4) or not integer(b.x,0,31) or
        not integer(b.y,0,4) or not integer(b.z,0,1000000000) or
        c.x<0 or c.x>1 or not integer(c.y,1,1000000000) or c.z~=0 then return end
    if a.z==3 and (a.y~=3 or b.y==0 or count(b.x)<4) then return end
    if a.z==2 and (a.y==3 or count(b.x)<a.y+1) then return end
    return {id=a.x,stage=a.y,status=a.z,mask=b.x,place=b.y,ack=b.z,cooldown=c.x,revision=c.y}
end
local function publish()
    local rows={{1,race.round,0,0}}
    local ids={}
    for id in pairs(race.players) do ids[#ids+1]=id end
    table.sort(ids)
    for slot,id in ipairs(ids) do
        local a,b,c=encode(race.players[id])
        rows[#rows+1]={100+slot,a,b,c}
    end
    net:publish(rows)
end
local function changed(row,event)
    row.revision=row.revision+1
    log(event,"player="..row.id.." stage="..row.stage.." revision="..row.revision)
    local a,b,c=encode(row)
    if not net:signal(1,a,b,c) then log("SIGNAL_QUEUE_FULL","snapshot_recovers") end
    publish()
end
local function snapshot(rows,round)
    local header,decoded,used=nil,{},{}
    for key,row in pairs(rows) do
        if key==1 then
            if header or row[1]~=round or row[2]~=0 or row[3]~=0 then return false end
            header=true
        elseif integer(key,101,104) then
            local value=decode(row[1],row[2],row[3])
            if not value or used[value.id] then log("SNAPSHOT_INVALID"); return false end
            used[value.id]=true; decoded[value.id]=value
        else log("SNAPSHOT_INVALID"); return false end
    end
    if not header then return false end
    committed={round=round,players={}}
    for id,row in pairs(decoded) do
        local copy={}
        for key,value in pairs(row) do copy[key]=value end
        committed.players[id]=copy
    end
    if race.round~=round or recovering then race={round=round,players={}}; recovering=false end
    for id,row in pairs(decoded) do
        local current=race.players[id]
        if not current or row.revision>=current.revision then race.players[id]=row end
    end
    return true
end
local function signal(code,a,b,c,round)
    if code~=1 or round~=race.round then return end
    local row=decode(a,b,c)
    if not row then log("SIGNAL_INVALID"); return end
    local current=race.players[row.id]
    if not current or row.revision>current.revision then race.players[row.id]=row end
end
local function allFinished()
    local total=0
    for _,row in pairs(race.players) do
        total=total+1
        if row.status~=3 and row.status~=4 then return false end
    end
    return total>0
end
local function rememberHand(player)
    local id=player.playerID
    local hand,rotation=player.rightHandPosition,player.rightHandRotation
    if not hand or not rotation then handHistory[id]={}; return end
    local samples=handHistory[id] or {}
    handHistory[id]=samples
    local now=os.clock()
    local previous=samples[#samples]
    local flick=false
    if previous then
        local elapsed=now-previous.time
        if elapsed>0 and elapsed<=.15 then
            local velocity=(hand-previous.hand)/elapsed
            flick=velocity:length()<=20 and velocity:dot(Vec3.rotate(Vec3.new(0,0,1),rotation))>1.4
        end
    end
    samples[#samples+1]={time=now,hand=Vec3.new(hand.x,hand.y,hand.z),flick=flick}
    while samples[1] and now-samples[1].time>3.5 do table.remove(samples,1) end
end
local function releaseEvidence(player,point,initial,stretch)
    local samples=handHistory[player.playerID] or {}
    local now=os.clock()
    for i=#samples,1,-1 do
        local release=samples[i]
        local distance=(point-release.hand):length()
        if now-release.time<=.8 and distance-initial>.17 and math.abs(distance-(initial+stretch))<=.8 then
            for j=i-1,1,-1 do
                local latch=samples[j]
                if latch.flick and math.abs((point-latch.hand):length()-initial)<=.35 and
                    distance-(point-latch.hand):length()>.17 then return release.hand end
            end
        end
    end
end
local function input(player,code,a,b,c)
    if not origin or not net:isAuthority() then return end
    local row=race.players[player.playerID]
    if code==2 then
        if not row or row.status~=2 or a~=row.stage then return end
        row.stage=row.stage+1; row.mask=0; row.status=1; row.cooldown=0
        changed(row,"NEXT_STAGE"); return
    end
    if code==3 then
        if player.playerID~=LocalPlayer.playerID or not allFinished() then return end
        race={players={},round=net:newRound()}
        log("RESTART","round="..race.round); publish(); return
    end
    if code~=1 or not row or row.status~=1 or not integer(a,10,34) or
        not vector(b) or not vector(c) or not integer(c.z,1,1000000000) then return end
    if c.z<=row.ack then traceLimited("Plunger","DUPLICATE_INPUT",tostring(player.playerID)); return end
    if c.z~=row.ack+1 then traceLimited("Plunger","DELAYED_INPUT",tostring(player.playerID)); return end
    row.ack=c.z
    local stage,id=math.floor(a/10),math.floor(a%10)
    local target=object("Anchor_"..id)
    local hand=releaseEvidence(player,b,c.x,c.y)
    local valid=stage==row.stage and id<=4 and target and hand and row.cooldown<=0 and
        c.x>=.05 and c.x<=12 and c.y>.27 and c.y<=3 and
        inside(b,target.position,Vec3.new(.77,1.52,.77)) and
        (b-player.bodyPosition):length()<=14 and
        math.abs((b-hand):length()-(c.x+c.y))<=1.25
    if valid then
        local hit=rayCast(hand,(b-hand):getSafeNormal())
        valid=hit and not hit.player and hit.object and hit.distance<=13.5 and
            inside(hit.point,target.position,Vec3.new(.85,1.6,.85))
        if not valid then log("LAUNCH_OCCLUDED",hit and positionText(hit.point) or "no_hit") end
    end
    if not valid then
        log("LAUNCH_REJECT_DETAIL","target="..a.." initial="..c.x.." stretch="..c.y..
            " observed="..tostring(hand and (b-hand):length()).." cooldown="..row.cooldown)
        changed(row,"LAUNCH_REJECTED"); return
    end
    local bit=2^id
    if math.floor(row.mask/bit)%2==0 then row.mask=row.mask+bit end
    row.cooldown=.45
    changed(row,"LAUNCH_ACCEPTED")
end
net=PortNet.new({tag="SinglePlungerNet",onSnapshot=snapshot,onSignal=signal,onInput=input,
    onAuthority=function(isLocal,previousID)
        clearInput("authority_changed"); pending={}; recovering=true; handHistory={}
        race={round=committed.round,players={}}
        for id,row in pairs(committed.players) do
            local copy={}
            for key,value in pairs(row) do copy[key]=value end
            race.players[id]=copy
        end
        local row=LocalPlayer and race.players[LocalPlayer.playerID]
        nonce=row and row.ack or 0
        log("AUTHORITY_CHANGED","local="..tostring(isLocal).." previous="..tostring(previousID))
    end,onRoster=function(players) log("ROSTER_CHANGED","players="..#players) end,log=log})

local function authorityTick(dt)
    if race.round==0 then race.round=net:newRound(); publish() end
    local active={}
    for _,player in ipairs(net:players()) do
        active[player.playerID]=true
        rememberHand(player)
        if not race.players[player.playerID] and inEntry(player) then
            local total=0
            for _ in pairs(race.players) do total=total+1 end
            if total<4 then
                local row={id=player.playerID,stage=1,mask=0,status=1,place=0,ack=0,cooldown=0,revision=0}
                race.players[player.playerID]=row; changed(row,"JOIN")
            end
        end
    end
    for id,row in pairs(race.players) do
        row.cooldown=math.max(0,row.cooldown-dt)
        if not active[id] and row.status~=4 then row.status=4; changed(row,"LEAVE")
        elseif active[id] and row.status==1 then
            local player=findPlayer(id)
            if count(row.mask)>=row.stage+1 and inside(position(player),Vec3.new(0,1,51),Vec3.new(3,2,2)) then
                if row.stage==3 then
                    local place=1
                    for _,other in pairs(race.players) do place=math.max(place,other.place+1) end
                    row.place=place; row.status=3; changed(row,"FINISH")
                else row.status=2; changed(row,"STAGE_CLEAR") end
            end
        end
    end
    publishClock=publishClock+dt
    if publishClock>=.5 then publishClock=0; publish() end
end
local function panel(row)
    local plate,label=object("HandPanel"),object("HandPanelLabel")
    local nextStage=row and row.status==2
    local enabled=nextStage or net:isAuthority() and allFinished()
    if plate then plate:setVisibility(enabled==true) end
    if label then
        label:setVisibility(enabled==true)
        if enabled then label:setText(nextStage and "HIT FOR NEXT STAGE" or "HIT TO RESTART RACE") end
    end
    if enabled and plate then
        if not panelPosition then panelPosition=LocalPlayer.bodyPosition+Vec3.new(0,.2,.8); clearHandHit() end
        plate.position=panelPosition
        if label then label.position=panelPosition+Vec3.new(0,0,-.09) end
        if handHitsPanel(panelPosition) then net:input(nextStage and 2 or 3,row and row.stage or 0,0,0) end
    else panelPosition=nil; clearHandHit() end
end
local function localMotion(row,dt,elapsed)
    local hand,rotation=LocalPlayer.rightHandPosition,LocalPlayer.rightHandRotation
    if not hand or not rotation or elapsed>.1 then
        traceLimited("Plunger","TRACKING_INTERRUPTED"); clearInput("tracking_interrupted"); return
    end
    local velocity=previousHand and elapsed>0 and (hand-previousHand)/elapsed or Vec3.new(0,0,0)
    previousHand=hand; cooldown=math.max(0,cooldown-dt)
    local direction=Vec3.rotate(Vec3.new(0,0,1),rotation)
    if not anchor and cooldown==0 and velocity:dot(direction)>1.4 and #pending<8 then
        local hit=rayCast(hand,direction)
        if hit and hit.object and not hit.player and hit.distance<=12 then
            for id=0,4 do
                local target=object("Anchor_"..id)
                if target and inside(hit.point,target.position,Vec3.new(.77,1.52,.77)) then
                    anchor={point=hit.point,id=id,initial=(hit.point-hand):length(),time=0}
                    log("LATCH","socket="..id); startVibration(false,.3,.08); break
                end
            end
        end
    end
    if anchor then
        anchor.time=anchor.time+dt
        local stretch=(anchor.point-hand):length()-anchor.initial
        if stretch>.27 then
            local launch=(anchor.point-LocalPlayer.bodyPosition):getSafeNormal()*(5+stretch*4)
            if launch:length()>12 then launch=launch*(12/launch:length()) end
            setPlayerVelocity(launch)
            nonce=nonce+1
            pending[#pending+1]={target=row.stage*10+anchor.id,point=anchor.point,
                data=Vec3.new(anchor.initial,stretch,nonce),retry=0}
            log("LAUNCH_LOCAL","socket="..anchor.id.." op="..nonce)
            startVibration(false,.3,.08); anchor=nil; cooldown=.5
        elseif anchor.time>3 then anchor=nil; log("LATCH_TIMEOUT") end
    end
    local marker=object("AimMarker")
    if marker then marker:setVisibility(anchor~=nil); if anchor then marker.position=anchor.point end end
end
function tick()
    local now=os.clock()
    local elapsed=previousClock and now-previousClock or 0
    previousClock=now
    local dt=math.min(math.max(elapsed,0),.1)
    net:tick(dt)
    if not playerReady("Plunger") then clearInput("not_in_map"); pending={}; return end
    if not origin then local marker=object("PortOrigin"); if marker then origin=marker.position end end
    local text="SYNCING PLUNGER RACE"
    if origin and net.ready then
        if net:isAuthority() then authorityTick(dt) end
        local row=race.players[LocalPlayer.playerID]
        if seenRound~=race.round then
            seenRound=race.round; seenStage=-1; seenStatus=-1; nonce=0; pending={}
            clearInput("round_changed"); log("ROUND",tostring(race.round))
        end
        if row then
            if seenStage~=row.stage then
                seenStage=row.stage; clearInput("stage_changed"); pending={}; nonce=row.ack
                setPlayerPosition(origin+Vec3.new(0,1.2,5),false)
            end
            if seenStatus~=row.status then
                seenStatus=row.status; panelPosition=nil; clearHandHit()
                if row.status~=1 then clearInput("stage_result") end
            end
            nonce=math.max(nonce,row.ack)
            while pending[1] and pending[1].data.z<=row.ack do table.remove(pending,1) end
            if row.status==1 then
                local p=position(LocalPlayer)
                if p.y< -3 or math.abs(p.x)>4 or p.z<1 or p.z>55 then
                    clearInput("out_of_bounds"); setPlayerPosition(origin+Vec3.new(0,1.2,5),false)
                else localMotion(row,dt,elapsed) end
                local request=pending[1]
                if request then
                    request.retry=request.retry-dt
                    if request.retry<=0 then net:input(1,request.target,request.point,request.data); request.retry=.35 end
                end
            end
            text="STAGE "..row.stage.." | SOCKETS "..count(row.mask).."/"..(row.stage+1)
            if row.status==2 then text=text.." | STAGE CLEAR"
            elseif row.status==3 then text="FINISHED | PLACE "..row.place
            elseif row.status==4 then text="LEFT RACE | WAIT FOR NEXT ROUND" end
        else clearInput("waiting_for_entry"); text="PLUNGER RACE | ENTER GREEN ARROWS TO JOIN\nFLICK RIGHT HAND AT SOCKET, THEN PULL BACK" end
        panel(row)
        local ranks={}
        for _,other in pairs(race.players) do if other.place>0 then ranks[#ranks+1]=other end end
        table.sort(ranks,function(a,b) return a.place<b.place end)
        for _,other in ipairs(ranks) do
            local player=findPlayer(other.id)
            text=text.."\n"..other.place..". "..(player and player.playerName or "Player "..other.id)
        end
    else clearInput("syncing") end
    local label=object("PlungerStatus")
    if label and text~=lastText then label:setText(text); lastText=text end
end
function onEvent(tag,data) return net:onEvent(tag,data) end
installDiagnostics("Plunger",function()
    return "round="..race.round.." ready="..tostring(net.ready).." pending="..#pending
end)
reportBoot("Plunger")
