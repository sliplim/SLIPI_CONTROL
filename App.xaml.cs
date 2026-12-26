using System.IO;
using System.Windows;
namespace SlipiControl;

public partial class App : Application
{
    public static readonly string DataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SLIPI CONTROL");

    protected override void OnStartup(StartupEventArgs e)
    {
        Directory.CreateDirectory(DataDir);
        DispatcherUnhandledException += (_, a) =>
        {
            File.AppendAllText(Path.Combine(DataDir, "log.txt"), $"{DateTime.Now:s} {a.Exception}\n");
            MessageBox.Show(a.Exception.Message, "SLIPI CONTROL");
            a.Handled = true;
        };
        base.OnStartup(e);
    }
}
