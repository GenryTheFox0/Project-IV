using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ProjectVI;
internal static class Library
{
    internal static readonly Dictionary<string,string> Hashes=new()
    {
        ["NeoTeam-IVLine2.zip"]="D4683183194CD113B681887D21AC7BF3AAD9FF2419D0397A09AE79D8E9F408DF",
        ["sdk_trainer.dll"]="EED16E530325DD63020EB44A61431AB67AC5308174608D82C29C2725512F3A25",
        ["jack.toml"]="F5A40939C1346B3C7C4BB4AE3FF9B55849756A57DED2626161CC57E3423449F8",
        ["Jack-LICENSE.txt"]="B2BA6B9A8B58B6893BB399B5CFA8B56E53652842404F36734FC02580E855E72F",
        ["modsdk-1.6.0-runtime.zip"]="09083ED5AC00F4313B378C985BD2DA3FD760260C4EA7ED14DA81C75CF6A1C551",
        ["modsdk-1.6.0-sdk.zip"]="092D563F89ACA1D01B6F97CC59331467A46E577962AC125EDB9B5777C2748D4A",
        ["iv_stance.dll"]="E59B09B57886E7454E7219753F60BC5622F4317E1F5A693831A598A78E797332",
        ["Kerosene-0.11.0-alpha-larp.zip"]="62445E2197A55662655D963144290CD380A122E01D7E3689A072107523CEB257",
        ["VISE-Developer-SDK-0.4.0-windows-x64.zip"]="0FA9F5B25F99DDAC9D0CF1F3411D77C92D2D36CE146CB70A66E65A405F5CC001",
        ["VISE-Runner-Bundle-0.4.0-windows-x64.zip"]="63FF34F61F2B126630FC43480197D867B86408A5A78D6C2753C1D1D8A7E20E6E",
        ["ViceHook-0.3.2.zip"]="B8AFC0B6759130C00207A39602C1535B7FF3E21768F4B8AFCAC63AD3743FFAEA",
        // Reference for our local copy, no upstream SHA-256 was published for this release.
        ["vicetwice-0.4.0.asi"]="FD5C650036500957BA6F92E64FB9E995F32C9FC48A9A862535DBD63655F6A14C"
    };
    public static readonly string[] Scripts=["auto_pitstop_hud","photo_mode_director","quick_bookmarks","session_logger_hud","dynamic_weather_cycle","storm_director","protagonist_switcher"];
    public static readonly string[] Valid=["line2","ivline","custom","kerosene","vice","coop","stance","jack",..Scripts];
    private static readonly Lazy<Dictionary<string,string>> AnimationNames=new(()=>
    {
        using var pack=Resource("Kerosene");
        using var zip=new ZipArchive(pack,ZipArchiveMode.Read);
        using var names=new StreamReader(zip.GetEntry("mods/Kerosene/locales/ru-RU.ini")!.Open());
        var result=new Dictionary<string,string>();
        while(names.ReadLine() is {} line)
        {
            if(!line.StartsWith("name.animation.",StringComparison.Ordinal))continue;
            var pair=line[15..].Split('=',2);
            if(pair.Length==2 && pair[0].Length==10 && pair[0].StartsWith("0X",StringComparison.Ordinal)
                && pair[0][2..].All(char.IsAsciiHexDigit))result[pair[0]]=pair[1];
        }
        return result;
    });
    internal static string TrainerWith(Choices keys)
    {
        var rows=new StringBuilder();
        foreach(var hash in keys.animations)
        {
            if(!AnimationNames.Value.TryGetValue(hash,out var label))throw new IOException("Сценарий отсутствует в каталоге.");
            var cleaned=new string(label.Where(c=>!char.IsControl(c) && c!='"' && c!='\\').Take(68).ToArray());
            rows.AppendLine("    {\""+cleaned+"\", 0x"+hash[2..]+"},");
        }
        return Trainer().Replace("--@picked",rows.ToString()).Replace("key=\"N\"","key=\""+keys.menu+"\"").Replace("key=\"U\"","key=\""+keys.quick+"\"")
            .Replace("N — меню, U — быстрый",keys.menu+" — меню, "+keys.quick+" — быстрый");
    }
    internal static string Hash(string text)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    internal static Stream Resource(string prefix)
    {
        var name=prefix switch { "IVLine"=>"IVLine.luau","mod.toml" or "ui_kit_atlas.png" or "ui_kit_font.luau" or "Rubik-OFL.txt"=>prefix,_=>Hashes.Keys.Single(p=>p.StartsWith(prefix,StringComparison.Ordinal)) };
        var input=typeof(Library).Assembly.GetManifestResourceStream("packs/"+name)??throw new IOException(name);
        if(Hashes.TryGetValue(name,out var expected))
        {
            if(Convert.ToHexString(SHA256.HashData(input))!=expected){input.Dispose();throw new IOException("Повреждён пакет "+name);}
            input.Position=0;
        }
        return input;
    }
    internal static string Trainer()
    {
        using var r=new StreamReader(Resource("IVLine"));
        return r.ReadToEnd();
    }
    static void Unpack(string id,string destination,Func<string,string?> select)
    {
        var full=Path.GetFullPath(destination)+Path.DirectorySeparatorChar;
        using var input=Resource(id);
        using var zip=new ZipArchive(input,ZipArchiveMode.Read);
        foreach(var entry in zip.Entries)
        {
            if(entry.Name.Length==0)continue;
            var name=entry.FullName.Replace('\\','/');
            if(id.StartsWith("VISE"))name=name[(name.IndexOf('/')+1)..];
            var mapping=select(name);
            if(mapping==null) continue;
            var file=Path.GetFullPath(Path.Combine(destination,mapping));
            if(!file.StartsWith(full,StringComparison.OrdinalIgnoreCase)||mapping.Contains(':')||entry.Length>64L*1024*1024)
                throw new IOException("Некорректный путь в архиве.");
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            entry.ExtractToFile(file);
        }
    }
    internal static void Sdk(string root)
    {
        if(File.Exists(Path.Combine(root,"IVLine.luau")) && File.Exists(Path.Combine(root,"VISE","include","vise.h"))) return;
        var temp=root+"-"+Guid.NewGuid().ToString("N");
        Unpack("VISE-Developer",Path.Combine(temp,"VISE"),p=>p);
        Unpack("modsdk-1.6.0-sdk",Path.Combine(temp,"ModSDK"),p=>p);
        Unpack("VISE-Runner",Path.Combine(temp,"Runner"),p=>p.StartsWith("scripts/")||p.StartsWith("licenses/")?p:null);
        Unpack("ViceHook",Path.Combine(temp,"ViceHook"),p=>p.StartsWith("SDK/")||p is "README.md" or "LICENSE" or "NOTICE.md"?p:null);
        File.WriteAllText(Path.Combine(temp,"IVLine.luau"),Trainer());
        File.WriteAllText(Path.Combine(temp,"README-RU.txt"),"Project IV • Мастерская\nVISE 0.4.0 — SDK сообщества. Внутреннее имя архива SDK — Offline Luau 0.1.0.\nRunner\\scripts\\examples — примеры. Runner\\scripts\\lib — библиотеки. IVLine.luau — наш трейнер.\nОткрой мастерскую, создай свою копию, проверь синтаксис и собери ZIP. Папка SDK остаётся справочником.\n");
        if(Directory.Exists(root))throw new IOException("Неполный SDK. Сохрани свою папку SDK под другим именем перед повторной установкой.");
        Directory.Move(temp,root);
    }
    internal static string Family(IEnumerable<string> selected)
    {
        var families=selected.Select(s=>!Valid.Contains(s)?throw new IOException("Неизвестный мод"):s is "stance" or "jack"?"modsdk":s is "kerosene" or "coop" or "vice" or "line2"?s:"vise").Distinct().ToArray();
        if(families.Length>1)throw new IOException("Выбери один загрузчик для этого запуска.");
        if(selected.Count(x=>x is "ivline" or "custom" or "photo_mode_director" or "dynamic_weather_cycle" or "storm_director")>1)
            throw new IOException("Выбери один сценарий управления погодой и временем.");
        return families.FirstOrDefault()??"clean";
    }
    internal static void Stage(string root, string mode, string[] items, string? code, bool larp, Choices keys)
    {
        if(Family(items)!=mode)throw new IOException("Неверная группа модов.");
        if(mode=="modsdk")Unpack("modsdk-1.6.0-runtime",Path.Combine(root,"mods"),p=>p);
        if(items.Contains("jack"))
        {
            var mods=Path.Combine(root,"mods");
            var plugin=Path.Combine(mods,"modsdk","mods","sdk_trainer");
            Directory.CreateDirectory(plugin);
            foreach(var name in new[]{"sdk_trainer.dll","jack.toml","Jack-LICENSE.txt"})
            {
                using var input=Resource(name);
                using var dest=File.Create(Path.Combine(plugin,name=="jack.toml"?"mod.toml":name));
                input.CopyTo(dest);
            }
        }
        if(items.Contains("stance"))
        {
            if(larp)throw new IOException("Для Ctrl нужен Project IV Runtime. Выбери сборку на базе VODKA.");
            var mods=Path.Combine(root,"mods");
            var plugin=Path.Combine(mods,"modsdk","mods","iv_stance");
            Directory.CreateDirectory(plugin);
            foreach(var name in new[]{"iv_stance.dll","mod.toml"})
            {
                using var input=Resource(name);
                using var dest=File.Create(Path.Combine(plugin,name));
                input.CopyTo(dest);
            }
        }
        if(mode=="vise")
        {
            Unpack("VISE-Runner",root,p=>
            {
                if(p is "xinput1_4.dll" or "vise_core.dll" or "vise.ini" or "plugins/vise-luau.asi" || p.StartsWith("profiles/") || p.StartsWith("scripts/lib/") || p.StartsWith("licenses/"))return p;
                if(p.StartsWith("scripts/examples/") && p.EndsWith(".luau") && items.Contains(Path.GetFileNameWithoutExtension(p)))return "scripts/"+Path.GetFileName(p);
                return null;
            });
            foreach(var name in new[]{"ui_kit_atlas.png","ui_kit_font.luau","Rubik-OFL.txt"})
            {
                using var input=Resource(name);
                using var dest=File.Create(Path.Combine(root,"scripts","lib",name));
                input.CopyTo(dest);
            }
            var renderer=Path.Combine(root,"scripts","lib","ui_kit_draw.luau");
            File.WriteAllText(renderer,File.ReadAllText(renderer).Replace("if Text ~= Kit or state.time - state.look_asked", "if (Kit.height == 2048 and state.atlas_key ~= nil) or Text ~= Kit or state.time - state.look_asked"));
            if(items.Contains("ivline")) File.WriteAllText(Path.Combine(root,"scripts","IVLine.luau"),TrainerWith(keys));
            if(items.Contains("protagonist_switcher"))
            {
                var file=Path.Combine(root,"scripts","protagonist_switcher.luau");
                var script=File.ReadAllText(file).Replace("\"F9\", \"F10\", \"F11\", \"TAB\"","\""+keys.swap+"\"")
                    .Replace("return \"F9\"","return \""+keys.swap+"\"").Replace("F9 (default",keys.swap+" (default");
                File.WriteAllText(file,script);
            }
            if(items.Contains("custom")) File.WriteAllText(Path.Combine(root,"scripts","PrimeCustom.luau"),code??throw new IOException("Нет скрипта."));
            foreach(var script in items.Intersect(Scripts))
                if(!File.Exists(Path.Combine(root,"scripts",script+".luau")))throw new IOException("В архиве отсутствует "+script);
        }
        if(mode=="line2")
        {
            Unpack("NeoTeam-IVLine2",root,p=>p.StartsWith("mods/")||p.StartsWith("credits/")?p:null);
            Unpack("Kerosene",root,p=>p=="mods/ViceHook.dll"?p:null);
            var cfg = "language=ru-RU\nmenu_key="+keys.menu+"\niv_quick_key="+keys.quick+"\n"+
                "holiday_2026=1\naccent=0\ntheme_file=neo_iv.ini\nshow_logo=0\nsnow=0\nnew_tags=0\n"+
                "remember_options=0\nupdate_check=0\npricedown_headings=0\nmenu_width=0.262\nmenu_x=0.025\nmenu_y=0.042\n"+
                "first_person_key=none\nmenu_pad=LB+Right\n";
            File.WriteAllText(Path.Combine(root,"mods","Kerosene","settings.ini"),cfg);
        }
        if(mode=="kerosene")
        {
            Unpack("Kerosene",root,p=>p.StartsWith("mods/")||p=="INSTALL.txt"?p:null);
            File.WriteAllText(Path.Combine(root,"mods","Kerosene","settings.ini"),"language=ru-RU\nmenu_key="+keys.menu+"\nfirst_person_key="+keys.quick+"\n");
        }
        if(mode is "vice" or "coop")
        {
            Unpack("ViceHook",root,p=>p switch {"bin/ViceHook.dll"=>"mods/ViceHook.dll","bin/ViceMenu.asi" when mode=="vice"=>"mods/ViceMenu.asi","LICENSE" or "NOTICE.md"=>"mods/"+p,_=>null});
            if(mode=="coop")
            {
                using var input=Resource("vicetwice");
                using var outp=File.Create(Path.Combine(root,"mods","vicetwice.asi"));
                input.CopyTo(outp);
            }
        }
        // VODKA has an integrated ViceHook loader. LarpCity builds use their documented mods directory.
        if(larp && mode is "kerosene" or "coop" or "vice" or "line2")
        {
            Directory.CreateDirectory(Path.Combine(root,"bin"));
            Unpack("Kerosene",root,p=>p=="bin/xinput1_4.dll"?p:null);
        }
    }
    internal static void WriteProject(string root,string text,string title)
    {
        if(string.IsNullOrWhiteSpace(text)||Encoding.UTF8.GetByteCount(text)>512*1024)throw new IOException("Нужен скрипт размером до 512 КиБ.");
        if(title.Length<1 || title.Length>60 || title.Any(char.IsControl))throw new IOException("Укажи название до 60 символов.");
        Directory.CreateDirectory(root);
        var dest=Path.Combine(root,"main.luau");
        if(File.Exists(dest) && File.ReadAllText(dest)!=text)File.Copy(dest,dest+"."+DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+".bak");
        File.WriteAllText(dest+".tmp",text);
        File.Move(dest+".tmp",dest,true);
        var manifest=new {name=title,author="GenryTheFox",version="1.0",sdk="VISE 0.4.0",entry="main.luau",sha256=Hash(text)};
        File.WriteAllText(Path.Combine(root,"project.json"),JsonSerializer.Serialize(manifest,new JsonSerializerOptions{WriteIndented=true}));
    }
    internal static string Check(string root)
    {
        var code=File.ReadAllText(Path.Combine(root,"main.luau"));
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"project.json")));
        if(doc.RootElement.GetProperty("sha256").GetString()!=Hash(code))throw new IOException("Скрипт изменился. Открой его в мастерской и снова проверь.");
        return code;
    }
    internal static string Pack(string root,string exports)
    {
        var text=Check(root);
        Directory.CreateDirectory(exports);
        var file=Path.Combine(exports,"Project-IV-"+Hash(text)[..10]+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+".zip");
        using var archive=ZipFile.Open(file,ZipArchiveMode.Create);
        foreach(var name in new[]{"main.luau","project.json"}) archive.CreateEntryFromFile(Path.Combine(root,name),name);
        return file;
    }
}
