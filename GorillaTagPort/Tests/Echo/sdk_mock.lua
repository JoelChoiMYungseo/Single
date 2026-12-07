
local mt={}; mt.__index=mt
Vec3={new=function(x,y,z) return setmetatable({x=x,y=y,z=z},mt) end}
function mt.__add(a,b) return Vec3.new(a.x+b.x,a.y+b.y,a.z+b.z) end
function mt.__sub(a,b) return Vec3.new(a.x-b.x,a.y-b.y,a.z-b.z) end
function mt.__mul(a,b) return Vec3.new(a.x*b,a.y*b,a.z*b) end
function mt.__div(a,b) return Vec3.new(a.x/b,a.y/b,a.z/b) end
function mt:length() return math.sqrt(self.x*self.x+self.y*self.y+self.z*self.z) end
function mt:dot(b) return self.x*b.x+self.y*b.y+self.z*b.z end
function mt:getSafeNormal() local n=self:length(); return n>0 and self/n or Vec3.new(0,0,0) end
clock=0; os.clock=function() return clock end
objects={}; teleports=0; vibrations=0
function create(name,x,y,z)
    local object={position=Vec3.new(x,y,z),visible=true,collision=true}
    function object:setVisibility(value) self.visible=value end
    function object:setText(value) self.text=value end
    objects[name]=object
    return object
end
GameObject={findGameObject=function(name) return objects[name] end}
function setPlayerPosition(position,keepVelocity) teleports=teleports+1; LocalPlayer.bodyPosition=position end
function startVibration() vibrations=vibrations+1 end
function place(x,y,z)
    LocalPlayer={bodyPosition=Vec3.new(x,y,z),velocity=Vec3.new(0,0,0),
        leftHandPosition=Vec3.new(-.3,1,5),rightHandPosition=Vec3.new(.3,1,5),
        leftHandRotation={},rightHandRotation={},isInVStump=false}
end
