using System.IO;
using System.Text.Json;
namespace ProjectVI;
internal static class Checkpoints
{
    internal record Point(string id,string title,bool chaos,string time);
    internal static string Folder(int id,Choices c)=>Path.Combine(Runner.Root,"Checkpoints",id<9?id.ToString():id+"-"+c.console);
    internal static Point[] List(int id,Choices c)
    {
        var root=Folder(id,c);
        if(!Directory.Exists(root))return [];
        var result=new List<Point>();
        foreach(var path in Directory.EnumerateDirectories(root).OrderDescending())
        {
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)continue;
            var stamp=Path.GetFileName(path);
            if(!stamp.All(char.IsAsciiDigit)||stamp.Length!=17)continue;
            var file=Path.Combine(path,"point.json");
            if(!File.Exists(file))continue;
            try
            {
                var point=JsonSerializer.Deserialize<Point>(File.ReadAllText(file));
                if(point!=null&&point.id==stamp)result.Add(point);
            }catch(JsonException){}
        }
        return result.ToArray();
    }
    static string Data(int id,Choices c,bool chaos)=>chaos?Runner.Saves(id,c):Runner.Plan(id,c).Environment["LARP_DATA_DIR"]!;
    internal static void Create(int id,Choices c,bool chaos,string caption)
    {
        if(RuntimeKit.Busy())throw new IOException("Сначала выйди из игры.");
        if(caption.Length>60 || caption.Any(char.IsControl))throw new IOException("Сократи название до 60 символов.");
        var src=SaveLibrary.Find(Data(id,c,chaos));
        var now=DateTime.Now;
        var point=new Point(now.ToString("yyyyMMddHHmmssfff"),string.IsNullOrWhiteSpace(caption)?"Ручная копия":caption,chaos,now.ToString("dd.MM.yyyy HH:mm"));
        var dst=Path.Combine(Folder(id,c),point.id);
        SaveLibrary.Copy(src,Path.Combine(dst,"saves"));
        File.WriteAllText(Path.Combine(dst,"point.json"),JsonSerializer.Serialize(point));
    }
    internal static string Restore(int id,Choices c,Point p,bool chaos)
    {
        if(RuntimeKit.Busy())throw new IOException("Сначала выйди из игры.");
        if(!List(id,c).Contains(p))throw new IOException("Точка недоступна.");
        var dest=Data(id,c,chaos);
        if(chaos && !Directory.Exists(dest))Runner.Seed(Runner.Plan(id,c),dest);
        if(Directory.Exists(Path.Combine(dest,"7952987A","saves"))) Create(id,c,chaos,"До восстановления");
        return SaveLibrary.Import(Path.Combine(Folder(id,c),p.id),dest);
    }
}
