using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace SlipiControl;

public partial class MainWindow
{
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IThumbFactory { [PreserveSig] int GetImage(ThumbSize size, int flags, out nint bitmap); }
    [StructLayout(LayoutKind.Sequential)] struct ThumbSize { public int Width, Height; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string path, nint context, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IThumbFactory factory);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(nint handle);

    static BitmapSource Thumbnail(string path)
    {
        try
        {
            var iid = typeof(IThumbFactory).GUID;
            SHCreateItemFromParsingName(path, 0, ref iid, out var factory);
            if (factory.GetImage(new ThumbSize { Width = 480, Height = 270 }, 0, out var handle) != 0) return null;
            var image = Imaging.CreateBitmapSourceFromHBitmap(handle, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            image.Freeze();
            DeleteObject(handle);
            return image;
        }
        catch { return null; }
    }

    // ── общие элементы ──
    static TextBlock Glyph(string glyph, double size) => new() { Text = glyph, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = size,
        Foreground = Hex("#A78BFA"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

    Border Section(params UIElement[] children)
    {
        var stack = new StackPanel();
        foreach (var child in children) stack.Children.Add(child);
        return new Border { Style = (Style)FindResource("Card"), Child = stack };
    }

    Border Empty(string glyph, string title, string hint)
    {
        var heading = Text(title, 16); heading.HorizontalAlignment = HorizontalAlignment.Center; heading.Margin = new Thickness(0, 10, 0, 4);
        var body = new TextBlock { Text = hint, Opacity = 0.6, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center };
        return Section(Glyph(glyph, 34), heading, body);
    }

    static Button Accent(string text, Action run)
    {
        var button = Make(text, run);
        button.Background = Hex("#7C3AED");
        return button;
    }

    static void Appear(UIElement element) => element.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));

    void Choice(StackPanel panel, string title, string setting, string fallback, IEnumerable<(string Label, string Value)> options)
    {
        panel.Children.Add(new TextBlock { Text = title, Margin = new Thickness(0, 8, 0, 4), Opacity = 0.6 });
        var chips = new ListBox { ItemsPanel = (ItemsPanelTemplate)FindResource("Wrap") };
        ScrollViewer.SetHorizontalScrollBarVisibility(chips, ScrollBarVisibility.Disabled);
        foreach (var (label, value) in options)
            chips.Items.Add(new ListBoxItem { Content = label, Tag = value, IsSelected = ReadSetting(setting, fallback) == value });
        chips.SelectionChanged += (sender, e) =>
        {
            e.Handled = true;
            if (chips.SelectedItem is not ListBoxItem item) return;
            File.WriteAllText(ClipFile(setting), (string)item.Tag);
            if (setting == "length") replayTimer.Interval = TimeSpan.FromSeconds(ReplayLength);
        };
        panel.Children.Add(chips);
    }

    // ── галерея ──
    WrapPanel clipCards;
    int clipLoad;

    static string ClipFolder => Path.GetDirectoryName(RecordingFile());

    async Task RefreshClips()
    {
        var load = ++clipLoad;
        clipCards.Children.Clear();
        clipCards.Children.Add(new TextBlock { Text = L("Загружаем клипы…", "Loading clips…"), Opacity = 0.6, Margin = new Thickness(4) });
        try
        {
            var folder = ClipFolder;
            var files = Directory.Exists(folder)
                ? new DirectoryInfo(folder).GetFiles("*.mp4").OrderByDescending(f => f.LastWriteTime).Take(30).ToList() : [];
            var images = await OnSta(() => files.Select(f => Thumbnail(f.FullName)).ToList());
            if (load != clipLoad) return;
            clipCards.Children.Clear();
            if (files.Count == 0)
            {
                var empty = Empty("\uE714", L("Клипов пока нет", "No clips yet"), L("Включите повтор или начните запись на вкладке «Запись».", "Turn replay on or record in the Capture tab."));
                empty.Width = 440;
                clipCards.Children.Add(empty);
            }
            for (var i = 0; i < files.Count; i++) clipCards.Children.Add(ClipCard(files[i], images[i]));
            Appear(clipCards);
        }
        catch (Exception e)
        {
            if (load != clipLoad) return;
            clipCards.Children.Clear();
            clipCards.Children.Add(Empty("\uE783", L("Не удалось открыть папку клипов", "Could not open the clips folder"), e.Message));
        }
    }

    Border ClipCard(FileInfo file, BitmapSource image)
    {
        void Open(string path) => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        var preview = new Border { Height = 124, CornerRadius = new CornerRadius(10), Background = Hex("#121116"), Child = Glyph("\uE768", 28) };
        if (image != null) preview.Background = new ImageBrush(image) { Stretch = Stretch.UniformToFill };
        var name = Text(Path.GetFileNameWithoutExtension(file.Name), 12); name.Margin = new Thickness(0, 8, 0, 2);
        var row = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        void AddAction(string glyph, string tip, Action run)
        {
            var button = new Button { Content = glyph, FontFamily = new FontFamily("Segoe MDL2 Assets"), ToolTip = tip, Margin = new Thickness(0, 0, 4, 0) };
            button.Click += (sender, e) => { e.Handled = true; try { run(); } catch (Exception x) { ClipStatus(x.Message); } };
            row.Children.Add(button);
        }
        AddAction("\uE768", L("Смотреть", "Play"), () => Open(file.FullName));
        AddAction("\uE8C6", L("Обрезать или сжать", "Trim or compress"), () => EditDialog(file.FullName));
        AddAction("\uE838", L("Показать в папке", "Show in folder"), () => Process.Start("explorer.exe", $"/select,\"{file.FullName}\""));
        AddAction("\uE74D", L("В корзину", "To Recycle Bin"), () =>
        {
            Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(file.FullName, Microsoft.VisualBasic.FileIO.UIOption.AllDialogs,
                Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin, Microsoft.VisualBasic.FileIO.UICancelOption.DoNothing);
            _ = RefreshClips();
        });
        var box = new StackPanel();
        box.Children.Add(preview);
        box.Children.Add(name);
        box.Children.Add(Text($"{file.LastWriteTime:g}  ·  {file.Length / 1048576.0:0.#} MB", 11, 0.55));
        box.Children.Add(row);
        return Tile(box, 220, () => Open(file.FullName));
    }

    void EditDialog(string source)
    {
        var panel = new StackPanel();
        var from = Input("0", 70); var to = Input("15", 70); var size = Input("10", 70);
        var row = new WrapPanel();
        foreach (var (label, box) in new[] { (L("С секунды  ", "From  "), from), (L("по  ", "to  "), to), (L("Сжать до, МБ  ", "Target, MB  "), size) })
        { row.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center }); row.Children.Add(box); }
        panel.Children.Add(row);
        var window = Dialog(Path.GetFileName(source), 260, panel);
        async Task Run(bool compress)
        {
            double.TryParse(from.Text, out var a); double.TryParse(to.Text, out var b); double.TryParse(size.Text, out var mb);
            window.Close();
            try { await EditClip(source, a, b, compress ? Math.Max(1, mb) : 0); await RefreshClips(); }
            catch (Exception e) { ClipStatus(e.Message); }
        }
        var actions = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
        actions.Children.Add(Accent(L("Обрезать", "Trim"), () => _ = Run(false)));
        actions.Children.Add(Make(L("Сжать", "Compress"), () => _ = Run(true)));
        panel.Children.Add(actions);
        window.ShowDialog();
    }

    void InitClips()
    {
        var panel = new StackPanel();
        replayTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(ReplayLength) };
        replayTimer.Tick += async (sender, e) =>
        {
            if (replayBusy || replay == null) return;
            replayBusy = true;
            try { await Rotate(); }
            catch (Exception x) { ClipStatus(x.Message); }
            replayBusy = false;
        };

        replayBox = new CheckBox { Style = (Style)FindResource("Switch"), Content = L("Мгновенный повтор", "Instant replay"), FontSize = 16 };
        replayBox.Click += async (sender, e) => await SetReplay(replayBox.IsChecked == true);
        var options = new StackPanel();
        Choice(options, L("Длина", "Length"), "length", "30", [("15 s", "15"), ("30 s", "30"), ("60 s", "60"), ("120 s", "120")]);
        clipStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Opacity = 0.7 };
        async Task Save() { await SaveReplay(); await RefreshClips(); }
        panel.Children.Add(Section(replayBox, options, Accent(L("Сохранить повтор", "Save replay"), () => _ = Save()), clipStatus));

        var quality = new StackPanel();
        Choice(quality, "FPS", "fps", "60", [("30", "30"), ("60", "60")]);
        Choice(quality, L("Качество", "Quality"), "mbit", "12", [(L("Низкое", "Low"), "6"), (L("Среднее", "Medium"), "12"), (L("Высокое", "High"), "24")]);
        try
        {
            var system = (L("По умолчанию", "Default"), "");
            Choice(quality, L("Звук системы", "System audio"), "speaker", "", new[] { system }.Concat(ScreenRecorderLib.Recorder.GetSystemAudioLoopbackDevices().Select(d => (d.FriendlyName, d.DeviceName))).ToList());
            Choice(quality, L("Микрофон", "Microphone"), "micdevice", "", new[] { system }.Concat(ScreenRecorderLib.Recorder.GetSystemAudioCaptureDevices().Select(d => (d.FriendlyName, d.DeviceName))).ToList());
        }
        catch (Exception e) { quality.Children.Add(new TextBlock { Text = e.Message, TextWrapping = TextWrapping.Wrap }); }
        var settings = Section(quality);
        settings.Visibility = Visibility.Collapsed;

        var bar = new WrapPanel { Margin = new Thickness(0, 6, 0, 4) };
        var title = Head(L("Мои клипы", "My clips")); title.Margin = new Thickness(0, 4, 16, 8);
        bar.Children.Add(title);
        bar.Children.Add(Make(L("Обновить", "Refresh"), () => _ = RefreshClips()));
        bar.Children.Add(Make(L("Открыть папку", "Open folder"), () =>
        {
            Directory.CreateDirectory(ClipFolder);
            Process.Start(new ProcessStartInfo(ClipFolder) { UseShellExecute = true });
        }));
        bar.Children.Add(Make(L("Качество и звук", "Quality and audio"), () =>
        {
            settings.Visibility = settings.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
            Appear(settings);
        }));
        panel.Children.Add(bar);
        panel.Children.Add(settings);
        clipCards = new WrapPanel();
        panel.Children.Add(clipCards);

        var checking = false;
        var watch = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        watch.Tick += async (sender, e) =>
        {
            if (checking) return;
            checking = true;
            try { await CheckProfiles(); }
            catch (Exception x) { ClipStatus(x.Message); }
            checking = false;
        };
        watch.Start();
        var page = Page(L("Клипы", "Clips"), "\uE8B2", panel);
        Tabs.Items.Add(page);
        Tabs.SelectionChanged += (sender, e) => { if (e.Source == Tabs && Tabs.SelectedItem == page) _ = RefreshClips(); };
    }
}
