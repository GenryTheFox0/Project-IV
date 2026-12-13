// Project IV PC. A request to the game's player stance system, from the
// existing IV Line script thread. No animation files, global keyboard hooks,
// synthetic trigger input or input injection.
#include "kerosene.h"
#include "iv_gesture.hpp"
#include <cstring>

namespace ivstance {
using Input=unsigned (__cdecl*)();
using Stance=void (__fastcall*)(void*,uint32_t,uint8_t);
static Input readInput=nullptr;
static Stance change=nullptr;
static bool enabled=true,checked=false;
static iv::Gesture gesture;
static Ped owner{};

// SetPedStance contract from JACK Mod SDK, game/gta6/direct.cpp, build 1.0.2.1.
// Refuse differing games and any endpoint whose expected signature is absent.
static Stance resolve() {
    __try{
        auto base=static_cast<const unsigned char*>(reinterpret_cast<const void*>(getGameBase()));
        if(!base)return nullptr;
        const auto dos=reinterpret_cast<const IMAGE_DOS_HEADER*>(base);
        if(dos->e_magic!=IMAGE_DOS_SIGNATURE||dos->e_lfanew<64||dos->e_lfanew>4096)return nullptr;
        auto nt=reinterpret_cast<const IMAGE_NT_HEADERS64*>(base+dos->e_lfanew);
        if(nt->Signature!=IMAGE_NT_SIGNATURE||nt->FileHeader.TimeDateStamp!=1794606036||
           nt->OptionalHeader.SizeOfImage!=0x0B06D000)return nullptr;
        constexpr unsigned char sig[]={0x56,0x57,0x55,0x53,0x48,0x83,0xEC,0x28,0x48,0x85,0xC9,0x89,0xD6,0x0F,0x94,0xC0};
        const auto fn=base+0x04BE0420;
        if(std::memcmp(fn,sig,sizeof sig))return nullptr;
        return reinterpret_cast<Stance>(const_cast<unsigned char*>(fn));
    }__except(EXCEPTION_EXECUTE_HANDLER){return nullptr;}
}
static bool ask(uint64_t obj,uint32_t mode){
    if(!change||!obj||(mode!=0&&mode!=4))return false;
    __try{change(reinterpret_cast<void*>(obj),mode,1);return true;}
    __except(EXCEPTION_EXECUTE_HANDLER){change=nullptr;return false;}
}
void options(ui::Menu& m){
    m.toggle("Положение лёжа · Ctrl",&enabled,"Эксперимент. На ногах удерживай Ctrl полсекунды. Повторное нажатие запрашивает подъём. Движение и действия остаются за игрой.");
}
void tick(){
    if(!checked){
        checked=true;
        readInput=reinterpret_cast<Input>(GetProcAddress(GetModuleHandleW(nullptr),"ProjectIV_StanceInput_v1"));
        if(readInput)change=resolve();
        util::log("IV stance: input=%d compatible=%d",int(readInput!=nullptr),int(change!=nullptr));
    }
    if(!readInput||!change)return;
    const auto now=GetTickCount64();
    const auto bits=readInput();
    if(!(bits&1)||ui::isOpen()||freecam::active()||noclip::active()){
        gesture.poll(now,false,false);return;
    }
    if(!enabled&&!gesture.prone){gesture={};return;}
    const bool down=(bits&2)!=0;
    if(enabled&&!down){gesture.poll(now,true,false);return;}
    if(enabled&&!gesture.ready&&!gesture.tracking)return;
    auto me=game::me();
    if(!game::exists(me)||PED::IS_PED_DEAD_OR_DYING(me,FALSE)||!PED::IS_PED_ON_FOOT(me)||
       PED::IS_PED_SWIMMING(me)||PED::IS_PED_CLIMBING(me)||PED::IS_PED_VAULTING(me)||
       PED::IS_PED_DIVING(me)||PED::IS_PED_RAGDOLL(me)||PED::IS_PED_JUMPING(me)||
       PED::IS_PED_FALLING(me)||TASK::IS_PED_GETTING_UP(me)||PED::IS_PED_GETTING_INTO_A_VEHICLE(me)||
       PED::IS_PED_USING_ANY_SCENARIO(me,FALSE)){
        gesture={};owner={};return;
    }
    if(owner.valid()&&owner!=me){gesture={};owner=me;return;}
    owner=me;
    const auto next=enabled?gesture.poll(now,true,down):iv::Request::rise;
    if(next==iv::Request::none)return;
    const bool lie=next==iv::Request::lie;
    if(ask(metaped::pedObject(me),lie?4:0)){
        gesture.prone=lie;
        util::log("IV stance: requested %s",lie?"prone":"standing");
    }else{
        gesture={};util::log("IV stance: request could not be issued");
    }
}
}
