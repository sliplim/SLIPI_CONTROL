using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
namespace SlipiControl;

public class Tr : IValueConverter
{
    static string LangFile => Path.Combine(App.DataDir, "lang.txt");
    public static bool English { get; } = File.Exists(LangFile) && File.ReadAllText(LangFile) == "en";
    public static void Save(string lang) => File.WriteAllText(LangFile, lang);
    static readonly Dictionary<string, string> Words = new(StringComparer.Ordinal)
    {
        ["Обзор"]="Home", ["Игры"]="Games", ["Оптимизация"]="Optimize", ["Очистка"]="Cleanup", ["Диагностика"]="Diagnostics",
        ["Прицелы"]="Crosshairs", ["Библиотека"]="Library", ["Конструктор"]="Editor",
        ["Персонализация"]="Personalize", ["История"]="History", ["Запись"]="Capture", ["Настройки"]="Settings",
        ["Процессор"]="CPU", ["Память"]="Memory", ["Накопители"]="Storage", ["Видеокарта"]="GPU", ["Сеть"]="Network",
        ["Настройки Windows"]="Windows settings", ["Автозагрузка"]="Startup", ["Процессы"]="Processes", ["Задачи запуска"]="Startup tasks",
        ["Временные файлы"]="Temp files", ["Крупные файлы"]="Large files", ["Программы"]="Apps", ["Приложения Windows"]="Windows apps",
        ["Место и копии"]="Disk & backup", ["Мониторинг"]="Monitoring", ["Компьютер"]="Computer", ["Инструменты"]="Tools",
        ["Запустить  ›"]="Run  ›", ["Открыть  ›"]="Open  ›", ["Анализ  ›"]="Analyze  ›", ["Мой ПК  ›"]="My PC  ›", ["Закрыть"]="Close",
        ["Применить к отмеченным"]="Apply to selected", ["Обновить"]="Refresh", ["Завершить"]="End task", ["Удалить отмеченные"]="Delete selected",
        ["Найти временные файлы"]="Find temp files", ["Выбрать обои"]="Choose wallpaper", ["Применить обои"]="Apply wallpaper",
        ["Быстрое отключение"]="Quick toggles", ["Анализ нагрузки"]="Load analysis", ["С возвращением,"]="Welcome back,",
        ["Виджет FPS"]="FPS widget", ["Чёрный ящик"]="Black box", ["Дневник"]="Diary", ["Прогноз"]="Forecast"
    };
    public static string T(string text)
    {
        if (!English || text == null) return text;
        if (Words.TryGetValue(text, out var word)) return word;
        var split = text.IndexOf("  ", StringComparison.Ordinal);   // «значок  текст»
        return split > 0 && Words.TryGetValue(text[(split + 2)..], out var tail) ? text[..(split + 2)] + tail : text;
    }
    public object Convert(object value, Type type, object p, CultureInfo c) => T(value as string);
    public object ConvertBack(object value, Type type, object p, CultureInfo c) => value;
}

public partial class MainWindow
{
    [DllImport("user32.dll")] static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(nint hwnd, int id);

    static readonly (string Id, string Name, int Mods, int Key)[] Binds =
        [("record", "Запись экрана", 3, 0x52), ("widget", "Виджет FPS", 3, 0x46), ("cross", "Прицел", 3, 0x58),
         ("shot", "Скриншот", 3, 0x53), ("box", "Чёрный ящик", 3, 0x42)];
    object recorder;
    Window crosshair;
    TextBlock studioStatus;

    static string BindFile(string id) => Path.Combine(App.DataDir, $"bind-{id}.txt");
    static (int Mods, int Key) Bind(int i)
    {
        var file = BindFile(Binds[i].Id);
        var parts = File.Exists(file) ? File.ReadAllText(file).Split(',') : [];
        return parts.Length == 2 && int.TryParse(parts[0], out var m) && int.TryParse(parts[1], out var k) ? (m, k) : (Binds[i].Mods, Binds[i].Key);
    }
    static string Describe((int Mods, int Key) b) => ((b.Mods & 2) != 0 ? "Ctrl+" : "") + ((b.Mods & 1) != 0 ? "Alt+" : "")
        + ((b.Mods & 4) != 0 ? "Shift+" : "") + KeyInterop.KeyFromVirtualKey(b.Key);

    bool Register(int i)
    {
        var handle = new WindowInteropHelper(this).Handle;
        var (mods, key) = Bind(i);
        UnregisterHotKey(handle, i + 10);
        return RegisterHotKey(handle, i + 10, (uint)mods | 0x4000, (uint)key);
    }

