// IV Line 2.0. Time/weather presets, reusable shots, driver challenge.
#include "ivline.h"
namespace line {
namespace {
constexpr uint64_t wavesCommand=0x077EC09603F21411ULL; // WATER::_OVERRIDE_OCEAN_BEAUFORT_SCALE
int sea=-1;
int lastHour=-1,lastMinute=0;
bool timing=false,rolling=false;
Vehicle testCar;
double began=0,best=0;
int total=0,nights=0;
const char* title(){return total>=5 && nights && best>0 && best<=12?"Мастер гонок":total>=3?"Пилот":total?"Водитель":"Новичок";}
void seaState(int n){
    if(n<-1||n>12||!game::nativeOk(wavesCommand))return;
    vh::invoke<void>(wavesCommand,n,n>=0?TRUE:FALSE);
    sea=n;
}
void startTime(int h,int m){
    if(lastHour<0){lastHour=CLOCK::GET_CLOCK_HOURS();lastMinute=CLOCK::GET_CLOCK_MINUTES();}
    CLOCK::SET_CLOCK_TIME(h,m,0,FALSE);
}
void scene(int h,int m,const char* sky,int state){
    if(!game::me().valid())return;
    startTime(h,m);weather::applyName(sky);seaState(state);
}
void restore(){
    if(lastHour>=0)CLOCK::SET_CLOCK_TIME(lastHour,lastMinute,0,FALSE);
    lastHour=-1; weather::reset();if(sea!=-1)seaState(-1);
}
void take(int slot,bool capture){
    if(!game::me().valid())return util::notify("Сначала загрузи мир");
    const auto path=folder()+L"take-"+std::to_wstring(slot)+L".ini";
    util::Ini cfg;
    if(capture){
        cfg.seti("hour",CLOCK::GET_CLOCK_HOURS());cfg.seti("minute",CLOCK::GET_CLOCK_MINUTES());
        cfg.seti("sea",sea);cfg.set("sky",std::to_string(uint32_t(MISC::GET_NEXT_WEATHER_TYPE_HASH_NAME())));
        cfg.set("pose",std::to_string(anims::linePose()));
        util::notify(cfg.save(path,"# IV Line")?"Дубль записан":"Ошибка записи");
    }else{
        if(!cfg.load(path))return util::notify("Пустой слот");
        int h=cfg.geti("hour",-1),m=cfg.geti("minute",-1);
        if(h<0||h>=24||m<0||m>=60)return util::notify("Проверь данные дубля");
        startTime(h,m);seaState(cfg.geti("sea",-1));
        const auto w=uint32_t(std::strtoul(cfg.get("sky","0").c_str(),nullptr,10));
        if(w){weather::reset();MISC::SET_CURR_WEATHER_STATE(w,w,0.0f,TRUE);}
        if(!game::vehicle().valid())anims::lineRestore(unsigned(std::strtoul(cfg.get("pose","0").c_str(),nullptr,10)));
        util::notify("Дубль %d · %02d:%02d",slot,h,m);
    }
}
}
void studioTick(double now){
    if(!timing)return;
    if(!testCar.valid()||game::vehicle()!=testCar||!game::driverSeat()){timing=false;return;}
    float speed=ENTITY::GET_ENTITY_SPEED(testCar)*3.6f;
    if(!rolling){if(speed>1){began=now;rolling=true;}return;}
    if(speed>=100){
        timing=false;
        const double t=now-began;
        if(t<=0)return;
        best=best>0?std::min(t,best):t;
        ++total;int h=CLOCK::GET_CLOCK_HOURS();if(h>=21||h<6)++nights;
        util::Ini cfg;cfg.seti("runs",total);cfg.seti("night",nights);cfg.setf("best",float(best));cfg.save(folder()+L"driver.ini","# IV Line");
        util::notify("0–100  %.2f с   /   Рекорд %.2f с",t,best);
    }
}
void resetEffects(){
    freecam::ghost(false);freecam::setActive(false);noclip::off();firstperson::off();
    player::reset();vehicles::lineReset();weapons::lineReset();criminal::lineUnlock();world::reset();visuals::reset();npc::reset();vautodrive::reset();
    restore();timing=false;closeRun();
    util::notify("Эффекты игрока, камеры, розыска и мира сняты");
}
int buildStudio(){
    util::Ini cfg;cfg.load(folder()+L"driver.ini");
    best=cfg.getf("best",0);total=cfg.geti("runs",0);nights=cfg.geti("night",0);
    int id=ui::create("Второй дубль"),shots=ui::create("Сохранённые дубли"),drive=ui::create("Заезд 0–100");
    ui::get(id).link("Дубли",shots,"Три слота для времени, погоды, волн и последней анимации.")
        .action("Рассвет","06:12",[]{scene(6,12,"sunny",2);})
        .action("Вечерний свет","18:47",[]{scene(18,47,"clouds",3);})
        .action("Ночной ливень","23:15",[]{scene(23,15,"rain",6);})
        .action("Шторм","Гроза и сильные волны",[]{scene(17,30,"thunderstorm",9);})
        .action("Ураган","Ураган и максимальное волнение",[]{scene(16,35,"hurricane",12);})
        .integer("Море",&sea,-1,12,1,"%d","От штиля до 12 баллов. Минус один возвращает управление игре.",[]{seaState(sea);}).noSave()
        .action("Молния","Одна вспышка",[]{MISC::FORCE_LIGHTNING_FLASH();})
        .action("Вернуть обычную погоду","Снять ручные эффекты и вернуть время начала съёмки.",restore)
        .link("Заезд 0–100",drive,"Личный рекорд хранится отдельно от репутации героев.");
    for(int i=1;i<=3;++i){
        ui::get(shots).action(util::fmt("Записать дубль %d",i),"Заменить содержимое слота.",[i]{take(i,true);})
          .action(util::fmt("Повторить дубль %d",i),"Повторить сцену здесь.",[i]{take(i,false);});
    }
    ui::get(drive).info("Класс водителя","Учитывает только заезды. На сюжет не влияет.",[]{return std::string(title());})
        .info("Рекорд","Пять заездов, ночной финиш и результат до 12 с дают звание мастера.",[]{
            return util::fmt("%d / %.2f с",total,best);
        }).action("Начать замер","Сядь за руль и остановись. Таймер включится при старте.",[]{
            testCar=game::vehicle();
            if(!testCar.valid()||!game::driverSeat()||ENTITY::GET_ENTITY_SPEED(testCar)>.28f)
                return util::notify("Остановись за рулём");
            rolling=false;timing=true;ui::close();util::notify("Можно стартовать");
        }).action("Отменить замер","Остановить таймер.",[]{timing=false;});
    return id;
}
}
