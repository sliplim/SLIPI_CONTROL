using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
namespace SlipiControl;

public partial class MainWindow
{
    static string ClipFile(string name) => Path.Combine(App.DataDir, "clip-" + name + ".txt");
    static string ReadSetting(string name, string fallback = "") => File.Exists(ClipFile(name)) ? File.ReadAllText(ClipFile(name)) : fallback;
    static int ReplayLength => int.Parse(ReadSetting("length", "30"));
    static string ReplayDir => Directory.CreateDirectory(Path.Combine(App.DataDir, "replay")).FullName;

    static ScreenRecorderLib.RecorderOptions ClipOptions(bool microphone)
    {
        var speaker = ReadSetting("speaker");
        var mic = ReadSetting("micdevice");
        var sources = new List<ScreenRecorderLib.AudioSourceBase>
        {
            speaker == "" ? ScreenRecorderLib.LoopbackAudioSource.Default : new ScreenRecorderLib.LoopbackAudioSource(speaker)
        };
        if (microphone) sources.Add(mic == "" ? ScreenRecorderLib.CaptureAudioSource.Default : new ScreenRecorderLib.CaptureAudioSource(mic));
        return new ScreenRecorderLib.RecorderOptions
        {
            AudioOptions = new ScreenRecorderLib.AudioOptions { IsAudioEnabled = true, AudioSources = sources },
            VideoEncoderOptions = new ScreenRecorderLib.VideoEncoderOptions
            {
                Framerate = int.Parse(ReadSetting("fps", "60")),
                Bitrate = int.Parse(ReadSetting("mbit", "12")) * 1_000_000
            }
        };
    }

    // Повтор: пишем отрезки по N секунд и храним предыдущий; при сохранении склеиваем два и берём последние N.
    object replay;
    TaskCompletionSource<string> replayDone;
    DispatcherTimer replayTimer;
    bool replayBusy;
    readonly List<string> segments = [];
    TextBlock clipStatus;
    CheckBox replayBox;

    void ClipStatus(string text) { if (clipStatus != null) clipStatus.Text = text; Status(text); }

    void StartSegment()
    {
        var active = ScreenRecorderLib.Recorder.CreateRecorder(ClipOptions(File.Exists(Path.Combine(App.DataDir, "mic.txt"))));
        var done = new TaskCompletionSource<string>();
        active.OnRecordingComplete += (sender, e) => done.TrySetResult(e.FilePath);
        active.OnRecordingFailed += (sender, e) => done.TrySetResult(null);
        active.Record(Path.Combine(ReplayDir, $"{DateTime.Now.Ticks}.mp4"));
        replay = active;
        replayDone = done;
    }

    async Task<string> EndSegment()
    {
        var done = replayDone;
        ((ScreenRecorderLib.Recorder)replay).Stop();
        replay = null;
        await Task.WhenAny(done.Task, Task.Delay(15000));
        return done.Task.IsCompletedSuccessfully ? done.Task.Result : null;
    }

    async Task Rotate()
    {
        var finishing = EndSegment();
        StartSegment();
        var file = await finishing;
        if (file != null) segments.Add(file);
        while (segments.Count > 2) { File.Delete(segments[0]); segments.RemoveAt(0); }
    }

    async Task SetReplay(bool on)
    {
        if (replayBusy || on == (replay != null)) return;
        replayBusy = true;
        try
        {
            if (!on)
            {
                replayTimer.Stop();
                await EndSegment();
                ClipStatus(L("Повтор выключен.", "Replay is off."));
            }
            else if (recorder != null) ClipStatus(L("Сначала остановите обычную запись.", "Stop the normal recording first."));
            else if (await EnsureFfmpeg() != null)
            {
                foreach (var old in Directory.GetFiles(ReplayDir)) File.Delete(old);
                segments.Clear();
                StartSegment();
                replayTimer.Interval = TimeSpan.FromSeconds(ReplayLength);
                replayTimer.Start();
                ClipStatus(L("Повтор включён. Нажмите клавишу сохранения, чтобы оставить последние секунды.", "Replay is on. Press the save key to keep the last seconds."));
            }
        }
        catch (Exception e) { ClipStatus(L("Повтор не запустился: ", "Replay failed: ") + e.Message); }
        replayBusy = false;
        if (replayBox != null) replayBox.IsChecked = replay != null;
    }

