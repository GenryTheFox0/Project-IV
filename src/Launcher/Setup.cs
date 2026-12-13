using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Win32;

namespace ProjectVI;
public partial class MainWindow
{
    bool _servicing;
    void OpenMods()
    {
        var exe = Path.Combine(AppContext.BaseDirectory, "Project IV Mods.exe");
        if (!File.Exists(exe)) throw new IOException("Рядом с Prime нет Project IV Mods.exe");
        Process.Start(new ProcessStartInfo(exe) { WorkingDirectory=AppContext.BaseDirectory,
            Arguments=Managed ? _settings.ActiveProfile.ToString() : "" })?.Dispose();
    }
    async Task Service(JsonElement message)
    {
        var action=Text(message,"action");
        var id=Text(message,"id");
        var index=message.GetProperty("index").GetInt32();
        if(index!=VodkaProfile.Current || index!=_settings.ActiveProfile || _servicing) return;
        _servicing=true;
        var page=Text(message,"tab")=="pc"?"pc":"kit";
        void Status(string text)
        {
            _console.Add(text);
            Dispatcher.InvokeAsync(()=>Post(new{type="kitStatus",index,text}));
        }
        string? done=null;
        try
        {
            var build=await Task.Run(()=>VodkaProfile.Load(index));
            var root=build.DirectoryPath;
            if(!Directory.Exists(root) || !File.Exists(build.Exe) || !Path.GetFileName(build.Exe).Equals("vodka.exe",StringComparison.OrdinalIgnoreCase))
                throw new IOException("Проверь папку Runtime.");
            var pkg=RuntimeKit.All.FirstOrDefault(x=>x.id==id);
            if(action=="folder")
            {
                var path=Path.Combine(root,pkg?.folder??"");
                OpenExternal(Directory.Exists(path)?path:root);
                return;
            }
            if(action!="scan")
            {
                if(_game!=null || RuntimeKit.Busy()) throw new IOException("Сначала выйди из игры.");
                string? selected=null;
                if(action is "import" or "saves")
                {
                    var dlg=new OpenFolderDialog { Title=action=="saves"?"Выбери папку saves или data":"Выбери папку с распакованным компонентом" };
                    if(dlg.ShowDialog(this)!=true) return;
                    selected=dlg.FolderName;
                }
                if(action=="saves")
                {
                    if(!build.Ready)throw new IOException(build.Error);
                    var path=SaveLibrary.Find(selected!);
                    if(MessageBox.Show(this,"Заменить текущие сейвы копией из\n"+path+"\n\nПрежние останутся в папке saves-backup-prime. Отдельные профили модов сохранятся.","Перенос сохранений",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
                    done=await Task.Run(()=>SaveLibrary.Import(path,build.Data));
                    _console.Add(done);
                }
                else if(action is "repair" or "install" or "import" or "core")
                {
                    var bulk=action is "install" or "core";
                    if(!bulk && pkg==null) throw new IOException("Компонент не найден.");
                    if(!bulk && MessageBox.Show(this,"Проверить и восстановить "+pkg!.title+" в "+build.Name+"?\nДругие версии файлов сохранятся в Prime-backups.","Компоненты",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
                    var count=await Task.Run(async()=>{
                        var donor=string.Empty;
                        int n=0;
                        foreach(var p in action=="core"?PublicCheck.Required:RuntimeKit.All.Where(p=>bulk||p==pkg))
                        {
                            Status("Проверяю  ·  "+p.title);
                            n+=await RuntimeKit.Restore(root,donor,p,selected,action=="install",Status);
                        }
                        return n;
                    });
                    done="Установлено файлов  ·  "+count;
                }
            }
            Status(page=="pc"?"Проверяю конфигурацию ПК":"Сверяю SHA-256  ·  "+build.Name);
            var result=await Task.Run(()=> page=="pc" ? (object)RuntimeKit.Inspect(build) : RuntimeKit.All.Select(p=>RuntimeKit.Scan(root,p)).ToArray());
            if(page=="kit" && result is RuntimeKit.Row[] rows)
                _console.Add($"{build.Name}  ·  SHA-256  ·  {rows.Count(x=>x.missing.Length+x.mismatched.Length==0)} / {rows.Length} пакетов");
            Post(new{type="kitResult",index,page,result,done});
            if(done!=null){Notify(done);SendState(true);}
        }
        catch(Exception ex)
        {
            _console.Add(ex.Message,"error");
            Post(new{type="kitError",index,text=ex.Message});
            Notify(ex.Message);
        }
        finally
        {
            _servicing=false;
            Post(new{type="kitEnd",index});
        }
    }
}
