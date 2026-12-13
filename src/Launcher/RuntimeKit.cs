using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ProjectVI;

// Catalog transcribed from the matching 0.5.1 / 0.5.5 launcher/src-tauri/src/runtimes.rs lists.
internal static class RuntimeKit
{
    internal record Member(string name, string entry, string hash);
    internal record Package(string id, string title, string folder, string url, string baseUrl, string pin, Member[] members);
    internal record Row(string id, string title, string folder, int total, string[] missing, string[] mismatched);
    internal record Check(string name, string detail, string status);
    internal static readonly Package[] All = Read();
    private static Package[] Read()
    {
        using var s = typeof(RuntimeKit).Assembly.GetManifestResourceStream("runtimes.json")!;
        return JsonSerializer.Deserialize<Package[]>(s)!;
    }
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(6), DefaultRequestHeaders = { { "User-Agent", "ProjectIV-Prime/3.1" } } };
    public static bool Matches(string path, string expected)
    {
        if (!File.Exists(path)) return false;
        using var input = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(input)).Equals(expected, StringComparison.OrdinalIgnoreCase);
    }
    internal static Row Scan(string root, Package pkg)
    {
        List<string> absent = [], different = [];
        foreach (var member in pkg.members)
        {
            var file = Path.Combine(root, pkg.folder, member.name);
            if (!File.Exists(file)) absent.Add(member.name);
            else if (!Matches(file, member.hash)) different.Add(member.name);
        }
        return new(pkg.id, pkg.title, pkg.folder, pkg.members.Length, [..absent], [..different]);
    }
    private static async Task Fetch(string url, string file)
    {
        if (!url.StartsWith("https://", StringComparison.Ordinal)) throw new IOException("Ожидается HTTPS.");
        using var cancel = new CancellationTokenSource(TimeSpan.FromMinutes(6));
        using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancel.Token);
        response.EnsureSuccessStatusCode();
        if (response.RequestMessage?.RequestUri?.Scheme != "https") throw new IOException("Небезопасный адрес.");
        await using var target = File.Create(file);
        await using var source = await response.Content.ReadAsStreamAsync(cancel.Token);
        byte[] buffer = new byte[131072];
        int n;
        while ((n = await source.ReadAsync(buffer, cancel.Token)) != 0)
        {
            if (target.Position + n > 512L*1024*1024) throw new IOException("Слишком большой архив.");
            await target.WriteAsync(buffer.AsMemory(0,n), cancel.Token);
        }
    }

    // Only catalog paths may be installed. Verify the entire set before changing any existing file.
    internal static async Task<int> Restore(string root, string donor, Package pkg, string? import, bool missingOnly, Action<string> log)
    {
        var needed = pkg.members.Where(m => {
            var file = Path.Combine(root, pkg.folder, m.name);
            return !File.Exists(file) || (!missingOnly && !Matches(file, m.hash));
        }).ToArray();
        if (needed.Length == 0) return 0;
        var stage = Path.Combine(root, ".prime-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        var staged = new List<(string Source, string Dest, string? Backup)>();
        var replaced = new Stack<(string Dest,string? Backup)>();
        string? archive = null;
        try
        {
            foreach (var m in needed)
            {
                var dst = Path.Combine(root, pkg.folder, m.name);
                var tmp = Path.Combine(stage, staged.Count + ".verified");
                var donorFile = Path.Combine(donor, pkg.folder, m.name);
                if (import != null)
                {
                    var src = new[] {Path.Combine(import,pkg.folder,m.name), Path.Combine(import,m.name),Path.Combine(import,m.entry)}.FirstOrDefault(p=>Matches(p,m.hash));
                    if (src == null) throw new IOException("Не найдена точная версия " + m.name + " в выбранной папке.");
                    File.Copy(src,tmp);
                }
                else if (donor.Length != 0 && Matches(donorFile, m.hash))
                {
                    log("Из соседней сборки  ·  " + m.name);
                    File.Copy(donorFile,tmp);
                }
                else if (pkg.url.Length != 0)
                {
                    if (archive == null)
                    {
                        archive = Path.Combine(stage,"package.zip");
                        log("Загрузка  ·  " + pkg.title + "  ·  " + new Uri(pkg.url).Host);
                        await Fetch(pkg.url, archive);
                        if(pkg.pin.Length != 0 && !Matches(archive,pkg.pin)) throw new IOException("Не совпала сумма архива.");
                    }
                    using var z = ZipFile.OpenRead(archive);
                    var item = z.GetEntry(m.entry) ?? throw new IOException("В архиве отсутствует " + m.entry);
                    if (item.Length > 192L*1024*1024) throw new IOException("Файл слишком большой.");
                    item.ExtractToFile(tmp);
                }
                else
                {
                    log("Загрузка  ·  " + m.name);
                    await Fetch(pkg.baseUrl + "/" + m.name,tmp);
                }
                if (!Matches(tmp,m.hash)) throw new IOException("SHA-256 не совпадает. Установка отменена для " + m.name);
                staged.Add((tmp,dst, File.Exists(dst) ? Path.Combine(root,"Prime-backups",Path.GetFileName(stage),pkg.folder,m.name) : null));
            }
            if (Busy()) throw new IOException("Сначала выйди из игры.");
            foreach(var item in staged)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(item.Dest)!);
                if (item.Backup != null)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(item.Backup)!);
                    File.Replace(item.Source,item.Dest,item.Backup);
                }
                else File.Move(item.Source,item.Dest);
                replaced.Push((item.Dest,item.Backup));
            }
            log(pkg.title+"  ·  SHA-256 подтверждена  ·  "+staged.Count);
            return staged.Count;
        }
        catch
        {
            while(replaced.TryPop(out var entry))
            {
                if(entry.Backup!=null) File.Copy(entry.Backup,entry.Dest,true);
                else File.Delete(entry.Dest);
            }
            throw;
        }
        finally
        {
            foreach(var file in Directory.GetFiles(stage)) File.Delete(file);
            Directory.Delete(stage);
        }
    }
    internal static bool Busy() => new[] {"vodka","larp","victory","darner"}.Any(n=>Process.GetProcessesByName(n).Length>0);
    [StructLayout(LayoutKind.Sequential)]
    private struct Memory { internal uint Length, Load; internal ulong Total, Free, Commit, Headroom, Virtual, AvailableVirtual, Extra; }
    [DllImport("kernel32.dll")] private static extern bool GlobalMemoryStatusEx(ref Memory data);

    internal static Check[] Inspect(VodkaProfile profile)
    {
        List<Check> list = [];
        void Add(string name,string detail,string status="info") => list.Add(new(name,detail,status));
        var mem = new Memory {Length=(uint)Marshal.SizeOf<Memory>()};
        const double gb = 1073741824d;
        if(GlobalMemoryStatusEx(ref mem))
            Add("Оперативная память",$"{mem.Total/gb:0.#} ГиБ, доступно {mem.Free/gb:0.#} ГиБ. Резерв выделения {mem.Headroom/gb:0.#} ГиБ",mem.Headroom<4*gb || mem.Free<2*gb?"warn":"ok");
        var cpu = Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0","ProcessorNameString",null) as string;
        if(cpu!=null) Add("Процессор",cpu.Trim()+"  ·  "+Environment.ProcessorCount+" потоков");
        using var adapters=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
        foreach(var id in adapters?.GetSubKeyNames().Where(n=>int.TryParse(n,out _))??[])
        {
            using var card = adapters!.OpenSubKey(id);
            if(card?.GetValue("DriverDesc") is not string title) continue;
            var size=card.GetValue("HardwareInformation.qwMemorySize") is long b ? $"  ·  {b/gb:0.#} ГиБ" : "";
            Add("Видеокарта", title+size+"  ·  "+card.GetValue("DriverVersion"));
        }
        var paging = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management","PagingFiles",null) as string[];
        Add("Файл подкачки",paging is {Length:>0}?string.Join(" · ",paging.Select(p=>p.Replace(" 0 0","  ·  автоматически")))+"  (МиБ)":"Размер не определён");
        var sched = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\GraphicsDrivers","HwSchMode",null);
        Add("Планирование GPU",sched switch {2=>"Включено в настройках Windows",1=>"Отключено в настройках Windows",_=>"По умолчанию в Windows"},sched is 1?"warn":sched is 2?"ok":"info");
        list.Add(DriverCheck.Read(profile.Exe));
        string[] required = ["game_scarlett_master.exe","appdata0.rpf",@"data\ttdb\graphics\ttdb_graphics.ttpf"];
        var missing = required.Where(n => !File.Exists(Path.Combine(profile.Game,n))).ToList();
        Add("Файлы игры",missing.Count==0?"Все три стартовых файла на месте":string.Join(", ",missing),missing.Count==0?"ok":"warn");
        var remap=new[]{"DS4Windows","DSX","reWASD","InputMapper","JoyToKey","x360ce"}.Where(n=>Process.GetProcessesByName(n).Length>0).ToArray();
        Add("Переназначение кнопок",remap.Length==0?"Известные программы переназначения не запущены":string.Join(", ",remap),remap.Length==0?"ok":"warn");
        Add("Клавиши",profile.Bindings,File.Exists(profile.Bindings)?"ok":"warn");
        if(Directory.Exists(profile.Cache))
        {
            var disk=new DriveInfo(Path.GetPathRoot(profile.Cache)!);
            Add("Диск с кэшем",$"{disk.AvailableFreeSpace/gb:0.#} ГиБ свободно  ·  {profile.Cache}",disk.AvailableFreeSpace<5*gb?"warn":"ok");
        }
        else Add("Диск с кэшем","Путь к кэшу недоступен","warn");
        return list.ToArray();
    }
}
