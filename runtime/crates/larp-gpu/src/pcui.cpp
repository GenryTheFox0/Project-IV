// Project IV - localised controls & renderer pages. Design grid: 1600 x 900.
// Rasterised on a menu change only, never on a gameplay frame.
#define NOMINMAX
#include <windows.h>
#include <gdiplus.h>
#include <algorithm>
#include <array>
#include <string>
#include <cmath>
#include <cwctype>
#include <cstdint>
#include <vector>
#include <cstdlib>
using namespace Gdiplus;
namespace {
using Str=std::wstring;
const Color white(255,255,255),ink(37,25,48),muted(218,203,222),pink(255,139,185),clear(70,254,232,248);
void roundpath(GraphicsPath& path,float x,float y,float w,float h,float r){
    r=std::min({r,w*.5f,h*.5f}); const auto d=r*2;
    path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);
    path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);path.CloseFigure();
}
struct Art{
    Graphics& g;
    void box(float x,float y,float w,float h,Color c,float r=0){
        SolidBrush b(c); if(!r)g.FillRectangle(&b,x,y,w,h);
        else{GraphicsPath path;roundpath(path,x,y,w,h,r);g.FillPath(&b,&path);}
    }
    void grad(float x,float y,float w,float h,Color a,Color b,float r=0,float angle=90){
        LinearGradientBrush brush(RectF(x-1,y-1,w+2,h+2),a,b,angle);
        if(!r)g.FillRectangle(&brush,x,y,w,h);
        else{GraphicsPath path;roundpath(path,x,y,w,h,r);g.FillPath(&brush,&path);}
    }
    void line(float x,float y,float u,float v,Color c,float w=1){
        Pen pen(c,w);g.DrawLine(&pen,x,y,u,v);
    }
    void text(const Str& s,float x,float y,float w,float h,float size,Color c=white,int align=0,int style=0,bool wrap=false){
        if(s.empty())return;
        Font font(style==2?L"Impact":L"Segoe UI",size,style==1?FontStyleBold:FontStyleRegular,UnitPixel);
        SolidBrush b(c); StringFormat fmt;fmt.SetAlignment(align==1?StringAlignmentCenter:align==2?StringAlignmentFar:StringAlignmentNear);
        fmt.SetLineAlignment(StringAlignmentCenter);fmt.SetTrimming(StringTrimmingEllipsisCharacter);
        if(!wrap)fmt.SetFormatFlags(StringFormatFlagsNoWrap);
        g.DrawString(s.c_str(),-1,&font,RectF(x,y,w,h),&fmt,&b);
    }
    void palm(float x,float y,float s,float tilt){
        auto save=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(s,s);g.RotateTransform(tilt);
        SolidBrush trunk(Color(82,28,12,43));
        GraphicsPath p;p.AddBezier(0.f,0.f,-30.f,128.f,0.f,308.f,52.f,426.f);
        p.AddLine(52.f,426.f,85.f,426.f);p.AddBezier(85.f,426.f,9.f,290.f,-13.f,134.f,4.f,0.f);p.CloseFigure();g.FillPath(&trunk,&p);
        for(int i=-4;i<=4;++i){
            auto span=g.Save();g.RotateTransform(i*26.f);float len=178.f+21.f*std::sin(12.5f+i*8.f);
            for(int j=0;j<20;++j){
                float t=j/20.f;float fy=-len*t,fx=55*t*t;float l=std::sin(t*3.f+.1f)*34+8;
                for(int sign:{-1,1}){
                    GraphicsPath leaf;float dx=sign*l;
                    leaf.AddBezier(fx-2,fy,fx+dx*.7f,fy-14,fx+dx,fy-20,fx+dx*1.1f,fy-38.f);
                    leaf.AddBezier(fx+dx*1.1f,fy-38.f,fx+dx*.85f,fy-22.f,fx+dx*.3f,fy+8,fx+2,fy+5);
                    g.FillPath(&trunk,&leaf);
                }
            }
            g.Restore(span);
        }
        g.Restore(save);
    }
    void background(){
        grad(0,0,1600,900,Color(74,44,84),Color(160,84,137),0,330);
        grad(0,0,1600,900,Color(0,34,19,51),Color(185,30,18,47));
        palm(1436,662,1.52f,-24);palm(1169,778,1.24f,6);palm(1570,747,.94f,-9);
        grad(0,0,1600,900,Color(0,32,18,43),Color(165,32,17,48),0,90);
    }
    bool hot(const Str& key,const Str& bind){
        Str keys=L","+bind+L",";keys.erase(std::remove(keys.begin(),keys.end(),L' '),keys.end());
        auto hit=[&](const Str& k){return keys.find(L","+k+L",")!=Str::npos;};
        return hit(key)||((key==L"Shift"||key==L"Ctrl"||key==L"Alt")&&(hit(L"L"+key)||hit(L"R"+key)));
    }
    void key(float x,float y,float w,float h,const Str& label,bool on=false){
        if(on)box(x-3,y-3,w+6,h+7,Color(95,255,90,155),7);
        box(x,y+3,w,h,on?Color(162,38,103):Color(151,144,167),4);
        grad(x,y,w,h,on?Color(255,194,221):white,on?Color(255,101,161):Color(227,225,237),4);
        text(label,x-2,y,w+4,h,label.size()>3?12.4f:14.5f,ink,1,1);
    }
    void keyboard(float x,float y,const Str& binding){
        auto trans=g.Save();g.TranslateTransform(x,y);
        box(-5,12,647,245,Color(80,24,7,40),22);
        box(-3,4,641,244,Color(47,30,57),19);
        grad(0,5,635,237,white,Color(176,164,188),16);
        grad(1,0,633,235,Color(252,252,255),Color(210,205,222),16);
        box(12,13,611,207,Color(123,115,137),8);
        struct K{const wchar_t*t;float size=1.f;};
        auto draw=[&](int row,std::initializer_list<K> ks){
            float total=0;for(auto& k:ks)total+=k.size;
            float dx=16,dy=17+row*40.f;
            for(auto& k:ks){
                float dw=606*k.size/total; Str name=k.t;
                auto label=name==L"Space"?L"ПРОБЕЛ":name==L"Up"?L"↑":name==L"Left"?L"←":name==L"Right"?L"→":name==L"Down"?L"↓":name;
                key(dx,dy,dw-4,33,label,hot(name,binding)); dx+=dw;
            }
        };
        draw(0,{{L"Esc"},{L"1"},{L"2"},{L"3"},{L"4"},{L"5"},{L"6"},{L"7"},{L"8"},{L"9"},{L"0"},{L"-"},{L"="},{L"Backspace",2.4f}});
        draw(1,{{L"Tab",1.5f},{L"Q"},{L"W"},{L"E"},{L"R"},{L"T"},{L"Y"},{L"U"},{L"I"},{L"O"},{L"P"},{L"["},{L"]"},{L"\\",1.4f}});
        draw(2,{{L"CapsLock",2.05f},{L"A"},{L"S"},{L"D"},{L"F"},{L"G"},{L"H"},{L"J"},{L"K"},{L"L"},{L";"},{L"'"},{L"Enter",2.3f}});
        draw(3,{{L"Shift",2.4f},{L"Z"},{L"X"},{L"C"},{L"V"},{L"B"},{L"N"},{L"M"},{L","},{L"."},{L"/"},{L"Up"},{L"Shift",1.7f}});
        draw(4,{{L"Ctrl",1.45f},{L"Win",1.25f},{L"Alt",1.3f},{L"Space",5.55f},{L"Alt",1.2f},{L"Ctrl",1.25f},{L"Left"},{L"Down"},{L"Right"}});
        line(265,230,370,230,Color(255,98,165),3);
        auto mouse=g.Save();g.TranslateTransform(672.f,13.f);
        box(-4,7,132,219,Color(84,26,10,40),66);box(-2,1,128,216,Color(46,27,48),64);
        grad(0,0,124,212,white,Color(215,206,227),61,29);
        for(int i=1;i<=2;++i){
            float x0=i==1?4.f:64.f;
            grad(x0,5,56,89,hot(i==1?L"Mouse1":L"Mouse2",binding)?pink:white,hot(i==1?L"Mouse1":L"Mouse2",binding)?Color(252,57,138):Color(223,222,235),27);
        }
        line(62,1,62,99,Color(75,57,80),1.5f);
        box(51,26,22,47,ink,10);box(54,29,16,40,hot(L"Mouse3",binding)?pink:Color(96,86,109),7);
        for(int i=0;i<6;++i)line(56,35+i*5.f,68,35+i*5.f,Color(147,131,162));
        box(-2,85,6,27,hot(L"Mouse4",binding)?pink:ink,3);box(-2,117,6,25,hot(L"Mouse5",binding)?pink:ink,3);
        text(L"IV",23,131,78,43,26,Color(142,121,153),1,1);
        g.Restore(mouse);g.Restore(trans);
    }
    void paint(const uint32_t* p,const wchar_t*const* t){
        int tab=p[0];bool keys=tab==0;
        if(tab==3){
            // Only already installed Prime media is used. Draw once per selection.
            static const auto assets=[](){
                wchar_t buf[32768]{};auto n=GetModuleFileNameW(nullptr,buf,32768);
                Str root(buf,n);
                return root.substr(0,root.find_last_of(L"\\/")+1)+L"art\\";
            }();
            static Bitmap* city=Bitmap::FromFile((assets+L"city.jpg").c_str());
            static Bitmap* brand=Bitmap::FromFile((assets+L"brand.png").c_str());
            g.SetInterpolationMode(InterpolationModeHighQualityBicubic);
            if(city && city->GetWidth()>0)g.DrawImage(city,0,0,1600,900);
            else background();
            grad(0,0,1600,900,Color(14,32,12,53),Color(215,7,5,21));
            grad(0,0,1600,900,Color(249,14,9,29),Color(18,30,8,36),0,1);
            if(brand && brand->GetWidth()>0)g.DrawImage(brand,81,62,172,114);
            text(L"ВАЙС-СИТИ",1216,82,298,45,19,white,2,1);
            line(88,294,154,294,pink,4);
            text(L"ВЫЙТИ НА",79,304,923,101,83,white,0,2);
            text(L"РАБОЧИЙ СТОЛ?",79,391,927,101,83,white,0,2);
            text(L"Несохранённый прогресс будет потерян.",85,493,914,60,27,Color(248,238,249));
            text(t[2],86,550,900,35,19,muted,0,0);
            for(int i=0;i<2;++i){
                float x=i?502.f:88.f,w=i?231.f:395.f;
                bool selected=p[1]==unsigned(i);
                PointF points[]={{x+9,602},{x+w,602},{x+w-9,673},{x,673}};
                SolidBrush brush(selected?white:Color(144,39,26,50)); Pen rim(selected?white:Color(130,234,216,248),1.25f);
                g.FillPolygon(&brush,points,4);g.DrawPolygon(&rim,points,4);
                if(selected)line(x+2,675,x+w-10,675,pink,4);
                text(i==0?L"ОСТАТЬСЯ В ИГРЕ":L"ВЫЙТИ",x,601,w,72,23,selected?ink:white,1,1);
            }
            line(87,791,1510,791,clear);
            text(L"←   →    Выбрать      /      Enter    Подтвердить      /      Esc    Назад",81,804,1430,46,19,white,2,1);
            return;
        }
        background();
        // The title paints its real tabs on top. The unused rows in this
        // upload texture are a small atlas for the moving selection fill.
        if(p[9] && p[3]<p[4]){
            box(40,0,600,52,Color(84,53,88));
            text(t[4+2*p[3]],53,0,355,48,20,white);
            text(t[5+2*p[3]],407,0,217,48,18,Color(252,220,239),2,1);
            box(730,65,750,31,Color(105,83,111));
        }else{
            text(L"НАСТРОЙКИ",39,17,800,49,32,white,0,2);
            text(L"PROJECT IV     /     PC",1140,24,420,39,16,muted,2,1);
            text(keys?L"УПРАВЛЕНИЕ ПК":L"ГРАФИКА",39,77,525,44,23,white,0,2);
            line(44,125,1555,125,clear);
        }
        if(keys){
            box(44,159,35,23,white,3);box(46,161,31,19,Color(82,48,88),2);
            for(int j=0;j<2;j++)for(int k=0;k<6;k++)box(49+4.4f*k,164+4.5f*j,3,3,white);
            box(55,174,14,2,white);
        }else{
            box(44,158,35,22,white,2);box(46,160,31,18,Color(82,48,88));
            line(61,180,61,185,white,2);line(52,185,70,185,white,2);
        }
        text(keys?L"НАЗНАЧЕНИЕ КЛАВИШ":tab==1?L"ГРАФИКА И ЭКРАН":L"ИЗОБРАЖЕНИЕ И ЧАСТОТА",88,146,510,46,25,white,0,2);
        text(std::to_wstring(p[1]+1)+L" / "+std::to_wstring(p[2]),494,145,143,44,19,muted,2);
        for(unsigned i=0;i<p[4];++i){
            bool sel=i==p[3];float y=199+49.f*i;
            line(44,y,631,y,clear);
            if(sel){grad(43,y,594,49,white,Color(220,206,191,218),0,2);box(43,y,5,49,pink);}
            text(t[4+2*i],53,y,355,48,20,sel?ink:white);
            text(t[5+2*i],407,y,217,48,18,sel?ink:Color(252,220,239),2,1);
        }
        box(645,199,5,539,Color(45,241,222,246),2);
        const float thumb=539.f*std::min(1.f,11.f/std::max(1u,p[2]));
        box(645,199+(539-thumb)*(p[1]-p[3])/std::max(1,int(p[2])-11),5,thumb,Color(160,252,224,242),2);
        Str heading(t[0]);if(!heading.empty())CharUpperBuffW(heading.data(),(DWORD)heading.size());
        text(heading,702,158,813,63,31,white,1,2);
        if(keys){
            text(p[5]?L"НАЖМИТЕ НОВУЮ КЛАВИШУ":t[3],705,224,812,55,26,pink,1,1);
            line(1105,287,1105,320,pink,2);
            keyboard(706,329,t[3]);
            text(L"КЛАВИАТУРА И МЫШЬ",695,599,816,31,15,pink,1,1);
            text(t[1],711,635,795,96,21,white,1,0,true);
        }else{
            text(t[3],698,243,818,72,38,pink,1,1);
            text(t[1],766,334,691,172,23,white,1,0,true);
            text(L"ВИДЕОПАМЯТЬ",733,568,432,45,23,white,0,2);
            float ratio=p[8]?float(p[7])/p[8]:0;
            text(p[8]?std::to_wstring(p[7])+L" / "+std::to_wstring(p[8])+L" МиБ":L"Нет данных",1000,568,473,45,21,ratio>=1?pink:white,2,1);
            box(735,622,738,12,Color(90,255,255,255),6);
            if(ratio>0)box(735,622,738*std::min(1.f,ratio),12,ratio>=.95f?pink:Color(103,229,209),6);
            text(L"Текущий расход и доступный игре бюджет видеокарты",730,645,750,50,18,muted);
        }
        if(t[2][0])text(t[2],44,749,1505,54,18,pink,0,1);
        line(44,808,1556,808,clear);
        text(keys?L"Enter    Назначить        Del    Убрать        Tab / Q    Раздел":L"←   →    Изменить        Колесо мыши    Прокрутка",41,823,865,48,18,white,0,1);
        if(!keys){
            box(960,821,344,49,p[6]?white:Color(31,255,255,255),3);
            text(L"ПРИМЕНИТЬ     ENTER",960,821,344,49,18,p[6]?ink:muted,1,1);
        }
        box(1325,821,228,49,Color(48,255,255,255),3);
        text(L"НАЗАД    ESC",1325,821,228,49,18,white,1,1);
    }
};
}
extern "C" int iv30_page(unsigned w,unsigned h,unsigned char* dst,const uint32_t* params,const wchar_t*const* strings){
    try{
        static const ULONG_PTR token=[](){ULONG_PTR id=0;GdiplusStartupInput cfg;return GdiplusStartup(&id,&cfg,nullptr)==Ok?id:ULONG_PTR(0);}();
        if(!token || !w || !h || !dst || params[0]>3 || params[4]>11) return 0;
        Bitmap bmp(w,h,PixelFormat32bppRGB);
        if(bmp.GetLastStatus()!=Ok)return 0;
        {Graphics g(&bmp);g.SetSmoothingMode(SmoothingModeAntiAlias);g.SetTextRenderingHint(TextRenderingHintAntiAliasGridFit);
         g.ScaleTransform(w/1600.f,h/900.f);Art{g}.paint(params,strings);}
        Rect r(0,0,w,h); BitmapData bits{};
        if(bmp.LockBits(&r,ImageLockModeRead,PixelFormat32bppRGB,&bits)!=Ok)return 0;
        for(unsigned y=0;y<h;y++){
            auto row=(const BYTE*)bits.Scan0+ptrdiff_t(y)*bits.Stride;
            for(unsigned x=0;x<w;x++){*dst++=row[4*x+2];*dst++=row[4*x+1];*dst++=row[4*x];}
        }
        bmp.UnlockBits(&bits);return 1;
    } catch(...) {return 0;}
}
