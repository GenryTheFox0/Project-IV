#include "line_route.hpp"
#include <iostream>
using namespace line;
#define CHECK(n) if(!(n)){std::cerr<<"failed: "<<__LINE__<<std::endl;return 1;}
int main(){
 Route a{"Смена \"Ночь\"",120,{{1,2,3,Walk,5,0,"Старт"},{20,0,1,Drive,4,0,"Машина"},
 {40,0,1,Park,3,0,"Парковка"},{53,0,0,Wait,2,0,"Ждать"},{95,0,1,ExactCar,4,111,"Финиш"}}};
 auto s=encode(a);Route b;CHECK(decode(s,b)&&encode(b)==s)
 CHECK(!decode(s+"oops",b)&&encode(b)==s)
 CHECK(!decode("IVMISSION 1 x 5 1 4 5 nan 1 2 0 x",b))
 CHECK(!decode("IVMISSION 1 x 5 50",b))
 Run r;r.start(b);
 r.advance({1,2,3,0,true,true,0},.2);CHECK(r.index==0)
 r.advance({1,2,3,0,false,false,0},.2);CHECK(r.index==1)
 r.advance({20,0,1,9,true,false,0},.2);CHECK(r.index==1)
 r.advance({20,0,1,9,true,true,0},.2);CHECK(r.index==2)
 for(int i=0;i<5;i++)r.advance({40,0,1,0,true,true,0},.25);
 r.advance({40,0,1,5,true,true,0},.1);CHECK(r.held==0)
 for(int i=0;i<8;i++)r.advance({40,0,1,0,true,true,0},.25);
 CHECK(r.index==3)
 for(int i=0;i<20;i++)r.advance({53,0,0,0,false,false,0},.25);
 r.advance({95,0,1,9,true,true,222},.2);CHECK(r.index==4)
 r.advance({95,0,1,9,true,true,111},.2);CHECK(r.status==1&&!r.active)
 r.start(a);r.advance({},121);CHECK(r.status==-1&&!r.active)
 a.steps.resize(49);CHECK(encode(a).empty())
 a.steps.clear();a.steps.push_back({2,3,4,Reach,8,0,"Здесь"});r.start(a);
 r.advance({2,3,4,0,false,false,0},.16);CHECK(r.status==1)
 std::cout<<"OK 6 mission types, timing, conditions, bounds, round trip and invalid files\n";
}
