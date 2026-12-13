using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using IOPath = System.IO.Path;
using WpfPath = System.Windows.Shapes.Path;

internal static class Installer
{
    [STAThread]
    private static int Main(string[] args)
    {
        if(args.Length>=2 && args[0]=="--lang"){
            int choice=Array.FindIndex(SetupLanguage.Codes,c=>String.Equals(args[1],c,StringComparison.OrdinalIgnoreCase));
            if(choice<0)return 2;
            SetupLanguage.Selected=choice;
            string[] rest=new string[args.Length-2]; Array.Copy(args,2,rest,0,rest.Length);args=rest;
        }
        bool english = SetupLanguage.Selected!=0;
        if (args.Length != 0 && args[0] == "--extract")
        {
            if ((args.Length != 2 && args.Length != 4) || (args.Length == 4 && args[2] != "--game")) return 2;
            try
            {
                new InstallPackage().Install(args[1], args.Length == 4 ? args[3] : "", english, CancellationToken.None, null);
                return 0;
            }
            catch (Exception error) { Console.Error.WriteLine(error.Message); return 1; }
        }

        try
        {
            var application = new Application();
            var window = new SetupWindow(new InstallPackage(), english);
            if (args.Length == 2 && args[0] == "--render-preview")
            {
                int selected=SetupLanguage.Selected;
                for(int i=0;i<SetupLanguage.Codes.Length;i++)window.ChangeLanguage(i);
                window.ChangeLanguage(selected);
                window.RenderPreview(args[1]);
                return 0;
            }
            if (args.Length != 0) return 2;
            return application.Run(window);
        }
        catch (Exception error)
        {
            if (args.Length != 0) Console.Error.WriteLine(error.Message);
            else MessageBox.Show(error.Message, "Project IV Setup", MessageBoxButton.OK, MessageBoxImage.Error);
            return 1;
        }
    }

    // The borderless Viewbox, framed cards and footer follow Project 2099 Beta 5.
    // Copyright (c) 2026, GenryTheFox contributors. See licenses/Project2099-Installer-BSD-3-Clause.txt.
    private sealed class SetupWindow : Window
    {
        private static readonly Brush Ink = BrushOf("#FFF3F8");
        private static readonly Brush Muted = BrushOf("#A9ADC7");
        private static readonly Brush Cyan = BrushOf("#62ECF2");
        private static readonly Brush Pink = BrushOf("#FF5BAC");
        private static readonly Brush Ready = BrushOf("#57E5B0");
        private static readonly Brush Warn = BrushOf("#FFC06E");
        private static readonly Brush Problem = BrushOf("#FF7699");
        private readonly InstallPackage _package;
        private readonly Grid _root = new Grid { Width = 1280, Height = 720, ClipToBounds = true };
        private readonly StackPanel _content = new StackPanel();
        private readonly Grid _steps = new Grid();
        private readonly TextBlock _title = Text("", 34, Ink, "Bahnschrift"), _subtitle = Text("", 14, Muted);
        private readonly TextBlock _heroCaption = Text("", 13, Cyan, "Consolas"), _heroTitle = Text("", 44, Ink, "Bahnschrift");
        private readonly TextBlock _status = Text("", 12, Muted, "Consolas");
        private readonly TextBox _destination = Input(), _game = Input();
        private readonly TextBlock _disk = Text("", 12, Muted, "Consolas"), _gameStatus = Text("", 12, Muted, "Consolas"), _payloadStatus = Text("", 12, Muted, "Consolas");
        private readonly CheckBox _shortcut = new CheckBox { IsChecked = true }, _launch = new CheckBox { IsChecked = true };
        private readonly Button _primary = ButtonOf("", true), _secondary = ButtonOf(""), _exit = ButtonOf(""), _language = ButtonOf(""), _wiki = ButtonOf("Wiki ↗");
        private readonly ProgressBar _progress = new ProgressBar { Height = 14, Minimum = 0, Maximum = 100, Style = ProgressStyle() };
        private readonly TextBlock _progressText = Text("", 15, Cyan, "Consolas"), _progressDetail = Text("", 13, Muted);
        private readonly DispatcherTimer _validate = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(240) };
        private Card _diskCard, _gameCard, _payloadCard;
        private InstallResult _result;
        private CancellationTokenSource _cancellation;
        private string _archive = "", _message = "";
        private bool _english, _forceOnline, _working, _applying;

