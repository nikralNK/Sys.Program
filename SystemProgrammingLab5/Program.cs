namespace SystemProgrammingLab5;

// В пятой лабораторной я сравниваю общий банковский счёт без синхронизации
// с тремя механизмами Win32. Режим self-test нужен для автоматической проверки инвариантов.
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
        // Для корректных режимов сумма снятых денег не должна превысить начальный баланс.
        // В несинхронизированном режиме, наоборот, тест должен обнаружить гонку данных.
        var configuration = new SimulationConfiguration(1000, 12, 150);
        foreach (var mode in Enum.GetValues<SynchronizationMode>())
        {
            var result = BankSimulation.RunAsync(configuration, mode, CancellationToken.None)
                .GetAwaiter().GetResult();
            if (mode == SynchronizationMode.None && result.InvariantViolations == 0)
                return 2;
            if (mode != SynchronizationMode.None &&
                (result.FinalBalance < 0 || result.TotalWithdrawn > configuration.InitialBalance))
                return 1;
        }
        return 0;
    }
}
