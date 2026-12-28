using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Windows;
namespace SlipiControl;

public partial class MainViewModel
{
    const string Repo = "sliplim/SLIPI_CONTROL";

    public async Task CheckUpdate(bool manual)
    {
        try
        {
            using var http = new HttpClient();
            http.DefaultRequestHeaders.UserAgent.ParseAdd("SLIPI-CONTROL");
            using var json = JsonDocument.Parse(await http.GetStringAsync($"https://api.github.com/repos/{Repo}/releases/latest"));
            var tag = json.RootElement.GetProperty("tag_name").GetString();
            var current = Assembly.GetExecutingAssembly().GetName().Version;
            if (!Version.TryParse(tag.TrimStart('v'), out var latest) || latest <= current)
            {
                if (manual) MessageBox.Show($"У вас последняя версия ({current.ToString(3)}).", "SLIPI CONTROL");
                return;
            }
            var url = json.RootElement.GetProperty("assets").EnumerateArray()
                .Where(a => a.GetProperty("name").GetString() == "SLIPI_CONTROL_Setup.exe")
                .Select(a => a.GetProperty("browser_download_url").GetString()).FirstOrDefault();
            if (url == null || !url.StartsWith($"https://github.com/{Repo}/", StringComparison.OrdinalIgnoreCase)) return;
            if (!Ask($"Вышла версия {tag}. Скачать и установить сейчас?")) return;
            Say("Скачиваю обновление…");
            var file = Path.Combine(Path.GetTempPath(), "SLIPI_CONTROL_Setup.exe");
            await File.WriteAllBytesAsync(file, await http.GetByteArrayAsync(url));
            Process.Start(new ProcessStartInfo(file) { UseShellExecute = true });
            Application.Current.Shutdown();
        }
        catch (Exception e)
        {
            if (manual) MessageBox.Show(Tr.T("Не удалось проверить или установить обновление: ") + e.Message, "SLIPI CONTROL");
        }
    }
}
