using System.Globalization;
using System.IO;
using System.Text;

// Only sample the four-second summaries emitted by the runtime. No extra
// calls into the renderer, frame reads, polling threads or keyboard hooks.
sealed class SessionReport {
    private readonly List<Window> samples = new();
    private readonly List<Window> live = new();
    private readonly HashSet<string> sizes = new();
    private bool deviceFailed, ready;
    private int largeGaps, sparseFailures;
    private double largestGapMs;
    private int bestSavingMiB, geometrySamples;
    private long savingMiB;
    public bool DeviceFailed=>deviceFailed;
    public bool HasGameplay=>live.Count>0 || samples.Count>0;
    private readonly Dictionary<string,(long frames,double sum,double peak)> trainer = new();
    public void ReadTrainer(string log,DateTime started){
        if(!File.Exists(log) || File.GetLastWriteTime(log)<started)return;
        using var reader=new StreamReader(new FileStream(log,FileMode.Open,FileAccess.Read,FileShare.ReadWrite));
        while(reader.ReadLine() is { } s){
            if(s.Contains("plugin IVLine.asi loaded")){trainer.Clear();continue;}
            if(!s.Contains("IV profile: menu="))continue;
            string key=Value(s,"menu");
            if(key is not ("open" or "closed") ||
               !int.TryParse(Value(s,"frames"),out var frames) || frames<=0 ||
               !double.TryParse(Value(s,"elapsed_ms"),NumberStyles.Float,CultureInfo.InvariantCulture,out var elapsed) ||
               !double.TryParse(Value(s,"peak_ms"),NumberStyles.Float,CultureInfo.InvariantCulture,out var peak))continue;
            var old=trainer.GetValueOrDefault(key);
            trainer[key]=(old.frames+frames,old.sum+frames*elapsed,Math.Max(old.peak,peak));
        }
    }
    private readonly record struct Window(int N, double Fps, int InBudget, int Draws, int Used, int Budget, int PeakUs, int Over50);
    static string Value(string line,string key) {
        int begin=line.IndexOf(" "+key+"=",StringComparison.Ordinal);
        if(begin<0)return "";
        begin+=key.Length+2;
        int end=line.IndexOf(' ',begin);
        return (end<0?line[begin..]:line[begin..end]).TrimEnd(',', '\r', '\n');
    }
    public void Observe(string line){
        if(line.Contains("host GPU failure") || line.Contains("0x887A0005",StringComparison.OrdinalIgnoreCase))
            deviceFailed=true;
        if(line.Contains("startup queue drained"))ready=true;
        if(line.Contains("first frame evaluated input=") || line.Contains("feature made render=")){
            string start=Value(line,line.Contains(" input=")?"input":"render");
            string end=Value(line,"output");
            if(start.Length>0 && end.Length>0 && sizes.Count<12)sizes.Add(start+" → "+end);
        }
        int Num(string key)=>int.TryParse(Value(line,key),NumberStyles.None,CultureInfo.InvariantCulture,out int n)?n:0;
        // The frame meter deliberately drops discontinuities to protect the
        // controller. Surface long gaps separately, without mixing menus or
        // suspected reloads into the mean. GPU counters need not be additive.
        if(line.Contains("hitch: frame interval") && Num("draws")>=3000
            && double.TryParse(Value(line,"dt_ms"),NumberStyles.Float,CultureInfo.InvariantCulture,out var gap)
            && double.IsFinite(gap) && gap>=1000) {
            largeGaps++;
            largestGapMs=Math.Max(largestGapMs,gap);
        }
        if(line.Contains("IV memory: GPU buffers"))sparseFailures=Math.Max(sparseFailures,Num("sparse_refused"));
        if(line.Contains("IV geometry: live pages")){
            var old=Num("old_rounding_mb");
            var live=Num("live_mb");
            if(old>=live && live>0){
                geometrySamples++;
                savingMiB+=old-live;
                bestSavingMiB=Math.Max(bestSavingMiB,old-live);
            }
        }
        if(line.Contains("IV gameplay frames=")){
            var n=Num("frames");
            if(n>0 && long.TryParse(Value(line,"elapsed_us"),out var us) && us>0 && Num("within_33ms")<=n){
                live.Add(new(n,n*1000000.0/us,Num("within_33ms"),Num("draws"),0,0,Num("max_us"),Num("over_50ms")));
            }
            return;
        }
        if(!line.Contains("IV30 scene valid=true foreground=true") || Num("pacing_us")>5000)return;
        int count=Num("frames"), good=Num("within_33ms");
        if(count<30 || good>count || !double.TryParse(Value(line,"base_fps"),NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,out var fps) || !double.IsFinite(fps) || fps<=0)return;
        samples.Add(new(count,fps,good,Num("draws"),Num("vram_mib"),Num("budget_mib"),Num("max_us"),Num("over_50ms")));
    }
    public void Write(string file,string raw,int exit){
        var b=new StringBuilder("PROJECT IV   /   ПОСЛЕДНЯЯ СЕССИЯ\n\n");
        b.AppendLine(exit==0 ? "Игра завершилась с кодом 0." : $"Игра завершилась с ошибкой 0x{unchecked((uint)exit):X8}.");
        if(deviceFailed)b.AppendLine("Приложение потеряло доступ к видеокарте. Детали Direct3D записаны в журнале.");
        if(ready)b.AppendLine("Стартовая очередь графических команд обработана.");
        if(sizes.Count>0)b.AppendLine("Внутреннее разрешение → экран    "+string.Join(", ",sizes));
        var picked=live.Count>0?live:samples;
        if(picked.Count==0){
            b.AppendLine("Игровых кадров для расчёта недостаточно.");
        }else{
            b.AppendLine(live.Count>0
                ?"\nКадры движка при активном окне и от 3000 команд отрисовки. Длинные паузы входят в расчёт. Интервалы переключения окна исключены."
                :"\nСводка ранних версий. Включены только полные интервалы активного окна.");
            void Summary(string name,IReadOnlyCollection<Window> group){
                if(group.Count==0)return;
                long n=group.Sum(w=>(long)w.N);
                double seconds=group.Sum(w=>w.N/w.Fps);
                var share=100.0*group.Sum(w=>(long)w.InBudget)/n;
                b.AppendLine($"\n{name}  ·  {n:N0} кадров за {seconds:F1} с");
                b.AppendLine($"Средняя частота    {n/seconds:F2} FPS");
                b.AppendLine($"Кадры до 33,33 мс    {share:F1}%");
                b.AppendLine($"Кадры дольше 50 мс    {group.Sum(w=>(long)w.Over50):N0} из {n:N0}");
                b.AppendLine($"Самый долгий кадр в выборке    {group.Max(w=>w.PeakUs)/1000.0:F1} мс");
            }
            Summary("Игровые сцены",picked);
            Summary("Умеренная нагрузка",picked.Where(w=>w.Draws<7000).ToArray());
            Summary("Высокая нагрузка",picked.Where(w=>w.Draws>=7000 && w.Draws<10000).ToArray());
            Summary("Очень высокая нагрузка",picked.Where(w=>w.Draws>=10000).ToArray());
            int measured=samples.Count(w=>w.Budget>0);
            if(measured>0)b.AppendLine($"\nВ полных интервалах расход видеопамяти превысил бюджет в {samples.Count(w=>w.Budget>0 && w.Used>w.Budget)} из {measured} замеров.");
        }
        if(largeGaps>0){
            b.AppendLine($"\nОтдельно за весь запуск · паузы от секунды при 3000 и более командах отрисовки    {largeGaps}");
            b.AppendLine($"Самая долгая из них    {largestGapMs:F1} мс. Возможны переходы между сценами и смена окна.");
        }
        if(geometrySamples>0){
            b.AppendLine($"\nГеометрия · выигрыш от меньших страниц при тех же данных    {(double)savingMiB/geometrySamples:F1} МиБ в среднем, до {bestSavingMiB} МиБ");
            b.AppendLine($"Замеров    {geometrySamples}. Отказов при выделении страниц    {sparseFailures}.");
            b.AppendLine("Оценка по занятым страницам. Общий расход видеопамяти также зависит от кэша и других ресурсов.");
        }else if(sparseFailures>0)b.AppendLine($"Отказов при выделении страниц    {sparseFailures}.");
        if(trainer.Count>0){
            b.AppendLine("\nIV Line · время работы главного скрипта за кадр");
            foreach(var key in new[]{"closed","open"})if(trainer.TryGetValue(key,out var t)){
                string state=key=="open"?"Меню открыто":"Меню закрыто";
                b.AppendLine($"{state}    {t.sum/t.frames:F3} мс в среднем, пик {t.peak:F3} мс ({t.frames} кадров)");
            }
            b.AppendLine("Это время скрипта. Затраты игры на созданные объекты и эффекты здесь не измеряются.");
        }
        b.AppendLine("\nПолный журнал\n"+raw);
        string temp=file+"."+Environment.ProcessId+".tmp";
        File.WriteAllText(temp,b.ToString(),new UTF8Encoding(true));
        File.Move(temp,file,true);
    }
}