    async Task SaveReplay()
    {
        if (replay == null) { ClipStatus(L("Сначала включите повтор на вкладке «Клипы».", "Turn replay on in the Clips tab first.")); System.Media.SystemSounds.Hand.Play(); return; }
        if (replayBusy) return;
        replayBusy = true;
        try
        {
            replayTimer.Stop();
            await Rotate();
            var tool = await EnsureFfmpeg();
            var list = Path.Combine(ReplayDir, "list.txt");
            var joined = Path.Combine(ReplayDir, "joined.mp4");
            File.WriteAllLines(list, segments.Select(s => $"file '{s.Replace("'", "'\\''")}'"));
            await Ffmpeg(tool, "-y", "-f", "concat", "-safe", "0", "-i", list, "-c", "copy", joined);
            var output = Path.Combine(Path.GetDirectoryName(RecordingFile()), $"SLIPI_replay_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.mp4");
            await Ffmpeg(tool, "-y", "-sseof", $"-{ReplayLength}", "-i", joined, "-c", "copy", output);
            ClipStatus(File.Exists(output) ? L("Повтор сохранён: ", "Replay saved: ") + output : L("Не удалось сохранить повтор.", "Could not save the replay."));
            System.Media.SystemSounds.Asterisk.Play();
        }
        catch (Exception e) { ClipStatus(L("Ошибка повтора: ", "Replay error: ") + e.Message); }
        finally { replayBusy = false; if (replay != null) replayTimer.Start(); }
    }

    static async Task<string> Ffmpeg(string tool, params string[] args)
    {
        var info = new ProcessStartInfo(tool) { CreateNoWindow = true, RedirectStandardError = true };
        foreach (var a in args) info.ArgumentList.Add(a);
        using var process = Process.Start(info);
        var log = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return log;
    }

