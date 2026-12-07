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
        if self.owner and self.owner.playerID==LocalPlayer.playerID and self.latest then
            self.donation={rows=self.latest,index=0,sequence=self.sequence+1,term=self.term,round=self.round}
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
        self.recoveryFrame=nil
        self.recoveryDone=nil
    end
    self.settle=self.settle+dt
    if self.settle>=1 and self.authorityNotice~=nil and not self.recovering then
        if elected.playerID==LocalPlayer.playerID then
            self.ready=true
        end
        self.recovering=false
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
        self:emit(self:packet(4,0,0,0,0,0))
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
                self:log("NET_AUTHORITY_RECOVERY","donor="..player.playerID.." round="..round)
            end
            self.recoveryFrame=nil
        end
        return true
    end
    if kind==4 then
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
        if self.options.onSnapshot and self.options.onSnapshot(frame.rows,round)==false then
            self.ready=false
            self:requestSync()
        end
        self:log("NET_SNAPSHOT","round="..round.." revision="..seq)
    end
    return true
end

-- HandHit + MultiplayerCommon + Cart. Boards and remote poses are SDK-owned.
local Cart={phase=1,level=1,remaining=0,racers={},round=0,revision=0}
local limits={90,65,45}
local origin,label,net
local lastClock,receivedAt,publishedAt=nil,0,-10
local previousTrigger,entered,placed=false,false,nil
local nextIntent=0
local dirty=true
local function log(event,detail) trace("Cart",event,detail) end
local function inside(p,c,h)
 return p and math.abs(p.x-c.x)<=h.x and math.abs(p.y-c.y)<=h.y and math.abs(p.z-c.z)<=h.z
end
local function spawn(slot)
 return Vec3.new(-2.1+(slot-1)*1.4,5-(6-35)*.13165,6)
end
local function findRacer(id)
 for _,r in ipairs(Cart.racers) do if r.player.playerID==id then return r end end
end
local function changed(event,detail)
 dirty=true; Cart.revision=Cart.revision+1; log(event,detail)
end
local function phaseSignal()
 if not net:signal(1,Vec3.new(Cart.phase,Cart.level,Cart.remaining),Cart.revision,0) then
  log("SIGNAL_QUEUE_FULL","snapshot recovery")
 end
end
local function snapshot()
 local rows={{1,Cart.phase,Cart.level,Cart.remaining},{2,Cart.revision,0,0}}
 for _,r in ipairs(Cart.racers) do
  table.insert(rows,{10+r.slot,r.player.playerID,Vec3.new(r.gate,r.status,r.rank),Vec3.new(r.ready,r.finish,0)})
 end
 return rows
end
local function finite(n) return type(n)=="number" and n==n and math.abs(n)<1000000 end
local function integer(n,a,b) return finite(n) and n%1==0 and n>=a and n<=b end
local function vector(value)
 local ok,x,y,z=pcall(function() return value.x,value.y,value.z end)
 return ok and finite(x) and finite(y) and finite(z)
end
local function playerByID(id)
 for _,p in ipairs(net:players()) do if p.playerID==id then return p end end
 return {playerID=id,playerName="P"..id}
end
local function apply(rows,round)
 local header,revision=rows[1],rows[2]
 if not header or not revision or not integer(revision[1],0,1000000) then return end
 if round==Cart.round and revision[1]<Cart.revision then log("SNAPSHOT_BEFORE_SIGNAL","ignored"); return end
 if not integer(header[1],1,4) or not integer(header[2],1,3) or not finite(header[3]) or header[3]<0 or header[3]>90 then return end
 local racers,ids={},{ }
 for key,row in pairs(rows) do
  if key~=1 and key~=2 then
   if not integer(key,11,14) then return end
   local id,s,e=row[1],row[2],row[3]
   if not integer(id,1,1000000) or ids[id] or not vector(s) or not vector(e) then return end
   if not integer(s.x,0,3) or not integer(s.y,0,5) or not integer(s.z,0,4) or not integer(e.x,0,1) or e.y<0 or e.y>90 then return end
   ids[id]=true
   table.insert(racers,{player=playerByID(id),slot=key-10,gate=s.x,status=s.y,rank=s.z,ready=e.x,finish=e.y})
  end
 end
 if #racers>4 then return end
 table.sort(racers,function(a,b) return a.slot<b.slot end)
 Cart.phase=header[1]; Cart.level=header[2]; Cart.remaining=header[3]
 Cart.racers=racers; Cart.round=round; Cart.revision=revision[1]; receivedAt=os.clock()
