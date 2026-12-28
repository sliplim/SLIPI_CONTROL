using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
namespace SlipiControl;

public class Command(Action run) : ICommand
{
    public event EventHandler CanExecuteChanged { add { } remove { } }
    public bool CanExecute(object p) => true;
    public void Execute(object p) => run();
}

public partial class MainViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler PropertyChanged;
    void Notify(params string[] names)
    {
        foreach (var n in names) PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
    }

    public string Hardware { get; } = SystemService.Hardware();
    public string CpuText { get; private set; }
    public string RamText { get; private set; }
    public List<DiskRow> Disks { get; private set; }
    public string Summary { get; private set; }
    public string Health { get; private set; }
    public string Status { get; private set; }
    public string Preview { get; private set; }
    public ObservableCollection<double> CpuHistory { get; } = new(new double[60]);
    public ObservableCollection<double> RamHistory { get; } = new(new double[60]);
    public List<TempFile> Files { get; private set; } = new();
    public List<StartupItem> Startup { get; } = StartupService.Load();
    public ICommand Scan { get; }
    public ICommand Clean { get; }
    public ICommand Pick { get; }
    public ICommand Apply { get; }
    public ICommand Undo { get; }
    public ICommand Theme { get; }

    long idle, total, rx, tx;

    static bool Ask(string text) => MessageBox.Show(text, "SLIPI CONTROL",
        MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;

    void Say(string text) { Status = text; Notify(nameof(Status)); }

    public MainViewModel()
    {
        var backup = Path.Combine(App.DataDir, "wallpaper.bak");

        Scan = new Command(async () =>
        {
            Say("Поиск…");
            Files = await Task.Run(() => CleanupService.Scan());
            Notify(nameof(Files));
            Say($"Найдено файлов старше суток: {Files.Count}, {Files.Sum(f => f.Size) / 1048576.0:0} МБ");
        });
        Clean = new Command(async () =>
        {
            var chosen = Files.Where(f => f.Selected).ToList();
            if (chosen.Count == 0 || !Ask($"Удалить файлов: {chosen.Count}? Восстановить их будет нельзя.")) return;
            var deleted = await Task.Run(() => CleanupService.Delete(chosen));
            Files = new();
            Notify(nameof(Files));
            Log($"очистка: удалено файлов {deleted}");
            Say($"Удалено {deleted} из {chosen.Count}. Занятые и недоступные файлы пропущены.");
        });
        Pick = new Command(() =>
        {
            var dialog = new OpenFileDialog { Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp" };
            if (dialog.ShowDialog() != true) return;
            Preview = dialog.FileName;
            Notify(nameof(Preview));
        });
        Apply = new Command(() =>
        {
            if (Preview == null) { Say("Сначала выберите изображение."); return; }
            if (!Ask("Установить выбранные обои?")) return;
            File.WriteAllText(backup, WallpaperService.Get());
            Say(WallpaperService.Set(Preview) ? "Обои установлены." : "Windows не приняла это изображение.");
        });
        Undo = new Command(() =>
        {
            if (!File.Exists(backup)) { Say("Сохранённых прежних обоев нет."); return; }
            Say(WallpaperService.Set(File.ReadAllText(backup)) ? "Прежние обои восстановлены." : "Не удалось восстановить обои.");
        });
        Theme = new Command(async () =>
        {
            var light = await Task.Run(() => ThemeService.Toggle());
            Say(light ? "Включена светлая тема Windows." : "Включена тёмная тема Windows.");
        });

        InitExtras();
        (idle, total) = SystemService.CpuTimes();
        (rx, tx) = SystemService.NetworkBytes();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => Tick();
        timer.Start();
    }

    static void Push(ObservableCollection<double> history, double value)
    {
        history.RemoveAt(0);
        history.Add(value);
    }

    int skipped;
    long lastTick = Environment.TickCount64;

    void Tick()
    {
        // Окно в трее и виджета нет: достаточно раза в 5 секунд.
        if (Application.Current.Windows.OfType<Window>().All(w => !w.IsVisible) && ++skipped < 5) return;
        skipped = 0;
        var seconds = Math.Max(1, (Environment.TickCount64 - lastTick) / 1000.0);
        lastTick = Environment.TickCount64;
        var (i, t) = SystemService.CpuTimes();
        var cpu = t == total ? 0 : Math.Clamp(100.0 * (1 - (double)(i - idle) / (t - total)), 0, 100);
        (idle, total) = (i, t);
        var mem = SystemService.Memory();
        Push(CpuHistory, cpu);
        Push(RamHistory, mem.MemoryLoad);

        var (r, s) = SystemService.NetworkBytes();
        var down = Math.Max(0, r - rx) / 1024.0 / seconds;
        var up = Math.Max(0, s - tx) / 1024.0 / seconds;
        (rx, tx) = (r, s);

        const double GB = 1073741824.0;
        CpuText = $"Процессор: {cpu:0}% (за 60 секунд)";
        RamText = $"ОЗУ: {mem.MemoryLoad}%, занято {(mem.TotalPhys - mem.AvailPhys) / GB:0.0} из {mem.TotalPhys / GB:0.0} ГБ";

        var drives = DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady).ToList();
        var up_ = TimeSpan.FromMilliseconds(Environment.TickCount64);
        Disks = drives.Select(d => { var used = 100 - 100.0 * d.TotalFreeSpace / d.TotalSize;
            return new DiskRow(used, $"Диск {d.Name} занято {used:0}%, свободно {d.TotalFreeSpace / GB:0} ГБ"); }).ToList();
        Summary = $"Сеть: приём {down:0} КБ/с, отдача {up:0} КБ/с"
            + $"\nВремя работы: {up_.Days} д {up_.Hours} ч {up_.Minutes} мин";

        var issues = new List<string>();
        if (mem.MemoryLoad > 85) issues.Add("Оперативная память используется интенсивно.");
        if (CpuHistory.TakeLast(10).Average() > 90) issues.Add("Процессор загружен выше 90% последние 10 секунд.");
        foreach (var d in drives.Where(d => d.TotalFreeSpace < d.TotalSize / 10))
            issues.Add($"На диске {d.Name} меньше 10% свободного места.");
        Health = issues.Count == 0
            ? "Состояние компьютера: проблем с памятью, процессором и местом не видно."
            : "Состояние компьютера:\n" + string.Join("\n", issues);

        UpdateDashboard(cpu, mem.MemoryLoad, down, up, drives);
        Notify(nameof(CpuText), nameof(RamText), nameof(Summary), nameof(Disks), nameof(Health));
    }
}