    void Status(string text) { if (studioStatus != null) studioStatus.Text = text; }

    void Do(string id)
    {
        try
        {
            if (id == "record") Record();
            else if (id == "widget") ToggleWidget();
            else if (id == "cross") Crosshair();
            else if (id == "shot") Shot();
            else ((MainViewModel)DataContext).Hotkey();
        }
        catch (Exception e)
        {
            File.AppendAllText(Path.Combine(App.DataDir, "log.txt"), $"{DateTime.Now:s} {id}: {e}\n");
            Status("Не получилось: " + e.Message);
            if (id == "record" && MessageBox.Show("Запись не запустилась. Возможно, нужен Visual C++ Redistributable. Открыть его загрузку у Microsoft?",
                "SLIPI CONTROL", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                Process.Start(new ProcessStartInfo("https://aka.ms/vs/17/release/vc_redist.x64.exe") { UseShellExecute = true });
        }
    }

    static string RecordingFolderFile => Path.Combine(App.DataDir, "record-folder.txt");

    static string RecordingFolder()
    {
        var configured = File.Exists(RecordingFolderFile) ? File.ReadAllText(RecordingFolderFile).Trim() : "";
        var folder = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "SLIPI")
            : configured;
        Directory.CreateDirectory(folder);
        return folder;
    }

    static string MediaFile(Environment.SpecialFolder root, string extension)
    {
        var folder = Path.Combine(Environment.GetFolderPath(root), "SLIPI");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, $"SLIPI_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}{extension}");
    }

    static string RecordingFile() =>
        Path.Combine(RecordingFolder(), $"SLIPI_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.mp4");

    // Отдельные методы: если библиотека не загрузится, ошибку поймает Do.
    void Record()
    {
        if (recorder != null) { StopRecording(); return; }
        StartRecording(File.Exists(Path.Combine(App.DataDir, "mic.txt")));
    }

    void StartRecording(bool microphone)
    {
        var audioSources = new List<ScreenRecorderLib.AudioSourceBase>
        {
            ScreenRecorderLib.LoopbackAudioSource.Default
        };
        if (microphone)
            audioSources.Add(ScreenRecorderLib.CaptureAudioSource.Default);

        var options = new ScreenRecorderLib.RecorderOptions
        {
            AudioOptions = new ScreenRecorderLib.AudioOptions
            {
                IsAudioEnabled = true,
                AudioSources = audioSources
            }
        };
        var active = ScreenRecorderLib.Recorder.CreateRecorder(options);
        active.OnRecordingComplete += (sender, e) => Dispatcher.BeginInvoke(() => Status("Видео сохранено: " + e.FilePath));
        active.OnRecordingFailed += (sender, e) => Dispatcher.BeginInvoke(() => { recorder = null; Title = "SLIPI CONTROL"; Status("Ошибка записи: " + e.Error); });
        active.Record(RecordingFile());
        recorder = active;
        Title = "● SLIPI CONTROL";
        Status("Идёт запись. Нажмите бинд или кнопку ещё раз, чтобы остановить.");
        System.Media.SystemSounds.Asterisk.Play();
    }

    void StopRecording()
    {
        ((ScreenRecorderLib.Recorder)recorder).Stop();
        recorder = null;
        Title = "SLIPI CONTROL";
        System.Media.SystemSounds.Exclamation.Play();
    }

    void Shot()
    {
        var area = System.Windows.Forms.SystemInformation.VirtualScreen;
        using var bitmap = new System.Drawing.Bitmap(area.Width, area.Height);
        using (var graphics = System.Drawing.Graphics.FromImage(bitmap))
            graphics.CopyFromScreen(area.Left, area.Top, 0, 0, bitmap.Size);
        var file = MediaFile(Environment.SpecialFolder.MyPictures, ".png");
        bitmap.Save(file, System.Drawing.Imaging.ImageFormat.Png);
        System.Media.SystemSounds.Asterisk.Play();
        Status("Скриншот сохранён: " + file);
    }

    void Crosshair() => ToggleCrosshairOverlay();

