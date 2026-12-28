using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SlipiControl;

// Вкладка «Прицелы»: связывает библиотеку, конструктор и оверлей с главным окном.
public partial class MainWindow
{
    CrosshairManager crosshairs;
    CrosshairLibraryView crosshairLibrary;
    CrosshairEditor crosshairEditor;
    readonly Grid crosshairHost = new();

    TabItem CreateCrosshairPage()
    {
        crosshairs = new CrosshairManager();
        crosshairLibrary = new CrosshairLibraryView(crosshairs, OpenCrosshairEditor, CrosshairHotkeyField);
        crosshairHost.Children.Add(crosshairLibrary);
        Closing += (_, e) => { if (crosshairEditor != null && !crosshairEditor.CanLeave()) e.Cancel = true; };
        Closed += (_, _) => crosshairs.Overlay.Hide();
        return new TabItem { Header = "Прицелы", Tag = "\uE7F4", Content = crosshairHost };
    }

    void OpenCrosshairEditor(CrosshairDoc doc)
    {
        crosshairEditor = new CrosshairEditor(crosshairs, doc, () =>
        {
            crosshairHost.Children.Clear();
            crosshairEditor = null;
            crosshairLibrary.Reload();
            crosshairHost.Children.Add(crosshairLibrary);
            Ui.FadeIn(crosshairLibrary);
        });
        crosshairHost.Children.Clear();
        crosshairHost.Children.Add(crosshairEditor);
    }

    // та же клавиша, что и в «Настройках»
    FrameworkElement CrosshairHotkeyField()
    {
        const int index = 2;
        var box = Ui.Input(Describe(Bind(index)));
        box.IsReadOnly = true;
        box.ToolTip = Ui.L("Щёлкните и нажмите сочетание", "Click and press a combination");
        box.PreviewKeyDown += (_, e) =>
        {
            var key = e.Key == System.Windows.Input.Key.System ? e.SystemKey : e.Key;
            if (key is System.Windows.Input.Key.Tab or System.Windows.Input.Key.LeftCtrl or System.Windows.Input.Key.RightCtrl
                or System.Windows.Input.Key.LeftAlt or System.Windows.Input.Key.RightAlt or System.Windows.Input.Key.LeftShift
                or System.Windows.Input.Key.RightShift or System.Windows.Input.Key.LWin) return;
            e.Handled = true;
            var mods = (int)System.Windows.Input.Keyboard.Modifiers;
            if (mods == 0 && (key < System.Windows.Input.Key.F1 || key > System.Windows.Input.Key.F11))
            {
                box.Text = Ui.L("Добавьте Ctrl или Alt", "Add Ctrl or Alt");
                return;
            }
            System.IO.File.WriteAllText(BindFile(Binds[index].Id), $"{mods},{System.Windows.Input.KeyInterop.VirtualKeyFromKey(key)}");
            box.Text = Register(index) ? Describe(Bind(index)) : Ui.L("Сочетание занято", "Already taken");
        };
        return box;
    }

    void ToggleCrosshairOverlay()
    {
        if (crosshairs.Overlay.IsOn)
        {
            crosshairs.Overlay.Hide();
            Status("Прицел выключен.");
        }
        else if (crosshairs.Active is { } doc)
        {
            crosshairs.Apply(doc);
            Status("Прицел включён: " + doc.Name);
        }
        crosshairLibrary.RefreshState();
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
