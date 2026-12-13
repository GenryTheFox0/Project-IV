#pragma once
#include <cstdint>
namespace iv {
enum class Request { none, lie, rise };
struct Gesture {
    bool ready = false, tracking = false, prone = false;
    uint64_t began = 0, last = 0;
    Request poll(uint64_t ms, bool permitted, bool down) {
        if (!permitted || (tracking && ms-last>280)) {
            tracking=false;
            ready=false;
            return Request::none;
        }
        last=ms;
        if (!down) {
            ready=true;
            tracking=false;
        } else if (ready) {
            ready=false;
            if(prone)return Request::rise;
            began=ms;
            tracking=true;
        } else if (tracking && ms-began>=500) {
            tracking=false;
            return Request::lie;
        }
        return Request::none;
    }
};
}
