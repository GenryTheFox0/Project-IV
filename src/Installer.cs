using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

internal static class Installer
{
    private const string LauncherFile = "Project IV.exe";

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length != 0)
        {
            if (args.Length != 2 || args[0] != "--extract") return 2;
            try { Extract(args[1]); return 0; }
            catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using (var window = new SetupWindow()) Application.Run(window);
        return 0;
    }

    internal static string Extract(string destination)
    {
        var target = Path.GetFullPath(destination.Trim()).TrimEnd(Path.DirectorySeparatorChar);
        if (Directory.Exists(target) || File.Exists(target))
            throw new IOException("Выбери новую папку для установки Project IV.");
        var parent = Path.GetDirectoryName(target);
        if (string.IsNullOrEmpty(parent)) throw new IOException("Укажи папку установки.");
        Directory.CreateDirectory(parent);
        var staging = Path.Combine(parent, ".project-iv-" + Guid.NewGuid().ToString("N"));
        var prefix = staging + Path.DirectorySeparatorChar;
        Directory.CreateDirectory(staging);
        try
        {
            using (var payload = Assembly.GetExecutingAssembly().GetManifestResourceStream("ProjectIV.Payload"))
            {
                if (payload == null) throw new InvalidDataException("Пакет Project IV повреждён.");
                using (var archive = new ZipArchive(payload, ZipArchiveMode.Read))
                {
                    foreach (var entry in archive.Entries)
                    {
                        var file = Path.GetFullPath(Path.Combine(staging, entry.FullName));
                        if (!file.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || entry.FullName.Contains(":"))
                            throw new InvalidDataException("Пакет содержит неправильный путь.");
                        if (entry.Name.Length == 0)
                        {
                            Directory.CreateDirectory(file);
                            continue;
                        }
                        Directory.CreateDirectory(Path.GetDirectoryName(file));
                        entry.ExtractToFile(file);
                    }
                }
            }
            if (!File.Exists(Path.Combine(staging, LauncherFile)) || !File.Exists(Path.Combine(staging, "Runtime", "victory.exe")))
                throw new InvalidDataException("В пакете отсутствует лаунчер или рантайм.");
            Directory.Move(staging, target);
            return Path.Combine(target, LauncherFile);
        }
        finally
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
        }
    }

    private sealed class SetupWindow : Form
    {
        private readonly TextBox _path = new TextBox();
        private readonly Label _status = new Label();
        private readonly Button _install = new Button();
        private readonly Button _browse = new Button();
        private string _launcher;
        private bool _working;

        internal SetupWindow()
        {
            Text = "Установка Project IV";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            ClientSize = new Size(584, 253);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 10);
            BackColor = Color.FromArgb(25, 16, 34);
            ForeColor = Color.FromArgb(253, 236, 248);

            var title = new Label { Text = "Project IV", Font = new Font(Font.FontFamily, 23, FontStyle.Bold), AutoSize = true, Location = new Point(24, 21) };
            var intro = new Label { Text = "Установи лаунчер и рантайм. Папку Xbox Series выберешь при запуске.", AutoSize = true, Location = new Point(26, 73) };
            var label = new Label { Text = "Папка установки", AutoSize = true, Location = new Point(26, 114) };
            _path.SetBounds(26, 138, 426, 29);
            var programs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs");
            _path.Text = Path.Combine(programs, "Project IV");
            _browse.Text = "Выбрать";
            _browse.SetBounds(464, 136, 94, 29);
            _browse.Click += Browse;
            _status.SetBounds(26, 177, 530, 24);
            _install.Text = "Установить";
            _install.SetBounds(426, 204, 132, 32);
            _install.Click += Install;
            Controls.AddRange(new Control[] { title, intro, label, _path, _browse, _status, _install });
            AcceptButton = _install;
            FormClosing += (sender, e) => { if (_working) e.Cancel = true; };
        }

        private void Browse(object sender, EventArgs args)
        {
            using (var picker = new FolderBrowserDialog { Description = "Куда установить Project IV" })
            {
                if (picker.ShowDialog(this) == DialogResult.OK)
                    _path.Text = Path.Combine(picker.SelectedPath, "Project IV");
            }
        }

        private async void Install(object sender, EventArgs args)
        {
            if (_launcher != null)
            {
                Process.Start(new ProcessStartInfo(_launcher) { UseShellExecute = true });
                Close();
                return;
            }
            var destination = _path.Text;
            _working = true;
            _path.Enabled = _browse.Enabled = _install.Enabled = false;
            _status.Text = "Распаковываю Project IV…";
            try
            {
                _launcher = await Task.Run(() => Extract(destination));
                _status.Text = "Готово. Укажи свою папку Xbox Series в лаунчере.";
                _install.Text = "Открыть лаунчер";
            }
            catch (Exception ex)
            {
                _status.Text = ex.Message;
                _path.Enabled = _browse.Enabled = true;
            }
            finally
            {
                _working = false;
                _install.Enabled = true;
            }
        }
    }
}
