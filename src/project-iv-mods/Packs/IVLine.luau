-- Project IV / IV Line • GenryTheFox / NeoTeam
-- VISE Luau, offline story profile. N / LB + D-pad right.
local UI = require("ui_kit")
local World = require("world_helpers")
local Car = require("vehicle_helpers")
local notify = UI.notify
local snapshot = nil
local slow = false
local stopped = false
local selectedWeather = nil
local selectedSea = -1
local function sea(level)
    if World.set_ocean_beaufort(level,level>=0) then selectedSea=level return true end
    return false
end
local lastPose = nil
local ownedPose = nil
local function skyChange(key)
    if World.set_weather(key,true) then selectedWeather=key return true end
    return false
end
local function currentPed()
    if not vise.native.available() then return nil end
    local ok,p=pcall(vise.native.call,"PLAYER::PLAYER_PED_ID","->h")
    if not ok or not vise.native.handle_valid(p) then return nil end
    return p
end
local function stopPose()
    local p=ownedPose
    if not p then return true end
    if p~=currentPed() then ownedPose=nil return true end
    local ok,active=pcall(vise.native.call,"PED::IS_PED_USING_ANY_SCENARIO","h,b->b",p,false)
    if not ok then return false end
    if active and not pcall(vise.native.call,"TASK::CLEAR_PED_TASKS","h,b,b->",p,true,false) then return false end
    ownedPose=nil
    return true
end
local function pose(row)
    if not row then notify("Сначала выбери анимацию") return end
    local p=currentPed()
    if not p or Car.current_vehicle() then notify("Выйди из машины и дождись загрузки мира") return end
    if not stopPose() then notify("Не удалось остановить предыдущую позу") return end
    local checked,taken=pcall(vise.native.call,"PED::IS_PED_USING_ANY_SCENARIO","h,b->b",p,false)
    if not checked or taken then notify("Персонаж занят. Повтори позже.") return end
    local ok=pcall(vise.native.call,"TASK::TASK_START_SCENARIO_IN_PLACE_HASH","h,u32,i32,b,u32,f32,b->",p,row[2],-1,true,0,-1,false)
    if ok then
        ownedPose=p
        lastPose=row
        notify("Запрошено: "..row[1])
    else notify("Сценарий недоступен") end
end
local actions={
    --@picked
}
if #actions==0 then
    actions={{"Скрестить руки",0x03F4C5C7},{"Медитация",0x49A7A885},{"На пляже · лицом вниз",0xE2BCA31D},{"На пляже · на спине",0xB8843E57}}
end
local poseRows={
    UI.action("Остановить",function() if not stopPose() then notify("Повтори после загрузки") end end),
    UI.action("Повторить последнюю",function() pose(lastPose) end)
}
for _,item in ipairs(actions) do
    local row=item
    table.insert(poseRows, UI.action(row[1],function() pose(row) end))
end
local poses=UI.menu("Анимации",poseRows,{footer="IV Line"})
local garageRun = nil
-- Garage medals live in VISE storage. They never write the title's character stats.
local function number(key)
    local v=vise.storage.get("ivline."..key)
    return if type(v)=="number" and v>=0 then v else 0
end
local best = number("best")
if best==0 then best=nil end
local races=number("races")
local night=number("night")
local function rank()
    if races>=5 and best and best<=12 and night>0 then return "Профессионал" end
    if races>=3 then return "Пилот" end
    if races>=1 then return "Водитель" end
    return "Новичок"
end
local function finish(t)
    local previous=rank()
    best=math.min(best or math.huge,t)
    races+=1
    local ok,h=World.get_clock()
    if ok and (h>=21 or h<6) then night+=1 end
    vise.storage.set("ivline.best",best)
    vise.storage.set("ivline.races",races)
    vise.storage.set("ivline.night",night)
    local prefix=if previous==rank() then "0 — 100" else rank()
    notify(string.format("%s    %.2f с     /     Рекорд    %.2f с",prefix,t,best))
end

