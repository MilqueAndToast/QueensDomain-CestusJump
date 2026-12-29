-- Run from the project root under Lua 5.4. These are mocked engine calls.
local function object(fields)
    local o = fields or {}
    o.IsValid = function(self) return not self.invalid end
    o.GetAddress = function(self) return self end
    return o
end

local item, playerClass = object(), object()
local pc = object({IsLocalPlayerController = function(self) return not self.remote end})
local save = object({GetInventoryItemCount = function(_, p, i)
    assert(i == item and p == pc.Pawn)
    return p.count
end})
local ui = object({IsInUIInputMode = function(_, p) return p.ui end})
local gameplay = object({IsGamePaused = function(_, p) return p.paused end})
local registry = {
    ["/Game/Items/Weapons/Cestus/Cestus_Item.Cestus_Item"] = item,
    ["/Game/Player/FS_PlayerChar.FS_PlayerChar_C"] = playerClass,
    ["/Script/QueensDomain.Default__FS_SaveGameUtils"] = save,
    ["/Script/FB_Utils.Default__FB_BPHelpers"] = ui
}
function StaticFindObject(path) return registry[path] end
package.preload.UEHelpers = function()
    return { GetPlayerController = function() return pc end, GetGameplayStatics = function() return gameplay end }
end
local tick, pressed
function FName(name) return name end
function LoopInGameThreadAfterFrames(frames, callback)
    assert(frames == 1 and not tick)
    tick = callback
end
registry["/Script/FB_Utils.Default__FB_InputSubsystem"] = object({
    IsInputActionKeyDown = function(_, controller, name, out)
        assert(controller == pc and name == "CestusJump" and type(out) == "table")
        return pressed
    end
})
local last
local report = print
print = function(s) last = s end
dofile("CestusJump/Scripts/main.lua")
assert(last:find("ready for menu binding"))
local flags = {"AttackBlocked","WeaponsAreSwapping","FLyingSwordBlockingAttacks","QuickTeleporting",
    "Teleporting","DoingQuickInteraction","Dashing","NormalAttackCharging","Resting","AttackPressed","AltAttackPressed"}
local function fresh()
    item.invalid, save.invalid, pc.remote = false, false, false
    local p = object({count=1, paused=false, ui=false, disabled=false, Arms=object(), WeaponSelection=object(),
        CurrentInHandWeapon=object(), lookups=0, calls=0})
    for _, flag in ipairs(flags) do p[flag] = false end
    pc.Pawn = p
    function p:IsA(c) return c == playerClass end
    function p:AreWeaponsDisabled() return self.disabled end
    local w = object({PlayerRef=p, ItemData=item, AltMontage=object(), DidInAirAltAlready=false,
        class="Cestus_WeaponScript_C", owner=p})
    function w:GetClass() return self end
    function w:GetFName() return self end
    function w:ToString() return self.class end
    function w:GetOwner() return self.owner end
    function w:AltAttackPressed() p.calls=p.calls+1 self.DidInAirAltAlready=true end
    function p:GetWeaponScriptFromWeaponItem(i, out)
        assert(i == item and self.count > 0)
        p.lookups=p.lookups+1
        out.Value = w
    end
    return p,w
end
local tests = 0
local function press(p, message, delta)
    local held, before = p.CurrentInHandWeapon, p.calls
    last = ""
    pressed = false
    tick()
    assert(p.calls == before)
    pressed = true
    tick()
    local first = last
    tick()
    assert(last == first, "holding the binding triggered another attempt")
    assert(last:find(message,1,true), last .. " expected " .. message)
    assert(p.CurrentInHandWeapon == held and p.calls == before + (delta or 0))
    tests = tests + 1
end
local p,w = fresh()
press(p,"attack accepted",1)
press(p,"waiting for landing")
w.DidInAirAltAlready=false -- simulated game landing reset
press(p,"attack accepted",1)
p.count=0
press(p,"not in inventory")
assert(p.lookups==3)
p,w=fresh()
p.CurrentInHandWeapon=w
press(p,"attack accepted",1)
for _,flag in ipairs(flags) do
    p=fresh()
    p[flag]=true
    press(p,"blocked by " .. flag)
    assert(p.lookups==0)
end
for _,case in ipairs({
    {"no player",function() pc.Pawn=nil end},
    {"no local",function() pc.remote=true end},
    {"paused",function(q) q.paused=true end},
    {"paused",function(q) q.ui=true end},
    {"disabled",function(q) q.disabled=true end},
    {"menu open",function(q) q.CurrentShopMenu=object() end},
    {"menu open",function(q) q.CurrentSaveMenu=object() end},
    {"not ready",function(q) q.Arms=nil end},
    {"not ready",function(q) q.CurrentInHandWeapon=nil end},
    {"missing item",function() item.invalid=true end},
    {"missing item",function() save.invalid=true end},
    {"not in inventory",function(q) q.count=0 end},
    {"not in inventory",function(q) q.count=true end},
    {"not ready",function(_,s) s.class="Other" end},
    {"not ready",function(_,s) s.owner=object() end},
    {"not ready",function(_,s) s.ItemData=object() end},
    {"not ready",function(_,s) s.PlayerRef=object() end},
    {"not ready",function(_,s) s.AltMontage=nil end},
    {"not ready",function(_,s) s.invalid=true end},
    {"not ready",function(q) q.GetWeaponScriptFromWeaponItem=function() end end},
    {"test error",function(q) q.GetWeaponScriptFromWeaponItem=function() error("test error") end end}
}) do
    p,w=fresh()
    case[2](p,w)
    press(p,case[1])
end
p=fresh()
press(p,"attack accepted",1)
report("PASS " .. tests .. " mocked key presses")