        internal SetupWindow(InstallPackage package, bool english)
        {
            _package = package;
            _english = english;
            Title = "Project IV Setup";
            Width = 1280; Height = 720; MinWidth = 960; MinHeight = 540;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanResizeWithGrip;
            Background = BrushOf("#090915");
            SnapsToDevicePixels = true;
            AllowDrop = true;
            Content = new Viewbox { Child = _root, Stretch = Stretch.Uniform };

            BuildBackdrop();
            BuildHeader();
            BuildPanel();
            BuildFooter();
            _destination.Text = DefaultDestination();
            _destination.TextChanged += ValidateSoon;
            _game.TextChanged += ValidateSoon;
            _validate.Tick += delegate { _validate.Stop(); RefreshOptions(); };
            _language.Click += delegate {
                var menu=new ContextMenu {PlacementTarget=_language, Placement=PlacementMode.Bottom};
                for(int i=0;i<SetupLanguage.Codes.Length;i++){
                    int selection=i;
                    var row=new MenuItem{Header=SetupLanguage.Labels[i],IsChecked=SetupLanguage.Selected==i};
                    row.Click+=delegate {ChangeLanguage(selection);};
                    menu.Items.Add(row);
                }
                menu.IsOpen=true;
            };
            _wiki.Click += delegate { OpenTarget("https://github.com/GenryTheFox0/Project-IV/wiki"); };
            _primary.Click += async delegate { await RunPrimaryAction(); };
            _secondary.Click += delegate { if (_result != null) OpenTarget(_result.Destination); };
            _exit.Click += delegate { if (_working) Cancel(); else Close(); };
            DragOver += OnDragOver;
            Drop += OnDrop;
            Closing += (sender, args) => { if (_working) { args.Cancel = true; Cancel(); } };
            Render();
        }

        private static string DefaultDestination()
        {
            var normal = IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Project IV");
            if (File.Exists(IOPath.Combine(normal, InstallPackage.LauncherFile))) return normal;
            var packageDrive = IOPath.GetPathRoot(AppDomain.CurrentDomain.BaseDirectory);
            if (!String.IsNullOrEmpty(packageDrive) && !String.Equals(packageDrive, IOPath.GetPathRoot(Environment.SystemDirectory), StringComparison.OrdinalIgnoreCase))
                return IOPath.Combine(packageDrive, "Games", "Project IV");
            return normal;
        }

