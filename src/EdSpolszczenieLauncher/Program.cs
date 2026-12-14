using System.Runtime.InteropServices;

namespace EdSpolszczenie;

internal static class Program
{
    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(int processId);

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Any(a => a.Equals("--check", StringComparison.OrdinalIgnoreCase)))
        {
            AttachConsole(-1);
            CommandLine.PrepareConsole();
            return SelfCheck.Run();
        }

        if (args.Length >= 2 && args[0].Equals("--validate", StringComparison.OrdinalIgnoreCase))
        {
            AttachConsole(-1);
            CommandLine.PrepareConsole();
            return CommandLine.Validate(args[1]);
        }

        if (args.Length >= 3 && args[0].Equals("--install", StringComparison.OrdinalIgnoreCase))
        {
            AttachConsole(-1);
            CommandLine.PrepareConsole();
            return CommandLine.InstallPack(args[1], args[2]);
        }

        if (args.Length >= 2 && args[0].Equals("--restore", StringComparison.OrdinalIgnoreCase))
        {
            AttachConsole(-1);
            CommandLine.PrepareConsole();
            return CommandLine.Restore(args[1]);
        }

        ApplicationConfiguration.Initialize();
        Application.SetColorMode(SystemColorMode.Dark);
        Application.Run(new MainForm());
        return 0;
    }
}