    static void Tester()
    {
        var info = new TextBlock { Foreground = Brushes.White, Margin = new Thickness(20), TextWrapping = TextWrapping.Wrap,
            Text = "Нажимайте клавиши и кнопки мыши в этом окне." };
        var window = new Window { Title = "SLIPI CONTROL", Width = 460, Height = 260, Content = info, Focusable = true,
            Background = new SolidColorBrush(Color.FromRgb(18, 17, 22)), WindowStartupLocation = WindowStartupLocation.CenterScreen };
        var held = new HashSet<Key>();
        var clicks = new Dictionary<MouseButton, int>();
        var bounces = 0;
        window.KeyDown += (sender, e) => { held.Add(e.Key); info.Text = $"Нажаты: {string.Join(", ", held)}"; };
        window.KeyUp += (sender, e) => { held.Remove(e.Key); info.Text = $"Отпущена: {e.Key}\nЕщё удерживаются: {string.Join(", ", held)}"; };
        var last = new Dictionary<MouseButton, int>();
        window.MouseDown += (sender, e) =>
        {
            if (last.TryGetValue(e.ChangedButton, out var at) && e.Timestamp - at < 80) bounces++;
            last[e.ChangedButton] = e.Timestamp;
            clicks[e.ChangedButton] = clicks.GetValueOrDefault(e.ChangedButton) + 1;
            info.Text = string.Join("\n", clicks.Select(c => $"{c.Key}: {c.Value}")) + $"\nПодозрительно быстрых повторов (дребезг): {bounces}";
        };
        window.Show();
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct RmProcess
    {
        public int Pid; public System.Runtime.InteropServices.ComTypes.FILETIME Started;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string App;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string Service;
        public int Type; public uint State; public uint Session;
        [MarshalAs(UnmanagedType.Bool)] public bool Restartable;
    }
    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)] static extern int RmStartSession(out uint session, int flags, StringBuilder key);
    [DllImport("rstrtmgr.dll")] static extern int RmEndSession(uint session);
    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)] static extern int RmRegisterResources(uint session, uint files, string[] names, uint apps, nint appList, uint services, string[] serviceList);
    [DllImport("rstrtmgr.dll")] static extern int RmGetList(uint session, out uint needed, ref uint count, [In, Out] RmProcess[] list, out uint reasons);

    void WhoHolds()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Title = "Какой файл занят?" };
        if (dialog.ShowDialog() != true) return;
        if (RmStartSession(out var session, 0, new StringBuilder(64)) != 0) { Status("Windows не дала проверить файл."); return; }
        try
        {
            RmRegisterResources(session, 1, [dialog.FileName], 0, 0, 0, null);
            var list = new RmProcess[32];
            uint count = 32;
            var result = RmGetList(session, out _, ref count, list, out _);
            Status(result != 0 ? "Не удалось получить список." : count == 0 ? "Этот файл сейчас никто не держит."
                : "Файл держат:\n" + string.Join("\n", list.Take((int)count).Select(p => $"{p.App} (PID {p.Pid})")));
        }
        finally { RmEndSession(session); }
    }

    static Button Make(string text, Action run)
    {
        var button = new Button { Content = Tr.T(text), HorizontalAlignment = HorizontalAlignment.Left };
        button.Click += (sender, e) => run();
        return button;
    }
    static TextBlock Head(string text) => new() { Text = Tr.T(text), FontSize = 17, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 10, 0, 8), TextWrapping = TextWrapping.Wrap };
    static TabItem Page(string name, string glyph, StackPanel panel) => new()
        { Header = name, Tag = glyph, Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } };

    void InitStudio()
    {
        var capture = new StackPanel();
        capture.Children.Add(Head(Tr.English ? "Screen recording" : "Запись экрана со звуком"));
        capture.Children.Add(Make(Tr.English ? "Start / stop recording" : "Начать / остановить запись", () => Do("record")));
        var mic = new CheckBox { Content = Tr.English ? "Record microphone" : "Записывать микрофон", IsChecked = File.Exists(Path.Combine(App.DataDir, "mic.txt")) };
        mic.Click += (sender, e) => { var f = Path.Combine(App.DataDir, "mic.txt"); if (mic.IsChecked == true) File.WriteAllText(f, "1"); else File.Delete(f); };
        capture.Children.Add(mic);
        capture.Children.Add(Make(Tr.English ? "Screenshot" : "Скриншот", () => Do("shot")));

        capture.Children.Add(Head(Tr.English ? "Save location" : "Папка сохранения видео"));
        var folderText = new TextBox
        {
            Text = RecordingFolder(), Width = 430, MinWidth = 240,
            Padding = new Thickness(8, 6, 8, 6), Foreground = Brushes.White,
            Background = new SolidColorBrush(Color.FromRgb(39, 35, 47)),
            BorderThickness = new Thickness(0), IsReadOnly = true
        };
        capture.Children.Add(folderText);
        capture.Children.Add(Make(Tr.English ? "Choose folder" : "Выбрать папку", () =>
        {
            using var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = Tr.English ? "Choose a folder for recordings" : "Выберите папку для видеозаписей",
                SelectedPath = Directory.Exists(folderText.Text) ? folderText.Text : Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
                ShowNewFolderButton = true
            };
            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                Directory.CreateDirectory(dialog.SelectedPath);
                File.WriteAllText(RecordingFolderFile, dialog.SelectedPath);
                folderText.Text = dialog.SelectedPath;
                Status("Папка записи: " + dialog.SelectedPath);
            }
        }));
        studioStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) };
        capture.Children.Add(studioStatus);

        var settings = new StackPanel();
        settings.Children.Add(Head(Tr.English ? "Hotkeys: click a field and press a combination" : "Бинды: щёлкните по полю и нажмите сочетание"));
        for (var n = 0; n < Binds.Length; n++)
        {
            var i = n;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            var box = new TextBox { Text = Describe(Bind(i)), IsReadOnly = true, Width = 200, Padding = new Thickness(8, 5, 8, 5), Foreground = Brushes.White,
                Background = new SolidColorBrush(Color.FromRgb(39, 35, 47)), BorderThickness = new Thickness(0) };
            box.PreviewKeyDown += (sender, e) =>
            {
                var key = e.Key == Key.System ? e.SystemKey : e.Key;
                if (key is Key.Tab or Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin) return;
                e.Handled = true;
                var mods = (int)Keyboard.Modifiers;
                if (mods == 0 && (key < Key.F1 || key > Key.F11)) { box.Text = Tr.English ? "Add Ctrl or Alt" : "Добавьте Ctrl или Alt"; return; }
                File.WriteAllText(BindFile(Binds[i].Id), $"{mods},{KeyInterop.VirtualKeyFromKey(key)}");
                box.Text = Register(i) ? Describe(Bind(i)) : Tr.English ? "Already taken" : "Сочетание занято";
            };
            row.Children.Add(new TextBlock { Text = Tr.T(Binds[i].Name), Width = 180, VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(box);
            settings.Children.Add(row);
        }
        settings.Children.Add(Head("Язык / Language"));
        foreach (var (name, code) in new[] { ("Русский", "ru"), ("English", "en") })
            settings.Children.Add(Make(name, () =>
            {
                Tr.Save(code);
                if (MessageBox.Show("Перезапустить сейчас? / Restart now?", "SLIPI CONTROL", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
                Process.Start(new ProcessStartInfo(Environment.ProcessPath) { UseShellExecute = true });
                Close();
            }));
        settings.Children.Add(Head(Tr.English ? "Updates" : "Обновление"));
        settings.Children.Add(Make(Tr.English ? "Check for updates" : "Проверить обновление",
            async () => await ((MainViewModel)DataContext).CheckUpdate(true)));

        Tabs.Items.Add(Page("Запись", "\uE714", capture));
        Tabs.Items.Add(CreateCrosshairPage());
        Tabs.Items.Add(Page("Настройки", "\uE713", settings));
        AddDiagnosticTools();
        Loaded += (sender, e) => { if (Tr.English) Translate(this); };
        Closing += (sender, e) => { if (recorder != null) StopRecording(); };
        SourceInitialized += (sender, e) =>
        {
            for (var i = 0; i < Binds.Length; i++) Register(i);
            HwndSource.FromHwnd(new WindowInteropHelper(this).Handle).AddHook((nint h, int message, nint w, nint l, ref bool handled) =>
            {
                var i = (int)w - 10;
                if (message == 0x0312 && i >= 0 && i < Binds.Length) Do(Binds[i].Id);
                return 0;
            });
        };
    }

    static void Translate(object node)
    {
        if (node is TextBlock text && !BindingOperations.IsDataBound(text, TextBlock.TextProperty) && Tr.T(text.Text) != text.Text) text.Text = Tr.T(text.Text);
        if (node is Button { Content: string label } button) button.Content = Tr.T(label);
        if (node is TabItem { Header: string header, Parent: TabControl { Name: not "Tabs" } } tab) tab.Header = Tr.T(header);
        if (node is DependencyObject parent)
            foreach (var child in LogicalTreeHelper.GetChildren(parent)) Translate(child);
    }
}