local function saveClock()
    if snapshot then return true end
    local ok,h,m,s = World.get_clock()
    if ok then snapshot = {h,m,s} end
    return ok
end
local function release()
    stopPose()
    local ok = World.cleanup_modified()
    selectedWeather=nil
    selectedSea=-1
    slow = false
    stopped = false
    if snapshot and World.set_clock(snapshot[1],snapshot[2],snapshot[3],true) then snapshot=nil end
    notify(if ok and not snapshot then "IV Line  /  Время и погода снова в игре" else "Повтори сброс после загрузки")
end
local function scene(name,hh,mm,sky)
    return UI.action(name,function()
        if not saveClock() then notify("Дождись загрузки мира") return end
        local timeOk=World.set_clock(hh,mm,0,true)
        local weatherOk=skyChange(sky)
        notify(if timeOk and weatherOk then name else "Сцена применена частично. Доступен сброс.")
    end)
end
local function withCar(fn)
    return function()
        local v=Car.current_vehicle()
        if not v then notify("Сначала сядь в машину") return end
        if not fn(v) then notify("Машина сейчас недоступна") end
    end
end
local garage=UI.menu("Гараж",{
    UI.action("Починить и вымыть",withCar(function(v) return Car.repair(v,true,true) end)),
    UI.action("Только мойка",withCar(Car.clean)),
    UI.action("Поставить на колёса",withCar(Car.flip_upright)),
    UI.action("Разгон   0 — 100 км/ч",withCar(function(v)
        local ok,k=Car.get_speed_kmh(v)
        if not ok then return false end
        if k>1 then notify("Остановись перед замером") return true end
        garageRun={vehicle=v,elapsed=0,started=false,tick=0}
        notify("Таймер включится при старте")
        return true
    end)),
    UI.action("Лучшее время",function() notify(if best then string.format("0 — 100    %.2f с",best) else "Пока нет заездов") end),
    UI.action("Отменить замер",function() garageRun=nil end)
},{footer="IV Line  /  01"})
local scenes=UI.menu("Режиссёр",{
    scene("Восход в Кис   06:12",6,12,"clear"),
    scene("Жаркий полдень   12:40",12,40,"extrasunny"),
    scene("Последний луч   18:47",18,47,"clouds"),
    scene("Ночной ливень   23:15",23,15,"rain"),
    UI.action("Стоп часов / продолжить",function()
        if World.pause_clock(not stopped) then stopped=not stopped end
        notify(if stopped then "Часы остановлены" else "Часы идут")
    end),
    UI.action("Замедление ×4 / обычная скорость",function()
        local ok=World.set_time_scale(if slow then 1 else 0.25)
        if ok then slow=not slow end
        notify(if slow then "Скорость 25%" else "Обычная скорость")
    end),
    UI.action("Сбросить сцену",release)
},{footer="IV Line  /  02"})
local weather={}
for _,row in ipairs({{"Чистое небо","clear"},{"Облака","clouds"},{"Пасмурно","overcast"},{"Туман","fog"},{"Морось","drizzle"},{"Дождь","rain"},{"Гроза","thunder"},{"Ливень с грозой","thunderstorm"},{"Ураган","hurricane"}}) do
    local name,key=row[1],row[2]
    table.insert(weather,UI.action(name,function() if not skyChange(key) then notify("Погода пока недоступна") end end))
end
table.insert(weather,UI.action("Вернуть смену погоды",function() World.reset_weather() selectedWeather=nil end))
local skies=UI.menu("Погода",weather,{footer="IV Line  /  03"})
local function seaAction(title,level)
    return UI.action(title,function() if not sea(level) then notify("Управление волнами недоступно") end end)
