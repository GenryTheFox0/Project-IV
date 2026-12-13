using System.Diagnostics;
using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using static PrimeAwards.Art;
using Path=System.IO.Path;

namespace PrimeAwards;
static class Art {
    internal static readonly FontFamily Icons=new(new Uri(AppContext.BaseDirectory,UriKind.Absolute),"./Assets/#lucide");
    internal static SolidColorBrush ColorOf(string hex){
        var b=(SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        b.Freeze(); return b;
    }
    internal static TextBlock Icon(string name,double size,string color="#F1F4F2")=>new(){
        FontFamily=Icons,FontWeight=FontWeights.Normal,FontSize=size,Text=Catalog.Glyph[name],
        VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,
        Foreground=ColorOf(color)
    };
    public static void Shot(FrameworkElement view,string name,int w,int h){
        var size=new Size(w,h);
        view.Measure(size);view.Arrange(new Rect(size));view.UpdateLayout();
        var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        bitmap.Render(view);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var output=File.Create(name);encoder.Save(output);
    }
    public static void Sound(bool legend=false){
        try{new SoundPlayer(Catalog.PathTo(legend?"Legend.wav":"Unlock.wav")).Play();}
        catch(Exception e) when(e is IOException or InvalidOperationException or TimeoutException){}
    }
}
partial class Desk:Window {
    readonly Store store;
    readonly HashSet<string> shown=new();
    int filter;
    bool entered;
    bool building;
    Goal? goal;
    static readonly string[] Names={"Все","Получено","Осталось","Скрытые","Мои цели"};
    internal Desk(Store s){
        store=s; InitializeComponent();
        Brand.Source=Pic("brand.png");
        Skyline.ImageSource=Pic("Leonida.png");
        Pair.Source=Pic("Duo.png");VI.Source=Pic("VI.png");
        Loaded+=(_,_)=>{TileSizes();Enter();};
        MaxHeight=SystemParameters.WorkArea.Height;
        if(Height>MaxHeight) Height=MaxHeight;
        if(Width>SystemParameters.WorkArea.Width)Width=SystemParameters.WorkArea.Width;
        IconLoad();
        for(int i=0;i<Names.Length;i++){
            int index=i;
            var button=new Button{Margin=new Thickness(0,0,6,0),Padding=new Thickness(10,8,10,8)};
            button.Click+=(_,_)=>{filter=index;Reload();};
            Filters.Children.Add(button);
        }
        Activated+=(_,_)=>{if(entered){var updates=store.Sync();Reload();AlertsCenter.Add(updates,store.Current);}};
        PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Escape){
                if(Query.Text!="")Query.Clear();
                else if(goal!=null && shown.Remove(goal.Id))Reload();
                else Close();
                e.Handled=true;
            }
        };
        Reload();
    }
    static readonly Dictionary<string,BitmapImage> images=new();
    public static BitmapImage Pic(string file){
        if(!images.TryGetValue(file,out var image)){
            image=new BitmapImage();
            image.BeginInit();
            image.CacheOption=BitmapCacheOption.OnLoad;
            image.UriSource=new Uri(Catalog.PathTo(file));
            image.EndInit();image.Freeze();
            images[file]=image;
        }
        return image;
    }
    static readonly string[] Buildings={"skyline.jpg","keys.jpg","boulevard.jpg"};
    void GridChanged(object sender,SizeChangedEventArgs e){
        if(e.WidthChanged)TileSizes();
    }
    void TileSizes(){
        int columns=Math.Clamp((int)((Rows.ActualWidth-25)/164),3,8);
        var width=Math.Floor((Rows.ActualWidth-25)/columns);
        if(width<60)return;
        foreach(ListBoxItem row in Rows.Items){
            row.Width=width;
            var grid=(Grid)row.Content;
            grid.Height=width-17;
        }
    }
    static void Rise(UIElement view,int ms,int delay,double by){
        var anim=new TranslateTransform(0,by);
        view.RenderTransform=anim;
        var ease=new CubicEase{EasingMode=EasingMode.EaseOut};
        view.Opacity=0;
        view.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(ms)){BeginTime=TimeSpan.FromMilliseconds(delay),EasingFunction=ease});
        anim.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(by,0,TimeSpan.FromMilliseconds(ms)){BeginTime=TimeSpan.FromMilliseconds(delay),EasingFunction=ease});
    }
    void Enter(){
        entered=true;
        if(!SystemParameters.ClientAreaAnimation)return;
        Rise(Filters,235,0,6); Rise(Card,375,65,21);
        var cols=Math.Clamp((int)((Rows.ActualWidth-25)/164),3,8);
        for(int i=0;i<Math.Min(cols*4,Rows.Items.Count);i++)Rise((ListBoxItem)Rows.Items[i],310,28*(i%cols)+51*(i/cols),24);
        Progress.BeginAnimation(WidthProperty,new DoubleAnimation(0,TrackBar.ActualWidth*store.Current.Done.Count/55,TimeSpan.FromMilliseconds(680)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
    }
    void IconLoad(){
        SearchIcon.FontFamily=Icons;SearchIcon.FontSize=16;SearchIcon.Text=Catalog.Glyph["search"];
        Mark.FontFamily=Icons;
    }
    static bool TextMatch(string title,string query)=>title.Contains(query,StringComparison.OrdinalIgnoreCase);
    bool Secret(Goal g)=>g.Hidden&&!store.Current.Done.ContainsKey(g.Id)&&!shown.Contains(g.Id);
    static string NameOf(Goal g,bool locked)=>locked?"Скрытое достижение":g.Name;
    void BarSize(object sender,SizeChangedEventArgs e)=>SetBar();
    void SetBar(){
        if(Progress==null)return;
        var width=TrackBar.ActualWidth*store.Current.Done.Count/Catalog.All.Count;
        if(!IsVisible)Progress.Width=width;
        else Progress.BeginAnimation(WidthProperty,new DoubleAnimation(width,TimeSpan.FromMilliseconds(270)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
    }
    void SearchChanged(object sender,TextChangedEventArgs e){
        if(Rows!=null)Reload();
    }
    void DragTitle(object s,MouseButtonEventArgs e){
        if(e.ClickCount==2)Maximize(s,e);
        else if(e.LeftButton==MouseButtonState.Pressed)DragMove();
    }
    void CloseWindow(object s,RoutedEventArgs e)=>Close();
    void Minimize(object s,RoutedEventArgs e)=>WindowState=WindowState.Minimized;
    void Maximize(object s,RoutedEventArgs e)=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
    void ToggleAudio(object s,RoutedEventArgs e){
        var menu=new ContextMenu{PlacementTarget=AudioButton,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom};
        foreach(var (mode,label) in new[]{(3,"Авто · по типу награды"),(2,"Xbox Series · длинный сигнал"),(1,"Xbox · короткий сигнал"),(0,"Без звука")}){
            var it=new MenuItem{Header=label,IsChecked=mode==(!store.Current.Sound?0:store.Current.AutoSound?3:store.Current.Extended?2:1)};
            it.Click+=(_,_)=>{store.Mutate(p=>{p.Sound=mode!=0;p.Extended=mode==2;p.AutoSound=mode==3;});Reload();if(mode!=0)Sound(mode==2);};
            menu.Items.Add(it);
        }
        menu.IsOpen=true;
    }
    void ToggleNotify(object s,RoutedEventArgs e){store.Mutate(p=>p.ShowPopups=!p.ShowPopups);Reload();}
    void AvatarClick(object s,RoutedEventArgs e){
        var menu=new ContextMenu{PlacementTarget=Gamer,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom,Background=ColorOf("#29352F"),Foreground=Brushes.White};
        foreach(var (id,label) in new[]{("prime","Project IV"),("cat","Кот"),("squirrel","Белка"),("bird","Птица"),("ghost","Призрак"),("rabbit","Заяц"),("gamepad-2","Геймпад"),("crown","Корона")}){
            var it=new MenuItem{Header=label,Icon=Art.Icon(id=="prime"?"star":id,16,"#A6F5A4"),IsChecked=store.Current.Avatar==id};
            it.Click+=(_,_)=>{store.Mutate(p=>p.Avatar=id);Reload();};
            menu.Items.Add(it);
        }
        menu.IsOpen=true;
    }
    void Reload(){
        building=true;
        var p=store.Current;
        var done=p.Done;
        int n=done.Count;
        var bySave=done.Values.Count(x=>x.Origin=="save");
        int hidden=Catalog.All.Count(x=>x.Hidden&&!done.ContainsKey(x.Id));
        int[] counts={55,n,55-n,hidden,p.Marks.Count};
        Hint.Visibility=Query.Text.Length==0?Visibility.Visible:Visibility.Hidden;
        Count.Text=$"Открыто  {n} из 55";Points.Text=$"{store.Points} / 1000 G";
        double part=(double)n/55;
        Percentage.Text=$"{Math.Round(part*100)}%";
        var a=Math.PI*2*Math.Min(.99999,part);
        var fig=new PathFigure{StartPoint=new Point(41.5,3.5)};
        fig.Segments.Add(new ArcSegment(new Point(41.5+38*Math.Sin(a),41.5-38*Math.Cos(a)),new Size(38,38),0,part>.5,SweepDirection.Clockwise,true));
        Ring.Data=part>0?new PathGeometry(new[]{fig}):null;
        Note.Text=$"Подтверждено по сюжету   {bySave}     •     В закладках   {p.Marks.Count}";
        SetBar();
        AudioButton.Content=Art.Icon(p.Sound?"volume-2":"volume-x",18);
        AudioButton.ToolTip=!p.Sound?"Звук выключен":p.AutoSound?"Звук по типу достижения":p.Extended?"Звук Xbox Series · редкое достижение":"Короткий сигнал Xbox";
        Alerts.Content=Art.Icon(p.ShowPopups?"bell":"bell-off",18);
        Alerts.ToolTip=p.ShowPopups?"Выключить уведомления":"Включить уведомления";
        Avatar.Children.Clear();
        if(p.Avatar=="prime" || !Catalog.Glyph.ContainsKey(p.Avatar))
            Avatar.Children.Add(new Ellipse{Fill=new ImageBrush(new BitmapImage(new Uri(Catalog.PathTo("profile.png"))))});
        else{
            Avatar.Children.Add(new Ellipse{Fill=ColorOf("#245A33")});
            Avatar.Children.Add(Art.Icon(p.Avatar,21,"#B2F6A2"));
        }
        for(var i=0;i<Filters.Children.Count;i++){
            var b=(Button)Filters.Children[i];
            b.Content=$"{Names[i]}  {counts[i]}";b.Background=ColorOf(i==filter?"#FFA0CA":"#261D34");b.Foreground=ColorOf(i==filter?"#201324":"#E3EAE4");
        }
        var keep=goal?.Id;
        Rows.Items.Clear();int selection=0;
        foreach(var g in Catalog.All.OrderByDescending(g=>done.ContainsKey(g.Id)).ThenBy(g=>g.Id=="legend").ThenBy(g=>g.Hidden)){
            bool got=done.ContainsKey(g.Id), secret=Secret(g);
            if((filter==1&&!got)||(filter==2&&got)||(filter==3&&(!g.Hidden||got))||(filter==4&&!p.Marks.Contains(g.Id)))continue;
            string name=NameOf(g,secret);
            if(!TextMatch(name,Query.Text.Trim())&&!TextMatch(Catalog.Groups[g.Group],Query.Text.Trim()))continue;
            var row=new Grid();
            row.Height=185;
            var bg=new Border{CornerRadius=new CornerRadius(6),Background=ColorOf(secret?"#30233F":"#4D3056")};
            if(!secret){
                bg.Background=new ImageBrush(Pic("Awards/"+g.Id+".png")){Stretch=Stretch.Uniform,AlignmentY=AlignmentY.Center};
                RenderOptions.SetBitmapScalingMode(bg,BitmapScalingMode.HighQuality);
            }
            row.Children.Add(bg);
            if(secret){
                var symbol=Art.Icon("lock-keyhole",34,"#CEB6E0");
                symbol.Margin=new Thickness(0,0,0,40);row.Children.Add(symbol);
            }
            var tint=new LinearGradientBrush{StartPoint=new Point(0,.52),EndPoint=new Point(0,1)};
            tint.GradientStops.Add(new GradientStop(Color.FromArgb(0,20,16,30),0));
            tint.GradientStops.Add(new GradientStop(Color.FromArgb(151,20,16,30),.56));
            tint.GradientStops.Add(new GradientStop(Color.FromArgb(245,20,16,30),1));
            row.Children.Add(new Border{Background=tint,CornerRadius=new CornerRadius(6)});
            var price=new Border{HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(8),
                Padding=new Thickness(8,3,8,4),Background=ColorOf("#E11B1224"),CornerRadius=new CornerRadius(6),Child=new TextBlock{Text=g.Score+" G",FontWeight=FontWeights.Bold,FontSize=12}};
            row.Children.Add(price);
            if(got)row.Children.Add(new Border{Width=25,Height=25,Margin=new Thickness(8),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,
                CornerRadius=new CornerRadius(14),Background=ColorOf("#95F193"),Child=Art.Icon("check",16,"#143C1C")});
            if(p.Marks.Contains(g.Id))row.Children.Add(new Border{Width=25,Height=25,Margin=new Thickness(8),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,CornerRadius=new CornerRadius(14),Background=ColorOf("#381828"),Child=Art.Icon("star",16,"#FFD983")});
            var label=new TextBlock{Text=name,FontSize=14,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,TextTrimming=TextTrimming.CharacterEllipsis,
                VerticalAlignment=VerticalAlignment.Bottom,Foreground=Brushes.White,MaxHeight=42,Margin=new Thickness(10,0,8,10)};
            row.Children.Add(label);
            if(g.Id==keep)selection=Rows.Items.Count;
            var holder=new ListBoxItem{Tag=g,Content=row};
            var floatUp=new TranslateTransform();
            row.RenderTransform=floatUp;
            holder.MouseEnter+=(_,_)=>floatUp.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(-3,TimeSpan.FromMilliseconds(140)));
            holder.MouseLeave+=(_,_)=>floatUp.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(0,TimeSpan.FromMilliseconds(180)));
            Rows.Items.Add(holder);
        }
        TileSizes();
        building=false;
        if(Rows.Items.Count>0){Rows.SelectedIndex=selection;Rows.ScrollIntoView(Rows.SelectedItem);}
        else{goal=null;Card.Visibility=Visibility.Hidden;Empty.Visibility=Visibility.Visible;}
        Foot.Text="В счёт идут только цели, найденные в сохранениях. Закладки очков не дают.";
    }
    static string Origin(Credit c)=>c.Origin switch{"save"=>"По сохранению","complete"=>"Все цели выполнены",_=>"Отмечено вручную"};
    void Selected(object s,SelectionChangedEventArgs e){
        if(building||Rows.SelectedItem is not ListBoxItem item)return;
        goal=(Goal)item.Tag;
        var g=goal;var locked=Secret(g);var earned=store.Current.Done.GetValueOrDefault(g.Id);
        Card.Visibility=Visibility.Visible;Empty.Visibility=Visibility.Collapsed;
        TitleText.Text=NameOf(g,locked);Mark.Text=locked?Catalog.Glyph["lock-keyhole"]:"";
        HeroArt.Source=locked?null:Pic("Awards/"+g.Id+".png");
        var bg=Buildings[g.Group%Buildings.Length];
        FillTop.Background=new ImageBrush(Pic(bg)){Stretch=Stretch.UniformToFill};
        if(IsVisible && SystemParameters.ClientAreaAnimation){
            Rise(Postcard,285,0,13);Rise(TitleText,235,20,7);
            FillTop.BeginAnimation(OpacityProperty,new DoubleAnimation(.25,1,TimeSpan.FromMilliseconds(340)));
        }
        Group.Text=Catalog.Groups[g.Group].ToUpperInvariant();Worth.Text=g.Score+" G";
        StateLabel.Text=earned!=null?"✓   ПО СЮЖЕТУ":g.Id=="legend"?"МИФИЧЕСКОЕ":store.Current.Marks.Contains(g.Id)?"★   В МОИХ ЦЕЛЯХ":"ЕЩЁ НЕ ПОЛУЧЕНО";
        StateLabel.Foreground=ColorOf(earned!=null?"#9EFDB2":"#FFB6DA");
        Proof.Text=earned!=null?"Определено по названию миссии в сохранении":locked?"Спойлеры скрыты":g.Id=="legend"?"Требуются 54 подтверждённые цели":Story.Supports(g.Id)?"Проверяется по сюжетному сохранению":"Автопроверка пока недоступна";
        Description.Text=locked?"Название и условие могут раскрыть сюжет.":g.Detail;
        OriginalButton.IsEnabled=!locked;
        OriginalButton.ToolTip=locked?"Сначала раскрой описание":"Открыть оригинал на Exophase";
        ActionButton.Content=locked?"Раскрыть описание":earned!=null?"✓   Уже в коллекции":g.Id=="legend"?"Подтверждено   "+store.Current.Done.Count+" / 54":store.Current.Marks.Contains(g.Id)?"★   Убрать из моих целей":"☆   Добавить в мои цели";
        ActionButton.IsEnabled=g.Id!="legend"&&earned==null;
        ActionButton.Background=ColorOf(earned!=null?"#92F5B6":"#FFA0CB");
    }
    void ActionClicked(object sender,RoutedEventArgs e){
        if(goal is not Goal g||g.Id=="legend")return;
        if(Secret(g)){shown.Add(g.Id);Reload();return;}
        store.Mark(g.Id);
        Reload();
    }
    void Original(object s,RoutedEventArgs e){
        if(goal is Goal g&&!Secret(g)&&Uri.TryCreate(g.Url,UriKind.Absolute,out var page)&&page.Host=="www.exophase.com"&&page.Scheme=="https")
            Process.Start(new ProcessStartInfo(page.AbsoluteUri){UseShellExecute=true});
    }
    void Demo(object sender,RoutedEventArgs e)=>AlertsCenter.Demo(store.Current,goal!=null&&!Secret(goal)?goal:Catalog.All.First(g=>g.Id=="stunts"));
    public void RefreshView()=>Reload();
}

