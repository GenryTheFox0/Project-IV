// NeoTeam original route editor. Pure data, no title or savegame dependencies.
#pragma once
#include <algorithm>
#include <cmath>
#include <iomanip>
#include <sstream>
#include <string>
#include <vector>
#include <locale>
namespace line {
constexpr size_t limit = 48;
enum Goal { Reach, Walk, Drive, Park, Wait, ExactCar, GoalCount };
struct Point {
    float x=0,y=0,z=0;
    int kind=Reach,radius=8;
    unsigned long long model=0;
    std::string label;
};
struct Route {
    std::string name="Новая миссия";
    int seconds=0;
    std::vector<Point> steps;
};
inline bool validText(const std::string& s){
    return !s.empty() && s.size()<=192 && std::none_of(s.begin(),s.end(),[](unsigned char c){return c<32;});
}
inline bool validPoint(const Point& p){
    return validText(p.label) && p.kind>=0 && p.kind<GoalCount && p.radius>=1 && p.radius<=100 &&
       std::isfinite(p.x) && std::isfinite(p.y) && std::isfinite(p.z) &&
       std::fabs(p.x)<100000 && std::fabs(p.y)<100000 && std::fabs(p.z)<20000 &&
       (p.kind!=ExactCar || p.model!=0);
}
inline std::string encode(const Route& r){
    if(!validText(r.name)||r.steps.empty()||r.steps.size()>limit||r.seconds<0||r.seconds>3600)return {};
    std::ostringstream s;s.imbue(std::locale::classic());
    s<<"IVMISSION 1 "<<std::quoted(r.name)<<" "<<r.seconds<<" "<<r.steps.size()<<"\n"<<std::setprecision(9);
    for(const auto& p:r.steps){
        if(!validPoint(p))return {};
        s<<p.kind<<" "<<p.radius<<" "<<p.x<<" "<<p.y<<" "<<p.z<<" "<<p.model<<" "<<std::quoted(p.label)<<"\n";
    }
    return s.str();
}
inline bool decode(const std::string& bytes, Route& out){
    if(bytes.size()>65536)return false;
    std::istringstream s(bytes);s.imbue(std::locale::classic());Route t;std::string magic;int version=0,n=0;
    if(!(s>>magic>>version>>std::quoted(t.name)>>t.seconds>>n)||magic!="IVMISSION"||version!=1||
       n<1||n>int(limit)||t.seconds<0||t.seconds>3600||!validText(t.name))return false;
    while(n--){
        Point p;
        if(!(s>>p.kind>>p.radius>>p.x>>p.y>>p.z>>p.model>>std::quoted(p.label))||!validPoint(p))return false;
        t.steps.push_back(p);
    }
    if(!(s>>std::ws).eof())return false;
    out=std::move(t);return true;
}
struct StepSample {float x,y,z,speed;bool seated,driver;unsigned long long model;};
struct Run {
    Route course;
    size_t index=0;
    double elapsed=0,held=0;
    bool active=false;
    float distance=0;
    int status=0;
    void start(const Route& r){ *this=Run{};course=r;active=!encode(r).empty(); }
    void advance(const StepSample& a,double dt){
        if(!active)return;
        if(!std::isfinite(dt)||dt<0)return;
        elapsed+=dt;
        if(course.seconds>0&&elapsed>=course.seconds){status=-1;active=false;return;}
        const Point& p=course.steps[index];
        const float dx=a.x-p.x,dy=a.y-p.y,dz=a.z-p.z;
        distance=std::sqrt(dx*dx+dy*dy+dz*dz);
        const bool ok=distance<=p.radius && (
             p.kind==Reach || (p.kind==Walk&&!a.seated) || (p.kind==Drive&&a.driver) ||
             (p.kind==Park&&a.driver&&a.speed<0.7f) || (p.kind==Wait&&a.speed<0.7f) ||
             (p.kind==ExactCar&&a.driver&&p.model==a.model));
        if(!ok){held=0;return;}
        held+=std::min(dt,0.25);
        if(held<(p.kind==Wait?5.0:p.kind==Park?2.0:0.12))return;
        held=0; ++index;
        if(index==course.steps.size()){active=false;status=1;}
    }
};
}
