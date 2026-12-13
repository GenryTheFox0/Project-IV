using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using static PrimeAwards.Art;

namespace PrimeAwards;
static class AlertsCenter {
    static readonly Queue<(Goal goal,int score,bool preview,bool sound,bool extended)> Queue=new();
    static bool active;
    static int Points(Profile profile)=>Catalog.All.Where(t=>profile.Done.ContainsKey(t.Id)).Sum(t=>t.Score);
    static bool Extended(Profile p,Goal g)=>p.AutoSound?g.Id is "legend" or "road" or "final":p.Extended;
    public static void Demo(Profile config,Goal g){
        if(active)return;
        Queue.Enqueue((g,Points(config),true,config.Sound,Extended(config,g)));Next();
    }
    public static void Add(IEnumerable<Goal> goals,Profile config){
        if(!config.ShowPopups)return;
        var entries=goals.Where(g=>config.Done[g.Id].Origin is "save" or "complete").ToList();
        var points=Points(config)-entries.Sum(g=>g.Score);
        foreach(var g in entries){
            points+=g.Score;
            Queue.Enqueue((g,points,false,config.Sound,Extended(config,g)));
        }
        Next();
    }
    static void Next(){
        if(active || Queue.Count==0)return;
        active=true;
        var item=Queue.Dequeue();
        var panel=new Ceremony(item.goal,item.score,item.preview,item.extended);
        var work=SystemParameters.WorkArea;
        var toast=new Window{
            Width=680,Height=244,Left=work.Left+(work.Width-680)/2,Top=work.Bottom-251,
            WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,
            ShowActivated=false,ShowInTaskbar=false,Topmost=true,IsHitTestVisible=false,Focusable=false,Content=panel
        };
        toast.SourceInitialized+=(_,_)=> {
            var handle=new System.Windows.Interop.WindowInteropHelper(toast).Handle;
            SetWindowLongW(handle,-20,GetWindowLongW(handle,-20)|0x08000000|0x20|0x80);
        };
        toast.Show();
        var clock=Stopwatch.StartNew();
        if(item.sound)Sound(item.extended);
        var timer=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(16)};
        timer.Tick+=(_,_)=>{
            double seconds=clock.Elapsed.TotalSeconds;
            if(seconds>=panel.Duration){
                timer.Stop();toast.Close();active=false;Next();return;
            }
            panel.Seek(seconds);
            timer.Interval=TimeSpan.FromMilliseconds(panel.Dynamic(seconds)?16:110);
        };
        timer.Start();
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr handle,int index);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int SetWindowLongW(IntPtr handle,int index,int value);
}
static class Program {
    static FileSystemWatcher? watch;
    static Process? game;
    [STAThread] static int Main(string[] args){
        bool fixture=args.Length==2&&args[0]=="--watch-test";
        bool background=args.Contains("--watch")||fixture;
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        var pc=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"..","State","PC"));
        try{
            Catalog.Validate();
            if(args.Length==2&&args[0]=="--video"){Tests.Video(Path.GetFullPath(args[1]));return 0;}
            if(args.Length==2&&args[0]=="--test"){Tests.Run(Path.GetFullPath(args[1]));return 0;}
            if(fixture){
                var test=Path.GetFullPath(args[1]);
                pc=Path.Combine(test,"watch-"+Guid.NewGuid().ToString("N"));
            }
            var store=new Store(pc);
            if(fixture){
                Directory.CreateDirectory(store.Saves);
                store.Mutate(p=>{p.Sound=false;p.ShowPopups=false;});
            }
            if(background&&!fixture){
                if(args.Length!=2||!int.TryParse(args[1],out var pid))return 2;
                game=Process.GetProcessById(pid);
                if(!game.ProcessName.Equals("vodka",StringComparison.OrdinalIgnoreCase))return 3;
                game.EnableRaisingEvents=true;
                game.Exited+=(_,_)=>app.Dispatcher.BeginInvoke(new Action(()=>app.Shutdown()));
                if(game.HasExited)return 0;
            }
            store.Sync();
            if(args.Contains("--sync"))return 0;
            Desk? desk=null;
            if(!background){
                desk=new Desk(store);
                desk.Closed+=(_,_)=>app.Shutdown();
                desk.Show();
            }
            var debounce=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(950)};
            int retry=0;
            debounce.Tick+=(_,_)=>{
                debounce.Stop();
                try{
                    var updates=store.Sync();
                    desk?.RefreshView();
                    AlertsCenter.Add(updates,store.Current);
                    if(retry++<1)debounce.Start();
                }catch(IOException){if(retry++<3)debounce.Start();}
                catch(UnauthorizedAccessException){debounce.Stop();}
            };
            void Changed(object sender,FileSystemEventArgs e){
                app.Dispatcher.BeginInvoke(new Action(()=>{debounce.Stop();retry=0;debounce.Start();}));
            }
            // Watch the whole profile directory so version-folder renames are
            // also detected. No polling, game process reads or network calls.
            if(Directory.Exists(store.Saves)){
                watch=new FileSystemWatcher(store.Saves){IncludeSubdirectories=true,NotifyFilter=NotifyFilters.LastWrite|NotifyFilters.FileName|NotifyFilters.DirectoryName};
                watch.Changed+=Changed;watch.Created+=Changed;watch.Renamed+=Changed;watch.EnableRaisingEvents=true;
            }
            if(fixture){
                var dir=Path.Combine(store.Saves,"1","2","SARC0015~fixture","v1");
                var tick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(160)};
                int count=0;
                tick.Tick+=(_,_)=>{
                    if(++count==1){
                        Directory.CreateDirectory(dir);
                        File.WriteAllBytes(Path.Combine(dir,"0"),"ASAV0123456789ABCDEF"u8.ToArray());
                        File.WriteAllText(Path.Combine(dir,"manifest"),"Save Game Data and Save Game Header");
                    }
                    if(count==9){
                        var h=new byte[296];h[0]=6;h[4]=20;
                        System.Text.Encoding.Unicode.GetBytes("(Автосохранение) Утренний моцион").CopyTo(h,36);
                        File.WriteAllBytes(Path.Combine(dir,"1"),h);
                    }
                    if(count>=28){
                        tick.Stop();
                        var ok=store.Points==35 && store.Current.Done.Count==3 && store.Current.Done.ContainsKey("trust");
                        File.WriteAllText(Path.Combine(args[1],"watch-test.txt"),$"watcher detected {store.Current.Done.Count} goals, {store.Points} G, Trust={store.Current.Done.ContainsKey("trust")}");
                        app.Shutdown(ok?0:9);
                    }
                };
                tick.Start();
            }
            return app.Run();
        }catch(Exception e){
            var file=args.Length==2 && args[0]=="--test"?Path.Combine(args[1],"error.txt"):Path.Combine(pc,"Logs","awards-error.txt");
            try{Directory.CreateDirectory(Path.GetDirectoryName(file)!);File.WriteAllText(file,e.ToString());}catch{}
            if(!background && args.Length==0)MessageBox.Show("Не удалось открыть достижения. Проверь журнал awards-error.txt.","Project IV");
            return 1;
        }finally{watch?.Dispose();game?.Dispose();}
    }
}