end
local ocean=UI.menu("Океан и шторм",{
    seaAction("Штиль",0),
    seaAction("Лёгкое волнение",3),
    seaAction("Крупные волны",7),
    seaAction("Штормовое море",10),
    seaAction("Максимум волн",12),
    UI.action("Грозовой фронт",function() skyChange("thunderstorm") sea(8) end),
    UI.action("Тропический ураган",function() skyChange("hurricane") sea(12) end),
    UI.action("Вспышка молнии",function() World.trigger_lightning() end),
    seaAction("Вернуть волны игре",-1),
    UI.action("Сбросить погоду и море",function() World.reset_weather() selectedWeather=nil sea(-1) end)
},{footer="IV Line"})
local showBadge=true
local career=UI.menu("Карьера водителя",{
    UI.action("Мой ранг",function() notify(rank().."    /    Заездов: "..races.."    /    Ночью: "..night) end),
    UI.action("Как повысить ранг",function() notify("1 заезд — водитель, 3 — пилот. Для профи — 5 заездов, ночной финиш и рекорд до 12 с.") end),
    UI.action("Ночной зачёт",function() notify("Финишируй с 21:00 до 06:00. Ночных заездов: "..night) end)
},{footer="IV Line  /  04"})
local preferences=UI.menu("Настройки",{
    UI.toggle("Значок ранга",true,function(v) showBadge=v end),
    UI.action("Клавиши",function() notify("N — меню, U — быстрый выбор, Backspace — назад") end),
    UI.action("Сбросить сцену",release)
},{footer="IV Line  /  05"})
-- Keep the capture independent from story saves. Restore only our own selections.
local takeRows={}
for i=1,3 do
    local k="ivline.take."..i.."."
    local label="Дубль "..i
    table.insert(takeRows,UI.action(label.."    Сохранить",function()
        local ok,h,m,s=World.get_clock()
        if not ok then notify("Дождись загрузки мира") return end
        vise.storage.set(k.."clock",h*3600+m*60+s)
        vise.storage.set(k.."weather",selectedWeather or "")
        vise.storage.set(k.."sea",selectedSea)
        vise.storage.set(k.."pose",if ownedPose and lastPose then lastPose[2] else 0)
        vise.storage.set(k.."slow",slow)
        vise.storage.set(k.."stop",stopped)
        notify(string.format("%s    %02d:%02d",label,h,m))
    end))
    table.insert(takeRows,UI.action(label.."    Повторить",function()
        local clock=vise.storage.get(k.."clock")
        if type(clock)~="number" or clock<0 or clock>=86400 then notify("Этот дубль пуст") return end
        if not saveClock() then notify("Дождись загрузки мира") return end
        if not World.set_clock(math.floor(clock/3600),math.floor(clock/60)%60,clock%60,true) then notify("Время недоступно") return end
        local sky=vise.storage.get(k.."weather")
        if type(sky)=="string" and sky~="" then skyChange(sky)
        else World.reset_weather() selectedWeather=nil end
        local b=vise.storage.get(k.."sea")
        sea(if type(b)=="number" and b>=0 and b<=12 then b else -1)
        local pause=vise.storage.get(k.."stop")==true
        if World.pause_clock(pause) then stopped=pause end
        local slowMotion=vise.storage.get(k.."slow")==true
        if World.set_time_scale(if slowMotion then 0.25 else 1) then slow=slowMotion end
        local id=vise.storage.get(k.."pose")
        if id==0 then stopPose() notify(label) return end
        for _,item in ipairs(actions) do if item[2]==id then pose(item) return end end
        notify("Верни анимацию в подборку для этого дубля")
    end))
