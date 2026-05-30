namespace TextSnap;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);

        if (args.Length > 0 && args[0].Equals("--gen-icon", StringComparison.OrdinalIgnoreCase))
        {
            GenerateIcon.Run();
            return;
        }

        if (args.Length > 0 && args[0].Equals("--test", StringComparison.OrdinalIgnoreCase))
        {
            ApplicationConfiguration.Initialize();
            TestCli.Run();
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
