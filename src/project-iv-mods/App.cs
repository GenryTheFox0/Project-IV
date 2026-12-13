using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
namespace ProjectVI;
internal sealed partial class Studio : Window
{
    readonly WebView2 web=new();
    readonly SessionConsole log=new();
    readonly string file=Path.Combine(Runner.Root,"profiles.json");
    Dictionary<int,Choices> profiles=new();
    int index;
    bool running,busy;
    const string HomeUrl="https://ivmods.local/index.html";
    [STAThread] public static void Main(string[] args)
    {
        using var mutex=new Mutex(true,@"Local\GenryTheFox.IVMods."+Library.Hash(AppContext.BaseDirectory)[..12],out bool first);
        if(!first){ MessageBox.Show("Окно Project IV Mods уже открыто.","Project IV");return; }
        var app=new Application();
        try { app.Run(new Studio(args)); }
        catch(Exception ex){MessageBox.Show(ex.Message,"Project IV Mods");}
    }
    readonly string? preview;
    Studio(string[] args)
    {
        if(args is ["--preview-workshop",var path])preview=Path.GetFullPath(path);
        Directory.CreateDirectory(Runner.Root);
        index=args.Length!=0 && int.TryParse(args[0],out var id) && Runner.Names.ContainsKey(id)?id:Runner.Prime().ActiveProfile;
        if(!Runner.Names.ContainsKey(index))index=VodkaProfile.Current;
        if(File.Exists(file))profiles=JsonSerializer.Deserialize<Dictionary<int,Choices>>(File.ReadAllText(file))??new();
        foreach(var n in Runner.Names.Keys){profiles.TryAdd(n,new());profiles[n].Validate();}
        Title="Project IV Mods  •  NeoTeam";
        Width=Math.Min(1370,SystemParameters.WorkArea.Width);Height=Math.Min(846,SystemParameters.WorkArea.Height);
        MinWidth=940;MinHeight=590;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        if(preview!=null){ShowActivated=false;ShowInTaskbar=false;WindowStartupLocation=WindowStartupLocation.Manual;Left=-24000;Top=10;}
        Background=System.Windows.Media.Brushes.Black;
        web.DefaultBackgroundColor=System.Drawing.Color.FromArgb(255,17,15,23);
        Content=web;
        Loaded+=async (_,_)=>{
            try
            {
                var files=await Task.Run(()=>WebFiles.Install(Runner.Root));
                var args=Runner.Prime().HardwareMenu?"":"--disable-gpu";
                var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Runner.Root,"WebView"),new CoreWebView2EnvironmentOptions(args));
                await web.EnsureCoreWebView2Async(env);
                var view=web.CoreWebView2;
                view.Settings.AreDevToolsEnabled=false;view.Settings.IsStatusBarEnabled=false;
                view.Settings.AreHostObjectsAllowed=false;view.Settings.AreDefaultContextMenusEnabled=false;
                view.SetVirtualHostNameToFolderMapping("ivmods.local",files,CoreWebView2HostResourceAccessKind.DenyCors);
                view.NavigationStarting+=(_,e)=>{if(e.Uri!=HomeUrl)e.Cancel=true;};
                view.NewWindowRequested+=(_,e)=>e.Handled=true;
                view.PermissionRequested+=(_,e)=>e.State=CoreWebView2PermissionState.Deny;
                view.WebMessageReceived+=Message;view.Navigate(HomeUrl);
            } catch(Exception ex){MessageBox.Show(ex.Message,Title);Close();}
        };
        Closing+=(_,e)=>{if(busy || running){e.Cancel=true;WindowState=WindowState.Minimized;}};
        Closed+=(_,_)=>web.Dispose();
    }
    void Send(object payload)
    {
        if(IsLoaded)web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(payload));
    }
    void Note(string message)
    {
        log.Add(message); Send(new{type="note",message});
    }
    void State() => Send(new{type="state",profiles,index,running,busy,names=Runner.Names,work=File.Exists(Path.Combine(Runner.Authoring,"main.luau")),sdk=Directory.Exists(Path.Combine(Runner.Root,"SDK"))});
    void Save()
    {
        File.WriteAllText(file+".tmp",JsonSerializer.Serialize(profiles,new JsonSerializerOptions{WriteIndented=true}));
        File.Move(file+".tmp",file,true);
    }
    static void Open(string path)=>Process.Start(new ProcessStartInfo(path){UseShellExecute=true})?.Dispose();
    async Task Play(int id, Choices c, bool launch)
    {
        if(launch && c.enabled && c.selected.Length>0)
        {
            var extra=c.selected.Contains("coop")?"ViceTwice 0.4.0 · "+c.mode+" · У автора нет опубликованной SHA-256.\n":"";
            if(MessageBox.Show(this,extra+Runner.Names[id]+"\n"+string.Join(" + ",c.selected)+"\n\nСторонние модули получат права текущего пользователя. Игра пойдёт с отдельными сохранениями. Запустить?","Project IV Mods", MessageBoxButton.YesNo, MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        }
        var plan=await Task.Run(()=>Runner.Prepare(id,c,x=>log.Add(x)));
        log.Add("EXE  ·  "+plan.FileName);
        log.Add("Кэш  ·  "+plan.Environment["LARP_CACHE_DIR"]);
        if(!launch){Note("Профиль подготовлен без запуска игры.");return;}
        if(RuntimeKit.Busy())throw new IOException("Игра уже запущена.");
        using var game=new Process{StartInfo=plan};
        game.OutputDataReceived+=(_,e)=>{if(e.Data!=null)log.Add(e.Data);};
        game.ErrorDataReceived+=(_,e)=>{if(e.Data!=null)log.Add(e.Data);};
        if(!game.Start())throw new IOException("Запуск не удался.");
        game.BeginOutputReadLine();game.BeginErrorReadLine();
        running=true;State();
        log.Add("PID  ·  "+game.Id);
        WindowState=WindowState.Minimized;
        try {await game.WaitForExitAsync();Note("Игра завершена  ·  код "+game.ExitCode);}
        finally {running=false;WindowState=WindowState.Normal;}
    }
}