end
local function signal(code,state,revision,unused,round)
 if code~=1 or round~=Cart.round or not vector(state) or not integer(revision,0,1000000) or revision<Cart.revision then return end
 if not integer(state.x,1,4) or not integer(state.y,1,3) or state.z<0 or state.z>90 then return end
 Cart.phase=state.x; Cart.level=state.y; Cart.remaining=state.z
 if Cart.phase==3 then
  for _,r in ipairs(Cart.racers) do if r.status==0 then r.status=1 end end
 end
 Cart.revision=revision; receivedAt=os.clock()
 log("PHASE_SIGNAL","phase="..Cart.phase.." revision="..revision)
end
local function input(player,code,a,b,c)
 if not net:isAuthority() or not origin or player.isInVStump or not player.bodyPosition then return end
 local p=player.bodyPosition-origin
 local r=findRacer(player.playerID)
 if code==1 and Cart.phase==1 and not r and #Cart.racers<4 and inside(p,Vec3.new(0,1.2,4),Vec3.new(3,2.1,2)) then
  local used={}
  for _,entry in ipairs(Cart.racers) do used[entry.slot]=true end
  local slot=1
  while used[slot] do slot=slot+1 end
  table.insert(Cart.racers,{player=player,slot=slot,gate=0,status=0,rank=0,ready=0,finish=0})
  changed("JOIN","player="..player.playerID.." slot="..slot)
 elseif code==2 and r and Cart.phase==1 and inside(p,spawn(r.slot),Vec3.new(1,2,1.6)) then
  r.ready=1; changed("READY","player="..player.playerID)
 elseif code==3 and Cart.phase==4 and inside(p,Vec3.new(0,1.2,4),Vec3.new(3,2.1,2)) then
  Cart.phase=1; Cart.remaining=0; Cart.racers={}; Cart.level=Cart.level%3+1
  Cart.round=net:newRound(); changed("RESTART","round="..Cart.round)
 end
