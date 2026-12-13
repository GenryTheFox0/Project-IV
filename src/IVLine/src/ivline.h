#pragma once
#include "kerosene.h"
namespace line {
inline int police=-1, money=-1, history=-1, contacts=-1, movement=-1, skills=-1, quick=-1, profile=-1;
int missionMenu();
int buildStudio();
void tick(double now);
void closeRun();
void resetEffects();
void drawHud(double now);
void load();
std::wstring folder();
int quickKey();
}
namespace weapons { void lineReset(); }
namespace player { void lineCheats(ui::Menu&); }
namespace criminal { void lineUnlock(); }
namespace vehicles { void lineGarage(ui::Menu&); void lineReset(); }
namespace anims { void lineRestore(unsigned id); unsigned linePose(); }
