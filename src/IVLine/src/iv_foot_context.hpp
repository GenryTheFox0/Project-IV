#pragma once
// Only report the current player context. No stance requests or task changes.
// The runtime owns keyboard and mouse controls and discards stale reports.
namespace ivfoot {
using Publish = void (__cdecl*)(unsigned);

inline void publish() {
    static const auto send = reinterpret_cast<Publish>(
        GetProcAddress(GetModuleHandleW(nullptr), "ProjectIV_FootContext_v1"));
    if (!send) return;
    const auto me = game::me();
    const bool ready = !ui::isOpen() && !freecam::active() && !noclip::active()
        && game::exists(me) && PED::IS_PED_HUMAN(me) && PED::IS_PED_ON_FOOT(me)
        && !PED::IS_PED_DEAD_OR_DYING(me, FALSE) && !PED::IS_PED_SWIMMING(me)
        && !PED::IS_PED_CLIMBING(me) && !PED::IS_PED_RAGDOLL(me)
        && !PED::IS_PED_GETTING_INTO_A_VEHICLE(me)
        && !PED::IS_PED_USING_ANY_SCENARIO(me, FALSE);
    const bool empty = ready && weapons::emptyHands(me);
    send(empty ? 1u : 0u);
    static bool initial = true, seenEmpty = false, inFight = false;
    if (initial) {
        util::log("IV foot: context v1 linked, posture control off");
        initial = false;
    }
    if (empty && !seenEmpty) {
        util::log("IV foot: empty hands confirmed");
        seenEmpty = true;
    }
    if (empty && !inFight && PED::IS_PED_IN_MELEE_COMBAT(me)) {
        util::log("IV foot: in melee combat (game state)");
        inFight = true;
    }
}
}