end
table.insert(takeRows,UI.action("Сбросить сцену",release))
local takes=UI.menu("Второй дубль",takeRows,{footer="IV Line"})
local menu=UI.menu("IV LINE",{
    UI.submenu("01    Гараж",garage),
    UI.submenu("02    Анимации",poses),
    UI.submenu("03    Режиссёр",scenes),
    UI.submenu("04    Второй дубль",takes),
    UI.submenu("05    Погода",skies),
    UI.submenu("06    Океан и шторм",ocean),
    UI.submenu("07    Карьера",career),
    UI.submenu("08    Настройки",preferences),
    UI.action("Закрыть",function(m) m:close() end)
},{footer="NEOTEAM     /     PROJECT IV"})
-- Keep the SDK's input/navigation stack. Only replace this trainer's drawing.
local function compact(self,top)
    if not top then return end
    local D=UI.draw
    local white,black,pale={251,251,254,1},{5,7,13,1},{141,201,255,1}
    local w,h=416,40
    local x=math.floor(46-26*(1-(self.open_t or 1))^3)
    local y=45
    local function text(s,xx,yy,size,c,face,align,limit)
        UI.text(s,xx,yy,{size=size,color=c,face=face or "plain",align=align or "left",max_width=limit or w-30,capline=true})
    end
    local function box(xx,yy,ww,hh,c) D.rect(xx,yy,ww,hh,c) end
    local n=#self.rows
    box(x+3,y+4,w,142+n*h+37,{0,0,0,0.22})
    for i=0,25 do
        local t=i/25
        box(x+16*i,y,16,104,{18+62*t,63+9*t,121+61*t,1})
    end
    text("IV LINE",x+17,y+24,57,white,"condensed")
    text("NEOTEAM",x+w-16,y+64,15,{217,224,255,1},"bold","right")
    y+=104
    box(x,y,w,38,black)
    text(if self==menu then "PROJECT IV" else self.title,x+13,y+11,19,pale,"bold")
    text(string.format("%02d / %02d",self.selected,n),x+w-14,y+11,18,white,"plain","right")
    y+=38
    for i,row in ipairs(self.rows) do
        local chosen=i==self.selected
        local ink=if chosen then black else white
        box(x,y,w,h,if chosen then white else {5,7,13,0.76})
        local label=string.gsub(row.label,"^%d%d%s+","")
        text(label,x+14,y+12,21,ink,if chosen then "bold" else "plain","left",w-60)
        if row.kind=="submenu" then
            text(">",x+w-14,y+11,21,ink,"bold","right")
        elseif row.kind=="toggle" then
            text(if row.value then "Вкл" else "Выкл",x+w-14,y+12,18,ink,"bold","right")
        end
        y+=h
    end
    box(x,y,w,37,{5,7,13,0.95})
    box(x,y,w,2,{109,173,248,1})
    text(if showBadge then rank() else "IV Line",x+14,y+12,17,pale,"bold")
    text("Enter  /  Backspace",x+w-14,y+12,16,white,"plain","right")
end
for _,screen in ipairs({menu,garage,scenes,skies,ocean,career,preferences,poses,takes}) do
    screen.blur=false
    screen.draw=compact
end
UI.mods_key=nil
UI.register("IV Line",menu,{desc="Гараж, съёмка и погода"})
UI.open_with(menu,{key="N",pad={"LB","DPAD_RIGHT"}})
local wheel=UI.wheel({"Рассвет","Полдень","Закат","Ливень","Мойка","Сброс"},function(i)
    if i==5 then withCar(Car.clean)() return end
    if i==6 then release() return end
    local preset=({{6,12,"clear"},{12,40,"extrasunny"},{18,47,"clouds"},{23,15,"rain"}})[i]
    if preset and saveClock() then
        World.set_clock(preset[1],preset[2],0,true)
        skyChange(preset[3])
    end
end,{title="IV LINE"})
UI.open_with(wheel,{key="U"})
UI.hud(function(dt)
    local run=garageRun
    if not run then return end
    if Car.current_vehicle()~=run.vehicle then garageRun=nil return end
    local ok,k=Car.get_speed_kmh(run.vehicle)
    if not ok then garageRun=nil return end
    if run.started then run.elapsed+=dt elseif k>1 then run.started=true end
    UI.text(string.format("%03d km/h    %.2f s",math.floor(k),run.elapsed),UI.width()-270,75,{size=23})
    if k>=100 and run.started then
        finish(run.elapsed)
        garageRun=nil
    end
end)
if type(vise.on_unload)=="function" then vise.on_unload(function() pcall(stopPose) end) end
vise.on_tick(UI.tick)
