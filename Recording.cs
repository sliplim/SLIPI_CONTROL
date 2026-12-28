using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace SlipiControl;

public partial class MainWindow
{
    static string L(string ru, string en) => Tr.English ? en : ru;
    static Brush Hex(string c) => (Brush)new BrushConverter().ConvertFromString(c);
    static TextBlock Muted(string text) => new() { Text = text, Opacity = 0.55, TextWrapping = TextWrapping.Wrap };
    static Border CardOf(UIElement child) => new() { Style = (Style)Application.Current.FindResource("Card"), Child = child };
    static string ShotFolderFile => Path.Combine(App.DataDir, "shot-folder.txt");
    static string ShotFolder()
    {
        var saved = File.Exists(ShotFolderFile) ? File.ReadAllText(ShotFolderFile).Trim() : "";
        var fallback = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "SLIPI");
        try { return Directory.CreateDirectory(saved == "" ? fallback : saved).FullName; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return Directory.CreateDirectory(fallback).FullName; }   // диск отключён или нет доступа
    }

    Border FolderCard(string title, string description, Func<string> current, string setting)
    {
        var path = Muted(current());
        var choose = Make(L("Выбрать папку", "Choose folder"), () =>
        {
            using var dialog = new System.Windows.Forms.FolderBrowserDialog { Description = Tr.T(description), SelectedPath = current() };
            if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
            File.WriteAllText(setting, dialog.SelectedPath);
            path.Text = current();
            WatchCaptures();
        });
        var open = Make(L("Открыть папку", "Open folder"), () => Explore($"\"{current()}\""));
        choose.Margin = open.Margin = new Thickness(8, 0, 0, 0);
        var row = new DockPanel();
        DockPanel.SetDock(choose, Dock.Right);
        DockPanel.SetDock(open, Dock.Right);
        row.Children.Add(choose);
        row.Children.Add(open);
        var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        info.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold });
        info.Children.Add(path);
        row.Children.Add(info);
        return CardOf(row);
    }

    readonly UniformGrid recent = new() { Columns = 3 };
    readonly Border recentEmpty = new() { Padding = new Thickness(0, 26, 0, 26) };
    readonly List<FileSystemWatcher> watchers = [];
    DispatcherTimer reload;
    Button recordButton;

    TabItem CreateRecordingPage()
    {
        var page = new StackPanel();
        page.Children.Add(new TextBlock { Text = L("Запись", "Capture"), FontSize = 24, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 12) });

        var hero = new StackPanel();
        hero.Children.Add(new TextBlock { Text = L("Запись экрана и скриншоты", "Screen recording and screenshots"), FontSize = 17, FontWeight = FontWeights.SemiBold });
        var hint = Muted("");
        hint.Margin = new Thickness(0, 4, 0, 14);
        hero.Children.Add(hint);
        var actions = new WrapPanel();
        recordButton = Make("", () => Do("record"));
        recordButton.Background = (Brush)FindResource("Accent");
        var shot = Make(L("Скриншот", "Screenshot"), () => Do("shot"));
        var micFile = Path.Combine(App.DataDir, "mic.txt");
        var mic = new CheckBox { Content = L("Записывать микрофон", "Record microphone"), IsChecked = File.Exists(micFile), Margin = new Thickness(8, 0, 0, 10), VerticalAlignment = VerticalAlignment.Center };
        mic.Click += (_, _) => { if (mic.IsChecked == true) File.WriteAllText(micFile, "1"); else File.Delete(micFile); };
        foreach (var item in new UIElement[] { recordButton, shot, mic }) actions.Children.Add(item);
        hero.Children.Add(actions);
        studioStatus = Muted("");
        hero.Children.Add(studioStatus);
        page.Children.Add(CardOf(hero));

        var latest = new StackPanel();
        latest.Children.Add(new TextBlock { Text = L("Последние записи", "Recent captures"), FontSize = 17, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 12) });
        var empty = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        empty.Children.Add(new TextBlock { Text = "\uE714", FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 34, Foreground = (Brush)FindResource("Accent"), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10) });
        empty.Children.Add(Muted(L("Пока пусто. Сделайте скриншот или запишите видео.", "Nothing here yet. Take a screenshot or record a video.")));
        recentEmpty.Child = empty;
        latest.Children.Add(recent);
        latest.Children.Add(recentEmpty);
        page.Children.Add(CardOf(latest));

        page.Children.Add(FolderCard(L("Папка видео", "Video folder"), L("Выберите папку для видеозаписей", "Choose a folder for recordings"), RecordingFolder, RecordingFolderFile));
        page.Children.Add(FolderCard(L("Папка скриншотов", "Screenshot folder"), L("Выберите папку для скриншотов", "Choose a folder for screenshots"), ShotFolder, ShotFolderFile));

        reload = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
        reload.Tick += (_, _) => { reload.Stop(); if (recorder == null && IsVisible) LoadRecent(); };
        var tab = Page("Запись", "\uE714", page);
        ((ScrollViewer)tab.Content).Loaded += (_, _) =>
        {
            hint.Text = L("Клавиши — запись: ", "Keys — record: ") + Describe(Bind(0)) + L(", скриншот: ", ", screenshot: ") + Describe(Bind(3));
            WatchCaptures();
        };
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible) { if (watchers.Count > 0) LoadRecent(); return; }
            recent.Children.Clear();
            Dispatcher.BeginInvoke(() => GC.Collect(2, GCCollectionMode.Aggressive, true, true), DispatcherPriority.ApplicationIdle);
        };
        UpdateRecordButton();
        return tab;
    }

    void UpdateRecordButton()
    {
        if (recordButton != null) recordButton.Content = recorder == null ? L("●  Начать запись", "●  Start recording") : L("■  Остановить запись", "■  Stop recording");
    }

    static void Explore(string args) => Process.Start(new ProcessStartInfo("explorer.exe", args) { UseShellExecute = true });

    void WatchCaptures()
    {
        watchers.ForEach(w => w.Dispose());
        watchers.Clear();
        foreach (var path in new[] { RecordingFolder(), ShotFolder() }.Distinct())
        {
            var watcher = new FileSystemWatcher(path) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.Size | NotifyFilters.LastWrite };
            void Changed(object s, FileSystemEventArgs e) => Dispatcher.BeginInvoke(() => { reload.Stop(); reload.Start(); });
            watcher.Created += Changed;
            watcher.Changed += Changed;
            watcher.Deleted += Changed;
            watcher.Renamed += (s, e) => Changed(s, e);
            watcher.EnableRaisingEvents = true;
            watchers.Add(watcher);
        }
        LoadRecent();
    }

    void LoadRecent()
    {
        var files = new[] { RecordingFolder(), ShotFolder() }.Distinct().Where(Directory.Exists)
            .SelectMany(p => new DirectoryInfo(p).EnumerateFiles())
            .Where(f => f.Extension.ToLowerInvariant() is ".mp4" or ".png" or ".jpg")
            .OrderByDescending(f => f.LastWriteTime).Take(3).ToList();
        recent.Children.Clear();
        recentEmpty.Visibility = files.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var file in files)
        {
            var video = file.Extension.Equals(".mp4", StringComparison.OrdinalIgnoreCase);
            var icon = new TextBlock { Text = video ? "\uE768" : "\uE91B", FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 24, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var preview = new Border { Height = 120, CornerRadius = new CornerRadius(8), Background = Hex("#121116"), Child = icon };
            var body = new StackPanel();
            body.Children.Add(preview);
            body.Children.Add(new TextBlock { Text = file.Name, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 8, 0, 2) });
            body.Children.Add(Muted((video ? L("Видео, ", "Video, ") : L("Скриншот, ", "Screenshot, ")) + file.CreationTime.ToString("dd.MM.yyyy HH:mm")));
            var card = new Button { Content = body, ToolTip = L("Показать в папке", "Show in folder"), Margin = new Thickness(0, 0, 8, 0), HorizontalContentAlignment = HorizontalAlignment.Stretch };
            card.Click += (_, _) => Explore($"/select,\"{file.FullName}\"");
            card.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)) { FillBehavior = FillBehavior.Stop });
            recent.Children.Add(card);
            // Эскиз берём у Проводника: кадр для видео, картинка для скриншота.
            var thread = new Thread(() =>
            {
                var image = Thumbnail(file.FullName);
                if (image != null) Dispatcher.BeginInvoke(() =>
                {
                    preview.Background = new ImageBrush(image) { Stretch = Stretch.UniformToFill };
                    if (!video) preview.Child = null;
                });
            }) { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }
    }

    [StructLayout(LayoutKind.Sequential)] struct ThumbSize { public int Width, Height; }
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(ThumbSize size, int flags, out nint bitmap); }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string path, nint context, in Guid id, out IShellItemImageFactory item);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(nint handle);

    static BitmapSource Thumbnail(string path)
    {
        try
        {
            if (SHCreateItemFromParsingName(path, 0, typeof(IShellItemImageFactory).GUID, out var item) != 0) return null;
            if (item.GetImage(new ThumbSize { Width = 320, Height = 180 }, 0, out var handle) != 0) return null;
            try
            {
                var image = Imaging.CreateBitmapSourceFromHBitmap(handle, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                image.Freeze();
                return image;
            }
            finally { DeleteObject(handle); }
        }
        catch { return null; }   // файл ещё пишется или нет кодека: остаётся значок
    }

    // ── Бинды: одна клавиша ──
    readonly List<Action> hotkeyLabels = [];

    void RegisterAll() => hotkeysPaused = false;
    void UnregisterAll() => hotkeysPaused = true;
    static void SaveBind(int i, int key) { File.WriteAllText(BindFile(Binds[i].Id), $"0,{key}"); bindCache[i] = (0, key); }

    static bool Forbidden(Key k) => k is Key.Tab or Key.Enter or Key.Space or Key.CapsLock or Key.NumLock or Key.Scroll or Key.LWin or Key.RWin or Key.Apps
        or Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.F12 or Key.PrintScreen
        or Key.Sleep or Key.ImeProcessed or Key.DeadCharProcessed or Key.None;

    FrameworkElement HotkeyField(int index)
    {
        var box = new Button { MinWidth = 160, Margin = new Thickness(0) };
        var note = Muted("");
        var capturing = false;
        void Show() => box.Content = Describe(Bind(index));
        void End() { if (!capturing) return; capturing = false; Show(); RegisterAll(); }
        hotkeyLabels.Add(Show);
        Show();
        box.Click += (_, _) =>
        {
            capturing = true;
            UnregisterAll();
            box.Focus();
            box.Content = L("Нажмите клавишу…", "Press a key…");
            note.Text = L("Esc — отмена, Delete — сброс", "Esc to cancel, Delete to clear");
        };
        box.LostKeyboardFocus += (_, _) => End();
        box.PreviewKeyDown += (_, e) =>
        {
            if (!capturing) return;
            e.Handled = true;
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.Escape) { note.Text = ""; End(); return; }
            if (Forbidden(key)) { note.Text = L("Эту клавишу назначить нельзя", "This key can’t be assigned"); return; }
            var code = key is Key.Delete or Key.Back ? 0 : KeyInterop.VirtualKeyFromKey(key);
            var previous = Bind(index).Key;
            var other = code == 0 ? -1 : Enumerable.Range(0, Binds.Length).FirstOrDefault(j => j != index && Bind(j).Key == code, -1);
            SaveBind(index, code);
            if (code != 0 && !Register(index))
            {
                SaveBind(index, previous);
                note.Text = L("Клавиша занята другой программой", "Key is taken by another app");
            }
            else
            {
                if (other >= 0) SaveBind(other, 0);
                note.Text = other < 0 ? "" : L("Клавиша снята с действия: ", "Key removed from: ") + Tr.T(Binds[other].Name);
            }
            End();
            hotkeyLabels.ForEach(update => update());
        };
        var clear = Make("✕", () => { SaveBind(index, 0); note.Text = ""; RegisterAll(); hotkeyLabels.ForEach(update => update()); });
        clear.ToolTip = L("Сбросить", "Clear");
        clear.Margin = new Thickness(8, 0, 0, 0);
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(box);
        row.Children.Add(clear);
        var panel = new StackPanel();
        panel.Children.Add(row);
        panel.Children.Add(note);
        return panel;
    }
}
