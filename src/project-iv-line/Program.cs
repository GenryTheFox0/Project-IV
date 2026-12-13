using ProjectVI;
using System.IO;
using System.Diagnostics;
using System.Text.Json;
using System.Windows;

Directory.CreateDirectory(Runner.Root);
string dest=Path.Combine(Runner.Root,"IVLine-logs");
Directory.CreateDirectory(dest);
var stamp=DateTime.Now.ToString("yyyyMMdd-HHmmssfff");
string logfile=Path.Combine(dest,stamp+".log");
var gate=new object();
void Report(string line){
 lock(gate) { try{File.AppendAllText(logfile,DateTime.Now.ToString("HH:mm:ss.fff")+"  "+line+Environment.NewLine);}catch(IOException){} }
}
try{
 using var limit=new Semaphore(1,1,@"Local\NeoTeam_ProjectIVLine");
 if(!limit.WaitOne(0)||RuntimeKit.Busy()) throw new IOException("Сначала выйди из запущенной игры.");
 try {
  var index=Runner.Prime().ActiveProfile;
  if(index!=VodkaProfile.Current)index=VodkaProfile.Current;
  var file=Path.Combine(Runner.Root,"profiles.json");
  var options=File.Exists(file)?JsonSerializer.Deserialize<Dictionary<int,Choices>>(File.ReadAllText(file))?.GetValueOrDefault(index):null;
  var c=options??new Choices();
  bool classic=args.Contains("--classic");
  c.enabled=true;c.selected=[classic?"ivline":"line2"];
  var plan=Runner.Prepare(index,c,Report);
  var script=classic?Path.Combine(plan.WorkingDirectory,"scripts","IVLine.luau"):Path.Combine(plan.WorkingDirectory,"mods","IVLine.asi");
  if(!File.Exists(script) || (classic && !File.ReadAllText(script).Contains("key=\""+c.menu+"\"")) ||
    !File.Exists(classic?Path.Combine(plan.WorkingDirectory,"plugins","vise-luau.asi"):Path.Combine(plan.WorkingDirectory,"mods","ViceHook.dll")))throw new IOException("IV Line не подготовлен.");
  Report("IV Line / "+Runner.Names[index]+" / "+c.menu+" / "+c.quick+" / "+script);
  if(args.Contains("--prepare"))return;
  if(RuntimeKit.Busy()) throw new IOException("Игра уже запущена.");
  using var game=new Process{StartInfo=plan};
  using var output=new StreamWriter(Path.Combine(dest,stamp+".game.log"),false){AutoFlush=true};
  void Line(object sender,DataReceivedEventArgs e){
   if(e.Data==null)return;
   lock(gate){try{if(output.BaseStream.Length < 64L*1024*1024)output.WriteLine(e.Data);}catch(IOException){}}
  }
  game.OutputDataReceived+=Line;game.ErrorDataReceived+=Line;
  if(!game.Start())throw new IOException("Игра не запустилась.");
  Report("Started "+game.Id);
  game.BeginOutputReadLine();game.BeginErrorReadLine();
  await game.WaitForExitAsync();
  Report("Exit "+game.ExitCode);
 }finally{limit.Release();}
}
catch(Exception ex){
 Report(ex.ToString());Environment.ExitCode=1;
 if(!args.Contains("--prepare"))MessageBox.Show(ex.Message,"IV Line");
}
