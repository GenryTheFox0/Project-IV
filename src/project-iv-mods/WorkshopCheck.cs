using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Web.WebView2.Core;
namespace ProjectVI;
internal sealed partial class Studio
{
    // Never launch the game, load a plug-in or modify the user's project.
    async Task VerifyWorkshop(string directory)
    {
        try{
            Directory.CreateDirectory(directory);
            var view=web.CoreWebView2;
            await Task.Delay(750);
            var names=new[]{"library","catalog","line","story","beta","coop","sdk","log"};
            foreach(string name in names){
                await view.ExecuteScriptAsync("page('"+name+"')");
                await Task.Delay(470);
                if(await view.ExecuteScriptAsync("tab")==null||await view.ExecuteScriptAsync("tab")!=JsonSerializer.Serialize(name))
                    throw new IOException("Wrong page "+name);
                using var output=File.Open(Path.Combine(directory,name+".png"),FileMode.CreateNew,FileAccess.Write);
                await view.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, output);
            }
            foreach(var name in Library.Hashes.Keys)using(Library.Resource(name)){}
            var sandbox=Path.Combine(directory,"fixture-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(sandbox);
            Library.Sdk(Path.Combine(sandbox,"SDK"));
            var project=Path.Combine(sandbox,"Workspace");
            Library.WriteProject(project,"return {}","Sample");
            var exported=Library.Pack(project,Path.Combine(sandbox,"exports"));
            if(!File.Exists(exported))throw new IOException("No export");
            File.WriteAllText(Path.Combine(directory,"checks.json"), JsonSerializer.Serialize(new{tabs=names,packages=Library.Hashes.Count, sdk=true, zip=true,choices=Library.Valid}));
            Application.Current.Shutdown();
        }catch(Exception e){
            File.WriteAllText(Path.Combine(directory,"preview-error.txt"),e.ToString());
            Application.Current.Shutdown(1);
        }
    }
}