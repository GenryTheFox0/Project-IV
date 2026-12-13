using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ProjectVI;

/// Each release supplies its own executable, cache and launch defaults.
/// Prime saves only explicit overrides, so an untouched profile reuses the warmed launch environment.
internal sealed class VodkaProfile
{
    internal const int Classic = 7;
    internal const int Current = 8;
    internal static string Root => Path.Combine(AppContext.BaseDirectory, "Runtime");
    internal static string State => Path.Combine(AppContext.BaseDirectory, "State");
    internal static string Pc => Path.Combine(State,"PC");
    internal static string Config => Path.Combine(State, "launcher.json");
    internal static string Kit => Path.Combine(AppContext.BaseDirectory,"Achievements 2.1","Project IV Achievements.exe");
    internal const string Release = "0.6.3.12";
    internal static bool HasGame(string path) => Directory.Exists(path) &&
        File.Exists(Path.Combine(path,"game_scarlett_master.exe")) && File.Exists(Path.Combine(path,"appdata0.rpf"));

    public static void Achievements(int? pid=null)
    {
        if(!File.Exists(Kit))throw new FileNotFoundException("Не найден Project IV Achievements.exe");
        var info=new ProcessStartInfo(Kit){WorkingDirectory=Path.GetDirectoryName(Kit)!,UseShellExecute=false};
        if(pid.HasValue){info.ArgumentList.Add("--watch");info.ArgumentList.Add(pid.Value.ToString());}
        Process.Start(info)?.Dispose();
    }

    private static readonly Dictionary<string, string[]> Choices = new()
    {
        ["console"] = ["series-x", "series-s"],
        ["resolution"] = ["1280x720","1280x800","1664x936","1680x1050","1920x1080","1920x1200","2560x1440","2560x1600","3840x2160","3840x2400"],
        ["display_mode"] = ["borderless", "windowed"],
        ["frame_rate"] = ["20", "30", "40", "60"],
        ["upscaler"] = ["dlss", "fsr", "xess", "off"],
        ["upscaler_mode"] = ["native", "ultra quality", "quality", "balanced", "performance", "ultra performance"],
        ["frame_generator"] = ["dlss", "xess", "fsr"],
        ["frame_generation"] = ["off", "2x", "3x", "4x"],
        ["reflex"] = ["off", "on", "boost"],
        ["texture_detail"] = ["full", "1 level down", "2 levels down"],
        ["perfOverlay"] = ["on", "off"],
        ["skipIntro"] = ["on", "off"],
        ["prime_view"] = ["follow","interior","exterior"],
        ["prime_fov"] = ["0.9","1","1.05","1.1","1.15","1.2","1.25","1.3"],
        ["hdr"] = ["on","off"], ["ray_reconstruction"] = ["on","off"],
        ["upscaler_sharpener"] = ["rcas","cas"],
        ["upscaler_sharpening"] = ["off","0.1","0.2","0.3","0.4","0.5","0.6","0.7","0.8","0.9","1"],
        ["depth_of_field"] = ["on","off"], ["first_person"] = ["on","off"], ["vignette"] = ["on","off"],
        ["aim_vignette"] = ["on","off"], ["dark_edges"] = ["on","off"], ["heat_haze"] = ["on","off"],
        ["draw_scale"] = ["20%","30%","40%","50%","60%","70%","80%","90%","100%","125%","150%"],
        ["crowd_density"] = ["0%","10%","25%","40%","50%","65%","75%","85%","100%","125%","150%"],
        ["traffic_density"] = ["0%","10%","25%","40%","50%","65%","75%","85%","100%","125%","150%"],
        ["subrender_workers"] = ["5","6","7","8"], ["rt"] = ["hardware","off"],
        ["lazy_pipelines"] = ["on","off"], ["hide_pipeline_banner"] = ["on","off"],
        ["vsync"] = ["on","off"], ["async_compute"] = ["on","off"], ["ultrawide"] = ["on","off"],
        ["weather_fix"] = ["prime","on","off"], ["no_tearing"] = ["on","off"],
        ["ds_triggers"] = ["on","off"], ["ds_haptics"] = ["on","off"],
        ["ds_trigger_strength"] = ["strong","medium","weak","off"],
        ["ds_lightbar"] = ["dynamic","off","blue","red","amber","magenta","white"],
        ["dlss_preset"] = ["M","L","K","J","E","D","C","B","A"],
        ["game_language"] = ["auto","en-US","fr-FR","de-DE","it-IT","es-ES","es-MX","pt-BR","pt-PT","ru-RU","pl-PL","ko-KR","zh-CN","zh-TW"],
        ["mip_bias"] = ["-1","-0.5","0","0.5","1"],
        ["kept_mips_mb"] = ["256","512","1024","2048"],
        ["dstorage_cache_gb"] = ["1","2","4","8","16","32"],
        ["cardBudget"] = ["4096","5120","6144","6656","7168","8192","10240","12288"],
        ["streamBudget"] = ["1024","1536","2048","3072","4096","5120","6144"]
    };

