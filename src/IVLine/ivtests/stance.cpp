#include "iv_gesture.hpp"
#include <cstdio>
using namespace iv;
#define CHECK(x) if(!(x)) {std::printf("failed line %d\n",__LINE__);return 1;}
int main() {
    Gesture g{};
    // No action when installed while the button is down.
    for(int t=0;t<900;t+=30) CHECK(g.poll(t,true,true)==Request::none);
    g.poll(900,true,false);
    for(int t=920;t<1200;t+=20) CHECK(g.poll(t,true,true)==Request::none);
    CHECK(g.poll(1200,true,false)==Request::none);
    for(int t=1300;t<1800;t+=20) CHECK(g.poll(t,true,true)==Request::none);
    CHECK(g.poll(1800,true,true)==Request::lie);
    g.prone=true;
    for(int t=1820;t<2400;t+=20) CHECK(g.poll(t,true,true)==Request::none);
    CHECK(g.poll(2400,true,false)==Request::none);
    CHECK(g.poll(2420,true,true)==Request::rise);
    g.prone=false;
    CHECK(g.poll(2500,true,false)==Request::none);
    CHECK(g.poll(2510,true,true)==Request::none);
    CHECK(g.poll(2540,false,true)==Request::none);
    for(int t=2560;t<3600;t+=20) CHECK(g.poll(t,true,true)==Request::none);
    g.poll(3600,true,false);g.poll(3610,true,true);
    CHECK(g.poll(5000,true,true)==Request::none);
    std::puts("OK press, hold, release, stand, stale input, UI and focus loss");
}