end
net=PortNet.new({tag="SingleCartNet",onInput=input,onSnapshot=apply,onSignal=signal,
 onAuthority=function(isLocal,previousID)
  receivedAt=os.clock(); dirty=true
  log("AUTHORITY","local="..tostring(isLocal).." previous="..tostring(previousID))
 end,
 onRoster=function(players) log("ROSTER","count="..#players) end,log=log})
local function simulate(dt)
 local present={}
 for _,p in ipairs(net:players()) do present[p.playerID]=p end
 -- A temporarily missing pose must not turn an SDK room member into a DNF.
 for _,p in ipairs(Players or {}) do
  if p and not p.isInVStump then present[p.playerID]=p end
 end
 local racers={}
 for _,r in ipairs(Cart.racers) do
  local p=present[r.player.playerID]
  if p then r.player=p; table.insert(racers,r)
  elseif Cart.phase==1 then changed("LEAVE","player="..r.player.playerID)
  else
   if r.status<2 then r.status=4; changed("DNF_LEFT","player="..r.player.playerID) end
   table.insert(racers,r)
  end
 end
 Cart.racers=racers
 if Cart.phase==1 then
  local ready=#racers>=2
  for _,r in ipairs(racers) do if r.ready~=1 then ready=false end end
  if ready then Cart.phase=2; Cart.remaining=5; changed("COUNTDOWN","racers="..#racers); phaseSignal() end
  return
 end
 Cart.remaining=math.max(0,Cart.remaining-dt)
 if Cart.phase==2 then
  local count=0
  for _,r in ipairs(racers) do if r.status==0 then count=count+1 end end
  if count<2 then Cart.phase=4; Cart.remaining=0; changed("COUNTDOWN_CANCELLED","active="..count)
  elseif Cart.remaining<=0 then
   Cart.phase=3; Cart.remaining=limits[Cart.level]
   for _,r in ipairs(racers) do if r.status==0 then r.status=1 end end
   changed("START","level="..Cart.level); phaseSignal()
  end
  return
 end
 if Cart.phase~=3 then return end
 local active=0
 table.sort(racers,function(a,b) return a.slot<b.slot end)
 for _,r in ipairs(racers) do
  if r.status==1 then
   local player=present[r.player.playerID]
   local p=player and player.bodyPosition and player.bodyPosition-origin
   if Cart.remaining<=0 then r.status=3; changed("TIMEOUT","player="..r.player.playerID)
   elseif p and (p.y< -3 or math.abs(p.x)>5 or p.z<1 or p.z>75) then
    r.status=5; changed("DNF_BOUNDS","player="..r.player.playerID)
   elseif p then
    local index=r.gate+1
    local z=20+(index-1)*20
    if index<=3 and inside(p,Vec3.new(index%2==1 and -1.4 or 1.4,5-(z-35)*.13165,z),Vec3.new(1.5,2,2)) then
     r.gate=index; changed("GATE","player="..r.player.playerID.." gate="..index)
    end
    if r.gate==3 and inside(p,Vec3.new(0,1,68),Vec3.new(4,2,3)) then
     local rank=1
     for _,other in ipairs(racers) do if other.status==2 then rank=rank+1 end end
     r.status=2; r.rank=rank; r.finish=limits[Cart.level]-Cart.remaining
     changed("FINISH","player="..r.player.playerID.." rank="..rank)
    elseif r.gate<3 and inside(p,Vec3.new(0,1,68),Vec3.new(4,2,3)) then
     traceLimited("Cart","FINISH_BLOCKED","player="..r.player.playerID.." gate="..r.gate)
    end
   else traceLimited("Cart","BODY_TRACKING_LOST","player="..r.player.playerID) end
   if r.status==1 then active=active+1 end
  end
 end
 if active==0 then Cart.phase=4; Cart.remaining=0; changed("RESULTS","level="..Cart.level); phaseSignal() end
end
function tick()
 local now=os.clock()
 local dt=lastClock and math.max(0,now-lastClock) or 0
 lastClock=now
 net:tick(dt)
 if not playerReady("Cart") then entered=false; placed=nil; return end
 if not origin then
  local marker=GameObject.findGameObject("PortOrigin")
  if not marker then traceOnce("Cart","OBJECT_MISSING","PortOrigin"); return end
  origin=marker.position
 end
 if net:isAuthority() then
  simulate(dt)
  if dirty or now-publishedAt>=.5 then net:publish(snapshot()); dirty=false; publishedAt=now end
 end
 if not net.ready then return end
 local r=findRacer(LocalPlayer.playerID)
 local body=LocalPlayer.bodyPosition-origin
 local inEntry=inside(body,Vec3.new(0,1.2,4),Vec3.new(3,2.1,2))
 if inEntry and now>=nextIntent then
  if Cart.phase==1 and not r then net:input(1,0,0,0); nextIntent=now+.6
  elseif Cart.phase==4 and not entered then net:input(3,0,0,0); nextIntent=now+.6 end
 end
 entered=inEntry
 if r and r.status==0 and placed~=Cart.round..":"..r.slot then
  setPlayerPosition(origin+spawn(r.slot),false)
  placed=Cart.round..":"..r.slot; log("LOCAL_STAGING","slot="..r.slot)
 elseif not r then placed=nil end
 local pressed=PlayerInput and PlayerInput.rightTrigger and PlayerInput.rightTrigger>=.8 or false
 if pressed and not previousTrigger and r and Cart.phase==1 then net:input(2,0,0,0) end
 previousTrigger=pressed
 local displayed=math.max(0,Cart.remaining-(net:isAuthority() and 0 or now-receivedAt))
 if r and Cart.phase==2 and displayed>0 and not inside(body,spawn(r.slot),Vec3.new(.8,2,.8)) then
  setPlayerPosition(origin+spawn(r.slot),false)
 end
 if r and r.status>=3 and placed~="result:"..Cart.round then
  setPlayerPosition(origin+Vec3.new((r.slot-2.5)*1.3,1.2,1.25),false)
  placed="result:"..Cart.round
 end
 label=label or GameObject.findGameObject("CartStatus")
 local text="CART MULTIPLAYER  "..#Cart.racers.."/4\n"
 if Cart.phase==1 then text=text.."FOLLOW GREEN ARROWS TO JOIN\nTAKE YOUR BOARD, RIGHT TRIGGER TO READY"
 elseif Cart.phase==2 then text=text.."START IN "..math.ceil(displayed)
 elseif Cart.phase==3 then text=text.."L"..Cart.level.."  TIME "..math.ceil(displayed)
 else text=text.."RESULTS - RETURN TO GREEN ARROWS FOR NEXT RACE" end
 for _,entry in ipairs(Cart.racers) do
  local status=entry.status==2 and "#"..entry.rank or entry.status>=3 and "DNF" or
   entry.status==0 and (entry.ready==1 and "READY" or "GET BOARD") or entry.gate.."/3"
  text=text.."\n"..entry.slot.." "..entry.player.playerName.." "..status
 end
 if not r and Cart.phase~=1 then text=text.."\nSPECTATING - JOIN NEXT RACE" end
 if label then label:setText(text) else traceOnce("Cart","OBJECT_MISSING","CartStatus") end
end
function onEvent(tag,data) net:onEvent(tag,data) end
installDiagnostics("Cart",function() return "phase="..Cart.phase.." racers="..#Cart.racers.." level="..Cart.level end)
reportBoot("Cart")
