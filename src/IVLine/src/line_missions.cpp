// Project IV / NeoTeam. Story-mode, local point-to-point mission editor.
#include "ivline.h"
#include "line_route.hpp"
#include <fstream>
#include <filesystem>
namespace line {
namespace {
Route draft;
Run run;
int slot=1,kind=0,radius=8,focus=0,edit=-1,pointPage=-1;
int key='U';
double lastAt=0;
float markerX=0,markerY=0;
bool marker=false;
std::vector<std::string> labels{"Дойти до точки","Пешком","За рулём","Припарковаться","Ждать на месте","На этой модели"};
std::wstring path(){return folder()+L"mission-"+std::to_wstring(slot)+L".ivm";}
std::string filename(){return util::fmt("mission-%d.ivm",slot);}
std::string title(int n){return util::fmt("%02d  %s",n+1,draft.steps[size_t(n)].label.c_str());}
void save(){
    const auto text=encode(draft); if(text.empty())return util::notify("Сначала запиши хотя бы одну точку");
    const auto file=path(),temp=file+L".tmp";
    if(!util::writeFile(temp,text))return util::notify("Ошибка записи миссии");
    if(util::fileExists(file)&&!CopyFileW(file.c_str(),(file+L".bak").c_str(),FALSE))
        return util::notify("Копия не создана. Старая миссия сохранена.");
    if(!MoveFileExW(temp.c_str(),file.c_str(),MOVEFILE_REPLACE_EXISTING | MOVEFILE_WRITE_THROUGH))
        return util::notify("Не удалось заменить файл миссии");
    util::notify("Миссия записана · %s",filename().c_str());
}
void read(bool previous){
    const auto file=path()+(previous?L".bak":L"");
    std::error_code ec;
    auto size=std::filesystem::file_size(file,ec);
    if(ec||size>65536)return util::notify("Слот пуст или файл неверного размера");
    std::ifstream input(std::filesystem::path(file),std::ios::binary);
    std::string bytes(size_t(size),'\0');
    if(!input.read(bytes.data(),static_cast<std::streamsize>(size))||!decode(bytes,draft))
        return util::notify("Файл не прочитан. Текущий черновик сохранён.");
    ui::refresh();util::notify("Загружено · %s",draft.name.c_str());
}
void begin(){
    if(draft.steps.empty()||!game::me().valid())return util::notify("Войди в мир и запиши маршрут");
    run.start(draft);
    if(!run.active)return util::notify("Проверь точки маршрута");
    marker=false;lastAt=util::now();ui::close();
    util::notify("Старт · %s",run.course.name.c_str());
    util::log("IV LINE challenge started, points=%d",int(run.course.steps.size()));
}
void record(bool pin){
    if(draft.steps.size()>=limit)return util::notify("В миссии уже 48 точек");
    if(!game::me().valid())return util::notify("Дождись загрузки мира");
    Vector3 pos=game::coords(game::mover());
    if(pin){
        engine::Vec3 w{};
        if(!engine::world::waypoint(&w))return util::notify("Сначала поставь метку на карте");
        pos=toVector3(w);
    }
    Point point{pos.x,pos.y,pos.z,kind,radius,0,labels[kind]};
    if(kind==ExactCar){
        const auto v=game::vehicle();if(!v.valid())return util::notify("Сначала сядь в нужную машину");
        point.model=game::modelOf(v);
    }
    if(!validPoint(point))return util::notify("Некорректная точка");
    draft.steps.push_back(point);ui::refresh();util::notify("Точка %d добавлена",int(draft.steps.size()));
}
void rename(bool mission){
    const int n=focus;
    const auto text=mission?draft.name:draft.steps[size_t(n)].label;
    ui::textInput(mission?"Название миссии":"Подсказка игроку",text,[mission,n](const std::string& value){
        auto name=util::trim(value);
        if(!validText(name))return util::notify("Введи короткое название");
        if(mission)draft.name=name;
        else if(n>=0 && n<int(draft.steps.size()))draft.steps[size_t(n)].label=name;
        ui::refresh();
    });
}
void shiftPoint(int delta){
    const int to=focus+delta;
    if(focus<0||focus>=int(draft.steps.size())||to<0||to>=int(draft.steps.size()))return;
    std::swap(draft.steps[focus],draft.steps[to]);focus=to;ui::refresh();
}
}
std::wstring folder(){
    static const std::wstring dir=[](){
        wchar_t buf[4096]{};
        DWORD n=GetEnvironmentVariableW(L"PROJECT_IV_LINE_HOME",buf,4096);
        std::wstring base=n>0&&n<4096?std::wstring(buf,n)+L"\\":util::dataDir()+L"NeoTeam\\";
        CreateDirectoryW(base.c_str(),nullptr);return base;
    }();
    return dir;
}
void load(){
    util::Ini opts;opts.load(util::dataDir()+L"settings.ini");
    auto str=util::upper(opts.get("iv_quick_key","U"));
    if(str.size()==1 && str.find_first_of("NUPTOY")!=std::string::npos)key=str[0];
    util::log("IV LINE mission library %s",util::toUtf8(folder()).c_str());
}
int quickKey(){return key;}
void closeRun(){run.active=false;marker=false;}
int missionMenu(){
    const int id=ui::create("Миссии NeoTeam");
    edit=ui::create("Список точек");
    pointPage=ui::create("Изменить точку");
    const int discard=ui::create("Очистить черновик?");
    ui::get(discard).action("Оставить черновик","Не менять маршрут.",[]{ui::pop();})
        .action("Начать заново","Записанные на диск миссии останутся.",[]{draft=Route{};ui::pop();});
    ui::get(pointPage).rebuild=[](ui::Menu& m){
        if(focus<0||focus>=int(draft.steps.size()))return;
        auto& p=draft.steps[size_t(focus)];
        m.remember=false;
        m.action("Подсказка","Своё описание цели на экране.",[]{rename(false);}).val([]{return draft.steps[size_t(focus)].label;})
         .action("Перенести сюда","Использовать позицию героя.",[]{
              if(!game::me().valid())return;
              auto at=game::coords(game::mover());auto& current=draft.steps[focus];
              current.x=at.x;current.y=at.y;current.z=at.z;
              util::notify("Точка перемещена");
         })
         .integer("Радиус",&p.radius,1,100,1,"%d м","Граница зачёта.")
         .action("Назначить выбранный тип","Использовать тип из главного экрана редактора.",[]{
              auto& pt=draft.steps[focus];
              if(kind==ExactCar&&!game::vehicle().valid())return util::notify("Сядь в выбранную машину");
              if(pt.label==labels[pt.kind])pt.label=labels[kind];
              pt.kind=kind;pt.model=kind==ExactCar?game::modelOf(game::vehicle()):0;ui::refresh();
         }).val([]{return labels[draft.steps[focus].kind];})
         .action("На шаг раньше","Переставить в маршруте.",[]{shiftPoint(-1);})
         .action("На шаг позже","Переставить в маршруте.",[]{shiftPoint(1);})
         .action("Удалить точку","Изменится только черновик.",[]{
              draft.steps.erase(draft.steps.begin()+focus);ui::pop();
         });
    };
    ui::get(edit).rebuild=[](ui::Menu& m){
        if(draft.steps.empty()){m.info("Пока пусто","Добавь точку на предыдущей странице.");return;}
        for(int i=0;i<int(draft.steps.size());++i)m.link(title(i),pointPage,labels[draft.steps[i].kind],[i]{focus=i;});
    };
    ui::get(id).remember=false;
    ui::get(id).rebuild=[discard](ui::Menu& m){
        m.action("Название","Дай имя маршруту.",[]{rename(true);}).val([]{return draft.name;})
         .list("Цель",&kind,labels,"Парковка требует 2 секунды стоянки. Ожидание длится 5 секунд. Последний тип запоминает модель транспорта.")
         .integer("Радиус новой точки",&radius,1,100,1,"%d м","Насколько близко нужно подойти.")
         .action("Добавить точку здесь","Запомнить текущее место и выбранное условие.",[]{record(false);})
         .action("Взять метку карты","Для удалённой точки без данных о высоте выбирай открытое место.",[]{record(true);})
         .link("Редактировать маршрут",edit,"Исправь подсказки, порядок и координаты.").val([]{return util::fmt("%d / 48",int(draft.steps.size()));})
         .integer("Лимит времени",&draft.seconds,0,3600,15,"%d с","Ноль отключает таймер. Меню ставит отсчёт на паузу.")
         .integer("Слот",&slot,1,5,1,"%d","Хранится отдельно от игры. Перед загрузкой сохрани изменения.")
         .action("Записать в слот","Предыдущая версия останется в .bak.",save).val(filename)
         .action("Загрузить из слота","Заменить черновик сохранённым маршрутом.",[]{read(false);})
         .action("Предыдущая версия","Загрузить резервную копию выбранного слота.",[]{read(true);})
         .action("Начать прохождение","Текущий черновик можно запустить без сохранения.",begin)
         .action("Остановить","Оставить черновик.",closeRun)
         .link("Новый маршрут",discard,"Начать с чистого листа.");
    };
    return id;
}
void studioTick(double now);
void tick(double now){
    studioTick(now);
    const double dt=std::max(0.,std::min(.5,now-lastAt));lastAt=now;
    if(!run.active||ui::isOpen()||ui::textInputActive())return;
    Ped p=game::me();
    if(!p.valid()||!CAM::IS_SCREEN_FADED_IN())return;
    if(ENTITY::IS_ENTITY_DEAD(p)){closeRun();util::notify("Попытка прервана");return;}
    auto v=game::vehicle();auto e=game::mover();auto at=game::coords(e);
    size_t before=run.index;
    run.advance({at.x,at.y,at.z,ENTITY::GET_ENTITY_SPEED(e),v.valid(),v.valid()&&game::driverSeat(),v.valid()?game::modelOf(v):0},dt);
    if(!run.active){
        util::notify(run.status>0?"Финиш · %.1f с":"Время вышло · %.1f с",run.elapsed);
        return;
    }
    if(run.index!=before){
        const auto& next=run.course.steps[run.index];
        run.distance=game::dist(at,game::vec(next.x,next.y,next.z));
        util::notify("Готово · %d / %d",int(run.index),int(run.course.steps.size()));
    }
    const auto& pt=run.course.steps[run.index];
    marker=game::worldToScreen(game::vec(pt.x,pt.y,pt.z+1),&markerX,&markerY);
}
void drawHud(double){
    if(!run.active||ui::isOpen()||ui::settings.cleanMode||run.index>=run.course.steps.size())return;
    auto& point=run.course.steps[run.index];
    ui::rect(.32f,.048f,.36f,.081f,0x080D20DA);
    ui::rect(.32f,.048f,.36f,.003f,0x69DCCFFF);
    ui::text(util::utf8Prefix(point.label,38),.5f,.074f,.021f,0xFFFFFFFF,1);
    auto info=util::fmt("%02d/%02d   ·   %.0f м   ·   %.1f с",int(run.index+1),int(run.course.steps.size()),run.distance,run.course.seconds?run.course.seconds-run.elapsed:run.elapsed);
    if(point.kind==Park||point.kind==Wait)info+=util::fmt("   ·   %.1f / %d",run.held,point.kind==Park?2:5);
    ui::text(info,.5f,.106f,.016f,0x98EADAFF,1);
    if(marker){ui::rect(markerX-.008f,markerY-.014f,.016f,.028f,0x123487CF);ui::text(std::to_string(run.index+1),markerX,markerY,.016f,0xFFFFFFFF,1);}
}
}
