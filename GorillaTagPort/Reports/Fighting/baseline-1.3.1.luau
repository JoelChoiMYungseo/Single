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

-- Shared LOCAL trial lifecycle. This deliberately does not synchronize private challenges.
-- Compose this before a game rule file; never attach this fragment alone.
local Trial = {level=1, state="ready", time=0, score=0, health=3, objects={}}
local lastClock, lastText = nil, nil
local prevLeft, prevRight = nil, nil
local origin = nil
local zero = Vec3.new(0,0,0)
local entryCenter = Vec3.new(0, 1.2, 4)
local entryHalfSize = Vec3.new(3, 2.1, 2)
local function object(name)
    if Trial.objects[name] == nil then
        Trial.objects[name] = GameObject.findGameObject(name)
        if Trial.objects[name] == nil then traceOnce(Trial.name, "OBJECT_MISSING", name) end
    end
    return Trial.objects[name]
end
local function show(text)
    local label = object(Trial.name .. "Status")
    if label ~= nil and text ~= lastText then label:setText(text); lastText=text end
end
local function cap(v, maximum)
    local length = v:length()
    if length > maximum then return v * (maximum / length) end
    return v
end
local function inside(p, centre, half)
    return math.abs(p.x-centre.x)<=half.x and math.abs(p.y-centre.y)<=half.y and math.abs(p.z-centre.z)<=half.z
end
local function world(x,y,z) return origin+Vec3.new(x,y,z) end
local function localBody() return LocalPlayer.bodyPosition-origin end
local function forward(left)
    local rotation=left and LocalPlayer.leftHandRotation or LocalPlayer.rightHandRotation
    if rotation==nil then return nil end
    return Vec3.rotate(Vec3.new(0,0,1), rotation)
end
local function aim(left, range)
    local hand = left and LocalPlayer.leftHandPosition or LocalPlayer.rightHandPosition
    local direction=forward(left)
    if hand == nil or direction==nil then traceOnce(Trial.name, "AIM_POSE_MISSING"); return nil end
    local hit = rayCast(hand, direction)
    if hit == nil or hit.object == nil or hit.player ~= nil or hit.distance > range then
        traceOnce(Trial.name, "AIM_NO_TARGET", left and "left" or "right")
        return nil
    end
    return hit
end
local function vibrate(left) startVibration(left,.3,.08) end
function Trial.finish()
    if Trial.state ~= "running" then return end
    Trial.state="clear"
    trace(Trial.name, "CLEAR", "L" .. Trial.level .. " score=" .. Trial.score)
    Trial.panelPosition = LocalPlayer.bodyPosition + Vec3.new(0, .2, .8)
    clearHandHit()
    vibrate(true); vibrate(false)
end
function Trial.fail(reason)
    trace(Trial.name, "FAIL", "L" .. Trial.level .. " " .. (reason or "health_depleted") .. " pos=" .. positionText(localBody()))
    Trial.state="failed"
    setPlayerPosition(world(0, 1.2, 1.25), false)
    clearHandHit()
end
local function begin()
    trace(Trial.name, "START", "L" .. Trial.level)
    Trial.state="running"; Trial.time=0; Trial.score=0; Trial.health=3
    prevLeft=nil; prevRight=nil
    clearHandHit()
    setPlayerPosition(origin+(Trial.start or Vec3.new(0,1.2,5)),false)
    Trial.reset()
    trace(Trial.name, "RESET_DONE", "L" .. Trial.level)
end
local function panel(action)
    local plate, label = object("HandPanel"), object("HandPanelLabel")
    if not plate or not label then return false end
    local position = Trial.panelPosition or world(0, 1.2, 4)
    if action ~= Trial.panelAction then
        Trial.panelAction = action
        plate:setVisibility(action ~= nil)
        label:setVisibility(action ~= nil)
        if action then
            trace(Trial.name, "PANEL_READY", action .. " pos=" .. positionText(position - origin))
            plate.position = position
            label.position = position + Vec3.new(0, 0, -.09)
            label:setText(action)
        end
    end
    if action and handHitsPanel(position) then
        trace(Trial.name, "PANEL_HIT", action)
        return true
    end
    if action then
        traceLimited(Trial.name, "PANEL_WAIT", "action=" .. action .. " body=" .. positionText(localBody()))
    end
    return false
