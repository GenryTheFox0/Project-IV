// Run the actual IV Line publisher against a deterministic offline game stub.
#include <cstdint>
#include <cstring>
#include <cstdio>
namespace {
unsigned reported = 99, roundTrips = 0, checks = 0;
bool player = true, human = true, walking = true, dead = false, swim = false, climb = false;
bool fall = false, entering = false, scenario = false, menu = false, freecamOn = false;
bool noclipOn = false, bare = true, fight = false;
void __cdecl receive(unsigned v) { reported = v; ++roundTrips; }
const void* GetModuleHandleW(const wchar_t*) { return nullptr; }
auto GetProcAddress(const void*, const char* name) {
    return std::strcmp(name, "ProjectIV_FootContext_v1") == 0 ? receive : nullptr;
}
}
namespace game {
int me(){ return 1; }
bool exists(int){ return player; }
}
namespace ui { bool isOpen(){ return menu; } }
namespace freecam { bool active(){ return freecamOn; } }
namespace noclip { bool active(){ return noclipOn; } }
namespace weapons { bool emptyHands(int){ return bare; } }
namespace util { void log(const char* line){ std::puts(line); } }
constexpr bool FALSE = false;
namespace PED {
bool IS_PED_HUMAN(int){ return human; }
bool IS_PED_ON_FOOT(int){ return walking; }
bool IS_PED_DEAD_OR_DYING(int,bool){ return dead; }
bool IS_PED_SWIMMING(int){ return swim; }
bool IS_PED_CLIMBING(int){ return climb; }
bool IS_PED_RAGDOLL(int){ return fall; }
bool IS_PED_GETTING_INTO_A_VEHICLE(int){ return entering; }
bool IS_PED_USING_ANY_SCENARIO(int,bool){ return scenario; }
bool IS_PED_IN_MELEE_COMBAT(int){ return fight; }
}
#include "iv_foot_context.hpp"
static bool expect(unsigned v) {
    ++checks;
    ivfoot::publish();
    return reported == v && roundTrips == checks;
}
int main() {
    if (!expect(1)) return 1;
    bool* flags[] = { &player, &human, &walking, &dead, &swim, &climb, &fall, &entering,
                      &scenario, &menu, &freecamOn, &noclipOn, &bare };
    for (bool* flag : flags) {
        *flag = !*flag;
        if (!expect(0)) return 2;
        *flag = !*flag;
        if (!expect(1)) return 3;
    }
    fight = true;
    if (!expect(1)) return 4;
    std::printf("Offline publisher: %u checks, 13 context changes and returns\n", checks);
    return 0;
}
