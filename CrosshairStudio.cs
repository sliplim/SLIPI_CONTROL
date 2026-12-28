using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Interop;

namespace SlipiControl;

public sealed class CrosshairPreset
{
    public string Name { get; set; } = "Новый прицел";
    public string Kind { get; set; } = "RingCross";
    public string Color { get; set; } = "#FFFFFF";
    public double Size { get; set; } = 28;
    public double Thickness { get; set; } = 2;
    public override string ToString() => Name;
}

public partial class MainWindow
{
    Window crosshairWindow;
    List<CrosshairPreset> crosshairPresets = new();
    ListBox crosshairList;
    TabControl crosshairTabs;
    TextBox crosshairName, crosshairColor;
    ComboBox crosshairKind;
    Slider crosshairSize, crosshairThickness;
    TextBlock crosshairHint;
    Canvas crosshairPreview;

    string CrosshairFile => System.IO.Path.Combine(App.DataDir, "crosshairs.json");

    void LoadCrosshairs()
    {
        try
        {
            if (System.IO.File.Exists(CrosshairFile))
                crosshairPresets = JsonSerializer.Deserialize<List<CrosshairPreset>>(System.IO.File.ReadAllText(CrosshairFile)) ?? new();
        }
        catch { crosshairPresets = new(); }

        if (crosshairPresets.Count == 0)
        {
            crosshairPresets =
            [
                new() { Name = "Simple Ring + Cross", Kind = "RingCross", Color = "#FFFFFF", Size = 30, Thickness = 2.5 },
                new() { Name = "Simple Cross", Kind = "Cross", Color = "#FFFFFF", Size = 24, Thickness = 2 },
                new() { Name = "Dot", Kind = "Dot", Color = "#39FF14", Size = 12, Thickness = 3 },
                new() { Name = "Circle", Kind = "Circle", Color = "#FFFFFF", Size = 28, Thickness = 2 },
                new() { Name = "T-Shape", Kind = "TShape", Color = "#FFFFFF", Size = 28, Thickness = 2 },
                new() { Name = "Chevron", Kind = "Chevron", Color = "#FF4040", Size = 30, Thickness = 2.5 }
            ];
            SaveCrosshairs();
        }
    }

    void SaveCrosshairs() =>
        System.IO.File.WriteAllText(CrosshairFile, JsonSerializer.Serialize(crosshairPresets, new JsonSerializerOptions { WriteIndented = true }));

    TabItem CreateCrosshairPage()
    {
        LoadCrosshairs();

        var root = new DockPanel();
        var heading = new TextBlock { Text = "Библиотека прицелов", FontSize = 24, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 12) };
        DockPanel.SetDock(heading, Dock.Top);
        root.Children.Add(heading);

        crosshairTabs = new TabControl { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Brushes.White };
        root.Children.Add(crosshairTabs);

        var library = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        var actions = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        actions.Children.Add(Make("Новый прицел", () => NewCrosshair()));
        actions.Children.Add(Make("Редактировать", () => LoadSelectedCrosshair()));
        actions.Children.Add(Make("Применить / убрать", () => ToggleCrosshairOverlay()));
        DockPanel.SetDock(actions, Dock.Top);
        library.Children.Add(actions);

        crosshairHint = new TextBlock { Text = "Выбери прицел из библиотеки или создай собственный.", Opacity = 0.7, Margin = new Thickness(0, 8, 0, 0) };
        DockPanel.SetDock(crosshairHint, Dock.Bottom);
        library.Children.Add(crosshairHint);

        crosshairList = new ListBox
        {
            ItemsSource = crosshairPresets,
            SelectedIndex = 0,
            Background = new SolidColorBrush(Color.FromRgb(28, 25, 36)),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(8)
        };
        crosshairList.SelectionChanged += (_, _) => { if (crosshairList.SelectedItem is CrosshairPreset p) DrawPreview(p); };
        library.Children.Add(crosshairList);

