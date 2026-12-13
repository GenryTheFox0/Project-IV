using System.IO;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
namespace ProjectVI;
internal sealed partial class Studio
{
    async void Message(object? sender,CoreWebView2WebMessageReceivedEventArgs e)
    {
        if(e.Source!=HomeUrl)return;
        bool transaction=false;
        try
        {
            using var doc=JsonDocument.Parse(e.WebMessageAsJson);
            var j=doc.RootElement;
            string Text(string name)=>j.GetProperty(name).GetString()??"";
            string type=Text("type");
            if(type=="lines"){if(log.Since(j.GetProperty("after").GetInt64()) is {} lines)Send(lines);return;}
            if(type=="capture"){
                var folder=Path.Combine(Runner.Root,"Screens");Directory.CreateDirectory(folder);
                await using var target=File.Create(Path.Combine(folder,DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+".png"));
                await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,target);
                Note("Снимок сохранён");return;
            }
            if(type=="ready"){
                log.Add("Project IV Mods 1.2  ·  NeoTeam");State();
                if(preview!=null)await VerifyWorkshop(preview);
                return;
            }
            if(type=="copy"){
                var name=Text("name");if(name.Length is >0 and <512){System.Windows.Clipboard.SetText(name);Note("Скопировано  ·  "+name);}
                return;
            }
            if(type=="preview"){
                var name=Text("name");
                if(name.Length is >0 and <512 && !name.Any(char.IsControl))
                    Open("https://six.mics.dev/animations?"+(j.GetProperty("threeD").GetBoolean()?"play":"q")+"="+Uri.EscapeDataString(name));
                return;
            }
            if(type=="source"){
                var address=Text("id") switch{
                    "sdk"=>"https://github.com/letilav0/VISE/releases/tag/v0.4.0",
                    "coop"=>"https://git.gtahub.st/EmberReD/vicetwice",
                    "stance"=>"https://git.gtahub.st/jack/mod-sdk/releases/tag/v1.6.0-beta.1",
                    "jack"=>"https://git.gtahub.st/jack/trainer/releases/tag/v0.4.0",
                    "kerosene"=>"https://github.com/ACDevkit/Kerosene/releases/tag/v0.11.0-alpha",
                    "vice"=>"https://github.com/0x000NULL/vicehook/releases/tag/v0.3.2",
                    _=>"https://t.me/neoteamgenrythefox"};
                Open(address);return;
            }
            if(busy||running)return;
            if(type=="update"){
                var id=j.GetProperty("index").GetInt32();
                if(!Runner.Names.ContainsKey(id))return;
                var c=j.GetProperty("profile").Deserialize<Choices>()??throw new IOException("Профиль повреждён.");
                c.Validate();profiles[id]=c;index=id;Save();State();return;
            }
            transaction=busy=true;State();
            switch(type)
            {
                case "sdk":
                    var path=Path.Combine(Runner.Root,"SDK");
                    await Task.Run(()=>Library.Sdk(path));
                    Note("SDK доступен в "+path); Open(path);break;
                case "listPoints": ShowPoints();break;
                case "snapshot":
                    if(RuntimeKit.Busy())throw new IOException("Сначала выйди из игры.");
                    var caption=Text("title").Trim();
                    var sandbox=j.GetProperty("chaos").GetBoolean();
                    await Task.Run(()=>Checkpoints.Create(index,profiles[index],sandbox,caption));
                    Note("Точка сохранена. Файлы проверены.");ShowPoints();break;
                case "restore":
                    if(RuntimeKit.Busy())throw new IOException("Сначала выйди из игры.");
                    bool chaos=j.GetProperty("chaos").GetBoolean();
                    var selected=Text("id");
                    var point=Checkpoints.List(index,profiles[index]).Single(x=>x.id==selected);
                    var branch=chaos?"«Хаос»":"«Сюжет»";
                    if(System.Windows.MessageBox.Show(this,"Загрузить «"+point.title+"» в ветку "+branch+"?\nТекущая версия останется в резервной копии. Это заменит сейвы всей ветки.","Восстановление",System.Windows.MessageBoxButton.YesNo,System.Windows.MessageBoxImage.Question,System.Windows.MessageBoxResult.No)==System.Windows.MessageBoxResult.Yes)
                    {
                        var result=await Task.Run(()=>Checkpoints.Restore(index,profiles[index],point,chaos));
                        log.Add(result); Note("Восстановлена ветка "+branch+". Предыдущая копия доступна в списке.");ShowPoints();
                    }
                    break;
                case "open":
                    var folder=Text("id") switch{
                        "exports"=>Path.Combine(Runner.Root,"Exports"),
                        "saves"=>Runner.Saves(index,profiles[index]),
                        "project"=>Runner.Authoring,
                        "instances"=>Path.Combine(Runner.Root,"Instances"),
                        "missions"=>Directory.CreateDirectory(Path.Combine(Runner.Root,"IVLine",index.ToString())).FullName,
                        _=>Runner.Root};
                    if(!Directory.Exists(folder))throw new IOException("Сначала подготовь профиль или проект.");
                    Open(folder);break;
                case "template":
                    bool local=Text("id")=="work";
                    var text=local?File.ReadAllText(Path.Combine(Runner.Authoring,"main.luau")):Library.TrainerWith(profiles[index]);
                    var title=local?JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(Path.Combine(Runner.Authoring,"project.json")))!["name"]:"IV Line Remix";
                    Send(new{type="code",text,title});break;
                case "write":
                    string code=Text("code"),project=Text("title").Trim();
                    await Task.Run(()=>Library.WriteProject(Runner.Authoring,code,project));
                    if(j.GetProperty("pack").GetBoolean()){
                        var result=Library.Pack(Runner.Authoring,Path.Combine(Runner.Root,"Exports"));
                        Note("Готово  ·  "+Path.GetFileName(result));Open(Path.GetDirectoryName(result)!);
                    }else Note("Проект сохранён. Для запуска включи «Мой скрипт».");
                    break;
                case "prepare": case "play": await Play(index,profiles[index],type=="play");break;
            }
        }
        catch(Exception ex){log.Add(ex.ToString(),"error");Note(ex.Message);}
        finally{if(transaction){busy=false;State();}}
    }
    void ShowPoints()=>Send(new{type="points",items=Checkpoints.List(index,profiles[index])});
}
