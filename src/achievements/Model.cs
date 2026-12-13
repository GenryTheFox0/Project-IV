using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PrimeAwards;
record Goal(string Id,int Group,int Score,bool Hidden,string Icon,string Name,string Detail,string Url);
record Credit(string Origin,DateTimeOffset At);
class Profile {
    public Dictionary<string,Credit> Done {get;set;} = new();
    public string Avatar {get;set;}="prime";
    public bool AutoSound {get;set;}=true;
    public HashSet<string> Marks {get;set;}=new();
    public bool Extended {get;set;}=true;
    public bool Sound {get;set;}=true;
    public bool ShowPopups {get;set;}=true;
}
static class Catalog {
    public static string PathTo(string name)=>Path.Combine(AppContext.BaseDirectory,"Assets",name);
    public static readonly string[] Groups={"Легенда Леониды","Сюжет","Активности","Персонажи","События","Мир и имущество","Особые моменты"};
    public static readonly List<Goal> All=File.ReadAllLines(PathTo("catalog.txt")).Select(row=>{
        var a=row.Split('|');
        return new Goal(a[0],int.Parse(a[1]),int.Parse(a[2]),a[3]=="1",a[4],a[5],a[6],a[7]);
    }).ToList();
    public static readonly Dictionary<string,string> Glyph=File.ReadAllLines(PathTo("icons.txt")).Select(l=>l.Split('=')).ToDictionary(s=>s[0],s=>char.ConvertFromUtf32(int.Parse(s[1])));
    public static void Validate(){
        if(All.Count!=55||All.Sum(i=>i.Score)!=1000||All.Count(i=>i.Hidden)!=28||
            All.Select(i=>i.Id).Distinct().Count()!=55||All.Any(i=>!Glyph.ContainsKey(i.Icon)||!i.Url.StartsWith("https://www.exophase.com/achievement/grand-theft-auto-vi-xbox/")))
            throw new InvalidDataException("Проверь каталог достижений.");
    }
}
static class Story {
    // Match completed save titles. Unknown titles do not imply any progress.
    // Later chapters only imply mandatory earlier milestones.
    static readonly Dictionary<string,string[]> Map=new(StringComparer.OrdinalIgnoreCase);
    static Story(){
        void Add(string ids,params string[] titles){foreach(var s in titles) Map[Key(s)] = ids.Split(' ');}
        Add("fishing", "Gone Fishing","С небес на землю","Down to Earth","BuckMe");
        Add("fishing ch1","What's in the Bag?","Что в сумке?","Slam Dunk","Слэм-Данк","Coffee Break","Daily Driver");
        Add("fishing ch1 trust","Breakfast Run","За завтраком","Поездка за завтраком","Утренний забег","Утренний моцион","Завтрак с ограблением","Завтрак в закусочной Хэнка","Завтрак у Хэнка");
        Add("fishing ch1 ch2","Welcome to Vice City","Добро пожаловать в Вайс-Сити");
        Add("fishing ch1 ch2 cartel","The Cartel Heist","Налёт на картель","Ограбление картеля");
        Add("fishing ch1 ch2 ch3","Another Life","Другая жизнь");
        Add("fishing ch1 ch2 ch3 child","Child's Play","Детская игра");
        Add("fishing ch1 ch2 ch3 headliners","Headliners","Звёзды вечера","Хедлайнеры");
        Add("fishing ch1 ch2 ch3 vcia","VCIA Takedown","Налёт на VCIA");
        Add("fishing ch1 ch2 ch3 ch4","Bird in the Hand","Синица в руке","Taking Liberties","Doggie Bag","VC Baby","Honest Abe","Unfinished Business","Protective Custody");
        Add("fishing ch1 ch2 ch3 ch4 storm","Operation Savage Glory","Операция Дикая слава");
        Add("fishing ch1 ch2 ch3 ch4 final","The End of the Road","Конец пути");
        Add("andy","Puff Puff Pass");
        Add("billy","Hometown Heroes");
        Add("tyrone","Shut Down the Labs");
    }
    static string Key(string name){
        var trimmed=Regex.Replace(name.Trim(),@"^\((?:Автосохранение|Autosave|Auto Save)\)\s*","",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        return new string(trimmed.ToLowerInvariant().Replace('ё','е').Where(char.IsLetterOrDigit).ToArray());
    }
    public static bool Supports(string id)=>Map.Values.Any(row=>Array.IndexOf(row,id)>=0);
    public static string[] Match(string title)=>Map.GetValueOrDefault(Key(title))??Array.Empty<string>();
    public static string? ReadSlot(string path){
        if(!File.Exists(Path.Combine(path,"manifest"))||!File.Exists(Path.Combine(path,"0")))return null;
        var meta=File.ReadAllBytes(Path.Combine(path,"manifest"));
        if(meta.Length is <20 or >2048||!Encoding.ASCII.GetString(meta).Contains("Save Game Header"))return null;
        var b=File.ReadAllBytes(Path.Combine(path,"1"));
        if(b.Length!=296||BitConverter.ToUInt32(b)!=6)return null;
        using var s=new FileStream(Path.Combine(path,"0"),FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        Span<byte> data=stackalloc byte[4];
        if(s.Length!=BitConverter.ToUInt32(b,4)||s.Read(data)!=4||!data.SequenceEqual("ASAV"u8))return null;
        return Encoding.Unicode.GetString(b,36,260).Split('\0')[0].Trim();
    }
    public static HashSet<string> Scan(string directory){
        HashSet<string> ids=new();
        if(!Directory.Exists(directory))return ids;
        try{
            var options=new EnumerationOptions{RecurseSubdirectories=true,MaxRecursionDepth=4,AttributesToSkip=FileAttributes.ReparsePoint,IgnoreInaccessible=true};
            foreach(var d in Directory.EnumerateDirectories(directory,"SARC*~*",options)){
                var latest=Directory.EnumerateDirectories(d,"v*",new EnumerationOptions{AttributesToSkip=FileAttributes.ReparsePoint})
                    .Where(p=>int.TryParse(Path.GetFileName(p).AsSpan(1),out _)).MaxBy(p=>int.Parse(Path.GetFileName(p)[1..]));
                if(latest==null)continue;
                try{
                    if(ReadSlot(latest) is string name)ids.UnionWith(Match(name));
                }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
            }
        }catch(Exception e)when(e is IOException or UnauthorizedAccessException){}
        return ids;
    }
}
class Store {
    public readonly string FileName, Saves;
    readonly string mutex;
    public Store(string pc){
        FileName=Path.Combine(pc,"Achievements","profile-2.1.json");
        Saves=Path.Combine(pc,"Play","data","7952987A","saves");
        mutex=@"Local\NeoTeam.PC.Awards."+Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(FileName.ToUpperInvariant())))[..16];
    }
    public Profile Current {get;private set;}=new();
    public int Points=>Catalog.All.Where(x=>Current.Done.ContainsKey(x.Id)).Sum(x=>x.Score);
    public List<Goal> Mutate(Action<Profile> action){
        using var gate=new Mutex(false,mutex);
        try{if(!gate.WaitOne(TimeSpan.FromSeconds(3))) throw new IOException("Профиль занят.");}
        catch(AbandonedMutexException){}
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(FileName)!);
            var prior=File.Exists(FileName)?File.ReadAllText(FileName):null;
            var p=prior==null?new Profile():JsonSerializer.Deserialize<Profile>(prior)??throw new InvalidDataException();
            if(p.Done==null)throw new InvalidDataException();
            if(prior==null){
                var legacy=Path.Combine(Path.GetDirectoryName(FileName)!,"profile.json");
                if(File.Exists(legacy)){
                    p=JsonSerializer.Deserialize<Profile>(File.ReadAllText(legacy))??throw new InvalidDataException();
                    foreach(var (id,c) in p.Done.ToArray()){
                        if(c.Origin=="manual" && id!="legend")p.Marks.Add(id);
                        p.Done.Remove(id);
                    }
                }
            }
            var was=p.Done.Keys.ToHashSet();
            action(p);
            foreach(var (id,credit) in p.Done.ToArray()){
                if(id=="legend" || (credit.Origin=="save" && Catalog.All.Any(g=>g.Id==id)))continue;
                if(credit.Origin=="manual" && Catalog.All.Any(g=>g.Id==id))p.Marks.Add(id);
                p.Done.Remove(id);
            }
            p.Marks.RemoveWhere(id=>id=="legend" || p.Done.ContainsKey(id) || !Catalog.All.Any(g=>g.Id==id));
            if(Catalog.All.All(g=>g.Id=="legend"||p.Done.ContainsKey(g.Id)))p.Done.TryAdd("legend",new("complete",DateTimeOffset.Now));
            else p.Done.Remove("legend");
            string text=JsonSerializer.Serialize(p,new JsonSerializerOptions{WriteIndented=true});
            if(text!=prior){
                var tmp=FileName+"."+Environment.ProcessId+".tmp";
                File.WriteAllText(tmp,text);
                if(prior==null)File.Move(tmp,FileName);else File.Replace(tmp,FileName,FileName+".bak");
            }
            Current=p;
            return Catalog.All.Where(g=>!was.Contains(g.Id)&&p.Done.ContainsKey(g.Id)).OrderBy(x=>x.Id=="legend").ToList();
        }finally{gate.ReleaseMutex();}
    }
    public bool Mark(string id){
        if(!Catalog.All.Any(g=>g.Id==id) || id=="legend")return false;
        Mutate(p=>{if(!p.Done.ContainsKey(id)&&!p.Marks.Add(id))p.Marks.Remove(id);});
        return Current.Marks.Contains(id);
    }
    public List<Goal> Sync(){
        var evidence=Story.Scan(Saves);
        return Mutate(p=>{
            foreach(var id in evidence){
                if(!p.Done.ContainsKey(id))p.Done[id]=new Credit("save",DateTimeOffset.Now);
                else if(p.Done[id].Origin=="manual")p.Done[id]=p.Done[id] with {Origin="save"};
            }
        });
    }
}