    internal int Index { get; }
    internal string Version => Release;
    internal string Name => $"Project IV · {Version}";
    internal string Exe { get; private set; } = "";
    internal string DirectoryPath => Path.GetDirectoryName(Exe) ?? "";
    internal string Launcher => Path.Combine(DirectoryPath, "vodka-launcher.exe");
    internal string Game { get; private set; } = "";
    internal string Data { get; private set; } = "";
    internal string Cache { get; private set; } = "";
    internal string Bindings { get; private set; } = "";
    internal string Shaders { get; private set; } = "";
    internal string Error { get; private set; } = "";
    internal bool Ready => Error.Length == 0;
    internal string CameraExe => Exe;
    internal bool HasCamera => File.Exists(Exe);
    internal Dictionary<string, string> Defaults { get; } = new();
    internal Dictionary<string, string> Keys { get; private set; } = new();
    private JsonObject launch = new();
    private string overlay = "ember";

    private VodkaProfile(int index) => Index = index;

    private static Dictionary<string, string> ReadIni(string path)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(path)) return values;
        foreach (var line in File.ReadLines(path))
        {
            var entry = line.Trim();
            if (entry.Length == 0 || entry[0] is '#' or ';' or '[') continue;
            var separator = entry.IndexOf('=');
            if (separator > 0) values[entry[..separator].Trim()] = entry[(separator + 1)..].Trim();
        }
        return values;
    }

    private string Option(string name, string fallback = "") => launch[name]?.ToString() ?? fallback;
    private bool Flag(string name, bool fallback = false) => launch[name]?.GetValue<bool>() ?? fallback;
    private static string AsSwitch(bool enabled) => enabled ? "1" : "0";

    internal static VodkaProfile Load(int index)
    {
        if(index!=Current)throw new ArgumentOutOfRangeException(nameof(index));
        var profile=new VodkaProfile(Current);
        try
        {
            var model=new LauncherStore(Config).Read();
            var play=Path.Combine(Pc,"Play");
            var data=Path.Combine(play,"data");
            var cache=Path.Combine(Pc,"cache");
            var title=Path.Combine(data,"7952987A");
            Directory.CreateDirectory(Path.Combine(title,"saves"));
            Directory.CreateDirectory(cache);
            var keys=Path.Combine(play,"bindings.ini");
            var defaults=Path.Combine(Root,"bindings.ini");
            if(!File.Exists(keys)&&File.Exists(defaults))
            {
                try{File.Copy(defaults,keys,false);}catch(IOException)when(File.Exists(keys)){}
            }
            var ini=Path.Combine(title,"settings.ini");
            if(!File.Exists(ini)){
                try{
                    using var file=new StreamWriter(new FileStream(ini,FileMode.CreateNew,FileAccess.Write));
                    file.Write("[picture]\nupscaler = dlss\nframe_rate = 60\nupscaler_mode = native\nframe_generator = dlss\nframe_generation = off\nreflex = on\ntexture_detail = full\n\n[untested]\ntexture_streaming_quality = high\n");
                }catch(IOException)when(File.Exists(ini)){}
            }
            profile.Read(new JsonObject {
                ["paths"]=new JsonObject{["larpExe"]=Path.Combine(Root,"vodka.exe"), ["gameDir"]=model.GameDirectory,
                    ["dataDir"]=data,["cacheDir"]=cache,["bindings"]=keys,["shaderReplace"]=Path.Combine(Root,"shader-replace")},
                ["launch"]=new JsonObject{["console"]="series-x",["resolution"]="1920x1080",["subrenderWorkers"]="5",
                    ["dstorageCacheGb"]="2",["skipIntro"]=true,["perfOverlay"]=true}
            });
        }
        catch(Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or ArgumentException)
        { profile.Error = ex.Message; }
        return profile;
    }

    private void Read(JsonObject config)
    {
        var paths = config["paths"]?.AsObject() ?? throw new JsonException();
        launch = config["launch"]?.AsObject() ?? throw new JsonException();
        Exe = paths["larpExe"]?.GetValue<string>() ?? "";
        Game = paths["gameDir"]?.GetValue<string>() ?? "";
        Data = paths["dataDir"]?.GetValue<string>() ?? "";
        Cache = paths["cacheDir"]?.GetValue<string>() ?? "";
        Bindings = paths["bindings"]?.GetValue<string>() ?? "";
        Shaders = paths["shaderReplace"]?.GetValue<string>() ?? "";
        if (Shaders.Length == 0) Shaders = Path.Combine(DirectoryPath, "shader-replace");
        if (Bindings.Length == 0) Bindings = Path.Combine(DirectoryPath, "bindings.ini");
        overlay = config["theme"]?["preset"]?.GetValue<string>() ?? "ember";
        if (config["theme"]?["colors"] is JsonObject colors)
            foreach (var pair in colors.OrderBy(p => p.Key, StringComparer.Ordinal))
                overlay += $";{pair.Key}={pair.Value}";
        if (!File.Exists(Exe) || !Path.GetFileName(Exe).Equals("vodka.exe", StringComparison.OrdinalIgnoreCase))
            Error = "Не найден vodka.exe";
        else if (!File.Exists(Path.Combine(Game, "game_scarlett_master.exe")) || !File.Exists(Path.Combine(Game, "appdata0.rpf")))
            Error = "Проверь папку игры";
        else if (!Directory.Exists(Data) || !Directory.Exists(Cache))
            Error = "Проверь папки данных и кэша";
        else if (!Directory.Exists(Shaders))
            Error = "Не найдены шейдеры сборки";
        else if (!File.Exists(Bindings))
            Error = "Не найден файл управления";

        Keys = ReadIni(Bindings);
        var ini = ReadIni(Path.Combine(Data, "7952987A", "settings.ini"));
        Defaults["console"] = Option("console", "series-x");
        Defaults["resolution"] = Option("resolution", "default");
        Defaults["perfOverlay"] = Flag("perfOverlay") ? "on" : "off";
        Defaults["skipIntro"] = Flag("skipIntro") ? "on" : "off";
        Defaults["prime_view"]="follow";
        Defaults["prime_fov"]="1";
        Defaults["rt"] = Index==Current ? "hardware" : Option("rt","hardware");
        Defaults["subrender_workers"]=Option("subrenderWorkers","8");
        Defaults["dlss_preset"]=Option("dlssPreset","default");
        Defaults["ds_trigger_strength"]=Option("dsTriggerStrength","strong");
        Defaults["ds_lightbar"]=Option("dsLightbar","dynamic");
        Defaults["game_language"]=Option("gameLanguage","auto");
        Defaults["mip_bias"]=Option("mipBias","default");
        Defaults["kept_mips_mb"]=Option("keptMipsMb","default");
        Defaults["dstorage_cache_gb"]=Option("dstorageCacheGb","default");
        Defaults["cardBudget"]=Option("cardBudget","default");
        Defaults["streamBudget"]=Option("streamBudget","default");
        Defaults["no_tearing"]=Flag("allowTearing",true)?"off":"on";
        foreach (var (key,json,fallback) in new[] {
            ("lazy_pipelines","lazyPipelines",false),("hide_pipeline_banner","hidePipelineBanner",false),
            ("vsync","vsync",false),("async_compute","asyncCompute",true),("ultrawide","ultrawide",false),
            ("ds_triggers","dsTriggers",true),("ds_haptics","dsHaptics",true)})
            Defaults[key]=Flag(json,fallback)?"on":"off";
        Defaults["weather_fix"]=launch["weatherFix"]==null?"prime":Flag("weatherFix")?"on":"off";
        foreach (var key in Choices.Keys)
            Defaults.TryAdd(key, ini.GetValueOrDefault(key, "default").ToLowerInvariant());
    }

    internal Dictionary<string, string> Effective(LauncherSettings settings)
    {
        var options = new Dictionary<string, string>(Defaults);
        if (settings.Graphics.TryGetValue(Index, out var saved) && saved != null)
            foreach (var pair in saved)
                if (Choices.TryGetValue(pair.Key, out var choices) && choices.Contains(pair.Value))
                    options[pair.Key] = pair.Value;
        return options;
    }

    internal void SetOptions(LauncherSettings settings, JsonElement changes)
    {
        if (!Ready) throw new InvalidOperationException(Error);
        var saved = new Dictionary<string, string>();
        foreach (var item in changes.EnumerateObject())
        {
            var value = item.Value.GetString() ?? "";
            if (Defaults.GetValueOrDefault(item.Name) == value || value == "default") continue;
            if (!Choices.TryGetValue(item.Name, out var allowed) || !allowed.Contains(value))
                throw new InvalidOperationException("Проверь параметры графики.");
            saved[item.Name] = value;
        }
        settings.Graphics[Index] = saved;
    }

    internal ProcessStartInfo Plan(LauncherSettings settings, bool original=false)
    {
        if (!Ready) throw new InvalidOperationException(Error);
        var options = Effective(settings);
        var binary=Exe;
        var start = new ProcessStartInfo(binary)
        {
            WorkingDirectory = Path.GetDirectoryName(binary)!, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        var env = start.Environment;
        foreach(var key in env.Keys.Where(k=>k.StartsWith("PROJECT_IV_",StringComparison.OrdinalIgnoreCase)).ToArray())env.Remove(key);
        if(settings.CameraKeys && binary==CameraExe)
        {
            if(options["prime_view"]!="follow")env["PROJECT_IV_VEHICLE_VIEW"]=options["prime_view"];
            if(options["prime_fov"]!="1")env["PROJECT_IV_FOV"]=options["prime_fov"];
        }
        foreach (var key in env.Keys.Where(k => k.StartsWith("LARP_", StringComparison.OrdinalIgnoreCase)).ToArray())
            env.Remove(key);
        env["LARP_GAME_DIR"] = Game;
        env["LARP_DATA_DIR"] = Data;
        env["LARP_CACHE_DIR"] = Cache;
        env["LARP_SHADER_REPLACE"] = Shaders;
        env["LARP_MNK_BINDINGS"] = Bindings;
        env["LARP_LOG"] = "info";
        env["NO_COLOR"] = "1";
        env["LARP_DLSS_PATH"] = Path.Combine(DirectoryPath, "dlss");
        env["LARP_FSR_PATH"] = Path.Combine(DirectoryPath, "fsr");
        env["LARP_XESS_PATH"] = Path.Combine(DirectoryPath, "xess");
        env["LARP_STREAMLINE_DIR"] = Path.Combine(DirectoryPath, "streamline");
        env["LARP_OVERLAY_THEME"] = overlay;
        env["LARP_RT"] = Index == Current ? "hardware" : Option("rt", "hardware");
        env["LARP_SUBRENDER_WORKERS"] = Option("subrenderWorkers", "8");
        env["LARP_LAZY_PIPELINES"] = AsSwitch(Flag("lazyPipelines"));
        env["LARP_PERF_OVERLAY"] = AsSwitch(options["perfOverlay"] == "on");
        env["LARP_ULTRAWIDE"] = AsSwitch(Flag("ultrawide"));
        if (!Flag("allowTearing", true)) env["LARP_NO_TEARING"] = "1";
        if (!Flag("dsTriggers", true)) env["LARP_DS_TRIGGERS"] = "0";
        if (!Flag("dsHaptics", true)) env["LARP_DS_HAPTICS"] = "0";
        if (Index == Current || launch["dsTriggerStrength"] != null)
            env["LARP_DS_TRIGGER_STRENGTH"] = Option("dsTriggerStrength", "strong");
        if (Option("dsLightbar", "dynamic") != "dynamic") env["LARP_DS_LIGHTBAR"] = Option("dsLightbar");
        if (Option("dlssPreset", "default") != "default") env["LARP_DLSS_PRESET"] = Option("dlssPreset");
        if (Option("dlssInt8", "off") != "off")
        {
            env["LARP_DLSS_INT8"] = Option("dlssInt8");
            env["LARP_DLSS_INT8_DIR"] = Path.Combine(DirectoryPath, "dlss-int8");
        }
        if (Flag("hidePipelineBanner")) env["LARP_HIDE_PIPELINE_BANNER"] = "1";
        if (Flag("vsync")) env["LARP_VSYNC"] = "1";
        if (!Flag("asyncCompute", true)) env["LARP_ASYNC_COMPUTE"] = "0";
        if ((binary==CameraExe || Index==Current) &&
            (options["weather_fix"]=="on" || (options["weather_fix"]=="prime" && binary==CameraExe)))
            env["LARP_WEATHER_FIX"]="1";
        if (Option("gameLanguage") is not ("" or "auto")) env["LARP_GAME_LANGUAGE"] = Option("gameLanguage");
        if (launch["mipBias"] != null) env["LARP_MIP_BIAS"] = Option("mipBias");
        if (launch["keptMipsMb"] != null) env["LARP_KEPT_MIPS_MB"] = Option("keptMipsMb");
        if (launch["dstorageCacheGb"] != null) env["LARP_DSTORAGE_CACHE_GB"] = Option("dstorageCacheGb");

        if (options["resolution"] != "default") env["LARP_RESOLUTION"] = options["resolution"];
        if (options["frame_generator"] == "xess" && options["frame_generation"] is "2x" or "3x" or "4x")
            env["LARP_XESS_FG"] = options["frame_generation"][..1];
        else if (Flag("useMfgUnlocker"))
        {
            var mfg = Option("mfgUnlocker");
            if (mfg.Length == 0) mfg = Path.Combine(DirectoryPath, "mfg", "MFGUnlocker.dll");
            if (File.Exists(mfg)) env["LARP_MFG_UNLOCKER"] = mfg;
        }
        if (settings.Controls == "keyboard") env["LARP_PROMPTS"] = "keys";
        if (settings.Controls == "gamepad")
        {
            env["LARP_MNK"] = "0";
            env["LARP_PROMPTS"] = "xbox";
        }

        foreach (var (key, value) in options)
        {
            if (key is "resolution" or "console" or "skipIntro" or "perfOverlay" || Defaults.GetValueOrDefault(key) == value) continue;
            if(key is "streamBudget" or "cardBudget" or "prime_fov" or "prime_view" or "weather_fix") continue;
            if(key=="upscaler_sharpener") env["LARP_SHARPENER"]=value;
            else if(key=="upscaler_sharpening") env["LARP_SHARPENING"]=value=="off"?"0":value;
            else if(key=="ray_reconstruction") env["LARP_RR"]=AsSwitch(value=="on");
            else if(key is "ds_triggers" or "ds_haptics" or "ds_lightbar" or "game_language")
            {
                var name="LARP_"+key.ToUpperInvariant();
                if(value is "on" or "dynamic" or "auto") env.Remove(name);
                else env[name]=value=="off" && key!="ds_lightbar" ? "0" : value;
            }
            else if(key=="upscaler_mode")
                env["LARP_UPSCALER_SCALE"] = value switch
                {
                    "native" => "1", "ultra quality" => "0.77", "quality" => "0.666667",
                    "balanced" => "0.58", "performance" => "0.5", "ultra performance" => "0.333333",
                    _ => throw new InvalidOperationException("Проверь масштаб рендера.")
                };
            else if(key is "lazy_pipelines" or "hide_pipeline_banner" or "vsync" or "async_compute" or "ultrawide" or "weather_fix" or "no_tearing" or "hdr" or "heat_haze" or "depth_of_field" or "first_person" or "vignette" or "aim_vignette" or "dark_edges")
                env["LARP_"+key.ToUpperInvariant()]=AsSwitch(value=="on");
            else env["LARP_" + key.ToUpperInvariant()] = value;
        }
        env["LARP_NO_MODS"]="1";
        env["LARP_ASYNC_COMPUTE"]=AsSwitch(options["async_compute"]=="on");
        env["LARP_DEFER_LISTS"]="1";
        env["PROJECT_IV_COMPACT_GEOMETRY"]="1";
        env["PROJECT_IV_EARLY_PIPELINES"]="1";
        env["PROJECT_IV_COMPARE_WORKERS"]="0";
        env["PROJECT_IV_ADAPT_SUBMIT"]="1";
        env["PROJECT_IV_COPY_RESERVE_MIB"]="384";
        env["LARP_THIN_EARLY_PRIORITY"]="1";
        env["LARP_SEND_AS_PREPARED_MIN_WEIGHT"]="384";
        env["PROJECT_IV_PERF"]="measure";
        var screen=ReadIni(Path.Combine(Data,"7952987A","project-iv-display.ini"));
        if(!settings.Graphics.TryGetValue(Index,out var applied))applied=new();
        if(applied?.ContainsKey("resolution")!=true && screen.TryGetValue("resolution",out var savedResolution) &&
           Choices["resolution"].Contains(savedResolution))env["LARP_RESOLUTION"]=savedResolution;
        if(applied?.ContainsKey("rt")!=true && screen.GetValueOrDefault("rt")=="off")env["LARP_RT"]="off";
        env["PROJECT_IV_BACKGROUND_FPS"]=screen.GetValueOrDefault("background","15") switch{"off"=>"0","20"=>"20","30"=>"30",_=>"15"};
        env["PROJECT_IV_ENTRY"]=screen.GetValueOrDefault("entry")=="off"?"0":"1";
        if(env["PROJECT_IV_ENTRY"]=="1")env["LARP_PRELOAD_NO_DEPTH"]="drawn";
        if(options["upscaler"]=="dlss" && options["upscaler_mode"]=="native"){
            env["PROJECT_IV_QUALITY30"]="1";
            env["LARP_UPSCALER"]="dlss";
            env["LARP_UPSCALER_SCALE"]="1";
            if(options["dlss_preset"]=="default")env["LARP_DLSS_PRESET"]="F";
        }
        if(options["frame_generation"] is "off" or "2x" or "3x" or "4x")env["LARP_FRAME_GENERATION"]=options["frame_generation"];
        if(settings.Controls=="dualsense"){env["LARP_DUALSENSE"]="1";env["LARP_MNK"]="0";env["LARP_PROMPTS"]="playstation";}
        else if(settings.Controls!="gamepad")env["LARP_MNK"]="1";
        env["LARP_HIDE_PAD_CURSOR"]=AsSwitch(settings.MouseCapture);
        var args = start.ArgumentList;
        args.Add("run");
        args.Add(Path.Combine(Game, "game_scarlett_master.exe"));
        args.Add("--execute");
        args.Add("--console");
        args.Add(options["console"]);
        if (options["streamBudget"]!="default") { args.Add("--stream-budget"); args.Add(options["streamBudget"]); }
        if (options["cardBudget"]!="default") { args.Add("--card-budget"); args.Add(options["cardBudget"]); }
        args.Add("--");
        if (options["skipIntro"] == "on") args.Add("-skipToIIS");
        return start;
    }
}