end
function tick()
    traceOnce(Trial.name, "FIRST_TICK")
    if not playerReady(Trial.name) then
        lastClock=nil; prevLeft=nil; prevRight=nil; clearHandHit(); return
    end
    if origin==nil then
        local marker=object("PortOrigin")
        if marker==nil then show("MAP ORIGIN MISSING - REBUILD MAP"); return end
        origin=marker.position
        trace(Trial.name, "ORIGIN_READY", positionText(origin))
    end
    local now=os.clock()
    local elapsed=lastClock and now-lastClock or 0
    lastClock=now
    -- Never interpret tracking resume or a long stall as a sword/punch/throw.
    local validMotion=elapsed>0 and elapsed<=.1
    if elapsed>.1 then traceLimited(Trial.name, "MOTION_SKIPPED", "elapsed=" .. elapsed) end
    local dt=math.min(math.max(elapsed,0),.05)
    Trial.dt=dt
    Trial.leftVelocity=validMotion and prevLeft and LocalPlayer.leftHandPosition and
        cap((LocalPlayer.leftHandPosition-prevLeft)/elapsed,12) or zero
    Trial.rightVelocity=validMotion and prevRight and LocalPlayer.rightHandPosition and
        cap((LocalPlayer.rightHandPosition-prevRight)/elapsed,12) or zero
    prevLeft=LocalPlayer.leftHandPosition; prevRight=LocalPlayer.rightHandPosition
    if Trial.state=="ready" then
        if inside(localBody(), entryCenter, entryHalfSize) then
            trace(Trial.name, "ENTRY_START", positionText(localBody()))
            begin()
        else
            traceOnce(Trial.name, "WAIT_ENTRY")
        end
        show(Trial.help)
        return
    end
    if Trial.state=="clear" then
        show(Trial.level<3 and "LEVEL CLEAR" or "ALL 3 LEVELS CLEAR")
        if panel(Trial.level<3 and "HIT FOR NEXT LEVEL" or "HIT TO REPLAY") then
            Trial.level=Trial.level%3+1; begin(); panel(nil)
        end
        return
    end
    if Trial.state=="failed" then
        if inside(localBody(), entryCenter, entryHalfSize) then begin()
        else show("TRY AGAIN - FOLLOW GREEN ARROWS") end
        return
    end
    local p=localBody()
    if p.y < -3 or math.abs(p.x)>Trial.width or p.z<1 or p.z>Trial.depth then Trial.fail("out_of_bounds"); return end
    Trial.time=Trial.time+dt
    local score, health = Trial.score, Trial.health
    Trial.update(dt)
    if score ~= Trial.score or health ~= Trial.health then
        trace(Trial.name, "PROGRESS", "L" .. Trial.level .. " score=" .. Trial.score .. " hp=" .. Trial.health)
    end
    if Trial.state=="running" then show("L"..Trial.level.." | "..Trial.hud()) end
end

-- Name and rules are assigned by the following game fragment before tick runs.
installDiagnostics(function() return Trial.name end, function()
    return "map="..tostring(Trial.name).." state="..Trial.state.." level="..Trial.level..
        " score="..Trial.score.." hp="..Trial.health.." origin="..tostring(origin~=nil)
end)

-- Explicit single-player training opponent, NOT completed network PvP.
Trial.name="Fighting"; Trial.width=13; Trial.depth=29
Trial.help="FIGHT TRAINING: APPROACH DUMMY, PUNCH FAST.\nRED WINDUP: COUNTER! HOLD BOTH HANDS IN FRONT TO BLOCK. 3 TRAINING ROUNDS."
local enemyHP,phase,cycle,stun,hitstop,punchCooldown,notice=5,0,0,0,0,0,""
function Trial.reset()
 enemyHP=3+Trial.level*2; phase=0; cycle=0; stun=0; hitstop=0; punchCooldown=0; notice=""
 local e=object("Opponent"); if e then e.position=world(0,1,10) end
end
function Trial.update(dt)
 local enemy=object("Opponent")
 if not enemy or not LocalPlayer.leftHandPosition or not LocalPlayer.rightHandPosition then return end
 if hitstop>0 then hitstop=math.max(0,hitstop-dt); return end
 stun=math.max(0,stun-dt); punchCooldown=math.max(0,punchCooldown-dt)
 local p=LocalPlayer.bodyPosition
 local distance=(enemy.position-p):length()
 cycle=cycle+dt
 local windup=cycle>math.max(.8,2-Trial.level*.3)
 enemy:setColor(windup and Vec3.new(1,.1,.1) or Vec3.new(.3,.5,.8))
 if stun==0 and punchCooldown==0 then
  for i=1,2 do
   local hand=i==1 and LocalPlayer.leftHandPosition or LocalPlayer.rightHandPosition
   local speed=i==1 and Trial.leftVelocity:length() or Trial.rightVelocity:length()
   if speed>1.5 and inside(hand,enemy.position,Vec3.new(.55,1,.55)) then
    enemyHP=enemyHP-(windup and 2 or 1); punchCooldown=.4
    hitstop=windup and .3 or .06; notice=windup and "COUNTER!" or "HIT"
    trace(Trial.name, windup and "COUNTER" or "PUNCH", "dummy_hp=" .. enemyHP)
    vibrate(i==1); break
   end
  end
 end
 if enemyHP<=0 then Trial.finish(); return end
 if hitstop>0 then return end
 if cycle>math.max(.8,2-Trial.level*.3)+.6 then
  cycle=0
  if distance<2 then
   local left=LocalPlayer.leftHandPosition-p; local right=LocalPlayer.rightHandPosition-p
   local toward=(enemy.position-p):getSafeNormal()
   local blocked=left.y>-.15 and right.y>-.15 and left:dot(toward)>.1 and right:dot(toward)>.1 and left:length()<1 and right:length()<1
   if blocked then stun=.5; notice="BLOCK - STUN 0.5s"; trace(Trial.name, "BLOCK"); vibrate(true)
   else Trial.health=Trial.health-1; notice="HIT TAKEN"; vibrate(false) end
  end
 end
 if Trial.health<=0 then Trial.fail() end
end
function Trial.hud() return "TRAINING | HP "..Trial.health.." | DUMMY "..enemyHP.." | "..notice end

reportBoot(Trial.name)
