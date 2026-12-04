using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace ProjectVI;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var store = new LauncherStore(Path.Combine(AppContext.BaseDirectory, "State", "launcher.json"));
        try
        {
            if (e.Args is ["--check", var game, var report])
            {
                var runtime = new GameLaunch(store);
                var plan = runtime.Plan(game, "", 0);
                File.WriteAllText(report, JsonSerializer.Serialize(new
                {
                    title = plan.ArgumentList[1], runtime = runtime.RuntimePath, locales = GameLaunch.Languages(game),
                    shaderCache = plan.Environment["VICTORY_CACHE_DIR"], data = plan.Environment["VICTORY_DATA_DIR"]
                }, new JsonSerializerOptions { WriteIndented = true }));
                Shutdown(0);
                return;
            }
            if (e.Args is ["--play", var directory, var locale, var frames])
            {
                var runtime = new GameLaunch(store);
                int multiplier = int.Parse(frames, CultureInfo.InvariantCulture);
                Shutdown(await runtime.RunAsync(runtime.Plan(directory, locale == "auto" ? "" : locale, multiplier)));
                return;
            }
            if (e.Args.Length != 0) throw new ArgumentException("Неизвестный параметр запуска.");
            MainWindow = new MainWindow(store);
            MainWindow.Show();
        }
        catch (Exception ex)
        {
            store.Log(ex.ToString());
            if (e.Args.Length == 0) MessageBox.Show(ex.Message, "Project IV", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
