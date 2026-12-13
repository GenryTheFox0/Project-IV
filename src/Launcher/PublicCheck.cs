using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace ProjectVI;
internal static class PublicCheck
{
    internal static IEnumerable<RuntimeKit.Package> Required => RuntimeKit.All.Where(p=>p.id is "agility" or "sdl" or "dlss" or "streamline");
    internal static bool Installed => Required.All(p=>{
        var scan=RuntimeKit.Scan(VodkaProfile.Root,p);
        return scan.missing.Length==0 && scan.mismatched.Length==0;
    });
    internal static async Task<int> Run(string[] args,LauncherStore store)
    {
        if(args is ["--install-components"]){
            foreach(var p in Required)
                await RuntimeKit.Restore(VodkaProfile.Root,"",p,null,false,store.Log);
            return Installed?0:1;
        }
        if(args is ["--check",var game,var report]){
            var model=store.Read();
            var runtime=VodkaProfile.Load(model.ActiveProfile);
            if(!runtime.Ready)throw new IOException(runtime.Error);
            if(!string.Equals(Path.GetFullPath(game),Path.GetFullPath(runtime.Game),StringComparison.OrdinalIgnoreCase))throw new IOException("Wrong game path");
            var plan=runtime.Plan(model);
            var e=plan.Environment;
            var alternate=JsonSerializer.Deserialize<LauncherSettings>(JsonSerializer.Serialize(model))!;
            runtime.SetOptions(alternate,JsonSerializer.SerializeToElement(new{resolution="2560x1440",upscaler_mode="quality",frame_generation="2x",rt="off",prime_fov="1.15",game_language="en-US"}));
            var tuned=runtime.Plan(alternate).Environment;
            if(tuned["LARP_RESOLUTION"]!="2560x1440"||tuned["LARP_UPSCALER_SCALE"]!="0.666667"||tuned["LARP_RT"]!="off"||tuned["LARP_FRAME_GENERATION"]!="2x"||tuned["PROJECT_IV_FOV"]!="1.15"||tuned["LARP_GAME_LANGUAGE"]!="en-US")
                throw new IOException("Runtime settings check failed");
            File.WriteAllText(report,JsonSerializer.Serialize(new{
                runtime=plan.FileName,title=plan.ArgumentList[1], version=runtime.Version, ready=Installed,
                fg=e["LARP_FRAME_GENERATION"], resolution=e["LARP_RESOLUTION"],shaderCache=e["LARP_CACHE_DIR"],data=e["LARP_DATA_DIR"],
                keys=runtime.Keys.Count, settings=runtime.Defaults.Count,controls=model.Controls, modsOff=e["LARP_NO_MODS"], testProfile="ok"
            },new JsonSerializerOptions{WriteIndented=true}));
            return 0;
        }
        throw new ArgumentException("Неизвестный параметр.");
    }

    // Only fixed, read-only views. Do not send simulated keystrokes or call play.
    internal static async Task Capture(CoreWebView2 web,string directory)
    {
        try{
            Directory.CreateDirectory(directory);
            async Task Shot(string name){
                using var output=File.Open(Path.Combine(directory,name+".png"),FileMode.CreateNew,FileAccess.Write);
                await web.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, output);
            }
            async Task WaitFor(string condition,int ms){
                var end=Environment.TickCount64+ms;
                while(Environment.TickCount64<end){
                    if(await web.ExecuteScriptAsync("Boolean("+condition+")")=="true")return;
                    await Task.Delay(100);
                }
                throw new IOException("Preview timed out. "+condition+" at "+await web.ExecuteScriptAsync("page"));
            }
            await WaitFor("initialized && state.profiles[state.active]",12000);
            if(await web.ExecuteScriptAsync("state.intro")=="true"){
                await WaitFor("$('introFilm').currentTime>.50",7000);
                await Shot("intro");
                await WaitFor("!introActive && $('intro').hidden",15500);
            }
            await Task.Delay(410);
            await Shot("home");
            await web.ExecuteScriptAsync("showScene('lucia','manual')");
            await WaitFor("scene==='lucia' && frontFigure.src.endsWith('/lucia.png')",5000);
            await Task.Delay(950);
            await Shot("lucia");
            foreach(var page in new[]{"graphics","controls","heroes","media","service","console","builds"}){
                var shown=await web.ExecuteScriptAsync($"(()=>{{try{{navigate('{page}');return page;}}catch(e){{return e.stack;}}}})()"); 
                if(shown!=JsonSerializer.Serialize(page))throw new IOException(shown);
                await Task.Delay(page=="service"?1450:650);
                await WaitFor($"page==='{page}' && !$('{page}').hidden",2400);
                await Shot(page);
            }
            var details=await web.ExecuteScriptAsync("({video:$('introFilm').videoWidth, duration:$('introFilm').duration, scenes:order, cast:castOrder, profiles:Object.keys(state.profiles), bindings:document.querySelectorAll('#keyGuide button').length,options:document.querySelectorAll('#graphicsForm select').length, mods:!!$('modHub').onclick, awards:!!$('achievements').onclick})");
            File.WriteAllText(Path.Combine(directory,"checks.json"),details);
            Application.Current.Shutdown();
        }catch(Exception e){
            File.WriteAllText(Path.Combine(directory,"preview-error.txt"),e.ToString());
            Application.Current.Shutdown(1);
        }
    }
}
