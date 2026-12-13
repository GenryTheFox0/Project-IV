// Local RBF0 menu extension for Project IV. Adapted from JACK's modsdk
// core/pause_menu.cpp (MIT, copyright 2026 The modsdk authors, see LICENSE.txt).
#include <algorithm>
#include <array>
#include <cstdint>
#include <cstring>
#include <cstdlib>
#include <mutex>
#include <string>
#include <utility>
#include <vector>
#include "rbf.h"
namespace {
namespace rbf=modsdk::rbf;
using rbf::element;
using rbf::make;
using rbf::Node;
bool fail(std::string* error, std::string why) {
    if (error != nullptr) *error = std::move(why);
    return false;
}
void remove_children(Node& node, std::string_view name) {
    std::erase_if(node.children, [&](const Node& c) { return c.kind == Node::Kind::Struct && c.name == name; });
}

size_t index_in(const Node& parent, const Node* child) { return static_cast<size_t>(child - parent.children.data()); }

void insert_after(Node& parent, const Node* sibling, Node node) {
    parent.children.insert(parent.children.begin() + static_cast<std::ptrdiff_t>(index_in(parent, sibling)) + 1,
                           std::move(node));
}

// An element's text payload becomes literal text: <Text>KEY</Text> to <RawText>text</RawText>.
bool set_literal(Node& owner, std::string_view text) {
    Node* t = owner.child("Text");
    if (t == nullptr) t = owner.child("RawText");
    if (t == nullptr) return false;
    t->name = "RawText";
    t->set_text(text);
    return true;
}

Node script_event(std::string_view event) {
    return make("ScriptEventOp", {element("EventChannel", "PAUSE_MENU"), element("HashParameter", event)});
}

bool entry_from(const Node& tmpl, std::string_view name, std::string_view label, Node& out, Node*& selectable,
                std::string* error) {
    out = tmpl;
    out.child("Name")->set_text(name);
    Node* text = rbf::find_named(out, "TXT_Label");
    selectable = rbf::find_named(out, "selectable");
    if (text == nullptr || !set_literal(*text, label) || selectable == nullptr)
        return fail(error, "a list entry of the game's has no label or no selectable behaviour");
    remove_children(*selectable, "FlowOp");
    return true;
}

// The screen manager keeps the bytes after the parse. Intern each distinct
// layout for this run, with a bound if mods randomise the document each time.
struct Layout {std::vector<uint8_t> in,out;unsigned route=0;};
std::mutex gate;
std::vector<Layout> keep;
struct Link {const char* name; const char* text; const char* event;};
const Link links[] = {
    {"PREFAB_IV_Quit", "Выйти на рабочий стол", "IVPC_EXIT_GAME"}
};
// Reuse the game's existing selectable action and its confirmation when
// the actual layout has one. Never use a save/new-game action as a fallback.
bool extend(const uint8_t* src,size_t size,std::vector<uint8_t>& out,unsigned& route){
    rbf::Document doc; std::string err;
    if(!rbf::parse(src,size,doc,&err)||!doc.wide)return false;
    Node* settings=rbf::find_named(doc.root,"PREFAB_List_Item_Settings");
    if(!settings||!settings->child("Name")||!rbf::find_named(doc.root,"SS_SaveGame_Index_Open"))return false;
    if(rbf::find_named(doc.root,links[0].name))return false;
    auto* list=rbf::parent_of(doc.root,settings);
    if(!list)return false;
    auto original=*settings;
    const auto index=index_in(*list,settings);
    auto* game=rbf::find_named(doc.root,"SS_SaveGame_Index_Open");
    auto* exit=game ? rbf::find_named(*game,"PREFAB_List_Item_Exit") : nullptr;
    for(const auto& row:links){
        Node item;Node* select=nullptr;
        if(!entry_from(original,row.name,row.text,item,select,&err))return false;
        remove_children(*select,"ScriptEventOp");
        remove_children(*select,"SubscreenLink");
        if(exit){
            for(const auto& icon:{"IMG_Icon","SPR_Icon","PREFAB_Icon","ICO_Icon","TXD_Icon","ICON_Icon","ICN_Icon"}){
                auto* dst=rbf::find_named(item,icon);
                auto* srcIcon=rbf::find_named(*exit,icon);
                if(dst&&srcIcon){*dst=*srcIcon;route|=2;break;}
            }
            auto* action=rbf::find_named(*exit,"selectable");
            if(action && !std::getenv("PROJECT_IV_EXIT_CUSTOM")){
                // Keep activation on the stock UI-event path. Do not copy
                // relative links that only exist in the save-game sub-page.
                auto* op=action->child("ScriptEventOp");
                if(op && op->child("EventChannel") && op->child("EventChannel")->text()=="PAUSE_MENU"
                    && op->child("HashParameter") && !op->child("HashParameter")->text().empty()){
                    select->children.push_back(*op);
                    route|=1;
                }
            }
        }
        if(!(route&1))select->children.push_back(script_event(row.event));
        list->children.insert(list->children.begin()+index+1+(&row-links),std::move(item));
    }
    if(!rbf::write(doc,out,&err)||out.size()>(4u<<20))return false;
    rbf::Document verify;
    if(!rbf::parse(out.data(),out.size(),verify,&err))return false;
    for(const auto& row:links)if(!rbf::find_named(verify.root,row.name))return false;
    return true;
}
}
extern "C" int iv_pc_pause(const uint8_t* data,int bytes,const uint8_t** out,unsigned* route) noexcept {
    try {
        if(!data||!out||bytes<8||bytes>4*1024*1024||std::memcmp(data,"RBF0",4))return 0;
        std::string_view input(reinterpret_cast<const char*>(data),bytes);
        if(input.find("SCRN_PauseMenu")==input.npos || input.find("PREFAB_List_Item_Settings")==input.npos ||
           input.find("SS_SaveGame_Index_Open")==input.npos)return 0;
        std::lock_guard lock(gate);
        for(auto& row:keep) if(row.in.size()==bytes&&!std::memcmp(data,row.in.data(),bytes)){
            *route=row.route;*out=row.out.data(); return int(row.out.size());
        }
        if(keep.size()>=4)return -1;
        Layout built;
        if(!extend(data,size_t(bytes),built.out,built.route))return -1;
        built.in.assign(data,data+bytes);
        keep.push_back(std::move(built));
        *route=keep.back().route;*out=keep.back().out.data();
        return int(keep.back().out.size());
    } catch(...) {return -1;}
}
extern "C" int iv_pc_pause_test() noexcept {
    try {
        auto label=make("Item",{element("Name","TXT_Label"),element("Text","SETTINGS")});
        auto select=make("Item",{element("Name","selectable"),make("FlowOp",{})});
        auto settings=make("Item",{element("Name","PREFAB_List_Item_Settings"),label,select});
        auto sub=make("Item",{element("Name","SS_SaveGame_Index_Open")});
        rbf::Document doc;
        doc.wide=true;doc.root=make("Item",{element("Name","SCRN_PauseMenu"),make("Children",{settings}),sub});
        std::vector<uint8_t> source,built;std::string err;
        unsigned route=0;
        if(!rbf::write(doc,source,&err)||!extend(source.data(),source.size(),built,route)||route)return 0;
        rbf::Document result;
        if(!rbf::parse(built.data(),built.size(),result,&err))return 0;
        auto& children=result.root.child("Children")->children;
        if(children.size()!=2||!rbf::find_named(children[0],"selectable")->child("FlowOp"))return 0;
        for(int i=0;i<1;i++){
            auto& item=children.at(1+i);
            auto* action=rbf::find_named(item,"selectable");
            if(!action||action->child("FlowOp")||!action->child("ScriptEventOp"))return 0;
            if(action->child("ScriptEventOp")->child("HashParameter")->text()!=links[i].event)return 0;
        }
        return 1;
    } catch(...) {return 0;}
}
