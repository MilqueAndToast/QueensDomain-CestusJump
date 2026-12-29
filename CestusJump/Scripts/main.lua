-- Configure Cestus Jump in the game's bindings menu. Both devices start unbound.
local debugLog = true

local UE = require("UEHelpers")
local itemPath = "/Game/Items/Weapons/Cestus/Cestus_Item.Cestus_Item"
local playerPath = "/Game/Player/FS_PlayerChar.FS_PlayerChar_C"
local blocked = {
    "AttackBlocked", "WeaponsAreSwapping", "FLyingSwordBlockingAttacks",
    "QuickTeleporting", "Teleporting", "DoingQuickInteraction", "Dashing",
    "Resting", "NormalAttackCharging", "AttackPressed", "AltAttackPressed"
}

local function valid(obj)
    return obj ~= nil and obj:IsValid()
end

local function same(a, b)
    return valid(a) and valid(b) and a:GetAddress() == b:GetAddress()
end

local function attempt()
    -- Resolve against the possessed pawn on every press, including after respawns.
    local pc = UE.GetPlayerController()
    if not valid(pc) or not pc:IsLocalPlayerController() then return "no local controller" end
    local player = pc.Pawn
    local class = StaticFindObject(playerPath)
    if not valid(player) or not valid(class) or not player:IsA(class) then return "no player" end
    local ui = StaticFindObject("/Script/FB_Utils.Default__FB_BPHelpers")
    local gameplay = UE.GetGameplayStatics()
    if not valid(ui) or not valid(gameplay) then return "missing input helpers" end
    if gameplay:IsGamePaused(player) ~= false or ui:IsInUIInputMode(player) ~= false then
        return "paused or in UI"
    end
    if valid(player.CurrentShopMenu) or valid(player.CurrentSaveMenu) then return "menu open" end
    if player:AreWeaponsDisabled() ~= false then return "weapons disabled" end
    for _, field in ipairs(blocked) do
        if player[field] ~= false then return "blocked by " .. field end
    end
    local held = player.CurrentInHandWeapon
    if not valid(held) or not valid(player.Arms) or not valid(player.WeaponSelection) then
        return "weapon system not ready"
    end

    local save = StaticFindObject("/Script/QueensDomain.Default__FS_SaveGameUtils")
    local item = StaticFindObject(itemPath)
    if not valid(item) or not valid(save) then return "missing item or inventory helper" end
    local count = save:GetInventoryItemCount(player, item)
    if type(count) ~= "number" or not (count >= 1) then return "Cestus not in inventory" end

    -- The game's lookup registers the script on demand without selecting a slot.
    -- Its Blueprint out parameter is named Value.
    local out = {}
    player:GetWeaponScriptFromWeaponItem(item, out)
    local weapon = out.Value
    if not valid(weapon) or weapon:GetClass():GetFName():ToString() ~= "Cestus_WeaponScript_C"
        or not same(weapon.ItemData, item) or not same(weapon.PlayerRef, player)
        or not same(weapon:GetOwner(), player) or not same(pc.Pawn, player)
        or not same(player.CurrentInHandWeapon, held) or not valid(weapon.AltMontage) then
        return "Cestus script not ready"
    end
    -- Leave the hitbox, animation notify, launch, cooldown and landing reset to the game.
    if weapon.DidInAirAltAlready ~= false then return "waiting for landing" end
    weapon:AltAttackPressed()
    if weapon.DidInAirAltAlready == true then return "Cestus attack accepted" end
    return "Cestus attack requested, no activation flag"
end

local function log(message)
    print("[CestusJump] " .. tostring(message) .. "\n")
end

-- Query the same action state as the game's weapon logic. It resolves both
-- binding slots and gamepad keys, including changes made while playing.
local controller, input, actionName
local down, nextLookup, lastError = false, 0, nil
local function update()
    if not valid(controller) or not valid(input) then
        down = false
        if nextLookup > 0 then
            nextLookup = nextLookup - 1
            return
        end
        nextLookup = 30
        controller = UE.GetPlayerController()
        input = StaticFindObject("/Script/FB_Utils.Default__FB_InputSubsystem")
        if not valid(controller) or not valid(input) then return end
        actionName = FName("CestusJump")
        log("tracking CestusJump")
    end
    local pressed = input:IsInputActionKeyDown(controller, actionName, {})
    if type(pressed) ~= "boolean" then error("unexpected action state") end
    local edge = pressed and not down
    down = pressed
    if edge then
        local result = attempt()
        if debugLog then log(result) end
    end
end

LoopInGameThreadAfterFrames(1, function()
    local ok, reason = pcall(update)
    if not ok and reason ~= lastError then
        lastError = reason
        log(reason)
    end
end)
log("ready for menu binding")
