// Optional story-mode plug-in. Only reads Project IV's own game input contract.
// No global hotkeys, no simulated keyboard input or modifications to the game files.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <modsdk/modsdk.h>
#include <modsdk/game/player.hpp>
#include <modsdk/game/ped.hpp>
#include "gesture.hpp"

namespace {
using namespace modsdk;
using namespace modsdk::game;
using ReadInput = unsigned (*)();
ReadInput sample=nullptr;
iv::Gesture action;
Ped owner{};
const modsdk_api* host=nullptr;
modsdk_mod* plugin=nullptr;
void note(const char* line){host->log(plugin,MODSDK_LOG_INFO,line);}
void tick(void*) {
    const auto now=GetTickCount64();
    const unsigned bits=sample();
    DWORD foreground=0;
    GetWindowThreadProcessId(GetForegroundWindow(),&foreground);
    if(!(bits&1) || foreground!=GetCurrentProcessId()){
        action.poll(now,false,false);
        return;
    }
    const bool down=(bits&2)!=0;
    if(!down){action.poll(now,true,false);return;}
    // Work on the local, on-foot character only. A UI-to-world hold is never armed.
    if(!action.ready&&!action.tracking) return;
    const Ped p=player::ped();
    if(!p || !function::have("SetPedStance") || player::in_vehicle() || ped::is_ragdoll(p)
        || natives::PED::IS_PED_SWIMMING(p) || natives::PED::IS_PED_SWIMMING_UNDER_WATER(p)
        || natives::PED::IS_PED_FALLING(p) || natives::PED::IS_PED_JUMPING(p)
        || natives::PED::IS_PED_GETTING_INTO_A_VEHICLE(p) || natives::PED::IS_PED_DEAD_OR_DYING(p,false)
        || natives::PED::IS_PED_USING_ANY_SCENARIO(p,false)) {
        action.poll(now,false,false);
        return;
    }
    if(owner && p!=owner) {
        action={};owner=p;
        return;
    }
    owner=p;
    auto request=action.poll(now,true,down);
    if(request==iv::Request::none)return;
    const bool lie=request==iv::Request::lie;
    if(ped::set_stance(p,lie?ped::kProne:ped::kStanding)){
        action.prone=lie;
        note(lie?"Project IV: prone requested":"Project IV: stand requested");
    }else note("Project IV: stance not available");
}
}
MODSDK_DEFINE_API_EXPORT()
MODSDK_EXPORT int modsdk_mod_load(const modsdk_api* api,modsdk_mod* self) {
    host=api;plugin=self;
    sample=reinterpret_cast<ReadInput>(GetProcAddress(GetModuleHandleW(nullptr),"ProjectIV_StanceInput_v1"));
    if(!sample || !modsdk::native::bind(api,self) || !api->native_hash("PLAYER_PED_ID")) {
        note("Project IV input contract or SDK missing, disabled.");return 1;
    }
    note("Project IV: Ctrl hold 500 ms, stance v1");
    return api->tick_add(self,tick,nullptr)==MODSDK_OK?0:1;
}
MODSDK_EXPORT int modsdk_mod_unload(const modsdk_api*,modsdk_mod*){return 0;}
