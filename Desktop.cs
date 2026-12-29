using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using W = System.Windows;
using C = System.Windows.Controls;
using M = System.Windows.Media;
using Reg = Microsoft.Win32.Registry;
namespace SlipiControl;

class DesktopCfg
{
    public int Style { get; set; }
    public string Color { get; set; } = "#14102A";
    public double Alpha { get; set; } = 0.6;
    public bool AutoHide { get; set; }
    public bool Center { get; set; } = true;
    public bool Seconds { get; set; }
    public bool TaskView { get; set; } = true;
    public bool Dark { get; set; } = true;
    public bool Glass { get; set; } = true;
    public int Edge { get; set; } = -1;
    public DesktopCfg Copy() => (DesktopCfg)MemberwiseClone();
}

class DesktopPage : C.DockPanel
{
    const string Adv = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    const string Per = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    static string Saved => System.IO.Path.Combine(App.DataDir, "desktop.json");
    static string L(string ru, string en) => Tr.English ? en : ru;
    static object Res(string key) => W.Application.Current.FindResource(key);
    static M.Color Parse(string hex) => (M.Color)M.ColorConverter.ConvertFromString(hex);

    DesktopCfg applied, draft, previous;
    readonly C.Border preview = new() { Height = 150, CornerRadius = new(16), Margin = new(0, 0, 0, 10), ClipToBounds = true, Background = new M.LinearGradientBrush(Parse("#3B1D6E"), Parse("#0B0914"), 35) };
    readonly C.WrapPanel options = new();
    readonly C.TextBlock status = new() { TextWrapping = W.TextWrapping.Wrap };
    readonly W.Threading.DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1) };

    public DesktopPage()
    {
        applied = ReadSystem();
        try
        {
            if (File.Exists(Saved) && JsonSerializer.Deserialize<DesktopCfg>(File.ReadAllText(Saved)) is { } s)
                (applied.Style, applied.Color, applied.Alpha, applied.Edge) = (s.Style, s.Color, s.Alpha, s.Edge);
        }
        catch (Exception ex) { status.Text = ex.Message; }
        draft = applied.Copy();
        previous = applied.Copy();
        var actions = new C.WrapPanel();
        actions.Children.Add(Btn(L("Применить", "Apply"), Apply));
        actions.Children.Add(Btn(L("Отменить", "Cancel"), () => Use(applied)));
        actions.Children.Add(Btn(L("Сбросить", "Reset"), () => Use(new DesktopCfg())));
        actions.Children.Add(Btn(L("Вернуть предыдущую", "Restore previous"), () => { Use(previous); Apply(); }));
        actions.Children.Add(Btn(L("Сохранить тему", "Save theme"), Export));
        actions.Children.Add(Btn(L("Загрузить тему", "Load theme"), Import));
        var title = new C.TextBlock { Text = L("Персонализация рабочего стола", "Desktop personalization"), FontSize = 24, FontWeight = W.FontWeights.SemiBold, TextWrapping = W.TextWrapping.Wrap, Margin = new(0, 0, 0, 12) };
        foreach (var top in new W.FrameworkElement[] { title, preview, actions }) { SetDock(top, C.Dock.Top); Children.Add(top); }
        SetDock(status, C.Dock.Bottom);
        Children.Add(status);
        Children.Add(new C.ScrollViewer { Content = options, VerticalScrollBarVisibility = C.ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = C.ScrollBarVisibility.Disabled });
        timer.Tick += (_, _) => Paint();
        timer.IsEnabled = applied.Style != 0;
        Build();
        if (applied.Edge >= 0) Dispatcher.BeginInvoke(new Action(() => ShowPanel(applied.Edge)));
    }

    SidePanel panel;

    void ShowPanel(int edge)
    {
        panel?.Close();
        panel = edge < 0 ? null : new SidePanel(edge, draft.Color, draft.Alpha);
        panel?.Show();
        applied.Edge = draft.Edge = edge;
        File.WriteAllText(Saved, JsonSerializer.Serialize(applied));
    }

    void Use(DesktopCfg cfg) { draft = cfg.Copy(); Build(); }

    C.Button Btn(string text, Action run)
    {
        var b = new C.Button { Content = text };
        b.Click += (_, _) => { try { run(); } catch (Exception ex) { status.Text = ex.Message; } };
        return b;
    }

    C.StackPanel Card(string title)
    {
        var panel = new C.StackPanel();
        panel.Children.Add(new C.TextBlock { Text = title, FontSize = 16, FontWeight = W.FontWeights.SemiBold, Margin = new(0, 0, 0, 10) });
        options.Children.Add(new C.Border { Style = (W.Style)Res("Card"), Width = 340, Margin = new(0, 0, 12, 12), Child = panel });
        return panel;
    }

    void Switch(C.Panel panel, string text, bool value, Action<bool> set)
    {
        var box = new C.CheckBox { Content = text, IsChecked = value, Style = (W.Style)Res("Switch") };
        box.Click += (_, _) => { set(box.IsChecked == true); Preview(); };
        panel.Children.Add(box);
    }

    void Build()
    {
        options.Children.Clear();
        var bar = Card(L("Панель задач", "Taskbar"));
        var styles = new C.WrapPanel();
        string[] names = { L("Обычная", "Default"), L("Сплошная", "Solid"), L("Прозрачная", "Clear"), "Blur", "Acrylic" };
        for (var i = 0; i < names.Length; i++)
        {
            var mode = i;
            styles.Children.Add(Btn(names[i], () => { draft.Style = mode; Preview(); }));
        }
        bar.Children.Add(styles);
        var colors = new C.WrapPanel();
        foreach (var hex in new[] { "#14102A", "#6D28D9", "#000000", "#2E3440", "#E11D74", "#0EA5E9" })
        {
            var swatch = Btn("    ", () => { draft.Color = hex; Preview(); });
            swatch.Background = new M.SolidColorBrush(Parse(hex));
            colors.Children.Add(swatch);
        }
        bar.Children.Add(colors);
        bar.Children.Add(new C.TextBlock { Text = L("Непрозрачность", "Opacity") });
        var alpha = new C.Slider { Minimum = 0.05, Maximum = 1, Value = draft.Alpha };
        alpha.ValueChanged += (_, e) => { draft.Alpha = e.NewValue; Preview(); };
        bar.Children.Add(alpha);
        bar.Children.Add(new C.TextBlock { Text = L("Стиль и цвет рассчитаны на Windows 10. В Windows 11 они могут не действовать.", "Style and color target Windows 10. They may have no effect on Windows 11."), FontSize = 11, Opacity = 0.6, TextWrapping = W.TextWrapping.Wrap });
        Switch(bar, L("Автоскрытие", "Auto-hide"), draft.AutoHide, v => draft.AutoHide = v);
        Switch(bar, L("Значки по центру (Win 11)", "Centered icons (Win 11)"), draft.Center, v => draft.Center = v);
        Switch(bar, L("Секунды на часах", "Clock seconds"), draft.Seconds, v => draft.Seconds = v);
        Switch(bar, L("Кнопка «Представление задач»", "Task View button"), draft.TaskView, v => draft.TaskView = v);

        var look = Card(L("Оформление и рабочий стол", "Appearance and desktop"));
        Switch(look, L("Тёмная тема Windows", "Windows dark theme"), draft.Dark, v => draft.Dark = v);
        Switch(look, L("Эффекты прозрачности", "Transparency effects"), draft.Glass, v => draft.Glass = v);
        look.Children.Add(Btn(L("Сменить обои…", "Change wallpaper…"), Wallpaper));
        look.Children.Add(Btn(L("Скрыть или показать значки", "Hide or show icons"), ToggleIcons));

        var own = Card(L("Своя панель SLIPI", "SLIPI panel"));
        var edges = new C.WrapPanel();
        string[] places = { L("Сверху", "Top"), L("Снизу", "Bottom"), L("Слева", "Left"), L("Справа", "Right"), L("Выключить", "Off") };
        for (var i = 0; i < places.Length; i++)
        {
            var edge = i < 4 ? i : -1;
            edges.Children.Add(Btn(places[i], () => ShowPanel(edge)));
        }
        own.Children.Add(edges);

        var themes = Card(L("Готовые темы", "Presets"));
        var list = new C.WrapPanel();
        foreach (var (name, style, hex, a, dark) in new[] { ("Hyprland Dark", 4, "#14102A", 0.55, true), ("Neon Purple", 4, "#6D28D9", 0.5, true), ("AMOLED Black", 1, "#000000", 1.0, true), ("Nord", 4, "#2E3440", 0.75, true), ("Glassmorphism", 3, "#FFFFFF", 0.2, false), ("Windows Modern", 0, "#14102A", 0.6, true) })
            list.Children.Add(Btn(name, () => { (draft.Style, draft.Color, draft.Alpha, draft.Dark) = (style, hex, a, dark); Build(); }));
        themes.Children.Add(list);
        Preview();
    }

    void Preview()
    {
        var c = draft;
        var color = Parse(c.Style == 0 ? (c.Dark ? "#202020" : "#EEEEEE") : c.Color);
        if (c.Style > 1) color.A = (byte)(c.Alpha * 255);
        var icons = new C.StackPanel { Orientation = C.Orientation.Horizontal, HorizontalAlignment = c.Center ? W.HorizontalAlignment.Center : W.HorizontalAlignment.Left, VerticalAlignment = W.VerticalAlignment.Center };
        for (var i = 0; i < (c.TaskView ? 6 : 5); i++)
            icons.Children.Add(new C.Border { Width = 16, Height = 16, Margin = new(4, 0, 4, 0), CornerRadius = new(4), Background = M.Brushes.MediumPurple });
        var bar = new C.Grid { Height = c.AutoHide ? 3 : 30, VerticalAlignment = W.VerticalAlignment.Bottom, Background = new M.SolidColorBrush(color) };
        bar.Children.Add(icons);
        bar.Children.Add(new C.TextBlock { Text = DateTime.Now.ToString(c.Seconds ? "HH:mm:ss" : "HH:mm"), Foreground = c.Style == 0 && !c.Dark ? M.Brushes.Black : M.Brushes.White, HorizontalAlignment = W.HorizontalAlignment.Right, VerticalAlignment = W.VerticalAlignment.Center, Margin = new(0, 0, 10, 0) });
        var root = new C.Grid();
        root.Children.Add(new C.Border { Width = 210, Height = 80, CornerRadius = new(10), Margin = new(0, 0, 0, 20), BorderThickness = new(1), BorderBrush = M.Brushes.MediumPurple, Opacity = c.Glass ? 0.8 : 1, Background = c.Dark ? M.Brushes.Black : M.Brushes.White });
        root.Children.Add(bar);
        preview.Child = root;
    }

    static bool Flag(string key, string name, int def) => Reg.GetValue(key, name, def) is int v ? v != 0 : def != 0;

    static DesktopCfg ReadSystem()
    {
        var bar = new AppBar { Size = Marshal.SizeOf<AppBar>() };
        return new()
        {
            AutoHide = (SHAppBarMessage(4, ref bar) & 1) != 0, Center = Flag(Adv, "TaskbarAl", 1),
            Seconds = Flag(Adv, "ShowSecondsInSystemClock", 0), TaskView = Flag(Adv, "ShowTaskViewButton", 1),
            Dark = !Flag(Per, "SystemUsesLightTheme", 0), Glass = Flag(Per, "EnableTransparency", 1)
        };
    }

    void Apply()
    {
        try
        {
            previous = applied.Copy();
            var c = applied = draft.Copy();
            Reg.SetValue(Adv, "TaskbarAl", c.Center ? 1 : 0);
            Reg.SetValue(Adv, "ShowSecondsInSystemClock", c.Seconds ? 1 : 0);
            Reg.SetValue(Adv, "ShowTaskViewButton", c.TaskView ? 1 : 0);
            Reg.SetValue(Per, "SystemUsesLightTheme", c.Dark ? 0 : 1);
            Reg.SetValue(Per, "AppsUseLightTheme", c.Dark ? 0 : 1);
            Reg.SetValue(Per, "EnableTransparency", c.Glass ? 1 : 0);
            var bar = new AppBar { Size = Marshal.SizeOf<AppBar>(), Window = FindWindow("Shell_TrayWnd", null), Param = c.AutoHide ? 1 : 2 };
            SHAppBarMessage(10, ref bar);
            foreach (var what in new[] { "TraySettings", "ImmersiveColorSet" })
                SendMessageTimeout(0xffff, 0x1A, 0, what, 2, 500, out _);
            Paint();
            timer.IsEnabled = c.Style != 0;
            File.WriteAllText(Saved, JsonSerializer.Serialize(c));
            status.Text = L("Применено.", "Applied.");
        }
        catch (Exception ex) { status.Text = ex.Message; }
    }

    void Paint()
    {
        var col = Parse(applied.Color);
        var policy = new Accent { State = applied.Style, Flags = 2, Color = ((uint)(byte)(applied.Alpha * 255) << 24) | (uint)(col.B << 16 | col.G << 8 | col.R) };
        var size = Marshal.SizeOf<Accent>();
        var ptr = Marshal.AllocHGlobal(size);
        Marshal.StructureToPtr(policy, ptr, false);
        var data = new Composition { Attribute = 19, Data = ptr, Size = size };
        foreach (var cls in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" })
            for (nint h = 0; (h = FindWindowEx(0, h, cls, null)) != 0;)
                SetWindowCompositionAttribute(h, ref data);
        Marshal.FreeHGlobal(ptr);
    }

    void Export()
    {
        var pick = new Microsoft.Win32.SaveFileDialog { Filter = "Theme|*.json", FileName = "theme.json" };
        if (pick.ShowDialog() == true) File.WriteAllText(pick.FileName, JsonSerializer.Serialize(draft));
    }

    void Import()
    {
        var pick = new Microsoft.Win32.OpenFileDialog { Filter = "Theme|*.json" };
        if (pick.ShowDialog() == true) Use(JsonSerializer.Deserialize<DesktopCfg>(File.ReadAllText(pick.FileName)));
    }

    void Wallpaper()
    {
        var pick = new Microsoft.Win32.OpenFileDialog { Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp" };
        if (pick.ShowDialog() == true) SystemParametersInfo(20, 0, pick.FileName, 3);
    }

    static void ToggleIcons()
    {
        var view = FindWindowEx(FindWindow("Progman", null), 0, "SHELLDLL_DefView", null);
        for (nint w = 0; view == 0 && (w = FindWindowEx(0, w, "WorkerW", null)) != 0;)
            view = FindWindowEx(w, 0, "SHELLDLL_DefView", null);
        SendMessage(view, 0x111, 0x7402, 0);
    }

    [StructLayout(LayoutKind.Sequential)] struct AppBar { public int Size; public nint Window; public uint Callback, Edge; public int Left, Top, Right, Bottom; public nint Param; }
    [StructLayout(LayoutKind.Sequential)] struct Accent { public int State, Flags; public uint Color; public int Animation; }
    [StructLayout(LayoutKind.Sequential)] struct Composition { public int Attribute; public nint Data; public int Size; }
    [DllImport("shell32.dll")] static extern nint SHAppBarMessage(uint msg, ref AppBar data);
    [DllImport("user32.dll")] static extern int SetWindowCompositionAttribute(nint hwnd, ref Composition data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint FindWindow(string cls, string name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint FindWindowEx(nint parent, nint after, string cls, string name);
    [DllImport("user32.dll")] static extern nint SendMessage(nint hwnd, uint msg, nint w, nint l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint SendMessageTimeout(nint hwnd, uint msg, nint w, string l, uint flags, uint timeout, out nint result);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SystemParametersInfo(uint action, uint param, string value, uint flags);
}