        private string T(string russian, string english) { return InstallPackage.L(_english, russian, english); }
        private static Brush BrushOf(string value) { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(value)); }
        private static Brush Gradient(string start, string end, double angle = 0)
        {
            return new LinearGradientBrush((Color)ColorConverter.ConvertFromString(start), (Color)ColorConverter.ConvertFromString(end), angle);
        }

        private void BuildBackdrop()
        {
            _root.Background = Gradient("#0B1020", "#1B0D25", 32);
            var artwork = new ImageBrush(LoadImage("ProjectIV.Cover"))
            {
                Stretch = Stretch.UniformToFill, AlignmentX = AlignmentX.Left,
                ViewboxUnits = BrushMappingMode.RelativeToBoundingBox, Viewbox = new Rect(0.01, 0.06, 0.44, 0.88)
            };
            var hero = new Grid { Width = 626, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 62, 0, 64), Background = artwork };
            hero.Children.Add(new Rectangle { Fill = Gradient("#000C0919", "#F10B0818", 90) });
            hero.Children.Add(new Rectangle { Fill = Gradient("#00131020", "#BA131020", 0) });
            var heroText = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(42, 0, 55, 38) };
            heroText.Children.Add(_heroCaption);
            heroText.Children.Add(_heroTitle);
            hero.Children.Add(heroText);
            _root.Children.Add(hero);

            var lines = new Canvas { IsHitTestVisible = false, Opacity = 0.48 };
            for (int i = 0; i < 10; i++)
            {
                double x = 440 + i * 19;
                lines.Children.Add(new Line { X1 = x, Y1 = 57, X2 = x + 215, Y2 = 672,
                    Stroke = BrushOf(i % 2 == 0 ? "#3062ECF2" : "#24FF5BAC"), StrokeThickness = i % 4 == 0 ? 2 : 1 });
            }
            _root.Children.Add(lines);
        }

        private void BuildHeader()
        {
            var header = new Grid { Height = 68, VerticalAlignment = VerticalAlignment.Top, Background = Gradient("#DD151223", "#AA0B1020") };
            header.MouseLeftButtonDown += (sender, args) => { if (args.LeftButton == MouseButtonState.Pressed) DragMove(); };
            header.Children.Add(new Rectangle { Height = 1, VerticalAlignment = VerticalAlignment.Bottom, Fill = Gradient("#3EFF5BAC", "#3E62ECF2") });
            var brand = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(33, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            var name = Text("PROJECT IV", 32, Ink, "Bahnschrift");
            name.Effect = new DropShadowEffect { BlurRadius = 11, ShadowDepth = 0, Color = Colors.DeepPink, Opacity = 0.7 };
            brand.Children.Add(name);
            var version = new Border { BorderBrush = Pink, BorderThickness = new Thickness(1), Margin = new Thickness(21, 0, 0, 0),
                Padding = new Thickness(9, 3, 9, 3), VerticalAlignment = VerticalAlignment.Center, Child = Text(_package.Version, 13, Ink, "Consolas") };
            brand.Children.Add(version);
            header.Children.Add(brand);

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 32, 0) };
            var minimize = ButtonOf("—"); minimize.Click += delegate { WindowState = WindowState.Minimized; };
            var close = ButtonOf("×"); close.Click += delegate { Close(); };
            foreach (var button in new[] { _language, minimize, close })
            {
                button.MinWidth = 42; button.Height = 30; button.Margin = new Thickness(6, 0, 0, 0); buttons.Children.Add(button);
            }
            header.Children.Add(buttons);
            _root.Children.Add(header);
        }

        private void BuildPanel()
        {
            var panel = new Grid { Width = 658, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 94, 34, 86) };
            var border = new Border { Background = Gradient("#F40E1020", "#F6160F22", 90), BorderBrush = BrushOf("#4C67DCEB"),
                BorderThickness = new Thickness(1), Padding = new Thickness(23, 16, 23, 13) };
            border.Effect = new DropShadowEffect { BlurRadius = 27, ShadowDepth = 0, Opacity = .72 };
            var stack = new StackPanel();
            stack.Children.Add(_steps);
            _title.FontWeight = FontWeights.Bold;
            _title.Margin = new Thickness(0, 12, 0, 3);
            _subtitle.Margin = new Thickness(0, 0, 0, 13);
            stack.Children.Add(_title);
            stack.Children.Add(_subtitle);
            stack.Children.Add(_content);
            border.Child = stack;
            panel.Children.Add(border);
            panel.Children.Add(Corner("M 1,48 L 1,18 L 18,1 L 80,1", Cyan, false));
            panel.Children.Add(Corner("M 0,47 L 72,47 L 86,33 L 86,0", Pink, true));
            _root.Children.Add(panel);
        }

        private static WpfPath Corner(string geometry, Brush colour, bool bottom)
        {
            return new WpfPath { Data = Geometry.Parse(geometry), Stroke = colour, StrokeThickness = 2,
                HorizontalAlignment = bottom ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                VerticalAlignment = bottom ? VerticalAlignment.Bottom : VerticalAlignment.Top,
                IsHitTestVisible = false, Effect = new DropShadowEffect { ShadowDepth = 0, BlurRadius = 14, Color = bottom ? Colors.DeepPink : Colors.Cyan } };
        }

        private void BuildFooter()
        {
            var footer = new Grid { Height = 69, VerticalAlignment = VerticalAlignment.Bottom, Background = BrushOf("#EC080A14") };
            footer.Children.Add(new Rectangle { Height = 2, VerticalAlignment = VerticalAlignment.Top, Fill = Gradient("#FF62ECF2", "#FFFF5BAC") });
            var left = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(33, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            _wiki.Margin = new Thickness(0, 0, 15, 0);
            left.Children.Add(_wiki);
            _status.TextWrapping = TextWrapping.Wrap;
            _status.MaxWidth = 626;
            _status.VerticalAlignment = VerticalAlignment.Center;
            left.Children.Add(_status);
            footer.Children.Add(left);
            var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 34, 0), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            _primary.MinWidth = 168;
            foreach (var button in new[] { _secondary, _primary, _exit }) { button.Margin = new Thickness(8, 0, 0, 0); actions.Children.Add(button); }
            footer.Children.Add(actions);
            _root.Children.Add(footer);
        }

        internal void ChangeLanguage(int selection){
            if(_working)return;
            SetupLanguage.Selected=selection;
            _english=selection!=0;
            _message="";
            Render();
        }

        private void Render()
        {
            _heroCaption.Text = "XBOX SERIES X  //  DIRECT3D 12";
            _heroTitle.Text = T("GTA VI\nНА WINDOWS", "GTA VI\nON WINDOWS");
            _language.Content=SetupLanguage.Labels[SetupLanguage.Selected]+"  ▾";
            _language.MinWidth=145;
            AutomationProperties.SetName(_language,SetupLanguage.Labels[SetupLanguage.Selected]);
            _wiki.Content = "Wiki ↗";
            _exit.Content = _working ? T("ОТМЕНА", "CANCEL") : T("ВЫХОД", "EXIT");
            _exit.IsEnabled = !_applying;
            _language.IsEnabled = !_working;
            _secondary.Visibility = _result == null ? Visibility.Collapsed : Visibility.Visible;
            _secondary.Content = T("ПАПКА", "FOLDER");
            _status.Text = _message;
            // Detached cards still own their WPF controls. Detach the
            // reusable inputs before placing them on a new step or locale.
            foreach (var element in new FrameworkElement[] { _game, _destination, _gameStatus, _disk, _payloadStatus, _shortcut, _launch, _progress, _progressText, _progressDetail }) {
                var parent=element.Parent as Panel;
                if(parent!=null)parent.Children.Remove(element);
                var border=element.Parent as Border;
                if(border!=null)border.Child=null;
            }
            _content.Children.Clear();
            RenderSteps(_result != null ? 2 : _working ? 1 : 0);
            if (_result != null) RenderDone();
            else if (_working) RenderProgress();
            else RenderOptions();
        }

        private void RenderSteps(int active)
        {
            _steps.Children.Clear(); _steps.ColumnDefinitions.Clear();
            var labels = new[] { T("НАСТРОЙКА", "SETUP"), T("УСТАНОВКА", "INSTALL"), T("ГОТОВО", "DONE") };
            for (int i = 0; i < labels.Length; i++)
            {
                _steps.ColumnDefinitions.Add(new ColumnDefinition());
                var step = new StackPanel { Margin = new Thickness(0, 0, i == 2 ? 0 : 7, 0) };
                step.Children.Add(Text("0" + (i + 1) + "  " + labels[i], 11, i == active ? Ink : i < active ? Cyan : Muted, "Consolas"));
                step.Children.Add(new Rectangle { Height = 3, Margin = new Thickness(0, 4, 0, 0),
                    Fill = i == active ? Gradient("#62ECF2", "#FF5BAC") : BrushOf(i < active ? "#7862ECF2" : "#3F515870") });
                Grid.SetColumn(step, i); _steps.Children.Add(step);
            }
        }

        private void RenderOptions()
        {
            _title.Text = T("УСТАНОВКА PROJECT IV", "INSTALL PROJECT IV");
            _subtitle.Text = T("Выбери папку установки. Папку Xbox можно перетащить в окно.", "Choose an install folder. You can drop your Xbox folder onto this window.");
            var cards = new Grid();
            cards.ColumnDefinitions.Add(new ColumnDefinition()); cards.ColumnDefinitions.Add(new ColumnDefinition());
            cards.RowDefinitions.Add(new RowDefinition { Height = new GridLength(174) });
            cards.RowDefinitions.Add(new RowDefinition { Height = new GridLength(174) });
            _gameCard = MakeCard("01", T("ТВОЯ КОПИЯ ИГРЫ", "YOUR GAME COPY"), 0, 0, cards);
            _diskCard = MakeCard("02", T("КУДА УСТАНОВИТЬ", "WHERE TO INSTALL"), 1, 0, cards);
            _payloadCard = MakeCard("03", T("ПАКЕТ PROJECT IV", "PROJECT IV PACKAGE"), 0, 1, cards);
            var options = MakeCard("04", T("ПОСЛЕ УСТАНОВКИ", "AFTER SETUP"), 1, 1, cards);
            options.State(Cyan);
            AddPathRow(_gameCard, _game, PickGame, T("Папка Xbox Series", "Xbox Series folder"));
            AddPathRow(_diskCard, _destination, PickDestination, T("Папка установки", "Installation folder"));
            _gameCard.Body.Children.Add(_gameStatus);
            _diskCard.Body.Children.Add(_disk);
            _payloadCard.Body.Children.Add(_payloadStatus);
            var choices = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
            var offline = ButtonOf(T("ВЫБРАТЬ ZIP", "CHOOSE ZIP")); offline.Click += delegate { PickArchive(); };
            var online = ButtonOf(T("ИЗ СЕТИ", "ONLINE")); online.Margin = new Thickness(6, 0, 0, 0);
            online.Click += delegate { _archive = ""; _forceOnline = true; RefreshOptions(); };
            choices.Children.Add(offline); choices.Children.Add(online); _payloadCard.Body.Children.Add(choices);
            SetupCheck(_shortcut, T("Ярлык на рабочем столе", "Create a desktop shortcut"));
            SetupCheck(_launch, T("Открыть лаунчер", "Open the launcher"));
            options.Body.Children.Add(_shortcut); options.Body.Children.Add(_launch);
            _content.Children.Add(cards);
            var sourceHint = Text(T("Твоя рабочая папка игры — распакованный Xbox Series 1.0.2.1.",
                "Use the unpacked Xbox Series 1.0.2.1 folder as your game source."), 12, Muted, "Consolas");
            sourceHint.Margin = new Thickness(0, 9, 0, 0);
            _content.Children.Add(sourceHint);
            RefreshOptions();
        }

        private void AddPathRow(Card card, TextBox input, Action pick, string label)
        {
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 7), LastChildFill = true };
            var browse = ButtonOf(T("ВЫБРАТЬ", "BROWSE")); browse.Margin = new Thickness(6, 0, 0, 0);
            browse.MinWidth = 76; browse.Padding = new Thickness(7, 0, 7, 0); browse.Height = 29;
            browse.Click += delegate { pick(); }; DockPanel.SetDock(browse, Dock.Right); row.Children.Add(browse);
            AutomationProperties.SetName(input, label);
            row.Children.Add(input); card.Body.Children.Add(row);
        }

        private static void SetupCheck(CheckBox check, string text)
        {
            check.Content = text; check.Foreground = Ink; check.FontSize = 13; check.Margin = new Thickness(0, 2, 0, 6);
        }

        private void ValidateSoon(object sender, TextChangedEventArgs args) { _validate.Stop(); _validate.Start(); }

        private void RefreshOptions()
        {
            if (_working || _result != null || _diskCard == null) return;
            bool ready = true;
            bool online = _package.LocalArchive(_archive, _forceOnline).Length == 0;
            _primary.Content = T("УСТАНОВИТЬ", "INSTALL");
            _payloadCard.State(online ? Cyan : Ready);
            _payloadStatus.Text = online ? T("С GitHub · ", "From GitHub · ") + Bytes(_package.DownloadSize)
                : T("Офлайн ZIP · ", "Offline ZIP · ") + IOPath.GetFileName(_package.LocalArchive(_archive, _forceOnline));
            _payloadStatus.Text += Environment.NewLine + T("Проверка SHA-256 перед распаковкой.", "SHA-256 check before extraction.");
            try
            {
                var plan = _package.Inspect(_destination.Text, _english, online);
                _diskCard.State(Ready);
                _disk.Text = T("Нужно ", "Required ") + Bytes(plan.Required);
                if (plan.Available.HasValue) _disk.Text += T(" · свободно ", " · available ") + Bytes(plan.Available.Value);
                if (plan.Kind == InstallKind.Update)
                {
                    _primary.Content = T("ОБНОВИТЬ", "UPDATE");
                    _disk.Text += Environment.NewLine + T("Сейвы и настройки сохранятся.", "Saves and settings carry over.");
                }
            }
            catch (Exception error) { ready = false; _diskCard.State(Problem); _disk.Text = error.Message; }

            try
            {
                var folder = InstallPackage.GameFolder(_game.Text, _english, false);
                _gameCard.State(folder.Length == 0 ? Cyan : Ready);
                _gameStatus.Text = folder.Length == 0 ? T("Папку Xbox можно выбрать в лаунчере.", "You can select the Xbox folder in the launcher.")
                    : T("Папка Xbox Series найдена.", "Xbox Series folder found.");
            }
            catch (Exception error) { ready = false; _gameCard.State(Problem); _gameStatus.Text = error.Message; }
            _primary.IsEnabled = ready;
        }

        private string PickFolder(string label, string current)
        {
            using (var picker = new Forms.FolderBrowserDialog { Description = label })
            {
                if (Directory.Exists(current)) picker.SelectedPath = current;
                return picker.ShowDialog() == Forms.DialogResult.OK ? picker.SelectedPath : null;
            }
        }

        private void PickDestination()
        {
            var selected = PickFolder(T("Папка Project IV", "Project IV folder"), _destination.Text);
            if (selected == null) return;
            try { _package.Inspect(selected, _english); _destination.Text = selected; }
            catch (IOException) { _destination.Text = IOPath.Combine(selected, "Project IV"); }
        }

        private void PickGame()
        {
            var selected = PickFolder(T("Папка твоего Xbox Series билда", "Your Xbox Series build folder"), _game.Text);
            if (selected != null) ApplyDroppedOrPicked(selected);
        }

        private void PickArchive()
        {
            var picker = new Microsoft.Win32.OpenFileDialog { Filter = "Project IV ZIP|*.zip", CheckFileExists = true };
            if (picker.ShowDialog(this) == true) ApplyDroppedOrPicked(picker.FileName);
        }

        private void OnDragOver(object sender, DragEventArgs args)
        {
            args.Effects = !_working && _result == null && args.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            args.Handled = true;
        }

        private void OnDrop(object sender, DragEventArgs args)
        {
            var paths = args.Data.GetData(DataFormats.FileDrop) as string[];
            if (!_working && _result == null && paths != null && paths.Length == 1) ApplyDroppedOrPicked(paths[0]);
        }

        private void ApplyDroppedOrPicked(string selected)
        {
            if (File.Exists(selected) && IOPath.GetExtension(selected).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            {
                _archive = selected; _forceOnline = false;
            }
            else if (Directory.Exists(selected))
            {
                try { _game.Text = InstallPackage.GameFolder(selected, _english, true); }
                catch (IOException) { _game.Text = selected; }
            }
            RefreshOptions();
        }

        private async Task RunPrimaryAction()
        {
            if (_result != null) { OpenTarget(_result.Launcher); return; }
            if (_working) return;
            var destination = _destination.Text; var game = _game.Text; var archive = _archive; var online = _forceOnline;
            var shortcut = _shortcut.IsChecked == true; var launch = _launch.IsChecked == true;
            _working = true; _message = "";
            _cancellation = new CancellationTokenSource();
            Render();
            try
            {
                var progress = new Progress<InstallProgress>(ShowProgress);
                _result = await Task.Run(() => _package.Install(destination, game, _english, _cancellation.Token, progress, archive, online));
                _message = _result.SettingsWarning;
                if (shortcut)
                {
                    try { CreateShortcut(_result.Launcher); }
                    catch (Exception) { _message += T(" Не удалось создать ярлык.", " The desktop shortcut could not be created."); }
                }
            }
            catch (OperationCanceledException) { _message = T("Установка отменена. Скачанная часть останется для повтора.", "Canceled. A partial download can resume on the next attempt."); }
            catch (Exception error) { _message = error.Message; }
            finally
            {
                _cancellation.Dispose(); _working = _applying = false; Render();
            }
            if (_result != null && launch) OpenTarget(_result.Launcher);
        }

        private void RenderProgress()
        {
            _title.Text = T("УСТАНОВКА", "INSTALLATION");
            _subtitle.Text = _destination.Text;
            _progressText.Text = T("Подготовка пакета…", "Preparing the package…");
            _progressDetail.Text = "";
            _progress.IsIndeterminate = true;
            _progress.Margin = new Thickness(0, 17, 0, 12);
            _content.Children.Add(_progressText); _content.Children.Add(_progress); _content.Children.Add(_progressDetail);
            _primary.Content = T("УСТАНОВКА", "INSTALLING"); _primary.IsEnabled = false;
        }

        private void ShowProgress(InstallProgress progress)
        {
            if (!_working || _result != null) return;
            _progress.IsIndeterminate = progress.Phase == InstallPhase.Verify;
            _progress.Value = progress.Percent;
            switch (progress.Phase)
            {
                case InstallPhase.Download:
                    _progressText.Text = T("ЗАГРУЗКА С GITHUB", "DOWNLOADING FROM GITHUB") + "  //  " + progress.Percent + "%";
                    _progressDetail.Text = Bytes(progress.DoneBytes) + " / " + Bytes(progress.TotalBytes) + Environment.NewLine + progress.File;
                    break;
                case InstallPhase.Verify:
                    _progressText.Text = T("ПРОВЕРКА SHA-256", "SHA-256 VERIFICATION");
                    _progressDetail.Text = "";
                    break;
                case InstallPhase.Extract:
                    _progressText.Text = T("РАСПАКОВКА", "EXTRACTING") + "  //  " + progress.Percent + "%";
                    _progressDetail.Text = progress.File;
                    break;
                case InstallPhase.Apply:
                    _applying = true; _exit.IsEnabled = false;
                    _progressText.Text = T("ЗАВЕРШЕНИЕ УСТАНОВКИ", "FINISHING SETUP");
                    _progressDetail.Text = "";
                    break;
            }
        }

        private void Cancel() { if (!_applying && _cancellation != null) _cancellation.Cancel(); }

        private void RenderDone()
        {
            _title.Text = T("PROJECT IV ГОТОВ", "PROJECT IV IS READY");
            _subtitle.Text = _result.Destination;
            var detail = Text(T("В лаунчере можно выбрать папку игры, язык и управление.", "In the launcher, choose your game folder, language and input mode."), 15, Ink);
            _content.Children.Add(detail);
            if (_result.Backup.Length != 0)
            {
                var backup = ButtonOf(T("ПРЕДЫДУЩАЯ КОПИЯ", "PREVIOUS INSTALLATION"));
                backup.HorizontalAlignment = HorizontalAlignment.Left; backup.Margin = new Thickness(0, 15, 0, 0);
                backup.Click += delegate { OpenTarget(_result.Backup); }; _content.Children.Add(backup);
            }
            _primary.Content = T("ОТКРЫТЬ ЛАУНЧЕР", "OPEN LAUNCHER"); _primary.IsEnabled = true;
        }

        private string Bytes(long bytes)
        {
            return (bytes / (1024d * 1024d)).ToString("N1", CultureInfo.CurrentCulture) + T(" МиБ", " MiB");
        }

        private void OpenTarget(string path)
        {
            try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
            catch (Win32Exception error) { _status.Text = error.Message; }
        }

        private static void CreateShortcut(string launcher)
        {
            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            var path = IOPath.Combine(desktop, "Project IV.lnk");
            var shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
            object shortcut = null;
            try
            {
                dynamic windowsShell = shell;
                shortcut = windowsShell.CreateShortcut(path);
                dynamic properties = shortcut;
                if (File.Exists(path) && !String.Equals((string)properties.TargetPath, launcher, StringComparison.OrdinalIgnoreCase))
                {
                    Marshal.FinalReleaseComObject(shortcut); shortcut = null;
                    shortcut = windowsShell.CreateShortcut(IOPath.Combine(desktop, "Project IV (preview).lnk"));
                    properties = shortcut;
                }
                properties.TargetPath = launcher;
                properties.WorkingDirectory = IOPath.GetDirectoryName(launcher);
                properties.IconLocation = launcher + ",0";
                properties.Save();
            }
            finally
            {
                if (shortcut != null && Marshal.IsComObject(shortcut)) Marshal.FinalReleaseComObject(shortcut);
                Marshal.FinalReleaseComObject(shell);
            }
        }

        internal void RenderPreview(string path)
        {
            _root.Measure(new Size(1280, 720)); _root.Arrange(new Rect(0, 0, 1280, 720)); _root.UpdateLayout();
            var bitmap = new RenderTargetBitmap(1280, 720, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(_root);
            var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bitmap));
            using (var output = File.Create(path)) png.Save(output);
        }

        private static BitmapImage LoadImage(string resource)
        {
            using (var stream = InstallPackage.OpenResource(resource))
            {
                var image = new BitmapImage(); image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream; image.EndInit(); image.Freeze(); return image;
            }
        }

        private static Card MakeCard(string number, string title, int column, int row, Grid grid)
        {
            var card = new Card(number, title);
            card.Shell.Margin = new Thickness(column == 0 ? 0 : 5, row == 0 ? 0 : 5, column == 0 ? 5 : 0, row == 0 ? 5 : 0);
            Grid.SetRow(card.Shell, row); Grid.SetColumn(card.Shell, column); grid.Children.Add(card.Shell);
            return card;
        }

        private sealed class Card
        {
            internal readonly Border Shell = new Border { Background = BrushOf("#C70D1424"), BorderThickness = new Thickness(1), Padding = new Thickness(11, 9, 11, 8) };
            internal readonly StackPanel Body = new StackPanel();
            private readonly TextBlock _number;
            private readonly Ellipse _dot = new Ellipse { Width = 8, Height = 8, Margin = new Thickness(4, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };

            internal Card(string number, string title)
            {
                var header = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
                _number = Text(number, 19, Cyan, "Consolas"); _number.Margin = new Thickness(0, 0, 8, 0);
                DockPanel.SetDock(_number, Dock.Left); DockPanel.SetDock(_dot, Dock.Right);
                header.Children.Add(_number); header.Children.Add(_dot);
                var label = Text(title, 14, Ink, "Bahnschrift"); label.VerticalAlignment = VerticalAlignment.Center;
                label.FontWeight = FontWeights.SemiBold; header.Children.Add(label);
                Body.Children.Add(header); Shell.Child = Body; State(Cyan);
            }

            internal void State(Brush colour)
            {
                _number.Foreground = _dot.Fill = colour;
                Shell.BorderBrush = new SolidColorBrush(((SolidColorBrush)colour).Color) { Opacity = .49 };
                _dot.Effect = new DropShadowEffect { ShadowDepth = 0, BlurRadius = 10, Color = ((SolidColorBrush)colour).Color };
            }
        }

        private static TextBlock Text(string text, double size, Brush colour, string font = "Segoe UI")
        {
            return new TextBlock { Text = text, FontSize = size, Foreground = colour, FontFamily = new FontFamily(font), TextWrapping = TextWrapping.Wrap };
        }

        private static TextBox Input()
        {
            return new TextBox { Padding = new Thickness(5, 4, 5, 3), FontSize = 11, Foreground = Ink, CaretBrush = Ink,
                Background = BrushOf("#131628"), BorderBrush = BrushOf("#5772809C"), BorderThickness = new Thickness(1), VerticalContentAlignment = VerticalAlignment.Center };
        }

        private static Button ButtonOf(string caption, bool primary = false)
        {
            var button = new Button { Content = caption, Height = 36, MinWidth = 84, Padding = new Thickness(11, 0, 11, 0),
                FontFamily = new FontFamily("Bahnschrift"), FontWeight = FontWeights.SemiBold, FontSize = 13, Cursor = Cursors.Hand,
                Style = ButtonStyle(primary) };
            return button;
        }

        private static Style ButtonStyle(bool primary)
        {
            var style = new Style(typeof(Button));
            style.Setters.Add(new Setter(Control.ForegroundProperty, Ink));
            style.Setters.Add(new Setter(Control.BackgroundProperty, primary ? Gradient("#B52568", "#287CA5") : BrushOf("#A9142033")));
            style.Setters.Add(new Setter(Control.BorderBrushProperty, BrushOf(primary ? "#FF80D6" : "#8062B7E3")));
            style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
            var border = new FrameworkElementFactory(typeof(Border));
            foreach (var property in new[] { Border.BackgroundProperty, Border.BorderBrushProperty, Border.BorderThicknessProperty, Border.PaddingProperty })
                border.SetBinding(property, new System.Windows.Data.Binding(property.Name) { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            var content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            content.SetBinding(ContentPresenter.ContentProperty, new System.Windows.Data.Binding("Content") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            border.AppendChild(content);
            var template = new ControlTemplate(typeof(Button)) { VisualTree = border };
            var hover = new Trigger { Property = IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Control.BorderBrushProperty, Cyan));
            var pressed = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
            pressed.Setters.Add(new Setter(Control.BackgroundProperty, BrushOf("#46264B")));
            var disabled = new Trigger { Property = IsEnabledProperty, Value = false };
            disabled.Setters.Add(new Setter(OpacityProperty, .45));
            template.Triggers.Add(hover); template.Triggers.Add(pressed); template.Triggers.Add(disabled);
            style.Setters.Add(new Setter(Control.TemplateProperty, template));
            return style;
        }

        private static Style ProgressStyle()
        {
            var style = new Style(typeof(ProgressBar));
            var grid = new FrameworkElementFactory(typeof(Grid));
            var track = new FrameworkElementFactory(typeof(Border)); track.Name = "PART_Track";
            track.SetValue(Border.BackgroundProperty, BrushOf("#161D30"));
            track.SetValue(Border.BorderBrushProperty, Cyan); track.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            var indicator = new FrameworkElementFactory(typeof(Border)); indicator.Name = "PART_Indicator";
            indicator.SetValue(Border.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            indicator.SetValue(Border.BackgroundProperty, Gradient("#23C8D1", "#F25B9F"));
            indicator.SetValue(Border.MarginProperty, new Thickness(2));
            grid.AppendChild(track); grid.AppendChild(indicator);
            style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(ProgressBar)) { VisualTree = grid }));
            return style;
        }
    }
}
