using System.Text;

namespace SystemProgrammingLab6.Master;

// Это точка входа ведущего процесса шестой лабораторной.
// В режиме self-test я запускаю настоящий ведомый процесс и проверяю результат IPC.
internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Contains("--self-test"))
            return RunSelfTest();

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
        return 0;
    }

    private static int RunSelfTest()
    {
        var path = Path.Combine(Path.GetTempPath(), $"lab6_{Guid.NewGuid():N}.txt");
        try
        {
            File.WriteAllText(path, "5 1 9 -2 3", new UTF8Encoding(false));
            var result = IpcRunner.Run(path, GetWorkerPath());
            return result.Output == "-2 1 3 5 9" && result.WorkerExitCode == 0 ? 0 : 1;
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    internal static string GetWorkerPath() => Path.Combine(
        AppContext.BaseDirectory, "Worker", "SystemProgrammingLab6.Worker.exe");
}
