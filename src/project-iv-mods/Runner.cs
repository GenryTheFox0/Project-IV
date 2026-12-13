using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;

namespace ProjectVI;
internal sealed class Choices
{
    public bool enabled { get; set; }
    public string[] selected { get; set; }=[];
    public string console {get;set;}="series-x";
    public string mode {get;set;}="echo";
    public string address {get;set;}="";
    public string menu {get;set;}="N";
    public string quick {get;set;}="U";
    public string swap {get;set;}="P";
    public string[] animations {get;set;}=[];
    internal void Validate()
    {
        if(console is not ("series-x" or "series-s") || selected==null || selected.Length>Library.Valid.Length ||
            selected.Distinct().Count()!=selected.Length || mode is not ("echo" or "host" or "join" or "off"))
            throw new IOException("Некорректный профиль.");
        Library.Family(selected);
        if(animations==null || animations.Length>8 || animations.Any(a=>a==null||a.Length!=10)||animations.Distinct().Count()!=animations.Length)throw new IOException("Проверь подборку анимаций.");
        var keys=new[]{menu,quick,swap};
        if(keys.Distinct().Count()!=3 || keys.Any(k=>k is not ("N" or "U" or "P" or "T" or "O" or "Y")))
            throw new IOException("Выбери три разные клавиши для модов.");
    }
    internal string Network()
    {
        if(mode=="join")
        {
            if(!IPAddress.TryParse(address.Trim(),out var host) || host.AddressFamily!=System.Net.Sockets.AddressFamily.InterNetwork || host.ToString()!=address.Trim())
                throw new IOException("Введи IPv4 ведущего в локальной сети.");
            var b=host.GetAddressBytes();
            if(!(b[0]==10 || b[0]==172 && b[1]>=16 && b[1]<32 || b[0]==192 && b[1]==168 || b[0]==100 && b[1] is >=64 and <=127 || b[0]==127))
                throw new IOException("Выбери адрес частной сети или Tailscale.");
            return "mode = join\naddress = "+host+":7777\n";
        }
        return mode switch { "host"=>"mode = host\nport = 7777\n", "echo"=>"mode = echo\n", _=>"mode = off\n"};
    }
}
internal static class Runner
{
    internal static readonly Dictionary<int,string> Names=new() { [VodkaProfile.Current]="Project IV · "+VodkaProfile.Release };
    public static string Home=AppContext.BaseDirectory;
    public static string Root => Path.Combine(Home,"State","Mods");
    public static string Authoring => Path.Combine(Root,"Workshop");
    public static string Saves(int id,Choices c)=>Path.Combine(Root,"Play",id<9?id.ToString():id+"-"+c.console,"data");
    internal static LauncherSettings Prime()=>new LauncherStore(Path.Combine(Home,"State","launcher.json")).Read();
    internal static ProcessStartInfo Plan(int id,Choices c)
    {
        c.Validate();
        if(!Names.ContainsKey(id))throw new IOException("Выбери сборку.");
        return VodkaProfile.Load(id).Plan(Prime());
    }
    internal static string Seed(ProcessStartInfo plan,string path)
    {
        if(Directory.Exists(path))return path;
        var source=Path.Combine(plan.Environment["LARP_DATA_DIR"]!,"7952987A");
        var temp=path+"-"+Guid.NewGuid().ToString("N");
        var target=Path.Combine(temp,"7952987A");
        Directory.CreateDirectory(target);
        var save=Path.Combine(source,"saves");
        if(Directory.Exists(save)&&Directory.EnumerateFileSystemEntries(save).Any()) SaveLibrary.Copy(save,Path.Combine(target,"saves"));
        if(File.Exists(Path.Combine(source,"settings.ini")))File.Copy(Path.Combine(source,"settings.ini"),Path.Combine(target,"settings.ini"));
        Directory.Move(temp,path);
        return path;
    }
    internal static ProcessStartInfo Prepare(int id,Choices c,Action<string> log)
    {
        if(RuntimeKit.Busy())throw new IOException("Сначала выйди из игры.");
        var plan=Plan(id,c);
        var env=plan.Environment;
        var family=Library.Family(c.selected);
        if(!c.enabled||family=="clean")
        {
            env["LARP_NO_MODS"]="1";
            log("Обычный профиль  ·  моды выключены");
            return plan;
        }
        env.Remove("LARP_NO_MODS");
        var config=family=="coop"?c.Network():"";
        var user=c.selected.Contains("custom")?Library.Check(Authoring):null;
        if(user!=null && c.selected.Contains("ivline"))throw new IOException("Отключи IV Line перед запуском собственного скрипта.");
        var larp=id>=9;
        if(c.selected.Contains("stance") && larp)
            throw new IOException("Для позы лёжа выбери VODKA и включи Project IV Runtime в разделе «Управление» Prime.");
        var exe=plan.FileName;
        var deps=Path.GetDirectoryName(exe)!;
        var runner=Path.GetFileName(exe);
        var source=id<9?VodkaProfile.Load(id).DirectoryPath:deps;
        var packageId=family=="line2"?Library.Hashes["NeoTeam-IVLine2.zip"]:typeof(Runner).Assembly.ManifestModule.ModuleVersionId.ToString();
        var code=Library.Hash(string.Join(",",c.selected.Order())+"|"+c.menu+c.quick+c.swap+"|"+user+"|"+packageId+"|"+new FileInfo(exe).LastWriteTimeUtc.Ticks);
        var root=Path.Combine(Root,"Instances",id+"-"+family+"-"+code[..10]);
        var rel=larp&&family!="vise"?"bin":"";
        var bin=Path.Combine(root,rel);
        if(!File.Exists(Path.Combine(root,"ready.txt")))
        {
            var staging=root+"-"+Guid.NewGuid().ToString("N");
            var work=Path.Combine(staging,rel);
            Directory.CreateDirectory(work);
            File.Copy(exe,Path.Combine(work,runner));
            foreach(var file in new[]{"msvcp140.dll","vcruntime140.dll","vcruntime140_1.dll","SDL3.dll"})
                if(File.Exists(Path.Combine(source,file)))File.Copy(Path.Combine(source,file),Path.Combine(work,file));
            Directory.CreateDirectory(Path.Combine(work,"D3D12"));
            foreach(var file in Directory.GetFiles(Path.Combine(source,"D3D12")))
                File.Copy(file,Path.Combine(work,"D3D12",Path.GetFileName(file)));
            Library.Stage(staging,family,c.selected,user,larp,c);
            File.WriteAllText(Path.Combine(staging,"ready.txt"),code);
            Directory.Move(staging,root);
        }
        if(!File.Exists(Path.Combine(bin,runner)))throw new IOException("Сборка модов повреждена.");
        if(c.selected.Contains("ivline"))
        {
            var path=Path.Combine(root,"scripts","IVLine.luau");
            var text=Library.TrainerWith(c);
            if(!File.Exists(path) || File.ReadAllText(path)!=text)
            {
                File.WriteAllText(path+".new",text);
                File.Move(path+".new",path,true);
            }
        }
        if(family=="coop")
        {
            File.WriteAllText(Path.Combine(root,"mods","vicetwice.ini"),config);
            env["LARP_FRAME_GENERATION"]="off";env.Remove("LARP_XESS_FG");env.Remove("LARP_MFG_UNLOCKER");
            log("ViceTwice  ·  "+c.mode+"  ·  генерация кадров выключена");
        }
        if(family=="line2")
        {
            var dir=Path.Combine(Root,"IVLine",id.ToString());
            Directory.CreateDirectory(dir);
            env["PROJECT_IV_LINE_HOME"]=dir;
            log("IV Line 2.0  ·  "+c.menu+" / "+c.quick+"  ·  "+dir);
            if(!RuntimeKit.Matches(Path.Combine(root,"mods","IVLine.asi"),"AD2118E3BE58289B8831B15E8B9A6064FBA509A8AA10DBCCB94959F57A1B9AE7"))
                throw new IOException("Контрольная сумма IV Line не совпадает.");
        }
        if(larp && family is "kerosene" or "coop" or "vice" or "line2")env["LARP_NO_MODS"]="1";
        if(!larp && env.ContainsKey("LARP_WEATHER_FIX") && c.selected.Any(n=>n is "storm_director" or "dynamic_weather_cycle" or "photo_mode_director" or "ivline"))
        {
            env["PROJECT_IV_WEATHER_DIRECTOR"]="1";
            log("Ручная погода  ·  защита заданных сцен от автоматического сброса. Для естественной смены отключи режиссёрские моды.");
        }
        env["LARP_DATA_DIR"]=Seed(plan,Saves(id,c));
        log("Копия сохранений  ·  "+env["LARP_DATA_DIR"]);
        plan.FileName=Path.Combine(bin,runner);plan.WorkingDirectory=bin;
        return plan;
    }
}
