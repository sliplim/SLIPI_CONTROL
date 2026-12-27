using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
namespace SlipiControl;

public partial class MainViewModel
{
    public string Since { get; set; } = DateTime.Today.AddDays(-3).ToString("d");

    string Health100()
    {
        var score = 100;
        var lines = new List<string>();
        void Minus(bool bad, int points, string why) { if (bad) { score -= points; lines.Add($"−{points}: {why}"); } }
        foreach (var d in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady))
            Minus(d.TotalFreeSpace < d.TotalSize / 10, 15, $"на диске {d.Name} меньше 10% свободного места (раздел «Крупные файлы»)");
        Minus(RamLoad > 85, 15, "память занята больше чем на 85% (раздел «Процессы»)");
        Minus(tempCpu > 85 || tempGpu > 85, 20, "высокая температура (проверьте охлаждение)");
        var startup = StartupService.Load().Count(s => s.Enabled);
        Minus(startup > 10, 10, $"в автозагрузке {startup} программ (раздел «Автозагрузка»)");
        var broken = Wmi("SELECT Name FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0").Count();
        Minus(broken > 0, 10, $"устройств с ошибками: {broken} (кнопка «Мой компьютер»)");
        return $"Здоровье ПК: {Math.Max(0, score)} из 100\n\n" + (lines.Count > 0 ? string.Join("\n", lines) : "Замечаний по этим проверкам нет.");
    }

    string Upgrade()
    {
        if (box.Count < 120) return "Нужно хотя бы 10 минут записи. Поиграйте с открытым SLIPI CONTROL и повторите.";
        double Share(Func<Sample, bool> test) => 100.0 * box.Count(test) / box.Count;
        var gpu = Share(s => s.Gpu > 90);
        var cpu = Share(s => s.Cpu > 85);
        var ram = Share(s => s.Ram > 85);
        var advice = ram > 20 ? "Первым делом стоит добавить оперативную память."
            : gpu > 30 && gpu >= cpu ? "Чаще всего всё упирается в видеокарту."
            : cpu > 30 ? "Чаще всего всё упирается в процессор."
            : "Явного узкого места в записях нет, апгрейд пока не напрашивается.";
        return $"Советник по апгрейду (записи за {box.Count / 12} мин)\n\nВидеокарта загружена выше 90%: {gpu:0}% времени\n"
            + $"Процессор выше 85%: {cpu:0}% времени\nПамять выше 85%: {ram:0}% времени\n\n{advice}\n"
            + "Это оценка по общей загрузке: игры, нагружающие одно-два ядра, могут упираться в процессор и при меньших цифрах.";
    }

    static string Games()
    {
        var rows = ReadData("games.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.Trim().Split('|')).ToList();
        if (rows.Count == 0) return "Истории игр пока нет. Впишите имя процесса игры в поле справа и поиграйте.";
        return "Карточки игр\n\n" + string.Join("\n\n", rows.GroupBy(r => r[0]).Select(g =>
            $"🎮 {g.Key}\n   Всего: {g.Sum(r => int.Parse(r[2]))} мин, сессий: {g.Count()}\n"
            + $"   Пик CPU: {g.Max(r => int.Parse(r[3]))} °C, пик GPU: {g.Max(r => int.Parse(r[4]))} °C (0 — нет датчика)\n"
            + string.Join("\n", g.TakeLast(5).Select(r => $"   {r[1]}: {r[2]} мин"))));
    }

    static async Task<string> Speed()
    {
        using var http = new HttpClient();
        var watch = Stopwatch.StartNew();
        var data = await http.GetByteArrayAsync("https://speed.cloudflare.com/__down?bytes=25000000");
        return $"Скорость загрузки: около {data.Length * 8 / 1e6 / watch.Elapsed.TotalSeconds:0} Мбит/с (скачано 25 МБ с Cloudflare).";
    }

    [StructLayout(LayoutKind.Sequential)] struct LASTINPUTINFO { public uint Size, Time; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO info);
    DateTime quietShown;

    // Тихий час: напоминает один раз в день, если за компьютером никого нет 10 минут и не идёт игра.
    public bool QuietTime()
    {
        var info = new LASTINPUTINFO { Size = 8 };
        if (gaming || quietShown == DateTime.Today || !GetLastInputInfo(ref info)) return false;
        if ((uint)Environment.TickCount - info.Time < 600_000) return false;
        quietShown = DateTime.Today;
        return true;
    }
}
