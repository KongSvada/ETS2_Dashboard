-- ETS2_Dashboard for Farming Simulator 25
-- Sends what the tractor you drive is doing to the ETS2_Dashboard program on this PC.
-- It only reads values; it changes nothing in the game. Every read is wrapped in pcall,
-- so a value that a future game version renames is left out instead of stopping the game.
--
-- Way out: a named pipe (\\.\pipe\ets2dash_fs25), one JSON line about ten times a second.
-- If the pipe cannot be opened, the same JSON goes to modSettings/FS25_ETS2Dashboard/telemetry.xml twice a second.
-- Structure after "FarmingSimulatorTelemetry" by Marciel Grützmann (MIT).

ETS2Dashboard = {}
ETS2Dashboard.PIPE = "\\\\.\\pipe\\ets2dash_fs25"
ETS2Dashboard.interval = 100        -- ms between lines on the pipe
ETS2Dashboard.fileInterval = 500    -- ms between file writes when the pipe is not there
ETS2Dashboard.retryPipe = 3000      -- ms between attempts to open the pipe
ETS2Dashboard.timer = 0
ETS2Dashboard.sinceRetry = 99999
ETS2Dashboard.pipe = nil

local function try(fn, ...)
    local ok, a, b, c, d = pcall(fn, ...)
    if ok then return a, b, c, d end
    return nil
end

local function jsonString(s)
    s = tostring(s or "")
    s = s:gsub("\\", "\\\\"):gsub("\"", "\\\""):gsub("\n", " "):gsub("\r", " "):gsub("\t", " ")
    return "\"" .. s .. "\""
end

