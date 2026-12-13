using System.Globalization;
using System.Windows;
using System.Windows.Media;
using static PrimeAwards.Art;
using static System.Math;
namespace PrimeAwards;

// All positions depend on the clock, so a busy game can miss a desktop
// redraw without making the animation drift out of time with its chime.
sealed class Ceremony:FrameworkElement {
    public readonly bool Rare;
    public readonly double Duration;
    readonly Goal goal;
    readonly int score;
    readonly bool demo;
    readonly string tint,second;
    readonly Dictionary<string,FormattedText> texts=new();
    double t;
    static double Sat(double v)=>Clamp(v,0,1);
    static double Smooth(double v){v=Sat(v);return v*v*(3-2*v);}
    static double Ease(double v)=>1-Pow(1-Sat(v),4);
    static Color C(string code)=>(Color)ColorConverter.ConvertFromString(code);
    static readonly Dictionary<string,SolidColorBrush> brushes=new();
    static SolidColorBrush B(string c){
        if(!brushes.TryGetValue(c,out var b)){b=ColorOf(c);brushes.Add(c,b);}
        return b;
    }
    static Pen Line(string c,double w)=>new(B(c),w){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
    static void Push(DrawingContext dc,double opacity)=>dc.PushOpacity(Sat(opacity));
    public Ceremony(Goal target,int points,bool preview,bool rare){
        Width=680;Height=244;Rare=rare;Duration=rare?6.75:4.85;
        goal=target;score=points;demo=preview;
        tint=rare?"#8FE6FF":"#A4FC9D";
        second=rare?"#EB93FF":"#50FDA6";
    }
    public void Seek(double time){t=time;InvalidateVisual();}
    public bool Dynamic(double time)=>time<2.1||time>Duration-.65||(time>=2.6&&time<3.12);
    static void Polygon(DrawingContext dc,string c,params Point[] pts){
        var poly=new StreamGeometry();
        using(var path=poly.Open()){
            path.BeginFigure(pts[0],true,true);
            for(int i=1;i<pts.Length;i++)path.LineTo(pts[i],true,false);
        }
        poly.Freeze();dc.DrawGeometry(B(c),null,poly);
    }
    static void Glow(DrawingContext dc,Point pt,double radius,string tint,double power){
        var col=C(tint);var clear=Color.FromArgb(0,col.R,col.G,col.B);
        Push(dc,power);dc.DrawEllipse(new RadialGradientBrush(col,clear),null,pt,radius,radius);dc.Pop();
    }
    void TextAt(DrawingContext dc,string value,double x,double midY,double size,string color,double width,bool bold=true,bool icon=false){
        var key=$"{value}/{size}/{color}/{icon}/{bold}";
        if(!texts.TryGetValue(key,out var f)){
            var face=new Typeface(icon?Icons:new FontFamily("Segoe UI"),FontStyles.Normal,!icon&&bold?FontWeights.SemiBold:FontWeights.Normal,FontStretches.Normal);
            f=new FormattedText(value,CultureInfo.GetCultureInfo("ru-RU"),FlowDirection.LeftToRight,face,size,B(color),1){
                MaxTextWidth=width,MaxLineCount=1,Trimming=TextTrimming.CharacterEllipsis};
            texts.Add(key,f);
        }
        dc.DrawText(f,new Point(x,midY-f.Height/2));
    }
    void Crystal(DrawingContext dc,double angle){
        const int n=8;
        var top=new Point[n];var rim=new Point[n];var depth=new double[n];
        for(int i=0;i<n;++i){
            double a=angle+i*PI*2/n;
            top[i]=new Point(Cos(a)*20,-22+Sin(a)*5);
            rim[i]=new Point(Cos(a)*36,-5+Sin(a)*9);
            depth[i]=Sin(a+PI/n);
        }
        Polygon(dc,"#D7FAFF",top);
        string[] palette={"#8BE9FF","#908EFF","#BCDFFF","#66CAFF","#634FF2","#5D99F3","#F388FA","#B197FF"};
        foreach(int i in Enumerable.Range(0,n).OrderBy(i=>depth[i])){
            int j=(i+1)%n;
            Polygon(dc,palette[i],top[i],rim[i],rim[j]);
            Polygon(dc,palette[(i+2)%n],top[i],rim[j],top[j]);
            Polygon(dc,palette[(i+5)%n],rim[i],new Point(0,37),rim[j]);
            dc.DrawLine(Line("#90FFFFFF",.85),rim[i],rim[j]);
            dc.DrawLine(Line("#70FAFBFF",.7),rim[i],new Point(0,37));
        }
        Polygon(dc,"#EDFDFF",top);
        dc.DrawLine(Line("#FBFEFF",1.3),new(-13,-15),new(-4,-7));
    }
    void Token(DrawingContext dc,double time){
        var at=new Point(340,122);
        double show=Smooth(time/.12)*(1-Smooth((time-.63)/.32));
        Push(dc,show);
        double big=Ease(time/.37)*(1+.12*Sin(Sat(time/.43)*PI));
        dc.PushTransform(new TranslateTransform(at.X,at.Y));
        dc.PushTransform(new ScaleTransform(big,big));
        Glow(dc,new Point(),109,tint,.66);
        dc.DrawEllipse(new LinearGradientBrush(C(Rare?"#1D3268":"#126B3F"),C("#100D23"),75),Line(tint,2.4),new Point(),47,47);
        if(Rare)Crystal(dc,.22+Ease(time/.86)*PI*.98);
        else TextAt(dc,Catalog.Glyph["trophy"],-23,0,46,"#E2FFDB",57,true,true);
        dc.Pop();dc.Pop();
        for(int k=0;k<2;k++){
            double cycle=Sat((time-.12-.1*k)/.55);
            double radius=41+60*Ease(cycle);
            Push(dc,1-cycle);dc.DrawEllipse(null,Line(k==0?tint:second,1.8),at,radius,radius);dc.Pop();
        }
        dc.Pop();
    }
    void Sparks(DrawingContext dc,double time){
        for(int i=0;i<32;i++){
            double p=Sat((time-.11-(i%7)*.035)/(.78+(i%4)*.105));
            if(p<=0||p>=1)continue;
            double a=i*2.39996323;
            double r0=43+Ease(p)*(31+(i*53%68));
            var pos=new Point(340+1.48*Cos(a)*r0,122+.85*Sin(a)*r0+17*p*p);
            Push(dc,Sin(PI*p));double z=(i%5==1?4:1.55)*(1-p*.45);
            var col=i%3==0?"#FFFFFF":i%3==1?tint:second;
            dc.DrawEllipse(B(col),null,pos,z,z);
            if(i%5==1){
                dc.DrawLine(Line(col,1.2),new Point(pos.X-2*z,pos.Y),new Point(pos.X+2*z,pos.Y));
                dc.DrawLine(Line(col,1.2),new Point(pos.X,pos.Y-2*z),new Point(pos.X,pos.Y+2*z));
            }
            dc.Pop();
        }
    }
    protected override void OnRender(DrawingContext dc){
        if(t<=0||t>=Duration)return;
        double leave=Smooth((t-Duration+.52)/.49);
        Push(dc,1-leave);
        dc.PushTransform(new TranslateTransform(0,34*leave));
        if(t<1.6)Sparks(dc,t);
        double open=Smooth((t-.48)/.54);
        if(open>0){
            var area=new Rect(340-269*open,122-64*open,538*open,128*open);
            double corner=22+(1-open)*22;
            var clip=new RectangleGeometry(area,corner,corner);
            var border=new LinearGradientBrush(C(tint),C(second),12);
            Push(dc,open);
            Glow(dc,new Point(340,122),100,second,.45*(1-open));
            dc.DrawRoundedRectangle(B("#130F1F"),Line("#59120D20",5),area,corner,corner);
            dc.PushClip(clip);
            dc.DrawImage(Desk.Pic("Leonida.png"),new Rect(71,-30,538,303));
            dc.DrawRectangle(new LinearGradientBrush(C("#FE120E20"),C("#C5160E23"),0),null,new Rect(71,58,538,128));
            Push(dc,Smooth((t-.64)/.31));
            var icon=new Rect(84,70,104,104);
            dc.PushClip(new RectangleGeometry(icon,14,14));
            dc.DrawImage(Desk.Pic("Awards/"+goal.Id+".png"),icon);
            dc.Pop();
            dc.DrawRoundedRectangle(null,Line("#60FFFFFF",1),icon,14,14);
            dc.Pop();
            double reveal=Ease((t-.78)/.38), x=207+15*(1-reveal);
            Push(dc,reveal);
            var head=demo?"ПРЕДПРОСМОТР":goal.Id=="legend"?"ВСЕ ЦЕЛИ ВЫПОЛНЕНЫ":"ДОСТИЖЕНИЕ ПОЛУЧЕНО";
            TextAt(dc,Catalog.Glyph[Rare?"gem":"trophy"],x,85,17,tint,23,true,true);
            TextAt(dc,head,x+25,85,12.5,tint,248);
            dc.DrawRoundedRectangle(B("#E022162B"),Line(tint,1),new Rect(515,71,73,28),12,12);
            TextAt(dc,(demo?"":"+")+goal.Score+" G",528,84.5,14,"#FFFFFF",64);
            double flip=Smooth((t-2.65)/.36);
            if(flip<1){
                Push(dc,1-flip);
                TextAt(dc,goal.Name,x,120-8*flip,21,"#FFFCFF",382);
                dc.Pop();
            }
            if(flip>0){
                Push(dc,flip);
                TextAt(dc,goal.Detail,x,120+8*(1-flip),16,"#FFFDFF",382,false);
                dc.Pop();
            }
            double start=demo?score:Max(0,score-goal.Score);
            double shown=start+(score-start)*Ease((t-1.0)/.88);
            var bar=new Rect(x,153,254,5);
            dc.DrawRoundedRectangle(B("#656074"),null,bar,2.5,2.5);
            if(shown>0)dc.DrawRoundedRectangle(border,null,new Rect(x,153,254*shown/1000,5),2.5,2.5);
            TextAt(dc,score+" / 1000 G",472,155,14,"#FFF9FE",121);
            dc.Pop();
            double u=Sat((t-.82)/1.01);
            if(u>0&&u<1){
                var glint=new LinearGradientBrush{StartPoint=new Point(0,.5),EndPoint=new Point(1,.5)};
                glint.GradientStops.Add(new GradientStop(Colors.Transparent,0));glint.GradientStops.Add(new GradientStop(C("#33FFFFFF"),.54));glint.GradientStops.Add(new GradientStop(Colors.Transparent,1));
                dc.PushTransform(new SkewTransform(-22,0));dc.DrawRectangle(glint,null,new Rect(-10+u*725,50,123,155));dc.Pop();
            }
            dc.Pop();
            dc.DrawRoundedRectangle(null,new Pen(border,1.4),area,corner,corner);
            dc.Pop();
        }
        if(t<1)Token(dc,t);
        dc.Pop();dc.Pop();
    }
}