        var editor = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        var previewCard = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(15, 17, 23)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(55, 51, 68)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(16),
            Margin = new Thickness(0, 0, 14, 0),
            Width = 430,
            Height = 360
        };
        crosshairPreview = new Canvas { Width = 300, Height = 300, Background = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        previewCard.Child = crosshairPreview;
        editor.Children.Add(previewCard);

        var props = new StackPanel { Width = 340 };
        props.Children.Add(Head("Параметры прицела"));
        props.Children.Add(new TextBlock { Text = "Название", Opacity = 0.7 });
        crosshairName = new TextBox { Margin = new Thickness(0, 4, 0, 10), Padding = new Thickness(8), Background = new SolidColorBrush(Color.FromRgb(39, 35, 47)), Foreground = Brushes.White, BorderThickness = new Thickness(0) };
        props.Children.Add(crosshairName);
        props.Children.Add(new TextBlock { Text = "Форма", Opacity = 0.7 });
        crosshairKind = new ComboBox { Margin = new Thickness(0, 4, 0, 10), Padding = new Thickness(6), ItemsSource = new[] { "RingCross", "Cross", "Circle", "Dot", "TShape", "Chevron" } };
        props.Children.Add(crosshairKind);
        props.Children.Add(new TextBlock { Text = "Цвет (HEX)", Opacity = 0.7 });
        crosshairColor = new TextBox { Margin = new Thickness(0, 4, 0, 10), Padding = new Thickness(8), Text = "#FFFFFF", Background = new SolidColorBrush(Color.FromRgb(39, 35, 47)), Foreground = Brushes.White, BorderThickness = new Thickness(0) };
        props.Children.Add(crosshairColor);
        props.Children.Add(new TextBlock { Text = "Размер", Opacity = 0.7 });
        crosshairSize = new Slider { Minimum = 8, Maximum = 64, Value = 30, Margin = new Thickness(0, 2, 0, 10) };
        props.Children.Add(crosshairSize);
        props.Children.Add(new TextBlock { Text = "Толщина", Opacity = 0.7 });
        crosshairThickness = new Slider { Minimum = 1, Maximum = 8, Value = 2, Margin = new Thickness(0, 2, 0, 10) };
        props.Children.Add(crosshairThickness);

        var buttons = new WrapPanel();
        buttons.Children.Add(Make("Предпросмотр", () => DrawPreview(ReadEditor())));
        buttons.Children.Add(Make("Сохранить", () => SaveEditor()));
        buttons.Children.Add(Make("Применить", () => { SaveEditor(); ToggleCrosshairOverlay(true); }));
        buttons.Children.Add(Make("Удалить", () => DeleteSelectedCrosshair()));
        props.Children.Add(buttons);
        editor.Children.Add(props);

        crosshairTabs.Items.Add(new TabItem { Header = "Библиотека", Content = library });
        crosshairTabs.Items.Add(new TabItem { Header = "Конструктор", Content = new ScrollViewer { Content = editor, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
        if (crosshairPresets.Count > 0) DrawPreview(crosshairPresets[0]);
        return new TabItem { Header = "Прицелы", Tag = "\uE7F4", Content = root };
    }

    CrosshairPreset ReadEditor()
    {
        var p = new CrosshairPreset
        {
            Name = string.IsNullOrWhiteSpace(crosshairName.Text) ? "Мой прицел" : crosshairName.Text.Trim(),
            Kind = crosshairKind.SelectedItem as string ?? "RingCross",
            Color = crosshairColor.Text.Trim(),
            Size = crosshairSize.Value,
            Thickness = crosshairThickness.Value
        };
        if (!TryBrush(p.Color, out _)) p.Color = "#FFFFFF";
        return p;
    }

    void DrawPreview(CrosshairPreset p)
    {
        if (crosshairPreview == null) return;
        crosshairName.Text = p.Name;
        crosshairKind.SelectedItem = p.Kind;
        crosshairColor.Text = p.Color;
        crosshairSize.Value = p.Size;
        crosshairThickness.Value = p.Thickness;
        RenderCrosshair(crosshairPreview, p, 150);
    }

    void RenderCrosshair(Canvas canvas, CrosshairPreset p, double center)
    {
        canvas.Children.Clear();
        if (!TryBrush(p.Color, out var brush)) brush = Brushes.White;
        double size = p.Size, t = p.Thickness, c = center;
        void Line(double x1, double y1, double x2, double y2)
        {
            canvas.Children.Add(new System.Windows.Shapes.Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = brush, StrokeThickness = t, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
        }
        void Ring(double radius)
        {
            canvas.Children.Add(new Ellipse { Width = radius * 2, Height = radius * 2, Stroke = brush, StrokeThickness = t, Fill = Brushes.Transparent, Margin = new Thickness(c - radius, c - radius, 0, 0) });
        }

        switch (p.Kind)
        {
            case "Dot":
                canvas.Children.Add(new Ellipse { Width = t * 2.4, Height = t * 2.4, Fill = brush, Margin = new Thickness(c - t * 1.2, c - t * 1.2, 0, 0) });
                break;
            case "Circle": Ring(size / 2); break;
            case "RingCross":
                Ring(size / 2);
                Line(c, c - size * .85, c, c - size * .58);
                Line(c, c + size * .58, c, c + size * .85);
                Line(c - size * .85, c, c - size * .58, c);
                Line(c + size * .58, c, c + size * .85, c);
                break;
            case "TShape":
                Line(c - size / 2, c - size / 2, c + size / 2, c - size / 2);
                Line(c, c - size / 2, c, c + size / 2);
                break;
            case "Chevron":
                Line(c - size / 2, c + size / 4, c, c - size / 3);
                Line(c, c - size / 3, c + size / 2, c + size / 4);
                break;
            default:
                Line(c, c - size / 2, c, c - size / 6);
                Line(c, c + size / 6, c, c + size / 2);
                Line(c - size / 2, c, c - size / 6, c);
                Line(c + size / 6, c, c + size / 2, c);
                break;
        }
    }

    static bool TryBrush(string hex, out Brush brush)
    {
        try { brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); return true; }
        catch { brush = Brushes.White; return false; }
    }

    void NewCrosshair()
    {
        var p = new CrosshairPreset { Name = "Мой прицел " + (crosshairPresets.Count + 1) };
        crosshairPresets.Add(p);
        crosshairList.Items.Refresh();
        crosshairList.SelectedItem = p;
        DrawPreview(p);
        if (Tabs.Items.Count > 0) { /* editor is the second inner tab */ }
        crosshairTabs.SelectedIndex = 1;
        crosshairHint.Text = "Новый прицел создан. Настрой его и нажми «Сохранить».";
    }

    void LoadSelectedCrosshair()
    {
        if (crosshairList.SelectedItem is not CrosshairPreset p) return;
        DrawPreview(p);
        if (crosshairList.Parent is DockPanel) { }
        crosshairTabs.SelectedIndex = 1;
        crosshairHint.Text = "Прицел загружен в конструктор.";
    }

    void SaveEditor()
    {
        var p = ReadEditor();
        if (crosshairList.SelectedItem is CrosshairPreset selected)
        {
            selected.Name = p.Name; selected.Kind = p.Kind; selected.Color = p.Color; selected.Size = p.Size; selected.Thickness = p.Thickness;
            crosshairList.Items.Refresh();
            crosshairList.SelectedItem = selected;
            SaveCrosshairs();
            DrawPreview(selected);
            crosshairHint.Text = "Прицел сохранён.";
        }
        else
        {
            crosshairPresets.Add(p);
            crosshairList.Items.Refresh();
            crosshairList.SelectedItem = p;
            SaveCrosshairs();
        }
    }

    void DeleteSelectedCrosshair()
    {
        if (crosshairList.SelectedItem is not CrosshairPreset p) return;
        if (MessageBox.Show($"Удалить прицел «{p.Name}»?", "SLIPI CONTROL", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        crosshairPresets.Remove(p);
        SaveCrosshairs();
        crosshairList.Items.Refresh();
        if (crosshairPresets.Count > 0) DrawPreview(crosshairPresets[0]);
        else crosshairPreview.Children.Clear();
        crosshairHint.Text = "Прицел удалён.";
    }

    void ToggleCrosshairOverlay(bool forceOn = false)
    {
        if (crosshairWindow != null && !forceOn)
        {
            crosshairWindow.Close();
            crosshairWindow = null;
            Status("Прицел выключен.");
            return;
        }
        if (crosshairWindow != null) { crosshairWindow.Close(); crosshairWindow = null; }
        var preset = crosshairList?.SelectedItem as CrosshairPreset ?? crosshairPresets.FirstOrDefault() ?? new CrosshairPreset();
        var canvas = new Canvas { Width = 80, Height = 80, Background = Brushes.Transparent };
        RenderCrosshair(canvas, preset, 40);
        var window = new Window
        {
            WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent,
            Topmost = true, ShowInTaskbar = false, ShowActivated = false,
            Width = 80, Height = 80, Content = canvas,
            Left = (SystemParameters.PrimaryScreenWidth - 80) / 2,
            Top = (SystemParameters.PrimaryScreenHeight - 80) / 2
        };
        window.SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(window).Handle;
            SetWindowLong(handle, -20, GetWindowLong(handle, -20) | 0x20 | 0x80000 | 0x8000000);
        };
        window.Closed += (_, _) => { if (crosshairWindow == window) crosshairWindow = null; };
        window.Show();
        crosshairWindow = window;
        Status("Прицел включён: " + preset.Name);
    }

    void AddDiagnosticTools()
    {
        var diagnostic = Tabs.Items.OfType<TabItem>().FirstOrDefault(t => (t.Header as string) == "Диагностика");
        if (diagnostic?.Content is not DockPanel outer) return;
        var inner = outer.Children.OfType<TabControl>().FirstOrDefault();
        var tools = inner?.Items.OfType<TabItem>().FirstOrDefault(t => (t.Header as string) == "Инструменты");
        if (tools?.Content is not DockPanel panel) return;
        var wrap = panel.Children.OfType<WrapPanel>().FirstOrDefault();
        if (wrap == null) return;
        wrap.Children.Add(Make("Проверка мыши и клавиатуры", Tester));
        wrap.Children.Add(Make("Что держит файл?", WhoHolds));
    }

}