local function encode(v)
    local t = type(v)
    if t == "table" then
        if #v > 0 or next(v) == nil then
            local parts = {}
            for _, x in ipairs(v) do parts[#parts + 1] = encode(x) end
            return "[" .. table.concat(parts, ",") .. "]"
        end
        local parts = {}
        for k, x in pairs(v) do parts[#parts + 1] = jsonString(k) .. ":" .. encode(x) end
        return "{" .. table.concat(parts, ",") .. "}"
    elseif t == "number" then
        if v ~= v or v == math.huge or v == -math.huge then return "0" end
        return string.format("%.3f", v):gsub("%.?0+$", "")
    elseif t == "boolean" then
        return v and "true" or "false"
    end
    return jsonString(v)
end

local function bit(mask, n)
    if mask == nil then return false end
    return math.floor(mask / (2 ^ n)) % 2 == 1
end

function ETS2Dashboard:currentVehicle()
    local v = try(function()
        if g_localPlayer ~= nil and g_localPlayer.getCurrentVehicle ~= nil then return g_localPlayer:getCurrentVehicle() end
    end)
    if v ~= nil then return v end
    v = try(function()
        local ps = g_currentMission.playerSystem
        local p = ps.playersByUserId[g_currentMission.playerUserId]
        return p:getCurrentVehicle()
    end)
    if v ~= nil then return v end
    return try(function() return g_currentMission.controlledVehicle end)
end

function ETS2Dashboard:fillPercent(vehicle, fillType)
    return try(function()
        local idx = vehicle:getConsumerFillUnitIndex(fillType)
        if idx == nil then return nil end
        return vehicle:getFillUnitFillLevelPercentage(idx)
    end)
end

function ETS2Dashboard:implements(vehicle, list, depth)
    if depth > 3 or #list >= 6 then return end
    local attached = try(function() return vehicle:getAttachedImplements() end)
    if attached == nil then return end
    for _, impl in pairs(attached) do
        local o = impl.object
        if o ~= nil then
            local e = { n = try(function() return o:getFullName() end) or try(function() return o:getName() end) or "" }
            e.low = try(function() return o:getIsLowered() end) == true
            e.on = (try(function() return o:getIsTurnedOn() end) or try(function() return o.spec_turnOnVehicle.isTurnedOn end)) == true
            local unfolded = try(function() return o:getIsUnfolded() end)
            e.fold = unfolded == false
            local fill = try(function()
                local units = o:getFillUnits()
                if units == nil or #units == 0 then return nil end
                return o:getFillUnitFillLevelPercentage(1)
            end)
            if fill ~= nil then e.fill = fill end
            list[#list + 1] = e
            self:implements(o, list, depth + 1)
        end
    end
end

function ETS2Dashboard:collect()
    local d = { v = 1 }
    d.paused = try(function() return g_currentMission.paused end) == true
    d.time = try(function()
        local ms = g_currentMission.environment.dayTime
        local m = math.floor(ms / 60000)
        return string.format("%02d:%02d", math.floor(m / 60) % 24, m % 60)
    end) or ""
    d.day = try(function() return g_currentMission.environment.currentDay end) or 0
    d.money = try(function()
        local farm = g_farmManager:getFarmById(g_currentMission:getFarmId())
        return farm.money
    end) or 0

    local vehicle = self:currentVehicle()
    d["in"] = vehicle ~= nil
    if vehicle == nil then return d end

    d.name = try(function() return vehicle:getFullName() end) or try(function() return vehicle:getName() end) or ""
    d.spd = try(function() return vehicle:getLastSpeed() end) or 0
    d.eng = try(function() return vehicle:getIsMotorStarted() end) == true
    d.ai = (try(function() return vehicle:getIsAIActive() end)) == true
    d.wear = try(function() return vehicle:getWearTotalAmount() end) or 0

    local motor = try(function() return vehicle:getMotor() end)
    if motor ~= nil then
        d.rpm = try(function() return motor:getLastRealMotorRpm() end) or try(function() return motor:getLastMotorRpm() end) or 0
        d.rpmMax = try(function() return motor:getMaxRpm() end) or 2200
        local gear, group, _, isAuto = try(function() return motor:getGearInfoToDisplay() end)
        if gear ~= nil then d.gear = tostring(gear) end
        if group ~= nil then d.grp = tostring(group) end
        d.auto = isAuto == true
        d.dir = try(function() return motor.currentDirection end) or try(function() return vehicle.movingDirection end) or 1
    end

    local lights = vehicle.spec_lights
    if lights ~= nil then
        local mask = lights.lightsTypesMask
        d.lights = bit(mask, 0)
        d.wb = bit(mask, 1)
        d.wf = bit(mask, 2)
        d.hi = bit(mask, 3)
        d.turn = lights.turnLightState or 0
        d.beacon = (lights.beaconLightsActive or try(function() return vehicle:getBeaconLightsVisibility() end)) == true
    end

    local drivable = vehicle.spec_drivable
    if drivable ~= nil and drivable.cruiseControl ~= nil then
        d.cc = try(function() return drivable.cruiseControl.state ~= Drivable.CRUISECONTROL_STATE_OFF end) == true
        d.ccSpd = drivable.cruiseControl.speed or 0
    end
    d.hb = try(function() return drivable.doHandbrake end) == true

    local fuel = self:fillPercent(vehicle, FillType.DIESEL)
    d.fuelType = "diesel"
    if fuel == nil then fuel = self:fillPercent(vehicle, FillType.ELECTRICCHARGE); d.fuelType = "electric" end
    if fuel == nil then fuel = self:fillPercent(vehicle, FillType.METHANE); d.fuelType = "methane" end
    d.fuel = fuel or 0
    d.def = self:fillPercent(vehicle, FillType.DEF) or 0

    local list = {}
    self:implements(vehicle, list, 0)
    d.impl = list
    return d
end

function ETS2Dashboard:openPipe()
    if io == nil or io.open == nil then return nil end
    local ok, f = pcall(io.open, ETS2Dashboard.PIPE, "w")
    if ok then return f end
    return nil
end

function ETS2Dashboard:writeFile(line)
    try(function()
        local dir = g_modSettingsDirectory .. "FS25_ETS2Dashboard/"
        createFolder(dir)
        local xml = createXMLFile("ets2dashboard", dir .. "telemetry.xml", "telemetry")
        setXMLString(xml, "telemetry.data", line)
        saveXMLFile(xml)
        delete(xml)
    end)
end

function ETS2Dashboard:loadMap(name)
    self.timer = 0
    self.fileTimer = 0
    print("ETS2_Dashboard: loaded")
end

function ETS2Dashboard:update(dt)
    self.timer = self.timer + dt
    self.sinceRetry = self.sinceRetry + dt
    self.fileTimer = (self.fileTimer or 0) + dt
    if self.timer < self.interval then return end
    self.timer = 0

    local ok, data = pcall(function() return ETS2Dashboard:collect() end)
    if not ok or data == nil then return end
    local line = encode(data)

    if self.pipe == nil and self.sinceRetry >= self.retryPipe then
        self.sinceRetry = 0
        self.pipe = self:openPipe()
    end
    if self.pipe ~= nil then
        local wrote = pcall(function()
            self.pipe:write(line .. "\n")
            self.pipe:flush()
        end)
        if not wrote then
            pcall(function() self.pipe:close() end)
            self.pipe = nil
        end
        return
    end
    if self.fileTimer >= self.fileInterval then
        self.fileTimer = 0
        self:writeFile(line)
    end
end

function ETS2Dashboard:deleteMap()
    if self.pipe ~= nil then pcall(function() self.pipe:close() end) end
    self.pipe = nil
end

addModEventListener(ETS2Dashboard)
