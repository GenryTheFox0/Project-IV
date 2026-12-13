using System.Windows.Media.Imaging;
using System.IO;
using System.Windows;
using System.Text;
using System.Windows.Media;
using static PrimeAwards.Art;
namespace PrimeAwards;
static class Tests {
    public static void Video(string dir){
        Directory.CreateDirectory(dir);
        using var output=new FileStream(Path.Combine(dir,"transition.bgra"),FileMode.CreateNew);
        const int W=960,H=420;
        var pixels=new byte[W*H*4];
        var sky=Desk.Pic("Leonida.png");
        foreach(var id in new[]{"fishing","road"}){
            var clip=new Ceremony(Catalog.All.First(g=>g.Id==id),25,true,id=="road");
            var stage=new System.Windows.Controls.Grid{Width=W,Height=H,Background=new ImageBrush(sky){Stretch=Stretch.UniformToFill}};
            stage.Children.Add(new System.Windows.Controls.Border{Background=ColorOf("#75140A23")});
            stage.Children.Add(clip);
            stage.Measure(new Size(W,H));stage.Arrange(new Rect(0,0,W,H));
            var buffer=new RenderTargetBitmap(W,H,96,96,PixelFormats.Pbgra32);
            for(var i=0;i<(id=="road"?225:165);i++){
                clip.Seek(i/30.0-.25);
                stage.UpdateLayout();
                buffer.Clear();buffer.Render(stage);
                buffer.CopyPixels(pixels,W*4,0);
                output.Write(pixels);
            }
        }
    }
    static void Require(bool ok,string key){if(!ok)throw new Exception(key);}
    public static void Run(string root){
        Directory.CreateDirectory(root);
        var pc=Path.Combine(root,"fixture-"+Guid.NewGuid().ToString("N"));
        var st=new Store(pc);
        Directory.CreateDirectory(Path.GetDirectoryName(st.FileName)!);
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(st.FileName)!,"profile.json"),
            "{\"Done\":{\"scooter\":{\"Origin\":\"manual\"},\"ch2\":{\"Origin\":\"manual\"},\"ch3\":{\"Origin\":\"manual\"}}}");
        Require(Catalog.All.Count==55&&Catalog.All.Sum(g=>g.Score)==1000&&Catalog.All.Count(g=>g.Hidden)==28,"catalog");
        Require(Story.Match("Unknown").Length==0&&Story.Match("Slam Dunk extra").Length==0,"no false credit");
        var dir=Path.Combine(st.Saves,"1","2","SARC0015~fixture","v1");
        Directory.CreateDirectory(dir);
        var h=new byte[296];h[0]=6;h[4]=20;
        Encoding.Unicode.GetBytes("(Автосохранение) Слэм-Данк").CopyTo(h,36);
        File.WriteAllBytes(Path.Combine(dir,"1"),h);
        File.WriteAllText(Path.Combine(dir,"manifest"),"Save Game Data and Save Game Header");
        Require(st.Sync().Count==0 && st.Current.Marks.Count==3 && st.Points==0,"partial and migration");
        File.WriteAllBytes(Path.Combine(dir,"0"),"ASAV0123456789ABCDEF"u8.ToArray());
        Require(st.Sync().Count==2&&st.Points==25,"chapter");
        Require(st.Sync().Count==0,"idempotence");
        foreach(var g in Catalog.All)Require(Desk.Pic("Awards/"+g.Id+".png").PixelWidth==240,g.Id);
        var desk=new Desk(st);
        void Layout(int w,int h,string name){
            Shot(desk.CanvasRoot,Path.Combine(root,name),w,h);
            desk.CanvasRoot.UpdateLayout();
            Shot(desk.CanvasRoot,Path.Combine(root,name),w,h);
        }
        Layout(1260,848,"awards.png");
        Layout(1920,1032,"max.png");
        Layout(965,670,"small.png");
        desk.Query.Text="Trust";
        Require(desk.Rows.Items.Count==0,"hidden");
        desk.Query.Text="";
        Require(desk.Rows.Items.Count==55,"all");
        desk.Rows.SelectedItem=desk.Rows.Items.Cast<System.Windows.Controls.ListBoxItem>().First(i=>((Goal)i.Tag).Id=="trust");
        desk.ActionButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
        Require(st.Points==25&&desk.Description.Text.Length>0,"reveal");
        desk.ActionButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
        Require(st.Points==25&&st.Current.Marks.Contains("trust"),"no manual credit");
        desk.ActionButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
        Require(st.Points==25&&!st.Current.Marks.Contains("trust"),"undo marker");
        foreach(var g in Catalog.All)st.Mark(g.Id);
        Require(st.Points==25&&!st.Current.Done.ContainsKey("legend"),"marks never grant reward");
        var st2=new Store(pc);
        st2.Sync();Require(st2.Points==25&&st2.Current.Done.Count==2,"reopen");
        Array.Clear(h,36,260);Encoding.Unicode.GetBytes("Breakfast Run").CopyTo(h,36);
        File.WriteAllBytes(Path.Combine(dir,"1"),h);
        Require(st2.Sync().Count==1&&st2.Points==35&&!st2.Current.Marks.Contains("trust"),"upgrade verified");
        var panel=new Ceremony(Catalog.All.First(g=>g.Id=="road"),25,true,true);
        foreach(int i in new[]{1,2,3,4,9,16}){
            panel.Seek(i*.21);
            Shot(panel,Path.Combine(root,$"unlock-{i}.png"),680,244);
        }
        foreach(var file in new[]{"Legend.wav","Unlock.wav"}){
            using var sound=new System.Media.SoundPlayer(Catalog.PathTo(file));sound.Load();Require(sound.IsLoadCompleted,"sound");
        }
        File.WriteAllText(Path.Combine(root,"results.txt"),"55 awards / 1000 G / 28 hidden. Save header, partial data, duplicate scans, manual migration, secrecy, bookmark isolation, next story event, persistence, sound loading and WPF render passed.");
    }
}
