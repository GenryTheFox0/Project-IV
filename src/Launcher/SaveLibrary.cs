using System.IO;
using System.Security.Cryptography;

namespace ProjectVI;
internal static class SaveLibrary
{
    internal static string Find(string folder)
    {
        foreach(var path in new[]{folder, Path.Combine(folder,"saves"), Path.Combine(folder,"7952987A","saves"), Path.Combine(folder,"data","7952987A","saves")})
            if(Path.GetFileName(Path.TrimEndingDirectorySeparator(path)).Equals("saves",StringComparison.OrdinalIgnoreCase) && Directory.Exists(path))
                return Path.GetFullPath(path);
        throw new IOException("Выбери папку saves или data с сохранениями Project IV.");
    }
    static void Check(string path)
    {
        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0) throw new IOException("Переход по ссылке в сохранениях запрещён.");
    }
    internal static int Copy(string source,string target)
    {
        var src=Path.GetFullPath(source).TrimEnd('\\')+"\\";
        var dst=Path.GetFullPath(target).TrimEnd('\\')+"\\";
        if(dst.StartsWith(src,StringComparison.OrdinalIgnoreCase)||src.StartsWith(dst,StringComparison.OrdinalIgnoreCase)||Directory.Exists(dst)) throw new IOException("Нужна новая отдельная папка.");
        long total=0;
        int n=0,manifests=0,blobs=0;
        void Walk(string path,int level)
        {
            if(level>9) throw new IOException("Проверь структуру папки saves.");
            Check(path);
            foreach(var file in Directory.EnumerateFiles(path))
            {
                Check(file);
                var name=Path.GetFileName(file);
                if(++n>3000 || (total+=new FileInfo(file).Length)>1L<<30) throw new IOException("Проверь размер папки saves.");
                if(name=="manifest")manifests++;
                if(name=="0")blobs++;
                if(!int.TryParse(name,out _) && name!="manifest") throw new IOException("Неизвестный формат сейва. Оригинал сохранён.");
                var copy=Path.Combine(dst,Path.GetRelativePath(src,file));
                Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
                File.Copy(file,copy);
                using var a=File.OpenRead(file);
                using var b=File.OpenRead(copy);
                if(!SHA256.HashData(a).SequenceEqual(SHA256.HashData(b))) throw new IOException("Ошибка проверки сейва.");
            }
            foreach(var child in Directory.EnumerateDirectories(path)) Walk(child,level+1);
        }
        Walk(src,0);
        if(manifests==0 || blobs==0) throw new IOException("Нет сохранений в формате Project IV.");
        return n;
    }
    internal static string Import(string folder,string data)
    {
        var src=Find(folder);
        var parent=Path.Combine(data,"7952987A");
        var target=Path.Combine(parent,"saves");
        if(Path.GetFullPath(src).TrimEnd('\\').Equals(Path.GetFullPath(target).TrimEnd('\\'),StringComparison.OrdinalIgnoreCase)) throw new IOException("Эти сейвы уже используются.");
        var stamp=DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        var staging=Path.Combine(parent,"prime-incoming-"+stamp);
        var backup=Path.Combine(parent,"saves-backup-prime-"+stamp);
        Directory.CreateDirectory(parent);
        int n=Copy(src,staging);
        if(RuntimeKit.Busy()) throw new IOException("Закрой игру перед переносом.");
        bool exists=Directory.Exists(target);
        if(exists) {Check(target);Directory.Move(target,backup);}
        try { Directory.Move(staging,target); }
        catch { if(exists) Directory.Move(backup,target); throw; }
        return "Перенесено файлов  ·  "+n+(exists?"  ·  Копия прежнего прогресса  ·  "+backup:"");
    }
}
