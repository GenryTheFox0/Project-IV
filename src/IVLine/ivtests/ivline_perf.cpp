#include "ivline_perf.hpp"
#include <iostream>
struct TestModel { uint64_t key; std::string category, setup; int state = 0; };
int main(){
    using namespace ivperf;
    ModelIndex index;
    std::vector<TestModel> all;
    for(uint64_t i=0;i<10000;++i) {
        TestModel m{i%5000, i<5000?"cars":"custom", "plain"};
        if(index.duplicate(all,m))return 1;
        index.add(m.key,all.size()); all.push_back(m);
    }
    for(int i=0;i<5000;++i){
        if(!index.duplicate(all,all[i]))return 2;
        index.mark(all,i,i%2==0);
        if(all[i+5000].state!=all[i].state || all[i].state!=(i%2==0?1:-1))return 3;
        if(index.first(all,i)!=&all[i])return 4;
    }
    if(index.duplicate(all, TestModel{1,"cars","different"}))return 5;
    index.reset();
    if(index.first(all,1))return 6;
    Meter m;
    auto t=Clock::now();
    for(int i=0;i<3;i++)m.record(i==2,t,t+std::chrono::milliseconds(1),t+std::chrono::milliseconds(3),t+std::chrono::milliseconds(6));
    if(m.states[0].frames!=2 || m.states[1].frames!=1 || m.states[0].sum!=12 || m.states[1].peak!=6 || m.states[1].work!=2)return 7;
    std::cout << "10000 model rows and separate menu/idle samples ok\n";
}