    async Task<string> EnsureFfmpeg()
    {
        var tool = Path.Combine(App.DataDir, "ffmpeg.exe");
        if (File.Exists(tool)) return tool;
        if (MessageBox.Show(L("Скачать FFmpeg (большой файл, больше 100 МБ) с GitHub? Он нужен для повтора, обрезки и сжатия.",
            "Download FFmpeg (over 100 MB) from GitHub? It is needed for replay, trimming and compression."), "SLIPI CONTROL", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return null;
        ClipStatus(L("Скачиваю FFmpeg, подождите…", "Downloading FFmpeg…"));
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(20) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("SLIPI-CONTROL");
        using var json = JsonDocument.Parse(await http.GetStringAsync("https://api.github.com/repos/BtbN/FFmpeg-Builds/releases/tags/latest"));
        var asset = json.RootElement.GetProperty("assets").EnumerateArray().First(a => a.GetProperty("name").GetString() == "ffmpeg-master-latest-win64-gpl.zip");
        var zip = Path.Combine(App.DataDir, "ffmpeg.zip");
        await using (var source = await http.GetStreamAsync(asset.GetProperty("browser_download_url").GetString()))
        await using (var target = File.Create(zip)) await source.CopyToAsync(target);
        if (asset.TryGetProperty("digest", out var digest) && digest.GetString() is { } expected)
        {
            using var check = File.OpenRead(zip);
            if (!expected.Equals("sha256:" + Convert.ToHexString(SHA256.HashData(check)), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("FFmpeg: checksum mismatch");
        }
        using (var archive = ZipFile.OpenRead(zip)) archive.Entries.First(x => x.FullName.EndsWith("bin/ffmpeg.exe")).ExtractToFile(tool, true);
        File.Delete(zip);
        return tool;
    }

    async Task EditClip(double from, double to, double megabytes)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "Video|*.mp4;*.mkv;*.mov" };
        if (dialog.ShowDialog() != true) return;
        var tool = await EnsureFfmpeg();
        if (tool == null) return;
        var source = dialog.FileName;
        var output = Path.Combine(Path.GetDirectoryName(source), Path.GetFileNameWithoutExtension(source) + $"_{(megabytes > 0 ? "small" : "cut")}_{DateTime.Now:HHmmss}.mp4");
        string N(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        ClipStatus(L("Обрабатываю…", "Working…"));
        if (megabytes <= 0)
        {
            if (to <= from) { ClipStatus(L("Конец должен быть больше начала.", "End must be after start.")); return; }
            await Ffmpeg(tool, "-y", "-ss", N(from), "-to", N(to), "-i", source, "-c", "copy", output);
        }
        else
        {
            var match = Regex.Match(await Ffmpeg(tool, "-i", source), @"Duration: (\d+):(\d+):([\d.]+)");
            if (!match.Success) { ClipStatus(L("Не удалось узнать длину видео.", "Could not read the video length.")); return; }
            var seconds = int.Parse(match.Groups[1].Value) * 3600 + int.Parse(match.Groups[2].Value) * 60 + double.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture);
            var kbit = (int)(megabytes * 0.95 * 8192 / seconds) - 128;
            if (kbit < 100) { ClipStatus(L("Видео слишком длинное для такого размера: сначала обрежьте.", "Too long for this size: trim it first.")); return; }
            await Ffmpeg(tool, "-y", "-i", source, "-c:v", "libx264", "-preset", "veryfast", "-b:v", $"{kbit}k", "-maxrate", $"{kbit}k",
                "-bufsize", $"{kbit * 2}k", "-c:a", "aac", "-b:a", "128k", output);
        }
        ClipStatus(File.Exists(output) ? L("Готово: ", "Done: ") + output : L("FFmpeg не смог обработать файл.", "FFmpeg failed."));
    }

    record GameProfile(string Game, bool Crosshair, bool Widget, bool Replay, bool Performance);
    static string ProfilesFile => Path.Combine(App.DataDir, "game-profiles.json");
    static List<GameProfile> Profiles() => File.Exists(ProfilesFile) ? JsonSerializer.Deserialize<List<GameProfile>>(File.ReadAllText(ProfilesFile)) : [];
    GameProfile activeProfile;
    bool addedCross, addedWidget, addedReplay;

    static void Power(string plan) => Process.Start(new ProcessStartInfo("powercfg", "/setactive " + plan) { CreateNoWindow = true });

    async Task CheckProfiles()
    {
        if (activeProfile != null)
        {
            if (Process.GetProcessesByName(activeProfile.Game).Length > 0) return;
            if (addedCross && crosshairs.Overlay.IsOn) ToggleCrosshairOverlay();
            if (addedWidget && widget != null) ToggleWidget();
            if (addedReplay) await SetReplay(false);
            if (activeProfile.Performance) Power("SCHEME_BALANCED");
            activeProfile = null;
            return;
        }
        var p = Profiles().FirstOrDefault(x => Process.GetProcessesByName(x.Game).Length > 0);
        if (p == null) return;
        activeProfile = p;
        addedCross = p.Crosshair && !crosshairs.Overlay.IsOn;
        addedWidget = p.Widget && widget == null;
        addedReplay = p.Replay && replay == null;
        if (addedCross) ToggleCrosshairOverlay();
        if (addedWidget) ToggleWidget();
        if (p.Performance) Power("SCHEME_MIN");
        if (addedReplay) await SetReplay(true);
    }

    static void Choice(StackPanel panel, string title, string setting, string fallback, IEnumerable<(string Label, string Value)> options)
    {
        panel.Children.Add(new TextBlock { Text = title, Margin = new Thickness(0, 8, 0, 4), Opacity = 0.7 });
        var row = new WrapPanel();
        foreach (var (label, value) in options)
        {
            var radio = new RadioButton { Content = label, GroupName = setting, Foreground = Brushes.White, Margin = new Thickness(0, 0, 16, 6), IsChecked = ReadSetting(setting, fallback) == value };
            radio.Checked += (sender, e) => File.WriteAllText(ClipFile(setting), value);
            row.Children.Add(radio);
        }
        panel.Children.Add(row);
    }

    static TextBox Input(string text, double width) => new() { Text = text, Width = width, Margin = new Thickness(0, 0, 10, 6), Padding = new Thickness(6, 4, 6, 4),
        Foreground = Brushes.White, Background = new SolidColorBrush(Color.FromRgb(39, 35, 47)), BorderThickness = new Thickness(0) };

    void InitClips()
    {
        var panel = new StackPanel();
        replayTimer = new DispatcherTimer();
        replayTimer.Tick += async (sender, e) =>
        {
            if (replayBusy || replay == null) return;
            replayBusy = true;
            try { await Rotate(); }
            catch (Exception x) { ClipStatus(x.Message); }
            replayBusy = false;
        };

        panel.Children.Add(Head(L("Повтор последних секунд", "Instant replay")));
        replayBox = new CheckBox { Content = L("Повтор включён (клавиша сохранения в «Настройках», по умолчанию F4)", "Replay on (save key in Settings, F4 by default)") };
        replayBox.Click += async (sender, e) => await SetReplay(replayBox.IsChecked == true);
        panel.Children.Add(replayBox);
        Choice(panel, L("Длина повтора", "Replay length"), "length", "30", [("15 s", "15"), ("30 s", "30"), ("60 s", "60"), ("120 s", "120")]);
        panel.Children.Add(Make(L("Сохранить сейчас", "Save now"), () => _ = SaveReplay()));
        clipStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        panel.Children.Add(clipStatus);

        panel.Children.Add(Head(L("Качество и звук", "Quality and audio")));
        Choice(panel, "FPS", "fps", "60", [("30", "30"), ("60", "60")]);
        Choice(panel, L("Качество", "Quality"), "mbit", "12", [(L("Низкое", "Low"), "6"), (L("Среднее", "Medium"), "12"), (L("Высокое", "High"), "24")]);
        try
        {
            var system = (L("По умолчанию", "Default"), "");
            Choice(panel, L("Звук системы", "System audio"), "speaker", "", new[] { system }.Concat(ScreenRecorderLib.Recorder.GetSystemAudioLoopbackDevices().Select(d => (d.FriendlyName, d.DeviceName))).ToList());
            Choice(panel, L("Микрофон", "Microphone"), "micdevice", "", new[] { system }.Concat(ScreenRecorderLib.Recorder.GetSystemAudioCaptureDevices().Select(d => (d.FriendlyName, d.DeviceName))).ToList());
        }
        catch (Exception e) { panel.Children.Add(new TextBlock { Text = e.Message, TextWrapping = TextWrapping.Wrap }); }

        panel.Children.Add(Head(L("Обрезка и сжатие", "Trim and compress")));
        var from = Input("0", 70); var to = Input("15", 70); var size = Input("10", 70);
        var row = new WrapPanel();
        row.Children.Add(new TextBlock { Text = L("С секунды  ", "From second  ") }); row.Children.Add(from);
        row.Children.Add(new TextBlock { Text = L("по  ", "to  ") }); row.Children.Add(to);
        row.Children.Add(new TextBlock { Text = L("Размер, МБ  ", "Size, MB  ") }); row.Children.Add(size);
        panel.Children.Add(row);
        async Task Edit(bool compress)
        {
            try
            {
                double.TryParse(from.Text, out var a); double.TryParse(to.Text, out var b); double.TryParse(size.Text, out var mb);
                await EditClip(a, b, compress ? Math.Max(1, mb) : 0);
            }
            catch (Exception e) { ClipStatus(e.Message); }
        }
        panel.Children.Add(Make(L("Выбрать видео и обрезать", "Choose video and trim"), () => _ = Edit(false)));
        panel.Children.Add(Make(L("Выбрать видео и сжать", "Choose video and compress"), () => _ = Edit(true)));

        panel.Children.Add(Head(L("Профили игр", "Game profiles")));
        var name = Input("", 220);
        var cross = new CheckBox { Content = L("Прицел", "Crosshair") };
        var meter = new CheckBox { Content = L("Виджет", "Widget"), IsChecked = true };
        var keep = new CheckBox { Content = L("Повтор", "Replay") };
        var power = new CheckBox { Content = L("Высокая производительность", "High performance"), IsChecked = true };
        var saved = new StackPanel();
        void Write(List<GameProfile> all) => File.WriteAllText(ProfilesFile, JsonSerializer.Serialize(all));
        void Fill()
        {
            saved.Children.Clear();
            foreach (var p in Profiles())
                saved.Children.Add(Make(L("Удалить: ", "Delete: ") + p.Game, () => { Write(Profiles().Where(x => x.Game != p.Game).ToList()); Fill(); }));
        }
        panel.Children.Add(new TextBlock { Text = L("Имя процесса игры без .exe", "Game process name without .exe"), Opacity = 0.7 });
        foreach (var control in new UIElement[] { name, cross, meter, keep, power }) panel.Children.Add(control);
        name.HorizontalAlignment = HorizontalAlignment.Left;
        panel.Children.Add(Make(L("Сохранить профиль", "Save profile"), () =>
        {
            var game = name.Text.Trim().Replace(".exe", "", StringComparison.OrdinalIgnoreCase);
            if (game == "") return;
            var all = Profiles().Where(x => !x.Game.Equals(game, StringComparison.OrdinalIgnoreCase)).ToList();
            all.Add(new GameProfile(game, cross.IsChecked == true, meter.IsChecked == true, keep.IsChecked == true, power.IsChecked == true));
            Write(all); Fill();
            if (keep.IsChecked == true) _ = EnsureFfmpeg();
        }));
        panel.Children.Add(saved);
        Fill();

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
        Tabs.Items.Add(Page(L("Клипы", "Clips"), "\uE8B2", panel));
    }
}
