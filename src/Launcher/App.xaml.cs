using System.IO;
using System.Windows;

namespace ProjectVI;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            var store=new LauncherStore(VodkaProfile.Config);
            if(e.Args is ["--settings",var path])store=new LauncherStore(Path.GetFullPath(path));
            else if(e.Args.Length>0 && e.Args is not ["--preview-launcher",_]){
                ShutdownMode=ShutdownMode.OnExplicitShutdown;
                Shutdown(await PublicCheck.Run(e.Args,store));
                return;
            }
            var window=new MainWindow(store,e.Args is ["--preview-launcher",var preview]?Path.GetFullPath(preview):null);
            MainWindow = window;
            window.Show();
        }
        catch (Exception exception)
        {
            new LauncherStore(VodkaProfile.Config).Log(exception.ToString());
            if(e.Args.Length==0)MessageBox.Show(exception.GetBaseException().Message, "Project IV Prime", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
