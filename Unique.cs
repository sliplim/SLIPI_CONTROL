using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace SlipiControl;

public partial class MainViewModel
{
    public string Target { get; set; } = "";
    bool awake, eyes;
    DateTime nextBreak;
    readonly List<int> calmed = new();

    [DllImport("ntdll.dll")] static extern int NtSuspendProcess(nint process);
    [DllImport("ntdll.dll")] static extern int NtResumeProcess(nint process);
    [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint FindWindow(string name, string title);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint FindWindowEx(nint parent, nint after, string name, string title);
    [DllImport("user32.dll")] static extern nint SendMessage(nint hwnd, uint message, nint w, nint l);

    string Unique(string action) => action switch
    {
        "freeze" => Freeze(true),
        "thaw" => Freeze(false),
        "calm" => Calm(),
        "uncalm" => Uncalm(),
        "awake" => Awake(),
        "infowall" => InfoWallpaper(),
        "eyes" => ToggleEyes(),
        "usage" => Usage(),
        "icons" => DesktopIcons(),
        _ => null
    };

    string Freeze(bool stop)
    {
        string[] system = ["explorer", "dwm", "csrss", "wininit", "winlogon", "services", "lsass", "smss", "svchost", "fontdrvhost", "SLIPI_CONTROL"];
        var name = Target.Trim().Replace(".exe", "", StringComparison.OrdinalIgnoreCase);
        if (name.Length == 0 || system.Contains(name, StringComparer.OrdinalIgnoreCase)) return "Впишите имя обычной программы (не системной) в поле «Программа».";
        var count = 0;
        foreach (var p in Process.GetProcessesByName(name))
        {
            try
            {
                if (p.SessionId == 0) continue;
                var status = stop ? NtSuspendProcess(p.Handle) : NtResumeProcess(p.Handle);
                if (status == 0) count++;
            }
            catch (System.ComponentModel.Win32Exception) { }
        }
        return stop ? $"Заморожено процессов: {count}. Чтобы продолжить работу программы, нажмите «Разморозить»." : $"Разморожено процессов: {count}.";
    }

    string Calm()
    {
        foreach (var p in Process.GetProcesses())
        {
            try
            {
                if (p.SessionId == 0 || p.Id == Environment.ProcessId || p.ProcessName == game || p.ProcessName is "explorer" or "dwm") continue;
                if (p.WorkingSet64 < 200_000_000 || p.PriorityClass != ProcessPriorityClass.Normal) continue;
                p.PriorityClass = ProcessPriorityClass.BelowNormal;
                calmed.Add(p.Id);
            }
            catch { }
        }
        return $"Приоритет понижен у тяжёлых фоновых процессов: {calmed.Count}. «Вернуть приоритет» отменит это.";
    }

    string Uncalm()
    {
        foreach (var id in calmed)
            try { Process.GetProcessById(id).PriorityClass = ProcessPriorityClass.Normal; } catch { }
        calmed.Clear();
        return "Приоритеты возвращены.";
    }

    string Awake()
    {
        awake = !awake;
        SetThreadExecutionState(awake ? 0x80000003 : 0x80000000);
        return awake ? "Компьютер и экран не уснут, пока открыта программа." : "Обычный режим сна возвращён.";
    }

    string ToggleEyes()
    {
        eyes = !eyes;
        nextBreak = DateTime.Now.AddMinutes(20);
        return eyes ? "Каждые 20 минут напомню посмотреть вдаль на 20 секунд." : "Напоминания об отдыхе выключены.";
    }

    public bool EyeBreak()
    {
        if (!eyes || DateTime.Now < nextBreak) return false;
        nextBreak = DateTime.Now.AddMinutes(20);
        return true;
    }

    static string Usage() => "Сколько работала SLIPI CONTROL по дням:\n\n" + string.Join("\n",
        ReadData("usage.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries).GroupBy(l => l.Trim())
            .OrderByDescending(g => g.Key).Take(14).Select(g => $"{g.Key}: {g.Count() / 60} ч {g.Count() % 60} мин"));

    static string DesktopIcons()
    {
        var view = FindWindowEx(FindWindow("Progman", null), 0, "SHELLDLL_DefView", null);
        nint worker = 0;
        while (view == 0 && (worker = FindWindowEx(0, worker, "WorkerW", null)) != 0)
            view = FindWindowEx(worker, 0, "SHELLDLL_DefView", null);
        if (view == 0) return "Не удалось найти рабочий стол.";
        SendMessage(view, 0x111, 0x7402, 0);
        return "Значки рабочего стола переключены.";
    }

    string InfoWallpaper()
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(7, 8, 10), Color.FromRgb(22, 30, 58), 45), null, new Rect(0, 0, 1920, 1080));
            var text = new FormattedText($"SLIPI CONTROL\n\n{Hardware}", System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight, new Typeface("Segoe UI"), 24, Brushes.White, 1.0) { MaxTextWidth = 720 };
            dc.DrawText(text, new Point(1140, 90));
        }
        var bitmap = new RenderTargetBitmap(1920, 1080, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        var file = Path.Combine(App.DataDir, "info-wallpaper.png");
        using (var stream = File.Create(file)) png.Save(stream);
        File.WriteAllText(Data("wallpaper.bak"), WallpaperService.Get());
        WallpaperService.Set(file);
        return "Обои с характеристиками установлены. Вернуть прежние: «Персонализация» → «Вернуть прежние».";
    }
}
