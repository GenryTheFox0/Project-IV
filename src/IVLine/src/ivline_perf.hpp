#pragma once
#include <chrono>
#include <cstdint>
#include <algorithm>
#include <string>
#include <unordered_map>
#include <vector>

namespace ivperf {
using Clock = std::chrono::steady_clock;
using Tick = Clock::time_point;
inline double ms(Tick a, Tick b) {
    return std::chrono::duration<double, std::milli>(b - a).count();
}
struct Slice {
    unsigned frames = 0;
    double sum = 0, peak = 0, ui = 0, work = 0, hud = 0;
    void add(double menu, double features, double draw) {
        ++frames;
        sum += menu + features + draw;
        peak = (std::max)(peak, menu + features + draw);
        ui += menu; work += features; hud += draw;
    }
};
struct Meter {
    Slice states[2];
    void record(bool open, Tick start, Tick menu, Tick features, Tick end) {
        states[open?1:0].add(ms(start,menu),ms(menu,features),ms(features,end));
    }
};
// Store stable offsets, not pointers into vectors that may grow on load.
struct ModelIndex {
    std::unordered_map<uint64_t, std::vector<size_t>> rows;
    void reset(){ rows.clear(); }
    void add(uint64_t key, size_t i) { rows[key].push_back(i); }
    template<class List, class Model>
    bool duplicate(const List& all, const Model& m) const {
        const auto it=rows.find(m.key);
        if(it==rows.end())return false;
        for(auto i:it->second)
            if(all[i].category==m.category && all[i].setup==m.setup)return true;
        return false;
    }
    template<class List>
    void mark(List& all,uint64_t key,bool valid) const {
        const auto it=rows.find(key);
        if(it!=rows.end()) for(auto i:it->second) all[i].state=valid?1:-1;
    }
    template<class Model>
    const Model* first(const std::vector<Model>& all, uint64_t key) const {
        const auto it=rows.find(key);
        if(it==rows.end() || it->second.empty())return nullptr;
        return &all[it->second.front()];
    }
};
}
